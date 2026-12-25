using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class HighLiftCases
{
    public static void Register(List<(string Name, Action Test)> cases, ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
    {
        static void Check(bool allowed, string message) { if (!allowed) throw new Exception(message); }
        static void Pass(CommandResult r) => Check(r.Success, r.Message);
        GameSession NewTower(bool sandbox = true, int floors = 6)
        {
            var g = new GameSession(catalog, rules, locations, sandbox: sandbox);
            Pass(g.BuildRoom("lobby", 0, 0));
            for (int i = 1; i <= floors; i++) Pass(g.World.BuildFloor(i));
            return g;
        }
        GameSession Reload(GameSession g) => GameSession.Deserialize(catalog, rules, locations, g.Serialize());

        cases.Add(("Large lifts: rank, ordinary placement, live preview and authoritative quotes", () =>
        {
            var locked = NewTower(false);
            var car = HighCapacityLift.Large.Definition(1, 12, 0, 5, 1, []);
            string before = locked.Serialize();
            Check(!locked.LargeBanksUnlocked && !locked.BuildLargeBank(car).Success && before == locked.Serialize(), "Rank gate changed the tower.");
            var g = NewTower(floors: 26);
            var local = HighCapacityLift.Large.Definition(1, 12, 0, 25, 1, []);
            var express = HighCapacityLift.ExpressLarge.Definition(2, 20, 0, 25, 1, [10, 20]);
            before = g.Serialize();
            Check(g.PreviewLargeBank(HighCapacityLift.Large.Definition(1, 13, 10, 15, 1, [])).Success,
                "Ordinary shaft construction before a public transfer was blocked.");
            var quote = g.PreviewLargeBank(local);
            Pass(quote);
            Check(quote.CostMinor == 11_840_000 && g.PreviewLargeBank(express) is { Success: true, CostMinor: 18_640_000 }
                && g.Serialize() == before, "G–25 preview changed money or missed machinery.");
            Pass(g.BuildRoom("office", 12, 1));
            Pass(g.BuildLargeBank(local));
            Check(g.World.Rooms.Any(r => r.DefinitionId == "office" && r.X == 12 && r.Floor == 1), "Room removed behind a shaft.");
            before = g.Serialize();
            Check(!g.BuildLargeBank(local with { Id = 3 }).Success && before == g.Serialize(), "Overlapping shafts changed the tower.");
            long opening = g.World.CashMinor, profit = g.TodayProfitMinor;
            Pass(g.BuildLargeBank(express));
            Check(opening - g.World.CashMinor == 18_640_000 && g.TodayProfitMinor == profit, "Capital posting was wrong.");
            Check(!g.BuildLargeBank(express).Success && opening - g.World.CashMinor == 18_640_000, "Duplicate charge.");
            Check(g.PreviewLargeBank(HighCapacityLift.Large.Definition(3, 29, 10, 15, 1, [])).Success,
                "Transfer-floor access did not open a local connection.");
            var copy = Reload(g);
            Check(copy.InspectLargeBank(2) is { Seats: 32, EnabledPower: 38, ConstructionMinor: 18_640_000 }
                && copy.ValidateRoom("office", 20, 25).Success && !copy.Transport.Occupies(20, 26),
                "Reload changed normal room sharing, top-floor clearance or bank reporting.");
        }));

        cases.Add(("Large lifts: real office passengers resume from the same lane during express travel", () =>
        {
            var g = NewTower(floors: 11);
            Pass(g.BuildLargeBank(HighCapacityLift.ExpressLarge.Definition(1, 10, 0, 10, 2, [5])));
            Pass(g.BuildRoom("utility-room", 6, 0));
            var office = g.BuildRoom("office", 22, 10);
            Pass(office);
            bool InFlight() => g.Transport.Cars.Any(c => c.State == CarState.Traveling && c.PassengerCount > 0);
            for (int tick = 0; tick < 7200 && !InFlight(); tick++) g.Step();
            Check(InFlight(), "Office riders never entered a moving express car.");
            var report = g.InspectLargeBank(1)!;
            Check(report.Onboard == report.Cars.Sum(c => c.PassengerIds.Count) && report.EnabledPower == 76,
                "The inspection did not reflect the passenger manifests.");
            var copy = Reload(g);
            Check(copy.Serialize() == g.Serialize(), "In-flight load altered the tower.");
            g.Advance(620); copy.Advance(620);
            Check(g.Occupancy(office.EntityId!.Value) > 0 && copy.Serialize() == g.Serialize(),
                "The loaded express failed to deliver the same commuters.");
        }));

        cases.Add(("Large lifts: full shared shafts meter and bill eight independent drives", () =>
        {
            foreach (var model in new[] { HighCapacityLift.Large, HighCapacityLift.ExpressLarge })
            {
                var g = NewTower();
                var d = model.Definition(1, 10, 0, 6, 1, [], 8);
                var quote = g.PreviewLargeBank(d);
                var before = g.World.CashMinor;
                Pass(g.BuildLargeBank(d));
                var report = g.InspectLargeBank(1)!;
                Check(report.Lanes == 1 && report.Cars.Count == 8 && report.Seats == 8 * model.Capacity
                    && report.EnabledPower == 8 * model.Power && report.DailyUpkeepMinor == 8 * model.DailyUpkeepMinor
                    && quote.CostMinor == report.ConstructionMinor && before - g.World.CashMinor == quote.CostMinor,
                    "Installed value, resource demand or physical shaft count disagrees with purchase.");
                string saved = g.Serialize();
                Check(!g.AddManagedCar(1, 1).Success && saved == g.Serialize(), "Ninth car changed the tower.");
                g.Step();
                Check(g.Transport.Cars.Count(c => !c.PowerLost) == 64 / model.Power, "A shared shaft bypassed the feeder limit.");
                g = Reload(g);
                Pass(g.SetManagedCarEnabled(1, 1, false));
                g.Step();
                Check(g.Transport.Cars.Single(c => c.CarId == 1).Suspended &&
                    g.Transport.Cars.Count(c => !c.IsOutOfService) == 64 / model.Power, "Suspension failed to free power.");
                g.Advance(checked((int)(g.Billing.NextDueTick - g.Tick)));
                var bills = g.World.Ledger.Where(e => e.Category == "Operations.ElevatorUpkeep").ToArray();
                Check(bills.Length == 8 && bills.Sum(row => row.AmountMinor) == -8 * model.DailyUpkeepMinor,
                    "Shared-shaft daily charges do not include all eight installed cars.");
                Check(Reload(g).Serialize() == g.Serialize(), "Power or billing changed when reloading eight cars.");
            }
        }));

        cases.Add(("Large lifts: a saved fleet with an empty primary shaft continues individual standby trips", () =>
        {
            var g = NewTower(floors: 10);
            Pass(g.BuildLargeBank(HighCapacityLift.Large.Definition(1, 10, 0, 10, 3, [])));
            Pass(g.Transport.RemoveManagedCar(1, 1));
            Pass(g.Transport.ConfigureCar(1, 2, [0, 4, 10], 10));
            Pass(g.Transport.ConfigureCar(1, 3, [0, 3, 6, 10], 3));
            g.Advance(35);
            Check(g.Transport.Cars.All(c => c.Returning && c.State == CarState.Traveling && c.PassengerCount == 0),
                "The empty cars did not leave for their standby floors.");
            var copy = Reload(g);
            Check(copy.Serialize() == g.Serialize() && copy.Transport.Cars.Select(c => c.CarId).SequenceEqual([2, 3])
                && copy.Transport.Occupies(10, 3) && copy.Transport.MachineryAt(10, 11) != null,
                "The running save lost a timer, lane identity or empty shaft.");
            g.Advance(650);
            copy.Advance(650);
            Check(copy.Serialize() == g.Serialize() && copy.Transport.Cars[0] is { Floor: 10, Returning: false }
                && copy.Transport.Cars[1] is { Floor: 3, Returning: false },
                "The reloaded fleet diverged from its independent standby destinations.");
        }));

        cases.Add(("Large lifts: legacy saves inherit original stops and hold until edited", () =>
        {
            var g = NewTower();
            Pass(g.Transport.InstallBank(new(1, 10, 0, 6, [0, 3, 6]), rules.ElevatorCostMinor));
            Pass(g.Transport.AddCar(1, 2));
            var old = g.CaptureSnapshot().Transport.Banks.Single();
            Check(old.Car.Stops == null && old.AdditionalCars!.Single().Stops == null && old.EmptyLanes == null,
                "Unedited legacy banks should need no per-car save fields.");
            var copy = Reload(g);
            Check(copy.Transport.Cars.All(c => c.Stops.SequenceEqual([0, 3, 6]) && c.StandbyFloor == null && !c.Returning),
                "An old bank gained standby travel or different stops.");
            Pass(copy.Transport.ConfigureCar(1, 2, [0, 2, 4], 4));
            var cash = copy.World.CashMinor;
            Pass(copy.Transport.AddManagedCar(1, 2));
            Check(cash - copy.World.CashMinor == 2_000_000, "Restoring a session lost the original car price.");
            copy = Reload(copy);
            Check(copy.Transport.Cars[0].Stops.SequenceEqual([0, 3, 6]) && copy.Transport.Cars[1].StandbyFloor == 4
                && copy.Transport.Cars[2].Stops.SequenceEqual([0, 2, 4]) && copy.Transport.Cars[2].StandbyFloor == null,
                "Saving an edited legacy bank changed another car's stops or standby.");
        }));

        cases.Add(("Large lifts: purchased and empty shafts settle only installed cars at midnight", () =>
        {
            var g = NewTower(floors: 10);
            Pass(g.BuildLargeBank(HighCapacityLift.ExpressLarge.Definition(1, 8, 0, 10, 2, [])));
            long cash = g.World.CashMinor, profit = g.TodayProfitMinor;
            Pass(g.Transport.AddManagedCar(1, 2));
            Pass(g.Transport.RemoveManagedCar(1, 2));
            Pass(g.Transport.SetCarOutOfService(1, 6, true));
            Check(cash - g.World.CashMinor == 8_400_000 && g.TodayProfitMinor == profit
                && g.InspectLargeBank(1) is { Seats: 64, EnabledPower: 38, DailyUpkeepMinor: 128_000 },
                "A purchase, vacancy or suspension was mispriced.");
            g.Advance(checked((int)(g.Billing.NextDueTick - g.Tick - 1)));
            g = Reload(g);
            g.Step();
            var bills = g.World.Ledger.Where(e => e.Category == "Operations.ElevatorUpkeep").ToArray();
            Check(bills.Length == 2 && bills.Sum(e => e.AmountMinor) == -128_000
                && bills[0].Description.Contains("shaft 1, car 1 ") && bills[1].Description.Contains("shaft 2, car 2 "),
                "The empty shaft was charged or the suspended car was dropped from the bill.");
            cash = g.World.CashMinor;
            Pass(g.Transport.AddManagedCar(1, 6));
            g = Reload(g);
            Check(cash - g.World.CashMinor == 8_400_000 && g.InspectLargeBank(1) is { Seats: 96, DailyUpkeepMinor: 192_000 }
                && g.Transport.Cars[1].CarId == 2, "Refit billed for the shaft twice or changed lane numbers.");
        }));

        cases.Add(("Large lifts: metered lanes, disabled upkeep, midnight settlement, restore and demolition", () =>
        {
            var g = NewTower();
            Pass(g.BuildLargeBank(HighCapacityLift.Large.Definition(1, 10, 0, 5, 2, [])));
            Pass(g.BuildLargeBank(HighCapacityLift.ExpressLarge.Definition(2, 19, 0, 5, 4, [])));
            Pass(g.Transport.SetCarOutOfService(2, 4, true));
            Check(g.InspectLargeBank(1) is { EnabledPower: 48, Seats: 48, DailyUpkeepMinor: 72_000 }
                && g.InspectLargeBank(2) is { EnabledPower: 114, Lanes: 4, Seats: 128, DailyUpkeepMinor: 256_000 },
                "Paused lanes should shed power but retain upkeep.");
            Pass(g.SetUtilitySupply("Grid", false));
            g.Advance(2);
            Check(g.Transport.Cars.Any(c => c.PowerLost), "Missing grid outage.");
            Pass(g.SetUtilitySupply("Grid", true));
            g.Advance(61);
            Check(g.Transport.Cars.Count(c => c.PowerLost) == 3 && g.Transport.Cars.All(c => c.BankId != 1 || !c.PowerLost),
                "A 64 kW feed must serve the two 24 kW lanes first and shed three 38 kW lanes.");
            Pass(g.BuildRoom("utility-room", 6, 0));
            g.Advance(121);
            Check(!g.Transport.Cars.Any(c => c.PowerLost) && g.World.Ledger.Any(e => e.Category == "Operations.Electricity"),
                "Power did not recover or imports were free.");
            g.Advance(checked((int)(g.Billing.NextDueTick - g.Tick - 1)));
            g = Reload(g);
            g.Step();
            var bills = g.World.Ledger.Where(e => e.Category == "Operations.ElevatorUpkeep").ToArray();
            Check(bills.Length == 6 && bills.Sum(e => e.AmountMinor) == -328_000
                && g.FinancialHistory.Single().OperatingExpensesMinor >= 328_000, "Wrong daily lane bills.");
            g = Reload(g);
            g.Step();
            long cash = g.World.CashMinor;
            Pass(g.Transport.RemoveBank(2));
            Check(g.World.CashMinor == cash && g.InspectLargeBank(2) == null && g.ValidateRoom("office", 19, 6).Success,
                "Removal changed funds or left the plant reserved.");
            g = Reload(g);
            g.Advance(checked((int)(g.Billing.NextDueTick - g.Tick)));
            Check(g.World.Ledger.Count(e => e.Category == "Operations.ElevatorUpkeep") == 8,
                "A prior bill was replayed or a demolished lane still costs money.");
        }));
    }
}
