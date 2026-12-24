namespace VerticalDistrict.Core.Transport;

public sealed partial class TransportSystem
{
    /// <summary>
    /// The shortest final walk from a usable landing, independent of bank speed or
    /// expected wait. The boarding end must be reachable by the given activity.
    /// CanAccessAny shares its origin search across all candidate landings.
    /// </summary>
    public RouteLeg? NearestArrival(int fromFloor, int fromX, int floor, int x, TransportActivity activity)
    {
        if (!Enum.IsDefined(activity) || !EndpointsValid(fromFloor, fromX, floor, x)) return null;
        RouteLeg? nearest = null;
        // A service may be reached from a lift in the opposite wing. This is
        // only a distance preview. Live walkers still use explicit deck legs.
        var corridor = WalkableMask(floor);
        if (!_world.SkyWalkMask(floor).IsZero)
        {
            RefreshSkyPorts();
            foreach (var ((level, a), b) in _skyPorts)
                if (level == floor && a < b) corridor |= ConstructionWorld.SpanMask(a, b + 1);
        }
        bool Closer(int bay) => (nearest == null || Math.Abs(x - bay) < Math.Abs(x - nearest.ToX))
            && (ConstructionWorld.SpanMask(Math.Min(bay, x), Math.Max(bay, x) + 1) & ~corridor).IsZero;
        foreach (var stair in _stairs)
        {
            if (!StairOpen(stair)) continue;
            if (stair.LowerFloor != floor && stair.LowerFloor + 1 != floor) continue;
            int direction = stair.LowerFloor == floor ? -1 : 1;
            if (Closer(stair.X) && Allows(activity, stair) && _ruleset.CanTraverse(stair, direction)
                && CanAccessAny(fromFloor, fromX, stair.X, [floor - direction], activity))
                nearest = new(RouteKind.Stair, floor - direction, stair.X, floor, stair.X);
        }
        foreach (var bank in _banks.Values)
        {
            if (!Allows(activity, bank) || !bank.Definition.Stops.Contains(floor)) continue;
            foreach (var bay in HallBays(bank))
            {
                if (!Closer(bay)) continue;
                foreach (var stop in bank.Definition.Stops)
                {
                    if (stop == floor || !HasServingCar(bank, bay, stop, floor)
                        || !CanAccessAny(fromFloor, fromX, bay, [stop], activity)) continue;
                    nearest = new(RouteKind.Elevator, stop, bay, floor, bay, bank.Definition.Id);
                    break;
                }
            }
        }
        return nearest;
    }

    private bool Allows(TransportActivity activity, Bank bank)
        => _ruleset.Allows(activity, bank.Definition.ServiceOnly ? TransportFamily.ServiceElevator : TransportFamily.PublicElevator);

    private bool Allows(TransportActivity activity, StairDefinition connection)
        => _ruleset.Allows(activity, connection.Direction == 0 ? TransportFamily.Stair : TransportFamily.Escalator);

    private bool ClosedSkyLanding(int floor, int bay) => !_world.SkyClosedMask(floor).IsZero
        && ((_world.SkyClosedMask(floor) >> bay) & 1) != 0;

    private bool StairOpen(StairDefinition link, bool ignoreAvailability = false) =>
        (ignoreAvailability || !link.PowerLost) && !ClosedSkyLanding(link.LowerFloor, link.X)
        && !ClosedSkyLanding(link.LowerFloor + 1, link.X);

    private StairDefinition? ConnectionFor(RouteLeg leg) => _stairs.FirstOrDefault(connection => connection.X == leg.FromX
        && connection.LowerFloor == Math.Min(leg.FromFloor, leg.ToFloor)
        && _ruleset.CanTraverse(connection, Math.Sign(leg.ToFloor - leg.FromFloor)));

    private int ConnectionTravelTicks(StairDefinition connection)
        => connection.Direction == 0 ? _ruleset.StairTravelTicks : _ruleset.EscalatorTravelTicks;

    private bool CanEnterElevator(Journey journey, RouteLeg leg, Bank bank)
        => Allows(journey.Activity, bank) && bank.Definition.Stops.Contains(leg.FromFloor)
            && bank.Definition.Stops.Contains(leg.ToFloor) && HasServingCar(bank, leg.FromX, leg.FromFloor, leg.ToFloor);
}
