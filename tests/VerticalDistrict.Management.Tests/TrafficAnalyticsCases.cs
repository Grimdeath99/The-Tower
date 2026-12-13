using System.Text.Json.Nodes;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

public static partial class Program
{
    private static void RegisterTrafficAnalytics(Action<string, Action> test)
    {
        test("TrafficAnalytics: a live hall queue is separate from completed waits and passenger rides", TrafficCommute);
        test("TrafficAnalytics: transfer floors and multiple cars contribute their own legs", TrafficTransfer);
        test("TrafficAnalytics: an occupied ride survives demolition, diversion and reload", TrafficRedirect);
        test("TrafficAnalytics: unequal floor samples, midnight, migration and save validation", TrafficHistory);
        test("TrafficAnalytics: abandonment and offline banks do not invent boarding samples", TrafficTimeout);
    }

    private static void TrafficCommute()
    {
        var game = OfficeCommuteScenario.Create(Catalog, Rules, Locations);
        Check(game.TrafficAnalytics(new()) is { AverageWait: null, P95: null, LongestWait: null, Trips: 0 }
            && !game.TrafficAnalytics(new(Days: 1)).Available, "Missing waits or missing history became zero measurements.");
        game.Advance(300);
        Until(game, () => game.Transport.Metrics.Waiting > 6, 180, "The commute never produced an overloaded hall.");
        var state = game.Serialize();
        var report = game.TrafficAnalytics(new(0, "Office"));
        var actual = game.Transport.Journeys.Where(j => j.State == JourneyState.Waiting).ToArray();
        Check(report.Waiting == actual.Length && report.LongestWait == actual.Max(j => game.Tick - j.WaitSinceTick)
            && report.Banks.Single() is { Overloaded: true, Seats: 6 } && report.Samples == 0
            && game.TrafficAnalytics(new(3)).Waiting == 0 && game.TrafficAnalytics(new(Model: "Hotel")).Waiting == 0,
            "The live queue leaked into completed waits, other models or destination floors.");
        Check(game.Serialize() == state, "Reading analytics changed the simulation.");
        var resumed = Restore(game);
        Until(game, () => game.Transport.Metrics.Riding > 0, 60, "No one boarded.");
        var boarded = game.TrafficAnalytics(new());
        Check(boarded is { Trips: 0, Samples: 6, P95: null } && boarded.Banks.Single().Utilization == 1,
            "Boarding should finish a wait but not a passenger ride.");
        game.Advance(900);
        resumed.Advance((int)(game.Tick - resumed.Tick));
        var done = resumed.TrafficAnalytics(new(0, "Office"));
        var metrics = game.Transport.Metrics;
        Check(done.Samples == 24 && done.Trips == 24 && done.AverageWait == metrics.AverageWaitTicks
            && done.P95 == metrics.P95WaitTicks && done.Series.Single(p => p.Label == "08:00").Value == done.AverageWait
            && done.Waiting == 0 && done.LongestWait == null, "Boardings or exits were missed or counted twice.");
        Check(game.Serialize() == resumed.Serialize(), "Loading an active queue changed traffic history.");
    }

    private static void TrafficTransfer()
    {
        var game = TransferScenario.Create(Catalog, Rules, Locations);
        Until(game, () => game.Transport.Journeys.Any(j => j.State == JourneyState.Waiting
            && j.Floor == TransferScenario.TransferFloor), 900, "No one transferred.");
        var transfer = game.TrafficAnalytics(new(TransferScenario.TransferFloor, "Office"));
        Check(transfer.Banks.Single(b => b.BankId == TransferScenario.LowerBankId) is { Seats: 12, Waiting: 0 }
            && transfer.Banks.Single(b => b.BankId == TransferScenario.UpperBankId).Waiting == transfer.Waiting,
            "A transfer queue was assigned to the wrong bank or a car's capacity disappeared.");
        game = Restore(game);
        game.Advance(1200);
        var office = game.TrafficAnalytics(new(Model: "Office"));
        Check(office is { Samples: 48, Trips: 48 } && game.TrafficAnalytics(new(0, "Office")).Trips == 24
            && game.TrafficAnalytics(new(TransferScenario.TransferFloor, "Office")).Trips == 24
            && game.TrafficAnalytics(new(TransferScenario.TopFloor, "Office")).Trips == 0,
            "Completed elevator legs were attributed to the final destination or lost after reload.");
    }

