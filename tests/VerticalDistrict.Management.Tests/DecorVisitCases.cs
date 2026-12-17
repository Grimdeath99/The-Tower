using System.Diagnostics;
using System.Text.Json.Nodes;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

public static partial class Program
{
    private static void RegisterDecorVisits(Action<string, Action> test)
    {
        test("Decor visitors: walking, seating, standing, saved assignments and closure", DecorArrival);
        test("Decor visitors: removing or moving a full bench releases two real workers", DecorBench);
        test("Decor visitors: demolition reroutes visitors without sales", DecorReroute);
        test("Decor visitors: viewing a gallery needs no ticket, seat or duplicate actor", DecorGallery);
        test("Decor visitors: upstairs closure, lost route and reachable return", DecorStairs);
        test("Decor visitors: a mixed tower is identical at normal and accelerated speed", DecorClock);
        test("Small Decor: no spending without two-way public access and utilities", SmallDecorAccess);
        test("Small Decor: installation delays reservations and resumes halfway through", SmallDecorInstallation);
        test("Small Decor: two viewers and no third place at the Jellyfish Tank", SmallDecorViewers);
        test("Small Decor: competing readers take separate seats, release and return", SmallDecorSeats);
        test("Small Decor: mixed use, closure and midnight expenses", SmallDecorBills);
        test("Small Decor: loss of the return path releases a marker and redirects the visitor", SmallDecorInterruptedRoute);
        test("Small Decor: all 18 designs accept real guests with the correct seat counts", SmallDecorGuests);
    }

    private static GameSession DecorOfficeBlock()
    {
        var game = new GameSession(Catalog, Rules, Locations, sandbox: true);
        Succeed(game.BuildLobby(0, 0, 12, 1));
        Build(game, "office", 13, 0);
        Build(game, "office", 18, 0);
        return game;
    }

    private static void DecorArrival()
    {
        var game = DecorOfficeBlock();
        long room = Build(game, "window-nook", 26, 0);
        Until(game, () => game.DecorUseFor(room).Reserved > 0, 1800, "No break reservations.");
        var walker = game.People.First(p => game.OutingFor(p.Id)?.Decor?.RoomId == room);
        Check(game.DecorMarkerFor(walker.Id) == null &&
            game.DecorUseFor(room) is { Visits: 0, Occupied: 0 } &&
            game.Transport.JourneyFor(walker.Id)!.State == JourneyState.Walking,
            "A reservation was counted as an arrival.");
        var reloaded = Restore(game);
        game.Advance(300);
        reloaded.Advance(300);
        Check(reloaded.Serialize() == game.Serialize(), "An inbound visitor diverged across reload.");
        Check(game.DecorUseFor(room) is { Occupied: 4, Seated: 2, AvailableSeats: 0, Visits: 4 } &&
            game.PresentationFor(room).State == RoomVisualState.Busy, "The window seats or standing markers were not filled.");
        var inside = game.PresentationFor(room).Occupants;
        var markers = inside.Select(p => game.DecorMarkerFor(p.Id)!.Index).Order().ToArray();
        Check(markers.SequenceEqual(new[] { 0, 1, 2, 3 }) && game.Population == 16 &&
            inside.All(p => game.RoomForPerson(p.Id)?.Room.Id == room &&
                game.ReservedCapacity(game.OutingFor(p.Id)!.OriginRoomId) == 8),
            "Duplicate visitor, assignment or marker.");
        var saved = game.Serialize();
        Check(Restore(game).Serialize() == saved, "Active visits changed on load.");
        var broken = JsonNode.Parse(saved)!;
        var outings = broken["population"]!["outings"]!.AsArray();
        outings[1]!["decor"] = outings[0]!["decor"]!.DeepClone();
        try { GameSession.Deserialize(Catalog, Rules, Locations, broken.ToJsonString()); throw new Exception("Duplicate marker accepted."); }
        catch (SaveValidationException) { }
        Succeed(game.SetOpen(room, false));
        Check(game.DecorUseFor(room) is { Occupied: 0, Reserved: 0, AvailableSeats: 0, Open: false } &&
            game.PresentationFor(room).State == RoomVisualState.Closed, "Closure left markers in use.");
        game = Restore(game);
        Until(game, () => inside.All(p => game.OutingFor(p.Id) == null), 180,
            "A displaced visitor never got back to their office.");
        Succeed(game.SetOpen(room, true));
        Check(game.DecorUseFor(room) is { Visits: 4, AvailableSeats: 2 } &&
            game.PresentationFor(room).State == RoomVisualState.Quiet, "Reopening created a visitor or erased visits.");
    }

