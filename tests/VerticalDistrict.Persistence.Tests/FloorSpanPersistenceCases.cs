using System.Text.Json;
using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;
using static VerticalDistrict.Core.ConstructionWorld;

namespace VerticalDistrict.Persistence.Tests;

internal sealed class FloorSpanPersistenceCases(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
{
    public (string Name, Action Test)[] Cases() =>
    [
        ("Fragmented and rejoined floor purchases restore exact coverage, costs and demolition history", SpanHistory),
        ("Standalone construction schemas one and two upgrade full slabs and retain old charges", LegacyFullSlabs),
        ("Malformed, unsupported, overlapping and repriced floor-span histories are rejected", InvalidSpanHistory),
        ("Saved multi-storey rooms require the whole footprint at the moment of construction", HistoricalRoomSupport),
        ("Populated floor extensions restore separate wings, passengers, contracts and service assignments", LiveExtension)
    ];

    private ConstructionWorld Read(string json) => ConstructionSaveCodec.Deserialize(catalog, json);
    private static string Write(ConstructionWorld world) => ConstructionSaveCodec.Serialize(world);
    private static void Must(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private void SpanHistory()
    {
        var world = new ConstructionWorld(catalog);
        Must(world.BuildFloorSpan(1, 3, 6));
        Must(world.BuildFloorSpan(1, 10, 14));
        Must(world.BuildFloorSpan(1, 1, 9));
        Must(world.BuildFloorSpan(2, 4, 8));
        Must(world.BuildFloorSpan(-1, 30, 32));
        Must(world.BuildFloorSpan(-1, 0, 2));
        var json = Write(world);
        Check(world.CaptureSnapshot().SchemaVersion == 3, "Partial purchases require construction schema 3.");
        var restored = Read(json);
        Check(json == Write(restored) && restored.FloorMask(1) == (SpanMask(1, 9) | SpanMask(10, 14))
            && restored.FloorMask(2) == SpanMask(4, 8) && restored.FloorMask(-1) == 0xc0000003u,
            "A disjoint wing, overlapping extension or high-order basement bay changed during load.");
        Check(restored.Ledger[2].AddedFloorMask == (SpanMask(1, 3) | SpanMask(6, 9)),
            "The extension must record only the missing bays on both sides.");
        foreach (var active in new[] { world, restored })
        {
            Must(active.BuildFloorSpan(1, 4, 8));
            Check(Write(active) == json, "A purchase over a covered range changed the serialized state.");
            Must(active.BuildFloorSpan(1, 8, 11));
            Check(active.Covers(1, 1, 14), "Joining the two wings left an unfilled bay.");
            Must(active.DemolishFloor(2));
            Must(active.DemolishFloor(1));
            Must(active.DemolishFloor(-1));
        }
        Check(Write(restored) == Write(world) && Write(Read(Write(world))) == Write(world)
            && world.CaptureSnapshot().SchemaVersion == 3 && world.Floors.SequenceEqual(new[] { 0 }),
            "Demolition failed to preserve the span charges or left a phantom structural level.");
        Must(restored.BuildFloorSpan(-1, 28, 31));
        Check(Read(Write(restored)).FloorMask(-1) == SpanMask(28, 31), "Rebuilding a demolished floor revived old bays.");
    }

    private void LegacyFullSlabs()
    {
        var initial = new ConstructionWorld(catalog);
        Must(initial.BuildFloor(-1)); Must(initial.BuildFloor(1));
        Must(initial.BuildRoom("office", Width - catalog.Get("office").Width, 1));
        var original = Write(initial);
        var old = JsonNode.Parse(original)!.AsObject();
        old["schemaVersion"] = 1;
        old.Remove("clock");
        foreach (var legacy in new[] { old.ToJsonString(), original })
        {
            var restored = Read(legacy);
            Check(Write(restored) == original && !original.Contains("addedFloorMask")
                && restored.CaptureSnapshot().SchemaVersion == 2 && restored.FloorMask(1) == uint.MaxValue
                && restored.FloorMask(-1) == uint.MaxValue, "Legacy full-width purchases were reinterpreted.");
            var cash = restored.CashMinor;
            Must(restored.BuildFloorSpan(2, 27, 32));
            var next = Read(Write(restored));
            Check(next.CashMinor == cash - FloorSpanCost(catalog.FloorConstructionCostMinor, 0, SpanMask(27, 32))
                && next.FloorMask(2) == SpanMask(27, 32) && next.Ledger.Take(initial.Ledger.Count).SequenceEqual(initial.Ledger),
                "The first partial purchase after migration changed historical money, timestamps or coverage.");
            var imported = GameSession.Deserialize(catalog, rules, locations, Write(next));
            var resumed = GameSession.Deserialize(catalog, rules, locations, imported.Serialize());
            Check(imported.Serialize() == resumed.Serialize() && resumed.World.FloorMask(2) == next.FloorMask(2),
                "Importing a standalone span world with its ordinal history lost committed state.");
        }
    }

    private void InvalidSpanHistory()
    {
        var world = new ConstructionWorld(catalog);
        Must(world.BuildFloorSpan(1, 0, 4));
        Must(world.BuildFloorSpan(1, 8, 12));
        Must(world.BuildFloorSpan(2, 8, 12));
        Must(world.ApplyOperatingTransaction(1000, 3, "Revenue.Test", null, "Receipt."));
        Must(world.DemolishFloor(2));
        var valid = Write(world);
        void Reject(Action<JsonObject> corrupt)
        {
            var edited = JsonNode.Parse(valid)!.AsObject();
            corrupt(edited);
            RejectSave(() => Read(edited.ToJsonString()));
        }
        Reject(root => root["schemaVersion"] = 2);
        Reject(root => { root["schemaVersion"] = 1; root.Remove("clock"); });
        Reject(root => root["ledger"]![0]!["addedFloorMask"] = 0);
        Reject(root => root["ledger"]![0]!["addedFloorMask"] = uint.MaxValue);
        Reject(root => root["ledger"]![0]!["addedFloorMask"] = (long)uint.MaxValue + 1);
        Reject(root => root["ledger"]![0]!["addedFloorMask"] = 0b110011);
        Reject(root => root["ledger"]![0]!.AsObject().Remove("addedFloorMask"));
        Reject(root => root["ledger"]![1]!["addedFloorMask"] = SpanMask(3, 7));
        Reject(root => root["ledger"]![2]!["addedFloorMask"] = SpanMask(10, 14));
        Reject(root => root["ledger"]![3]!["addedFloorMask"] = 1);
        Reject(root => root["ledger"]![4]!["addedFloorMask"] = 1);
        Reject(root => root["floors"] = new JsonArray(0, 1, 2));
        Reject(root =>
        {
            var ledger = root["ledger"]!.AsArray();
            ledger[0]!["amountMinor"] = (long)ledger[0]!["amountMinor"]! + 1;
            foreach (var entry in ledger) entry!["balanceAfterMinor"] = (long)entry["balanceAfterMinor"]! + 1;
            root["cashMinor"] = (long)root["cashMinor"]! + 1;
        });
        Check(valid == Write(world) && valid == Write(Read(valid)), "Rejected candidates damaged the original world.");
    }

    private void HistoricalRoomSupport()
    {
        var world = new ConstructionWorld(catalog);
        Must(world.BuildFloorSpan(1, 0, 18));
        Must(world.BuildFloorSpan(2, 0, 6));
        Must(world.BuildRoom("atrium", 0, 1));
        Must(world.BuildFloorSpan(2, 12, 18));
        var json = Write(world);
        var moved = JsonNode.Parse(json)!;
        moved["rooms"]![0]!["x"] = 3;
        RejectSave(() => Read(moved.ToJsonString()));
        moved["rooms"]![0]!["x"] = 12;
        RejectSave(() => Read(moved.ToJsonString()));
        var swapped = JsonNode.Parse(json)!;
        swapped["ledger"]![1]!["addedFloorMask"] = SpanMask(12, 18);
        swapped["ledger"]![3]!["addedFloorMask"] = SpanMask(0, 6);
        RejectSave(() => Read(swapped.ToJsonString()));
        Check(json == Write(Read(json)), "The correctly supported multi-storey room failed to roundtrip.");

        Must(world.DemolishRoom(world.Rooms.Single().Id));
        var forged = JsonNode.Parse(Write(world))!;
        // Move one paid bay from the first upper wing to the second. Both floor purchases are
        // supported and correctly billed, but a six-bay atrium could not have been built there.
        var entries = forged["ledger"]!.AsArray();
        entries[1]!["addedFloorMask"] = SpanMask(0, 5);
        entries[3]!["addedFloorMask"] = SpanMask(11, 18);
        var saving = FloorSpanCost(catalog.FloorConstructionCostMinor, SpanMask(0, 5), SpanMask(5, 6));
        entries[1]!["amountMinor"] = (long)entries[1]!["amountMinor"]! + saving;
        entries[3]!["amountMinor"] = (long)entries[3]!["amountMinor"]! - saving;
        for (var index = 1; index < 3; index++)
            entries[index]!["balanceAfterMinor"] = (long)entries[index]!["balanceAfterMinor"]! + saving;
        RejectSave(() => Read(forged.ToJsonString()));
    }

    private void LiveExtension()
    {
        // Bring normal service dispatch forward into the first rush hour while one slow car is occupied.
        var ruleJson = JsonSerializer.SerializeToNode(rules, SimulationRules.JsonOptions)!;
        ruleJson["management"]!["serviceCleanThreshold"] = 100;
        var earlyService = SimulationRules.Load(ruleJson.ToJsonString(), catalog);
        var game = new GameSession(catalog, earlyService, locations);
        Must(game.World.BuildFloorSpan(1, 0, 12));
        Must(game.World.BuildFloorSpan(1, 20, 27));
        Must(game.BuildRoom("lobby", 0, 0));
        var office = game.BuildRoom("office", 4, 1);
        Must(office);
        Must(game.BuildRoom("service-room", 8, 0));
        Must(game.Transport.InstallBank(new BankDefinition(1, 1, 0, 1, [0, 1], Capacity: 1, TravelTicksPerFloor: 120),
            rules.ElevatorCostMinor));
        Must(game.Transport.InstallBank(new BankDefinition(2, 8, 0, 1, [0, 1], ServiceOnly: true), rules.ElevatorCostMinor));
        bool IsBusy() => game.Transport.Cars.Any(c => c.BankId == 1 && c.PassengerCount > 0) && game.Tenants.Count > 0
            && game.ServiceTasks.Any(t => t.RoomId == office.EntityId && t.WorkerPersonId.HasValue);
        for (var tick = 0; tick < 1200 && !IsBusy(); tick++) game.Step();
        Check(IsBusy(), "The rush hour must include an assigned service worker, tenant and riding passenger.");
        var before = JsonNode.Parse(game.Serialize())!;
        Must(game.World.BuildFloorSpan(1, 7, 16));
        var after = JsonNode.Parse(game.Serialize())!;
        foreach (var field in new[] { "people", "operations", "management", "transport", "finance" })
            Check(JsonNode.DeepEquals(before[field], after[field]), $"Paid extension immediately altered {field}.");
        Check(JsonNode.DeepEquals(before["world"]!["rooms"], after["world"]!["rooms"]), "Extending a populated floor moved a room.");
        var saved = game.Serialize();
        var restored = GameSession.Deserialize(catalog, earlyService, locations, saved);
        Check(restored.Serialize() == saved && restored.World.FloorMask(1) == (SpanMask(0, 16) | SpanMask(20, 27)),
            "A live save altered the working tower or filled the gap.");
        foreach (var active in new[] { game, restored })
        {
            Check(active.Transport.CanReach(0, 0, 1, 15) && !active.Transport.CanReach(0, 0, 1, 22),
                "The lift must serve the first wing only.");
            Must(active.World.BuildFloorSpan(1, 15, 21));
            Check(active.Transport.CanReach(0, 0, 1, 22), "Rejoining the wings failed to restore connectivity.");
            active.Advance(300);
        }
        Check(game.Serialize() == restored.Serialize(), "Active workers, tenants or passengers diverged after restoring the wings.");
    }

    private static void RejectSave(Action load)
    {
        try { load(); }
        catch (SaveValidationException) { return; }
        throw new InvalidOperationException("A forged floor span or unsupported footprint was accepted.");
    }
}
