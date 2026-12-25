namespace VerticalDistrict.Core.Transport;

/// <summary>Logical channels are independent of the renderer's decoration bounds.</summary>
public enum PlacementChannel { StructuralSupport, TenantRoom, TransportInstallation, Landing }
public sealed record PlacementFootprint(PlacementChannel Channel, int X, int Floor, int Width, int Height,
    int MinimumTransitGapBays = 0)
{
    // One flight rises one storey, but its upper landing also needs transit spacing.
    public int ClearanceHeight { get; init; } = Height;
}

public sealed partial class TransportSystem
{
    // The host game may reserve narrower spaces inside lobbies than a tenant footprint.
    internal Func<PlacementFootprint, bool>? ConflictsWithDecor { get; set; }

    internal bool OverlapsInstallation(int x, int floor, int width, int height)
    {
        var rect = new PlacementFootprint(PlacementChannel.TenantRoom, x, floor, width, height);
        return _banks.Values.Any(b => FootprintsFor(b.Definition).Any(part => Intersects(rect, part)))
            || _stairs.Any(s => FootprintsFor(s).Any(part => Intersects(rect, part)));
    }

    private static TransportFamily Family(BankDefinition bank) => bank.ServiceOnly ? TransportFamily.ServiceElevator : TransportFamily.PublicElevator;
    private static TransportFamily Family(int direction) => direction == 0 ? TransportFamily.Stair : TransportFamily.Escalator;
    private static TransportFamily Family(StairDefinition connection) => Family(connection.Direction);
    private int[] LandingsFor(BankDefinition bank) => bank.Landings ?? (HighCapacityLift.IsLarge(bank.TypeId)
        ? bank.Stops : Enumerable.Range(bank.MinFloor, bank.MaxFloor - bank.MinFloor + 1)
            .Where(floor => !CrossesLobbyVoid(bank, floor)).ToArray());

    // All cars in a bank share their possible stops. A sealed shaft can cross a tall hall,
    // but even a disabled landing needs a real surface for every car and its clearance.
    private bool CrossesLobbyVoid(BankDefinition bank, int floor)
    {
        if (_world.LobbyVoidMask(floor) == 0) return false;
        var family = Family(bank);
        var width = LaneWidth(bank);
        bool Crosses(int x) => CrossesLobbyVoid(x, floor, family, width);
        return Crosses(bank.X) || (bank.AdditionalShafts?.Any(s => s != null && Crosses(s.X)) ?? false);
    }

    public bool CrossesLobbyVoid(int x, int floor, TransportFamily family, int? widthBays = null)
    {
        var rule = _ruleset.PlacementFor(family);
        return (ConstructionWorld.SpanMask(x - rule.HorizontalClearanceBays,
            x + (widthBays ?? rule.WidthBays) + rule.HorizontalClearanceBays) & _world.LobbyVoidMask(floor)) != 0;
    }

    public int ConnectionWidth(StairDefinition connection) =>
        connection.LegacyNarrow ? 1 : _ruleset.PlacementFor(Family(connection)).WidthBays;

    public int LaneWidth(BankDefinition bank) =>
        HighCapacityLift.Find(bank.TypeId)?.Width ?? _ruleset.PlacementFor(Family(bank)).WidthBays;

    private bool BankCoversBay(Bank bank, int x)
    {
        // A removed high-capacity car leaves its lane and roof drive in place.
        var d = bank.Definition;
        int width = LaneWidth(d);
        if (x >= d.X && x < d.X + width) return true;
        foreach (var shaft in d.AdditionalShafts ?? [])
            if (x >= shaft.X && x < shaft.X + width) return true;
        return false;
    }

    private bool BankOccupies(Bank bank, int x, int floor) =>
        floor >= bank.Definition.MinFloor && floor <= bank.Definition.MaxFloor && BankCoversBay(bank, x);

    /// <summary>Inspect the automatic drive above each shaft. It never occupies a room or a landing.</summary>
    public BankView? MachineryAt(int x, int floor)
    {
        foreach (var bank in _banks.Values)
            if (bank.Definition.MachineryFloor == floor && BankCoversBay(bank, x)) return DescribeBank(bank);
        return null;
    }

