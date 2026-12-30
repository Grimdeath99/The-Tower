using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Persistence.Tests;

internal static class Program
{
    private static ContentCatalog _catalog = null!;
    private static string _catalogJson = "";
    private static SimulationRules _rules = null!;
    private static LocationCatalog _locations = null!;

    private static int Main(string[] args)
    {
        var path = args.Length > 0 ? args[0] : Path.Combine(Environment.CurrentDirectory, "Data", "construction.catalog.json");
        _catalogJson = File.ReadAllText(path);
        _catalog = ContentCatalog.Load(_catalogJson);
        var dataDirectory = Path.GetDirectoryName(Path.GetFullPath(path))!;
        var rulesJson = File.ReadAllText(Path.Combine(dataDirectory, "simulation.rules.json"));
        _rules = SimulationRules.Load(rulesJson, _catalog);
        var previous = CatalogueMigration.BeforeStationCapacity(_catalogJson, rulesJson);
        _locations = LocationCatalog.Load(File.ReadAllText(Path.Combine(dataDirectory, "locations.json")));
        (string Name, Action Test)[] cases =
        [
            ("Fashion shops keep six-bay purchases beside new eight- and ten-bay rooms", () => FashionStoreMigration(rulesJson)),
            ("Computer Stores retain eight bays on old lots and require ten on new lots", () => ComputerStoreMigration(rulesJson)),
            ("Eight-bay Sporting Goods Stores retain their neighbours and new stores use ten bays", () => SportingGoodsMigration(rulesJson)),
            ("Six-bay Video Game Stores retain their neighbours alongside new eight-bay stores", () => VideoGameStoreMigration(rulesJson)),
            ("Unpaid country invoices survive migration at their previous rates", CountryInvoice),
            ("Country rooms migrate in place and unlock eligible foreign designs", WorldwideMigration),
            ("Pre-country towers keep their city, ledger, active leases and layouts", () => CountryMigration(rulesJson)),
            ("Roundtrip preserves state, transaction sequence, and next room IDs", Roundtrip),
            ("Operating debt survives roundtrip without structural invalidation", OperatingDebt),
            ("Operating input validation and overflow are atomic", OperatingValidation),
            ("Rank promotion validates monotonic range without topology change", Promotion),
            ("Snapshot arrays are detached from their source world", DetachedSnapshot),
            ("Corrupt, truncated, null, missing, extra, and duplicate JSON are rejected", InvalidJson),
            ("Unsupported schemas and catalogue mismatches are rejected", SchemaAndFingerprint),
            ("Full catalogue metadata contributes to the fingerprint", FingerprintCoverage),
            ("Invalid floor structures and bounds are rejected", InvalidFloors),
            ("Unknown, overlapping, out-of-bounds, unsupported rooms are rejected", InvalidRooms),
            ("Invalid IDs, rank, and counters are rejected", InvalidCounters),
            ("Ledger balances, times, sequences, and entity histories are validated", InvalidLedger),
            ("Rejected load leaves the existing world usable and unchanged", LoadIsAtomic),
            ("Save replacement retains the last good document as backup", Backup),
            ("Invalid replacement cannot overwrite save or backup", FailedReplacement),
            ("Corrupt old save cannot replace the last good backup", CorruptOldFile),
            ("Storage failure preserves the prior save and backup", StorageFailure),
            ("Three autosave slots rotate without changing other slots", AutosaveSlots),
            .. new SaveLibraryCases(_catalog, _rules, _locations).Cases(),
            ("Tower names round-trip and remain optional on pre-title saves", TowerNames),
            ("Continue resolves known slots by last play, then timestamp, without touching saves", DiscoverDistricts),
            ("Broken, missing and unsupported preferred saves preserve all recovery choices", DiscoverRecovery),
            ("Seeded mixed operations resume with identical authoritative state", DeterministicContinuation),
            ("Standalone ordinal history survives simulation clock adoption", AdoptSimulationClock),
            ("Clock metadata rejects backwards, future, missing, and invalid times", InvalidClock),
            ("Live structural commands use exact paused and running session seconds", SessionClock),
            ("Schema one construction migration preserves historical ordinal timestamps", LegacyConstructionClock),
            ("Legacy session migration preserves old stamps and continues with real seconds", LegacySessionClock),
            ("Live save restores exact clocks and rejects desynchronized metadata", SessionClockRestore),
            ("Live person and bank inspection preserves state and shows physical movement", InspectPhysicalPerson),
            ("Inspection distinguishes arrival duration, visit deadline, and exit destination", InspectPersonSchedule),
            ("Elevator inspection shows transfer stops rather than final destinations", InspectTransferBank),
            ("Service inspection distinguishes assigned target, working deadline, and return depot", InspectServicePerson),
            .. new ManagementPersistenceCases(_catalog, _rules, _locations).Cases(),
            ("Utilities preserve a running legacy Utility Plant, Skybridge and ledger", () => UtilityMigration(rulesJson)),
            ("Subway capacity expands in place while preserving the original station and train schedule",
                () => StationCapacityMigration(previous.Catalog, previous.Rules)),
            ("Small Decor migration preserves existing visitors and furnishings across a mixed expansion",
                () => SmallDecorMigration(previous.Catalog, previous.Rules)),
            .. new CinemaMigrationCases(_catalog, _rules, _locations, previous.Catalog, previous.Rules).Cases(),
            .. new HotelExpansionCases(_catalog, _rules, _locations, previous.Catalog, previous.Rules).Cases(),
            .. new OwnershipPersistenceCases(_catalog, _rules, _locations).Cases(),
            .. new RetailPersistenceCases(_catalog, _rules, _locations).Cases(),
            .. new TransportPersistenceCases(_catalog, _rules, _locations).Cases(),
            .. new StandbySchedulePersistenceCases(_catalog, _rules, _locations).Cases(),
            .. new StopSchedulePersistenceCases(_catalog, _rules, _locations).Cases(),
            .. new CopyCarSettingsPersistenceCases(_catalog, _rules, _locations).Cases(),
            .. new CopyShaftSettingsPersistenceCases(_catalog, _rules, _locations).Cases(),
            .. new MultiShaftCopyPersistenceCases(_catalog, _rules, _locations).Cases(),
            .. new ActivityPersistenceCases(_catalog, _rules, _locations).Cases(),
            .. new PlacementPersistenceCases(_catalog, _rules, _locations).Cases(),
            .. new FloorSpanPersistenceCases(_catalog, _rules, _locations).Cases(),
            .. new SkySessionCases(_catalog, _rules, _locations).Cases(),
            .. new LobbyPersistenceCases(_catalog, _rules, _locations).Cases()
        ];
        var failures = 0;
        foreach (var (name, test) in cases)
        {
            try { test(); Console.WriteLine($"PASS {name}"); }
            catch (Exception error) { failures++; Console.Error.WriteLine($"FAIL {name}: {error}"); }
        }
        Console.WriteLine($"{cases.Length - failures}/{cases.Length} persistence tests passed.");
        return failures == 0 ? 0 : 1;
    }

    private static (ContentCatalog Catalog, SimulationRules Rules) BeforeVideoGames(string rulesJson, bool beforeLocalRooms = false)
    {
        var old = JsonNode.Parse(_catalogJson)!.AsObject();
        var balances = JsonNode.Parse(rulesJson)!.AsObject();
        LegacyStore.BeforeVideoGames(old);
        LegacyStore.BeforeVideoGamesRule(balances);
        if (beforeLocalRooms) Require(old.Remove("includeLocalRooms"));
        var prior = ContentCatalog.Load(old.ToJsonString());
        return (prior, SimulationRules.Load(balances.ToJsonString(), prior));
    }

