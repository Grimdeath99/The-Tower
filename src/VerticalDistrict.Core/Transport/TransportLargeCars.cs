namespace VerticalDistrict.Core.Transport;

/// <summary>One tick per game second in the host. A different day length rounds every individual phase up.</summary>
public static class HighCapacityTiming
{
    private const int GameDay = 86_400;
    private static int Scale(int seconds, int ticksPerDay) =>
        checked((int)(((long)seconds * ticksPerDay + GameDay - 1) / GameDay));

    internal static int Travel(BankDefinition bank, int from, int to, int ticksPerDay = GameDay) =>
        Scale(Math.Abs(to - from) * bank.TravelTicksPerFloor, ticksPerDay);
    internal static int Dwell(BankDefinition bank, int ticksPerDay = GameDay) =>
        Scale(bank.DoorTicks, ticksPerDay);

    /// <summary>From boarding to alighting, excluding the hall queue and access walks.</summary>
    public static int TripTicks(BankDefinition bank, int from, int to, int ticksPerDay = GameDay) =>
        TripTicks(bank, bank.Stops, from, to, ticksPerDay);

    internal static int TripTicks(BankDefinition bank, int[] stops, int from, int to, int ticksPerDay = GameDay)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ticksPerDay);
        int start = Array.BinarySearch(stops, from);
        int end = Array.BinarySearch(stops, to);
        if (start < 0 || end < 0 || !HighCapacityLift.IsLarge(bank.TypeId))
            throw new ArgumentException("Choose two served stops of a high-capacity elevator.");
        int dwells = checked(Math.Abs(end - start) * Dwell(bank, ticksPerDay));
        // All distances are an integral number of native seconds. At scaled
        // day lengths the fractional time of each separate trip rounds up.
        if (ticksPerDay == GameDay) return dwells + Travel(bank, from, to);
        for (int i = Math.Min(start, end); i < Math.Max(start, end); i++)
            dwells = checked(dwells + Travel(bank, stops[i], stops[i + 1], ticksPerDay));
        return dwells;
    }
}

public sealed partial class TransportSystem
{
    // A union of stops locates halls, never a through ride. A single car must
    // cover both ends. Two cars with one common stop produce two separate legs.
    private int? RideCost(Bank bank, int hall, int from, int to, bool ignoreAvailability = false)
    {
        if (ClosedSkyLanding(from, hall) || ClosedSkyLanding(to, hall)) return null;
        var d = bank.Definition;
        int? best = null;
        foreach (var car in bank.Cars.Values)
        {
            if ((!ignoreAvailability && IsUnavailable(bank, car)) || !ServesHall(car, hall, from, to)) continue;
            if (!HighCapacityLift.IsLarge(d.TypeId))
                return Math.Abs(to - from) * d.TravelTicksPerFloor + 2 * d.DoorTicks + _ruleset.ExpectedElevatorWaitTicks;
            int cost = HighCapacityTiming.TripTicks(d, car.Stops, from, to);
            if (!best.HasValue || cost < best) best = cost;
        }
        return best;
    }

    private static int FullTrip(BankDefinition d, Car car) =>
        (car.Stops[^1] - car.Stops[0]) * d.TravelTicksPerFloor + (car.Stops.Length - 1) * d.DoorTicks;

    // A remote pickup or one full car must not exhaust the ordinary short-lift
    // timeout before a return trip is possible. This allowance belongs only to
    // the current hall queue. Persist the original patience for later transfers.
    private int HallPatience(Journey journey)
    {
        if (journey.State != JourneyState.Waiting || journey.CurrentLeg is not { } leg
            || !_banks.TryGetValue(leg.BankId, out var bank) || !HighCapacityLift.IsLarge(bank.Definition.TypeId))
            return journey.PatienceTicks;
        var d = bank.Definition;
        int trip = 0;
        foreach (var car in bank.Cars.Values)
            if (journey.AssignedCarId == car.Id || journey.AssignedCarId == null && ServesHall(car, leg.FromX, leg.FromFloor, leg.ToFloor))
                trip = Math.Max(trip, FullTrip(d, car));
        return Math.Max(journey.PatienceTicks, Math.Min(86_400, 2 * trip + d.DoorTicks + 1));
    }

    private bool WaitExpired(Journey journey)
    {
        if (journey.HeldAtVersion.HasValue) return false;
        long elapsed = CurrentTick - (journey.ResumedAtTick ?? journey.WaitSinceTick);
        return elapsed >= journey.PatienceTicks && elapsed >= HallPatience(journey);
    }

