using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Persistence.Tests;

internal sealed class SkySessionCases(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
{
    public (string Name, Action Test)[] Cases() =>
    [
        ("Sky session restores work in both towers, ledger, ports and express to local trips", Construction),
        ("Skybridge between full-width halls opens when both wings gain stairs after construction", FullWidthHalls),
        ("Sky session restores closure, resize, exact salvage and undo with no duplicate payment", Removal),
        ("Sky session rejects forged stairs and elevator shafts crossing a bridge", Conflicts),
        ("Sky session restores lift shafts, stairs and paired escalators over an elevated open hall", Transit),
        ("Sky session wraps an existing base stop but keeps enabled upper lift landings clear", BaseLanding),
        ("Sky session resumes a real commuter on a closing bridge and drains safely", Commuter)
    ];

    private static void Check(bool success, string message)
    {
        if (!success) throw new InvalidOperationException(message);
    }
    private static void Must(CommandResult result) => Check(result.Success, result.Message);
    private GameSession Read(string json) => GameSession.Deserialize(catalog, rules, locations, json);
    private GameSession Reload(GameSession game)
    {
        string json = game.Serialize();
        var restored = Read(json);
        Check(json == restored.Serialize(), "Round trip changed a live session.");
        return restored;
    }

    private GameSession Wings()
    {
        var game = new GameSession(catalog, rules, locations, sandbox: true);
        Must(game.BuildLobby(0, 6, 18, 1));
        for (int level = 1; level <= 28; level++)
        {
            Must(game.BuildFloorSpan(level, 6, 26));
            Must(game.BuildFloorSpan(level, 34, 54));
        }
        Must(game.Transport.InstallBank(new(1, 12, 0, 25, [0, 25], TypeId: "express"), rules.ElevatorCostMinor));
        Must(game.Transport.InstallBank(new(2, 45, 25, 28, [25, 28]), rules.ElevatorCostMinor));
        return game;
    }

    private static void Halls(GameSession game)
    {
        Must(game.BuildSkyLobby(25, 18, 26, 3));
        Must(game.BuildSkyLobby(25, 34, 42, 2));
    }

    private GameSession Crossed()
    {
        var game = Wings();
        Halls(game);
        game.Advance(catalog.SkyRates.LobbyWorkTicks);
        Must(game.BuildSkybridge(25, 25, 34));
        game.Advance(catalog.SkyRates.BridgeWorkTicks);
        return game;
    }

    private void Construction()
    {
        var game = Wings();
        Check(game.World.CaptureSnapshot().SchemaVersion == 4 && !game.Serialize().Contains("skyStructures"),
            "A tower without sky objects should keep its pre-expansion construction format.");
        game = Reload(game);
        long cash = game.World.CashMinor, spending = game.LifetimeFinances.CapitalSpendingMinor;
        Halls(game);
        game.Advance(12);
        var west = game.World.SkyAt(18, 25)!;
        game = Reload(game);
        Check(game.World.SkyById(west.Id) == west && west.WorkRemaining == catalog.SkyRates.LobbyWorkTicks - 12,
            "The saved work order, wing, coordinates or ID changed.");
        Check(!game.BuildSkybridge(25, 25, 34).Success && !game.BuildSkybridge(26, 25, 34).Success,
            "Upper void or unfinished landing");
        game.Advance(west.WorkRemaining);
        Must(game.BuildSkybridge(25, 36, 18));
        game.Advance(4);
        var deck = game.World.SkyAt(28, 25)!;
        game = Reload(game);
        Check(!game.Transport.CanReach(0, 6, 28, 48), "The deck opened before completion.");
        game.Advance(deck.WorkRemaining);
        game = Reload(game);
        Check(game.World.CashMinor == cash - 8_800_000 && game.LifetimeFinances.CapitalSpendingMinor == spending + 8_800_000,
            "The three structures need exactly $88,000 in construction spending.");
        Check(game.SkyStatus(deck.Id) == "Open" && game.World.SkyStructures.All(s => game.OperationFor(s.Id) == null)
            && game.People.Count == 0, "A public hall should never register a tenant or attract its own visitors.");
        var route = game.Transport.DiagnoseRoute(0, 6, 28, 48).Route;
        Check(route.Where(l => l.Kind == RouteKind.Elevator).Select(l => l.BankId).SequenceEqual([1, 2])
            && route.Any(l => l.Kind == RouteKind.Walk && l.FromFloor == 25 && l.FromX == 25 && l.ToX == 34)
            && game.Transport.CanReach(28, 48, 0, 6), "The express, deck and local transfer did not reconnect.");
        Check(!game.Transport.CanReach(26, 17, 26, 18) && !game.Transport.CanReach(27, 17, 27, 18),
            "An atrium created a walking surface on an upper storey.");
    }

    private void FullWidthHalls()
    {
        var game = new GameSession(catalog, rules, locations, sandbox: true);
        Must(game.BuildLobby(0, 0, 100, 1));
        for (int level = 1; level <= 21; level++)
        {
            Must(game.BuildFloorSpan(level, 0, 32));
            Must(game.BuildFloorSpan(level, 48, 100));
        }
        Must(game.Transport.InstallBank(new(1, 6, 0, 19, [0, 19], TypeId: "express"), rules.ElevatorCostMinor));
        Must(game.BuildSkyLobby(20, 0, 32, 1));
        Must(game.BuildSkyLobby(20, 48, 100, 1));
        game.Advance(catalog.SkyRates.LobbyWorkTicks);

        long cash = game.World.CashMinor;
        var quote = game.QuoteSkybridge(20, 31, 48);
        Must(quote.Check);
        Check(quote.Structure is { X: 32, Width: 16 } && quote.Check.CostMinor == 5_200_000,
            "The bridge quote must cover only the sixteen clear bays.");
        Must(game.BuildSkybridge(20, 31, 48));
        Check(game.World.CashMinor == cash - 5_200_000, "The crossing must be charged once.");
        game.Advance(catalog.SkyRates.BridgeWorkTicks);
        long deck = game.World.SkyAt(32, 20)!.Id;
        game = Reload(game);
        Check(game.SkyStatus(deck) == "No path" && !game.Transport.CanReach(20, 31, 20, 48),
            "An isolated bridge admitted passengers after loading.");

        Must(game.Transport.BuildStair(19, 22, rules.StairCostMinor));
        Check(game.SkyStatus(deck) == "No path" && !game.Transport.CanReach(20, 31, 20, 48),
            "One accessible landing opened an isolated destination.");
        Must(game.Transport.BuildStair(19, 58, rules.StairCostMinor));
        Check(game.SkyStatus(deck) == "Open" && game.Transport.CanReach(0, 6, 19, 58),
            "The second stair did not activate the existing bridge.");
        game = Reload(game);
        Check(game.SkyStatus(deck) == "Open" && game.Transport.CanReach(19, 58, 0, 6)
            && game.Transport.DiagnoseRoute(0, 6, 19, 58).Route.Contains(new RouteLeg(RouteKind.Walk, 20, 31, 20, 48)),
            "Reload lost the two-way journey via the bridge and both stairs.");
    }

    private void Removal()
    {
        var game = Crossed();
        var west = game.World.SkyAt(25, 25)!;
        long deck = game.World.SkyAt(26, 25)!.Id;
        Must(game.BuildSkyLobby(25, 16, 26, 3, west.Id));
        game = Reload(game);
        Check(game.World.SkyById(west.Id) is { Width: 10 } && game.Transport.CanReach(0, 6, 28, 48),
            "Extending the outer end lost the original landing.");
        Must(game.UndoSky());
        Check(game.World.SkyById(west.Id) == west, "The original shape did not come back.");
        Must(game.World.SetSkyClosed(west.Id, true));
        game = Reload(game);
        Check(game.SkyStatus(west.Id) == "Closed" && game.SkyStatus(deck) == "No path" &&
            !game.Transport.CanReach(0, 6, 28, 48), "Closing the landing did not close the crossing.");
        Must(game.World.SetSkyClosed(west.Id, false));
        Must(game.World.SetSkyClosed(deck, true));
        long cash = game.World.CashMinor, receipts = game.LifetimeFinances.CapitalReceiptsMinor;
        Must(game.RequestSkyRemoval(deck));
        game = Reload(game);
        Check(game.World.SkyById(deck) == null && game.World.CashMinor == cash + 1_400_000 &&
            game.LifetimeFinances.CapitalReceiptsMinor == receipts + 1_400_000, "Missing or duplicated refund.");
        Must(game.UndoSky());
        game = Reload(game);
        Check(game.World.SkyById(deck) is { Closed: true, PendingRemoval: false } && game.World.CashMinor == cash
            && !game.UndoSky().Success, "Undo lost closure state or repeated an inverse payment.");
        Must(game.World.SetSkyClosed(deck, false));
        Check(game.Transport.CanReach(0, 6, 28, 48), "Reopening after undo left a stale route cache.");
    }

    private void Conflicts()
    {
        var game = Wings();
        Must(game.Transport.BuildStair(25, 7, rules.StairCostMinor));
        Halls(game);
        game.Advance(catalog.SkyRates.LobbyWorkTicks);
        Must(game.BuildSkybridge(25, 25, 34));
        Check(!game.BuildRoom("office", 18, 27).Success && !game.Transport.BuildStair(25, 27).Success,
            "The deck or the upper atrium space lost its reservation.");
        game = Reload(game);
        foreach (bool shaft in new[] { true, false })
        {
            var root = JsonNode.Parse(game.Serialize())!;
            var transport = root["transport"]!;
            var definition = shaft ? transport["banks"]![1]!["definition"]! : transport["stairs"]![0]!;
            definition["x"] = 27;
            try { Read(root.ToJsonString()); }
            catch (SaveValidationException error) when (error.Message.Contains("bridge", StringComparison.OrdinalIgnoreCase)) { continue; }
            throw new InvalidOperationException("An installation was loaded across a reserved bridge.");
        }
    }

    private void Transit()
    {
        var game = new GameSession(catalog, rules, locations, sandbox: true);
        Must(game.BuildLobby(0, 6, 28, 1));
        for (int level = 1; level <= 25; level++) Must(game.BuildFloorSpan(level, 6, 28));
        Must(game.BuildSkyLobby(25, 10, 26, 3));
        game.Advance(catalog.SkyRates.LobbyWorkTicks);
        var hall = game.World.SkyAt(15, 25)!;
        Must(game.Transport.BuildStair(25, 15, rules.StairCostMinor));
        game = Reload(game);
        string before = game.Serialize();
        Check(!game.QuoteSkyRemoval(hall.Id).Success && !game.RequestSkyRemoval(hall.Id).Success &&
            !game.BuildSkyLobby(25, 16, 26, 3, hall.Id).Success && !game.UndoSky().Success &&
            before == game.Serialize(), "An edit removed support from an upper stair landing.");
        var tampered = JsonNode.Parse(before)!;
        tampered["world"]!["skyStructures"]![0]!["pendingRemoval"] = true;
        try
        {
            Read(tampered.ToJsonString());
            throw new InvalidOperationException("Accepted a pending removal of the stairs' only support.");
        }
        catch (SaveValidationException error) when (error.Message.Contains("Sky Lobby removal")) { }
        Must(game.BuildSkyLobby(25, 8, 26, 3, hall.Id));
        game = Reload(game);
        Must(game.UndoSky());
        Must(game.BuildFloorSpan(28, 10, 26));
        Must(game.Transport.BuildStair(26, 15, rules.StairCostMinor));
        Must(game.Transport.BuildStair(27, 15, rules.StairCostMinor));
        Must(game.Transport.BuildStairRun(25, 20, 3, rules.EscalatorCostMinor, 1));
        Must(game.Transport.InstallBank(new(1, 12, 0, 28, [0, 25, 28]), rules.ElevatorCostMinor));
        game = Reload(game);
        var landings = game.Transport.Banks.Single().Definition.Landings!;
        Check(game.Transport.Stairs.Count == 6 && landings.Contains(25) && landings.Contains(28) &&
            !landings.Contains(26) && !landings.Contains(27), "An elevator gained a stop over open air.");
        Check(game.Transport.CanReach(25, 15, 26, 15) && game.Transport.CanReach(27, 20, 25, 20) &&
            !game.Transport.CanReach(25, 15, 26, 18) && !game.World.HasFloor(26, 15) &&
            !game.World.HasFloor(27, 20), "Shared transport must not create intermediate floor slabs.");
        Must(game.World.SetSkyClosed(hall.Id, true));
        game = Reload(game);
        Check(game.Transport.Stairs.Count == 6 && game.Transport.CanReach(0, 12, 28, 12),
            "Closing the landing lost flights or stopped a through lift.");
        Must(game.World.SetSkyClosed(hall.Id, false));
        Check(game.Transport.CanReach(25, 15, 28, 15), "Reopening did not restore transit access.");
    }

    private void BaseLanding()
    {
        var game = Wings();
        // The west lift ends at the hall base. The east lift has landings above that base.
        Must(game.BuildSkyLobby(25, 10, 26, 3));
        string before = game.Serialize();
        Check(!game.BuildSkyLobby(25, 34, 48, 2).Success && game.Serialize() == before,
            "The new upper void erased an elevator landing.");
        game = Reload(game);
        Must(game.BuildSkyLobby(25, 34, 42, 2));
        game.Advance(catalog.SkyRates.LobbyWorkTicks);
        Must(game.BuildSkybridge(25, 25, 34));
        game.Advance(catalog.SkyRates.BridgeWorkTicks);
        Must(game.Transport.BuildStairRun(25, 16, 3, rules.StairCostMinor));
        Must(game.Transport.BuildStairRun(25, 36, 2, rules.EscalatorCostMinor, 1));
        game = Reload(game);
        Check(game.Transport.CanReach(0, 6, 28, 48) && game.Transport.CanReach(28, 48, 0, 6) &&
            !game.Transport.CanReach(25, 12, 26, 12), "Transport across an attached lobby lost its route or gained an upper corridor.");
    }

    private void Commuter()
    {
        var game = Crossed();
        long deck = game.World.SkyAt(26, 25)!.Id;
        Must(game.BuildRoom("office", 48, 28));
        for (int tick = 0; tick < 3600 && game.SkyPeople(deck) == 0; tick++) game.Step();
        int onDeck = game.SkyPeople(deck);
        Check(onDeck > 0, "The morning commute did not reach the bridge.");
        long total = game.World.SkyById(deck)!.Crossings;
        Must(game.RequestSkyRemoval(deck));
        var loaded = Reload(game);
        Check(loaded.SkyPeople(deck) == onDeck && loaded.World.SkyById(deck) is { PendingRemoval: true }
            && !loaded.Transport.CanReach(0, 6, 28, 48), "A saved pending removal lost riders or admitted new trips.");
        Must(loaded.CancelSkyRemoval(deck));
        Check(loaded.Transport.CanReach(0, 6, 28, 48), "Cancelling removal failed to restore service.");
        loaded.Advance(60);
        Check(loaded.World.SkyById(deck)!.Crossings > total, "The resumed crossing was not credited.");
        game.Advance(60);
        Check(game.World.SkyById(deck) == null &&
            game.World.Ledger.Count(e => e.Category == "Demolition.Sky" && e.EntityId == deck && e.AmountMinor == 1_400_000) == 1,
            "Draining the pending span should pay exactly once.");
        Reload(game);
    }
}