    private static void DecorBench()
    {
        var game = DecorOfficeBlock();
        long host = game.World.Rooms.Single(r => r.DefinitionId == "lobby").Id;
        var built = game.BuildPiece("oak-bench", 6, 0);
        Succeed(built);
        long bench = built.EntityId!.Value;
        Until(game, () => game.DecorUseFor(host, bench).Occupied == 2, 1800, "The two bench seats went unused.");
        game.Advance(75);
        var users = game.People.Where(p => game.DecorMarkerFor(p.Id)?.PieceId == bench).ToArray();
        Check(users.Length == 2 && game.DecorUseFor(host, bench) is { Visits: 2, AvailableSeats: 0, Seated: 2, Reserved: 0 } &&
            users.All(p => game.Transport.JourneyFor(p.Id)!.DestinationX == 6 + game.DecorMarkerFor(p.Id)!.Index),
            "Someone stole a chair or sat at the wrong bay.");
        var copy = Restore(game);
        Check(copy.Serialize() == game.Serialize(), "A bench visit changed on load.");
        Succeed(copy.MovePiece(bench, 8, 0));
        Check(copy.DecorUseFor(host, bench) is { Visits: 2, AvailableSeats: 2, Occupied: 0 },
            "Moving a bench carried occupants or reset visits.");
        Succeed(copy.UndoPiece());
        Check(copy.PieceFor(bench)?.X == 6 && copy.World.CashMinor == game.World.CashMinor &&
            Restore(copy).DecorUseFor(host, bench) is { Visits: 2, AvailableSeats: 2, Occupied: 0, Reserved: 0 },
            "Undoing a move lost history or claimed visitors already walking home.");
        Succeed(game.RemovePiece(bench));
        game = Restore(game);
        Check(users.All(p => game.DecorMarkerFor(p.Id) == null && game.OutingFor(p.Id)?.Returning == true),
            "Bench removal kept the seat reservation.");
        Until(game, () => users.All(p => game.OutingFor(p.Id) == null), 180, "Removal stranded a bench visitor.");
    }

    private static void DecorReroute()
    {
        var game = DecorOfficeBlock();
        long room = Build(game, "pocket-garden", 27, 0);
        Until(game, () => game.DecorUseFor(room).Occupied > 0, 1800, "Nobody reached the garden.");
        var first = game.PresentationFor(room).Occupants.First();
        long office = game.OutingFor(first.Id)!.OriginRoomId;
        var quote = game.QuoteDemolition(room);
        Check(quote.NeedsConfirmation, "Occupied garden was not protected.");
        Succeed(game.DemolishRoom(room, quote));
        game = Restore(game);
        Check(game.OutingFor(first.Id) is { Returning: true, Decor: null } &&
            game.People.Single(p => p.Id == first.Id).RoomId == office,
            "Removing a garden retained a dead assignment.");
        Until(game, () => game.OutingFor(first.Id) == null, 180, "A garden visitor could not return.");
    }

