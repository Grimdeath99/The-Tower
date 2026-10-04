namespace VerticalDistrict.Core.Transport;

/// <summary>Logical channels are independent of the renderer's decoration bounds.</summary>
public enum PlacementChannel { StructuralSupport, TenantRoom, TransportInstallation, Landing }
public sealed record PlacementFootprint(PlacementChannel Channel, int X, int Floor, int Width, int Height);

public sealed partial class TransportSystem
{
    private static TransportFamily Family(BankDefinition bank) => bank.ServiceOnly ? TransportFamily.ServiceElevator : TransportFamily.PublicElevator;
    private static TransportFamily Family(StairDefinition connection) => connection.Direction == 0 ? TransportFamily.Stair : TransportFamily.Escalator;
    private static int[] LandingsFor(BankDefinition bank) => bank.Landings ?? Enumerable.Range(bank.MinFloor, bank.MaxFloor - bank.MinFloor + 1).ToArray();

    public IReadOnlyList<PlacementFootprint> FootprintsFor(StairDefinition connection)
    {
        var rule = _ruleset.PlacementFor(Family(connection));
        return [new(PlacementChannel.StructuralSupport, connection.X, connection.LowerFloor, rule.WidthBays, 2),
            new(PlacementChannel.TransportInstallation, connection.X, connection.LowerFloor, rule.WidthBays, 2),
            new(PlacementChannel.Landing, connection.X - rule.HorizontalClearanceBays, connection.LowerFloor,
                rule.WidthBays + 2 * rule.HorizontalClearanceBays, 2)];
    }
    public IReadOnlyList<PlacementFootprint> FootprintsFor(BankDefinition bank)
    {
        var rule = _ruleset.PlacementFor(Family(bank));
        return ShaftDefinitions(bank).Select(lane => lane.X).Distinct().SelectMany(x =>
            new[] { new PlacementFootprint(PlacementChannel.StructuralSupport, x, bank.MinFloor, rule.WidthBays, bank.MaxFloor - bank.MinFloor + 1),
                new PlacementFootprint(PlacementChannel.TransportInstallation, x, bank.MinFloor, rule.WidthBays, bank.MaxFloor - bank.MinFloor + 1) }
            .Concat(LandingsFor(bank).Select(floor => new PlacementFootprint(PlacementChannel.Landing,
                x - rule.HorizontalClearanceBays, floor, rule.WidthBays + 2 * rule.HorizontalClearanceBays, 1)))).ToArray();
    }

    /// <summary>Tenant/transport compatibility only; the world remains responsible for room/room and slab validation.</summary>
    public CommandResult ValidateRoomFootprint(int x, int floor, int width, int height)
    {
        if (width <= 0 || height <= 0 || x < 0 || x > ConstructionWorld.Width - width
            || floor < ConstructionWorld.MinFloor || floor > ConstructionWorld.MaxFloor - height + 1)
            return Fail("Room footprint is outside supported building bounds.");
        var room = new PlacementFootprint(PlacementChannel.TenantRoom, x, floor, width, height);
        if (_banks.Values.Any(bank => !_ruleset.PlacementFor(Family(bank.Definition)).AllowsRooms
                && FootprintsFor(bank.Definition).Any(part => Intersects(room, part)))
            || _stairs.Any(stair => !_ruleset.PlacementFor(Family(stair)).AllowsRooms
                && FootprintsFor(stair).Any(part => Intersects(room, part))))
            return Fail("This transport family's placement rule requires room-free installation and landing space.");
        return Ok("Room and transport placement channels are compatible.");
    }

