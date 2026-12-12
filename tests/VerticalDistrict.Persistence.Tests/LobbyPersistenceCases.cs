using System.Text.Json;
using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;
using static VerticalDistrict.Core.ConstructionWorld;

namespace VerticalDistrict.Persistence.Tests;

internal sealed class LobbyPersistenceCases(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
{
    public (string Name, Action Test)[] Cases() =>
    [
        ("Each lobby height restores its exact open volume, roof, neighboring wing and elevator access", Heights),
        ("An isolated supported roof may skip two structural rows and survives rebuild and demolition", Roof),
        ("Legacy adjacent ground and upstairs transfer lobbies retain their identity and historical charges", Legacy),
        ("Malformed dimensions, false extension identities, interior slabs and altered charges are rejected", Tampering),
        ("Busy leftward lobby extensions preserve journeys, dispatched service workers and capital spending", Busy),
        ("A moving car crosses the open hall after reload without creating intermediate landings", ThroughShaft)
    ];

    private ConstructionWorld Read(string json) => ConstructionSaveCodec.Deserialize(catalog, json);
    private static string Write(ConstructionWorld world) => ConstructionSaveCodec.Serialize(world);
    private static void Must(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private void Heights()
    {
        for (var h = 1; h <= 3; h++)
        {
            var game = new GameSession(catalog, rules, locations);
            var first = game.BuildLobby(0, 10, 14, h);
            Must(first);
            var id = first.EntityId!.Value;
            Must(game.SetOpen(id, false));
            Must(game.BuildLobby(0, 8, 18, h));
            Must(game.BuildRoom("cafe", 21, 0));
            for (int level = 1; level <= h; level++) Must(game.World.BuildFloorSpan(level, 0, 8));
            Must(game.World.BuildFloorSpan(h, 6, 18));
            var office = game.BuildRoom("office", 10, h);
            Must(office);
            Must(game.Transport.InstallBank(new BankDefinition(1, 1, 0, h, [0, h]), rules.ElevatorCostMinor));
            string json = game.Serialize();
            var loaded = GameSession.Deserialize(catalog, rules, locations, json);
            var lobby = loaded.World.Rooms.Single(r => r.Id == id);
            Check(loaded.Serialize() == json && loaded.World.CaptureSnapshot().SchemaVersion == 4
                && lobby.X == 8 && lobby.LobbyHeight == h && lobby.LobbyWidth == 10
                && loaded.OperationFor(id)?.Open == false && !loaded.IsAccessible(office.EntityId!.Value),
                "The saved lobby dimensions, ID, closed state or access changed.");
            Must(loaded.SetOpen(id, true));
            Check(loaded.IsAccessible(office.EntityId!.Value) && loaded.Transport.CanReach(0, 8, 0, 17)
                && loaded.Transport.CanReach(h, 1, h, 17), "The base or roof lost its physical route.");
            for (int level = 1; level < h; level++)
                Check(loaded.World.FloorMask(level) == SpanMask(0, 8)
                    && loaded.World.LobbyVoidMask(level) == SpanMask(8, 18)
                    && !loaded.World.BuildFloorSpan(level, 7, 9).Success
                    && !loaded.Transport.CanReach(level, 7, level, 8),
                    "A wing was lost or a nonexistent intermediate landing or slab appeared.");
        }
    }

    private void Roof()
    {
        var world = new ConstructionWorld(catalog);
        Must(world.BuildLobby(0, 28, Width, 3));
        Must(world.BuildLobby(0, 23, 30, 3));
        Must(world.BuildFloorSpan(3, 23, Width));
        var restored = Read(Write(world));
        Check(restored.Floors.SequenceEqual(new[] { 0, 3 }) && !restored.DemolishRoom(1).Success,
            "The isolated roof acquired phantom floors or lost its demolition protection.");
        Must(restored.DemolishFloor(3));
        var salvage = restored.DemolishRoom(1);
        Must(salvage);
        Check(-salvage.CostMinor == (Width - 23) * catalog.GetLobby(3).CostPerBayMinor / 2,
            "The refund did not include both historical purchases.");
        Must(restored.BuildLobby(0, 0, Width, 2));
        Must(restored.BuildFloor(2));
        var next = Read(Write(restored));
        Check(Write(next) == Write(restored) && next.Rooms.Single().Id == 2 && next.LobbyVoidMask(1) == next.SiteMask
            && next.Floors.SequenceEqual(new[] { 0, 2 }), "A rebuild revived the earlier lobby volume.");
    }

    private void Legacy()
    {
        var game = new GameSession(catalog, rules, locations);
        var width = catalog.Get("lobby").Width;
        Must(game.BuildRoom("lobby", 5, 0));
        Must(game.BuildRoom("lobby", 5 + width, 0));
        Must(game.World.BuildFloorSpan(1, 15, 30));
        Must(game.BuildRoom("lobby", 17, 1));
        Must(game.SetOpen(1, false));
        var original = game.Serialize();
        Check(!original.Contains("lobbyHeight") && game.World.CaptureSnapshot().SchemaVersion == 3,
            "The legacy fixture should be a fixed-footprint save with a partial slab.");
        var migrated = GameSession.Deserialize(catalog, rules, locations, original);
        Check(migrated.Serialize() == original, "Untouched legacy rooms or timestamps changed.");
        Must(migrated.BuildLobby(0, 2, 9, 1));
        Must(migrated.BuildLobby(0, 10, 21, 1));
        var loaded = GameSession.Deserialize(catalog, rules, locations, migrated.Serialize());
        Check(loaded.Serialize() == migrated.Serialize() && loaded.World.Rooms[0].X == 2
            && loaded.World.Rooms[0].LobbyWidth == width + 3 && loaded.OperationFor(1)?.Open == false
            && loaded.World.Rooms[1].X == 5 + width && loaded.World.Rooms[2] == game.World.Rooms[2]
            && loaded.World.Ledger.Take(game.World.Ledger.Count).SequenceEqual(game.World.Ledger),
            "Migrating and extending adjacent legacy lobbies altered ownership, money or transfer geometry.");
        Must(loaded.DemolishRoom(1));
        var tombstone = loaded.Serialize();
        Check(GameSession.Deserialize(catalog, rules, locations, tombstone).Serialize() == tombstone,
            "Prior fixed coordinates could not be recovered for a demolished old lobby.");
    }

    private void Tampering()
    {
        var world = new ConstructionWorld(catalog);
        Must(world.BuildLobby(0, 6, 12, 3));
        Must(world.BuildLobby(0, 5, 14, 3));
        Must(world.BuildFloorSpan(1, 0, 5));
        Must(world.BuildRoom("office", 0, 1));
        string json = Write(world);
        void Reject(Action<JsonObject> corrupt)
        {
            var root = JsonNode.Parse(json)!.AsObject();
            corrupt(root);
            try { Read(root.ToJsonString()); }
            catch (SaveValidationException) { return; }
            throw new InvalidOperationException("A forged lobby or room footprint was accepted.");
        }
        Reject(root => root["schemaVersion"] = 3);
        Reject(root => root["rooms"]![0]!["lobbyWidth"] = 10);
        Reject(root => root["rooms"]![0]!["lobbyHeight"] = 2);
        Reject(root => root["rooms"]![0]!["lobbyHeight"] = int.MaxValue);
        Reject(root => root["rooms"]![0]!["floor"] = 1);
        Reject(root => root["rooms"]![1]!["lobbyHeight"] = 1);
        Reject(root => root["rooms"]![0]!.AsObject().Remove("lobbyWidth"));
        Reject(root => root["ledger"]![0]!["lobbyVariantId"] = catalog.GetLobby(1).Id);
        Reject(root => root["ledger"]![0]!["addedLobbyMask"] = (int)(SpanMask(6, 11) | SpanMask(12, 13)));
        Reject(root => root["ledger"]![1]!["entityId"] = 2);
        Reject(root => root["ledger"]![1]!["previousLobbyMask"] = (int)SpanMask(7, 12));
        Reject(root => root["ledger"]![1]!["lobbyHeight"] = 1);
        Reject(root => root["ledger"]![2]!["addedLobbyMask"] = 1);
        Reject(root => root["ledger"]![2]!["addedFloorMask"] = (int)SpanMask(5, 10));
        Reject(root =>
        {
            var ledger = root["ledger"]!.AsArray();
            ledger[1]!["amountMinor"] = (long)ledger[1]!["amountMinor"]! + 1;
            foreach (var entry in ledger.Skip(1)) entry!["balanceAfterMinor"] = (long)entry["balanceAfterMinor"]! + 1;
            root["cashMinor"] = (long)root["cashMinor"]! + 1;
        });
        Check(Write(Read(json)) == json, "A rejected candidate damaged the valid world.");
    }

    private void Busy()
    {
        var ruleJson = JsonSerializer.SerializeToNode(rules, SimulationRules.JsonOptions)!;
        ruleJson["management"]!["serviceCleanThreshold"] = 100;
        var profile = SimulationRules.Load(ruleJson.ToJsonString(), catalog);
        var game = new GameSession(catalog, profile, locations);
        Must(game.BuildLobby(0, 8, 14, 3));
        Must(game.BuildRoom("service-room", 20, 0));
        Must(game.World.BuildFloorSpan(1, 0, 6));
        Must(game.BuildRoom("office", 0, 1));
        Must(game.Transport.InstallBank(new BankDefinition(1, 1, 0, 1, [0, 1], Capacity: 1, TravelTicksPerFloor: 120),
            profile.ElevatorCostMinor));
        game.Advance(360);
        Check(game.ServiceTaskForRoom(1)?.WorkerPersonId != null && game.Transport.Cars.Any(c => c.PassengerCount > 0),
            "This fixture needs an active passenger and a service worker dispatched to the initial entrance.");
        var before = JsonNode.Parse(game.Serialize())!;
        var capital = game.LifetimeFinances.CapitalSpendingMinor;
        Must(game.BuildLobby(0, 6, 18, 3));
        var json = game.Serialize();
        var after = JsonNode.Parse(json)!;
        foreach (var field in new[] { "transport", "people", "operations", "management", "finance" })
            Check(JsonNode.DeepEquals(before[field], after[field]), $"Extension reset {field}.");
        var resumed = GameSession.Deserialize(catalog, profile, locations, json);
        Check(resumed.Serialize() == json && resumed.LifetimeFinances.CapitalSpendingMinor == capital + 6 * catalog.GetLobby(3).CostPerBayMinor
            && resumed.LifetimeFinances.OtherNetMinor == 0, "A service journey or lobby capital spending failed to resume.");
        game.Advance(300);
        resumed.Advance(300);
        Check(resumed.Serialize() == game.Serialize(), "Riders or workers diverged after the entrance moved left.");
    }

    private void ThroughShaft()
    {
        var game = new GameSession(catalog, rules, locations);
        Must(game.BuildLobby(0, 5, 18, 3));
        Must(game.World.BuildFloorSpan(3, 5, 18));
        Must(game.BuildRoom("office", 8, 3));
        Must(game.Transport.InstallBank(new BankDefinition(1, 7, 0, 3, [0, 3], TravelTicksPerFloor: 60), rules.ElevatorCostMinor));
        bool InVoid() => game.Transport.Cars.Any(c => c.PassengerCount > 0 && c.DrawFloor is > 1 and < 2);
        for (int i = 0; i < 900 && !InVoid(); i++) game.Step();
        Check(InVoid(), "A passenger must actually be traveling through the upper void.");
        var json = game.Serialize();
        var resumed = GameSession.Deserialize(catalog, rules, locations, json);
        Check(json == resumed.Serialize() && resumed.Transport.Banks.Single().Definition.Landings!.SequenceEqual(new[] { 0, 3 })
            && !resumed.Transport.CanReach(0, 7, 1, 7) && resumed.Transport.CanReach(0, 7, 3, 7),
            "The moving car reset, lost its route, or was given a false interior landing.");
        resumed.Advance(180);
        game.Advance(180);
        Check(json != resumed.Serialize() && game.Serialize() == resumed.Serialize(), "The restored car or passengers diverged.");
        var forged = JsonNode.Parse(json)!;
        forged["transport"]!["banks"]![0]!["definition"]!["landings"] = new JsonArray(0, 1, 3);
        try { GameSession.Deserialize(catalog, rules, locations, forged.ToJsonString()); }
        catch (SaveValidationException) { return; }
        throw new InvalidOperationException("The loader accepted a disabled landing inside the open hall.");
    }
}