    private static void FashionStoreMigration(string rulesJson)
    {
        var catalogJson = JsonNode.Parse(_catalogJson)!.AsObject();
        var balances = JsonNode.Parse(rulesJson)!.AsObject();
        LegacyStore.BeforeFashionStores(catalogJson);
        LegacyStore.BeforeFashionStoresRule(balances);
        var prior = ContentCatalog.Load(catalogJson.ToJsonString());
        var rules = SimulationRules.Load(balances.ToJsonString(), prior);
        Equal(ContentFingerprint.ForCatalog(prior), ContentFingerprint.ForCatalog(_catalog, beforeFashionStores: true));
        Equal(ContentFingerprint.ForLobbyCatalog(prior), ContentFingerprint.ForLobbyCatalog(_catalog, beforeFashionStores: true));
        Equal(ContentFingerprint.ForSkyCatalog(prior), ContentFingerprint.ForSkyCatalog(_catalog, beforeFashionStores: true));

        var source = new GameSession(prior, rules, _locations, sandbox: true);
        Success(source.BuildLobby(0, 0, 8, 1));
        string[] types = ["clothing-store", "shoe-store", "childrens-clothing", "bags-luggage"];
        for (int i = 0; i < types.Length; i++)
            Success(source.BuildRoom(types[i], 8 + i * 6, 0));
        Success(source.BuildRoom("computer-store", 32, 0));
        Success(source.BuildRoom("bags-luggage", 250, 0));
        var game = ReadSession(source.Serialize());
        Require(source.World.Ledger.SequenceEqual(game.World.Ledger));
        Require(game.World.Rooms.Single(r => r.X == 32) is { LegacyComputerStore: false, DefinitionId: "computer-store" });
        var existing = game.World.Rooms.Where(r => types.Contains(r.DefinitionId)).ToArray();
        Require(existing.Length == 5 && existing.All(r => game.World.RoomWidth(r) == 6
            && game.PresentationFor(r.Id).Capacity == (r.LegacyChildrensClothing || r.LegacyBagsLuggage ? 20 : 25)));
        Require(existing.Single(r => r.X == 8).LegacyClothingStore && existing.Single(r => r.X == 14).LegacyShoeStore
            && existing.Single(r => r.X == 20).LegacyChildrensClothing && existing.Single(r => r.X == 26).LegacyBagsLuggage);

        int next = 250;
        foreach (var type in types)
        {
            next -= type is "clothing-store" or "shoe-store" ? 10 : 8;
            Require(!game.ValidateRoom(type, next + 1, 0).Success);
            Success(game.BuildRoom(type, next, 0));
            Equal(type, game.World.Ledger[^1].ExpandedFashionStore!);
        }
        var mixed = game.Serialize();
        Equal(mixed, ReadSession(mixed).Serialize());
        var invalid = JsonNode.Parse(mixed)!;
        invalid["world"]!["ledger"]!.AsArray().Last()!.AsObject().Remove("expandedFashionStore");
        Throws<SaveValidationException>(() => ReadSession(invalid.ToJsonString()));
        Success(game.DemolishRoom(existing.Single(r => r.X == 250).Id));
        Require(!game.ValidateRoom("bags-luggage", 250, 0).Success);
        Success(game.DemolishRoom(game.World.Rooms.Single(r => r.X == next).Id));
        Equal(game.Serialize(), ReadSession(game.Serialize()).Serialize());
    }

    private static void ComputerStoreMigration(string rulesJson)
    {
        var catalogJson = JsonNode.Parse(_catalogJson)!.AsObject();
        var balances = JsonNode.Parse(rulesJson)!.AsObject();
        LegacyStore.BeforeComputerStore(catalogJson);
        LegacyStore.BeforeComputerStoreRule(balances);
        var prior = ContentCatalog.Load(catalogJson.ToJsonString());
        var rules = SimulationRules.Load(balances.ToJsonString(), prior);
        Equal(ContentFingerprint.ForCatalog(prior), ContentFingerprint.ForCatalog(_catalog, beforeComputerStore: true));
        Equal(ContentFingerprint.ForLobbyCatalog(prior), ContentFingerprint.ForLobbyCatalog(_catalog, beforeComputerStore: true));
        Equal(ContentFingerprint.ForSkyCatalog(prior), ContentFingerprint.ForSkyCatalog(_catalog, beforeComputerStore: true));

        var source = new GameSession(prior, rules, _locations, sandbox: true);
        Success(source.BuildLobby(0, 0, 8, 1));
        Success(source.BuildRoom("sporting-goods", 8, 0));
        Success(source.BuildRoom("computer-store", 18, 0));
        Success(source.BuildRoom("video-games", 26, 0));
        Success(source.BuildRoom("computer-store", 248, 0));
        var game = ReadSession(source.Serialize());
        Require(source.World.Ledger.SequenceEqual(game.World.Ledger));
        var existing = game.World.Rooms.Where(r => r.DefinitionId == "computer-store").ToArray();
        Require(existing.Length == 2 && existing.All(r => r.LegacyComputerStore && game.World.RoomWidth(r) == 8
            && game.PresentationFor(r.Id).Capacity == 25));
        Require(game.World.Rooms.Single(r => r.DefinitionId == "sporting-goods") is { LegacySportingGoods: false, X: 8 });
        Require(game.World.Rooms.Single(r => r.DefinitionId == "video-games") is { LegacyVideoGames: false, X: 26 });

        Require(!game.ValidateRoom("computer-store", 239, 0).Success);
        Success(game.BuildRoom("computer-store", 238, 0));
        Require(game.World.Ledger[^1].ExpandedComputerStore);
        var mixed = game.Serialize();
        Equal(mixed, ReadSession(mixed).Serialize());
        var invalid = JsonNode.Parse(mixed)!;
        invalid["world"]!["ledger"]!.AsArray().Last()!.AsObject().Remove("expandedComputerStore");
        Throws<SaveValidationException>(() => ReadSession(invalid.ToJsonString()));
        Success(game.DemolishRoom(existing.Single(r => r.X == 248).Id));
        Require(!game.ValidateRoom("computer-store", 248, 0).Success);
        Equal(game.Serialize(), ReadSession(game.Serialize()).Serialize());
    }

    private static void SportingGoodsMigration(string rulesJson)
    {
        var catalogJson = JsonNode.Parse(_catalogJson)!.AsObject();
        var balances = JsonNode.Parse(rulesJson)!.AsObject();
        LegacyStore.BeforeSportingGoods(catalogJson);
        LegacyStore.BeforeSportingGoodsRule(balances);
        var prior = ContentCatalog.Load(catalogJson.ToJsonString());
        var rules = SimulationRules.Load(balances.ToJsonString(), prior);
        Equal(ContentFingerprint.ForCatalog(prior), ContentFingerprint.ForCatalog(_catalog, beforeSportingGoods: true));
        Equal(ContentFingerprint.ForLobbyCatalog(prior), ContentFingerprint.ForLobbyCatalog(_catalog, beforeSportingGoods: true));
        Equal(ContentFingerprint.ForSkyCatalog(prior), ContentFingerprint.ForSkyCatalog(_catalog, beforeSportingGoods: true));
        var source = new GameSession(prior, rules, _locations, sandbox: true);
        Success(source.BuildLobby(0, 0, 8, 1));
        Success(source.BuildRoom("sporting-goods", 8, 0));
        Success(source.BuildRoom("video-games", 16, 0));
        Success(source.BuildRoom("sporting-goods", 248, 0));
        var game = ReadSession(source.Serialize());
        Require(source.World.Ledger.SequenceEqual(game.World.Ledger));
        var existing = game.World.Rooms.Where(r => r.DefinitionId == "sporting-goods").ToArray();
        Require(existing.Length == 2 && existing.All(r => r.LegacySportingGoods && game.World.RoomWidth(r) == 8
            && game.PresentationFor(r.Id).Capacity == 25));
        var neighbour = game.World.Rooms.Single(r => r.DefinitionId == "video-games");
        Require(!neighbour.LegacyVideoGames && game.World.RoomWidth(neighbour) == 8 && neighbour.X == 16);
        Require(!game.ValidateRoom("sporting-goods", 239, 0).Success);
        Success(game.BuildRoom("sporting-goods", 238, 0));
        Require(game.World.Ledger[^1].ExpandedSportingGoods);
        var mixed = game.Serialize();
        Equal(mixed, ReadSession(mixed).Serialize());
        var invalid = JsonNode.Parse(mixed)!;
        invalid["world"]!["ledger"]!.AsArray().Last()!.AsObject().Remove("expandedSportingGoods");
        Throws<SaveValidationException>(() => ReadSession(invalid.ToJsonString()));
        Success(game.DemolishRoom(existing.Single(r => r.X == 248).Id));
        Require(!game.ValidateRoom("sporting-goods", 248, 0).Success);
        Equal(game.Serialize(), ReadSession(game.Serialize()).Serialize());
    }