    public CommandResult ValidateStair(int lowerFloor, int x, long costMinor = 0)
        => ValidateVerticalConnection(new(lowerFloor, x), costMinor);
    public CommandResult ValidateEscalator(int lowerFloor, int x, int direction, long costMinor = 0)
        => direction is not (-1 or 1) ? Fail("An escalator direction must be +1 (up) or -1 (down).")
            : ValidateVerticalConnection(new(lowerFloor, x, direction), costMinor);
    public CommandResult ValidateVerticalConnection(StairDefinition connection, long costMinor = 0)
    {
        if (connection is null || connection.Direction is < -1 or > 1
            || connection.LowerFloor < ConstructionWorld.MinFloor || connection.LowerFloor >= ConstructionWorld.MaxFloor)
            return Fail("Stairs and escalators need a valid complete adjacent-floor unit.");
        var family = Family(connection); var rule = _ruleset.PlacementFor(family);
        var footprints = FootprintsFor(connection);
        var support = ValidateSupport(footprints, rule.AllowsRooms);
        if (!support.Success) return support;
        if (_banks.Values.Any(bank => Conflict(footprints, FootprintsFor(bank.Definition))))
            return Fail("The complete connection or its landing clearance intersects an elevator installation.");
        foreach (var other in _stairs)
        {
            var sharing = rule.SharesAdjacentLandings && _ruleset.PlacementFor(Family(other)).SharesAdjacentLandings
                && family == Family(other) && connection.X == other.X && Math.Abs(connection.LowerFloor - other.LowerFloor) == 1;
            if (!sharing && Conflict(footprints, FootprintsFor(other)))
                return Fail("The complete connection or its landing clearance intersects another transport unit.");
        }
        return ValidateConstructionCharge(costMinor, "Complete adjacent-floor transport unit is valid.");
    }
    public CommandResult ValidateRemoveStair(int lowerFloor, int x)
    {
        if (!_stairs.Any(stair => stair.LowerFloor == lowerFloor && stair.X == x))
            return Fail("No stairs or escalator exist at this bay and lower floor.");
        if (_journeys.Values.Any(j => j.State == JourneyState.Walking && j.CurrentLeg is { Kind: RouteKind.Stair } leg
            && Math.Min(leg.FromFloor, leg.ToFloor) == lowerFloor && leg.FromX == x))
            return Fail("Wait for people on this connection to reach the next floor.");
        return ValidateTopologyChange("Transport connection can be removed.");
    }
    public CommandResult ValidateInstallBank(BankDefinition definition, long costMinor = 0)
    {
        var valid = ValidateBank(definition);
        return valid.Success ? ValidateConstructionCharge(costMinor, "Elevator installation is valid.") : valid;
    }
    public CommandResult ValidateRemoveBank(int bankId, bool recover = false)
    {
        if (!_banks.TryGetValue(bankId, out var bank)) return Fail("Bank does not exist.");
        if (bank.Cars.Values.Any(car => car.State == CarState.Traveling)) return Fail("Wait for every car to reach a floor before removing the bank.");
        if (!recover && (bank.Cars.Values.Any(car => car.Passengers.Count != 0) || AssignedOrWaiting(bankId).Any()))
            return Fail("Bank has passengers; recover them explicitly before removing it.");
        return ValidateTopologyChange("Elevator installation can be removed.");
    }

    private CommandResult ValidateSupport(IReadOnlyList<PlacementFootprint> footprints, bool allowsRooms)
    {
        foreach (var part in footprints)
        {
            if (part.X < 0 || part.Width <= 0 || part.X > ConstructionWorld.Width - part.Width)
                return Fail("The installation and its configured landing clearance must fit inside the building.");
            for (var floor = part.Floor; floor < part.Floor + part.Height; floor++)
            {
                if (!_world.Floors.Contains(floor)) return Fail($"A structural floor slab is required on floor {floor}; construction does not add it automatically.");
                if (!allowsRooms && Enumerable.Range(part.X, part.Width).Any(x => HasRoom(x, floor)))
                    return Fail($"This transport family's placement rule requires room-free space on floor {floor}.");
            }
        }
        return Ok("Structural support and room compatibility are valid.");
    }
    private static bool Intersects(PlacementFootprint a, PlacementFootprint b)
        => a.X < b.X + b.Width && b.X < a.X + a.Width && a.Floor < b.Floor + b.Height && b.Floor < a.Floor + a.Height;
    private static bool Conflict(IReadOnlyList<PlacementFootprint> first, IReadOnlyList<PlacementFootprint> second)
        => first.Where(part => part.Channel != PlacementChannel.StructuralSupport)
            .Any(a => second.Where(part => part.Channel != PlacementChannel.StructuralSupport).Any(b => Intersects(a, b)));
    private CommandResult ValidateTopologyChange(string description)
        => _topologyVersion == int.MaxValue ? Fail("The transport topology counter is exhausted.") : Ok(description);
    private CommandResult ValidateConstructionCharge(long costMinor, string description)
    {
        var topology = ValidateTopologyChange(description); if (!topology.Success) return topology;
        if (costMinor < 0) return Fail("Construction cost cannot be negative.");
        if (costMinor > 0 && costMinor > _world.CashMinor) return new(false, "Insufficient construction funds.", costMinor);
        if (costMinor > 0)
        {
            var payment = _world.ValidateOperatingTransaction(-costMinor, CurrentTick, "Transport.Construction", null, description);
            if (!payment.Success) return payment with { CostMinor = costMinor };
        }
        return new(true, description, costMinor);
    }
}
