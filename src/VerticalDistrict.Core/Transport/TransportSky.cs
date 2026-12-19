namespace VerticalDistrict.Core.Transport;

public sealed partial class TransportSystem
{
    // A deck is a single walking leg between the two edge bays. It never
    // becomes floor coverage or a possible destination in the middle of a gap.
    private readonly Dictionary<(int Floor, int Left, int Right), long> _skyDecks = [];
    private readonly Dictionary<(int Floor, int X), int> _skyPorts = [];
    private (int Structure, int Transport, int Stairs)? _skyVersion;

    private void RefreshSkyPorts()
    {
        var version = (_world.TopologyVersion, _topologyVersion, _stairs.Count);
        if (_skyVersion == version) return;
        _skyDecks.Clear();
        _skyPorts.Clear();
        foreach (var span in _world.SkyStructures)
        {
            if (!span.IsBridge || span.WorkRemaining != 0) continue;
            int left = span.X - 1, right = span.End;
            _skyDecks[(span.Floor, left, right)] = span.Id;
            if (!SkyRouteOpen(span.Id)) continue;
            _skyPorts[(span.Floor, left)] = right;
            _skyPorts[(span.Floor, right)] = left;
        }
        _skyVersion = version;
    }

    // Keep an installed entrance usable when building in the opposite order.
    // A passing shaft can be enclosed, but a door opportunity (even disabled)
    // or an endpoint inside an upper void would be an unsupported landing.
    public bool CanOverlaySky(SkyStructure proposed)
    {
        if (proposed.IsBridge)
            return !OverlapsInstallation(proposed.X, proposed.Floor, proposed.Width, proposed.Height);
        if (!ValidateRoomFootprint(proposed.X, proposed.Floor, proposed.Width, proposed.Height).Success) return false;
        if (proposed.Height == 1) return true;
        var upper = new PlacementFootprint(PlacementChannel.TenantRoom, proposed.X, proposed.Floor + 1,
            proposed.Width, proposed.Height - 1);
        foreach (var bank in _banks.Values)
        foreach (var part in FootprintsFor(bank.Definition))
            if (Intersects(upper, part) && (part.Channel == PlacementChannel.Landing ||
                part.Floor > proposed.Floor || part.Floor + part.Height <= proposed.Floor + proposed.Height)) return false;
        foreach (var stair in _stairs)
        {
            var landing = FootprintsFor(stair).Single(p => p.Channel == PlacementChannel.Landing);
            if (!Intersects(upper, landing)) continue;
            if (stair.LegacyNarrow || Math.Max(landing.X, proposed.X) < stair.X ||
                Math.Min(landing.X + landing.Width, proposed.End) > stair.X + ConnectionWidth(stair)) return false;
        }
        return true;
    }

    // Removing a hall exposes its old paid floor coverage. Block only those
    // changes that would leave a shaft or a stair suspended over missing bays.
    public bool SkySupportRequired(SkyStructure existing, SkyStructure? replacement = null)
    {
        if (existing.IsBridge || existing.Height == 1) return false;
        var removed = ConstructionWorld.SpanMask(existing.X, existing.End);
        if (replacement != null) removed &= ~ConstructionWorld.SpanMask(replacement.X, replacement.End);
        for (int level = existing.Floor + 1; level < existing.Floor + existing.Height; level++)
            foreach (var (first, end) in ConstructionWorld.Runs(removed & ~_world.FloorMask(level)))
                if (OverlapsInstallation(first, level, end - first, 1)) return true;
        return false;
    }

    // Both landing surfaces must exist before construction. A hall can fill
    // its wing, so the public approach may be installed after the span.
    internal bool SkyLandingWalkable(long lobbyId) =>
        _world.SkyById(lobbyId) is { IsBridge: false, Open: true } hall
        && HasCorridor(hall.Floor, hall.X, hall.End - 1);

    // To admit passengers, the interior side must also join a corridor or public stop.
    public bool SkyLandingConnected(long lobbyId, bool rightEdge) =>
        _world.SkyById(lobbyId) is { IsBridge: false, Open: true } hall && SkyLandingConnected(hall, rightEdge);

    // Check an edited footprint before applying it, even when the hall is
    // manually closed. A shrink may itself expose the new connecting bay.
    public bool SkyLandingConnected(SkyStructure hall, bool rightEdge)
    {
        int inner = rightEdge ? hall.X - 1 : hall.End;
        if (CanStand(hall.Floor, inner) || _world.HasFloor(hall.Floor, inner)
            && _world.SkyAt(inner, hall.Floor)?.Id == hall.Id) return true;
        bool Inside(int x) => x >= hall.X && x < hall.End;
        return _banks.Values.Any(bank => Allows(TransportActivity.Public, bank)
            && bank.Definition.Stops.Contains(hall.Floor)
            && bank.Cars.Values.Any(car => Inside(car.X) && !IsUnavailable(bank, car)))
            || _stairs.Any(s => Inside(s.X) && (s.LowerFloor == hall.Floor || s.LowerFloor + 1 == hall.Floor)
                && Allows(TransportActivity.Public, s));
    }

    public bool SkyRouteOpen(long bridgeId) =>
        _world.SkyById(bridgeId) is { IsBridge: true } span && _world.SkyOpen(bridgeId)
        && SkyLandingConnected(span.LeftLobbyId, true) && SkyLandingConnected(span.RightLobbyId, false);