    private static void DecorGallery()
    {
        var game = DecorOfficeBlock();
        long room = Build(game, "print-gallery", 26, 0);
        Until(game, () => game.DecorUseFor(room).Occupied > 0, 1800, "Nobody visited the gallery.");
        var viewer = game.PresentationFor(room).Occupants.First();
        Check(game.DecorMarkerFor(viewer.Id) is { Seated: false } && game.DecorUseFor(room).Seated == 0,
            "The gallery issued a fictitious chair.");
        Until(game, () => game.OutingFor(viewer.Id) == null, 300, "The visit did not end.");
        var returned = game.People.Single(p => p.Id == viewer.Id);
        Check(returned.Satisfaction == Math.Min(100, viewer.Satisfaction + 3) &&
            game.OperationFor(room)!.GrossRevenueMinor == 0 && game.FoodOrders.Count == 0,
            "The free visit generated an order or lost its benefit.");
    }

    private static void DecorStairs()
    {
        var game = DecorOfficeBlock();
        Succeed(game.World.BuildFloor(1));
        Succeed(game.World.BuildFloor(2));
        Succeed(game.Transport.BuildStair(0, 27, Rules.StairCostMinor));
        long garden = Build(game, "koi-garden", 17, 1);
        Succeed(game.Transport.RemoveStair(0, 27));
        game.Advance(1200);
        Check(game.DecorUseFor(garden) is { Visits: 0, Open: false, AvailableSeats: 0 },
            "An isolated garden admitted visitors.");
        Succeed(game.Transport.BuildStair(0, 27, Rules.StairCostMinor));
        Until(game, () => game.Occupancy(garden) > 0, 480, "No one climbed the stairs.");
        var patron = game.PresentationFor(garden).Occupants.First();
        var route = game.Transport.JourneyFor(patron.Id)!;
        Check(route.Floor == 1 && route.DestinationX == 17 && route.State == JourneyState.Arrived,
            "The upper volume created an entrance.");
        Succeed(game.SetOpen(garden, false));
        game = Restore(game);
        Until(game, () => game.OutingFor(patron.Id) == null, 300, "The garden closure stranded a visitor.");
        Check(game.Transport.JourneyFor(patron.Id)!.Floor == 0, "The return skipped the trip to the office.");
    }

    private static void DecorClock()
    {
        var initial = MorningDistrictScenario.Create(Catalog, Rules, Locations);
        var roomIds = new[] { Build(initial, "reading-lounge", 36, 0), Build(initial, "pocket-garden", 40, 0),
            Build(initial, "print-gallery", 44, 0) };
        foreach (var x in new[] { 11, 17, 23 }) Succeed(initial.BuildPiece("oak-bench", x, 0));
        string? reference = null;
        foreach (int speed in new[] { 1, 4 })
        foreach (bool sample in new[] { false, true })
        {
            var game = Restore(initial);
            var runner = new FixedStepRunner(Rules);
            runner.SetSpeed(speed);
            var timer = Stopwatch.StartNew();
            int frames = 1200 * 30 / (speed * Rules.GameSecondsPerRealSecond);
            for (int i = 0; i < frames; i++)
            {
                runner.Advance(1.0 / 30, game.Step);
                if (!sample) continue;
                foreach (var view in game.RoomPresentations.Values)
                    foreach (var person in view.Occupants) _ = game.DecorMarkerFor(person.Id);
            }
            timer.Stop();
            var visits = roomIds.Sum(id => game.DecorUseFor(id).Visits)
                + game.DecorPieces.Sum(p => game.DecorUseFor(p.HostId, p.Id).Visits);
            Check(visits > 0 && game.Tick - initial.Tick == 1200, "Break load test did not cover actual visits.");
            reference ??= game.Serialize();
            Check(game.Serialize() == reference, "Presentation reads or speed changed visitor state.");
            Console.WriteLine($"DECOR_VISITS {speed}x presentations={sample} rooms={game.World.Rooms.Count} " +
                $"people={game.PhysicalPopulation} visits={visits} steps=1200 wall={timer.ElapsedMilliseconds}ms");
        }
    }
}
