namespace VerticalDistrict.Core.Transport;

public sealed partial class TransportSystem
{
    private TransportSystem[] _readers = [];
    private List<Journey>? _arrivals;
    internal int TrafficWork { get; private set; }

    // Called on the simulation thread. Until the batch joins, each assigned
    // reader has exclusive access to its path, landing and corridor caches.
    // The returned contexts are for queries only. They hold no passenger data.
    internal TransportSystem[] RouteReaders(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
        if (_readers.Length < count || _readers[0]._topologyVersion != _topologyVersion
            || _readers[0]._world.TopologyVersion != _world.TopologyVersion)
        {
            _readers = new TransportSystem[count];
            for (int i = 0; i < count; i++)
                _readers[i] = new TransportSystem(this, _world.ForkForSimulation(), routesOnly: true);
        }
        for (int i = 0; i < count; i++) _readers[i].CurrentTick = CurrentTick;
        return _readers;
    }

    private readonly record struct JourneyEffect(long? Crossing = null, bool Abandoned = false);

    // Return the number of unassigned hall calls to size the next batch
    // without scanning every person again.
    private int AdvanceJourneys()
    {
        // Decrementing timers is cheaper than dispatching a task. Group only
        // arrivals, changed paths and expiring calls, in stable person ID order.
        var work = TowerWorkers.Count > 1 && _journeys.Count >= 16 ? _arrivals ??= [] : null;
        int replans = 0, calls = 0;
        TrafficWork = 0;
        foreach (var journey in _journeys.Values)
        {
            TrafficWork += journey.State switch
            {
                JourneyState.Waiting => 2,
                JourneyState.Walking or JourneyState.Riding or JourneyState.Unreachable => 1,
                _ => 0
            };
            if (journey.HeldAtVersion == _topologyVersion) continue;
            bool stale = journey.RouteVersion != _topologyVersion;
            if (journey.State == JourneyState.Walking)
            {
                if (--journey.RemainingTicks > 0) continue;
            }
            else if (journey.State == JourneyState.Waiting)
            {
                if (!stale && !WaitExpired(journey))
                {
                    if (journey.AssignedCarId == null) calls++;
                    continue;
                }
            }
            else if (journey.State != JourneyState.Unreachable || !stale) continue;

            if (work == null)
            {
                ApplyJourneyEffect(journey, AdvanceJourney(journey));
                if (journey.State == JourneyState.Waiting && journey.AssignedCarId == null) calls++;
            }
            else
            {
                if (stale) replans++;
                work.Add(journey);
            }
        }
        if (work == null || work.Count == 0) return calls;
        int chunks = Math.Min(TowerWorkers.Count, Math.Max(replans / 8, work.Count / 32));
        var effects = chunks < 2 ? null : AdvanceInParallel(work, chunks);
        for (int i = 0; i < work.Count; i++)
        {
            var journey = work[i];
            ApplyJourneyEffect(journey, effects == null ? AdvanceJourney(journey) : effects[i]);
            if (journey.State == JourneyState.Waiting && journey.AssignedCarId == null) calls++;
        }
        work.Clear();
        return calls;
    }

    private JourneyEffect[] AdvanceInParallel(List<Journey> work, int chunks)
    {
        // Every slot is a distinct passenger. No reader looks at any other
        // passenger, writes the shared ledger, or invokes an event handler.
        var readers = RouteReaders(chunks);
        var effects = new JourneyEffect[work.Count];
        TowerWorkers.For(chunks, chunk =>
        {
            int end = (chunk + 1) * work.Count / chunks;
            for (int i = chunk * work.Count / chunks; i < end; i++)
                effects[i] = readers[chunk].AdvanceJourney(work[i]);
        }, minimumBatch: 1);
        return effects;
    }

