namespace VerticalDistrict.Core.Transport;

public sealed partial class TransportSystem
{
    /// <summary>The next planned passenger stop, independent of the current travel segment.</summary>
    public (int Floor, bool DropOff)? NextPassengerStop(int bankId, int carId)
    {
        if (!_banks.TryGetValue(bankId, out var bank) || !bank.Cars.TryGetValue(carId, out var car)) return null;
        if (IsUnavailable(bank, car)) return car.Passengers.Count == 0 ? null : (car.TargetFloor, true);
        int floor = car.State == CarState.Traveling ? car.TargetFloor : car.Floor;
        return PlanPassengerStop(bank, car, floor, CarCalls(bank, car));
    }

    private Journey[] CarCalls(Bank bank, Car car) =>
        car.RejectingCalls || car.Passengers.Count >= bank.Definition.Capacity ? [] :
            AssignedOrWaiting(bank.Definition.Id).Where(j => j.AssignedCarId == car.Id)
                .OrderBy(j => j.WaitSinceTick).ThenBy(j => j.PersonId).ToArray();

    private static int PickupDirection(int floor, Journey oldest) =>
        Math.Sign((oldest.Floor == floor ? HallJourneyLeg(oldest)!.ToFloor : oldest.Floor) - floor);

    // An empty car can wait for an assigned approach walk. A through car
    // must keep its riders moving even if the approaching person is late.
    private static bool AwaitingApproach(Car car, Journey[] calls) =>
        car.Passengers.Count == 0 && calls.Length > 0 && calls[0].Floor == car.Floor &&
        calls[0].State == JourneyState.Walking;

    // Both the forecast and the doors use the same test. A passenger may share
    // an empty car's approach, but cannot delay a reversal or take a seat that
    // an older caller at the destination of that approach will need.
    private bool CanCollect(Bank bank, Car car, Journey[] calls, Journey rider, int direction)
    {
        if (rider.State != JourneyState.Waiting || rider.X != car.X ||
            Math.Sign(rider.CurrentLeg!.ToFloor - rider.Floor) != direction ||
            !CanEnterElevator(rider, rider.CurrentLeg, bank)) return false;
        var pickup = HallJourneyLeg(calls[0])!;
        if ((pickup.FromFloor - rider.Floor) * direction <= 0 ||
            (rider.CurrentLeg.ToFloor - pickup.FromFloor) * direction <= 0) return true;
        if (Math.Sign(pickup.ToFloor - pickup.FromFloor) != direction) return false;
        int free = bank.Definition.Capacity;
        foreach (long id in car.Passengers)
            if ((_journeys[id].CurrentLeg!.ToFloor - pickup.FromFloor) * direction > 0) free--;
        foreach (var earlier in calls)
        {
            if (earlier == rider) break;
            if (earlier.Floor == pickup.FromFloor &&
                (HallJourneyLeg(earlier)!.ToFloor - pickup.FromFloor) * direction > 0 && --free == 0) return false;
        }
        return true;
    }

    private (int Floor, bool DropOff)? PlanPassengerStop(Bank bank, Car car, int floor, Journey[] calls)
    {
        bool dropOff = car.Passengers.Count != 0;
        if (!dropOff && calls.Length == 0) return null;
        int target = dropOff ? _journeys[car.Passengers[0]].CurrentLeg!.ToFloor : calls[0].Floor;
        foreach (long id in car.Passengers)
        {
            int exit = _journeys[id].CurrentLeg!.ToFloor;
            if (Math.Abs(exit - floor) < Math.Abs(target - floor)) target = exit;
        }
        int direction = Math.Sign(target - floor);
        if (direction == 0) return (target, dropOff);
        foreach (var call in calls)
        {
            if ((call.Floor - floor) * direction < 0 || (target - call.Floor) * direction <= 0 ||
                !CanCollect(bank, car, calls, call, direction)) continue;
            target = call.Floor;
            dropOff = false;
        }
        return (target, dropOff);
    }

    private int? RideCost(Bank bank, int hall, int from, int to, bool ignoreAvailability = false)
    {
        if (!HasServingCar(bank, hall, from, to, ignoreAvailability)) return null;
        var d = bank.Definition;
        return Math.Abs(to - from) * d.TravelTicksPerFloor + 2 * d.DoorTicks + _ruleset.ExpectedElevatorWaitTicks;
    }

