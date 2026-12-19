namespace VerticalDistrict.Core.Transport;

public sealed partial class TransportSystem
{
    // Keep hypothetical reachability out of the passenger route cache. A new target or
    // either topology changing invalidates the last preview, even while the game is paused.
    private (int Topology, int WorldTopology, int BankId, StairDefinition? Connection)? _removalKey;
    private readonly Dictionary<(int, int, int, int, TransportActivity, bool), bool> _removalAccess = [];

    private bool CanFinishAfterRemoval(int floor, int x, Journey journey, int bankId, StairDefinition? connection)
    {
        var proposal = (_topologyVersion, _world.TopologyVersion, bankId, connection);
        if (_removalKey != proposal || _removalAccess.Count >= 4096)
        {
            _removalKey = proposal;
            _removalAccess.Clear();
        }
        var key = (floor, x, journey.DestinationFloor, journey.DestinationX, journey.Activity, journey.StepFree);
        if (_removalAccess.TryGetValue(key, out var cached)) return cached;
        var goal = (journey.DestinationFloor, journey.DestinationX);
        var reachable = SearchRoutes((floor, x), goal, journey.Activity, false, false, bankId, connection, journey.StepFree).ContainsKey(goal);
        _removalAccess[key] = reachable;
        return reachable;
    }

    private CommandResult? TransferBlocker(int bankId = 0, StairDefinition? connection = null)
    {
        // A walk across an intermediate landing can depend on a flight even if
        // the route uses a different vertical connection. Shared landings stay
        // available while another flight still carries them.
        bool LosesLanding(RouteLeg leg) => connection is { LegacyNarrow: false } && leg.Kind == RouteKind.Walk
            && !_world.LobbyVoidMask(leg.FromFloor).IsZero
            && (leg.FromFloor == connection.LowerFloor || leg.FromFloor == connection.LowerFloor + 1)
            && Math.Max(leg.FromX, leg.ToX) >= connection.X && Math.Min(leg.FromX, leg.ToX) < connection.X + ConnectionWidth(connection)
            && !HasCorridor(leg.FromFloor, leg.FromX, leg.ToX, connection);

        bool UsesTarget(RouteLeg leg) => connection == null
            ? leg.Kind == RouteKind.Elevator && leg.BankId == bankId
            : (leg.Kind == RouteKind.Stair && leg.FromX == connection.X
                && Math.Min(leg.FromFloor, leg.ToFloor) == connection.LowerFloor) || LosesLanding(leg);

        foreach (var journey in _journeys.Values)
        {
            if (journey.State is not (JourneyState.Riding or JourneyState.Walking or JourneyState.Waiting)
                || journey.CurrentLeg is not { } leg) continue;
            if (LosesLanding(leg))
                return Fail($"Wait for passenger #{journey.PersonId} to cross the landing.");
            // Explicit recovery handles this bank's own assignments. Ordinary removal
            // already rejects its riders and hall calls before checking other transfers.
            if (bankId != 0 && HallJourneyLeg(journey)?.BankId == bankId) continue;
            // An unassigned first approach still uses the normal walk-then-replan policy.
            if (leg.Kind == RouteKind.Walk && journey.AssignedCarId == null && journey.CompletedRides == 0
                && !journey.Route.Take(journey.LegIndex).Any(previous => previous.Kind == RouteKind.Stair)) continue;

            // Riders and walkers are committed through the next landing. A hall queue
            // can still choose a different route from its actual position.
            var floor = journey.State == JourneyState.Waiting ? journey.Floor : leg.ToFloor;
            var x = journey.State == JourneyState.Waiting ? journey.X : leg.ToX;
            if (floor == journey.DestinationFloor && x == journey.DestinationX) continue;
            // Reuse a current route. Several edits may occur before the next landing,
            // so re-check stale onward legs against the actual present-day network.
            var route = journey.RouteVersion == _topologyVersion && _observedWorldVersion == _world.TopologyVersion
                ? journey.Route.Skip(journey.LegIndex + 1)
                : FindRoute(floor, x, journey.DestinationFloor, journey.DestinationX, journey.Activity, stepFree: journey.StepFree);
            if (route == null || !route.Any(UsesTarget)) continue;
            if (!CanFinishAfterRemoval(floor, x, journey, bankId, connection))
                return Fail($"Passenger #{journey.PersonId} needs this transfer to reach floor {journey.DestinationFloor}. Wait for arrival or provide another route.");
        }
        return null;
    }
}
