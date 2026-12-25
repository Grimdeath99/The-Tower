using System.Text.Json;
using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class TransportPlacementCases
{
    public static void Register(List<(string, Action)> cases, ContentCatalog catalog)
    {
        cases.Add(("Placement: complete stairs preserve rooms in both construction orders and independent demolition", RoomCoexistence));
        cases.Add(("Placement: per-family room exclusions remain symmetric and configurable", RoomExclusions));
        cases.Add(("Placement: stacked stairs and escalators share landings while duplicate and active removals reject", StackedConnections));
        cases.Add(("Placement: escalator return lane shares the purchase and resumes an active descent even with older rules", EscalatorLanes));
        cases.Add(("Placement: configured width and landing clearance drive the complete validated footprint", WidthAndClearance));
        cases.Add(("Placement: a stair occupies three bays across one rise and reserves both landings", () => ThreeBayFlight(0)));
        cases.Add(("Placement: escalators occupy three bays across one rise and reserve both landings", () =>
        {
            ThreeBayFlight(1);
            ThreeBayFlight(-1);
        }));
        cases.Add(("Placement: distinct installations share a transit gap without reserving room or edge space", TransitGap));
        cases.Add(("Placement: asymmetric gaps apply in either order, even to passing shafts without landing doors", AsymmetricTransitGap));
        cases.Add(("Placement: pure previews and commits agree on geometry money and exhausted topology", AtomicPreview));
        cases.Add(("Placement: basement upper-floor and cap elevator extents use existing support only", ExtentBoundaries));
        cases.Add(("Placement: automatic machinery follows each physical shaft independently of cars, stops and floors", AutomaticMachinery));
        cases.Add(("Placement: live elevator extension preserves car state stops assignments and exact continuation", LiveExtension));
        cases.Add(("Placement: shortening preserves installation identity and rejects unsafe or enabled-stop removal", SafeShortening));
        cases.Add(("Placement: compact car lanes coordinate without reserving additional visible bays", CompactLanes));
        cases.Add(("Placement: landing opportunities remain distinct from enabled stops and input arrays", LandingDefinitions));

        ConstructionWorld World(int top = 6, int bottom = 0)
        {
            var world = new ConstructionWorld(catalog, 2_000_000_000, 7);
            for (var floor = 1; floor <= top; floor++) Good(world.BuildFloor(floor));
            for (var floor = -1; floor >= bottom; floor--) Good(world.BuildFloor(floor));
            return world;
        }
        GameSession Session(TransportRuleset? profile = null)
        {
            var rulesNode = JsonNode.Parse(File.ReadAllText("Data/simulation.rules.json"))!;
            if (profile != null) rulesNode["transport"] = JsonSerializer.SerializeToNode(profile, SimulationRules.JsonOptions);
            var rules = SimulationRules.Load(rulesNode.ToJsonString(), catalog);
            var locations = LocationCatalog.Load(File.ReadAllText("Data/locations.json"));
            var game = new GameSession(catalog, rules, locations, sandbox: true);
            Good(game.World.BuildFloor(1)); Good(game.World.BuildFloor(2));
            return game;
        }
        void RoomCoexistence()
        {
            foreach (var transportFirst in new[] { false, true })
            {
                var game = Session(); var startCash = game.World.CashMinor;
                if (transportFirst) Good(game.Transport.BuildStair(0, 1, 175));
                var room = game.BuildRoom("lobby", 0, 0); Good(room);
                var roomBefore = Json(game.World.Rooms);
                if (!transportFirst) Good(game.Transport.BuildStair(0, 1, 175));
                Check(Json(game.World.Rooms) == roomBefore, "Transport changed a tenant footprint or identity.");
                Check(game.World.CashMinor == startCash - catalog.Get("lobby").CostMinor - 175, "Commands did not charge exact costs.");
                Good(game.Transport.ValidateRemoveStair(0, 1)); Good(game.Transport.RemoveStair(0, 1));
                Check(Json(game.World.Rooms) == roomBefore, "Transport demolition removed the colocated room.");
                Good(game.Transport.BuildStair(0, 1)); Good(game.DemolishRoom(room.EntityId!.Value));
                Check(game.Transport.Stairs.Count == 1 && game.World.Rooms.Count == 0, "Room demolition removed transport.");
            }
        }
        void RoomExclusions()
        {
            foreach (var family in Enum.GetValues<TransportFamily>())
            {
                var profile = new TransportRuleset();
                profile = profile with { Placement = profile.Placement.Select(rule => rule.Family == family ? rule with { AllowsRooms = false } : rule).ToArray() };
                foreach (var room in new[] { "lobby", "office-open-plan" })
                foreach (var transportFirst in new[] { false, true })
                {
                    var game = Session(profile);
                    if (room != "lobby") Good(game.BuildRoom("lobby", 12, 0));
                    CommandResult Place() => family switch {
                        TransportFamily.Stair => game.Transport.BuildStair(0, 1, 100),
                        TransportFamily.Escalator => game.Transport.BuildEscalator(0, 1, 1, 100),
                        _ => game.Transport.InstallBank(new(1, 1, 0, 2, [0, 2], ServiceOnly: family == TransportFamily.ServiceElevator), 100) };
                    if (transportFirst) Good(Place()); else Good(game.BuildRoom(room, 0, 0));
                    var before = game.Serialize();
                    var result = transportFirst ? game.BuildRoom(room, 0, 0) : Place();
                    Check(!result.Success && before == game.Serialize(), $"{family} exclusion changed {room} or allowed one build order.");
                }
            }
        }
        void StackedConnections()
        {
            foreach (var escalator in new[] { false, true })
            {
                var world = World(3); var system = new TransportSystem(world);
                for (var floor = 0; floor < 3; floor++)
                {
                    Good(world.BuildRoom("office", 0, floor));
                    var preview = escalator ? system.ValidateEscalator(floor, 1, 1, 31) : system.ValidateStair(floor, 1, 31);
                    Good(preview); Check(preview.CostMinor == 31, "Preview lost complete-unit price.");
                    Good(escalator ? system.BuildEscalator(floor, 1, 1, 31) : system.BuildStair(floor, 1, 31));
                }
                var before = Json(system.CaptureSnapshot()); var cash = world.CashMinor;
                Check(!(escalator ? system.BuildEscalator(1, 1, -1, 31) : system.BuildStair(1, 1, 31)).Success, "Duplicate unit accepted.");
                Check(before == Json(system.CaptureSnapshot()) && world.CashMinor == cash, "Rejected duplicate changed state.");
                Check(system.CanReach(0, 1, 3, 1), "Stacked units do not form a route.");
                Check(system.CanReach(3, 1, 0, 1), "Connection lost its return lane.");
                Good(system.RequestJourney(1, 0, 1, 3, 1)); system.Step(1);
                Check(!system.ValidateRemoveStair(0, 1).Success && !system.RemoveStair(0, 1).Success, "Active unit was removed.");
                Advance(system, 40); Check(system.JourneyFor(1)!.State == JourneyState.Arrived, "Complete units did not traverse physically.");
                Good(system.RemoveStair(1, 1)); Check(!system.CanReach(0, 1, 3, 1), "Removed unit remains traversable.");
                Check(world.Rooms.Count == 3, "Connection deletion damaged rooms.");
            }
        }
        void EscalatorLanes()
        {
            // The obsolete single-lane setting must also normalize to paired escalators.
            var profile = new TransportRuleset { EscalatorIncludesReturnLane = false };
            var world = World();
            var t = new TransportSystem(world, profile);
            var count = world.Ledger.Count;
            Good(t.BuildEscalator(0, 5, 1, 200));
            Check(t.Ruleset.EscalatorIncludesReturnLane && world.Ledger.Count == count + 1 &&
                t.Stairs.Count == 1 && !t.ValidateEscalator(0, 5, -1).Success,
                "The return lane duplicated a purchase or allowed a second installation.");
            Check(t.CanReach(0, 5, 1, 5) && t.CanReach(1, 5, 0, 5) && !t.CanReach(1, 5, 0, 5, TransportActivity.MaintenanceDuty),
                "The lane direction changed escalator permissions.");
            Good(t.RequestJourney(1, 1, 5, 0, 5));
            t.Step(1);
            Check(!t.ValidateRemoveStair(0, 5).Success, "An occupied return lane could be removed.");
            var resumed = TransportSystem.RestoreSnapshot(world, t.CaptureSnapshot(), profile);
            for (int tick = 2; tick <= 20; tick++) { t.Step(tick); resumed.Step(tick); }
            Check(resumed.JourneyFor(1)?.State == JourneyState.Arrived &&
                JsonSerializer.Serialize(t.CaptureSnapshot()) == JsonSerializer.Serialize(resumed.CaptureSnapshot()),
                "A saved return-lane trip diverged.");
        }

        void WidthAndClearance()
        {
            var profile = new TransportRuleset();
            profile = profile with { Placement = profile.Placement.Select(rule => rule with { WidthBays = 2, HorizontalClearanceBays = 1 }).ToArray() };
            var world = World(3); var system = new TransportSystem(world, profile);
            Check(!system.ValidateStair(0, 0).Success && !system.ValidateStair(0, world.SiteWidth - 2).Success, "Boundary ignored landing clearance.");
            Good(system.BuildStair(0, 1)); Good(system.BuildStair(1, 1));
            Check(system.Occupies(2, 1) && !system.Occupies(3, 1), "Installation width and clearance were conflated.");
            Check(system.FootprintsFor(system.Stairs[0]).Single(part => part.Channel == PlacementChannel.Landing).Width == 4, "Landing channel missing clearance.");
            Check(!system.ValidateEscalator(0, 4, 1).Success, "Neighboring landing envelopes overlap.");
            Good(system.BuildEscalator(0, 5, 1));
            Check(!system.ValidateInstallBank(new(1, 8, 0, 3, [0, 3])).Success, "Elevator ignored connection landing clearance.");
            Good(system.InstallBank(new(1, 9, 0, 3, [0, 3])));
            Check(system.Occupies(10, 3), "Elevator configured width missing.");
            Check(!system.AddCar(1, 2, 10).Success, "Distinct shaft columns partially overlapped.");
            Good(system.AddCar(1, 2, costMinor: 0));
            var detached = profile.Placement; detached[0] = detached[0] with { WidthBays = 8 };
            Check(system.Ruleset.PlacementFor(TransportFamily.Stair).WidthBays == 2, "Inspection mutated owned geometry.");
            var serviceProfile = profile with { Placement = profile.Placement.Select(rule => rule.Family == TransportFamily.ServiceElevator
                ? rule with { WidthBays = 3 } : rule).ToArray() };
            var service = new TransportSystem(World(5), serviceProfile);
            Good(service.InstallBank(new(1, 2, 0, 2, [0, 2], ServiceOnly: true, AdditionalShafts: [new(2, 10)])));
            Check(service.MachineryAt(1, 3) == null && service.MachineryAt(4, 3)?.Definition.Id == 1
                && service.MachineryAt(5, 3) == null && service.MachineryAt(12, 3)?.Definition.Id == 1
                && service.MachineryAt(13, 3) == null, "Service drives must match shaft width without the landing clearance.");
            var serviceBefore = Json(service.CaptureSnapshot());
            var resized = service.GetResizeDefinition(1, 0, 5)!;
            Check(resized.TypeId == "service" && resized.Landings!.SequenceEqual(Enumerable.Range(0, 6)), "Resize draft lost its type or new landing opportunities.");
            var projected = service.FootprintsFor(resized);
            Check(projected.Count(part => part.Channel == PlacementChannel.TransportInstallation && part.Width == 3 && part.Height == 6) == 2
                && projected.Count(part => part.Channel == PlacementChannel.Landing && part.Width == 5) == 12,
                "Resize preview omitted a service shaft or its configured landing clearance.");
            resized.Landings![0] = 5; resized.AdditionalShafts![0] = new(2, 20);
            Check(service.GetResizeDefinition(1, int.MinValue, int.MaxValue) == null && service.GetResizeDefinition(999, 0, 5) == null,
                "Invalid resize draft bounds or identity were accepted.");
            Check(serviceBefore == Json(service.CaptureSnapshot()), "Resize definition inspection changed installation state.");
        }
        void ThreeBayFlight(int direction)
        {
            var world = World(0);
            int x = world.SiteWidth - 3;
            Good(world.BuildFloorSpan(1, x, x + 2));
            var system = new TransportSystem(world);
            var before = Json(world.CaptureSnapshot());
            Check(!system.ValidateStairRun(0, x, 1, 175, direction).Success &&
                !system.BuildStairRun(0, x, 1, 175, direction).Success &&
                system.Stairs.Count == 0 && before == Json(world.CaptureSnapshot()),
                "The third bay needs support on the upper floor too.");
            Good(world.BuildFloorSpan(1, x + 2, x + 3));
            Check(!system.ValidateStairRun(0, x + 1, 1, 175, direction).Success, "An off-site flight was allowed.");
            long cash = world.CashMinor;
            Good(system.ValidateStairRun(0, x, 1, 175, direction));
            Good(system.BuildStairRun(0, x, 1, 175, direction));
            var parts = system.FootprintsFor(system.Stairs.Single());
            var body = parts.Single(p => p.Channel == PlacementChannel.TransportInstallation);
            Check(body.X == x && body.Floor == 0 && body.Width == 3 && body.Height == 1 && body.ClearanceHeight == 2 &&
                parts.Single(p => p.Channel == PlacementChannel.Landing) is { Width: 3, Height: 2 } &&
                world.CashMinor == cash - 175, "Expected one three-bay flight for one purchase.");
            for (int level = 0; level <= 1; level++)
            {
                Check(!system.Occupies(x - 1, level) && Enumerable.Range(x, 3).All(bay => system.Occupies(bay, level)),
                    $"Incorrect landing footprint on floor {level}.");
            }
            Good(world.BuildFloorSpan(2, x, x + 3));
            Check(!system.ValidateInstallBank(new(1, x + 2, 1, 2, [1, 2])).Success,
                "A lift overlapped the far end of an upper landing.");
            Good(system.BuildStairRun(1, x, 1, 175, direction));
            Check(system.CanReach(2, x + 2, 0, x) && system.CanReach(0, x, 2, x + 2),
                "Aligned flights lost their landing or return route.");
            Good(system.RemoveStair(0, x));
            Check(!system.Occupies(x, 0) && system.Occupies(x + 2, 1) && !system.CanReach(2, x, 0, x) && !system.CanReach(0, x, 2, x),
                "Removal released another flight's landing or kept an obsolete route.");
        }

        void TransitGap()
        {
            var game = Session();
            var system = game.Transport;
            Check(system.Ruleset.Placement.All(rule => rule.MinimumTransitGapBays == 1), "New tower spacing was not loaded.");
            Good(system.BuildStair(0, 0)); Good(system.BuildStair(1, 0));
            Good(game.BuildRoom("office", 0, 1));
            var body = system.FootprintsFor(system.Stairs[0]).Single(p => p.Channel == PlacementChannel.TransportInstallation);
            Check(body.MinimumTransitGapBays == 1 && body.Width == 3 && !system.Occupies(3, 1),
                "The separating bay became a physical part of the unit.");
            var before = game.Serialize();
            var quote = system.ValidateEscalator(1, 3, 1, 125);
            Check(!quote.Success && quote.Message.Contains("1 bay") && system.BuildEscalator(1, 3, 1, 125) == quote,
                "The quoted one-bay gap and the committed check disagreed.");
            Check(game.Serialize() == before, "A rejected placement mutated the tower.");
            Good(system.BuildEscalator(1, 4, 1, 125));
            Good(game.World.BuildFloor(3)); Good(game.World.BuildFloor(4));
            Good(system.InstallBank(new(1, 7, 3, 4, [3, 4])));
            Good(system.InstallBank(new(2, 9, 0, 1, [0, 1], ServiceOnly: true)));
            Good(system.InstallBank(new(3, 9, 2, 4, [2, 4])));
            Check(system.Banks.Count == 3, "Disjoint shaft extents at the same X merged.");
            before = game.Serialize();
            Check(!system.ValidateResizeBank(1, 2, 4, 125).Success && !system.ResizeBank(1, 2, 4, 125).Success,
                "An extension ignored a neighboring escalator on its first new floor.");
            Check(game.Serialize() == before, "An invalid extension charged or replaced the shaft.");
            Good(system.InstallBank(new(4, game.World.SiteWidth - 1, 0, 1, [0, 1])));
        }
        void AsymmetricTransitGap()
        {
            var profile = new TransportRuleset();
            profile = profile with { Placement = profile.Placement.Select(rule => rule.Family == TransportFamily.Stair
                ? rule with { WidthBays = 2, MinimumTransitGapBays = 2 }
                : rule with { MinimumTransitGapBays = 0 }).ToArray() };
            foreach (var stairFirst in new[] { false, true })
            foreach (var x in new[] { 7, 8 })
            {
                var system = new TransportSystem(World(3), profile);
                CommandResult Shaft() => system.InstallBank(new(1, x, 0, 3, [0, 3], Landings: [0, 3]));
                Good(stairFirst ? system.BuildStair(1, 4) : Shaft());
                var second = stairFirst ? Shaft() : system.BuildStair(1, 4);
                Check(second.Success == (x == 8), "Body separation changed with construction order or missing landing doors.");
                if (second.Success) Good(system.InstallBank(new(2, x + 1, 0, 3, [0, 3], ServiceOnly: true)));
            }
        }
        void AtomicPreview()
        {
            var world = World(2); var system = new TransportSystem(world);
            var before = Json(system.CaptureSnapshot()); var ledger = Json(world.CaptureSnapshot());
            for (var repeat = 0; repeat < 5; repeat++)
            {
                Good(system.ValidateStair(0, 3, 10));
                Check(!system.ValidateStair(2, 3, 10).Success && !system.BuildStair(2, 3, 10).Success, "Missing upper slab accepted.");
                Check(!system.ValidateEscalator(0, 3, 0, 10).Success, "Invalid direction accepted.");
                Check(!system.ValidateStair(0, 3, -1).Success && !system.BuildStair(0, 3, -1).Success, "Negative price accepted.");
                Check(!system.ValidateStair(0, 3, long.MaxValue).Success && !system.BuildStair(0, 3, long.MaxValue).Success, "Unaffordable unit accepted.");
            }
            Check(before == Json(system.CaptureSnapshot()) && ledger == Json(world.CaptureSnapshot()), "Preview or failed command changed authoritative state.");
            var exhausted = TransportSystem.RestoreSnapshot(world, system.CaptureSnapshot() with { TopologyVersion = int.MaxValue });
            Check(!exhausted.ValidateStair(0, 3, 10).Success && !exhausted.BuildStair(0, 3, 10).Success, "Exhausted topology accepted money before failing.");
            Check(ledger == Json(world.CaptureSnapshot()), "Topology failure charged money.");
        }
        void ExtentBoundaries()
        {
            var world = World(249, -10); var system = new TransportSystem(world);
            Good(system.InstallBank(new(1, 1, -10, -1, [-10, -1])));
            Good(system.InstallBank(new(2, 2, 245, 249, [245, 249])));
            Good(system.InstallBank(new(3, 3, 9, 19, [9, 19], TypeId: "express")));
            Check(system.MachineryAt(1, 0)?.Definition.Id == 1 && system.MachineryAt(2, 250)?.Definition.Id == 2
                && system.MachineryAt(3, 20)?.Definition.Id == 3 && !system.Occupies(2, 250),
                "The drive should sit exactly above the shaft, even above the highest buildable floor.");
            Check(!system.CanReach(0, 3, 19, 3), "An isolated upper-floor installation invented a ground connection.");
            Check(!system.ValidateInstallBank(new(4, 4, 248, 250, [248, 250])).Success, "Physical cap exceeded.");
            Check(!system.ValidateInstallBank(new(4, 4, -11, -1, [-11, -1])).Success, "Basement cap exceeded.");
            Check(!system.ValidateInstallBank(new(4, 4, 5, 5, [5, 5])).Success, "One-floor elevator accepted.");
        }
        void AutomaticMachinery()
        {
            var world = World(6, -3);
            var system = new TransportSystem(world);
            long cash = world.CashMinor;
            Good(system.InstallBank(new(1, 2, -3, -2, [-3, -2]), 100));
            Check(system.MachineryAt(2, -1)?.Definition.Id == 1 && !system.Occupies(2, -1)
                && system.BankAt(2, -1) == null && !system.CanReach(-2, 2, -1, 2),
                "Basement machinery created a physical landing or a route.");
            Good(system.AddCar(1, 2));
            Good(system.AddCar(1, 3, x: 8));
            Check(system.MachineryAt(3, -1) == null && system.MachineryAt(8, -1)?.Definition.Id == 1,
                "Compact cars should share a drive and separate shafts should each have one.");
            Good(system.ResizeBank(1, -3, 6, 10));
            Check(world.Rooms.Count == 0 && world.CashMinor == cash - 100 - 8 * 2 * 10
                && system.MachineryAt(2, -1) == null && system.MachineryAt(8, -1) == null
                && system.MachineryAt(2, 7)?.Definition.MachineryFloor == 7 && system.MachineryAt(8, 7)?.Definition.Id == 1,
                "A drive stayed at the last enabled stop or cost a room, a floor or extra money.");
            var json = Json(system.CaptureSnapshot());
            Check(!json.Contains("MachineryFloor"), "A derived machine location was written into the save.");
            system = TransportSystem.RestoreSnapshot(world, JsonSerializer.Deserialize<TransportSnapshot>(json)!);
            Check(system.MachineryAt(8, 7)?.Definition.Id == 1, "The roof drive disappeared after reloading.");
            Good(system.RemoveCar(1, 3));
            Good(system.RemoveCar(1, 2));
            Check(system.MachineryAt(8, 7) == null && system.MachineryAt(2, 7)?.Definition.Id == 1,
                "Removing a car left a drive behind or removed a shared drive.");
            Good(system.ResizeBank(1, -3, 1, 10));
            Good(system.InstallBank(new(2, 2, 2, 5, [2, 5], TypeId: "express")));
            Check(system.MachineryAt(2, 7) == null && system.MachineryAt(2, 2)?.Definition.Id == 1
                && system.BankAt(2, 2)?.Definition.Id == 2, "A machine displaced a second bank above the first one.");
            Good(system.RemoveBank(1));
            Check(system.MachineryAt(2, 2) == null && system.MachineryAt(2, 6)?.Definition.Id == 2,
                "Removing the lower shaft did not remove exactly its own drive.");
        }
        void LiveExtension()
        {
            var world = World(6, -2); var system = new TransportSystem(world);
            Good(system.InstallBank(new(1, 2, 0, 3, [0, 3], Capacity: 1)));
            Good(system.AddCar(1, 2, costMinor: 10)); Good(system.AddCar(1, 3, 8, 10));
            for (var id = 1; id <= 18; id++) Good(system.RequestJourney(id, 0, 2, 3, 2, patienceTicks: 2000));
            Until(system, () => system.Cars.Any(car => car.State == CarState.Traveling) && system.Metrics.Waiting > 0);
            var cars = Json(system.CaptureSnapshot().Banks[0]);
            var actualCars = Json(system.Cars); var journeys = Json(system.Journeys); var cash = world.CashMinor;
            var preview = system.ValidateResizeBank(1, -2, 6, 137); Good(preview);
            Check(preview.CostMinor == 137 * 5 * 2, "Compact lanes multiplied physical extension price.");
            Check(cars == Json(system.CaptureSnapshot().Banks[0]) && cash == world.CashMinor, "Resize preview changed state.");
            Good(system.ResizeBank(1, -2, 6, 137));
            Check(actualCars == Json(system.Cars) && journeys == Json(system.Journeys), "Live extension changed a car, passenger, queue age, or assignment.");
            Check(world.CashMinor == cash - preview.CostMinor, "Extension charged the wrong incremental amount.");
            Check(system.Banks[0].Definition.Stops.SequenceEqual([0, 3]) && system.Banks[0].Definition.Landings!.SequenceEqual(Enumerable.Range(-2, 9)), "Landing opportunities overwrote enabled stops.");
            Check(!system.CanReach(0, 2, 6, 2), "Disabled new landing became a served stop.");
            var restored = TransportSystem.RestoreSnapshot(world, system.CaptureSnapshot());
            for (var i = 0; i < 400; i++) { Advance(system, 1); Advance(restored, 1); Check(Json(system.CaptureSnapshot()) == Json(restored.CaptureSnapshot()), "Extended live state diverged after save/load."); }
            Check(system.Journeys.All(person => person.State == JourneyState.Arrived), "Extension stranded existing passengers.");
            Good(system.ConfigureBank(system.Banks[0].Definition with { Stops = [-2, 0, 3, 6] }));
            Check(system.CanReach(-2, 2, 6, 2), "New landing could not be enabled after extension.");
        }
        void SafeShortening()
        {
            var world = World(); var system = new TransportSystem(world);
            Good(system.InstallBank(new(1, 1, 0, 6, [1, 3])));
            var cash = world.CashMinor; Good(system.ResizeBank(1, 1, 4, 100));
            Check(system.Banks[0].Definition.Id == 1 && world.CashMinor == cash, "Safe shortening changed identity or invented a refund.");
            var before = Json(system.CaptureSnapshot());
            Check(!system.ResizeBank(1, 2, 4, 100).Success, "Enabled stop removed by shortening.");
            Check(before == Json(system.CaptureSnapshot()), "Rejected shortening changed state.");
            Good(system.RequestJourney(1, 1, 1, 3, 1));
            Check(!system.ValidateResizeBank(1, 1, 3, 100).Success, "Waiting passenger ignored by shortening guard.");
            Until(system, () => system.Cars[0].State == CarState.Traveling);
            Check(!system.ValidateRemoveBank(1).Success && !system.RemoveBank(1).Success, "Moving elevator was removed.");
            Check(!system.ResizeBank(1, 1, 3, 100).Success, "Moving elevator was shortened.");
            Check(!system.ValidateResizeBank(1, -10, 6, long.MaxValue).Success, "Invalid unsupported extension preview succeeded.");
        }
        void CompactLanes()
        {
            var world = World(3); var system = new TransportSystem(world);
            Good(system.InstallBank(new(1, 2, 0, 3, [0, 3], Capacity: 2)));
            Good(system.AddCar(1, 2, costMinor: 100));
            Check(system.Cars.Count == 2 && system.Cars.All(car => car.X == 2) && !system.Occupies(3, 1), "Compact fleet reserved another bay.");
            Good(system.BuildStair(0, 4));
            var used = new HashSet<int>();
            for (var id = 1; id <= 16; id++) Good(system.RequestJourney(id, 0, 2, 3, 2, patienceTicks: 1000));
            for (var step = 0; step < 300 && system.Journeys.Any(person => person.State != JourneyState.Arrived); step++)
            {
                Advance(system, 1);
                foreach (var car in system.Cars.Where(car => car.PassengerCount > 0)) used.Add(car.CarId);
                Check(system.Cars.SelectMany(car => car.PassengerIds).Distinct().Count() == system.Cars.Sum(car => car.PassengerCount), "Compact lane passengers duplicated.");
            }
            Check(used.SetEquals([1, 2]) && system.Journeys.All(person => person.State == JourneyState.Arrived), "Compact cars did not independently serve real demand.");
            Good(system.RemoveCar(1, 2)); Check(system.Occupies(2, 1), "Removing a compact lane removed shared geometry.");
        }
        void LandingDefinitions()
        {
            var world = World(); var system = new TransportSystem(world);
            var stops = new[] { 0, 3 }; var landings = new[] { 0, 2, 3, 6 };
            Good(system.InstallBank(new(1, 2, 0, 6, stops, Landings: landings, TypeId: "express")));
            stops[1] = 6; landings[0] = 1; system.Banks[0].Definition.Landings![0] = 5;
            Check(system.Banks[0].Definition.Stops.SequenceEqual([0, 3]) && system.Banks[0].Definition.Landings!.SequenceEqual([0, 2, 3, 6]), "Landing or stop arrays are not detached.");
            Check(!system.ConfigureBank(system.Banks[0].Definition with { Stops = [0, 4] }).Success, "Stop without landing accepted.");
            Check(!system.ConfigureBank(system.Banks[0].Definition with { Landings = [0, 3, 3] }).Success, "Duplicate landing accepted.");
            Good(system.InstallBank(new(2, 4, 0, 6, [0, 6], ServiceOnly: true)));
            Check(system.Banks[1].Definition.TypeId == "service", "Legacy service constructor did not normalize type.");
            Check(!system.ValidateBank(new(3, 6, 0, 6, [0, 6], TypeId: "service")).Success, "Type/access mismatch accepted.");
        }
    }
    private static string Json<T>(T value) => JsonSerializer.Serialize(value);
    private static void Good(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    private static void Advance(TransportSystem system, int ticks) { for (var i = 0; i < ticks; i++) system.Step(system.CurrentTick + 1); }
    private static void Until(TransportSystem system, Func<bool> condition)
    { for (var tick = 0; tick < 1000 && !condition(); tick++) Advance(system, 1); Check(condition(), "Transport condition timed out."); }
}