    private static void TrafficRedirect()
    {
        var game = OfficeCommuteScenario.Create(Catalog, Rules, Locations, officeCount: 1);
        Until(game, () => game.Transport.Metrics.Riding > 0, 900, "No office passengers boarded.");
        long office = game.World.Rooms.Single(room => room.DefinitionId == "office").Id;
        var riders = game.Transport.Metrics.Riding;
        var before = game.TrafficAnalytics(new(0, "Office"));
        var quote = game.QuoteDemolition(office);
        Succeed(game.DemolishRoom(office, quote));
        var resumed = Restore(game);
        game.Advance(600); resumed.Advance(600);
        var after = resumed.TrafficAnalytics(new(0, "Office"));
        Check(game.Serialize() == resumed.Serialize() && before.Samples == riders && after.Samples == before.Samples
            && after.WaitSeconds == before.WaitSeconds && resumed.TrafficAnalytics(new(0)).Trips == riders
            && resumed.TrafficAnalytics(new(OfficeCommuteScenario.TopFloor)).Trips == riders,
            "A reroute erased, duplicated or reassigned completed waits or exits.");
    }

    private static void TrafficHistory()
    {
        var game = OfficeCommuteScenario.Create(Catalog, Rules, Locations, officeCount: 4);
        game.Advance(86400 - game.ClockOriginSeconds - 1);
        var all = game.TrafficAnalytics(new());
        var metrics = game.Transport.Metrics;
        var small = game.TrafficAnalytics(new(2, "Office"));
        var large = game.TrafficAnalytics(new(3, "Office"));
        Check(small is { Samples: 8, P95: null } && large.Samples == 24 && all.Samples == 64
            && all.AverageWait == metrics.AverageWaitTicks && all.P95 == metrics.P95WaitTicks
            && all.WaitSeconds == small.WaitSeconds + large.WaitSeconds + game.TrafficAnalytics(new(0)).WaitSeconds,
            "Floor measurements did not pool by completed passenger count.");
        var resumed = Restore(game);
        game.Step(); resumed.Step();
        var yesterday = resumed.TrafficAnalytics(new(Days: 1));
        var week = resumed.TrafficAnalytics(new(Days: 7));
        Check(game.Serialize() == resumed.Serialize() && yesterday.Samples == all.Samples && yesterday.P95 == all.P95
            && yesterday.Series.SequenceEqual(all.Series) && resumed.TrafficAnalytics(new()).Samples == 0
            && week.Series.Length == 7 && week.Series.Count(p => p.Value != null) == 1 && week.Series[^1].Value == all.AverageWait,
            "Midnight moved or duplicated completed waits, or absent days acquired samples.");
        var json = JsonNode.Parse(game.Serialize())!.AsObject();
        void MustRejectInvalidHistory()
        {
            try
            {
                GameSession.Deserialize(Catalog, Rules, Locations, json.ToJsonString());
                throw new InvalidOperationException("Invalid traffic history was accepted.");
            }
            catch (SaveValidationException) { }
        }
        var analytics = json["analytics"]!;
        analytics["version"] = 2;
        MustRejectInvalidHistory();
        analytics["version"] = 1;
        var history = analytics["traffic"]!["buckets"]!.AsArray();
        var hour = history[0]!["hour"]!.GetValue<long>();
        history[0]!["hour"] = 25; // One hour ahead of the session clock.
        MustRejectInvalidHistory();
        history[0]!["hour"] = hour;
        history.Add(history[0]!.DeepClone());
        MustRejectInvalidHistory();
        json.Remove("analytics");
        var legacy = GameSession.Deserialize(Catalog, Rules, Locations, json.ToJsonString());
        Check(!legacy.TrafficAnalytics(new(Days: 1)).Available && legacy.TrafficAnalytics(new()).Samples == 0,
            "Legacy rolling wait samples were incorrectly assigned to a day.");
    }

    private static void TrafficTimeout()
    {
        var game = OfficeCommuteScenario.Create(Catalog, Rules, Locations);
        Succeed(game.Transport.RequestJourney(10001, 0, 27, 3, 27, patienceTicks: 1));
        game.Step();
        Succeed(game.Transport.ForgetJourney(10001));
        Succeed(game.Transport.SetBankOutOfService(OfficeCommuteScenario.BankId, true));
        var report = Restore(game).TrafficAnalytics(new());
        Check(report is { Samples: 0, Trips: 0, Abandoned: 1, AverageWait: null }
            && report.Banks.Single() is { Unavailable: true, Utilization: null, Seats: 0 },
            "A timed-out request or offline car created a false observation.");
    }
}
