using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

public static partial class Program
{
    static partial void RegisterCatalogueCases(List<(string Name, Action Run)> cases)
    {
        OfficeWorkweekTests.Register(cases, Catalog, Rules, Locations);
        cases.Add(("Offices registry: 24 schedules, prices and visual thresholds", OfficeInventory));
        cases.Add(("Offices registry: all sites apply the same rank, route and capacity gates", OfficeSites));
        cases.Add(("Offices registry: first obstruction, two-way doors and full footprint release", OfficePlacement));
        cases.Add(("Offices registry: stairs, elevator stops and escalators serve each headquarters floor", OfficeThroughRoutes));
        cases.Add(("Offices registry: one 24 × 5 suite at the 250-floor limit", OfficeTowerCap));
        cases.Add(("Services registry: all sites preserve rank gates, aliases and legacy pricing", ServicesPermits));
        cases.Add(("Services registry: two-way access, shared transport and utility supply", ServicesPlacement));
        cases.Add(("Services registry: security assistance cannot replace upkeep at the same target", ConcurrentRoomCare));
        cases.Add(("Services registry: independent work orders share an address and keep unique task IDs", ServicesWorkDirectory));
        cases.Add(("Leisure placement: all locations and sites preserve rank gates, lobby routes and narrow footprints", LeisureSites));
        cases.Add(("Leisure placement: two-way entrance, upper volume, shared transport and utility supply", LeisurePermits));
        cases.Add(("Catalogue: shared room and transport footprints in both build orders", CatalogueTransport));
        cases.Add(("Utilities: spare kits shorten on-site maintenance exactly once across reload", UtilityPartsWork));
        cases.Add(("Utilities: machinery rooms save a quarter of lift wear across reload", UtilityLiftWear));
        cases.Add(("Catalogue: unsupported operating models and duplicate utility references identify the facility", () =>
        {
            CatalogueReject(() => ContentCatalog.Load(CatalogueEdit(root => CatalogueFacility(root, "shop")["operations"]!["model"] = "InventoryMagic")), "shop", "unsupported");
            CatalogueReject(() => ContentCatalog.Load(CatalogueEdit(root => CatalogueFacility(root, "office")["operations"]!["utilities"] = new JsonArray("Power", "power"))), "office", "unique");
        }));
        cases.Add(("Catalogue: every registered facility including public space requires an operating rule", () =>
        {
            foreach (var id in new[] { "office", "atrium", "dock" })
                CatalogueReject(() => SimulationRules.Load(RulesEdit(root => root["businesses"]!.AsArray().Remove(CatalogueRule(root, id))), Catalog), id, "missing runtime");
        }));
        cases.Add(("Catalogue: duplicate and orphan operating rules identify the offending ID", () =>
        {
            CatalogueReject(() => SimulationRules.Load(RulesEdit(root => root["businesses"]!.AsArray().Add(CatalogueRule(root, "cafe").DeepClone())), Catalog), "cafe", "duplicate");
            CatalogueReject(() => SimulationRules.Load(RulesEdit(root => CatalogueRule(root, "cafe")["id"] = "unknown-cafe"), Catalog), "unknown-cafe", "unknown facility");
        }));
        cases.Add(("Catalogue: a supported model cannot silently replace the definition's operating behavior", () =>
        {
            CatalogueReject(() => SimulationRules.Load(RulesEdit(root => CatalogueRule(root, "office")["model"] = "Shop"), Catalog), "office", "contradicts");
            CatalogueReject(() => SimulationRules.Load(RulesEdit(root => CatalogueRule(root, "office")["model"] = "Unknown"), Catalog), "office", "unsupported");
        }));
        cases.Add(("Catalogue: invalid business ranges report both content ID and actionable field", () =>
        {
            foreach (var (field, value, diagnostic) in new (string, int, string)[]
            {
                ("capacity", 201, "capacity"), ("priceMinor", -1, "price"), ("upkeepMinor", -1, "upkeep"),
                ("staffSalaryMinor", -1, "salary"), ("staff", 21, "staff"), ("closeHour", 8, "opening hours"),
                ("visitSeconds", 0, "visit"), ("arrivalIntervalSeconds", 0, "arrivals"),
                ("stayDays", 0, "stay"), ("serviceSeconds", 0, "service")
            })
                CatalogueReject(() => SimulationRules.Load(RulesEdit(root => CatalogueRule(root, "office")[field] = value), Catalog), "office", diagnostic);
        }));
        cases.Add(("Catalogue: omitted monetary and allocation fields cannot silently become zero", () =>
        {
            foreach (var field in new[] { "priceMinor", "upkeepMinor", "staffSalaryMinor", "capacity", "staff", "openHour" })
                CatalogueReject(() => SimulationRules.Load(RulesEdit(root => CatalogueRule(root, "office").Remove(field)), Catalog), field);
        }));
        cases.Add(("Catalogue: occupant models require real capacity while public and advertising models allow zero", () =>
        {
            foreach (var id in new[] { "office", "studio", "condo", "cafe", "hotel-room", "shop", "cinema", "event-hall", "parking", "subway", "dock" })
            {
                CatalogueReject(() => ContentCatalog.Load(CatalogueEdit(root => CatalogueFacility(root, id)["operations"]!["capacity"] = 0)), id, "positive capacity");
                CatalogueReject(() => SimulationRules.Load(RulesEdit(root => CatalogueRule(root, id)["capacity"] = 0), Catalog), id, "positive capacity");
            }
            foreach (var id in new[] { "lobby", "atrium", "billboard" })
                Check(Catalog.Get(id).Operations.Capacity == 0 && Rules.For(id)!.Capacity == 0,
                    id + ": a non-occupant model should retain its valid zero capacity.");
        }));
        cases.Add(("Catalogue: malformed and null rules produce content errors instead of runtime failures", () =>
        {
            foreach (var json in new[] { "{", "null", "{}" })
                CatalogueReject(() => SimulationRules.Load(json, Catalog));
            CatalogueReject(() => SimulationRules.Load(RulesEdit(root => root["businesses"]![0] = null), Catalog), "business rule");
            CatalogueReject(() => SimulationRules.Load(RulesEdit(root => CatalogueRule(root, "office")["id"] = null), Catalog), "facility ID");
        }));
        cases.Add(("Catalogue: an explicitly defined supported variant loads without hardcoded content counts or metadata pricing", () =>
        {
            var catalog = ContentCatalog.Load(CatalogueEdit(root =>
            {
                var extra = CatalogueFacility(root, "cafe").DeepClone();
                extra["id"] = "test-cafe-variant";
                root["facilities"]!.AsArray().Add(extra);
            }));
            var rules = SimulationRules.Load(RulesEdit(root =>
            {
                var extra = CatalogueRule(root, "cafe").DeepClone();
                extra["id"] = "test-cafe-variant";
                extra["priceMinor"] = 0;
                extra["upkeepMinor"] = 12345;
                root["businesses"]!.AsArray().Add(extra);
            }), catalog);
            Check(rules.For("test-cafe-variant") is { Model: "Food", PriceMinor: 0, UpkeepMinor: 12345 }
                && catalog.Get("test-cafe-variant").Operations.DailyUpkeepMinor != 12345,
                "An explicit free price or runtime tuning was overwritten by duplicate display metadata.");
        }));
        cases.Add(("Catalogue: all 736 current entries place atomically and obey closed operation without rendering", () =>
        {
            Check(Catalog.Definitions.Count == 736, "Update the reviewed catalogue inventory when adding approved content.");
            foreach (var facility in Catalog.Definitions)
            {
                // Controlled geometry/rank fixtures verify entry coverage, not earned progression or completed business models.
                var game = new GameSession(Catalog, Rules, Locations,
                    facility.Id == "dock" ? "hawaii" : facility.Local?.OriginId ?? "tokyo", facility.Id == "dock" ? "waterfront" : "transit");
                if (facility.Id == "dock") Succeed(game.World.PromoteRank(Locations.DockMinimumRank));
                if (facility.Id == "subway") Succeed(game.World.PromoteRank(Locations.SubwayMinimumRank));
                if (game.World.Rank < GameSession.RequiredRank(facility)) Succeed(game.World.PromoteRank(GameSession.RequiredRank(facility)));
                var floor = PlacementLevel(facility);
                for (int level = -1; level >= floor; level--)
                {
                    Succeed(game.World.BuildFloorSpan(level, 0, 60));
                    Succeed(game.Transport.BuildStair(level, 8, Rules.StairCostMinor));
                }
                for (int level = 1; level < floor + facility.Height; level++)
                {
                    Succeed(game.World.BuildFloor(level));
                    if (facility.Office != null || facility.Utility != null)
                        Succeed(game.Transport.BuildStair(level - 1, 4, Rules.StairCostMinor));
                }
                Build(game, "lobby", 0, 0);
                if (facility.Id == "waste-chute-inlet") Build(game, "waste", 10, 0);
                if (facility.Id == "lift-machinery-room")
                {
                    Succeed(game.Transport.InstallBank(new(1, 8, 0, 1, [0, 1]), Rules.ElevatorCostMinor));
                    Succeed(game.Transport.InstallBank(new(2, 18, 0, 1, [0, 1]), Rules.ElevatorCostMinor));
                }
                var beforePreview = game.Serialize();
                Succeed(game.ValidateRoom(facility.Id, 10, floor));
                Check(game.Serialize() == beforePreview, facility.Id + ": placement preview mutated the session.");
                var cash = game.World.CashMinor;
                var room = Build(game, facility.Id, 10, floor);
                Check(game.World.CashMinor == cash - facility.CostMinor && game.IsAccessible(room),
                    facility.Id + ": valid placement was not charged exactly or physically accessible.");
                var beforeFailure = game.Serialize();
                Check(!game.BuildRoom(facility.Id, 10, floor).Success && game.Serialize() == beforeFailure,
                    facility.Id + ": overlap rejection changed cash, IDs, rooms or operations.");
                var second = Build(game, facility.Id, 10 + Math.Max(10, facility.Width), floor);
                Check(second == room + 1, facility.Id + ": rejected placement consumed a room ID.");
                Succeed(game.SetOpen(room, false)); Succeed(game.SetOpen(second, false));
                var paused = game.Serialize();
                _ = game.OperationFor(room); _ = game.DemandFor(room); _ = game.OperatingWarning(room);
                _ = game.Rules.For(facility.Id); _ = game.World.Catalog.Get(facility.Id);
                Check(game.Serialize() == paused, facility.Id + ": inspection advanced the simulation.");
                var resumed = Restore(game);
                game.Advance(3600); resumed.Advance(3600);
                Check(game.Serialize() == resumed.Serialize(), facility.Id + ": closed headless continuation diverged after loading.");
                Check(!game.World.Ledger.Any(entry => (entry.EntityId == room || entry.EntityId == second) && entry.AmountMinor > 0)
                    && !game.People.Any(person => person.RoomId == room || person.RoomId == second),
                    facility.Id + ": a closed facility created customer activity or income.");
            }
        }));
        cases.Add(("Catalogue: placement keeps subway site/network and Hawaii waterfront gates even in sandbox", () =>
        {
            foreach (var (id, location, site, floor, sandbox) in new (string, string, string, int, bool)[]
            {
                ("dock", "hawaii", "waterfront", 0, false), // Rank 1 is below the optional dock gate.
                ("dock", "tokyo", "waterfront", 0, true),
                ("dock", "hawaii", "central", 0, true),
                ("dock", "hawaii", "waterfront", -1, true),
                ("subway", "tokyo", "central", -3, true),
                ("subway", "hawaii", "transit", -3, true),
                ("subway", "abu-dhabi", "transit", -3, true),
                ("subway", "tokyo", "transit", 0, true),
                ("parking", "tokyo", "central", 0, true)
            })
            {
                var game = new GameSession(Catalog, Rules, Locations, location, site, sandbox);
                Build(game, "lobby", 0, 0);
                for (int level = -1; level >= floor; level--)
                {
                    Succeed(game.World.BuildFloorSpan(level, 0, 40));
                    Succeed(game.Transport.BuildStair(level, 8, Rules.StairCostMinor));
                }
                var before = game.Serialize();
                var result = game.BuildRoom(id, 10, floor);
                Check(!result.Success && !string.IsNullOrWhiteSpace(result.Message) && game.Serialize() == before,
                    $"{id}: {location}/{site}, floor {floor}, sandbox {sandbox} bypassed placement restrictions or mutated state.");
            }
        }));
    }