    private long? DeckFor(RouteLeg leg)
    {
        if (leg.Kind != RouteKind.Walk || _world.SkyStructures.Count == 0) return null;
        RefreshSkyPorts();
        return _skyDecks.TryGetValue((leg.FromFloor, Math.Min(leg.FromX, leg.ToX), Math.Max(leg.FromX, leg.ToX)), out long id)
            ? id : null;
    }

    public bool CrossingSkybridge(long personId) =>
        _journeys.TryGetValue(personId, out var journey) && journey.State == JourneyState.Walking
        && journey.CurrentLeg is { } walk && DeckFor(walk).HasValue;

    // People at a landing count in the hall until their feet enter the
    // gap. A person belongs to at most one rectangle at a time.
    public int SkyOccupancy(long id)
    {
        if (_world.SkyById(id) is not { } site) return 0;
        int count = 0;
        foreach (var journey in _journeys.Values)
        {
            if (journey.Floor != site.Floor || journey.State is not (JourneyState.Walking or JourneyState.Waiting)) continue;
            var (floor, x) = FootPosition(journey);
            if (floor == site.Floor && x >= site.X - .5 && x < site.End - .5) count++;
        }
        return count;
    }

    // Safe demolition must also wait for someone who has just committed to
    // the crossing but has not taken their first step onto the deck yet.
    public bool SkyBusy(long id) => _world.SkyById(id) is { } site && HasActiveWalk(site.X, site.Floor, site.Width, 1);

    public bool HasActiveWalk(int x, int floor, int width, int height) => _journeys.Values.Any(j =>
        j.Floor >= floor && j.Floor < floor + height && j.State == JourneyState.Walking
        && j.CurrentLeg is { Kind: RouteKind.Walk } walk
        && Math.Min(walk.FromX, walk.ToX) < x + width && Math.Max(walk.FromX, walk.ToX) >= x);

    private bool CanWalk(RouteLeg leg, bool committed = false)
    {
        if (HasCorridor(leg.FromFloor, leg.FromX, leg.ToX)) return true;
        if (_world.SkyStructures.Count == 0) return false;
        if (DeckFor(leg).HasValue)
            return committed || _skyPorts.TryGetValue((leg.FromFloor, leg.FromX), out int end) && end == leg.ToX;
        // Only a walker already inside a corridor at closure may finish it.
        if (!committed) return false;
        var needed = ConstructionWorld.SpanMask(Math.Min(leg.FromX, leg.ToX), Math.Max(leg.FromX, leg.ToX) + 1);
        var physical = WalkableMask(leg.FromFloor);
        foreach (var hall in _world.SkyStructures)
            if (hall.Floor == leg.FromFloor && !hall.IsBridge && !hall.Open)
                physical |= ConstructionWorld.SpanMask(hall.X, hall.End);
        return (physical & needed) == needed;
    }

    // A closure cannot strand a passenger midway through a two- or three-
    // storey run. Only the already planned continuation on the same aligned
    // installation may finish before a fresh route is calculated.
    private bool ContinueClosedStack(Journey journey, RouteLeg prior)
    {
        if (_world.SkyAt(journey.X, journey.Floor) is not { IsBridge: false, Open: false } hall
            || hall.Floor >= journey.Floor || journey.CurrentLeg is not { Kind: RouteKind.Stair } next
            || next.FromX != prior.ToX || next.ToFloor - next.FromFloor != prior.ToFloor - prior.FromFloor
            || ConnectionFor(next) is not { } link || !Allows(journey.Activity, link)) return false;
        BeginLeg(journey);
        return true;
    }

    // A crossing or elevator ride may finish on the closed side. Walk to the nearest safe
    // interior bay, then replan from there without admitting any new traffic.
    private bool LeaveClosedSkyLobby(Journey journey)
    {
        int floor = journey.Floor, x = journey.X;
        if (_world.SkyStructures.Count == 0 || _world.SkyAt(x, floor) is not { IsBridge: false, Open: false } hall
            || hall.Floor != floor) return false;
        int? exit = null;
        foreach (int side in new[] { -1, 1 })
        {
            int next = x + side;
            while (_world.HasFloor(floor, next) && _world.SkyAt(next, floor) is { IsBridge: false, Open: false } adjacent
                && adjacent.Floor == floor)
                next += side;
            if (CanStand(floor, next) && (!exit.HasValue || Math.Abs(next - x) < Math.Abs(exit.Value - x))) exit = next;
        }
        if (exit is not int bay) return false;
        var onward = FindRoute(floor, bay, journey.DestinationFloor, journey.DestinationX, journey.Activity,
            stepFree: journey.StepFree);
        journey.Route = [new(RouteKind.Walk, floor, x, floor, bay), .. onward ?? []];
        journey.LegIndex = 0;
        journey.RouteVersion = -1;
        journey.AssignedCarId = null;
        journey.State = JourneyState.Walking;
        journey.LegDuration = journey.RemainingTicks = Math.Abs(x - bay) * _ruleset.WalkTicksPerBay;
        return true;
    }

    // The safe exit is itself the temporary goal when the original
    // destination is unreachable. The next node always triggers a replan.
    private bool IsSkyExit(JourneySnapshot state) =>
        state is { State: JourneyState.Walking, RouteVersion: -1, Route: [{ Kind: RouteKind.Walk } exit] }
        && _world.SkyAt(exit.FromX, exit.FromFloor) is { IsBridge: false } hall && hall.Floor == exit.FromFloor
        && (exit.ToX < hall.X || exit.ToX >= hall.End) && _world.HasFloor(exit.ToFloor, exit.ToX);
}
