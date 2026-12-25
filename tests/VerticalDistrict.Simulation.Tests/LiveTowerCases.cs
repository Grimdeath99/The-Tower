using System.Text.Json;
using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class LiveTowerCases
{
    internal static void Register(List<(string Name, Action Test)> cases, ContentCatalog catalog, SimulationRules rules,
        LocationCatalog locations)
    {
        void Good(CommandResult result) => Check(result.Success, result.Message);
        GameSession Reload(GameSession g)
        {
            string json = g.Serialize();
            var replay = GameSession.Deserialize(catalog, rules, locations, json);
            Check(replay.Serialize() == json, $"Round trip mismatch at {g.Tick}.");
            return replay;
        }

        GameSession Mixed()
        {
            var g = new GameSession(catalog, rules, locations, sandbox: true);
            Good(g.BuildLobby(0, 0, 20, 1));
            for (int level = 1; level <= 6; level++) Good(g.BuildFloorSpan(level, 0, 60));
            void Place(string id, int x, int floor) => Good(g.BuildRoom(id, x, floor));
            Place("utility-room", 22, 0);
            Place("utility-room", 38, 0);
            Place("utility-room", 44, 0);
            Place("utility-room", 50, 0);
            Place("service-room", 28, 0);
            Place("security-room", 34, 0);
            for (int i = 0; i < 12; i++) Place("office", i % 6 * 8, 2 + i / 6);
            for (int i = 0; i < 6; i++) Place("studio", i * 8, 4);
            for (int i = 0; i < 8; i++) Place("hotel-room", i * 6, 5);
            Place("shop", 0, 1);
            Place("shop", 10, 1);
            Place("cafe", 22, 1);
            Place("cafe", 32, 1);
            Good(g.BuildLargeBank(HighCapacityLift.ExpressLarge.Definition(1, 8, 0, 6, 3, [], 2)));
            Good(g.BuildLargeBank(HighCapacityLift.Large.Definition(2, 28, 0, 6, 1, [], 2)));
            Place("yoga-studio", 0, 6);
            Place("yoga-studio", 22, 6);
            int[] stops = [0, 1, 2, 3, 4, 5, 6];
            foreach (var car in g.Transport.Cars.Where(c => c.BankId == 1 && c.ShaftId == 1))
            {
                var periods = new StopSchedule(stops, stops, stops, [0, 1, 4, 5]);
                Good(g.ConfigureCar(1, car.CarId, stops, null, new(0, 1, 0, 4), periods,
                    serviceSchedule: new(true, true, true, car.Slot == 1)));
            }
            Good(g.CopyShaftsSettings(1, 1, [(1, 3), (1, 2)]));
            return g;
        }

        cases.Add(("Live tower: mixed day, four shafts, eight cars, two restarts across four workers", () =>
        {
            var serial = Mixed();
            var threaded = Mixed();
            using var pool = new TowerWorkerPool(4);
            var report = serial.TowerActivity();
            Check(report.Travel.Shafts.Length == 4 && report.Travel.Shafts.Sum(s => s.Installed) == 8,
                "Shaft or car count mismatch.");
            foreach (int duration in new[] { 14600, 26600, 45200 })
            {
                var running = pool.TryCoordinate(() => threaded.Advance(duration))!;
                serial.Advance(duration);
                running.GetAwaiter().GetResult();
                Check(serial.Serialize() == threaded.Serialize(), $"Full state differs at {serial.Tick}.");
                var before = serial.Serialize();
                var a = serial.TowerActivity();
                Check(JsonSerializer.Serialize(a) == JsonSerializer.Serialize(threaded.TowerActivity()) &&
                    before == serial.Serialize(), "Reporting changed the tower or differed by worker count.");
                if (serial.Tick == 14600)
                {
                    Check(a.Periods[0] is { Trips: > 0, Boardings: > 0, PeakQueue: > 0 } && a.Present > 0 &&
                        a.Sales > 0 && a.NetMinor == serial.TodayProfitMinor &&
                        a.SalesMinor == serial.World.Ledger.Where(p => p.Category is "Sales.Shop" or "Sales.Food").Sum(p => p.AmountMinor),
                        "Morning commuters, real purchases or income were missing. " + JsonSerializer.Serialize(a));
                }
                if (serial.Tick != 86400) threaded = Reload(threaded);
            }
            var end = serial.TowerActivity();
            Check(end.Day == 2 && end.Periods.Skip(1).Take(2).All(p => p == new PeriodActivity()) &&
                serial.CompletedTrips > 0, "Previous-day trips carried over or historical progress was lost.");
        }));

        cases.Add(("Live tower: real transfer, hall ages, disconnected person and shaft demand", () =>
        {
            var game = new GameSession(catalog, rules, locations, sandbox: true);
            Good(game.BuildLobby(0, 0, 20, 1));
            for (int level = 1; level <= 3; level++) Good(game.BuildFloorSpan(level, 0, 22));
            Good(game.Transport.InstallBank(new(1, 4, 0, 1, [0, 1], 6, 3, 3)));
            Good(game.Transport.InstallBank(new(2, 8, 1, 2, [1, 2], 8, 3, 3)));
            Good(game.Transport.RequestJourney(601, 0, 4, 2, 8));
            Good(game.Transport.RequestJourney(602, 0, 4, 3, 8));
            game.Advance(2);
            var active = game.TowerActivity();
            Check(active.Travel is { Waiting: 1, Disconnected: 1 } && active.Travel.Shafts[0] is
                { Waiting: 1, OldestSeconds: 2, Kilowatts: 4, Capacity: 6 } && active.Travel.Shafts[1].Waiting == 0,
                "A disconnected journey joined a queue or a call was assigned to the wrong shaft.");
            game = Reload(game);
            game.Advance(180);
            var day = game.TowerActivity();
            Check(day.Periods[0] is { Transfers: 1, Boardings: 2, Trips: 1, PeakQueue: 1, MeanWait: > 0 } &&
                day.Travel is { Waiting: 0, Riding: 0, Disconnected: 1 },
                "An intermediate floor became a completed trip. " + JsonSerializer.Serialize(day));
            Good(game.Transport.SetBankOutOfService(2, true));
            Check(game.TowerActivity().Travel.Shafts[1] is { Operating: 0, Kilowatts: 0, Floors.Length: 0 },
                "Power or service was shown for a disabled bank.");
        }));

        cases.Add(("Live tower: legacy saves begin tracking at the next tick and cards reset at midnight", () =>
        {
            var game = InhabitedScenario.Create(catalog, rules, locations);
            game.Advance(3 * 3600);
            var json = JsonNode.Parse(game.Serialize())!.AsObject();
            json.Remove("liveActivity");
            json.Remove("dailyTraffic");
            var old = GameSession.Deserialize(catalog, rules, locations, json.ToJsonString());
            var first = old.TowerActivity();
            Check(first.Periods.All(p => p == new PeriodActivity()) && first.SalesMinor == 0 && first.NetMinor == 0,
                "Reconstructed missing history.");
            old.Step();
            Check(old.CaptureSnapshot().LiveActivity?.FromTick == old.Tick, "Legacy counter did not start.");
            old = Reload(old);
            old.Advance(86400 - old.ClockOriginSeconds - (int)old.Tick);
            var reset = old.TowerActivity();
            Check(reset.Day == 2 && reset.Time == "00:00" && reset.Sales == 0 && reset.NetMinor == 0 &&
                reset.Periods.Take(3).All(p => p == new PeriodActivity()), "Midnight reset failed.");
            var snapshot = old.CaptureSnapshot().LiveActivity!;
            snapshot.Periods[0] = new(7);
            Check(old.TowerActivity().Periods[0].Trips == 0, "Detached view changed live counters.");
            var invalid = JsonNode.Parse(old.Serialize())!;
            invalid["liveActivity"]!["periods"]![0]!["peakQueue"] = -1;
            try { GameSession.Deserialize(catalog, rules, locations, invalid.ToJsonString()); }
            catch (SaveValidationException) { return; }
            throw new Exception("Invalid daily counter accepted.");
        }));
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}