    private static int PlacementLevel(FacilityDefinition d) => d.Id switch
    {
        "subway" or "parking" or "pneumatic-waste-hub" => -d.Height,
        "lift-machinery-room" or "waste-chute-inlet" => 1,
        _ => d.Utility is { Roof: true } ? 1 : 0
    };

    private static void CatalogueTransport()
    {
        // Machinery has its own adjacent-bank and clearance tests.
        var shared = Catalog.Definitions.Where(d => d.Id != "lift-machinery-room").ToArray();
        foreach (var facility in shared)
        foreach (var family in Enum.GetValues<TransportFamily>())
        {
            var game = new GameSession(Catalog, Rules, Locations, facility.Id == "dock" ? "hawaii" : facility.Local?.OriginId ?? "tokyo",
                facility.Id == "dock" ? "waterfront" : "transit", sandbox: true);
            // The fixed-width lobby definition may coexist with other fixed lobbies.
            // A variable-width street lobby instead extends its own entrance.
            Build(game, "lobby", 0, 0);
            int floor = PlacementLevel(facility);
            int bottom = Math.Min(0, floor);
            int top = floor == 1 ? 1 : Math.Max(1, floor + facility.Height);
            for (int level = -1; level >= bottom; level--) Succeed(game.BuildFloorSpan(level, 0, 60));
            for (int level = 1; level <= top; level++) Succeed(game.BuildFloorSpan(level, 0, 60));
            // Meet entrance requirements independently. Only the tested installations reach the extra floor.
            for (int level = bottom; level < top - 1; level++) Succeed(game.Transport.BuildStair(level, 5, Rules.StairCostMinor));
            if (floor == 1) Succeed(game.Transport.BuildStair(0, 5, Rules.StairCostMinor));
            if (facility.Id == "waste-chute-inlet") Build(game, "waste", 10, 0);

            var context = $"{facility.Id} / {family}";
            var service = family == TransportFamily.ServiceElevator;
            void Install(int x, int bank)
            {
                if (family is TransportFamily.PublicElevator or TransportFamily.ServiceElevator)
                {
                    var stops = Enumerable.Range(bottom, top - bottom + 1).ToArray();
                    Succeed(game.Transport.InstallBank(new(bank, x, bottom, top, stops, ServiceOnly: service), Rules.ElevatorCostMinor));
                }
                else for (int level = bottom; level < top; level++)
                    Succeed(family == TransportFamily.Stair ? game.Transport.BuildStair(level, x, Rules.StairCostMinor)
                        : game.Transport.BuildEscalator(level, x, 1, Rules.EscalatorCostMinor));
            }

            const int left = 10;
            var placement = game.Transport.Ruleset.PlacementFor(family);
            int right = left + Math.Max(facility.Width + 2, placement.WidthBays + placement.MinimumTransitGapBays);
            // The Sky Suite's upper salon is open over offsets 1 and 2. A full
            // flight fits in the three supported bays beyond the opening.
            int offset = facility.Id == HotelCatalog.Sky && placement.WidthBays > 1 ? 3 : 0;
            var first = Build(game, facility.Id, left, floor);
            var original = game.OperationFor(first);
            Install(left + offset, 1);
            Install(right + offset, 2);
            Succeed(game.ValidateRoom(facility.Id, right, floor));
            var second = Build(game, facility.Id, right, floor);
            Check(game.OperationFor(first) == original && game.IsAccessible(first) && game.IsAccessible(second),
                $"{context} changed room operation or access.");
            for (int level = bottom; level <= top; level++)
                Check(game.Transport.Occupies(left + offset, level) && game.Transport.Occupies(right + offset, level),
                    $"{context} lost transport on level {level}.");
            var loaded = Restore(game);
            Check(loaded.Serialize() == game.Serialize() && loaded.Transport.CanReach(bottom, left, top, left, service)
                && loaded.Transport.CanReach(top, left, bottom, left, service),
                $"{context} changed on reload or lost two-way access.");
        }
        Console.WriteLine($"Checked {shared.Length} shared rooms with {Enum.GetValues<TransportFamily>().Length} transport families in both orders.");
    }