    // The hammer queries the pointer every frame. Avoid building unrelated car,
    // passenger and bank snapshots just to determine which layer is under it.
    public BankView? BankAt(int x, int floor)
    {
        foreach (var bank in _banks.Values)
            if (BankOccupies(bank, x, floor)) return DescribeBank(bank);
        return null;
    }

    public StairDefinition? ConnectionAt(int x, int floor)
    {
        StairDefinition? below = null;
        foreach (var flight in _stairs)
        {
            if (floor < flight.LowerFloor || floor > flight.LowerFloor + 1 ||
                x < flight.X || x >= flight.X + ConnectionWidth(flight)) continue;
            if (floor == flight.LowerFloor) return flight;
            below ??= flight;
        }
        return below;
    }

    public IReadOnlyList<PlacementFootprint> FootprintsFor(StairDefinition connection)
    {
        var rule = _ruleset.PlacementFor(Family(connection));
        int width = ConnectionWidth(connection);
        return [new(PlacementChannel.StructuralSupport, connection.X, connection.LowerFloor, width, 2),
            new(PlacementChannel.TransportInstallation, connection.X, connection.LowerFloor, width, 1,
                rule.MinimumTransitGapBays) { ClearanceHeight = 2 },
            new(PlacementChannel.Landing, connection.X - rule.HorizontalClearanceBays, connection.LowerFloor,
                width + 2 * rule.HorizontalClearanceBays, 2)];
    }
    public IReadOnlyList<PlacementFootprint> FootprintsFor(BankDefinition bank)
    {
        var rule = _ruleset.PlacementFor(Family(bank));
        int width = LaneWidth(bank);
        int height = bank.MaxFloor - bank.MinFloor + 1;
        var landings = LandingsFor(bank);
        // A car may open a new door on a previously bypassed express level.
        // Reserve that clearance only at the lane actually serving the stop.
        _banks.TryGetValue(bank.Id, out var installed);
        IEnumerable<int> Doors(int x) => installed == null ? landings :
            landings.Union(installed.Cars.Values.Where(c => c.X == x).SelectMany(ReservedLandings));
        return ShaftDefinitions(bank).Select(lane => lane.X).Distinct().SelectMany(x =>
            new[] { new PlacementFootprint(PlacementChannel.StructuralSupport, x, bank.MinFloor, width, height),
                new PlacementFootprint(PlacementChannel.TransportInstallation, x, bank.MinFloor, width, height, rule.MinimumTransitGapBays) }
            .Concat(Doors(x).Select(floor => new PlacementFootprint(PlacementChannel.Landing,
                x - rule.HorizontalClearanceBays, floor, width + 2 * rule.HorizontalClearanceBays, 1)))).ToArray();
    }

