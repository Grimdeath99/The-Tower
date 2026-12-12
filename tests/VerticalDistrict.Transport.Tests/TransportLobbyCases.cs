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
        cases.Add(("Lobby voids reject enabled stops, disabled doors, adjacent-floor transport and unsupported shaft ends", FalseLandings));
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
                    Check(transport.CanReach(1, 6, 1, 17) && !transport.CanReach(1, 17, 1, 6),
                        "A real directional detour via G was ignored or the reverse path crossed the void.");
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
                    Check(!transport.BuildStair(level - 1, 9, 123).Success && !transport.BuildEscalator(level - 1, 13, 1, 123).Success,
                        "A stair or escalator used an imaginary floor.");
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