    private static void LeisureSites()
    {
        foreach (var location in Locations.Locations)
        foreach (var site in location.Sites)
        {
            var game = new GameSession(Catalog, Rules, Locations, location.Id, site.Id);
            Check(!game.BuildRoom("karaoke-room", 4, 0).Success, "Missing lobby permitted an admission route.");
            Succeed(game.BuildLobby(0, 0, 4, 1));
            long room = Build(game, "karaoke-room", 4, 0); // Bays 05 through 07.
            Check(!game.BuildRoom("karaoke-room", 4, 0).Success && game.IsAccessible(room),
                $"{location.Id}/{site.Id}: duplicate footprint or unreachable karaoke.");
            int end = 10 + LeisureCatalog.Venues.Max(v => v.Width);
            Succeed(game.BuildFloorSpan(1, 0, end));
            Succeed(game.BuildFloorSpan(2, 0, end));
            foreach (var venue in LeisureCatalog.Venues)
                Check(game.ValidateRoom(venue.Id, 10, 0).Success == (venue.Rank == 1),
                    $"Incorrect rank 1 permit for {venue.Id} in {location.Id}/{site.Id}.");
            Succeed(game.World.PromoteRank(7));
            foreach (var venue in LeisureCatalog.Venues) Succeed(game.ValidateRoom(venue.Id, 10, 0));
        }
    }

