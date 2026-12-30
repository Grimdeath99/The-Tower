using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class HighCapacityPlacementCases
{
    public static void Register(List<(string, Action)> cases, ContentCatalog catalog)
    {
        var local = HighCapacityLift.Large;
        var express = HighCapacityLift.ExpressLarge;
        ConstructionWorld Site(int top, int rank = 7)
        {
            var world = new ConstructionWorld(catalog, 2_500_000_000, rank);
            for (int floor = 1; floor <= top; floor++) Good(world.BuildFloorSpan(floor, 0, 40));
            return world;
        }

        cases.Add(("Seats per car are fixed for all six models and older installations", () =>
        {
            foreach (var (type, seats) in new[] { ("local", 12), ("deluxe", 16), ("express", 20), ("freight", 10),
                (local.Id, 24), (express.Id, 32), ("service", 8), ("local", 6) })
            {
                var world = Site(6);
                var t = new TransportSystem(world);
                var definition = HighCapacityLift.Find(type)?.Definition(1, 2, 0, 5, 1, []) ??
                    new BankDefinition(1, 2, 0, 5, [0, 5], seats, ServiceOnly: type is "service" or "freight", TypeId: type);
                Good(t.InstallBank(definition));
                t = TransportSystem.RestoreSnapshot(world, t.CaptureSnapshot());
                var installed = t.Banks.Single().Definition;
                var before = JsonSerializer.Serialize(t.CaptureSnapshot());
                foreach (int count in new[] { seats - 1, seats + 1 })
                {
                    var edit = installed with { Capacity = count };
                    var preview = t.PreviewBankConfiguration(edit);
                    Check(!preview.Success && preview == t.ConfigureBank(edit) &&
                        JsonSerializer.Serialize(t.CaptureSnapshot()) == before, $"Changed {type} seats from {seats} to {count}.");
                }
                Good(t.ConfigureBank(installed with { Stops = [0, 2, 5] }));
                Check(t.Cars.Single().Capacity == seats, $"Editing stops changed the seat count on {type}.");
            }
        }));

        cases.Add(("Large lifts: inclusive F25 prices, four real lanes and automatic rooftop machinery", () =>
        {
            var world = Site(25, 3);
            var t = new TransportSystem(world);
            var a = local.Definition(1, 0, 0, 25, 1, []);
            var b = express.Definition(2, 8, 0, 25, 4, [10, 20]);
            int ledger = world.Ledger.Count;
            long cash = world.CashMinor;
            var all = t.ValidateInstallBank(a);
            var fast = t.ValidateInstallBank(b);
            Check(local.Width == 2 && t.LaneWidth(a) == 2, "Each all-stop lane needs two bays.");
            Check(express.Width == 3 && t.LaneWidth(b) == 3, "Each express lane needs three bays.");
            Good(all);
            Good(fast);
            Check(all.CostMinor == 11_840_000 && fast.CostMinor == 4 * 18_640_000, "Incorrect G–25 total.");
            Check(!t.InstallBank(b, 1).Success && world.Ledger.Count == ledger && world.CashMinor == cash
                && t.Cars.Count == 0, "A stale price or a preview committed construction.");
            Good(t.InstallBank(a));
            Good(t.InstallBank(b, fast.CostMinor));
            Check(world.CashMinor == cash - all.CostMinor - fast.CostMinor && world.Ledger.Count == ledger + 2,
                "Each complete bank must post exactly once.");
            Check(t.Occupies(1, 25) && !t.Occupies(1, 26) && !t.Occupies(2, 25), "Wrong all-stop lane width.");
            Check(t.Cars.Where(c => c.BankId == 2).Select(c => c.X).SequenceEqual(new[] { 8, 11, 14, 17 }) &&
                t.Cars.Where(c => c.BankId == 2).Sum(c => c.Capacity) == 128, "Incorrect physical lanes.");
            Check(t.Occupies(19, 25) && !t.Occupies(20, 25) && !t.Occupies(19, 26) &&
                t.BankAt(19, 25)?.Definition.Id == 2 && t.BankAt(15, 17)?.Definition.Id == 2,
                "Inspection missed a lane or bypassed floor.");
            Good(t.ValidateRoomFootprint(19, 25, 1, 1));
            Good(t.ValidateRoomFootprint(18, 4, 2, 1));
            Check(!t.BuildStair(24, 18).Success && !t.InstallBank(new(3, 10, 3, 4, [3, 4])).Success,
                "Another transport installation occupied a reserved lane.");
            Check(!t.InstallBank(new(3, 20, 1, 4, [1, 4])).Success, "Missing separation between banks.");
            Good(t.ValidateInstallBank(new(3, 21, 1, 4, [1, 4])));
            Check(!t.ConfigureBank(b with { TypeId = "local" }).Success && !t.ResizeBank(2, 0, 24, 0).Success,
                "Generic editing repriced the permanent design.");
            t = TransportSystem.RestoreSnapshot(world, t.CaptureSnapshot());
            Check(t.BankAt(19, 25)?.Definition.Id == 2 && !t.Occupies(19, 26), "Restore changed the footprint.");
            var balance = world.CashMinor;
            Good(t.RemoveBank(2));
            Good(t.ValidateRoomFootprint(8, 0, 12, 26));
            Check(world.CashMinor == balance && !t.Occupies(8, 0) && !t.Occupies(19, 25)
                && t.MachineryAt(19, 26) == null && t.MachineryAt(1, 26)?.Definition.Id == 1,
                "Removal left a reservation, drive or resale credit.");
        }));

        cases.Add(("Large lifts: four lanes use exactly eight all-stop bays or twelve express bays at the slab edge", () =>
        {
            foreach (var model in new[] { local, express })
            {
                var world = Site(5);
                var t = new TransportSystem(world);
                int first = model.Express ? 28 : 32;
                Check(!t.ValidateInstallBank(model.Definition(1, first + 1, 0, 5, 4, [])).Success,
                    "The final lane cannot extend beyond the supporting slab.");
                var d = model.Definition(1, first, 0, 5, 4, []);
                Good(t.InstallBank(d));
                Check(t.Cars.Select(c => c.X).SequenceEqual(model.Express ? new[] { 28, 31, 34, 37 } : new[] { 32, 34, 36, 38 }),
                    "The four lane origins disagree with the paid footprint.");
                for (int level = 0; level <= 5; level++)
                    Check(!t.Occupies(first - 1, level) && !t.Occupies(40, level) &&
                        Enumerable.Range(first, 40 - first).All(x => t.Occupies(x, level)),
                        $"Wrong shaft width on level {level}.");
                Check(!t.Occupies(39, 6), "Shaft reserved an extra floor.");
                Check(t.MachineryAt(first - 1, 6) == null && t.MachineryAt(40, 6) == null
                    && Enumerable.Range(first, 40 - first).All(x => t.MachineryAt(x, 6)?.Definition.Id == 1
                        && t.MachineryAt(x, 5) == null && t.BankAt(x, 6) == null),
                    "The automatic machinery must cover every lane and only the level above it.");
                Good(t.ValidateRoomFootprint(39, 5, 1, 1));
            }
        }));

        cases.Add(("Large lifts: invalid ranges, stops, lane geometry, prices and unavailable floor space are atomic", () =>
        {
            var world = Site(33);
            var t = new TransportSystem(world);
            var b = express.Definition(1, 8, 0, 25, 2, [10, 20]);
            int ledger = world.Ledger.Count;
            string snapshot = JsonSerializer.Serialize(t.CaptureSnapshot());
            Good(t.ValidateInstallBank(express.Definition(1, 28, 0, 25, 4, []))); // 12 bays to the right slab edge.
            foreach (var bad in new[]
            {
                local.Definition(1, 8, 0, 0, 1, []),
                local.Definition(1, 8, 0, 5, 1, []) with { Stops = [0, 5], Landings = [0, 5] },
                express.Definition(1, 8, 0, 25, 1, [0, 10]),
                express.Definition(1, 8, 0, 25, 1, [10, 10]),
                express.Definition(1, 8, 0, 25, 1, [10, 26]),
                express.Definition(1, 8, -1, 25, 1, []),
                express.Definition(1, 8, 0, 34, 1, []),
                express.Definition(1, 29, 0, 25, 4, []),
                express.Definition(1, world.SiteWidth - 2, 0, 25, 1, []),
                b with { Landings = [0, 10, 15, 20, 25] },
                b with { AdditionalShafts = [new(2, 8)] },
                b with { AdditionalShafts = [new(2, 11), new(3, 14), new(4, 17), new(5, 20)] },
                b with { DoorTicks = 1 }, b with { TravelTicksPerFloor = 5 }, b with { Capacity = 33 },
                b with { ServiceOnly = true }
            })
                Check(!t.ValidateInstallBank(bad).Success && !t.InstallBank(bad).Success, "Invalid high-capacity plan accepted.");
            Check(world.Ledger.Count == ledger && JsonSerializer.Serialize(t.CaptureSnapshot()) == snapshot,
                "A failed purchase altered the tower.");
            var lowRank = new TransportSystem(Site(2, 1));
            Check(!lowRank.InstallBank(local.Definition(1, 0, 0, 1, 1, [])).Success, "Rank 1 bypassed the permit.");
            var poor = new ConstructionWorld(catalog, 5_000_000, 7);
            Good(poor.BuildFloorSpan(1, 0, 2));
            Good(poor.BuildFloorSpan(2, 0, 2));
            long before = poor.CashMinor;
            var limited = new TransportSystem(poor);
            Check(!limited.InstallBank(local.Definition(1, 0, 0, 1, 1, [])).Success &&
                poor.CashMinor == before && limited.Cars.Count == 0, "An unaffordable installation had side effects.");
        }));

        cases.Add(("Large lifts: B10 through F249, single-level rises and consecutive express stops", () =>
        {
            var world = Site(249);
            for (int f = -1; f >= -10; f--) Good(world.BuildFloorSpan(f, 0, 40));
            var t = new TransportSystem(world);
            Good(t.InstallBank(express.Definition(1, 12, -10, 249, 1, [-9, -8, 0, 1, 248])));
            Good(t.InstallBank(local.Definition(2, 18, -10, 249, 1, [])));
            Good(t.InstallBank(express.Definition(3, 24, -1, 0, 1, [])));
            Check(t.Occupies(14, 249) && !t.Occupies(15, 249) && t.CanReach(-10, 12, 249, 12) &&
                t.Banks.Single(b => b.Definition.Id == 2).Definition.Stops.Length == 260 &&
                !t.ValidateInstallBank(express.Definition(4, 30, -11, 0, 1, [])).Success,
                "The full tower extent and adjacent public stops should match ordinary elevators.");
            var restored = TransportSystem.RestoreSnapshot(world, t.CaptureSnapshot());
            Check(restored.CanReach(-10, 18, 249, 18), "A restored full-height bank lost its basement or top landing.");
            Check(restored.MachineryAt(14, 250)?.Definition.Id == 1 && restored.MachineryAt(19, 250)?.Definition.Id == 2,
                "A drive disappeared above the buildable cap.");
        }));

        cases.Add(("Large lifts: rooms, public lobbies and utility rooms share shafts in both orders", () =>
        {
            var rules = SimulationRules.Load(File.ReadAllText("Data/simulation.rules.json"), catalog);
            var locations = LocationCatalog.Load(File.ReadAllText("Data/locations.json"));
            foreach (var model in new[] { local, express })
            {
                var game = new GameSession(catalog, rules, locations, sandbox: true);
                Good(game.BuildLobby(0, 0, 32, 1));
                for (int f = 1; f <= 5; f++) Good(game.BuildFloorSpan(f, 0, 40));
                Good(game.BuildRoom("utility-room", 12, 3));
                Good(game.BuildRoom("office", 12, 1));
                var b = model.Definition(1, 12, 0, 5, 2, []);
                Good(game.PreviewLargeBank(b));
                Good(game.BuildLargeBank(b));
                Good(game.BuildRoom("utility-room", 12, 4));
                Good(game.BuildRoom("office", 12, 5));
                var rooms = game.World.Rooms.ToArray();
                var copy = GameSession.Deserialize(catalog, rules, locations, game.Serialize());
                Check(copy.Transport.Occupies(12, 5) && !copy.Transport.Occupies(12, 6) &&
                    copy.World.Rooms.SequenceEqual(rooms), "A restored bank changed rooms or the shaft extent.");
                Good(copy.Transport.RemoveBank(1));
                Check(copy.World.Rooms.SequenceEqual(rooms), "Removing the bank removed shared rooms.");
            }
        }));

        cases.Add(("Large lifts: a void in the last bay of any lane removes a shared landing", () =>
        {
            foreach (var model in new[] { local, express })
            {
                var world = new ConstructionWorld(catalog, 2_500_000_000, 7);
                Good(world.BuildLobby(0, 10, 18, 3));
                for (int f = 1; f <= 2; f++) Good(world.BuildFloorSpan(f, 0, 10));
                Good(world.BuildFloorSpan(3, 0, 18));
                Good(world.BuildFloorSpan(4, 0, 18));
                int x = 11 - model.Width * 2;
                var t = new TransportSystem(world);
                Check(!t.CrossesLobbyVoid(10 - model.Width, 1, TransportFamily.PublicElevator, model.Width)
                    && t.CrossesLobbyVoid(11 - model.Width, 1, TransportFamily.PublicElevator, model.Width),
                    "The hover check missed the last bay of a wide lane.");
                var draft = t.PrepareLargeBank(model.Definition(1, x, 0, 4, 2, []));
                int[] expected = model.Express ? [0, 4] : [0, 3, 4];
                Check(draft.Stops.SequenceEqual(expected) && draft.Landings!.SequenceEqual(expected),
                    "A lane acquired a landing in the upper volume.");
                if (model.Express)
                    Check(!t.ValidateInstallBank(t.PrepareLargeBank(model.Definition(1, x, 0, 4, 2, [1]))).Success,
                        "An explicit express stop was allowed inside an atrium.");
                Good(t.InstallBank(draft));
                Check(t.CanReach(0, x, 4, x) && t.BankAt(10, 1)?.Definition.Id == 1, "The shaft did not pass through the hall.");
            }
        }));

        cases.Add(("Large lifts: a through express serves a tall Sky Lobby in either construction order", () =>
        {
            foreach (bool hallFirst in new[] { true, false })
            {
                var world = Site(16);
                var t = new TransportSystem(world);
                var through = express.Definition(1, 8, 0, 15, 2, [10]);
                if (!hallFirst) Good(t.InstallBank(through));
                var hall = world.QuoteSkyLobby(10, 8, 16, 3).Structure!;
                Check(t.CanOverlaySky(hall), "The express shaft rejected the upper atrium.");
                Good(world.BuildSkyLobby(10, 8, 16, 3));
                while (world.SkyStructures.Single().WorkRemaining > 0) world.StepSkyWork();
                if (hallFirst)
                {
                    Good(t.ValidateInstallBank(express.Definition(1, 8, 0, 10, 1, [])));
                    var all = t.PrepareLargeBank(local.Definition(1, 8, 0, 15, 1, []));
                    Good(t.ValidateInstallBank(all));
                    Check(!all.Stops.Contains(11) && !all.Stops.Contains(12) && all.Stops.Contains(10),
                        "An all-stop landing would open into an atrium.");
                    Good(t.InstallBank(through));
                }
                t = TransportSystem.RestoreSnapshot(world, t.CaptureSnapshot());
                Check(t.CanReach(0, 8, 10, 15) && !t.CanReach(0, 8, 11, 12) && t.CanReach(0, 8, 15, 12),
                    "The saved shaft lost a landing or exposed the atrium.");
            }
        }));

        cases.Add(("Large lifts: an open transfer hall feeds local stops while the bridge crossing stays clear", () =>
        {
            var world = new ConstructionWorld(catalog, 2_500_000_000, 7);
            for (int f = 1; f <= 12; f++)
            {
                Good(world.BuildFloorSpan(f, 0, 16));
                Good(world.BuildFloorSpan(f, 24, 48));
            }
            Good(world.BuildSkyLobby(10, 8, 16, 1));
            Good(world.BuildSkyLobby(10, 24, 32, 1));
            var t = new TransportSystem(world);
            var bank = express.Definition(1, 8, 0, 10, 1, []);
            Good(t.ValidateInstallBank(bank));
            void Finish()
            {
                int ticks = world.SkyStructures.Max(s => s.WorkRemaining);
                for (int i = 0; i < ticks; i++) world.StepSkyWork();
            }
            Finish();
            Good(world.BuildSkybridge(10, 15, 24));
            Finish();
            Good(t.ValidateInstallBank(express.Definition(1, 13, 0, 10, 1, [])));
            Check(!t.ValidateInstallBank(express.Definition(1, 14, 0, 10, 1, [])).Success,
                "A shaft extended onto the Skybridge deck.");
            Good(t.InstallBank(bank));
            Good(t.InstallBank(new(2, 35, 10, 12, [10, 11, 12])));
            Check(t.CanReach(0, 8, 12, 35), "The express-to-local transfer is missing.");
        }));
    }

    private static void Good(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool success, string message) { if (!success) throw new InvalidOperationException(message); }
}
