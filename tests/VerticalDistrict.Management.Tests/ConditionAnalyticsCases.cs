using System.Text.Json.Nodes;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

public static partial class Program
{
    private static void RegisterConditionAnalytics(Action<string, Action> test)
    {
        test("Condition analytics: empty inventory, real room scores, noise exposure and persistent complaints", () =>
        {
            var game = NewGame();
            var empty = game.ConditionAnalytics(new());
            Check(empty is { Satisfaction: null, Noise: null, Demand: 0, Served: 0, Backlog: 0 } &&
                empty.UtilityTrend.All(p => p.Value == null) && empty.SatisfactionTrend.All(p => p.Value == null),
                "No inventory must not become a zero score or an invented observation.");
            Build(game, "lobby", 0, 0);
            long home = Build(game, "studio", 6, 0);
            long plant = Build(game, "utility-room", 10, 0);
            var scope = new AnalyticsScope(0, "Home");
            game.Advance(60);
            var report = game.ConditionAnalytics(scope);
            Check(report.Noise == 10 && report.Rooms.Single().NoiseSourceId == plant &&
                report.Complaints.Single().Code == "NeighborhoodNoise" && report.Alerts.Length == 0,
                "Incorrect noise source, missing complaint or premature warning.");
            game.Advance(120);
            var alert = game.ConditionAnalytics(scope).Alerts.Single();
            Check(alert is { FirstTick: 60, Severity: "Warning", Tab: "Satisfaction" } && alert.RoomId == home,
                "Persistent complaint lost its detection time or room.");
            game.Advance(120);
            string before = game.Serialize();
            report = game.ConditionAnalytics(scope);
            Check(report.Alerts.Single() == alert && report.Satisfaction == game.DemandFor(home).Satisfaction
                && report.SatisfactionTrend[8].Value == report.Satisfaction
                && report.SatisfactionTrend.Count(p => p.Value.HasValue) == 1, "Room and hourly score disagree.");
            Check(game.ConditionAnalytics(new(0, "Utility")).Noise == null &&
                game.ConditionAnalytics(new(1, "Home")).Alerts.Length == 0 && game.Serialize() == before,
                "Filtering altered state or invented a measurement.");
            var restored = Restore(game);
            Check(restored.Serialize() == before && restored.ConditionAnalytics(scope).Alerts.Single() == alert,
                "A save/load changed a complaint episode.");
            Succeed(restored.SetOpen(plant, false));
            Check(restored.ConditionAnalytics(scope) is { Noise: 0, Alerts.Length: 0, Complaints.Length: 0 } &&
                restored.AnalyticsAlerts.All(a => a.RoomId != home) && restored.Tick == game.Tick,
                "A paused command silenced the plant but left a stale noise alert.");
            restored.Advance(60);
            Check(restored.ConditionAnalytics(scope) is { Noise: 0, Alerts.Length: 0, Complaints.Length: 0 },
                "Resolved noise remained active or was mistaken for missing data.");
        });

        test("Condition analytics: shared utility capacity, shortage and filtered coverage", () =>
        {
            var game = NewGame();
            Build(game, "lobby", 0, 0);
            long last = 0;
            for (int i = 0; i < 16; i++) last = Build(game, "office", 6 + 5 * i, 0);
            game.Advance(300);
            var scope = new AnalyticsScope(0, "Office");
            var tower = game.ConditionAnalytics(new());
            var offices = game.ConditionAnalytics(scope);
            Check(tower is { Demand: 17, Supply: 16, Served: 16 } && offices is { Demand: 16, Supply: 16, Served: 15 }
                && offices.UtilityTrend[8].Value == 100d * 15 / 16 && offices.Rooms.All(r => r.Supplied == game.HasUtilities(r.RoomId)),
                "Scope reallocated shared capacity or miscounted utility coverage.");
            Check(offices.Alerts.Single(a => a.Tab == "Utilities" && a.RoomId == last).Severity == "Critical",
                "A shortage was not attributed to the actual unserved room.");
            long plant = Build(game, "utility-room", 90, 0);
            Check(game.ConditionAnalytics(scope) is { Served: 16, Alerts.Length: 0 } && game.AnalyticsAlerts.Count == 0,
                "The paused plant placement left a stale shortage.");
            game.Advance(60);
            Check(game.UtilityCapacity == 16 + game.Rules.For("utility-room")!.Capacity &&
                game.ConditionAnalytics(scope) is { Served: 16, Alerts.Length: 0 } && game.HasUtilities(last),
                "Operating plant did not resolve the shortage.");
            Succeed(game.SetStaff(plant, 0));
            Check(game.UtilityCapacity == 16 && !game.HasUtilities(last), "An unstaffed plant still supplied rooms.");
        });

        test("Condition analytics: live bank fault stays unique through save and clears on recovery", () =>
        {
            var (game, _) = TenantTower("office");
            Succeed(game.Transport.SetBankOutOfService(1, true));
            game.Advance(60);
            var outage = game.AnalyticsAlerts.Single(a => a.BankId == 1);
            Check(outage is { Tab: "Traffic", Severity: "Critical", FirstTick: 60 } &&
                game.ConditionAnalytics(new()).Alerts.SequenceEqual(game.AnalyticsAlerts), "Alert inventory disagrees with active alerts.");
            Check(game.ConditionAnalytics(new(1)).Alerts.Single(a => a.BankId == 1) == outage with { Floor = 1 }
                && game.ConditionAnalytics(new(1, "Office")).Alerts.All(a => a.BankId == null),
                "Shared bank did not follow its served floors or leaked into facility-only alerts.");
            game.Advance(120);
            var resumed = Restore(game);
            Check(resumed.AnalyticsAlerts.Single(a => a.BankId == 1) == outage &&
                resumed.AnalyticsAlerts.Select(a => a.Id).Distinct().Count() == resumed.AnalyticsAlerts.Count,
                "Persistent outage was duplicated or restarted.");
            Succeed(resumed.Transport.SetBankOutOfService(1, false));
            resumed.Advance(60);
            Check(!resumed.AnalyticsAlerts.Any(a => a.BankId == 1), "Bank recovery left an active outage.");
        });

        test("Condition analytics: blocked work uses the active job and a restored route clears the blocker", () =>
        {
            var (game, office, _) = ServiceFixture(elevator: false);
            Until(game, () => game.ServiceTaskForRoom(office) is { Status: ServiceTaskStatus.Blocked } task && task.Reason.Contains("route"),
                1200, "Service fixture did not produce a blocked route.");
            game.Advance(game.Rules.Management.ServiceRetrySeconds);
            var scope = new AnalyticsScope(1, "Office");
            var blocked = game.ConditionAnalytics(scope);
            var job = game.ServiceTaskForRoom(office)!;
            Check(blocked is { Blocked: 1, Backlog: 1 } && blocked.Rooms.Single().Task == job &&
                blocked.Alerts.Single(a => a.Tab == "Utilities").Evidence == job.Reason, "Duplicate or missing service blocker.");
            Succeed(game.Transport.InstallBank(new BankDefinition(1, 27, 0, 1, [0, 1], ServiceOnly: true), Rules.ElevatorCostMinor));
            Until(game, () => game.ServiceTaskForRoom(office)?.Status == ServiceTaskStatus.InProgress, 3600, "Worker failed to arrive.");
            Check(game.ConditionAnalytics(scope) is { Blocked: 0, Backlog: 1 }, "Work in progress was hidden or counted as blocked.");
        });

        test("Condition analytics: midnight history, old saves and damaged observations", () =>
        {
            var game = NewGame();
            Build(game, "lobby", 0, 0);
            game.Advance(86400 - game.ClockOriginSeconds - 1);
            var before = Restore(game);
            game.Step();
            before.Step();
            Check(before.Serialize() == game.Serialize() && Restore(before).Serialize() == game.Serialize(),
                "Saving around midnight changed history.");
            var previous = game.ConditionAnalytics(new(Days: 1));
            var week = game.ConditionAnalytics(new(Days: 7));
            var today = game.ConditionAnalytics(new());
            Check(previous.SatisfactionTrend.Count(p => p.Value.HasValue) == 16 &&
                week.SatisfactionTrend.Count(p => p.Value.HasValue) == 1 &&
                week.SatisfactionTrend[^1].Value == previous.SatisfactionTrend.Average(p => p.Value) &&
                today.UtilityTrend[0].Value == 100 && today.UtilityTrend.Skip(1).All(p => p.Value == null),
                "Observed room-hours changed period, disappeared or appeared twice.");
            var save = JsonNode.Parse(game.Serialize())!.AsObject();
            save["analytics"]!["conditions"]!["hours"]![0]!["groups"]![0]!["scoreSum"] = -1;
            try
            {
                GameSession.Deserialize(Catalog, Rules, Locations, save.ToJsonString());
                throw new InvalidOperationException("Accepted impossible negative satisfaction.");
            }
            catch (SaveValidationException) { }
            save.Remove("analytics");
            var old = GameSession.Deserialize(Catalog, Rules, Locations, save.ToJsonString());
            var legacy = old.ConditionAnalytics(new(Days: 30));
            Check(legacy.SinceTick == game.Tick && legacy.SatisfactionTrend.All(p => p.Value == null),
                "A legacy tower acquired invented history.");
            old.Advance(3600);
            var resumed = Restore(old).ConditionAnalytics(new());
            Check(resumed.UtilityTrend[0].Value == null && resumed.UtilityTrend[1].Value == 100,
                "The first observed legacy hour did not survive load.");
        });
        test("Condition analytics: prolonged waits track the boarding stop and expire when the queue drains", () =>
        {
            var game = OfficeCommuteScenario.Create(Catalog, Rules, Locations, officeCount: 6, elevatorCapacity: 1);
            game.Advance(300);
            Until(game, () => game.Tick % 60 == 0 && game.AnalyticsAlerts.Any(a => a.BankId.HasValue), 900,
                "The prolonged queue never generated an alert.");
            var issue = game.AnalyticsAlerts.Single(a => a.BankId.HasValue);
            Check(issue is { Floor: 0, BankId: OfficeCommuteScenario.BankId, Severity: "Warning", Tab: "Traffic" } &&
                game.TrafficAnalytics(new(0)).LongestWait >= game.Rules.Management.TravelComfortSeconds &&
                !game.ConditionAnalytics(new(3)).Alerts.Any(a => a.BankId.HasValue), "Queue alert was assigned to the destination.");
            var resumed = Restore(game);
            Check(resumed.AnalyticsAlerts.Single(a => a.BankId.HasValue) == issue, "The active queue lost its identity on load.");
            Until(resumed, () => resumed.Transport.Metrics.Waiting == 0, 3600, "The hall queue never drained.");
            Check(!resumed.AnalyticsAlerts.Any(a => a.BankId.HasValue), "The empty hall still reported a long wait.");
        });

        test("Condition analytics: a full month retains bounded dates after demolition", () =>
        {
            var game = NewGame();
            Build(game, "lobby", 0, 0);
            game.Advance(2 * 86400 - game.ClockOriginSeconds);
            long room = Build(game, "office", 6, 0);
            game.Advance(3600);
            double observed = game.DemandFor(room).Satisfaction;
            Succeed(game.DemolishRoom(room, game.QuoteDemolition(room)));
            game.Advance(29 * 86400);
            var history = game.CaptureSnapshot().Analytics!.Conditions;
            var past = Restore(game).ConditionAnalytics(new(0, "Office", 30));
            Check(history.Days.Length == 30 && history.Days[0].Index == 2 && history.Hours.Length == 26 &&
                past.Rooms.Length == 0 && past.SatisfactionTrend.Count(p => p.Value.HasValue) == 1 &&
                past.SatisfactionTrend[1].Value == observed && past.UtilityTrend[1].Value == 100,
                "History exceeded its bounds or demolition erased the previous room observation.");
        });

    }
}
