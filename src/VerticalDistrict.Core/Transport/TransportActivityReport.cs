namespace VerticalDistrict.Core.Transport;

public sealed record ShaftActivity(int BankId, int ShaftId, int X, string TypeId, int Installed, int Operating,
    int Riders, int Capacity, int Waiting, long OldestSeconds, int[] Floors, int Kilowatts, int UnpoweredKw);
public sealed record TravelActivity(int Walking, int Stairs, int Escalators, int Riding, int Waiting,
    int Disconnected, long OldestSeconds, ShaftActivity[] Shafts);
public readonly record struct ElevatorWait(long PersonId, int BankId, int X, int Floor, int Direction, long Seconds);

public sealed partial class TransportSystem
{
    // A transfer can reverse direction. Both the cutaway and the inspector use
    // the current ride's landing and destination, never the final itinerary.
    public IEnumerable<ElevatorWait> ElevatorQueue()
    {
        foreach (var journey in _journeys.Values)
        {
            if (journey.State != JourneyState.Waiting || journey.CurrentLeg is not { } leg) continue;
            yield return new(journey.PersonId, leg.BankId, leg.FromX, leg.FromFloor,
                Math.Sign(leg.ToFloor - leg.FromFloor), Math.Max(0, CurrentTick - journey.WaitSinceTick));
        }
    }

    internal IEnumerable<int> PassengerStops(CarView car)
    {
        foreach (long person in car.PassengerIds)
            if (_journeys.TryGetValue(person, out var journey) && journey.CurrentLeg is { } leg)
                yield return leg.ToFloor;
    }

    internal bool IsTransferBoarding(long id, int previousRides) =>
        _journeys.TryGetValue(id, out var journey) && journey.CompletedRides > previousRides;

    // Read the same hall call and physical bay that dispatch owns. No second route
    // search and no cloned passenger routes are needed for a dashboard refresh.
    internal TravelActivity ReadTravelActivity()
    {
        int walk = 0, stairs = 0, escalators = 0, ride = 0, waiting = 0, disconnected = 0;
        long oldest = 0;
        var queues = new Dictionary<(int Bank, int X), (int Count, long Age)>();
        foreach (var j in _journeys.Values)
        {
            switch (j.State)
            {
                case JourneyState.Walking:
                    if (j.CurrentLeg is { Kind: RouteKind.Stair } leg)
                    {
                        if (ConnectionFor(leg) is { Direction: 0 }) stairs++;
                        else escalators++;
                    }
                    else walk++;
                    break;
                case JourneyState.Riding: ride++; break;
                case JourneyState.Waiting:
                    var hall = j.CurrentLeg!;
                    var key = (hall.BankId, hall.FromX);
                    var age = Math.Max(0, CurrentTick - j.WaitSinceTick);
                    var queue = queues.GetValueOrDefault(key);
                    queues[key] = (queue.Count + 1, Math.Max(queue.Age, age));
                    waiting++;
                    oldest = Math.Max(oldest, age);
                    break;
                case JourneyState.Unreachable: disconnected++; break;
            }
        }
        var rows = new List<ShaftActivity>();
        foreach (var bank in _banks.Values)
        {
            var definition = bank.Definition;
            var cars = bank.Cars.Values.ToLookup(c => c.ShaftId);
            foreach (var shaft in PhysicalShafts(definition))
            {
                var queue = queues.GetValueOrDefault((definition.Id, shaft.X));
                int installed = 0, operating = 0, riders = 0, demand = 0, lost = 0;
                var served = new SortedSet<int>();
                foreach (var car in cars[shaft.Id])
                {
                    installed++;
                    riders += car.Passengers.Count;
                    if (!bank.OutOfService && !car.OutOfService && car.NeedsDrive)
                    {
                        int kw = Feed(bank, car).Kilowatts;
                        demand += kw;
                        if (car.PowerLost) lost += kw;
                    }
                    if (car.RejectingCalls || IsUnavailable(bank, car)) continue;
                    operating++;
                    served.UnionWith(car.Stops);
                }
                rows.Add(new(definition.Id, shaft.Id, shaft.X, definition.TypeId, installed, operating, riders,
                    installed * definition.Capacity, queue.Count, queue.Age, [.. served], demand, lost));
            }
        }
        return new(walk, stairs, escalators, ride, waiting, disconnected, oldest, [.. rows]);
    }
}