    /// <summary>Tenant/transport compatibility only; the world remains responsible for room/room and slab validation.</summary>
    public CommandResult ValidateRoomFootprint(int x, int floor, int width, int height)
    {
        if (width <= 0 || height <= 0 || x < 0 || x > _world.SiteWidth - width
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
        if (CheckPermit?.Invoke(connection.Direction == 0 ? 1 : 2, connection.LowerFloor, connection.LowerFloor + 1) is { } issue)
            return Fail(issue);
        var family = Family(connection); var rule = _ruleset.PlacementFor(family);
        var footprints = FootprintsFor(connection);
        var support = ValidateSupport(footprints, rule.AllowsRooms, stair: connection);
        if (!support.Success) return support;
        foreach (var bank in _banks.Values)
            if (PlacementConflict(footprints, FootprintsFor(bank.Definition), "an elevator") is { } conflict) return conflict;
        foreach (var other in _stairs)
        {
            var sharing = rule.SharesAdjacentLandings && _ruleset.PlacementFor(Family(other)).SharesAdjacentLandings
                && family == Family(other) && connection.X == other.X && Math.Abs(connection.LowerFloor - other.LowerFloor) == 1;
            if (!sharing && PlacementConflict(footprints, FootprintsFor(other), "a stair or escalator") is { } conflict)
                return conflict;
        }
        return ValidateConstructionCharge(costMinor, "Complete adjacent-floor transport unit is valid.");
    }
    public CommandResult ValidateRemoveStair(int lowerFloor, int x)
    {
        var connection = _stairs.FirstOrDefault(stair => stair.LowerFloor == lowerFloor && stair.X == x);
        if (connection == null)
            return Fail("No stairs or escalator exist at this bay and lower floor.");
        if (_journeys.Values.Any(j => j.State == JourneyState.Walking && j.CurrentLeg is { Kind: RouteKind.Stair } leg
            && Math.Min(leg.FromFloor, leg.ToFloor) == lowerFloor && leg.FromX == x))
            return Fail("Wait for people on this connection to reach the next floor.");
        return TransferBlocker(connection: connection) ?? ValidateTopologyChange("Transport connection can be removed.");
    }
    public CommandResult ValidateInstallBank(BankDefinition definition, long costMinor = 0)
    {
        var valid = ValidateBank(definition);
        if (!valid.Success) return valid;
        if (HighCapacityLift.Find(definition.TypeId) is { } large)
        {
            if (CheckPermit == null && _world.Rank < 3)
                return Fail("High-capacity elevators require rank 3.");
            // Only a new bank must serve both ends. Extensions add disabled landings.
            if (definition.Stops[0] != definition.MinFloor || definition.Stops[^1] != definition.MaxFloor ||
                definition.Landings != null && !definition.Landings.SequenceEqual(definition.Stops))
                return Fail("Provide both end stops and landing doors only on served levels.");
            if (!large.Express && !definition.Stops.SequenceEqual(PrepareLargeBank(definition).Stops))
                return Fail("The all-stop bank must serve every available floor.");
            long price = large.CostMinor(definition.MinFloor, definition.MaxFloor, 1 + (definition.AdditionalShafts?.Length ?? 0), definition.CarsPerShaft);
            if (costMinor != 0 && costMinor != price) return new(false, "The bank price has changed. Check the current quote.", price);
            costMinor = price;
        }
        return ValidateConstructionCharge(costMinor, "Elevator installation is valid.");
    }
    public CommandResult ValidateRemoveBank(int bankId, bool recover = false)
    {
        if (!_banks.TryGetValue(bankId, out var bank)) return Fail("Bank does not exist.");
        if (HighCapacityLift.IsLarge(bank.Definition.TypeId))
        {
            if (bank.Cars.Values.Any(c => c.State is not (CarState.Idle or CarState.OutOfService)))
                return Fail("Wait for each car to finish its trip and stop before removing this bank.");
            recover = false;
        }
        if (bank.Cars.Values.Any(car => car.State == CarState.Traveling)
            || !recover && (bank.Cars.Values.Any(car => car.Passengers.Count != 0) || AssignedOrWaiting(bankId).Any()))
            return Fail(bank.OutOfService
                ? "Resume the clock until all cars have landed and passengers have cleared the bank."
                : "Bank in use. Choose Configure bank → Pause service, then let the cars land and passengers leave.");
        return TransferBlocker(bankId: bankId) ?? ValidateTopologyChange("Elevator installation can be removed.");
    }

    private CommandResult ValidateSupport(IReadOnlyList<PlacementFootprint> footprints, bool allowsRooms,
        bool shaft = false, StairDefinition? stair = null)
    {
        // Modern stairs and escalators carry their own landings in a tall lobby.
        // The landings cover only the flight width, never extra clearance bays.
        var treads = stair is { LegacyNarrow: false }
            ? ConstructionWorld.SpanMask(stair.X, stair.X + ConnectionWidth(stair)) : 0;
        foreach (var part in footprints)
        {
            if (part.X < 0 || part.Width <= 0 || part.X > _world.SiteWidth - part.Width)
                return Fail("The installation and its configured landing clearance must fit inside the building.");
            if (ConflictsWithDecor?.Invoke(part) == true)
                return Fail("Move the decoration out of the installation or landing first.");
            // Machinery is dedicated plant space. Protect it even when the
            // drive was installed before this shaft, stair or landing.
            if (_world.Rooms.Any(r => r.DefinitionId == "lift-machinery-room" &&
                r.Floor >= part.Floor && r.Floor < part.Floor + part.Height &&
                r.X < part.X + part.Width && r.X + _world.RoomWidth(r) > part.X))
                return Fail("Keep the Lift Service Workshop clear of transport and landing space.");
            var needed = ConstructionWorld.SpanMask(part.X, part.X + part.Width);
            for (var floor = part.Floor; floor < part.Floor + part.Height; floor++)
            {
                if ((needed & _world.SkyBridgeMask(floor)) != 0)
                    return Fail($"Keep the Skybridge deck clear on floor {floor}. Place transport inside a Sky Lobby.");
                if ((needed & _world.SuiteVoidMask(floor)) != 0)
                    return Fail("The Sky Suite salon is open to the gallery. Keep both bays clear.");
                // A paid slab enclosed by an atrium is no longer a landing.
                var missing = needed & ~_world.FloorMask(floor);
                var atrium = needed & _world.SkyVoidMask(floor);
                if (!(missing & atrium).IsZero && _world.SkyStructures.Any(s => !s.IsBridge && s.PendingRemoval
                    && floor > s.Floor && floor < s.Floor + s.Height && part.X < s.End && part.X + part.Width > s.X))
                    return Fail("Cancel Sky Lobby removal before installing transport through the opening.");
                missing |= atrium;
                var lobby = missing.IsZero ? 0 : _world.LobbyVoidMask(floor);
                missing &= ~(treads & lobby);
                if ((missing & lobby) != 0)
                {
                    if (!shaft || part.Channel == PlacementChannel.Landing)
                        return Fail($"Level {floor:00} is open lobby space. A landing needs a real floor.");
                    if (floor == part.Floor || floor == part.Floor + part.Height - 1)
                        return Fail("A shaft may pass through the lobby but must end on a supported floor.");
                    missing &= ~lobby;
                }
                if (missing != 0)
                {
                    var bays = part.Width == 1 ? $"bay {part.X + 1}" : $"bays {part.X + 1}–{part.X + part.Width}";
                    var level = floor < 0 ? $"B{-floor}" : floor == 0 ? "G" : floor.ToString("00");
                    var need = part.Channel == PlacementChannel.Landing ? "Landing clearance" : "Transport";
                    return Fail($"{need} requires a floor slab at {bays} on {level}. Extend the slab first.");
                }
                if (!allowsRooms && Enumerable.Range(part.X, part.Width).Any(x => HasRoom(x, floor)))
                    return Fail($"This transport family's placement rule requires room-free space on floor {floor}.");
            }
        }
        return Ok("Structural support and room compatibility are valid.");
    }
    private static bool Intersects(PlacementFootprint a, PlacementFootprint b)
        => a.X < b.X + b.Width && b.X < a.X + a.Width && a.Floor < b.Floor + b.Height && b.Floor < a.Floor + a.Height;
    // Distinct installations may share the same separating space. It is not a landing,
    // a room reservation or a requirement for an extra slab beyond a building edge.
    private static CommandResult? PlacementConflict(IReadOnlyList<PlacementFootprint> first,
        IReadOnlyList<PlacementFootprint> second, string neighbor)
    {
        foreach (var a in first)
        {
            if (a.Channel == PlacementChannel.StructuralSupport) continue;
            foreach (var b in second)
            {
                if (b.Channel == PlacementChannel.StructuralSupport || a.Floor >= b.Floor + b.ClearanceHeight || b.Floor >= a.Floor + a.ClearanceHeight)
                    continue;
                var floor = Math.Max(a.Floor, b.Floor);
                var gap = Math.Max(a.X - (b.X + b.Width), b.X - (a.X + a.Width));
                if (gap < 0) return Fail($"Installation or landing clearance overlaps {neighbor} on floor {floor}.");
                if (a.Channel != PlacementChannel.TransportInstallation || b.Channel != PlacementChannel.TransportInstallation)
                    continue;
                var required = Math.Max(a.MinimumTransitGapBays, b.MinimumTransitGapBays);
                if (gap < required)
                    return Fail($"Leave at least {required} {(required == 1 ? "bay" : "bays")} between transport installations on floor {floor}.");
            }
        }
        return null;
    }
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
