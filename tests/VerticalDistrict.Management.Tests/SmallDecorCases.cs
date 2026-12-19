using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;

public static partial class Program
{
    private static void SmallDecorAccess()
    {
        var game = new GameSession(Catalog, Rules, Locations, sandbox: true);
        Succeed(game.BuildLobby(0, 0, 8, 1));
        Succeed(game.BuildFloorSpan(1, 0, 24));
        void RejectFloor(int floor)
        {
            string before = game.Serialize();
            Check(!game.ValidateRoom("fern-bench", 10, floor).Success && !game.BuildRoom("fern-bench", 10, floor).Success &&
                game.Serialize() == before, "A rejected placement changed the tower.");
        }
        RejectFloor(1);
        Succeed(game.Transport.BuildEscalator(0, 18, 1, Rules.EscalatorCostMinor));
        Succeed(game.ValidateRoom("fern-bench", 10, 1));
        Succeed(game.Transport.BuildStair(0, 11, Rules.StairCostMinor));
        long bench = Build(game, "fern-bench", 10, 1);
        Check(game.IsAccessible(bench) && game.Transport.Occupies(11, 1), "The two-bay bench displaced a landing.");
        Succeed(game.Transport.RemoveStair(0, 11));
        Check(game.IsAccessible(bench), "The remaining escalator did not provide a return route.");
        Succeed(game.Transport.RemoveStair(0, 18));
        game.Advance(GameSession.DecorFittingSeconds);
        Check(!game.DecorUseFor(bench).Open, "A disconnected amenity stayed open.");
        int remaining = game.UtilityCapacity - game.World.Rooms.Count;
        for (int i = 0; i < remaining; i++) Build(game, "clock-niche", 20 + i, 0);
        RejectFloor(0);
    }

    private static void SmallDecorInstallation()
    {
        var game = DecorOfficeBlock();
        // Start just before the workers' break window so admission is otherwise possible.
        game.Advance(8 * 3600 + 10 * 60 - game.ClockOriginSeconds - 1);
        long first = Build(game, "bonsai-nook", 26, 0);
        Check(game.PresentationFor(first).State == RoomVisualState.Construction && game.FittingDecor(first),
            "The worksite opened immediately.");
        game.Advance(GameSession.DecorFittingSeconds / 2);
        long second = Build(game, "bonsai-nook", 27, 0);
        string saved = game.Serialize();
        game = Restore(game);
        double? Phase(long id) => game.DecorFittingProgress(game.PresentationFor(id).Room);
        Check(game.Serialize() == saved && Phase(first) == .5 && Phase(second) == 0,
            "Independent construction clocks changed across a save.");
        game.Advance(GameSession.DecorFittingSeconds / 2 - 1);
        Check(game.DecorUseFor(first) is { Open: false, Visits: 0, Occupied: 0, Reserved: 0 },
            "Visitors arrived or reserved before the installation finished.");
        game.Step();
        Check(Phase(first) == null && Phase(second) == .5 && game.DecorUseFor(first).Open,
            "Completing one installation changed another.");
        Until(game, () => game.DecorUseFor(first).Visits > 0, 600, "Completed Bonsai Nook was unusable.");
    }

    private static void SmallDecorViewers()
    {
        var game = DecorOfficeBlock();
        long id = Build(game, "jellyfish-tank", 26, 0);
        Until(game, () => game.DecorUseFor(id).Reserved > 0, 1800, "No one reserved a viewing spot.");
        Check(game.DecorUseFor(id) is { Occupied: 0, Seated: 0, Visits: 0 }, "A reservation counted as attendance.");
        var incoming = Restore(game);
        Succeed(incoming.SetOpen(id, false));
        Check(Restore(incoming).DecorUseFor(id) is { Reserved: 0, Occupied: 0, Visits: 0 },
            "Closing the tank kept a pending reservation.");
        game = Restore(game);
        Until(game, () => game.DecorUseFor(id).Occupied == 2, 900, "The second viewer could not use the tank.");
        var use = game.DecorUseFor(id);
        var pair = game.PresentationFor(id).Occupants;
        Check(use is { Occupied: 2, Seated: 0, Reserved: 0, AvailableSeats: 0 } &&
            pair.Select(p => game.DecorMarkerFor(p.Id)!.Index).Order().SequenceEqual(new[] { 0, 1 }),
            "The tank reused a marker or created a chair.");
        var damaged = JsonNode.Parse(game.Serialize())!;
        var active = damaged["population"]!["outings"]!.AsArray().First(o => o!["decor"] != null);
        active!["decor"]!["index"] = 2;
        try { GameSession.Deserialize(Catalog, Rules, Locations, damaged.ToJsonString()); throw new InvalidOperationException("Accepted a third tank marker."); }
        catch (SaveValidationException) { }
        for (int t = 0; t < 600; t++)
        {
            game.Step();
            use = game.DecorUseFor(id);
            Check(use.Occupied + use.Reserved <= 2 && use.Seated == 0, "A third visitor claimed an occupied place.");
        }
        Check(game.DecorUseFor(id).Visits > 2, "Departed guests did not release their markers.");
    }

