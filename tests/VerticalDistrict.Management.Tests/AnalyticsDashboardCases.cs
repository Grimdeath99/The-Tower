using System.Text.Json;
using VerticalDistrict.Core.Simulation;

public static partial class Program
{
    private static void RegisterDashboardAnalytics(Action<string, Action> test)
    {
        test("Dashboard analytics: agreements, hotel stays and people inside follow distinct life cycles", () =>
        {
            var game = InhabitedScenario.Create(Catalog, Rules, Locations);
            var start = game.ReadAnalytics(new());
            Check(start.Inventory.Length == 4 && start.Inventory.All(r => r.Occupied == 0) &&
                start.Inventory.Single(r => r.Model == "Hotel") == new InventoryRatio("Hotel", 0, 2, 2),
                "Unoccupied rooms or ready hotel inventory are incorrect.");
            game.Advance(18 * 3600 - game.ClockOriginSeconds);
            var pending = game.ReadAnalytics(new());
            Check(game.Ownerships.Single().Status == CondoOwnershipStatus.PendingSale &&
                pending.Inventory.Single(r => r.Model == "Condo") == new InventoryRatio("Condo", 0, 1),
                "A pending purchase counted as a sale or removed a unit from the denominator.");
            game.Advance(5 * 3600);
            var evening = game.ReadAnalytics(new());
            var inventory = evening.Inventory.ToDictionary(r => r.Model);
            Check(inventory["Office"] == new InventoryRatio("Office", 1, 1)
                && inventory["Home"] == new InventoryRatio("Home", 1, 1)
                && inventory["Condo"] == new InventoryRatio("Condo", 1, 1)
                && inventory["Hotel"] == new InventoryRatio("Hotel", 2, 2, 0), "Unit ratios miscounted agreements or stays.");
            Check(game.People.All(p => p.Role != "Worker") && evening.Inside == game.People.Count &&
                evening.Registered == game.Tenants.Sum(t => t.MemberIds.Length) + game.Ownerships.Single().ResidentIds.Length &&
                evening.Inside != evening.Registered, "Offsite employees inflated the population inside the tower.");
            Check(evening.Floors.Single(f => f.Floor == 2) is { Model: "Mixed", Inventory: null },
                "The floor blended office leases with hotel bookings.");

            game.Advance(3600);
            var saved = game.Serialize();
            var scope = new AnalyticsScope(2, "Office", 1);
            var office = game.ReadAnalytics(scope);
            var suite = game.World.Rooms.Single(r => r.DefinitionId == "office");
            var boarding = office.Traffic.Floors.Single(f => f.Floor == 2);
            Check(office.Tick == game.Tick && office.Scope == scope && office.Floors.Single().Inventory == inventory["Office"]
                && office.Inventory.Single() == inventory["Office"] && office.Conditions.Rooms.Single().RoomId == suite.Id
                && office.Finance.Transactions.Count > 0 && office.Finance.Transactions.All(t => t.Day == 1 && t.RoomId == suite.Id)
                && office.Traffic.Samples == boarding.Samples && office.Traffic.AverageWait == boarding.AverageWait,
                "The snapshot mixed floors, categories or reporting periods.");
            var report = JsonSerializer.Serialize(office);
            Check(JsonSerializer.Serialize(game.ReadAnalytics(scope)) == report && game.Serialize() == saved,
                "A second paused inspection added samples or changed the district.");
            Check(JsonSerializer.Serialize(Restore(game).ReadAnalytics(scope)) == report,
                "Reloading changed the scoped report at the same tick.");
        });

        test("Dashboard analytics: closing vacant units changes eligible inventory without advancing the clock", () =>
        {
            var game = InhabitedScenario.Create(Catalog, Rules, Locations);
            var units = game.World.Rooms.Where(r => r.DefinitionId is "studio" or "office" or "condo" or "hotel-room").ToArray();
            var vacant = game.ReadAnalytics(new());
            Check(vacant.Inventory.Sum(r => r.Total) == units.Length, "Vacant units were excluded outside business hours.");
            foreach (var unit in units) Succeed(game.SetOpen(unit.Id, false));
            var closed = game.ReadAnalytics(new());
            Check(closed.Inventory.All(r => r.Total == 0 && r.Percent == null && r.Ready == 0),
                "Unavailable units counted as rentable or ready.");
            foreach (var unit in units) Succeed(game.SetOpen(unit.Id, true));
            var reopened = game.ReadAnalytics(new());
            Check(reopened.Tick == vacant.Tick && reopened.Inventory.SequenceEqual(vacant.Inventory) &&
                reopened.Conditions.SatisfactionTrend.SequenceEqual(vacant.Conditions.SatisfactionTrend),
                "Paused changes either generated history or failed to update inventory.");
        });

        test("Dashboard analytics: every slab, including basement levels and tall-lobby voids, is addressable", () =>
        {
            var game = new GameSession(Catalog, Rules, Locations, sandbox: true);
            Succeed(game.BuildLobby(0, 8, 14, 3));
            Check(game.ReadAnalytics(new()).Floors.Single().Floor == 0, "A tall lobby invented two walkable floors.");
            for (int level = 1; level <= 2; level++) Succeed(game.BuildFloorSpan(level, 0, 8));
            for (int level = 3; level <= 249; level++) Succeed(game.BuildFloorSpan(level, 8, 14));
            for (int level = -1; level >= -10; level--) Succeed(game.BuildFloorSpan(level, 8, 14));
            var report = game.ReadAnalytics(new());
            Check(report.Floors.Select(f => f.Floor).SequenceEqual(Enumerable.Range(-10, 260).Reverse()),
                "Floor ordering skipped a level or sorted basements lexically.");
            Check(report.Floors.Sum(f => f.Rooms.Length) == 1 && report.Floors.Single(f => f.Floor == 0).Rooms.Length == 1 &&
                report.Floors.Where(f => f.Floor is 1 or 2).All(f => f.Rooms.Length == 0 && f.Inventory == null) &&
                report.Inventory.All(i => i.Total == 0 && i.Percent == null), "Voids created extra inventory or occupancy.");
            foreach (var level in new[] { -10, -1, 0, 2, 249 })
                Check(game.ReadAnalytics(new(Floor: level)).Floors.Single().Floor == level, "A valid slab disappeared when filtered.");
        });

        test("Dashboard analytics: percentage points and relative change respect missing and zero baselines", () =>
        {
            var prior = new InventoryRatio("Home", 9, 10);
            var current = new InventoryRatio("Home", 46, 50);
            Check(TowerReport.PercentagePoints(current, prior) == 2 && TowerReport.RelativeChange(92, 90) is > 2.22 and < 2.23,
                "Moving from 90 to 92 percent should give two percentage points.");
            Check(TowerReport.PercentagePoints(current, new("Home", 0, 0)) == null &&
                TowerReport.PercentagePoints(current, new("Hotel", 1, 2)) == null &&
                TowerReport.RelativeChange(20, 0) == null && TowerReport.RelativeChange(-50, -100) == 50,
                "Missing, incompatible or negative baselines produced misleading comparisons.");
            Check(TowerReport.Load(5, 0) == null && TowerReport.Load(0, 0) == null &&
                TowerReport.Load(0, 5) == 0 && TowerReport.Load(6, 5) == 120,
                "Power load invented a zero-supply ratio or hid overload above 100 percent.");
        });
    }
}
