using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class ManagementFleetCases
{
    internal static void Register(List<(string, Action)> cases, ContentCatalog catalog)
    {
        ConstructionWorld Site(int top)
        {
            var world = new ConstructionWorld(catalog, 2_500_000_000, 7);
            for (int f = 1; f <= top; f++) Good(world.BuildFloorSpan(f, 0, 40));
            return world;
        }

        foreach (var spec in new[] { HighCapacityLift.Large, HighCapacityLift.ExpressLarge })
        {
            cases.Add(($"Fleet: {spec.Name} at the last bay pays for one shaft and eight independent cars", () =>
            {
                var world = Site(25);
                var t = new TransportSystem(world);
                int x = 40 - spec.Width;
                var d = spec.Definition(1, x, 0, 25, 1, [], 8);
                var cash = world.CashMinor;
                var one = t.ValidateInstallBank(d with { CarsPerShaft = 1 });
                var eight = t.ValidateInstallBank(d);
                Good(one); Good(eight);
                Check(one.CostMinor == (spec.Express ? 18_640_000 : 11_840_000)
                    && eight.CostMinor == (spec.Express ? 77_440_000 : 45_440_000)
                    && world.CashMinor == cash, "A quote changed funds or billed the structure more than once.");
                foreach (int bad in new[] { -1, 0, 9, int.MaxValue })
                    Check(!t.InstallBank(d with { CarsPerShaft = bad }).Success && world.CashMinor == cash
                        && t.Banks.Count == 0, "Invalid construction count committed.");
                Good(t.InstallBank(d));
                Check(t.Cars.Count == 8 && t.Cars.Sum(c => c.Capacity) == (spec.Express ? 256 : 192)
                    && t.Cars.All(c => c.X == x && c.ShaftId == 1 && c.CarId == 1 + (c.Slot - 1) * 4)
                    && t.Drives().Sum(feed => feed.Kilowatts) == (spec.Express ? 304 : 192)
                    && t.MachineryAt(39, 26) != null && !t.Occupies(x - 1, 10)
                    && cash - world.CashMinor == eight.CostMinor, "Eight-car footprint, metering or cost.");
                RejectAddition(world, t);
                Good(t.ConfigureCar(1, 1, [0, 5, 12, 25], 12));
                Good(t.ConfigureCar(1, 17, [0, 15, 25], 15));
                cash = world.CashMinor;
                Good(t.RemoveManagedCar(1, 13));
                Check(t.Drives().Count() == 7 && t.Cars.All(c => c.Slot != 4) && cash == world.CashMinor, "Removed wrong slot.");
                t = TransportSystem.RestoreSnapshot(world, JsonSerializer.Deserialize<TransportSnapshot>(Save(t))!);
                var quote = t.PreviewCarAddition(1, 1);
                Check(quote.CostMinor == spec.CarMinor && quote.EntityId == 13 && world.CashMinor == cash, "Wrong price or slot.");
                Good(t.AddManagedCar(1, 1));
                var copy = t.Cars.Single(c => c.Slot == 4);
                Check(copy.CarId == 13 && copy.Stops.SequenceEqual([0, 5, 12, 25]) && copy.StandbyFloor == null
                    && t.Cars.Single(c => c.Slot == 5).StandbyFloor == 15 && cash - world.CashMinor == spec.CarMinor,
                    "Refit changed a surviving car or failed to copy saved stops.");
                Good(t.RemoveManagedCar(1, 1));
                t = TransportSystem.RestoreSnapshot(world, JsonSerializer.Deserialize<TransportSnapshot>(Save(t))!);
                Check(t.Cars[0].CarId == 5 && t.PreviewCarAddition(1, 5).EntityId == 1, "Missing front car was recreated.");
                Good(t.AddManagedCar(1, 5));
                RejectAddition(world, t);
            }));

            cases.Add(($"Fleet: {spec.Name} expands each shaft independently and refits only the selected vacancy", () =>
            {
                var world = Site(10);
                var t = new TransportSystem(world);
                Good(t.InstallBank(spec.Definition(1, 8, 0, 10, 2, [])));
                Good(t.ConfigureCar(1, 1, [0, 5, 10], 5));
                Good(t.RemoveManagedCar(1, 2));
                Good(t.InstallBank(new(2, 8 + 2 * spec.Width + 1, 0, 10, [0, 10])));
                t = TransportSystem.RestoreSnapshot(world, JsonSerializer.Deserialize<TransportSnapshot>(Save(t))!);
                for (int i = 0; i < 7; i++) Good(t.AddManagedCar(1, 1));
                Check(t.Cars.Count(c => c.BankId == 1 && c.X == 8) == 8 && t.Cars.All(c => c.X != 8 + spec.Width)
                    && t.Occupies(8 + spec.Width, 5), "Filled or released a neighboring vacancy.");
                RejectAddition(world, t);
                Good(t.AddManagedCar(1, 2));
                Check(t.Cars.Single(c => c.BankId == 1 && c.CarId == 2).Stops.SequenceEqual(t.Banks[0].Definition.Stops),
                    "Empty shaft did not recover its construction stops.");
                for (int i = 0; i < 7; i++) Good(t.AddManagedCar(1, 2));
                t = TransportSystem.RestoreSnapshot(world, JsonSerializer.Deserialize<TransportSnapshot>(Save(t))!);
                Check(t.Cars.Count(c => c.BankId == 1) == 16 && !t.AddManagedCar(1, 2).Success, "Per-shaft cap.");
                Good(t.RemoveManagedCar(1, 5));
                Good(world.ApplyOperatingTransaction(1 - world.CashMinor, 0, "Fixtures", null, "Reserve all but one cent."));
                RejectAddition(world, t);
            }));
        }

        cases.Add(("Fleet: old shared legacy lanes keep arbitrary handles, prices and separate neighboring shafts", () =>
        {
            var world = Site(5);
            var original = new TransportSystem(world);
            Good(original.InstallBank(new(1, 8, 0, 5, [0, 5], AdditionalShafts: [new(4, 12)])
                { LegacyCarCents = 1_234_567 }));
            var snapshot = original.CaptureSnapshot();
            var bank = snapshot.Banks[0];
            // Prior saves represented a compact car as a second shaft at the same X.
            snapshot.Banks[0] = bank with
            {
                Definition = bank.Definition with { AdditionalShafts = [new(4, 12), new(17, 8)] },
                AdditionalCars = [bank.AdditionalCars![0], bank.Car with { CarId = 17 }]
            };
            var loaded = TransportSystem.RestoreSnapshot(world, snapshot);
            Check(loaded.PhysicalShafts(loaded.Banks[0].Definition).Length == 2 &&
                loaded.Cars.Single(c => c.CarId == 17) is { ShaftId: 1, Slot: 2, X: 8 } &&
                loaded.Cars.Single(c => c.CarId == 4) is { ShaftId: 4, Slot: 1, X: 12 }, "Legacy car relocated.");
            Good(loaded.AddManagedCar(1, 17));
            loaded = TransportSystem.RestoreSnapshot(world, loaded.CaptureSnapshot());
            Check(loaded.Cars.Count(c => c.X == 8) == 3 && loaded.PreviewCarAddition(1, 17).CostMinor == 1_234_567,
                "Old save lost a compact car or its explicit price.");
        }));

        cases.Add(("Fleet: reject duplicate, nonexistent and out-of-range car slots on load", () =>
        {
            var world = Site(5);
            var original = new TransportSystem(world);
            Good(original.InstallBank(HighCapacityLift.Large.Definition(1, 8, 0, 5, 1, [], 3)));
            var snapshot = original.CaptureSnapshot();
            var extra = snapshot.Banks[0].AdditionalCars!;
            var third = extra[1];
            foreach (var invalid in new[] { third with { Slot = 2 }, third with { Slot = 9 },
                third with { ShaftId = 2 }, third with { Slot = 1 }, third with { CarId = 99 } })
            {
                extra[1] = invalid;
                try { TransportSystem.RestoreSnapshot(world, snapshot); }
                catch (ArgumentException) { continue; }
                throw new Exception("Invalid slot was accepted.");
            }
        }));

        cases.Add(("Fleet: shared cars use only real stops in their own shaft beside a Sky Lobby", () =>
        {
            var world = Site(20);
            Good(world.BuildSkyLobby(10, 10, 18, 3));
            while (world.SkyStructures.Single().WorkRemaining > 0) world.StepSkyWork();
            var t = new TransportSystem(world);
            Good(t.InstallBank(HighCapacityLift.ExpressLarge.Definition(1, 7, 0, 20, 2, [])));
            Good(t.ConfigureCar(1, 1, [0, 11, 20], null));
            Good(t.AddManagedCar(1, 1));
            Check(t.Cars.Single(c => c.CarId == 5).Stops.Contains(11), "A neighboring void blocked a valid refit.");
            Good(t.ConfigureCar(1, 1, [0, 10, 20], null));
            Good(t.AddManagedCar(1, 1));
            Good(t.SetCarOutOfService(1, 2, true));
            var levels = t.AvailableCarLandings(1, 2);
            Check(levels.Contains(10) && !levels.Contains(11) && !levels.Contains(12) && levels.Contains(13)
                && t.AvailableCarLandings(1, 1).Contains(11) && !t.ConfigureCar(1, 2, [0, 11, 20], null).Success,
                "A bypass received a fictitious landing or another lane lost a real one.");
        }));

        cases.Add(("Fleet: riders, assigned queues and empty travel block removal", () =>
        {
            var world = Site(10);
            var t = new TransportSystem(world);
            Good(t.InstallBank(HighCapacityLift.Large.Definition(1, 8, 0, 10, 2, [])));
            Good(t.SetCarOutOfService(1, 2, true));
            Good(t.RequestJourney(1, 0, 8, 10, 8));
            for (int i = 0; i < 10 && t.Cars[0].PassengerCount == 0; i++) t.Step(t.CurrentTick + 1);
            Check(t.Cars[0].PassengerCount == 1 && !t.RemoveManagedCar(1, 1).Success, "An occupied car disappeared.");
            var other = new TransportSystem(Site(10));
            Good(other.InstallBank(HighCapacityLift.Large.Definition(1, 8, 0, 10, 2, [])));
            Good(other.SetCarOutOfService(1, 2, true));
            Good(other.RequestJourney(2, 10, 8, 0, 8));
            other.Step(1);
            Check(other.ManagedCars[0].AssignedCount == 1 && !other.PreviewCarRemoval(1, 1).Success,
                "A car abandoned its assigned call.");
            for (int i = 0; i < 180 && other.Cars[0].State != CarState.Traveling; i++) other.Step(other.CurrentTick + 1);
            Check(other.Cars[0] is { State: CarState.Traveling, PassengerCount: 0 } &&
                !other.RemoveManagedCar(1, 1).Success, "An empty moving car disappeared.");
        }));

        cases.Add(("Fleet: ordinary banks charge per car and keep the original in every shaft", () =>
        {
            var rules = SimulationRules.Load(File.ReadAllText("Data/simulation.rules.json"), catalog);
            var locations = LocationCatalog.Load(File.ReadAllText("Data/locations.json"));
            foreach (string type in new[] { "local", "service", "express", "deluxe" })
            {
                var game = new GameSession(catalog, rules, locations, sandbox: true);
                Good(game.BuildLobby(0, 0, 32, 1));
                for (int f = 1; f <= 5; f++) Good(game.BuildFloorSpan(f, 0, 40));
                var d = new BankDefinition(1, 8, 0, 5, [0, 5], ServiceOnly: type == "service", TypeId: type);
                var t = game.Transport;
                Good(t.InstallBank(d));
                Good(t.ConfigureCar(1, 1, [0, 2, 5], 2));
                var quote = t.PreviewCarAddition(1, 1);
                Good(quote);
                long cash = game.World.CashMinor;
                Good(t.AddManagedCar(1, 1));
                int x = d.X;
                long price = type switch { "service" => 2_500_000, "express" => 4_000_000, "deluxe" => 3_200_000, _ => 2_000_000 };
                Check(quote.CostMinor == price && game.World.CashMinor == cash - quote.CostMinor &&
                    t.Cars[1].X == x && t.Cars[1].StandbyFloor == null && t.Cars[1].Stops.SequenceEqual([0, 2, 5])
                    && !t.RemoveManagedCar(1, 1).Success, "Legacy expansion charged the wrong price or replaced the original car.");
                Good(t.RemoveManagedCar(1, 2));
                Check(t.Occupies(x, 2) && t.MachineryAt(x, 6) != null && t.Cars.Single().StandbyFloor == 2,
                    "Legacy removal left an empty lane or changed the original car.");
            }
            var isolated = new TransportSystem(Site(5));
            Good(isolated.InstallBank(new(1, 8, 0, 5, [0, 5], AdditionalShafts: [new(2, 9)]) { LegacyCarCents = 123456 }));
            Check(isolated.PreviewCarAddition(1, 1).CostMinor == 123456 && !isolated.RemoveManagedCar(1, 2).Success,
                "Explicit legacy price or original shaft car lost.");
            for (int i = 0; i < 7; i++) Good(isolated.AddManagedCar(1, 2));
            Check(!isolated.AddManagedCar(1, 2).Success && isolated.Cars.Count(c => c.X == 9) == 8, "Legacy slot limit.");
        }));
    }

    private static void RejectAddition(ConstructionWorld world, TransportSystem t)
    {
        var state = Save(t);
        long balance = world.CashMinor;
        int count = world.Ledger.Count;
        Check(!t.PreviewCarAddition(1, 1).Success && !t.AddManagedCar(1, 1).Success
            && balance == world.CashMinor && count == world.Ledger.Count && state == Save(t),
            "An invalid purchase succeeded or changed money, topology or car state.");
    }

    private static string Save(TransportSystem t) => JsonSerializer.Serialize(t.CaptureSnapshot());
    private static void Good(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool success, string message) { if (!success) throw new InvalidOperationException(message); }
}
