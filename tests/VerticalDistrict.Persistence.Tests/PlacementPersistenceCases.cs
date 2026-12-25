using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Persistence.Tests;

internal sealed class PlacementPersistenceCases(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
{
    public (string Name, Action Test)[] Cases() =>
    [
        ("Genuine schema-eight separate shafts preserve moving cars, room geometry, queues and money", LegacyPlacement),
        ("Co-located rooms and complete connections save in either construction order", Coexistence),
        ("Compact legacy save maps coincident car records onto one shaft without losing passengers", LegacySharedShaft),
        ("Compact coordinated cars preserve unique passengers and exact saved continuation", CompactContinuation),
        ("Saved live extensions retain installation identity, passengers, disabled new stops and exact charges", ExtensionContinuation),
        ("Placement save metadata rejects invalid landings, types, missing fields and incompatible geometry", CorruptPlacement),
        ("Saved placement uses the same per-family room, width and clearance validation as construction", SharedPlacementValidation),
        ("Placement profile fingerprints preserve historical fields and reject current profile substitution", ProfileBoundary),
        ("Adjacent installations retain legacy spacing on load and resave without changing new districts", TransitSpacing),
        ("Narrow stairs retain their footprint and riders while new flights take three bays", StairWidthMigration),
        ("Escalator migration keeps one-bay lanes, mixed stair widths and active riders", EscalatorWidthMigration),
        ("Single-lane profiles restore both directions and preserve active escalator rides", EscalatorLaneMigration),
        ("Two and three-floor escalators restore mid-ride on the same lobby landings", LobbyEscalatorContinuation),
        ("Landing and placement arrays remain detached through capture and restore", DetachedPlacement),
        ("Rejected placement candidates preserve the last good primary, backup and live session", LastGoodPlacement)
    ];

    private GameSession Read(string json, SimulationRules? balance = null) => GameSession.Deserialize(catalog, balance ?? rules, locations, json);
    private static JsonObject Node(string json) => JsonNode.Parse(json)!.AsObject();
    private static JsonObject Definition(JsonObject root) => root["transport"]!["banks"]![0]!["definition"]!.AsObject();
    private static string Fixture() => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "schema8-separate-shafts-active.json"));

    private void LegacyPlacement()
    {
        var original = Node(Fixture()); Equal(8, original["schemaVersion"]!.GetValue<int>());
        var game = Read(original.ToJsonString()); var current = Node(game.Serialize());
        Check(game.World.SiteWidth == ConstructionWorld.Width &&
            game.World.Floors.Where(level => level != 0).All(level =>
                game.World.FloorMask(level) == ConstructionWorld.SpanMask(0, ConstructionWorld.LegacyWidth)),
            "The original occupied building gained unpaid slabs during expansion.");
        CatalogueMigration.ExpectExpandedCatalogue(original, catalog);
        Equal(10, game.CaptureSnapshot().SchemaVersion); Equal(4, game.Transport.CaptureSnapshot().SchemaVersion);
        foreach (var property in new[] { "world", "people", "operations", "management", "finance", "tick", "randomState", "nextPersonId" })
            Check(JsonNode.DeepEquals(original[property], current[property]), "Placement migration altered authoritative state: " + property);
        var projected = current["transport"]!.DeepClone().AsObject(); projected["schemaVersion"] = 3;
        foreach (var connection in projected["stairs"]!.AsArray().OfType<JsonObject>())
        {
            Check(connection["legacyNarrow"]!.GetValue<bool>(), "An original flight lost its one-bay footprint.");
            connection.Remove("legacyNarrow");
        }
        foreach (var bank in projected["banks"]!.AsArray().OfType<JsonObject>())
        { bank["definition"]!.AsObject().Remove("landings"); bank["definition"]!.AsObject().Remove("typeId"); }
        Check(JsonNode.DeepEquals(original["transport"], projected), "Migration moved a car, passenger, connection or queue.");
        var definition = game.Transport.Banks.Single().Definition;
        Check(definition.Landings!.SequenceEqual(Enumerable.Range(0, 7)), "Old extent lost landing opportunities.");
        Check(definition.Stops.SequenceEqual(new[] { 0, 3, 6 }), "Migration changed enabled stops.");
        Equal("local", definition.TypeId); Equal(28, game.Transport.Cars.Single(car => car.CarId == 2).X);
        Equal(4, game.Transport.Journeys.Count(j => j.State == JourneyState.Riding));
        var resumed = Read(game.Serialize()); Equal(game.Serialize(), resumed.Serialize());
        game.Advance(1400); resumed.Advance(1400); Equal(game.Serialize(), resumed.Serialize());
        Equal(4, game.World.Ledger.Count(row => row.Category == "Transport.Construction"));
    }

    private GameSession CoLocated(bool roomsFirst = true)
    {
        var game = new GameSession(catalog, rules, locations, sandbox: true);
        for (var floor = 1; floor <= 3; floor++) Must(game.World.BuildFloor(floor));
        void Rooms()
        {
            Must(game.BuildRoom("lobby", 0, 0));
            for (var floor = 1; floor <= 3; floor++) Must(game.BuildRoom("office", 0, floor));
        }
        if (roomsFirst) Rooms();
        Must(game.Transport.InstallBank(new BankDefinition(1, 0, 0, 3, [0, 3], Capacity: 2, TravelTicksPerFloor: 4,
            AdditionalShafts: [new(2, 0)]), rules.ElevatorCostMinor * 2));
        Must(game.Transport.BuildStair(0, 2, rules.StairCostMinor));
        Must(game.Transport.BuildEscalator(1, 6, 1, rules.EscalatorCostMinor));
        if (!roomsFirst) Rooms();
        return game;
    }

    private void Coexistence()
    {
        foreach (var roomsFirst in new[] { true, false })
        {
            var game = CoLocated(roomsFirst); var json = game.Serialize(); Equal(json, Read(json).Serialize());
            Equal(4, game.World.Rooms.Count); Equal(2, game.Transport.Stairs.Count);
            Check(game.World.Rooms.Where(room => room.Floor > 0).All(room => room.X == 0 && room.DefinitionId == "office"), "Co-location split or replaced a room.");
            game.Advance(550); Equal(game.Serialize(), Read(game.Serialize()).Serialize());
        }
    }

    private void LegacySharedShaft()
    {
        var game = CoLocated();
        Until(game, () => game.Transport.Cars.All(car => car.PassengerCount > 0), 800);
        var original = Node(game.Serialize());
        var second = original["transport"]!["banks"]![0]!["additionalCars"]![0]!.AsObject();
        Equal(2, second["slot"]!.GetValue<int>());
        Equal(1, second["shaftId"]!.GetValue<int>());
        second.Remove("slot");
        second.Remove("shaftId");
        Definition(original)["additionalShafts"]!.AsArray().Add(new JsonObject { ["x"] = 0, ["id"] = 2 });
        var migrated = Read(original.ToJsonString());
        Equal(1, migrated.Transport.PhysicalShafts(migrated.Transport.Banks.Single().Definition).Length);
        Equal(game.Serialize(), migrated.Serialize());
        game.Advance(300);
        migrated.Advance(300);
        Equal(game.Serialize(), migrated.Serialize());
    }

    private void CompactContinuation()
    {
        var game = CoLocated(); Until(game, () => game.Transport.Cars.All(car => car.PassengerCount > 0), 800);
        var occupied = game.Transport.Cars.SelectMany(car => car.PassengerIds).ToArray();
        Equal(occupied.Length, occupied.Distinct().Count()); Check(game.Transport.Cars.All(car => car.X == 0), "Compact cars gained separate physical bays.");
        var resumed = Read(game.Serialize());
        for (var step = 0; step < 900; step++)
        {
            game.Step(); resumed.Step();
            if (step % 41 == 0) { Equal(game.Serialize(), resumed.Serialize()); resumed = Read(resumed.Serialize()); }
        }
        Equal(game.Serialize(), resumed.Serialize());
        Check(game.People.Any(person => person.Activity == PersonActivity.Visiting && game.World.Rooms.Single(room => room.Id == person.RoomId).Floor == 3), "Compact transport never delivered an upper-floor worker.");
    }

    private void CorruptPlacement()
    {
        var json = CoLocated().Serialize();
        foreach (Action<JsonObject> corrupt in new Action<JsonObject>[]
        {
            root => Definition(root).Remove("landings"), root => Definition(root)["landings"] = null,
            root => Definition(root)["landings"] = new JsonArray(0, 0, 3),
            root => Definition(root)["landings"] = new JsonArray(0, 1),
            root => Definition(root)["landings"] = new JsonArray(0, 1, 2, 3, 4),
            root => Definition(root).Remove("typeId"), root => Definition(root)["typeId"] = null,
            root => Definition(root)["typeId"] = "unknown", root => Definition(root)["typeId"] = "service",
            root => Definition(root)["additionalShafts"]!.AsArray().Add(new JsonObject { ["id"] = 1, ["x"] = 0 }),
            root => root["transport"]!["banks"]![0]!["additionalCars"]![0]!["shaftId"] = 2,
            root => root["transport"]!["banks"]![0]!["additionalCars"]![0]!["slot"] = 9,
            root => root["transport"]!["banks"]![0]!["additionalCars"]![0]!["slot"] = 1,
            root => root["transport"]!["stairs"]![0]!["x"] = 0,
            root => root["transport"]!["stairs"]!.AsArray().Add(root["transport"]!["stairs"]![0]!.DeepClone()),
            root => root["transport"]!["schemaVersion"] = 3, root => root["schemaVersion"] = 8
        }) Reject(json, corrupt);
    }

    private void ExtensionContinuation()
    {
        foreach (var legacy in new[] { false, true })
        {
            var game = legacy ? Read(Fixture()) : CoLocated();
            if (!legacy) Until(game, () => game.Transport.Cars.Any(car => car.State == CarState.Traveling && car.PassengerCount > 0), 800);
            var oldTop = game.Transport.Banks.Single().Definition.MaxFloor;
            Must(game.World.BuildFloor(-1));
            Must(game.World.BuildFloorSpan(oldTop + 1, 0, legacy ? ConstructionWorld.LegacyWidth : game.World.SiteWidth));
            var before = game.Transport.CaptureSnapshot(); var balance = game.World.CashMinor; var ledgerCount = game.World.Ledger.Count;
            var expected = game.World.FloorCostMinor * 2 * (legacy ? 2 : 1);
            var preview = game.Transport.ValidateResizeBank(1, -1, oldTop + 1, game.World.FloorCostMinor);
            Must(preview); Equal(expected, preview.CostMinor);
            Must(game.Transport.ResizeBank(1, -1, oldTop + 1, game.World.FloorCostMinor));
            Equal(balance - expected, game.World.CashMinor); Equal(ledgerCount + 1, game.World.Ledger.Count);
            var after = game.Transport.CaptureSnapshot(); Equal(1, after.Banks.Single().Definition.Id);
            Equal(JsonSerializer.Serialize(before.Banks[0].Car), JsonSerializer.Serialize(after.Banks[0].Car));
            Equal(JsonSerializer.Serialize(before.Banks[0].AdditionalCars), JsonSerializer.Serialize(after.Banks[0].AdditionalCars));
            Equal(JsonSerializer.Serialize(before.Journeys), JsonSerializer.Serialize(after.Journeys));
            Check(after.Banks[0].Definition.Stops.SequenceEqual(before.Banks[0].Definition.Stops), "Extension silently enabled new stops.");
            Check(after.Banks[0].Definition.Landings!.Contains(-1) && after.Banks[0].Definition.Landings!.Contains(oldTop + 1), "Extension lost new landing opportunities.");
            var saved = game.Serialize(); Equal(saved, Read(saved).Serialize());
            Must(game.Transport.ResizeBank(1, -1, oldTop + 1, game.World.FloorCostMinor)); Equal(saved, game.Serialize());
            Check(!game.Transport.ResizeBank(1, 0, oldTop, game.World.FloorCostMinor).Success, "Occupied installation accepted shortening.");
            Equal(saved, game.Serialize());
            var resumed = Read(saved); game.Advance(900); resumed.Advance(900); Equal(game.Serialize(), resumed.Serialize());
        }
    }

    private void SharedPlacementValidation()
    {
        var game = CoLocated();
        // The wider stair puts the escalator beyond the first five-bay office.
        // Keep a tenant at that landing for the escalator-only exclusion case.
        Must(game.BuildRoom("office", 5, 2));
        var snapshot = game.Transport.CaptureSnapshot();
        var noRooms = rules.Transport with { Placement = rules.Transport.Placement.Select(rule => rule with { AllowsRooms = false }).ToArray() };
        RejectedTransport(() => TransportSystem.RestoreSnapshot(game.World, snapshot, noRooms));
        var wide = rules.Transport with { Placement = rules.Transport.Placement.Select(rule => rule with { WidthBays = 3 }).ToArray() };
        RejectedTransport(() => TransportSystem.RestoreSnapshot(game.World, snapshot, wide));
        var clearance = rules.Transport with { Placement = rules.Transport.Placement.Select(rule => rule with { HorizontalClearanceBays = 1 }).ToArray() };
        RejectedTransport(() => TransportSystem.RestoreSnapshot(game.World, snapshot, clearance));
        var onlyEscalatorExcluded = rules.Transport with { Placement = rules.Transport.Placement.Select(rule => rule.Family == TransportFamily.Escalator ? rule with { AllowsRooms = false } : rule).ToArray() };
        RejectedTransport(() => TransportSystem.RestoreSnapshot(game.World, snapshot, onlyEscalatorExcluded));
        var doubleWidth = rules.Transport with { Placement = rules.Transport.Placement.Select(rule => rule.Family == TransportFamily.PublicElevator ? rule with { WidthBays = 2 } : rule).ToArray() };
        var world = new ConstructionWorld(catalog, 1_000_000_000, 7); Must(world.BuildFloor(1));
        var empty = new TransportSystem(world, doubleWidth);
        Must(empty.InstallBank(new BankDefinition(1, 20, 0, 1, [0, 1], AdditionalShafts: [new(2, 22)])));
        var clean = empty.CaptureSnapshot(); TransportSystem.RestoreSnapshot(world, clean, doubleWidth);
        clean.Banks[0].Definition.AdditionalShafts![0] = new(2, 21);
        RejectedTransport(() => TransportSystem.RestoreSnapshot(world, clean, doubleWidth));
        Equal(game.Serialize(), Read(game.Serialize()).Serialize());
    }

    private void ProfileBoundary()
    {
        var old = Fixture(); var current = Read(old).Serialize();
        var projected = JsonSerializer.SerializeToNode(rules, SimulationRules.JsonOptions)!.AsObject();
        CatalogueMigration.BeforeShops(projected);
        var businesses = projected["businesses"]!.AsArray();
        businesses.Remove(businesses.Single(b => (string?)b?["id"] == "public-restroom"));
        var transport = projected["transport"]!.AsObject();
        transport.Remove("placement"); transport.Remove("localStopsAtEveryFloor"); transport.Remove("expressStopsAtEveryFloor");
        transport.Remove("escalatorIncludesReturnLane");
        var oldHash = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(projected, SimulationRules.JsonOptions)));
        Equal(Node(old)["rulesFingerprint"]!.GetValue<string>(), oldHash);
        Reject(current, root => root["rulesFingerprint"] = oldHash);
        Reject(old, root => root["rulesFingerprint"] = Node(current)["rulesFingerprint"]!.DeepClone());
        Reject(old, root => Definition(root).Remove("serviceOnly"));
        Reject(old, root => Definition(root)["minFloor"] = "zero");
        Reject(old, root => Definition(root)["maxFloor"] = int.MaxValue);
        var changedJson = JsonSerializer.SerializeToNode(rules, SimulationRules.JsonOptions)!.AsObject();
        changedJson["transport"]!["stairTravelTicks"] = rules.Transport.StairTravelTicks + 1;
        var changed = SimulationRules.Load(changedJson.ToJsonString(), catalog);
        Rejected(() => Read(old, changed)); Rejected(() => Read(current, changed));
        foreach (var field in new[] { "placement", "localStopsAtEveryFloor", "expressStopsAtEveryFloor" })
        {
            var missing = JsonSerializer.SerializeToNode(rules, SimulationRules.JsonOptions)!.AsObject(); missing["transport"]!.AsObject().Remove(field);
            try { SimulationRules.Load(missing.ToJsonString(), catalog); throw new InvalidOperationException("Missing placement rule field accepted: " + field); }
            catch (ContentValidationException) { }
        }
    }

    private void TransitSpacing()
    {
        var oldContent = JsonSerializer.SerializeToNode(rules, SimulationRules.JsonOptions)!;
        foreach (var placement in oldContent["transport"]!["placement"]!.AsArray())
            placement!.AsObject().Remove("minimumTransitGapBays");
        var oldRules = SimulationRules.Load(oldContent.ToJsonString(), catalog);
        var game = new GameSession(catalog, oldRules, locations, sandbox: true);
        Must(game.World.BuildFloor(1));
        Must(game.BuildRoom("lobby", 0, 0));
        Must(game.BuildRoom("office", 0, 1));
        Must(game.Transport.InstallBank(new(1, 0, 0, 1, [0, 1])));
        Must(game.Transport.BuildStair(0, 1));
        var saved = game.Serialize();
        var restored = Read(saved);
        Equal(saved, restored.Serialize());
        Check(restored.Rules.Transport.Placement.All(p => p.MinimumTransitGapBays == 0),
            "The historical session changed its rules profile.");
        Must(restored.Transport.BuildEscalator(0, 4, -1));
        Equal(restored.Serialize(), Read(restored.Serialize()).Serialize());
        var fresh = new GameSession(catalog, rules, locations);
        Must(fresh.World.BuildFloor(1));
        Must(fresh.Transport.InstallBank(new(1, 0, 0, 1, [0, 1])));
        Check(!fresh.Transport.BuildStair(0, 1).Success, "Loading an old save changed new-game rules.");
        Reject(saved, root => root["rulesFingerprint"] = fresh.CaptureSnapshot().RulesFingerprint);
        oldContent["transport"]!["stairTravelTicks"] = rules.Transport.StairTravelTicks + 1;
        Rejected(() => Read(saved, SimulationRules.Load(oldContent.ToJsonString(), catalog)));
    }

    private void StairWidthMigration()
    {
        foreach (bool gap in new[] { false, true })
        {
            var oldContent = JsonSerializer.SerializeToNode(rules, SimulationRules.JsonOptions)!;
            foreach (var placement in oldContent["transport"]!["placement"]!.AsArray().OfType<JsonObject>())
            {
                if (placement["family"]!.GetValue<string>() == "Stair") placement["widthBays"] = 1;
                if (!gap) placement.Remove("minimumTransitGapBays");
            }
            var game = new GameSession(catalog, SimulationRules.Load(oldContent.ToJsonString(), catalog), locations, sandbox: true);
            Must(game.BuildRoom("lobby", 0, 0));
            Must(game.World.BuildFloor(1));
            Must(game.Transport.BuildStair(0, 4, rules.StairCostMinor));
            Must(game.Transport.BuildEscalator(0, gap ? 6 : 5, -1, rules.EscalatorCostMinor));
            Must(game.BuildRoom("office", 0, 1));
            Until(game, () => game.Transport.Journeys.Any(j => j.DrawFloor is > 0 and < 1), 1200);
            var original = game.Serialize();
            var migrated = Read(original);
            var transport = migrated.Transport;
            var narrow = transport.Stairs.Single(s => s.Direction == 0);
            Equal(3, transport.Ruleset.PlacementFor(TransportFamily.Stair).WidthBays);
            Equal(gap ? 1 : 0, transport.Ruleset.PlacementFor(TransportFamily.Stair).MinimumTransitGapBays);
            Check(narrow.LegacyNarrow && transport.ConnectionWidth(narrow) == 1 && narrow.X == 4,
                "The old stair moved or expanded into its neighbor.");
            Check(!transport.Stairs.Single(s => s.Direction != 0).LegacyNarrow, "Escalator became a legacy stair.");
            Check(JsonNode.DeepEquals(Node(original)["transport"]!["journeys"], Node(migrated.Serialize())["transport"]!["journeys"])
                && game.World.Ledger.SequenceEqual(migrated.World.Ledger), "The migration changed a rider or charge.");
            Reject(migrated.Serialize(), root => root["transport"]!["stairs"]![0]!.AsObject().Remove("legacyNarrow"));
            Reject(original, root => root["transport"]!["stairs"]![0]!["legacyNarrow"] = true);
            var resumed = Read(migrated.Serialize());
            migrated.Advance(300); resumed.Advance(300); Equal(migrated.Serialize(), resumed.Serialize());
            Must(transport.BuildStair(0, 10, rules.StairCostMinor));
            Equal(3, transport.ConnectionWidth(transport.Stairs.Single(s => s.X == 10)));
            Check(!transport.BuildStair(0, migrated.World.SiteWidth - 1).Success,
                "Migrating a narrow stair unlocked one-bay purchases.");
            Equal(migrated.Serialize(), Read(migrated.Serialize()).Serialize());
        }
    }

    private void EscalatorWidthMigration()
    {
        foreach (bool gap in new[] { false, true })
        foreach (bool oldStairs in new[] { false, true })
        {
            var oldContent = JsonSerializer.SerializeToNode(rules, SimulationRules.JsonOptions)!;
            foreach (var placement in oldContent["transport"]!["placement"]!.AsArray().OfType<JsonObject>())
            {
                string family = placement["family"]!.GetValue<string>();
                if (family == "Escalator" || oldStairs && family == "Stair") placement["widthBays"] = 1;
                if (!gap) placement.Remove("minimumTransitGapBays");
            }
            var game = new GameSession(catalog, SimulationRules.Load(oldContent.ToJsonString(), catalog), locations, sandbox: true);
            Must(game.BuildRoom("lobby", 0, 0));
            Must(game.World.BuildFloor(1));
            Must(game.Transport.BuildEscalator(0, 1, 1, rules.EscalatorCostMinor));
            Must(game.Transport.BuildStair(0, gap ? 3 : 2, rules.StairCostMinor));
            Must(game.Transport.BuildEscalator(0, 8, -1, rules.EscalatorCostMinor));
            Must(game.BuildRoom("office", 0, 1));
            Until(game, () => game.Transport.Journeys.Any(j => j.X == 1 && j.DrawFloor is > 0 and < 1), 1200);
            string original = game.Serialize();
            var migrated = Read(original);
            var transport = migrated.Transport;
            foreach (var connection in transport.Stairs)
            {
                bool narrow = oldStairs || connection.Direction != 0;
                Equal(narrow, connection.LegacyNarrow);
                Equal(narrow ? 1 : 3, transport.ConnectionWidth(connection));
            }
            Equal(3, transport.Ruleset.PlacementFor(TransportFamily.Escalator).WidthBays);
            Equal(gap ? 1 : 0, transport.Ruleset.PlacementFor(TransportFamily.Escalator).MinimumTransitGapBays);
            Check(JsonNode.DeepEquals(Node(original)["transport"]!["journeys"], Node(migrated.Serialize())["transport"]!["journeys"])
                && game.World.Ledger.SequenceEqual(migrated.World.Ledger), "Migration changed an escalator rider or charge.");
            Reject(original, root => root["transport"]!["stairs"]![0]!["legacyNarrow"] = true);
            Reject(migrated.Serialize(), root => root["transport"]!["stairs"]![0]!.AsObject().Remove("legacyNarrow"));
            oldContent["transport"]!["escalatorTravelTicks"] = rules.Transport.EscalatorTravelTicks + 1;
            Rejected(() => Read(original, SimulationRules.Load(oldContent.ToJsonString(), catalog)));
            var resumed = Read(migrated.Serialize());
            migrated.Advance(300); resumed.Advance(300); Equal(migrated.Serialize(), resumed.Serialize());
            Must(transport.RemoveStair(0, 8));
            Must(transport.BuildEscalator(0, 8, -1, rules.EscalatorCostMinor));
            Equal(3, transport.ConnectionWidth(transport.Stairs.Single(s => s.X == 8)));
            Check(!transport.BuildEscalator(0, migrated.World.SiteWidth - 1, 1).Success, "New escalator used a legacy width.");
            Equal(migrated.Serialize(), Read(migrated.Serialize()).Serialize());
        }
    }

    private void LobbyEscalatorContinuation()
    {
        foreach (int height in new[] { 2, 3 })
        {
            var game = new GameSession(catalog, rules, locations, sandbox: true);
            Must(game.BuildLobby(0, 0, 12, height));
            Must(game.BuildFloorSpan(height, 0, 12));
            Must(game.Transport.BuildStairRun(0, 1, height, rules.EscalatorCostMinor, 1));
            Must(game.BuildRoom("office", 0, height));
            Until(game, () => game.Transport.Journeys.Any(j => j.DrawFloor is > 1 and < 2), 1200);
            var save = game.Serialize();
            var resumed = Read(save);
            Equal(save, resumed.Serialize());
            Check(resumed.Transport.CanReach(height, 0, 0, 0) && !resumed.World.HasFloor(1, 1),
                "The return lane lost access or added an unpaid floor.");
            game.Advance(300); resumed.Advance(300); Equal(game.Serialize(), resumed.Serialize());
        }
    }

    private void EscalatorLaneMigration()
    {
        var old = JsonSerializer.SerializeToNode(rules, SimulationRules.JsonOptions)!;
        var profile = old["transport"]!.AsObject();
        profile["escalatorIncludesReturnLane"] = false;
        var loaded = SimulationRules.Load(old.ToJsonString(), catalog);
        Check(loaded.Transport.EscalatorIncludesReturnLane, "Old explicit false disabled the return lane.");
        var game = new GameSession(catalog, loaded, locations, sandbox: true);
        Must(game.BuildLobby(0, 0, 12, 1));
        Must(game.BuildFloorSpan(1, 0, 12));
        Must(game.Transport.BuildEscalator(0, 1, 1, rules.EscalatorCostMinor));
        Must(game.BuildRoom("office", 0, 1));
        var escalator = profile["placement"]!.AsArray().Single(p => p!["family"]!.GetValue<string>() == "Escalator")!;
        foreach (int direction in new[] { 1, -1 })
        {
            if (direction == -1) game.Advance(rules.For("office")!.CloseHour * 3600 - game.ClockOriginSeconds - (int)game.Tick - 1);
            Until(game, () => game.Transport.Journeys.Any(j => j.Floor == (direction == 1 ? 0 : 1)
                && j.DrawFloor is > 0 and < 1), 1200);
            foreach (int width in new[] { 3, 1 })
            foreach (bool explicitFalse in new[] { true, false })
            {
                escalator["widthBays"] = width;
                if (explicitFalse) profile["escalatorIncludesReturnLane"] = false;
                else profile.Remove("escalatorIncludesReturnLane");
                var source = Node(game.Serialize());
                source["transport"]!["stairs"]![0]!["direction"] = direction;
                source["rulesFingerprint"] = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(old, SimulationRules.JsonOptions)));
                var migrated = Read(source.ToJsonString());
                var installed = migrated.Transport.Stairs.Single();
                Equal(direction, installed.Direction);
                Equal(width, migrated.Transport.ConnectionWidth(installed));
                Check(JsonNode.DeepEquals(source["transport"]!["journeys"], Node(migrated.Serialize())["transport"]!["journeys"])
                    && game.World.Ledger.SequenceEqual(migrated.World.Ledger), "Pairing changed a rider or charge.");
                Check(migrated.Transport.CanReach(1, 0, 0, 0) && migrated.Transport.CanReach(0, 0, 1, 0),
                    "An old escalator still requires a separate return installation.");
                var resumed = Read(migrated.Serialize());
                migrated.Advance(300); resumed.Advance(300); Equal(migrated.Serialize(), resumed.Serialize());
            }
        }
    }

    private void DetachedPlacement()
    {
        var game = CoLocated(); var before = game.Serialize(); var snapshot = game.Transport.CaptureSnapshot();
        var restored = TransportSystem.RestoreSnapshot(game.World, snapshot, rules.Transport);
        var saved = JsonSerializer.Serialize(restored.CaptureSnapshot());
        snapshot.Banks[0].Definition.Landings![0] = 99;
        snapshot.Banks[0].Definition.Stops[0] = 99;
        var cars = snapshot.Banks[0].AdditionalCars!;
        cars[0].Passengers.AsSpan().Fill(99);
        cars[0] = cars[0] with { ShaftId = 20, Slot = 31 };
        snapshot.Banks[0] = snapshot.Banks[0] with
        {
            Definition = snapshot.Banks[0].Definition with { AdditionalShafts = [new(20, 31)] }
        };
        var profile = game.Transport.Ruleset; var placements = profile.Placement; placements[0] = placements[0] with { WidthBays = 8 };
        var view = game.Transport.Banks.Single().Definition; view.Landings![0] = 98;
        Equal(before, game.Serialize()); Equal(saved, JsonSerializer.Serialize(restored.CaptureSnapshot()));
        Equal(3, profile.PlacementFor(TransportFamily.Stair).WidthBays);
    }

    private void LastGoodPlacement()
    {
        var game = CoLocated(); var first = game.Serialize(); game.Advance(333); var second = game.Serialize();
        var directory = Path.Combine(Path.GetTempPath(), "vd-placement-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "tower.json");
        bool Valid(string json) { try { Read(json); return true; } catch (SaveValidationException) { return false; } }
        try
        {
            SaveFileStore.Save(path, first, Valid); SaveFileStore.Save(path, second, Valid);
            var bad = Node(second); Definition(bad)["landings"] = new JsonArray(0);
            Rejected(() => SaveFileStore.Save(path, bad.ToJsonString(), Valid));
            Equal(second, SaveFileStore.Load(path)); Equal(first, SaveFileStore.LoadBackup(path)); Equal(second, game.Serialize());
        }
        finally { foreach (var file in Directory.EnumerateFiles(directory)) File.Delete(file); Directory.Delete(directory); }
    }

    private void Reject(string json, Action<JsonObject> corrupt) { var root = Node(json); corrupt(root); Rejected(() => Read(root.ToJsonString())); }
    private static void Rejected(Action action)
    { try { action(); } catch (SaveValidationException) { return; } throw new InvalidOperationException("Invalid placement save accepted."); }
    private static void RejectedTransport(Action action)
    { try { action(); } catch (ArgumentException) { return; } throw new InvalidOperationException("Invalid transport placement accepted."); }
    private static void Until(GameSession game, Func<bool> condition, int limit)
    { for (var step = 0; step < limit && !condition(); step++) game.Step(); Check(condition(), "Required placement fixture state was not reached."); }
    private static void Must(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private static void Equal<T>(T expected, T actual) => Check(EqualityComparer<T>.Default.Equals(expected, actual), $"Expected {expected}, got {actual}.");
}