    private static void VideoGameStoreMigration(string rulesJson)
    {
        var (prior, rules) = BeforeVideoGames(rulesJson);
        Equal(ContentFingerprint.ForCatalog(prior), ContentFingerprint.ForCatalog(_catalog, beforeVideoGameStore: true));
        Equal(ContentFingerprint.ForLobbyCatalog(prior), ContentFingerprint.ForLobbyCatalog(_catalog, beforeVideoGameStore: true));
        Equal(ContentFingerprint.ForSkyCatalog(prior), ContentFingerprint.ForSkyCatalog(_catalog, beforeVideoGameStore: true));
        var source = new GameSession(prior, rules, _locations, sandbox: true);
        Success(source.BuildLobby(0, 0, 6, 1));
        Success(source.BuildRoom("video-games", 6, 0));
        Success(source.BuildRoom("electronics", 12, 0));
        Success(source.BuildRoom("video-games", 250, 0));
        var game = ReadSession(source.Serialize());
        Require(source.World.Ledger.SequenceEqual(game.World.Ledger));
        var existing = game.World.Rooms.Where(r => r.DefinitionId == "video-games").ToArray();
        Require(existing.Length == 2 && existing.All(r => r.LegacyVideoGames && game.World.RoomWidth(r) == 6
            && game.PresentationFor(r.Id).Capacity == 20));
        var neighbour = game.World.Rooms.Single(r => r.DefinitionId == "electronics");
        Require(!neighbour.LegacyElectronics && game.World.RoomWidth(neighbour) == 12 && neighbour.X == 12);
        Require(!game.ValidateRoom("video-games", 243, 0).Success);
        Success(game.BuildRoom("video-games", 242, 0));
        Require(game.World.Ledger[^1].ExpandedVideoGames);
        var mixed = game.Serialize();
        Equal(mixed, ReadSession(mixed).Serialize());
        var invalid = JsonNode.Parse(mixed)!;
        invalid["world"]!["ledger"]!.AsArray().Last()!.AsObject().Remove("expandedVideoGames");
        Throws<SaveValidationException>(() => ReadSession(invalid.ToJsonString()));
        Success(game.DemolishRoom(existing.Single(r => r.X == 250).Id));
        Require(!game.ValidateRoom("video-games", 250, 0).Success);
        Equal(game.Serialize(), ReadSession(game.Serialize()).Serialize());
    }