    private static void SmallDecorSeats()
    {
        var game = DecorOfficeBlock();
        long reading = Build(game, "reading-seat", 26, 0);
        long velvet = Build(game, "velvet-seat", 27, 0);
        Until(game, () => game.DecorUseFor(reading).Seated == 1 && game.DecorUseFor(velvet).Seated == 1,
            1800, "Two readers failed to share the two rooms.");
        game = Restore(game);
        var reader = game.PresentationFor(reading).Occupants.Single();
        var neighbor = game.PresentationFor(velvet).Occupants.Single();
        Check(reader.Id != neighbor.Id && game.DecorUseFor(reading) is { Occupied: 1, AvailableSeats: 0, Reserved: 0 } &&
            game.DecorMarkerFor(reader.Id) is { Seated: true, Index: 0 }, "An extra person shared a chair.");
        Succeed(game.DemolishRoom(reading, game.QuoteDemolition(reading)));
        game = Restore(game);
        Check(game.OutingFor(reader.Id) is { Returning: true, Decor: null } &&
            game.DecorMarkerFor(neighbor.Id)?.RoomId == velvet, "Demolition kept or displaced the wrong reservation.");
        Until(game, () => game.OutingFor(reader.Id) == null && game.OutingFor(neighbor.Id) == null, 600,
            "A reader did not return to work.");
        Check(game.People.Single(p => p.Id == reader.Id).Satisfaction == reader.Satisfaction &&
            game.People.Single(p => p.Id == neighbor.Id).Satisfaction == Math.Min(100, neighbor.Satisfaction + 3),
            "An interrupted visit paid a benefit or the completed visit paid incorrectly.");
    }

    private static void SmallDecorBills()
    {
        var game = DecorOfficeBlock();
        var cash = game.World.CashMinor;
        long sofa = Build(game, "sunset-sofa", 26, 0);
        var design = DecorCatalog.Get("sunset-sofa");
        Check(game.World.CashMinor == cash - design.CostMinor && game.DecorPieces.Count == 0,
            "Built-in furniture was charged separately.");
        Until(game, () => game.DecorUseFor(sofa).Occupied == 3, 1800, "The mixed sofa did not fill.");
        Check(game.DecorUseFor(sofa) is { Seated: 2, AvailableSeats: 0, Reserved: 0 },
            "The standing place became a chair.");
        Succeed(game.SetOpen(sofa, false));
        Check(game.DecorUseFor(sofa) is { Open: false, Occupied: 0, Reserved: 0 }, "A closed sofa kept visitors.");
        game.Advance(checked((int)(game.Billing.NextDueTick - game.Tick - 1)));
        game = Restore(game);
        game.Step();
        var costs = Restore(game).World.Ledger.Where(e => e.EntityId == sofa && e.Category == "Operations.FacilityUpkeep");
        Check(costs.Single().AmountMinor == -design.UpkeepMinor && game.OperationFor(sofa)!.GrossRevenueMinor == 0,
            "A free two-bay amenity generated revenue or duplicate upkeep.");
    }

    private static void SmallDecorInterruptedRoute()
    {
        var game = DecorOfficeBlock();
        Succeed(game.BuildFloorSpan(1, 0, 32));
        Succeed(game.Transport.BuildStair(0, 23, Rules.StairCostMinor));
        long id = Build(game, "reading-seat", 26, 1);
        Until(game, () => game.DecorUseFor(id).Seated == 1, 1800, "No reader climbed the stairs.");
        long person = game.PresentationFor(id).Occupants.Single().Id;
        Succeed(game.Transport.RemoveStair(0, 23));
        game.Advance(60);
        game = Restore(game);
        Check(game.DecorUseFor(id) is { Open: false, Reserved: 0, Occupied: 0 } &&
            game.DecorMarkerFor(person) == null, "A disconnected room kept a marker.");
        Succeed(game.Transport.BuildStair(0, 23, Rules.StairCostMinor));
        Until(game, () => game.OutingFor(person) == null, 360, "The reader did not return after reconnection.");
        Check(game.Transport.JourneyFor(person)!.Floor == 0, "The reader disappeared upstairs.");
    }

    private static void SmallDecorGuests()
    {
        foreach (var d in DecorCatalog.Rooms.Where(d => DecorCatalog.IsSmallRoom(d.Id)))
        {
            var game = DecorOfficeBlock();
            long id = Build(game, d.Id, 26, 0);
            Until(game, () => game.DecorUseFor(id).Occupied == d.Capacity, 1800, d.Id + " did not fill.");
            var use = game.DecorUseFor(id);
            Check(use.Seated == d.Seats && use.Reserved == 0 && use.AvailableSeats == 0 &&
                game.PresentationFor(id).Occupants.Select(p => game.DecorMarkerFor(p.Id)!.Index)
                    .Order().SequenceEqual(Enumerable.Range(0, d.Capacity)), d.Id + " duplicated a seat or a visitor.");
            Check(Restore(game).DecorUseFor(id) == use, d.Id + " changed occupied markers on reload.");
        }
    }
}
