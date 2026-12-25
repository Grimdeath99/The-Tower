namespace VerticalDistrict.Core.Transport;

public sealed partial class TransportSystem
{
    // One entry per operational car and boarding floor. A destination still has
    // to be served by that same car, with a corridor on both physical floors.
    private int _dispatchVersion = -1;
    private readonly Dictionary<int, List<(Bank Bank, Car Car)>> _boardingIndex = [];

    private void IndexBoardingFloors()
    {
        if (_dispatchVersion == _topologyVersion) return;
        _boardingIndex.Clear();
        foreach (var bank in _banks.Values)
        foreach (var car in bank.Cars.Values)
        {
            if (car.RejectingCalls || IsUnavailable(bank, car)) continue;
            foreach (int floor in car.Stops)
            {
                if (ClosedSkyLanding(floor, car.X)) continue;
                if (!_boardingIndex.TryGetValue(floor, out var lanes)) _boardingIndex[floor] = lanes = [];
                lanes.Add((bank, car));
            }
        }
        _dispatchVersion = _topologyVersion;
    }

    private readonly record struct HallRequest(int X, int From, int To, TransportActivity Activity)
    {
        public static HallRequest For(Journey j) => new(j.X, j.Floor, j.CurrentLeg!.ToFloor, j.Activity);
    }

    private sealed class Reservations
    {
        public int Count;
        public int Pickup, Exit, Approach;
        public void Add(RouteLeg hall, int walk)
        {
            if (Count++ == 0) { Pickup = hall.FromFloor; Exit = hall.ToFloor; Approach = walk; }
            else if (hall.FromFloor == Pickup && (hall.ToFloor - Exit) * Math.Sign(Exit - Pickup) > 0)
                Exit = hall.ToFloor;
        }
    }

    private readonly record struct Offer(Bank Bank, Car Car, long Ticks)
    {
        public int Capacity => Bank.Definition.Capacity;
        public int BankId => Bank.Definition.Id;

        // Prefer an available seat, then quickest arrival. After saturation,
        // distribute the next wave by capacity and use arrival time as a tie
        // breaker. Exact ties retain the bank and car ID order of the index.
        public bool BetterThan(Offer other, int committed, int previous)
        {
            if (other.Car == null) return true;
            bool full = committed >= Capacity;
            if (full != (previous >= other.Capacity)) return !full;
            if (!full && Ticks != other.Ticks) return Ticks < other.Ticks;
            long ratio = (committed + 1L) * other.Capacity - (previous + 1L) * Capacity;
            return ratio < 0 || ratio == 0 && Ticks < other.Ticks;
        }
    }

