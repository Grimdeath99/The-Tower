namespace VerticalDistrict.Core.Transport;

public sealed partial class TransportSystem
{
    private bool Allows(TransportActivity activity, Bank bank)
        => _ruleset.Allows(activity, bank.Definition.ServiceOnly ? TransportFamily.ServiceElevator : TransportFamily.PublicElevator);

    private bool Allows(TransportActivity activity, StairDefinition connection)
        => _ruleset.Allows(activity, connection.Direction == 0 ? TransportFamily.Stair : TransportFamily.Escalator);

    private StairDefinition? ConnectionFor(RouteLeg leg) => _stairs.FirstOrDefault(connection => connection.X == leg.FromX
        && connection.LowerFloor == Math.Min(leg.FromFloor, leg.ToFloor)
        && (connection.Direction == 0 || connection.Direction == Math.Sign(leg.ToFloor - leg.FromFloor)));

    private int ConnectionTravelTicks(StairDefinition connection)
        => connection.Direction == 0 ? _ruleset.StairTravelTicks : _ruleset.EscalatorTravelTicks;

    private bool CanEnterElevator(Journey journey, RouteLeg leg, Bank bank)
        => Allows(journey.Activity, bank) && bank.Definition.Stops.Contains(leg.FromFloor)
            && bank.Definition.Stops.Contains(leg.ToFloor) && bank.Cars.Values.Any(car => !IsUnavailable(bank, car));
}