    // A continuous ride remains one passenger leg even while the car visits
    // intermediate stops. Only a final alighting increments CompletedRides.
    private void TickLargeCar(Bank bank, Car car)
    {
        if (car.State == CarState.OutOfService) return;
        var definition = bank.Definition;
        bool arrived = car.State == CarState.Traveling;
        if (arrived)
        {
            if (--car.Timer > 0) return;
            FinishSegment(bank, car);
            if (IsUnavailable(bank, car)) { ReleaseLargeCar(car); return; }
            UnloadRiders(car);
            car.State = CarState.Idle;
        }
        else if (car.State == CarState.Boarding)
        {
            // A hall call can disappear during the empty car's door cycle.
            if (--car.Timer > 0) return;
            if (car.Passengers.Count == 0 && !AssignedOrWaiting(definition.Id).Any(j => j.AssignedCarId == car.Id))
            {
                ParkCar(car, CarState.Idle);
                return;
            }
            car.TravelStartFloor = car.Floor;
            Phase(car, CarState.Traveling, HighCapacityTiming.Travel(definition, car.Floor, car.TargetFloor));
            return;
        }

        bool countCurrentTick = !arrived;
        if (car.Passengers.Count == 0)
        {
            var oldest = AssignedOrWaiting(definition.Id).Where(j => j.AssignedCarId == car.Id)
                .OrderBy(j => j.WaitSinceTick).ThenBy(j => j.PersonId).FirstOrDefault();
            if (oldest == null || oldest.Floor == car.Floor && oldest.State != JourneyState.Waiting)
            {
                ParkCar(car, CarState.Idle);
                return;
            }
            // A transfer from another car earlier in this same tick cannot
            // also use the elapsed tick toward its next departure.
            countCurrentTick &= oldest.WaitSinceTick < CurrentTick;
            car.Direction = Math.Sign(oldest.Floor - car.Floor);
        }
        BoardWaiting(bank, car);
        if (car.Direction == 0) { ParkCar(car, CarState.Idle); return; }
        int index = Array.BinarySearch(car.Stops, car.Floor);
        car.TargetFloor = car.Stops[index + car.Direction];
        Phase(car, CarState.Boarding, HighCapacityTiming.Dwell(definition));
        if (countCurrentTick) car.Timer--;
    }

    private static void ParkCar(Car car, CarState state)
    {
        car.TargetFloor = car.TravelStartFloor = car.Floor;
        car.Direction = 0;
        Phase(car, state, 0);
    }

    private void ReleaseLargeCar(Car car)
    {
        // Availability and the route cache already reflect the outage. Replan
        // from the real landing, including an alternate lane of this bank.
        ParkCar(car, CarState.OutOfService);
        foreach (long id in car.Passengers)
        {
            var journey = _journeys[id];
            if (journey.Floor != car.Floor)
            {
                TrafficObserved?.Invoke(TrafficEvent.CompletedRide, id, journey.Floor, 0);
                journey.CompletedRides = checked(journey.CompletedRides + 1);
            }
            journey.Floor = car.Floor;
            journey.X = car.X;
            journey.AssignedCarId = null;
            journey.LegacyTraversalAdmission = false;
            Replan(journey);
            ObserveOutcome(journey);
        }
        car.Passengers.Clear();
    }

    private long LargePickupEstimate(BankDefinition d, Car car, Journey call, int committed)
    {
        // Include all dwell phases on the way to pickup. An occupied lane
        // cannot reverse until its furthest onboard destination is served.
        int floor = car.State == CarState.Traveling ? car.TargetFloor : car.Floor;
        long estimate = car.Timer;
        if (car.State == CarState.Boarding)
        {
            estimate += HighCapacityTiming.Travel(d, floor, car.TargetFloor);
            floor = car.TargetFloor;
        }
        if (car.Passengers.Count > 0)
        {
            int destination = car.Passengers.Select(id => _journeys[id].CurrentLeg!.ToFloor)
                .MaxBy(f => Math.Abs(f - floor));
            if (committed >= d.Capacity || Math.Sign(call.CurrentLeg!.ToFloor - call.Floor) != car.Direction
                || (call.Floor - floor) * car.Direction < 0)
            {
                estimate += HighCapacityTiming.TripTicks(d, car.Stops, floor, destination);
                floor = destination;
            }
        }
        estimate += HighCapacityTiming.TripTicks(d, car.Stops, floor, call.Floor);
        long approach = Math.Abs(call.X - car.X) * _ruleset.WalkTicksPerBay;
        long cycles = committed / d.Capacity;
        return Math.Max(approach, estimate) + (committed % d.Capacity) * d.DoorTicks / d.Capacity
            + cycles * 2 * FullTrip(d, car);
    }
}