    private bool WaitExpired(Journey journey) => !journey.HeldAtVersion.HasValue
        && CurrentTick - (journey.ResumedAtTick ?? journey.WaitSinceTick) >= journey.PatienceTicks;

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
        public int Pickup, Exit;
        public void Add(RouteLeg hall)
        {
            if (Count++ == 0) { Pickup = hall.FromFloor; Exit = hall.ToFloor; }
            else if (hall.FromFloor == Pickup && (hall.ToFloor - Exit) * Math.Sign(Exit - Pickup) > 0)
                Exit = hall.ToFloor;
        }
    }

    private readonly record struct Offer(Bank Bank, Car Car, long Ticks, int RidersAtPickup)
    {
        public int Capacity => Bank.Definition.Capacity;
        public int BankId => Bank.Definition.Id;

        // Prefer an available seat, then quickest arrival. After saturation,
        // distribute the next wave by capacity and use arrival time as a tie
        // breaker. Exact ties retain an existing reservation, then index order.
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
        if (count == 0 && (QueueAtDispatch == 0 || !_banks.Values.Any(b => b.Cars.Count > 1))) return;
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
            {
                // Approaches are physical walks. Only reconsider a waiting
                // passenger among cars sharing the same bank and doorway.
                if (j.State == JourneyState.Waiting && bank.Cars.Count > 1 && bank.Cars.Values.Any(other =>
                    other != car && other.X == car.X && other.Passengers.Count < bank.Definition.Capacity &&
                    !IsUnavailable(bank, other) && ServesHall(other, car.X, leg.FromFloor, leg.ToFloor)))
                    requests.Add(j);
                else Reserve(car, leg);
            }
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

        void Reserve(Car car, RouteLeg hall)
        {
            if (!reserved.TryGetValue(car, out var r)) reserved[car] = r = new();
            r.Add(hall);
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
                if (j.AssignedCarId.HasValue && (candidate.BankId != leg.BankId || candidate.Car.X != j.X)) continue;
                reserved.TryGetValue(candidate.Car, out var queue);
                int committed = candidate.RidersAtPickup + (queue?.Count ?? 0);
                if (committed < candidate.Capacity && candidate.BankId == leg.BankId) availableHere = true;
                long ticks = candidate.Ticks;
                if (queue != null)
                {
                    var d = candidate.Bank.Definition;
                    // Requests in the same direction can share a departure. A
                    // conflicting older queue has to be picked up and served first.
                    if (queue.Pickup != key.From || Math.Sign(queue.Exit - queue.Pickup) != Math.Sign(key.To - key.From))
                        ticks += Travel(d, queue.Pickup, queue.Exit) + Travel(d, queue.Exit, key.From);
                }
                var offer = candidate with { Ticks = ticks };
                if (!offer.BetterThan(selected, committed, load) &&
                    !(j.AssignedCarId == offer.Car.Id && offer.Ticks == selected.Ticks && committed == load)) continue;
                selected = offer;
                load = committed;
            }
            if (selected.Car == null) return;
            if (firstPass && !availableHere)
            {
                excess.Add(j);
                return;
            }
            Reserve(selected.Car, leg);
            if (j.AssignedCarId != selected.Car.Id) CommitHallCall(j, selected.BankId, selected.Car);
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
            long ticks = ArrivalEstimate(bank.Definition, car, call, out int riders);
            candidates.Add(new(bank, car, ticks, riders));
        }
        return [.. candidates];
    }

    private static int Travel(BankDefinition d, int from, int to) =>
        from == to ? 0 : Math.Abs(to - from) * d.TravelTicksPerFloor + d.DoorTicks * 2 + 2;

    private long ArrivalEstimate(BankDefinition d, Car car, HallRequest call, out int riders)
    {
        long pickup = car.Timer;
        int floor = car.State == CarState.Traveling ? car.TargetFloor : car.Floor;
        riders = car.Passengers.Count;
        if (car.Passengers.Count != 0)
        {
            // The car cannot reverse before the furthest committed exit.
            int last = floor;
            int through = 0;
            foreach (long person in car.Passengers)
            {
                int destination = _journeys[person].CurrentLeg!.ToFloor;
                if (Math.Abs(destination - floor) > Math.Abs(last - floor)) last = destination;
                if ((destination - call.From) * car.Direction > 0) through++;
            }
            // Seats vacated on this landing are available before boarding.
            if (through >= d.Capacity || through > 0 && Math.Sign(call.To - call.From) != car.Direction
                || (call.From - floor) * car.Direction < 0)
            {
                pickup += Travel(d, floor, last);
                floor = last;
            }
            else riders = through;
        }
        pickup += Travel(d, floor, call.From);
        if (floor == call.From)
            pickup += car.State switch
            {
                CarState.Boarding or CarState.Closing => 0,
                CarState.Unloading => 1,
                CarState.Opening => 2,
                _ => d.DoorTicks + 2
            };
        long approach = Math.Abs(call.X - car.X) * _ruleset.WalkTicksPerBay;
        return Math.Max(approach, pickup) + Travel(d, call.From, call.To) + approach;
    }
}
