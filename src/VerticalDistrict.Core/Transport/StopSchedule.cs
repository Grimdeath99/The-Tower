using System.Text.Json.Serialization;

namespace VerticalDistrict.Core.Transport;

/// <summary>Passenger landings. At the simulation boundary all four arrays are copied and sorted.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record StopSchedule(
    [property: JsonRequired] int[] Morning,
    [property: JsonRequired] int[] Lunch,
    [property: JsonRequired] int[] Evening,
    [property: JsonRequired] int[] Night)
{
    public int[] For(StandbyPeriod period) => period switch
    {
        StandbyPeriod.Morning => Morning,
        StandbyPeriod.Lunch => Lunch,
        StandbyPeriod.Evening => Evening,
        StandbyPeriod.Night => Night,
        _ => throw new ArgumentOutOfRangeException(nameof(period))
    };

    public StopSchedule WithStops(StandbyPeriod period, int[] stops) => period switch
    {
        StandbyPeriod.Morning => this with { Morning = stops },
        StandbyPeriod.Lunch => this with { Lunch = stops },
        StandbyPeriod.Evening => this with { Evening = stops },
        StandbyPeriod.Night => this with { Night = stops },
        _ => throw new ArgumentOutOfRangeException(nameof(period))
    };

    internal StopSchedule Detached() => new(Morning.ToArray(), Lunch.ToArray(), Evening.ToArray(), Night.ToArray());
    internal StopSchedule Sorted() => new(Morning.Order().ToArray(), Lunch.Order().ToArray(),
        Evening.Order().ToArray(), Night.Order().ToArray());
}

public sealed partial class TransportSystem
{
    private static readonly StandbyPeriod[] Periods = Enum.GetValues<StandbyPeriod>();

    private static IEnumerable<int> ReservedLandings(Car car)
    {
        // A replaced timetable can still have an occupied car finishing an old leg.
        IEnumerable<int> landings = car.Stops;
        if (car.StopSchedule != null) landings = landings.Concat(Periods.SelectMany(car.StopSchedule.For));
        if (car.PendingStops != null) landings = landings.Concat(car.PendingStops);
        return car.Positioning ? landings.Append(car.Floor) : landings;
    }

    // A stranded person still owns their goal. Only the session's cancellation
    // policy uses these prospective routes. They are never exposed to dispatch.
    private TransportSystem[]? _scheduledNetworks;

    internal bool CanResumeOnSchedule(long personId)
    {
        if (!_journeys.TryGetValue(personId, out var j) || j.State != JourneyState.Unreachable) return false;
        if (_scheduledNetworks == null)
        {
            if (!_banks.Values.Any(b => b.Cars.Values.Any(c => c.StopSchedule != null || c.PendingStops != null || c.ServiceSchedule != null))) return false;
            _scheduledNetworks = Periods.Select(period =>
            {
                var network = new TransportSystem(_world, _ruleset, _clockOriginSeconds, _ticksPerDay);
                network._stairs.AddRange(_stairs);
                foreach (var (id, bank) in _banks)
                {
                    var copy = new Bank(bank);
                    foreach (var car in copy.Cars.Values)
                    {
                        car.Stops = car.PlannedStops(period);
                        car.ScheduledOff = car.ServiceSchedule?.For(period) == false;
                        car.Changing = false;
                    }
                    network._banks.Add(id, copy);
                }
                return network;
            }).ToArray();
        }
        foreach (var network in _scheduledNetworks)
            if (network.FindRoute(j.Floor, j.X, j.DestinationFloor, j.DestinationX, j.Activity, stepFree: j.StepFree) != null)
                return true;
        return false;
    }

    private static int ClosestStop(int[] stops, int floor)
    {
        int i = Array.BinarySearch(stops, floor);
        if (i >= 0) return floor;
        i = ~i;
        if (i == 0) return stops[0];
        if (i == stops.Length) return stops[^1];
        return floor - stops[i - 1] <= stops[i] - floor ? stops[i - 1] : stops[i];
    }

    private void ReleaseCarCalls(Bank bank, Car car, int[]? retainedStops = null)
    {
        // Preserve the physical walk and request age, releasing only the reservation.
        foreach (var j in AssignedOrWaiting(bank.Definition.Id).Where(j => j.AssignedCarId == car.Id))
        {
            int i = j.State == JourneyState.Walking ? j.LegIndex + 1 : j.LegIndex;
            if (retainedStops != null && retainedStops.Contains(j.Route[i].FromFloor)
                && retainedStops.Contains(j.Route[i].ToFloor)) continue;
            j.Route = j.Route.SetItem(i, j.Route[i] with { CarId = 0 });
            j.RejoiningQueue = j.State == JourneyState.Walking;
            j.AssignedCarId = null;
        }
    }

    private bool UpdateServiceHours(Bank bank, Car car, StandbyPeriod period)
    {
        bool off = car.ServiceSchedule?.For(period) == false;
        if (off == car.ScheduledOff) return false;
        car.ScheduledOff = off;
        if (off && !car.Changing) ReleaseCarCalls(bank, car);
        return true;
    }

    // Never change a moving target or the stops under a rider. Once the old ride
    // is clear we can publish at a common landing, or run one closed-door segment.
    private bool ReconcileService(Bank bank, Car car, int[] planned)
    {
        if (car.Positioning) return false;
        bool same = car.Stops.AsSpan().SequenceEqual(planned);
        if (same && !car.Changing) return false;
        if (same && car.State != CarState.Traveling && car.Passengers.Count == 0 && CarServes(car, car.Floor))
        {
            car.Changing = false;
            car.PendingStops = null;
            return true;
        }

        bool withdrawing = !car.Changing;
        if (withdrawing)
        {
            car.Changing = true;
            if (!car.ScheduledOff) ReleaseCarCalls(bank, car);
        }
        if (car.Passengers.Count != 0 || car.State == CarState.Traveling) return withdrawing;
        // Empty pickup calls may have been withdrawn partway through a door cycle.
        if (car.State is CarState.Opening or CarState.Unloading or CarState.Boarding or CarState.Closing) return withdrawing;
        bool offline = IsUnavailable(bank, car);
        ParkCar(car, offline ? CarState.OutOfService : CarState.Idle);
        int target = ClosestStop(planned, car.Floor);
        if (target == car.Floor)
        {
            car.Stops = planned;
            car.PendingStops = null;
            car.Changing = false;
            return true;
        }
        if (!offline && !car.ScheduledOff)
        {
            car.Stops = planned;
            car.Positioning = true;
            car.Direction = Math.Sign(target - car.Floor);
            car.TargetFloor = target;
            Phase(car, CarState.Traveling, Math.Abs(target - car.Floor) * bank.Definition.TravelTicksPerFloor);
        }
        return withdrawing;
    }

    private void TickChangingCar(Bank bank, Car car, StandbyPeriod period)
    {
        if (car.ScheduledOff && car.State is CarState.Idle or CarState.OutOfService) return;
        if (car.State == CarState.Traveling && car.Passengers.Count == 0)
        {
            if (--car.Timer > 0) return;
            FinishSegment(bank, car);
            car.Positioning = false;
            ParkCar(car, IsUnavailable(bank, car) ? CarState.OutOfService : CarState.Idle);
        }
        else TickCar(bank, car);
        if (car.Changing && ReconcileService(bank, car, car.PlannedStops(period))) Changed();
    }
}
