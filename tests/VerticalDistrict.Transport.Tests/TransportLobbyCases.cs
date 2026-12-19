using System.Text.Json;
using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class TransportLobbyCases
{
    public static void Register(List<(string, Action)> cases, ContentCatalog catalog)
    {
        cases.Add(("Lobby circulation uses G and paid floors only, even when upper wings have the same floor labels", Circulation));
        cases.Add(("Lobby shafts carry public and service passengers between genuine landings, including after reload", Rides));
        cases.Add(("Lobby voids reject elevator landings, overhanging flights and unsupported shaft ends", FalseLandings));
        cases.Add(("Stacked lobby stairs cross two or three storeys in either build order and resume mid-flight", LobbyFlights));
        cases.Add(("A full lobby stair run costs one charge, restores all flights and leaves repairs available", FullRun));
        cases.Add(("A changed height, upper obstruction or unaffordable lobby stair run commits nothing", () => BlockedRun(0)));
        cases.Add(("One-click lobby escalators carry both directions for one price and allow individual repairs", LobbyEscalators));
        cases.Add(("Incomplete roofs, upper obstructions and over-budget lobby escalators cannot trigger a partial charge", () =>
        {
            BlockedRun(1);
            BlockedRun(-1);
        }));
        cases.Add(("Lobby stair landings connect only adjacent corridors and protect people walking across them", GalleryAccess));
        cases.Add(("Lobby shaft resizing and stop editing skip open stories in both directions", Resize));
        cases.Add(("Lobby extensions honor per-family exclusions and preserve legal transport in both orders", Coexistence));

        ConstructionWorld Site(int height)
        {
            var world = new ConstructionWorld(catalog);
            Good(world.BuildLobby(0, 7, 17, height));
            Good(world.BuildFloorSpan(height, 7, 17));
            return world;
        }

        void Circulation()
        {
            foreach (int height in new[] { 1, 2, 3 })
            {
                var world = Site(height);
                var transport = new TransportSystem(world);
                Good(transport.RequestJourney(1, 0, 6, 0, 18));
                Check(transport.JourneyFor(1)!.State == JourneyState.Walking, "The ground crossing didn't require walking.");
                for (int tick = 1; tick <= 100; tick++) transport.Step(tick);
                Check(transport.JourneyFor(1)!.State == JourneyState.Arrived, "The lobby blocked public circulation.");
                for (int level = 1; level < height; level++)
                {
                    Good(world.BuildFloorSpan(level, 1, 7));
                    Good(world.BuildFloorSpan(level, 17, 24));
                    Check(!transport.CanReach(level, 6, level, 17), "Disconnected wings crossed the lobby in mid-air.");
                    Check(!transport.RequestJourney(2, level, 6, level, 9).Success, "An interior void became a journey endpoint.");
                }
                Check(transport.CanReach(height, 7, height, 16), "The paid top slab is unreachable.");
                Check(!transport.CanReach(0, 7, height, 7), "The lobby created a vertical route by itself.");
                if (height > 1)
                {
                    Good(transport.BuildStair(0, 3));
                    Good(transport.BuildEscalator(0, 20, 1));
                    Check(transport.CanReach(1, 6, 1, 17) && transport.CanReach(1, 17, 1, 6),
                        "The route via G did not connect both wings in both directions.");
                }
            }
        }

        void Rides()
        {
            foreach (int height in new[] { 1, 2, 3 })
            foreach (var type in new[] { "local", "express", "service" })
            {
                var world = Site(height);
                bool service = type == "service";
                var transport = new TransportSystem(world);
                Good(transport.InstallBank(new(1, 10, 0, height, [0, height], TravelTicksPerFloor: 6,
                    ServiceOnly: service, TypeId: type)));
                var bank = transport.Banks.Single().Definition;
                Check(bank.Landings!.SequenceEqual([0, height]), "A sealed shaft created a landing opportunity.");
                Check(transport.CanReach(0, 9, height, 14) == !service, "Access policy lost crossing a lobby.");
                Good(transport.RequestJourney(1, 0, 9, height, 14, service));
                int tick = 0;
                while (tick < 100 && transport.Cars.Single().DrawFloor <= 0) transport.Step(++tick);
                Check(transport.JourneyFor(1)!.State == JourneyState.Riding && transport.Cars.Single().DrawFloor > 0,
                    "No mid-trip rider was available for the restore check.");
                var copy = TransportSystem.RestoreSnapshot(world, transport.CaptureSnapshot());
                for (int i = 0; i < 80; i++)
                {
                    transport.Step(++tick);
                    copy.Step(tick);
                    var car = transport.Cars.Single();
                    Check(car.State == CarState.Traveling || car.Floor == 0 || car.Floor == height,
                        "Car stopped inside the lobby.");
                }
                Check(transport.JourneyFor(1)!.State == JourneyState.Arrived
                    && JsonSerializer.Serialize(transport.CaptureSnapshot()) == JsonSerializer.Serialize(copy.CaptureSnapshot()),
                    "Travel or saved dispatch changed across a sealed shaft.");
            }
        }

        void FalseLandings()
        {
            foreach (int height in new[] { 2, 3 })
            {
                var world = Site(height);
                var transport = new TransportSystem(world);
                long cash = world.CashMinor;
                var before = JsonSerializer.Serialize(transport.CaptureSnapshot());
                var bank = new BankDefinition(1, 10, 0, height, [0, height]);
                for (int level = 1; level < height; level++)
                {
                    Check(!transport.InstallBank(bank with { Stops = [0, level, height] }, 123).Success, "Enabled a stop inside the void.");
                    Check(!transport.InstallBank(bank with { Landings = [0, level, height] }, 123).Success, "Installed a disabled landing on air.");
                    Check(!transport.BuildStair(level - 1, 16, 123).Success && !transport.BuildEscalator(level - 1, 15, 1, 123).Success,
                        "A flight extended into an unsupported gap beyond the lobby.");
                }
                Check(!transport.InstallBank(bank with { X = 18 }, 123).Success, "A gap outside the lobby was treated as a supported shaft.");
                Check(!transport.InstallBank(bank with { MaxFloor = height + 1, Landings = [0, height] }, 123).Success,
                    "Shaft upper end could float without a paid slab.");
                Check(before == JsonSerializer.Serialize(transport.CaptureSnapshot()) && cash == world.CashMinor,
                    "An invalid placement changed installations or money.");
                Good(world.BuildFloorSpan(height + 1, 7, 17));
                Check(!transport.InstallBank(bank with { MinFloor = 1, MaxFloor = height + 1, Stops = [height, height + 1] }).Success,
                    "Shaft lower end could terminate inside the lobby.");
                Good(transport.InstallBank(bank));
                Check(!transport.ConfigureBank(bank with { Landings = [0, 1, height], Stops = [0, 1, height] }).Success,
                    "Bank configuration allowed a forbidden stop and landing.");
            }
            // The shaft itself stands on a supported wing. Only its landing clearance
            // reaches one bay into the open hall, so intermediate doors still cannot open.
            var wing = Site(3);
            for (int level = 1; level <= 3; level++) Good(wing.BuildFloorSpan(level, 17, 25));
            var profile = new TransportRuleset();
            profile = profile with { Placement = profile.Placement.Select(p => p with { HorizontalClearanceBays = 1 }).ToArray() };
            var edge = new TransportSystem(wing, profile);
            var beside = new BankDefinition(1, 17, 0, 3, [0, 3]);
            Check(!edge.InstallBank(beside with { Landings = [0, 1, 3] }).Success,
                "A disabled landing used the lobby void for its required horizontal clearance.");
            Good(edge.InstallBank(beside));
            Check(edge.Banks.Single().Definition.Landings!.SequenceEqual([0, 3]),
                "A bank beside the hall exposed a door with incomplete clearance.");
            var coordinated = new TransportSystem(wing);
            Good(coordinated.InstallBank(new(1, 18, 0, 3, [0, 1, 3])));
            Check(!coordinated.AddCar(1, 2, 10, 100).Success, "An added shaft bypassed the bank's shared landing requirements.");
        }

        void LobbyFlights()
        {
            foreach (int height in new[] { 2, 3 })
            foreach (bool topFirst in new[] { false, true })
            {
                var world = Site(height);
                var transport = new TransportSystem(world);
                long cash = world.CashMinor;
                for (int i = 0; i < height; i++)
                {
                    int floor = topFirst ? height - 1 - i : i;
                    Good(transport.ValidateStair(floor, 10, 123));
                    Good(transport.BuildStair(floor, 10, 123));
                }
                Check(world.CashMinor == cash - height * 123 && !world.HasFloor(1, 10),
                    "Stacking flights bought extra floor space or changed the per-flight charge.");
                Check(transport.CanReach(0, 7, height, 16) && transport.CanReach(height, 16, 0, 7)
                    && !transport.CanTravelStepFree(0, 7, height, 16),
                    "The upper slab needs a bidirectional route via stairs only.");
                Check(!transport.CanReach(0, 10, 1, 9) && !transport.CanReach(0, 10, 1, 13),
                    "A landing created a walking surface outside its three bays.");
                Good(transport.RequestJourney(1, 0, 10, height, 10));
                for (int i = 0; i <= transport.Ruleset.StairTravelTicks; i++) transport.Step(transport.CurrentTick + 1);
                Check(transport.JourneyFor(1)!.DrawFloor is > 1 and < 2, "Person did not climb the second flight.");
                var copy = TransportSystem.RestoreSnapshot(world, transport.CaptureSnapshot());
                for (int i = 0; i < 50; i++)
                {
                    transport.Step(transport.CurrentTick + 1);
                    copy.Step(copy.CurrentTick + 1);
                }
                Check(transport.JourneyFor(1)!.State == JourneyState.Arrived &&
                    JsonSerializer.Serialize(transport.CaptureSnapshot()) == JsonSerializer.Serialize(copy.CaptureSnapshot()),
                    "The mid-flight save lost a stair or its passenger.");
                Good(transport.RemoveStair(0, 10));
                Check(!transport.CanReach(0, 10, height, 10) && transport.CanReach(1, 10, height, 10),
                    "Removing the ground flight also removed an upper flight's shared landing.");
            }
        }

        void FullRun()
        {
            foreach (int height in new[] { 2, 3 })
            {
                var world = Site(height);
                var transport = new TransportSystem(world);
                long cash = world.CashMinor;
                int entries = world.Ledger.Count, version = transport.TopologyVersion;
                Check(transport.StairRunHeight(0, 10) == height && transport.StairRunHeight(0, 14) == height &&
                    transport.StairRunHeight(0, 15) == 1 && transport.StairRunHeight(1, 10) == 1,
                    "The run preview ignored the lobby boundary or selected an upper floor.");
                var quote = transport.ValidateStairRun(0, 10, height, 123);
                Good(quote);
                Check(quote.CostMinor == 123 * height && world.CashMinor == cash && transport.Stairs.Count == 0,
                    "The lobby stair preview charged money, placed stairs or quoted only one flight.");
                var built = transport.BuildStairRun(0, 10, height, 123);
                Good(built);
                Check(built.CostMinor == quote.CostMinor && world.CashMinor == cash - built.CostMinor &&
                    world.Ledger.Count == entries + 1 && world.Ledger[^1].AmountMinor == -built.CostMinor &&
                    transport.TopologyVersion == version + 1 && transport.Stairs.Count == height,
                    "The run was split over multiple edits or paid for incorrectly.");
                Good(transport.RequestJourney(1, 0, 10, height, 10));
                for (int i = 0; i <= transport.Ruleset.StairTravelTicks; i++) transport.Step(transport.CurrentTick + 1);
                var loaded = ConstructionWorld.FromSnapshot(catalog, world.CaptureSnapshot());
                var restored = TransportSystem.RestoreSnapshot(loaded, transport.CaptureSnapshot());
                Check(loaded.CashMinor == world.CashMinor && loaded.Ledger.SequenceEqual(world.Ledger)
                    && restored.Stairs.SequenceEqual(transport.Stairs) && restored.CanReach(height, 10, 0, 10),
                    "Reload lost a stair, charge or return route.");
                for (int i = 0; i < 50; i++) restored.Step(restored.CurrentTick + 1);
                Check(restored.JourneyFor(1)!.State == JourneyState.Arrived, "The restored rider never reached the roof.");
                Good(restored.RemoveStair(0, 10));
                Check(restored.StairRunHeight(0, 10) == 1 && !restored.BuildStairRun(0, 10, height, 123).Success,
                    "Repair preview tried to repurchase existing upper stairs.");
                Good(restored.BuildStairRun(0, 10, 1, 123));
                Check(loaded.CashMinor == world.CashMinor - 123 && restored.CanReach(0, 10, height, 10),
                    "The missing ground flight could not be repaired for one flight's price.");
            }
        }

        void LobbyEscalators()
        {
            foreach (int height in new[] { 2, 3 })
            foreach (int direction in new[] { 1, -1 })
            {
                var world = Site(height);
                var transport = new TransportSystem(world);
                int from = direction > 0 ? 0 : height, to = height - from;
                long cash = world.CashMinor;
                int entries = world.Ledger.Count;
                Check(transport.StairRunHeight(0, 14, direction) == height && transport.StairRunHeight(0, 15, direction) == 1,
                    "Full-height escalators must fit all three bays inside the same hall.");
                var quote = transport.ValidateStairRun(0, 10, height, 215, direction);
                Good(quote);
                Check(quote.CostMinor == height * 215 && world.CashMinor == cash && transport.Stairs.Count == 0,
                    "Preview committed a flight or mispriced the escalator.");
                var built = transport.BuildStairRun(0, 10, height, 215, direction);
                Good(built);
                Check(built.CostMinor == quote.CostMinor && world.CashMinor == cash - built.CostMinor &&
                    world.Ledger.Count == entries + 1 && transport.Stairs.Count == height &&
                    transport.Stairs.All(s => s.Direction == direction && s.X == 10 && transport.ConnectionWidth(s) == 3),
                    "The escalator must be one transaction with aligned flights in the selected direction.");
                Check(transport.CanReach(from, 7, to, 16) && transport.CanReach(to, 16, from, 7) &&
                    !transport.CanReach(from, 7, to, 16, TransportActivity.MaintenanceDuty) &&
                    transport.CanReach(from, 7, 1, 12) && !transport.CanReach(from, 7, 1, 13) && !world.HasFloor(1, 12),
                    "The escalator lost a lane, bypassed permissions, created a slab or opened the surrounding void.");
                Good(transport.RequestJourney(1, from, 10, to, 10));
                Good(transport.RequestJourney(2, to, 10, from, 10));
                for (int tick = 1; tick <= transport.Ruleset.EscalatorTravelTicks + 1; tick++) transport.Step(tick);
                Check(!transport.ValidateRemoveStair(1, 10).Success, "An occupied escalator could be removed.");
                var copy = TransportSystem.RestoreSnapshot(world, transport.CaptureSnapshot());
                for (int i = 0; i < 50; i++) copy.Step(copy.CurrentTick + 1);
                Check(copy.JourneyFor(1) is { State: JourneyState.Arrived } first && first.Floor == to &&
                    copy.JourneyFor(2) is { State: JourneyState.Arrived } second && second.Floor == from,
                    "Opposing passengers failed to complete their journeys after reload.");
                Good(copy.RemoveStair(0, 10));
                Check(copy.StairRunHeight(0, 10, direction) == 1 && !copy.CanReach(from, 10, to, 10) &&
                    !copy.CanReach(to, 10, from, 10),
                    "A broken run remained active or offered a duplicate installation.");
                Good(copy.BuildStairRun(0, 10, 1, 215, direction));
                Check(world.CashMinor == cash - (height + 1) * 215 && copy.CanReach(from, 10, to, 10),
                    "Replacing one flight charged for a full run or failed to repair access.");
                Check(copy.CanReach(to, 10, from, 10) && copy.Stairs.Count == height &&
                    !copy.ValidateEscalator(0, 10, -direction).Success, "A repair lost the return lane or allowed a second purchase.");
            }
        }

        void BlockedRun(int direction)
        {
            var world = new ConstructionWorld(catalog);
            Good(world.BuildLobby(0, 7, 17, 3));
            Good(world.BuildFloorSpan(3, 10, 12));
            var transport = new TransportSystem(world);
            Check(transport.StairRunHeight(0, 10, direction) == 1, "A partial roof enabled a full run.");
            Good(transport.ValidateStairRun(0, 10, 1, 123, direction));
            Good(world.BuildFloorSpan(3, 12, 17));
            Check(transport.StairRunHeight(0, 10, direction) == 3, "Completing the roof did not update the preview.");
            void Reject(int height, long unitCost)
            {
                var before = JsonSerializer.Serialize(transport.CaptureSnapshot());
                long cash = world.CashMinor;
                int entries = world.Ledger.Count;
                var quote = transport.ValidateStairRun(0, 10, height, unitCost, direction);
                var result = transport.BuildStairRun(0, 10, height, unitCost, direction);
                Check(!quote.Success && quote == result && cash == world.CashMinor && entries == world.Ledger.Count &&
                    before == JsonSerializer.Serialize(transport.CaptureSnapshot()), "A rejected run committed a partial edit.");
            }
            Reject(1, 123);
            Reject(2, 123);
            Reject(3, world.CashMinor / 3 + 1);
            Reject(3, long.MaxValue);
            Reject(3, -1);
            Good(transport.BuildStair(2, 12));
            Good(transport.ValidateVerticalConnection(new(0, 10, direction)));
            Reject(3, 123);
        }

        void GalleryAccess()
        {
            var world = Site(3);
            Good(world.BuildFloorSpan(1, 1, 7));
            Good(world.BuildFloorSpan(1, 17, 24));
            var transport = new TransportSystem(world);
            Good(transport.BuildStair(0, 14));
            Check(transport.CanReach(0, 14, 1, 21) && transport.CanReach(1, 21, 0, 14)
                && !transport.CanReach(0, 14, 1, 6), "Landing access crossed the rest of the open lobby.");
            Good(transport.RequestJourney(1, 0, 14, 1, 21));
            for (int i = 0; i <= transport.Ruleset.StairTravelTicks; i++) transport.Step(transport.CurrentTick + 1);
            Check(transport.JourneyFor(1) is { State: JourneyState.Walking, Floor: 1, X: > 14 and < 17 }
                && !transport.ValidateRemoveStair(0, 14).Success && !transport.RemoveStair(0, 14).Success,
                "The occupied landing disappeared during a crossing.");
            var copy = TransportSystem.RestoreSnapshot(world, transport.CaptureSnapshot());
            for (int i = 0; i < 20; i++) copy.Step(copy.CurrentTick + 1);
            Check(copy.JourneyFor(1)!.State == JourneyState.Arrived, "The walker did not reach the paid corridor after reload.");
            Good(copy.RemoveStair(0, 14));
            Check(!copy.CanReach(0, 14, 1, 21) && !copy.CanReach(1, 14, 1, 21),
                "Removing the stair left a floating landing or stale access route.");
        }

        void Resize()
        {
            foreach (bool extendUp in new[] { false, true })
            {
                var world = Site(3);
                Good(world.BuildFloor(-1));
                Good(world.BuildFloorSpan(4, 7, 17));
                var transport = new TransportSystem(world);
                Good(transport.InstallBank(extendUp ? new(1, 10, -1, 0, [-1, 0]) : new(1, 10, 3, 4, [3, 4])));
                var draft = transport.GetResizeDefinition(1, -1, 4)!;
                Check(draft.Landings!.SequenceEqual([-1, 0, 3, 4]), "Resize preview included a void floor.");
                Check(!transport.ResizeBank(1, extendUp ? -1 : 1, extendUp ? 2 : 4, 100).Success, "Shaft ended inside the lobby.");
                var extended = transport.ResizeBank(1, -1, 4, 100);
                Good(extended);
                Check(extended.CostMinor == 400 && transport.Banks.Single().Definition.Landings!.SequenceEqual(draft.Landings!),
                    "Resize lost sealed shaft length or changed its landing geometry.");
                Good(transport.ConfigureBank(draft with { Stops = [0, 3] }));
                Check(transport.CanReach(0, 7, 3, 16) && !transport.CanReach(0, 7, 1, 10),
                    "New stops did not match the two supported rows.");
            }
        }

        void Coexistence()
        {
            foreach (bool allowed in new[] { false, true })
            foreach (bool transportFirst in new[] { false, true })
            {
                var profile = new TransportRuleset();
                profile = profile with { Placement = profile.Placement.Select(p => p with { AllowsRooms = allowed }).ToArray() };
                var json = JsonNode.Parse(File.ReadAllText("Data/simulation.rules.json"))!;
                json["transport"] = JsonSerializer.SerializeToNode(profile, SimulationRules.JsonOptions);
                var game = new GameSession(catalog, SimulationRules.Load(json.ToJsonString(), catalog),
                    LocationCatalog.Load(File.ReadAllText("Data/locations.json")), sandbox: true);
                Good(game.World.BuildFloor(-1));
                var lobby = game.BuildLobby(0, 7, 9, 3);
                Good(lobby);
                CommandResult Widen() => game.BuildLobby(0, 8, 17, 3);
                CommandResult Install() => game.Transport.InstallBank(new(1, 13, -1, 0, [-1, 0]), 100);
                Good(transportFirst ? Install() : Widen());
                var before = game.Serialize();
                var result = transportFirst ? Widen() : Install();
                Check(result.Success == allowed, "Lobby extension bypassed room/shaft compatibility in one construction order.");
                if (allowed)
                {
                    Check(game.Transport.CanReach(-1, 13, 0, 10) && game.World.Rooms.Single().Id == lobby.EntityId,
                        "A legal lobby extension lost the basement route or entrance identity.");
                    Good(game.DemolishRoom(lobby.EntityId!.Value));
                    Check(game.Transport.Banks.Count == 1, "Removing a lobby also removed a compatible ground-level lift.");
                }
                else Check(game.Serialize() == before, "A blocked extension or shaft changed the live session.");
            }
        }
    }

    private static void Good(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool success, string message) { if (!success) throw new InvalidOperationException(message); }
}