    private JourneyEffect AdvanceJourney(Journey journey)
    {
        if (journey.State == JourneyState.Unreachable) Replan(journey);
        else if (journey.State == JourneyState.Waiting)
        {
            if (journey.RouteVersion != _topologyVersion) Replan(journey);
            if (journey.State == JourneyState.Waiting && WaitExpired(journey))
            {
                journey.TotalWaitTicks += (int)(CurrentTick - journey.WaitSinceTick);
                journey.ResumedAtTick = null;
                journey.State = JourneyState.Abandoned;
                journey.AssignedCarId = null;
                return new(Abandoned: true);
            }
        }
        else
        {
            var leg = journey.CurrentLeg!;
            journey.Floor = leg.ToFloor;
            journey.X = leg.ToX;
            journey.LegIndex++;
            var crossing = DeckFor(leg);
            if (leg.Kind == RouteKind.Stair) journey.LegacyTraversalAdmission = false;
            if (journey.RouteVersion != _topologyVersion)
            {
                if (leg.Kind == RouteKind.Stair && ContinueClosedStack(journey, leg)) return default;
                // At the reached shaft, retain the committed hall request and its age
                // before validating it against topology changes made during the walk.
                if (journey.AssignedCarId != null && journey.CurrentLeg is { Kind: RouteKind.Elevator }) BeginLeg(journey);
                Replan(journey);
            }
            else BeginLeg(journey);
            return new(crossing);
        }
        return default;
    }

    private void ApplyJourneyEffect(Journey journey, JourneyEffect effect)
    {
        ObserveOutcome(journey);
        if (effect.Crossing is long deck) _world.RecordSkyCrossing(deck);
        if (!effect.Abandoned) return;
        _abandoned++;
        TrafficObserved?.Invoke(TrafficEvent.Abandoned, journey.PersonId, journey.Floor, 0);
    }

    private List<(Journey, Car)>[]? ScoreIndependentBanks(int calls)
    {
        int chunks = Math.Min(TowerWorkers.Count, Math.Min(_banks.Count, calls / 8));
        if (chunks < 2) return null;
        // A rider leaving one car may immediately queue for a later bank.
        // On those ticks interleave dispatch and alighting in the original order.
        foreach (var bank in _banks.Values)
        foreach (var car in bank.Cars.Values)
            if (car.Timer <= 1 && car.Passengers.Count > 0 && (car.State == CarState.Unloading
                || car.State == CarState.Traveling && HighCapacityLift.IsLarge(bank.Definition.TypeId))) return null;
        return ScoreInParallel(chunks);
    }

    private List<(Journey, Car)>[] ScoreInParallel(int chunks)
    {
        var banks = _banks.Values.ToArray();
        var readers = RouteReaders(chunks);
        var proposals = new List<(Journey, Car)>[banks.Length];
        TowerWorkers.For(chunks, chunk =>
        {
            int end = (chunk + 1) * banks.Length / chunks;
            for (int i = chunk * banks.Length / chunks; i < end; i++)
                proposals[i] = ScoreBank(banks[i], readers[chunk]);
        }, minimumBatch: 1);
        return proposals;
    }

    private List<(Journey, Car)> ScoreBank(Bank bank, TransportSystem reader)
    {
        var proposals = new List<(Journey, Car)>();
        var available = bank.Cars.Values.Where(car => !car.RejectingCalls && !IsUnavailable(bank, car)).ToArray();
        if (available.Length == 0) return proposals;
        var reserved = available.ToDictionary(c => c.Id, _ => 0);
        foreach (var j in AssignedOrWaiting(bank.Definition.Id))
            if (j.AssignedCarId is int id && reserved.ContainsKey(id)) reserved[id]++;
        foreach (var journey in Waiting(bank.Definition.Id)
            .Where(j => !j.HeldAtVersion.HasValue && j.AssignedCarId == null && reader.CanEnterElevator(j, j.CurrentLeg!, bank))
            .OrderBy(j => j.WaitSinceTick).ThenBy(j => j.PersonId))
        {
            var leg = journey.CurrentLeg!;
            var car = available.Where(c => reader.ServesHall(c, leg.FromX, leg.FromFloor, leg.ToFloor))
                .OrderBy(c => PickupEstimate(bank, c, journey, reserved[c.Id])).ThenBy(c => c.Id).First();
            reserved[car.Id]++;
            proposals.Add((journey, car));
        }
        return proposals;
    }
}
