using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;

internal static class SimulationForkCases
{
    public static void Register(List<(string Name, Action Test)> cases, ContentCatalog catalog,
        SimulationRules rules, LocationCatalog locations)
    {
        cases.Add(("Simulation fork: traffic, office clocks and utility state stay private", Isolation));
        cases.Add(("Simulation fork: repeated publication follows the original clock and queue", Continuation));
        cases.Add(("Simulation fork: edits follow a run and expire on load", Edits));
        cases.Add(("Simulation fork: 128 storefronts preserve demand, complaints and bill order", Economy));
        cases.Add(("Simulation fork: competing leases, move-ins and hotel holds keep terms", Admissions));

        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException(detail);
        }
        static void Must(CommandResult result) => Check(result.Success, result.Message);

        void Isolation()
        {
            var live = OfficeCommuteScenario.Create(catalog, rules, locations);
            Must(live.BuildRoom("office-open-plan", 10, 1));
            Must(live.BuildRoom("floor-network-cabinet", 20, 1));
            live.Advance(321);
            var saved = live.Serialize();
            var visible = live.RoomPresentations;
            var fork = live.ForkForSimulation();
            Check(saved == fork.Serialize(), "Incomplete initial fork.");
            var worker = Task.Run(() =>
            {
                Must(fork.SetUtilitySupply("Fibre", false));
                Must(fork.BuildRoom("office", 0, 2));
                fork.Advance(420);
                return fork.RoomPresentations.Count;
            });
            for (int i = 0; i < 10; ++i)
            {
                _ = live.Transport.Journeys;
                _ = live.DemandFor(live.World.Rooms[1].Id);
                Check(saved == live.Serialize(), "Worker mutated the foreground checkpoint.");
            }
            Check(worker.GetAwaiter().GetResult() == visible.Count + 1, "Fork reused an old layout.");
            Check(saved == live.Serialize() && live.WiredOnline && visible == live.RoomPresentations,
                "Traffic callbacks or cached room state leaked to the foreground.");
            Must(live.SetUtilitySupply("Fibre", false));
            Must(live.BuildRoom("office", 0, 2));
            live.Advance(420);
            Check(live.Serialize() == fork.Serialize(), "A fork changed the next deterministic decisions.");
        }

        void Continuation()
        {
            var serial = OperatingExampleScenario.Create(catalog, rules, locations, floorCount: 20);
            serial.Advance(281);
            var view = serial.ForkForSimulation();
            for (int batch = 0; batch < 36; ++batch)
            {
                var previous = view;
                var before = previous.Serialize();
                view = previous.ForkForSimulation();
                int count = 1 + batch * 13 % 32;
                serial.Advance(count);
                view.Advance(count);
                Check(previous.Serialize() == before, $"Previous view changed at tick {previous.Tick}.");
                Check(view.Serialize() == serial.Serialize(), $"Diverged at tick {serial.Tick}.");
            }
            Check(view.CompletedTrips > 0, "The fixture did not exercise active journeys.");
        }

        void Edits()
        {
            var game = OfficeCommuteScenario.Create(catalog, rules, locations);
            var offers = game.OfficeOffers();
            long id = offers.First().RoomId;
            var draft = game.PrepareRoomEdit(id, RoomEdit.Price)!;
            var restored = GameSession.Deserialize(catalog, rules, locations, game.Serialize());
            Check(!restored.ApplyRoomEdit(draft, 20000).Success &&
                !restored.ApplyOfficeOffer(offers, id, 10000, false).Success, "Forms leaked across loads.");
            var view = game.ForkForSimulation();
            Must(view.ApplyOfficeOffer(offers, id, offers.First().AskingMinor, false));
            view = game.ForkForSimulation();
            view.Step();
            Must(view.ApplyRoomEdit(draft, 20000));
            Check(!view.ApplyRoomEdit(draft, 30000).Success &&
                !view.ApplyOfficeOffer(offers, id, 10000, false).Success, "A stale form submitted twice.");
        }

        void Economy()
        {
            var serial = new GameSession(catalog, rules, locations, sandbox: true);
            serial.Advance(10 * 3600 - serial.ClockOriginSeconds - 1);
            Must(serial.BuildLobby(0, 0, 6, 1));
            for (int i = 0; i < 4; ++i) Must(serial.BuildRoom("utility-room", 8 + 4 * i, 0));
            for (int floor = 1; floor <= 16; ++floor)
            {
                Must(serial.BuildFloorSpan(floor, 0, 56));
                string kind = floor <= 8 ? "shop" : "cafe";
                for (int i = 0; i < (floor <= 8 ? 6 : 10); ++i)
                    Must(serial.BuildRoom(kind, i * catalog.Get(kind).Width, floor));
            }
            Must(serial.Transport.InstallBank(new(1, 50, 0, 16, Enumerable.Range(0, 17).ToArray()), rules.ElevatorCostMinor));
            var start = serial.ForkForSimulation();
            serial.Advance(121);
            var bills = serial.UpcomingBills;
            Check(serial.CustomerDemand.All(c => c.Attempts > 0) && bills.Count >= 256, "Inactive economy fixture.");
            try
            {
                foreach (int count in new[] { 2, 4 })
                {
                    TowerWorkers.SetBudget(count);
                    var worker = start.ForkForSimulation();
                    worker.Advance(121);
                    Check(worker.Serialize() == serial.Serialize() && worker.UpcomingBills.SequenceEqual(bills),
                        $"Demand scoring or bill order changed with {count} workers.");
                }
            }
            finally { TowerWorkers.SetBudget(1); }
        }

        void Admissions()
        {
            foreach (var (kind, hour) in new[] { ("office", 8), ("hotel-compact-single", 14), ("studio", 18) })
            {
                var serial = new GameSession(catalog, rules, locations, sandbox: true);
                serial.Advance(hour * 3600 - serial.ClockOriginSeconds - 1);
                Must(serial.BuildLobby(0, 0, 6, 1));
                Must(serial.BuildRoom("utility-room", 8, 0));
                for (int floor = 1; floor <= 5; ++floor)
                {
                    Must(serial.BuildFloorSpan(floor, 0, 52));
                    for (int i = 0; i < 8; ++i)
                        Must(serial.BuildRoom(kind, i * catalog.Get(kind).Width, floor));
                }
                Must(serial.Transport.InstallBank(new(1, 45, 0, 5, Enumerable.Range(0, 6).ToArray()), rules.ElevatorCostMinor));
                var worker = serial.ForkForSimulation();
                serial.Step();
                Check(hour == 14 ? serial.HotelBookings.Count > 0 : serial.Tenants.Count > 0,
                    $"No competing applications for {kind}.");
                try
                {
                    TowerWorkers.SetBudget(4);
                    worker.Step();
                    Check(worker.Serialize() == serial.Serialize(), $"Different accepted applications for {kind}.");
                }
                finally { TowerWorkers.SetBudget(1); }
            }
        }
    }
}
