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
    internal int QueueAtDispatch { get; private set; }
    private int AdvanceJourneys()
    {
        QueueAtDispatch = 0;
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
            if (journey.HeldAtVersion == _topologyVersion)
            {
                if (journey.State == JourneyState.Waiting) QueueAtDispatch++;
                continue;
            }
            bool stale = journey.RouteVersion != _topologyVersion;
            if (journey.State == JourneyState.Walking)
            {
                if (--journey.RemainingTicks > 0) continue;
            }
            else if (journey.State == JourneyState.Waiting)
            {
                if (!stale && !WaitExpired(journey))
                {
                    QueueAtDispatch++;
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
        if (journey.State == JourneyState.Waiting) QueueAtDispatch++;
        ObserveOutcome(journey);
        if (effect.Crossing is long deck) _world.RecordSkyCrossing(deck);
        if (!effect.Abandoned) return;
        _abandoned++;
        TrafficObserved?.Invoke(TrafficEvent.Abandoned, journey.PersonId, journey.Floor, 0);
    }
}