    private static void LeisurePermits()
    {
        var game = new GameSession(Catalog, Rules, Locations, sandbox: true);
        Succeed(game.BuildLobby(0, 0, 4, 1));
        for (int level = 1; level <= 4; level++) Succeed(game.BuildFloorSpan(level, 0, 44));
        void Reject(string id, int x, int floor, string reason)
        {
            var before = game.Serialize();
            var preview = game.ValidateRoom(id, x, floor);
            Check(!preview.Success && preview.Message.Contains(reason, StringComparison.OrdinalIgnoreCase)
                && !game.BuildRoom(id, x, floor).Success && before == game.Serialize(),
                $"{id}: preview or commit should reject '{reason}' atomically, got '{preview.Message}'.");
        }
        const string wheel = "indoor-sky-wheel";
        Reject(wheel, 8, 1, "both directions");
        Succeed(game.Transport.BuildEscalator(0, 3, 1, Rules.EscalatorCostMinor));
        Succeed(game.ValidateRoom(wheel, 8, 1));
        Succeed(game.Transport.BuildStair(0, 18, Rules.StairCostMinor));
        // Only the top level overlaps the transport fixtures.
        Succeed(game.Transport.BuildStair(3, 17, Rules.StairCostMinor));
        Succeed(game.Transport.BuildEscalator(3, 26, 1, Rules.EscalatorCostMinor));
        Succeed(game.Transport.InstallBank(new(1, 35, 3, 4, [3, 4]), Rules.ElevatorCostMinor));
        foreach (int bay in new[] { 17, 26, 35 }) Succeed(game.ValidateRoom(wheel, bay, 1));
        var id = Build(game, wheel, 8, 1);
        Check(game.IsAccessible(id) && !game.Transport.CanReach(1, 8, 3, 8), "A ride became public transport.");
        Succeed(game.Transport.BuildStair(1, 7, Rules.StairCostMinor));
        Succeed(game.Transport.BuildEscalator(2, 11, 1, Rules.EscalatorCostMinor));
        Succeed(game.Transport.InstallBank(new BankDefinition(2, 15, 1, 4, [1, 2, 3, 4]), Rules.ElevatorCostMinor));
        Check(game.Transport.CanReach(1, 8, 4, 8) && Restore(game).Serialize() == game.Serialize(),
            "The public shaft through the wheel did not connect above it or survive reload.");

        game = NewGame();
        Build(game, "lobby", 0, 0);
        for (int n = 1; n < game.UtilityCapacity; n++) Build(game, "public-restroom", 6 + n * 2, 0);
        Reject("photo-studio", 52, 0, "utility");
        Build(game, "utility-room", 40, 0);
        var studio = Build(game, "photo-studio", 52, 0);
        Check(game.HasUtilities(studio), "Newly supplied attraction received no utility slot.");
    }