    private static void CountryInvoice()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "schema10-country-billing.json");
        var game = GameSession.Deserialize(_catalog, _rules, _locations, File.ReadAllText(path));
        Equal(1, game.PendingBillingPeriods);
        Equal(-310L, game.UpcomingBills.Single(b => b.RoomId == 3).AmountMinor);
        game = GameSession.Deserialize(_catalog, _rules, _locations, game.Serialize());
        Success(game.World.ApplyOperatingTransaction(-200_000_000, game.Tick,
            "Test.RangeInjection", null, "Make room in the ledger for the pending rent."));
        game.Step();
        Equal(0, game.PendingBillingPeriods);
        Equal(-310L, game.World.Ledger.Single(e => e.EntityId == 3 && e.Category == "Operations.FacilityUpkeep").AmountMinor);
        Equal(-800L, game.UpcomingBills.Single(b => b.RoomId == 3).AmountMinor);
    }

    private static void WorldwideMigration()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "schema10-before-worldwide.json");
        var json = File.ReadAllText(path);
        var previous = JsonNode.Parse(json)!.AsObject();
        var game = GameSession.Deserialize(_catalog, _rules, _locations, json);
        var current = JsonNode.Parse(game.Serialize())!;
        previous["rulesFingerprint"] = current["rulesFingerprint"]!.DeepClone();
        previous["world"]!["contentFingerprint"] = current["world"]!["contentFingerprint"]!.DeepClone();
        Require(JsonNode.DeepEquals(previous, current));
        var matcha = game.World.Rooms.Single(r => r.DefinitionId == "local-tokyo-cafe-1");
        Equal(-2275L, game.UpcomingBills.Single(b => b.RoomId == matcha.Id && b.Category == "Operations.FacilityUpkeep").AmountMinor);
        Success(game.BuildRoom("local-seoul-cafe-9", 0, 1));
        Require(!game.BuildRoom("local-seoul-office-6", 0, 8).Success);
        game.Advance(3600);
        string upgraded = game.Serialize();
        Equal(upgraded, GameSession.Deserialize(_catalog, _rules, _locations, upgraded).Serialize());
    }

    private static void CountryMigration(string rulesJson)
    {
        var (prior, rules) = BeforeVideoGames(rulesJson, beforeLocalRooms: true);
        Equal(286, prior.Definitions.Count);
        Equal(ContentFingerprint.ForCatalog(prior), ContentFingerprint.ForCatalog(_catalog, beforeLocalRooms: true));
        Equal(ContentFingerprint.ForLobbyCatalog(prior), ContentFingerprint.ForLobbyCatalog(_catalog, beforeLocalRooms: true));
        Equal(ContentFingerprint.ForSkyCatalog(prior), ContentFingerprint.ForSkyCatalog(_catalog, beforeLocalRooms: true));
        var source = new GameSession(prior, rules, _locations, "osaka", sandbox: true);
        Success(source.BuildLobby(0, 0, 6, 1));
        Success(source.BuildRoom("office", 6, 0));
        Success(source.BuildRoom("cafe", 12, 0));
        source.Advance(3900);
        Require(source.Tenants.Count > 0);
        var upgraded = GameSession.Deserialize(_catalog, _rules, _locations, source.Serialize());
        Equal("osaka", upgraded.LocationId);
        Require(source.World.Ledger.SequenceEqual(upgraded.World.Ledger) && source.World.Rooms.SequenceEqual(upgraded.World.Rooms));
        Require(source.People.SequenceEqual(upgraded.People));
        Equal(source.Tenants.Single().AgreedRentMinor, upgraded.Tenants.Single().AgreedRentMinor);
        Success(upgraded.BuildRoom("local-tokyo-office-1", 18, 0));
        var current = upgraded.Serialize();
        Equal(current, GameSession.Deserialize(_catalog, _rules, _locations, current).Serialize());
    }

    private static void UtilityMigration(string rulesJson)
    {
        var old = JsonNode.Parse(_catalogJson)!.AsObject();
        LegacyStore.RestoreDefinition(old);
        var balances = JsonNode.Parse(rulesJson)!.AsObject();
        LegacyStore.RestoreRule(balances);
        Require(old.Remove("includeUtilities"));
        var prior = ContentCatalog.Load(old.ToJsonString());
        var source = new GameSession(prior, SimulationRules.Load(balances.ToJsonString(), prior), _locations, sandbox: true);
        Success(source.BuildLobby(0, 0, 8, 1));
        Success(source.BuildRoom("utility-room", 8, 0));
        Success(source.BuildFloorSpan(1, 0, 12));
        Success(source.BuildFloorSpan(1, 16, 28));
        Success(source.BuildSkyLobby(1, 4, 12, 1));
        Success(source.BuildSkyLobby(1, 16, 24, 1));
        source.Advance(prior.SkyRates.LobbyWorkTicks);
        Success(source.BuildSkybridge(1, 11, 16));
        source.Advance(prior.SkyRates.BridgeWorkTicks);
        var saved = source.Serialize();
        var upgraded = GameSession.Deserialize(_catalog, _rules, _locations, saved);
        Equal(source.World.CashMinor, upgraded.World.CashMinor);
        Require(source.World.Ledger.SequenceEqual(upgraded.World.Ledger) && source.World.Rooms.SequenceEqual(upgraded.World.Rooms)
            && source.World.SkyStructures.SequenceEqual(upgraded.World.SkyStructures));
        Equal(source.OperationFor(2), upgraded.OperationFor(2));
        Equal(source.Rules.For("utility-room"), upgraded.Rules.For("utility-room"));
        foreach (var d in UtilityCatalog.All)
            Require(upgraded.Rules.Businesses.Count(b => b.Id == d.Id && b.Model == "Utility" && b.PriceMinor == 0
                && b.UpkeepMinor == d.UpkeepMinor && b.Staff == d.Staff) == 1);
        var current = upgraded.Serialize();
        Equal(current, GameSession.Deserialize(_catalog, _rules, _locations, current).Serialize());
    }

    private static void StationCapacityMigration(string catalogueJson, string rulesJson)
    {
        var prior = ContentCatalog.Load(catalogueJson);
        var oldRules = SimulationRules.Load(rulesJson, prior);
        Equal(ContentFingerprint.ForCatalog(prior), ContentFingerprint.ForCatalog(_catalog, beforeStationCapacity: true));
        Equal(ContentFingerprint.ForLobbyCatalog(prior), ContentFingerprint.ForLobbyCatalog(_catalog, beforeStationCapacity: true));
        var source = new GameSession(prior, oldRules, _locations, "tokyo", "transit", sandbox: true);
        Success(source.BuildLobby(0, 0, 8, 1));
        for (int level = -1; level >= -3; level--)
        {
            Success(source.BuildFloorSpan(level, 0, 32));
            Success(source.Transport.BuildStair(level, 2, oldRules.StairCostMinor));
        }
        Success(source.BuildRoom("subway", 6, -3));
        var station = source.World.Rooms.Single(r => r.DefinitionId == "subway");
        source.Advance(700);
        Equal(20, source.PresentationFor(station.Id).Capacity);
        var upgraded = GameSession.Deserialize(_catalog, _rules, _locations, source.Serialize());
        Equal(1_300, _catalog.Get("subway").Operations.Capacity);
        Equal(1_300, upgraded.PresentationFor(station.Id).Capacity);
        Equal(oldRules.For("subway")! with { Capacity = 1_300 }, upgraded.Rules.For("subway")!);
        Equal(oldRules.For("dock")!, upgraded.Rules.For("dock")!);
        Equal(source.OperationFor(station.Id)!, upgraded.OperationFor(station.Id)!);
        Require(source.World.Ledger.SequenceEqual(upgraded.World.Ledger) &&
            source.World.Rooms.SequenceEqual(upgraded.World.Rooms));
        var saved = upgraded.Serialize();
        Equal(saved, GameSession.Deserialize(_catalog, _rules, _locations, saved).Serialize());
    }

    private static void SmallDecorMigration(string catalogueJson, string rulesJson)
    {
        var oldData = JsonNode.Parse(catalogueJson)!.AsObject();
        Require(oldData.Remove("includeSmallDecorRooms"));
        var prior = ContentCatalog.Load(oldData.ToJsonString());
        var oldRules = SimulationRules.Load(rulesJson, prior);
        Equal(238, prior.Definitions.Count);
        Equal(ContentFingerprint.ForCatalog(prior), ContentFingerprint.ForCatalog(_catalog, beforeSmallDecorRooms: true));
        Equal(ContentFingerprint.ForLobbyCatalog(prior), ContentFingerprint.ForLobbyCatalog(_catalog, beforeSmallDecorRooms: true));
        var source = new GameSession(prior, oldRules, _locations, sandbox: true);
        Success(source.BuildLobby(0, 0, 12, 1));
        Success(source.BuildPiece("oak-bench", 6, 0));
        Success(source.BuildRoom("office", 13, 0));
        Success(source.BuildRoom("office", 18, 0));
        Success(source.BuildRoom("reading-lounge", 24, 0));
        long reading = source.World.Rooms.Last().Id;
        for (int i = 0; i < 1800 && source.DecorUseFor(reading).Occupied == 0; i++) source.Step();
        var use = source.DecorUseFor(reading);
        Require(use.Occupied > 0);

        GameSession Read(string json) => GameSession.Deserialize(_catalog, _rules, _locations, json);
        var upgraded = Read(source.Serialize());
        Equal(use, upgraded.DecorUseFor(reading));
        Require(source.World.Ledger.SequenceEqual(upgraded.World.Ledger) &&
            source.DecorPieces.SequenceEqual(upgraded.DecorPieces) && source.World.Rooms.SequenceEqual(upgraded.World.Rooms));
        Success(upgraded.BuildRoom("velvet-seat", 28, 0));
        Success(upgraded.BuildRoom("fern-bench", 29, 0));
        upgraded.Advance(GameSession.DecorFittingSeconds / 2);
        string mixed = upgraded.Serialize();
        var resumed = Read(mixed);
        Equal(mixed, resumed.Serialize());
        Require(resumed.World.Rooms.TakeLast(2).All(r => resumed.DecorFittingProgress(r) == .5));
        upgraded.Advance(300);
        resumed.Advance(300);
        Equal(upgraded.Serialize(), resumed.Serialize());

        // The old revision could not have bought either room.
        var damaged = JsonNode.Parse(mixed)!;
        damaged["world"]!["contentFingerprint"] = ContentFingerprint.ForLobbyCatalog(prior);
        try { Read(damaged.ToJsonString()); throw new InvalidOperationException("Accepted an unregistered Decor purchase."); }
        catch (SaveValidationException) { }
    }

    private static ConstructionWorld World(int slabWidth = ConstructionWorld.Width)
    {
        var world = new ConstructionWorld(_catalog, 2_000_000_000, rank: 5);
        Success(world.BuildFloorSpan(-1, 0, slabWidth));
        Success(world.BuildFloorSpan(1, 0, slabWidth));
        Success(world.BuildRoom("lobby", 0, 0));
        Success(world.BuildRoom("office", 0, 1));
        return world;
    }

    private static void Roundtrip()
    {
        var world = World();
        Success(world.DemolishRoom(2));
        Success(world.ApplyOperatingTransaction(54321, 987, "Revenue.Lease", 1, "Lease payment."));
        var restored = ConstructionSaveCodec.Deserialize(_catalog, ConstructionSaveCodec.Serialize(world));
        Same(world, restored);
        Success(world.BuildRoom("office", 8, 1));
        Success(restored.BuildRoom("office", 8, 1));
        Same(world, restored);
        Equal(3L, restored.Rooms[^1].Id);
    }

    private static void OperatingDebt()
    {
        var world = World();
        var topology = world.TopologyVersion;
        Success(world.ApplyOperatingTransaction(-world.CashMinor - 10_000_000, 40, "Expense.Utilities", null, "Utility invoice."));
        Equal(-10_000_000L, world.CashMinor);
        Equal(topology, world.TopologyVersion);
        Require(!world.BuildFloor(2).Success);
        Success(world.DemolishRoom(2));
        Success(world.DemolishFloor(1));
        Same(world, ConstructionSaveCodec.Deserialize(_catalog, ConstructionSaveCodec.Serialize(world)));
    }

    private static void OperatingValidation()
    {
        var world = World();
        var before = ConstructionSaveCodec.Serialize(world);
        Require(!world.ApplyOperatingTransaction(10, -1, "Revenue", null, "Payment").Success);
        Require(!world.ApplyOperatingTransaction(10, 0, "Construction.Floor", null, "Payment").Success);
        Require(!world.ApplyOperatingTransaction(10, 0, "Demolition.Other", null, "Payment").Success);
        Require(!world.ApplyOperatingTransaction(10, 0, " ", null, "Payment").Success);
        Require(!world.ApplyOperatingTransaction(10, 0, "Revenue", 0, "Payment").Success);
        Require(!world.ApplyOperatingTransaction(10, 0, "Revenue", null, " ").Success);
        Require(!world.ApplyOperatingTransaction(long.MaxValue, 0, "Revenue", null, "Payment").Success);
        Equal(before, ConstructionSaveCodec.Serialize(world));
        var poor = new ConstructionWorld(_catalog, 0);
        Success(poor.ApplyOperatingTransaction(long.MinValue, 0, "Expense", null, "Extreme expense."));
        var debt = ConstructionSaveCodec.Serialize(poor);
        Require(!poor.ApplyOperatingTransaction(-1, 1, "Expense", null, "Overflow.").Success);
        Equal(debt, ConstructionSaveCodec.Serialize(poor));
        Same(poor, ConstructionSaveCodec.Deserialize(_catalog, debt));
    }

    private static void Promotion()
    {
        var world = new ConstructionWorld(_catalog);
        var topology = world.TopologyVersion;
        Success(world.PromoteRank(2));
        Success(world.PromoteRank(7));
        Require(!world.PromoteRank(8).Success && !world.PromoteRank(0).Success
            && !world.PromoteRank(6).Success && !world.PromoteRank(7).Success);
        Equal(7, world.Rank);
        Equal(topology, world.TopologyVersion);
        Same(world, ConstructionSaveCodec.Deserialize(_catalog, ConstructionSaveCodec.Serialize(world)));
    }

    private static void DetachedSnapshot()
    {
        var world = World();
        var before = ConstructionSaveCodec.Serialize(world);
        var snapshot = world.CaptureSnapshot();
        var restored = ConstructionWorld.FromSnapshot(_catalog, snapshot);
        snapshot.Floors[0] = -10;
        snapshot.Rooms[0] = snapshot.Rooms[0] with { X = 31 };
        snapshot.Ledger[0] = snapshot.Ledger[0] with { AmountMinor = 1 };
        Equal(before, ConstructionSaveCodec.Serialize(world));
        Equal(before, ConstructionSaveCodec.Serialize(restored));
    }

    private static void InvalidJson()
    {
        var json = ConstructionSaveCodec.Serialize(World(ConstructionWorld.LegacyWidth));
        foreach (var bad in new[] { "", "{", "null", "[]", json[..^4], json.Replace("\"schemaVersion\": 2", "\"schemaVersion\": 2, \"schemaVersion\": 2") })
            RejectJson(bad);
        var root = JsonNode.Parse(json)!.AsObject();
        foreach (var key in root.Select(pair => pair.Key).ToArray())
        {
            if (key == "siteWidth") continue; // Older files inherit the current parcel bounds.
            var copy = root.DeepClone().AsObject();
            copy.Remove(key);
            RejectJson(copy.ToJsonString());
            copy = root.DeepClone().AsObject();
            copy[key] = null;
            if (key != "clock") RejectJson(copy.ToJsonString());
        }
        var extra = root.DeepClone().AsObject();
        extra["extra"] = 3;
        RejectJson(extra.ToJsonString());
        foreach (var collection in new[] { "rooms", "ledger" })
        {
            var element = root[collection]![0]!.AsObject();
            foreach (var key in element.Select(pair => pair.Key).ToArray())
            {
                var copy = root.DeepClone().AsObject();
                copy[collection]![0]!.AsObject().Remove(key);
                RejectJson(copy.ToJsonString());
            }
        }
    }

    private static void SchemaAndFingerprint()
    {
        var snapshot = World().CaptureSnapshot();
        Reject(snapshot with { SchemaVersion = 0 });
        Reject(snapshot with { SchemaVersion = 2 });
        Reject(snapshot with { SiteWidth = -1 });
        Reject(snapshot with { SiteWidth = ConstructionWorld.MaximumSiteWidth + 1 });
        Reject(snapshot with { ContentFingerprint = "unknown" });
        Reject(snapshot with { ContentFingerprint = null! });
    }

    private static void FingerprintCoverage()
    {
        var original = ContentFingerprint.ForCatalog(_catalog);
        var changed = JsonNode.Parse(_catalogJson)!;
        changed["facilities"]![0]!["description"] = "Changed descriptive metadata.";
        Require(original != ContentFingerprint.ForCatalog(ContentCatalog.Load(changed.ToJsonString())));
        changed = JsonNode.Parse(_catalogJson)!;
        changed["facilities"]![0]!["operations"]!["pricingNotes"] = "Changed operating metadata.";
        Require(original != ContentFingerprint.ForCatalog(ContentCatalog.Load(changed.ToJsonString())));
        changed = JsonNode.Parse(_catalogJson)!;
        var definitions = changed["facilities"]!.AsArray();
        var reordered = new JsonArray(definitions.Reverse().Select(node => node!.DeepClone()).ToArray());
        changed["facilities"] = reordered;
        Equal(original, ContentFingerprint.ForCatalog(ContentCatalog.Load(changed.ToJsonString())));
    }

    private static void InvalidFloors()
    {
        var snapshot = World().CaptureSnapshot();
        foreach (var bad in new[] { Array.Empty<int>(), new[] { -1, 1 }, new[] { -1, 0, 0, 1 }, new[] { 0, 2 }, new[] { -11, 0 }, new[] { 0, 250 }, new[] { 1, 0, -1 } })
            Reject(snapshot with { Floors = bad });
        Reject(snapshot with { Floors = null! });
    }

    private static void InvalidRooms()
    {
        var snapshot = World().CaptureSnapshot();
        foreach (var bad in new[]
        {
            snapshot.Rooms[1] with { DefinitionId = "unknown" },
            snapshot.Rooms[1] with { DefinitionId = null! },
            snapshot.Rooms[1] with { Floor = 0 },
            snapshot.Rooms[1] with { Floor = 2 },
            snapshot.Rooms[1] with { Floor = int.MaxValue },
            snapshot.Rooms[1] with { X = int.MaxValue },
            snapshot.Rooms[1] with { X = -1 },
            snapshot.Rooms[1] with { Id = 1 }
        }) Reject(snapshot with { Rooms = [snapshot.Rooms[0], bad] });
        Reject(snapshot with { Rooms = [null!] });
        Reject(snapshot with { Rooms = null! });
    }

    private static void InvalidCounters()
    {
        var snapshot = World().CaptureSnapshot();
        Reject(snapshot with { StartingCashMinor = -1 });
        Reject(snapshot with { Rank = 8 });
        Reject(snapshot with { NextRoomId = 2 });
        Reject(snapshot with { NextRoomId = 4 });
        Reject(snapshot with { CommandSequence = 0 });
        Reject(snapshot with { TopologyVersion = 0 });
        Reject(snapshot with { CashMinor = snapshot.CashMinor + 1 });
    }

    private static void InvalidLedger()
    {
        var snapshot = World().CaptureSnapshot();
        foreach (var bad in new[]
        {
            snapshot.Ledger[0] with { Sequence = 2 },
            snapshot.Ledger[0] with { TimestampTicks = -1 },
            snapshot.Ledger[0] with { AmountMinor = 1 },
            snapshot.Ledger[0] with { BalanceAfterMinor = 1 },
            snapshot.Ledger[0] with { Floor = 249 },
            snapshot.Ledger[0] with { EntityId = -1 },
            snapshot.Ledger[0] with { Category = "Construction.Unknown" },
            snapshot.Ledger[0] with { Category = "" },
            snapshot.Ledger[0] with { Description = "" }
        }) Reject(snapshot with { Ledger = [bad, .. snapshot.Ledger.Skip(1)] });
        Reject(snapshot with { Ledger = [null!] });
        Reject(snapshot with { Ledger = null! });
        var altered = snapshot.Ledger.ToArray();
        altered[^1] = altered[^1] with { EntityId = 40 };
        Reject(snapshot with { Ledger = altered });
    }

    private static void LoadIsAtomic()
    {
        var active = World();
        var before = ConstructionSaveCodec.Serialize(active);
        Reject(active.CaptureSnapshot() with { CashMinor = 1 });
        Equal(before, ConstructionSaveCodec.Serialize(active));
        Success(active.BuildRoom("studio", 8, 1));
    }

    private static bool ValidSave(string json)
    {
        try { ConstructionSaveCodec.Deserialize(_catalog, json); return true; }
        catch (ArgumentException) { return false; }
    }

    private static void Backup() => WithStorage(directory =>
    {
        var path = Path.Combine(directory, "tower.json");
        var world = World();
        var first = ConstructionSaveCodec.Serialize(world);
        SaveFileStore.Save(path, first, ValidSave);
        Success(world.ApplyOperatingTransaction(100, 10, "Revenue", null, "Payment."));
        var second = ConstructionSaveCodec.Serialize(world);
        SaveFileStore.Save(path, second, ValidSave);
        Equal(second, SaveFileStore.Load(path));
        Equal(first, SaveFileStore.LoadBackup(path));
        Success(world.ApplyOperatingTransaction(200, 20, "Revenue", null, "Payment."));
        SaveFileStore.Save(path, ConstructionSaveCodec.Serialize(world), ValidSave);
        Equal(second, SaveFileStore.LoadBackup(path));
        Require(!Directory.EnumerateFiles(directory, "*.tmp").Any());
    });

    private static void FailedReplacement() => WithStorage(directory =>
    {
        var path = Path.Combine(directory, "tower.json");
        var valid = ConstructionSaveCodec.Serialize(World());
        SaveFileStore.Save(path, valid, ValidSave);
        SaveFileStore.Save(path, valid, ValidSave);
        Throws<SaveValidationException>(() => SaveFileStore.Save(path, "{}", ValidSave));
        Throws<SaveValidationException>(() => SaveFileStore.Save(path, "{", ValidSave));
        Throws<InvalidOperationException>(() => SaveFileStore.Save(path, valid, _ => throw new InvalidOperationException("Validation unavailable.")));
        Equal(valid, SaveFileStore.Load(path));
        Equal(valid, SaveFileStore.LoadBackup(path));
    });

    private static void CorruptOldFile() => WithStorage(directory =>
    {
        var path = Path.Combine(directory, "tower.json");
        var valid = ConstructionSaveCodec.Serialize(World());
        SaveFileStore.Save(path, valid, ValidSave);
        SaveFileStore.Save(path, valid, ValidSave);
        File.WriteAllText(path, "{}");
        Throws<SaveValidationException>(() => SaveFileStore.Save(path, valid, ValidSave));
        Equal("{}", SaveFileStore.Load(path));
        Equal(valid, SaveFileStore.LoadBackup(path));
        File.WriteAllText(path, "{");
        Throws<SaveValidationException>(() => SaveFileStore.Save(path, valid, ValidSave));
        Equal(valid, SaveFileStore.LoadBackup(path));
    });

    private static void StorageFailure() => WithStorage(directory =>
    {
        var path = Path.Combine(directory, "tower.json");
        var valid = ConstructionSaveCodec.Serialize(World());
        SaveFileStore.Save(path, valid, ValidSave);
        SaveFileStore.Save(path, valid, ValidSave);
        Throws<DirectoryNotFoundException>(() => SaveFileStore.Save(Path.Combine(directory, "absent", "tower.json"), valid, ValidSave));
        if (OperatingSystem.IsWindows())
        {
            using var locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            Throws<IOException>(() => SaveFileStore.Save(path, valid, ValidSave));
        }
        Equal(valid, SaveFileStore.Load(path));
        Equal(valid, SaveFileStore.LoadBackup(path));
        Require(!Directory.EnumerateFiles(directory, "*.tmp").Any());
    });

    private static void AutosaveSlots() => WithStorage(directory =>
    {
        var world = World();
        var expected = new string[3];
        var paths = new string[3];
        for (var i = 0; i < 5; i++)
        {
            Success(world.ApplyOperatingTransaction(100, i, "Revenue", null, "Payment."));
            expected[i % 3] = ConstructionSaveCodec.Serialize(world);
            paths[i % 3] = SaveFileStore.SaveAutosave(directory, "tower", i % 3, expected[i % 3], ValidSave);
        }
        for (var i = 0; i < 3; i++) Equal(expected[i], SaveFileStore.Load(paths[i]));
        Throws<ArgumentOutOfRangeException>(() => SaveFileStore.SaveAutosave(directory, "tower", 3, expected[0]));
        Throws<ArgumentException>(() => SaveFileStore.SaveAutosave(directory, "../escape", 0, expected[0]));
    });

    private static void TowerNames()
    {
        var game = new GameSession(_catalog, _rules, _locations);
        var legacy = game.Serialize();
        Require(!legacy.Contains("towerName") && ReadSession(legacy).TowerName == null);
        game.SetTowerName("  Blå tornet  ");
        Equal("Blå tornet", ReadSession(game.Serialize()).TowerName);
        foreach (var invalid in new[] { "Two\nlines", "A\u2029B", new string('x', GameSession.MaxTowerNameLength + 1) })
        {
            Throws<ArgumentException>(() => game.SetTowerName(invalid));
            Equal("Blå tornet", game.TowerName);
            var root = JsonNode.Parse(legacy)!;
            root["towerName"] = invalid;
            Throws<SaveValidationException>(() => ReadSession(root.ToJsonString()));
        }
        game.SetTowerName("  ");
        Equal(legacy, game.Serialize());
    }

    private static void DiscoverDistricts() => WithStorage(directory =>
    {
        var saves = new DistrictSaves(directory, _catalog, _rules, _locations);
        Require(saves.Discover() is { Continue: null, Warning: null, Entries.Count: 0 });
        Throws<OperationCanceledException>(() => saves.Discover(new CancellationToken(canceled: true)));
        var city = _locations.Get("hawaii");
        var game = new GameSession(_catalog, _rules, _locations, city.Id, city.Sites[0].Id);
        game.SetTowerName("Harbor");
        game.Advance(123);
        var manual = Path.Combine(directory, "district.json");
        SaveFileStore.Save(manual, game.Serialize());
        File.SetLastWriteTimeUtc(manual, DateTime.UtcNow.AddHours(-2));
        var newer = SaveFileStore.SaveAutosave(directory, "district", 1, new GameSession(_catalog, _rules, _locations).Serialize());
        Equal(newer, saves.Discover().Continue?.Path);
        Require(DistrictSaves.Remember(manual));
        var recordedTime = File.GetLastWriteTime(manual);
        var snapshot = saves.Discover();
        Equal(2, snapshot.Entries.Count);
        Equal(new DistrictSave(manual, game.TowerName, city.Name, game.ClockText, game.World.Rank, recordedTime, null), snapshot.Continue);
        Equal(game.Serialize(), saves.Load(snapshot.Continue!).Serialize());
        Equal(recordedTime, File.GetLastWriteTime(manual));
        Require(DistrictSaves.Remember(newer));
        Equal(newer, saves.Discover().Continue?.Path);
        SaveFileStore.Save(manual, File.ReadAllText(newer));
        Throws<SaveValidationException>(() => saves.Load(snapshot.Continue!));
        Require(!Directory.EnumerateFiles(directory, "*.tmp").Any());
    });

    private static void DiscoverRecovery() => WithStorage(directory =>
    {
        var saves = new DistrictSaves(directory, _catalog, _rules, _locations);
        var original = ConstructionSaveCodec.Serialize(World());
        var slot = SaveFileStore.SaveAutosave(directory, "district", 0, original);
        SaveFileStore.Save(slot, original);
        Require(DistrictSaves.Remember(slot));
        var selection = saves.Discover().Continue!;
        Equal(slot, selection.Path);
        foreach (var broken in new[] { "{", "[]", "{\"schemaVersion\":999}", "{\"world\":{},\"schemaVersion\":\"bad\"}" })
        {
            File.WriteAllText(slot, broken);
            Throws<SaveValidationException>(() => saves.Load(selection.Path));
            var result = saves.Discover();
            Require(result.Warning != null && result.Entries.Count == 2);
            var failed = result.Entries.Single(e => e.Path == slot);
            Require(!failed.Usable && !string.IsNullOrEmpty(failed.Error));
            if (broken.Contains("999")) Require(failed.Error!.Contains("Unsupported"));
            Equal(slot + ".bak", result.Continue?.Path);
            Equal(broken, File.ReadAllText(slot));
            Equal(original, File.ReadAllText(slot + ".bak"));
        }
        File.Delete(slot);
        var missing = saves.Discover();
        Require(missing.Warning?.Contains("missing") == true && missing.Continue?.Path == slot + ".bak");
        Equal(ReadSession(original).Serialize(), saves.Load(slot + ".bak").Serialize());
    });

    private static void DeterministicContinuation()
    {
        var continuous = World();
        var resumed = ConstructionSaveCodec.Deserialize(_catalog, ConstructionSaveCodec.Serialize(continuous));
        var random = new Random(4912);
        for (var i = 0; i < 800; i++)
        {
            var action = random.Next(5);
            var floor = random.Next(-3, 9);
            var x = random.Next(0, continuous.SiteWidth);
            var id = random.Next(1, 40);
            var amount = random.Next(-200_000, 200_000);
            foreach (var world in new[] { continuous, resumed })
            {
                switch (action)
                {
                    case 0: world.BuildFloor(floor); break;
                    case 1: world.BuildRoom("office", x, floor); break;
                    case 2: world.DemolishRoom(id); break;
                    case 3: world.DemolishFloor(floor); break;
                    default: world.ApplyOperatingTransaction(amount, i, "Operations.Mixed", null, "Deterministic account entry."); break;
                }
            }
            if (i % 67 == 0) resumed = ConstructionSaveCodec.Deserialize(_catalog, ConstructionSaveCodec.Serialize(resumed));
            Same(continuous, resumed);
        }
    }

    private static void AdoptSimulationClock()
    {
        var world = World();
        var old = world.Ledger.ToArray();
        Require(old.All(entry => !world.UsesSimulationTimestamp(entry)));
        var topology = world.TopologyVersion;
        world.SetSimulationClock(42);
        Equal(topology, world.TopologyVersion);
        Success(world.BuildFloor(2));
        Success(world.BuildFloor(3));
        Equal(42L, world.Ledger[^1].TimestampTicks);
        Equal(42L, world.Ledger[^2].TimestampTicks);
        Require(world.Ledger[^1].Sequence != world.Ledger[^2].Sequence);
        Require(old.SequenceEqual(world.Ledger.Take(old.Length)));
        Require(old.All(entry => !world.UsesSimulationTimestamp(entry)));
        Require(world.UsesSimulationTimestamp(world.Ledger[^1]));
        world.SetSimulationClock(100);
        var before = ConstructionSaveCodec.Serialize(world);
        Throws<ArgumentOutOfRangeException>(() => world.SetSimulationClock(99));
        Throws<ArgumentOutOfRangeException>(() => world.SetSimulationClock(-1));
        Require(!world.ApplyOperatingTransaction(10, 99, "Revenue", null, "Stale clock.").Success);
        Require(!world.ApplyOperatingTransaction(10, 101, "Revenue", null, "Future clock.").Success);
        Equal(before, ConstructionSaveCodec.Serialize(world));
        Success(world.ApplyOperatingTransaction(10, 100, "Revenue", null, "Current clock."));
        Same(world, ConstructionSaveCodec.Deserialize(_catalog, ConstructionSaveCodec.Serialize(world)));
    }

    private static void InvalidClock()
    {
        var world = World();
        world.SetSimulationClock(10);
        Success(world.BuildFloor(2));
        world.SetSimulationClock(20);
        Success(world.BuildFloor(3));
        var snapshot = world.CaptureSnapshot();
        Reject(snapshot with { Clock = new(-1, 1) });
        Reject(snapshot with { Clock = new(20, 0) });
        Reject(snapshot with { Clock = new(20, snapshot.CommandSequence + 2) });
        Reject(snapshot with { Clock = snapshot.Clock! with { CurrentTick = 19 } });
        Reject(snapshot with { SchemaVersion = 1 });
        Reject(snapshot with { Ledger = [.. snapshot.Ledger.Take(snapshot.Ledger.Length - 1), snapshot.Ledger[^1] with { TimestampTicks = 9 }] });
        var root = JsonNode.Parse(ConstructionSaveCodec.Serialize(world))!.AsObject();
        foreach (var key in new[] { "currentTick", "firstSimulationSequence" })
        {
            var copy = root.DeepClone().AsObject();
            copy["clock"]!.AsObject().Remove(key);
            RejectJson(copy.ToJsonString());
        }
        root["clock"]!["unexpected"] = 1;
        RejectJson(root.ToJsonString());
    }

    private static GameSession Session() => new(_catalog, _rules, _locations);
    private static GameSession ReadSession(string json) => GameSession.Deserialize(_catalog, _rules, _locations, json);

    private static void SessionClock()
    {
        var session = Session();
        Success(session.World.BuildFloor(1));
        Success(session.World.BuildFloor(2));
        Require(session.World.Ledger.All(entry => entry.TimestampTicks == 0 && session.World.UsesSimulationTimestamp(entry)));
        var topology = session.World.TopologyVersion;
        session.Advance(187);
        Equal(topology, session.World.TopologyVersion);
        Equal(187L, session.World.SimulationClockTicks!.Value);
        Success(session.World.BuildFloor(3));
        Success(session.World.DemolishFloor(3));
        Require(session.World.Ledger.TakeLast(2).All(entry => entry.TimestampTicks == 187));
        Equal(4, session.World.Ledger.Count);
    }

    private static string LegacyConstructionJson(ConstructionWorld world)
    {
        var root = JsonNode.Parse(ConstructionSaveCodec.Serialize(world))!.AsObject();
        root["schemaVersion"] = 1;
        root.Remove("siteWidth");
        root.Remove("clock");
        return root.ToJsonString();
    }

    private static void LegacyConstructionClock()
    {
        var old = World(ConstructionWorld.LegacyWidth);
        var json = LegacyConstructionJson(old);
        var restoredWorld = ConstructionSaveCodec.Deserialize(_catalog, json);
        Require(restoredWorld.Ledger.SequenceEqual(old.Ledger));
        Equal(2, restoredWorld.CaptureSnapshot().SchemaVersion);
        Require(restoredWorld.SimulationClockTicks is null);
        Success(restoredWorld.BuildFloorSpan(2, 0, ConstructionWorld.LegacyWidth));
        Equal(restoredWorld.Ledger[^1].Sequence, restoredWorld.Ledger[^1].TimestampTicks);

        var imported = ReadSession(json);
        Require(imported.World.Ledger.SequenceEqual(old.Ledger));
        Require(imported.World.Ledger.All(entry => !imported.World.UsesSimulationTimestamp(entry)));
        imported.Advance(77);
        Success(imported.World.BuildFloorSpan(2, 0, ConstructionWorld.LegacyWidth));
        Equal(77L, imported.World.Ledger[^1].TimestampTicks);
        Require(imported.World.UsesSimulationTimestamp(imported.World.Ledger[^1]));
        Equal(imported.Serialize(), ReadSession(imported.Serialize()).Serialize());
    }

    private static void LegacySessionClock()
    {
        var session = Session();
        Success(session.World.BuildFloorSpan(1, 0, ConstructionWorld.LegacyWidth));
        session.Advance(123);
        Success(session.World.BuildFloorSpan(2, 0, ConstructionWorld.LegacyWidth));
        var root = JsonNode.Parse(session.Serialize())!.AsObject();
        var world = root["world"]!.AsObject();
        world["schemaVersion"] = 1;
        world.Remove("siteWidth");
        world.Remove("clock");
        foreach (var entry in world["ledger"]!.AsArray()) entry!["timestampTicks"] = entry["sequence"]!.DeepClone();
        var migrated = ReadSession(root.ToJsonString());
        Equal(123L, migrated.Tick);
        Equal(123L, migrated.World.SimulationClockTicks!.Value);
        Require(migrated.World.Ledger.All(entry => entry.TimestampTicks == entry.Sequence && !migrated.World.UsesSimulationTimestamp(entry)));
        migrated.Advance(7);
        Success(migrated.World.BuildFloorSpan(3, 0, ConstructionWorld.LegacyWidth));
        Equal(130L, migrated.World.Ledger[^1].TimestampTicks);
        Require(migrated.World.UsesSimulationTimestamp(migrated.World.Ledger[^1]));
        var restored = ReadSession(migrated.Serialize());
        migrated.Advance(8); restored.Advance(8);
        Success(migrated.World.BuildFloorSpan(4, 0, ConstructionWorld.LegacyWidth));
        Success(restored.World.BuildFloorSpan(4, 0, ConstructionWorld.LegacyWidth));
        Equal(138L, restored.World.Ledger[^1].TimestampTicks);
        Equal(migrated.Serialize(), restored.Serialize());
    }

    private static void SessionClockRestore()
    {
        var session = Session();
        session.Advance(313);
        Success(session.World.BuildFloor(1));
        var before = session.Serialize();
        var restored = ReadSession(before);
        Equal(before, restored.Serialize());
        session.Advance(47); restored.Advance(47);
        Success(session.World.BuildFloor(2)); Success(restored.World.BuildFloor(2));
        Equal(360L, restored.World.Ledger[^1].TimestampTicks);
        Equal(session.Serialize(), restored.Serialize());
        foreach (var alteration in new Action<JsonObject>[]
        {
            root => root["world"]!["clock"]!["currentTick"] = session.Tick + 1,
            root => root["world"]!["clock"] = null,
            root => root["world"]!.AsObject().Remove("clock"),
            root => root["world"]!["schemaVersion"] = 1
        })
        {
            var root = JsonNode.Parse(session.Serialize())!.AsObject();
            alteration(root);
            Throws<SaveValidationException>(() => ReadSession(root.ToJsonString()));
        }
    }

    private static (GameSession Session, long Office) InspectionTower(int topFloor = 4, bool transfer = false)
    {
        var game = new GameSession(_catalog, _rules, _locations, sandbox: true);
        for (var floor = 1; floor <= topFloor; floor++) Success(game.World.BuildFloor(floor));
        Success(game.BuildRoom("lobby", 0, 0));
        var office = game.BuildRoom("office", 0, topFloor);
        Success(office);
        if (transfer)
        {
            Success(game.Transport.InstallBank(new BankDefinition(1, 27, 0, 3, [0, 3], Capacity: 1, TravelTicksPerFloor: 4)));
            Success(game.Transport.InstallBank(new BankDefinition(2, 29, 3, topFloor, [3, topFloor], Capacity: 1, TravelTicksPerFloor: 4)));
        }
        else Success(game.Transport.InstallBank(new BankDefinition(1, 29, 0, topFloor,
            Enumerable.Range(0, topFloor + 1).ToArray(), Capacity: 1, TravelTicksPerFloor: 4)));
        return (game, office.EntityId!.Value);
    }

    private static void UntilInspection(GameSession game, Func<bool> condition, int maximumTicks = 2000)
    {
        for (var i = 0; i < maximumTicks && !condition(); i++) game.Step();
        Require(condition(), $"Inspection fixture did not reach the required state by tick {game.Tick}.");
    }

    private static void InspectPhysicalPerson()
    {
        var (game, _) = InspectionTower();
        UntilInspection(game, () => game.Transport.Journeys.Any(journey => journey.State == JourneyState.Waiting));
        var personId = game.Transport.Journeys.First(journey => journey.State == JourneyState.Waiting).PersonId;
        game.Step();
        var before = game.Serialize();
        for (var read = 0; read < 100; read++)
        {
            var inspection = game.InspectPerson(personId)!;
            var journey = game.Transport.JourneyFor(personId)!;
            Equal(System.Text.Json.JsonSerializer.Serialize(journey), System.Text.Json.JsonSerializer.Serialize(inspection.Journey));
            Equal(game.People.Single(person => person.Id == personId), inspection.Person);
            Equal(600, inspection.PatienceTicks);
            Equal(game.Tick - journey.WaitSinceTick, inspection.CurrentWaitTicks);
            Require(inspection.LocationLabel.Contains("waiting for elevator #1"));
            Require(inspection.NextActionTick is null);
            var bank = game.InspectBank(1)!;
            Equal(bank.Bank.WaitingCount, bank.HallCalls.Sum(call => call.WaitingCount));
            Require(game.InspectPerson(long.MaxValue) is null && game.InspectPerson(-1) is null);
            Require(game.InspectBank(int.MaxValue) is null);
        }
        Equal(before, game.Serialize());
        UntilInspection(game, () => game.Transport.JourneyFor(personId)?.State == JourneyState.Riding
            && game.Transport.Cars[0].State == CarState.Traveling && game.Transport.Cars[0].DrawFloor > 0);
        var riding = game.InspectPerson(personId)!;
        Equal(game.Transport.Cars[0].DrawFloor, riding.Journey.DrawFloor);
        Equal(29d, riding.Journey.X);
        Equal(4, riding.Journey.NextStopFloor!.Value);
        Equal(0L, riding.CurrentWaitTicks);
        Equal(0L, riding.Journey.WaitSinceTick);
        Require(riding.LocationLabel.StartsWith("Bank #1, car #1, floor "));
        Equal(System.Text.Json.JsonSerializer.Serialize(riding), System.Text.Json.JsonSerializer.Serialize(ReadSession(game.Serialize()).InspectPerson(personId)!));
    }

    private static void InspectPersonSchedule()
    {
        var (game, office) = InspectionTower(2);
        UntilInspection(game, () => game.People.Any());
        var personId = game.People[0].Id;
        var arriving = game.InspectPerson(personId)!;
        Equal(PersonActivity.Arriving, arriving.Person.Activity);
        Require(arriving.Person.ActionAt > 0 && arriving.NextActionTick is null);
        Require(arriving.DestinationLabel.Contains($"Office #{office}"));
        UntilInspection(game, () => game.InspectPerson(personId)?.Person.Activity == PersonActivity.Visiting);
        var visiting = game.InspectPerson(personId)!;
        Equal(visiting.Person.ActionAt, visiting.NextActionTick!.Value);
        Require(visiting.NextActionTick > game.Tick && visiting.LocationLabel.StartsWith("Inside Office #"));
        Success(game.SetOpen(office, false));
        game.Step();
        var leaving = game.InspectPerson(personId)!;
        Equal(PersonActivity.Leaving, leaving.Person.Activity);
        Require(leaving.DestinationLabel.StartsWith("Exit via Entrance Lobby #"));
        Equal(0, leaving.Journey.DestinationFloor);
        Require(leaving.NextActionTick is null);
        var originalLobby = game.World.Rooms.Single(room => room.DefinitionId == "lobby");
        Success(game.BuildRoom("lobby", 6, 0));
        Success(game.SetOpen(originalLobby.Id, false));
        Equal(leaving.DestinationLabel, game.InspectPerson(personId)!.DestinationLabel);
        UntilInspection(game, () => game.InspectPerson(personId) is null);
        Require(game.Transport.JourneyFor(personId) is null);
    }

    private static void InspectTransferBank()
    {
        var (game, _) = InspectionTower(6, transfer: true);
        UntilInspection(game, () => game.Transport.Journeys.Any(journey => journey.State == JourneyState.Riding && journey.BankId == 1));
        var rider = game.Transport.Journeys.First(journey => journey.State == JourneyState.Riding && journey.BankId == 1);
        var before = game.Serialize();
        var inspection = game.InspectBank(1)!;
        Equal(6, rider.DestinationFloor);
        Equal(3, rider.NextStopFloor!.Value);
        Require(inspection.PassengerStops.SequenceEqual(new[] { 3 }), "Passenger request must be the real transfer stop, not the final room floor.");
        Require(inspection.HallCalls.All(call => call.Floor == 0 && call.Direction == 1 && call.OldestWaitTicks >= 0));
        Equal(inspection.Bank.WaitingCount, inspection.HallCalls.Sum(call => call.WaitingCount));
        Require(((IList<int>)inspection.PassengerStops).IsReadOnly && ((IList<HallCallInspection>)inspection.HallCalls).IsReadOnly);
        Equal(before, game.Serialize());
        var restored = ReadSession(before).InspectBank(1)!;
        Require(inspection.PassengerStops.SequenceEqual(restored.PassengerStops));
        Require(inspection.HallCalls.SequenceEqual(restored.HallCalls));
    }

    private static void InspectServicePerson()
    {
        var (game, office) = InspectionTower(2);
        Success(game.Transport.InstallBank(new BankDefinition(2, 31, 0, 2, [0, 2], ServiceOnly: true)));
        game.Advance(18 * 3600);
        var depot = game.BuildRoom("service-room", 6, 0);
        Success(depot);
        Success(game.RepairRoom(office));
        var personId = game.People.First(person => person.Role == "Staff" && person.ServiceTargetId == office).Id;
        var arriving = game.InspectPerson(personId)!;
        Require(arriving.DestinationLabel.StartsWith($"Service at Office #{office}"));
        Require(arriving.NextActionTick is null && arriving.PatienceTicks == 1200);
        UntilInspection(game, () => game.InspectPerson(personId)?.Person.Activity == PersonActivity.Working);
        var working = game.InspectPerson(personId)!;
        Equal(working.Person.ActionAt, working.NextActionTick!.Value);
        Require(working.LocationLabel.StartsWith($"Inside Office #{office}"));
        UntilInspection(game, () => game.InspectPerson(personId)?.Person.Activity == PersonActivity.Returning);
        var returning = game.InspectPerson(personId)!;
        var depotName = _catalog.Get("service-room").Name;
        Require(returning.DestinationLabel.StartsWith($"Return to {depotName} #{depot.EntityId}"));
        Equal(0, returning.Journey.DestinationFloor);
        Require(returning.Person.ServiceTargetId is null, "A returning worker must release the serviced room.");
        Require(returning.NextActionTick is null);
        var before = game.Serialize();
        for (var read = 0; read < 50; read++) _ = game.InspectPerson(personId);
        Equal(before, game.Serialize());
        Equal(System.Text.Json.JsonSerializer.Serialize(returning), System.Text.Json.JsonSerializer.Serialize(ReadSession(before).InspectPerson(personId)!));
    }

    private static void WithStorage(Action<string> test)
    {
        var directory = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, "artifacts", $"persistence-test-{Guid.NewGuid():N}"));
        Directory.CreateDirectory(directory);
        try { test(directory); }
        finally
        {
            foreach (var file in Directory.EnumerateFiles(directory)) File.Delete(file);
            Directory.Delete(directory, recursive: false);
        }
    }

    private static void Reject(ConstructionSnapshot snapshot) => Throws<SaveValidationException>(() => ConstructionWorld.FromSnapshot(_catalog, snapshot));
    private static void RejectJson(string json) => Throws<SaveValidationException>(() => ConstructionSaveCodec.Deserialize(_catalog, json));
    private static void Same(ConstructionWorld first, ConstructionWorld second) => Equal(ConstructionSaveCodec.Serialize(first), ConstructionSaveCodec.Serialize(second));
    private static void Success(CommandResult result) => Require(result.Success, result.Message);
    private static void Require(bool condition, string message = "Assertion failed.") { if (!condition) throw new InvalidOperationException(message); }
    private static void Equal<T>(T expected, T actual) => Require(EqualityComparer<T>.Default.Equals(expected, actual), $"Expected {expected}; got {actual}.");
    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"Expected {typeof(T).Name}.");
    }
}