    // Route planning selects a reachable hall. At that hall the live dispatcher
    // can also offer a different bank, including a direct express or local lane.
    private void AssignHallCalls(int count)
    {
        if (count == 0) return;
        IndexBoardingFloors();
        var reserved = new Dictionary<Car, Reservations>();
        var requests = new List<Journey>(count);
        foreach (var j in _journeys.Values.Where(j => j.State == JourneyState.Waiting ||
                     j.State == JourneyState.Walking && j.AssignedCarId.HasValue)
                     .OrderBy(j => j.WaitSinceTick).ThenBy(j => j.PersonId))
        {
            if (j.HeldAtVersion.HasValue) continue;
            if (j.AssignedCarId is not int id) { requests.Add(j); continue; }
            // An assigned passenger may still be crossing the hall as the car arrives.
            if (HallJourneyLeg(j) is { } leg && _banks.TryGetValue(leg.BankId, out var bank)
                && bank.Cars.TryGetValue(id, out var car) && car.X == leg.FromX
                && CarServes(car, leg.FromFloor) && CarServes(car, leg.ToFloor))
                Reserve(car, leg, j.RemainingTicks);
        }
        if (requests.Count == 0) return;

        // Only read the frozen movement and corridor state in the worker phase.
        // Calls for the same door and exit share the prediction, even in a rush.
        var halls = requests.Select(HallRequest.For).Distinct().ToArray();
        var options = new Offer[halls.Length][];
        int chunks = Math.Max(1, Math.Min(TowerWorkers.Count, halls.Length / 8));
        // Construction masks and corridor queries have lazy caches, so each
        // range uses the same isolated read context as the route planner.
        var readers = chunks > 1 ? RouteReaders(chunks) : null;
        TowerWorkers.For(chunks, chunk =>
        {
            int end = (chunk + 1) * halls.Length / chunks;
            for (int i = chunk * halls.Length / chunks; i < end; i++)
                options[i] = Offers(halls[i], readers?[chunk] ?? this);
        }, minimumBatch: 1);
        var choices = new Dictionary<HallRequest, Offer[]>(halls.Length);
        for (int i = 0; i < halls.Length; i++) choices.Add(halls[i], options[i]);

        // Assign older requests first. Within a simultaneous rush, fill seats
        // near each queue before sending its excess to an adjacent busy bank.
        var excess = new List<Journey>();
        long since = requests[0].WaitSinceTick;
        foreach (var j in requests)
        {
            if (since != j.WaitSinceTick)
            {
                foreach (var overflow in excess) Assign(overflow, false);
                excess.Clear();
                since = j.WaitSinceTick;
            }
            Assign(j, true);
        }
        foreach (var overflow in excess) Assign(overflow, false);

        void Reserve(Car car, RouteLeg hall, int walk)
        {
            if (!reserved.TryGetValue(car, out var r)) reserved[car] = r = new();
            r.Add(hall, walk);
        }

        void Assign(Journey j, bool firstPass)
        {
            var key = HallRequest.For(j);
            var leg = j.CurrentLeg!;
            Offer selected = default;
            int load = 0;
            bool availableHere = false;
            foreach (var candidate in choices[key])
            {
                reserved.TryGetValue(candidate.Car, out var queue);
                int committed = candidate.Car.Passengers.Count + (queue?.Count ?? 0);
                // Large cars admit once on arrival. A caller still walking
                // when a departure boards cannot reserve an empty seat on it.
                if (queue != null && queue.Pickup == key.From && candidate.Car.Floor == key.From
                    && candidate.Car.State == CarState.Idle && HighCapacityLift.IsLarge(candidate.Bank.Definition.TypeId)
                    && Math.Abs(candidate.Car.X - key.X) * _ruleset.WalkTicksPerBay > queue.Approach)
                    committed = Math.Max(committed, candidate.Capacity);
                if (committed < candidate.Capacity && candidate.BankId == leg.BankId) availableHere = true;
                long ticks = candidate.Ticks;
                if (queue != null)
                {
                    var d = candidate.Bank.Definition;
                    // Requests in the same direction can share a departure. A
                    // conflicting older queue has to be picked up and served first.
                    if (queue.Pickup != key.From || Math.Sign(queue.Exit - queue.Pickup) != Math.Sign(key.To - key.From))
                        ticks += Travel(d, candidate.Car, queue.Pickup, queue.Exit)
                            + Travel(d, candidate.Car, queue.Exit, key.From);
                }
                var offer = candidate with { Ticks = ticks };
                if (!offer.BetterThan(selected, committed, load)) continue;
                selected = offer;
                load = committed;
            }
            if (selected.Car == null) return;
            if (firstPass && !availableHere)
            {
                excess.Add(j);
                return;
            }
            Reserve(selected.Car, leg, Math.Abs(selected.Car.X - key.X) * _ruleset.WalkTicksPerBay);
            CommitHallCall(j, selected.BankId, selected.Car);
        }
    }

    private Offer[] Offers(HallRequest call, TransportSystem reader)
    {
        if (!_boardingIndex.TryGetValue(call.From, out var lanes)) return [];
        var candidates = new List<Offer>();
        foreach (var (bank, car) in lanes)
        {
            if (!Allows(call.Activity, bank) || reader.ClosedSkyLanding(call.To, car.X)
                || !reader.ServesHall(car, call.X, call.From, call.To)) continue;
            candidates.Add(new(bank, car, ArrivalEstimate(bank.Definition, car, call)));
        }
        return [.. candidates];
    }

    private static int Travel(BankDefinition d, Car car, int from, int to)
    {
        if (from == to) return 0;
        return HighCapacityLift.IsLarge(d.TypeId)
            ? HighCapacityTiming.TripTicks(d, car.Stops, from, to)
            : Math.Abs(to - from) * d.TravelTicksPerFloor + d.DoorTicks * 2 + 2;
    }

    private long ArrivalEstimate(BankDefinition d, Car car, HallRequest call)
    {
        bool large = HighCapacityLift.IsLarge(d.TypeId);
        long pickup = car.Timer;
        int floor = car.State == CarState.Traveling ? car.TargetFloor : car.Floor;
        if (large && car.State == CarState.Boarding)
        {
            // The high-capacity car has already admitted this departure's riders.
            pickup += HighCapacityTiming.Travel(d, floor, car.TargetFloor);
            floor = car.TargetFloor;
        }
        if (car.Passengers.Count != 0)
        {
            // The car cannot reverse before the furthest committed exit.
            int last = floor;
            foreach (long person in car.Passengers)
            {
                int destination = _journeys[person].CurrentLeg!.ToFloor;
                if (Math.Abs(destination - floor) > Math.Abs(last - floor)) last = destination;
            }
            if (car.Passengers.Count >= d.Capacity || Math.Sign(call.To - call.From) != car.Direction
                || (call.From - floor) * car.Direction < 0)
            {
                pickup += Travel(d, car, floor, last);
                floor = last;
            }
        }
        pickup += Travel(d, car, floor, call.From);
        if (!large && floor == call.From)
            pickup += car.State switch
            {
                CarState.Boarding => 0,
                CarState.Unloading => 1,
                CarState.Opening => 2,
                _ => d.DoorTicks + 2
            };
        long approach = Math.Abs(call.X - car.X) * _ruleset.WalkTicksPerBay;
        return Math.Max(approach, pickup) + Travel(d, car, call.From, call.To) + approach;
    }
}
