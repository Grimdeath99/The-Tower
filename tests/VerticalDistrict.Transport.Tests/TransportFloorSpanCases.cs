using System.Text.Json;
using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class TransportFloorSpanCases
{
    public static void Register(List<(string, Action)> cases, ContentCatalog catalog)
    {
        cases.Add(("Floor spans: gap fill invalidates public and service routes without moving waiting people", BridgeGap));
        cases.Add(("Wide site: independent edge corridors, high-bay access cache, stairs, escalators and lift extension", WideSite));
        cases.Add(("Wide site: custom limits, full landing clearance and long walks survive restore", CustomWidth));
        cases.Add(("Floor spans: independent wings use real permitted detours and distinct bank halls", SeparateHalls));
        cases.Add(("Floor spans: stairs, escalators and elevator clearances require complete bay support in either order", Placement));
        cases.Add(("Floor spans: restore rejects active walks over missing bays even after a topology edit", InvalidWalk));
        cases.Add(("Floor spans: an occupied extension preserves leases, passengers, service work and exact saved continuation", LiveDistrict));
        cases.Add(("Floor spans: a café and restroom need a continuous local corridor even when both wings have access", LocalService));

        ConstructionWorld World() => new(catalog, 250_000_000, 7);
        void WideSite()
        {
            var world = World();
            int width = world.SiteWidth, right = width - 1;
            Check(width == 256, "The default site must include bay 256.");
            Good(world.BuildFloorSpan(1, 0, ConstructionWorld.LegacyWidth));
            Good(world.BuildFloorSpan(1, width - 10, width));
            var t = new TransportSystem(world);
            Good(t.BuildStair(0, 0));
            bool Preview(int x) => t.CanAccessAny(0, 0, x, [1], TransportActivity.Public);
            Check(Preview(31) && !Preview(32) && !Preview(right) && !t.CanReach(0, 0, 1, right),
                "The disconnected east wing aliased the live west corridor.");
            foreach (int x in new[] { -1, width, int.MaxValue })
                Check(!Preview(x) && !t.ValidateStair(0, x).Success && !t.ValidateEscalator(0, x, 1).Success
                    && !t.ValidateBank(new(1, x, 0, 1, [0, 1])).Success && !t.RequestJourney(1, 0, 0, 0, x).Success,
                    "Transport accepted an off-site bay.");
            Check(!t.ValidateRoomFootprint(right - 2, 1, 4, 2).Success && t.ValidateRoomFootprint(right - 3, 1, 4, 2).Success,
                "A room's right edge did not respect the site boundary.");
            Good(t.InstallBank(new(1, right, 0, 1, [0, 1])));
            Check(Preview(right) && !Preview(127) && t.CanReach(0, 0, 1, right) && !t.ValidateResizeBank(1, 0, 2, 1).Success,
                "Reachability or shaft support was incorrect beyond the original site.");
            Good(world.BuildFloorSpan(2, width - 10, width));
            Good(t.ResizeBank(1, 0, 2, 1));
            Good(t.ConfigureBank(t.Banks.Single().Definition with { Stops = [0, 1, 2] }));
            Good(t.BuildStair(1, right - 4));
            Good(t.BuildEscalator(0, right - 8, 1));
            Check(t.CanReach(0, 0, 2, right) && t.Occupies(right, 2) && t.Occupies(right - 6, 1),
                "Transport failed to reach the new upper floor.");
            Good(t.SetBankOutOfService(1, true));
            Check(t.CanReach(0, 0, 2, right), "The escalator and stairs did not offer an independent route.");
        }

        void CustomWidth()
        {
            var profile = new TransportRuleset { WalkTicksPerBay = 60 };
            profile = profile with { Placement = profile.Placement.Select(rule => rule.Family == TransportFamily.Stair
                ? rule with { WidthBays = 2, HorizontalClearanceBays = 1 } : rule).ToArray() };
            foreach (int width in new[] { 137, ConstructionWorld.Width + 16 })
            {
                var world = new ConstructionWorld(catalog, 250_000_000, 7, width);
                Good(world.BuildFloorSpan(1, width - 6, width));
                var t = new TransportSystem(world, profile);
                Check(!t.ValidateStair(0, width - 2).Success && t.ValidateStair(0, width - 3).Success,
                    "The final landing clearance ignored the configured width.");
                Check(!t.ValidateBank(new(1, width - 4, 0, 1, [0, 1], AdditionalShafts: [new(2, width)])).Success,
                    "A secondary shaft was placed beyond the site.");
                Good(t.RequestJourney(1, 0, 0, 0, width - 1));
                Advance(t, 125);
                var saved = t.CaptureSnapshot();
                Check(saved.Journeys.Single().LegDuration > 3600, "The test did not cover a long walk.");
                var resumed = TransportSystem.RestoreSnapshot(world, saved, profile);
                Advance(t, 300); Advance(resumed, 300);
                Check(JsonSerializer.Serialize(t.CaptureSnapshot()) == JsonSerializer.Serialize(resumed.CaptureSnapshot()),
                    "A long walk changed progress after loading.");
            }
        }

        void BridgeGap()
        {
            var world = World();
            Good(world.BuildFloorSpan(1, 0, 5)); Good(world.BuildFloorSpan(1, 9, 15));
            var system = new TransportSystem(world);
            foreach (var service in new[] { false, true })
            {
                Good(system.RequestJourney(service ? 2 : 1, 1, 2, 1, 12, service));
                Check(!system.CanReach(1, 2, 1, 12, service), "A route walked across an empty bay.");
            }
            Check(!system.RequestJourney(3, 1, 7, 1, 10).Success, "An unsupported endpoint was accepted.");
            var paused = JsonSerializer.Serialize(system.CaptureSnapshot());
            Check(world.QuoteFloorSpan(1, 3, 11).Check.Success && !system.CanReach(1, 2, 1, 12), "Preview connected two wings.");
            Good(world.BuildFloorSpan(1, 3, 11));
            foreach (var service in new[] { false, true })
                Check(system.CanReach(1, 2, 1, 12, service), "An old disconnected route survived construction.");
            Check(JsonSerializer.Serialize(system.CaptureSnapshot()) == paused, "Inspection advanced an existing journey.");
            var prior = system.TopologyVersion;
            Advance(system, 20);
            Check(system.TopologyVersion == prior + 1 && system.Journeys.All(j => j.State == JourneyState.Arrived && j.X == 12),
                "The connected corridor failed to recover the original journeys on the next ticks.");
            Good(world.BuildFloorSpan(1, 3, 11)); Advance(system, 1);
            Check(system.TopologyVersion == prior + 1, "A zero-cost repeat invalidated transport.");
        }

        void SeparateHalls()
        {
            var world = World();
            Good(world.BuildFloorSpan(1, 0, 6)); Good(world.BuildFloorSpan(1, 10, 17));
            var t = new TransportSystem(world);
            Good(t.InstallBank(new(1, 1, 0, 1, [0, 1], Capacity: 1, AdditionalShafts: [new(2, 12)])));
            Good(t.SetCarOutOfService(1, 2, true));
            Check(t.DiagnoseRoute(0, 1, 1, 12).Status == RouteStatus.TemporarilyUnavailable,
                "The west car claimed a passenger whose destination is in the unsupported east corridor.");
            Check(t.DiagnoseRoute(0, 1, 1, 12, true).Status == RouteStatus.AccessDenied, "Duty access was granted to a public bank.");
            Good(t.SetCarOutOfService(1, 2, false));
            Good(t.RequestJourney(1, 1, 1, 1, 12));
            var route = t.JourneyFor(1)!.RemainingRoute!;
            Check(route.Count(l => l.Kind == RouteKind.Elevator) == 2 &&
                route.Any(l => l.Kind == RouteKind.Walk && l.FromFloor == 0 && l.FromX == 1 && l.ToX == 12),
                "Transfer should descend west, cross G, then ascend east.");
            for (int tick = 0; tick < 200 && t.JourneyFor(1)!.State != JourneyState.Arrived; tick++)
            {
                Advance(t, 1);
                var journey = t.JourneyFor(1)!;
                Check(journey.State != JourneyState.Riding || journey.CarId == (journey.Floor == 1 ? 1 : 2),
                    "Dispatch assigned a shaft across the wrong landing gap.");
                if (journey.State == JourneyState.Riding) t = TransportSystem.RestoreSnapshot(world, t.CaptureSnapshot());
            }
            Check(t.JourneyFor(1) is { State: JourneyState.Arrived, Floor: 1, X: 12 }, "The passenger did not finish in the other wing.");
            Good(t.BuildStair(0, 3)); Good(t.BuildStair(0, 14));
            Check(t.DiagnoseRoute(1, 1, 1, 12, true).Route.Count(l => l.Kind == RouteKind.Stair) == 2,
                "Permitted duty traffic did not find the ground-level detour.");
        }

        void Placement()
        {
            foreach (var family in Enum.GetValues<TransportFamily>())
            foreach (var roomFirst in new[] { false, true })
            {
                var world = World(); Good(world.BuildFloorSpan(1, 4, 7));
                var rules = new TransportRuleset();
                rules = rules with { Placement = rules.Placement.Select(p => p.Family == family
                    ? p with { WidthBays = 2, HorizontalClearanceBays = 1 } : p).ToArray() };
                var t = new TransportSystem(world, rules);
                CommandResult Install() => family switch
                {
                    TransportFamily.Stair => t.BuildStair(0, 5, 930),
                    TransportFamily.Escalator => t.BuildEscalator(0, 5, 1, 930),
                    _ => t.InstallBank(new(1, 5, 0, 1, [0, 1], ServiceOnly: family == TransportFamily.ServiceElevator), 930)
                };
                if (roomFirst) Good(world.BuildRoom("hotel-room", 4, 1));
                var initial = world.CashMinor;
                Check(!Install().Success && world.CashMinor == initial, "Incomplete landing clearance charged or installed transport.");
                Good(world.BuildFloorSpan(1, 5, 8)); Good(Install());
                if (!roomFirst) Good(world.BuildRoom("hotel-room", 4, 1));
                Check(world.Rooms.Single().X == 4 && t.Occupies(6, 1), "Room and transport no longer coexist.");
                if (family is TransportFamily.PublicElevator or TransportFamily.ServiceElevator)
                {
                    Good(world.BuildFloorSpan(2, 4, 7));
                    Check(!t.ValidateResizeBank(1, 0, 2, 25).Success && !t.AddCar(1, 2, 12, 100).Success,
                        "A new shaft or extension bypassed landing coverage.");
                    Good(world.BuildFloorSpan(2, 7, 8)); Good(t.ResizeBank(1, 0, 2, 25));
                }
            }
        }

        void InvalidWalk()
        {
            var world = World(); Good(world.BuildFloorSpan(1, 0, 4)); Good(world.BuildFloorSpan(1, 10, 14));
            var t = new TransportSystem(world); Good(t.RequestJourney(1, 1, 0, 1, 3));
            var state = t.CaptureSnapshot();
            var walker = state.Journeys.Single();
            foreach (var version in new[] { walker.RouteVersion, -1 })
            {
                var forged = walker with { DestinationX = 12, Route = [walker.Route[0] with { ToX = 12 }], RouteVersion = version };
                Reject(world, state with { Journeys = [forged] }, "walk over the gap");
            }
            Good(t.InstallBank(new(1, 1, 0, 1, [0, 1], AdditionalShafts: [new(2, 12)])));
            Good(t.SetCarOutOfService(1, 2, true));
            Good(t.RequestJourney(2, 1, 10, 1, 12));
            var snapshot = t.CaptureSnapshot();
            var east = snapshot.Journeys.Single(j => j.PersonId == 2);
            var badTransfer = east with { DestinationFloor = 0, Route = [.. east.Route, new(RouteKind.Elevator, 1, 12, 0, 12, 1)] };
            Reject(world, snapshot with { Journeys = [badTransfer] }, "future elevator leg reachable only from the wrong wing");
        }

        void LiveDistrict()
        {
            var json = JsonNode.Parse(File.ReadAllText("Data/simulation.rules.json"))!;
            json["management"]!["serviceCleanThreshold"] = 100;
            json["management"]!["serviceRepairThreshold"] = 100;
            var rules = SimulationRules.Load(json.ToJsonString(), catalog);
            var locations = LocationCatalog.Load(File.ReadAllText("Data/locations.json"));
            var game = new GameSession(catalog, rules, locations, sandbox: true);
            Good(game.World.BuildFloorSpan(1, 0, 8)); Good(game.World.BuildFloorSpan(1, 22, 28));
            Good(game.BuildRoom("lobby", 0, 0)); Good(game.BuildRoom("service-room", 8, 0));
            var office = game.BuildRoom("office", 0, 1); Good(office);
            Good(game.Transport.InstallBank(new(1, 1, 0, 1, [0, 1], Capacity: 1, TravelTicksPerFloor: 32)));
            Good(game.Transport.InstallBank(new(2, 6, 0, 1, [0, 1], ServiceOnly: true)));
            bool Busy() => game.Transport.Metrics.Waiting > 0 && game.Transport.Metrics.Riding > 0 &&
                game.ServiceTasks.Any(t => t.WorkerPersonId.HasValue && t.Status is ServiceTaskStatus.Assigned or ServiceTaskStatus.Traveling or ServiceTaskStatus.InProgress);
            for (int tick = 0; tick < 1200 && !Busy(); tick++) game.Step();
            Check(Busy() && game.TenantFor(office.EntityId!.Value) != null, "Fixture never had concurrent leases, queued/riding passengers and active service.");
            var before = game.CaptureSnapshot();
            Good(game.World.BuildFloorSpan(1, 0, 19));
            var after = game.CaptureSnapshot();
            static string Live(SessionSnapshot s) => JsonSerializer.Serialize(new { s.Operations, s.People, s.Transport, s.Management });
            Check(Live(before) == Live(after), "Extending a populated floor changed contracts, people, rooms, assignments or installations.");
            Check(!game.Transport.CanReach(1, 6, 1, 24), "The extension silently bridged the far section.");
            var restored = GameSession.Deserialize(catalog, rules, locations, game.Serialize());
            Check(restored.World.FloorMask(1) == game.World.FloorMask(1) && !restored.Transport.CanReach(1, 6, 1, 24), "Load lost the gap.");
            restored.Advance(300); game.Advance(300);
            Check(restored.Serialize() == game.Serialize(), "Occupied extension did not continue identically.");
        }

        void LocalService()
        {
            var rules = SimulationRules.Load(File.ReadAllText("Data/simulation.rules.json"), catalog);
            var game = new GameSession(catalog, rules, LocationCatalog.Load(File.ReadAllText("Data/locations.json")));
            Good(game.World.BuildFloorSpan(1, 0, 7)); Good(game.World.BuildFloorSpan(1, 8, 18));
            Good(game.BuildRoom("lobby", 0, 0)); Good(game.Transport.BuildStair(0, 1)); Good(game.Transport.BuildStair(0, 15));
            var cafe = game.BuildRoom("cafe", 2, 1); Good(cafe);
            Good(game.BuildRoom("public-restroom", 8, 1));
            var office = game.BuildRoom("office", 10, 1); Good(office);
            game.Advance(300);
            Check(game.Transport.CanReach(1, 2, 1, 8) && !game.HasRestroomService(cafe.EntityId!.Value)
                && game.DemandFor(office.EntityId!.Value).Neighborhood.Amenity.Points == 0,
                "An indirect route via G supplied a same-floor local amenity across empty air.");
            Good(game.World.BuildFloorSpan(1, 7, 8));
            Check(game.HasRestroomService(cafe.EntityId!.Value) && game.DemandFor(office.EntityId!.Value).Neighborhood.Amenity.Points > 0,
                "Local amenities did not open after the missing bay was built.");
        }
    }

    private static void Good(CommandResult result) => Check(result.Success, result.Message);
    private static void Reject(ConstructionWorld world, TransportSnapshot state, string description)
    {
        try { TransportSystem.RestoreSnapshot(world, state); }
        catch (ArgumentException) { return; }
        throw new InvalidOperationException("Restored an invalid " + description + ".");
    }
    private static void Check(bool success, string message) { if (!success) throw new InvalidOperationException(message); }
    private static void Advance(TransportSystem t, int ticks) { for (var i = 0; i < ticks; i++) t.Step(t.CurrentTick + 1); }
}