    private static JsonObject CatalogueFacility(JsonObject root, string id) => root["facilities"]!.AsArray()
        .Single(node => node!["id"]!.GetValue<string>() == id)!.AsObject();
    private static JsonObject CatalogueRule(JsonObject root, string id) => root["businesses"]!.AsArray()
        .Single(node => node!["id"]!.GetValue<string>() == id)!.AsObject();
    private static string CatalogueEdit(Action<JsonObject> edit)
    {
        var root = JsonNode.Parse(File.ReadAllText(Path.Combine(Data, "construction.catalog.json")))!.AsObject();
        edit(root); return root.ToJsonString();
    }
    private static string RulesEdit(Action<JsonObject> edit)
    {
        var root = JsonNode.Parse(File.ReadAllText(Path.Combine(Data, "simulation.rules.json")))!.AsObject();
        edit(root); return root.ToJsonString();
    }
    private static void CatalogueReject(Action action, params string[] diagnostic)
    {
        try { action(); }
        catch (ContentValidationException error)
        {
            foreach (var expected in diagnostic)
                Check(error.Message.Contains(expected, StringComparison.OrdinalIgnoreCase),
                    $"Expected diagnostic '{expected}', got '{error.Message}'.");
            return;
        }
        throw new InvalidOperationException("Invalid catalogue/rules were accepted.");
    }
}
