using System.Collections.Immutable;
using VerticalDistrict.Core.Simulation;

public static partial class Program
{
    private static FloorReport AwaitFloorReport(FloorReports jobs, long generation)
    {
        FloorReport? result = null;
        Check(SpinWait.SpinUntil(() => (result = jobs.Take(generation)) != null, TimeSpan.FromSeconds(10)),
            "No floor report completed.");
        return result!;
    }

    private static void RegisterFloorReports(Action<string, Action> test)
    {
        foreach (int levels in new[] { 20, 100, 250 })
        foreach (int workers in new[] { 0, 1, 2, 4 })
            test($"Floor reports: {levels} floors x 64 rooms, {workers} workers", () =>
            {
                var samples = Enumerable.Range(0, levels).Select(i => new FloorSample(i - 10,
                    Enumerable.Range(0, 64).Select(j => new RoomCounters(j, 64, j % 4, 1000 + i,
                        (long)(64 - j) * 2, 2, 1_000_000_000L + i)).ToImmutableArray())).ToImmutableArray();
                using var pool = new TowerWorkerPool(workers);
                using var jobs = new FloorReports();
                Check(jobs.Submit(samples, 35, 18, pool), "Submission rejected.");
                Check(!jobs.Submit(samples, 36, 18, pool), "Unconsumed report overwritten.");
                var result = AwaitFloorReport(jobs, 18);
                Check(!jobs.Pending && jobs.Take(18) == null && result.Tick == 35 && result.Generation == 18 &&
                    result.Floors.Length == levels, "Completion metadata incorrect or consumed twice.");
                for (int i = 0; i < levels; i++)
                {
                    var floor = result.Floors[levels - i - 1];
                    Check(floor.Level == i - 10 && floor.Totals ==
                        new RoomCounters(2016, 4096, 96, 64 * (1000 + i), 4160, 128, 64 * (1_000_000_000L + i)),
                        "Incorrect level order or room aggregation.");
                }
                long delta = 64L * levels * (levels - 1) / 2;
                Check(result.Totals == new RoomCounters(2016 * levels, 4096 * levels, 96 * levels,
                    64000L * levels + delta, 4160 * levels, 128 * levels, 64_000_000_000L * levels + delta),
                    "Tower totals disagree with analytic fixture.");
            });

        test("Floor reports: wings, basements, zero denominators and weighted percentages", () =>
        {
            using var pool = new TowerWorkerPool(4);
            using var jobs = new FloorReports();
            var sample = new RoomCounters(24, 26, 3, 7600, 2088, 24, 1280000);
            jobs.Submit([new(25, [sample]), new(-2, []), new(1, [new(1, 1, 0, 0, 12, 1, 20)]),
                new(25, [sample])], 15, 3, pool);
            var report = AwaitFloorReport(jobs, 3);
            Check(report.Floors.Length == 3 && report.Floors[0].Totals ==
                new RoomCounters(48, 52, 6, 15200, 4176, 48, 2560000), "Split wings were not combined.");
            Check(report.Floors[0].Totals.OccupancyPercent is > 92.30 and < 92.31 &&
                report.Floors[0].Totals.SatisfactionPercent == 87, "Reference ratios differ.");
            Check(report.Floors[^1] is { Level: -2, Totals: { OccupancyPercent: null, SatisfactionPercent: null } },
                "Empty basement reported sample values.");
            Check(report.Totals.OccupancyPercent == 4900d / 53 && report.Totals.SatisfactionPercent == 4188d / 49,
                "Percentages should pool underlying counts.");
        });

        test("Floor reports: failed samples, stale generations, shutdown and subsequent use", () =>
        {
            foreach (int workers in new[] { 0, 4 })
            {
                using var pool = new TowerWorkerPool(workers);
                using var jobs = new FloorReports();
                jobs.Submit([new(2, [new(-1, 1, 1, 1, 1, 1, 1)])], 1, 3, pool);
                try { AwaitFloorReport(jobs, 3); throw new Exception("Negative counter accepted."); }
                catch (InvalidDataException) { }
                jobs.Submit([new(1, [new(1, 1, 0, 0, 1, 1, long.MaxValue), new(1, 1, 0, 0, 1, 1, 1)])],
                    2, 3, pool);
                try { AwaitFloorReport(jobs, 3); throw new Exception("Overflow accepted."); }
                catch (OverflowException) { }
                jobs.Submit([new(-3, [])], 3, 3, pool);
                Check(SpinWait.SpinUntil(() =>
                {
                    Check(jobs.Take(4) == null, "Old tower report leaked into new tower.");
                    return !jobs.Pending;
                }, TimeSpan.FromSeconds(10)), "Stale result did not retire.");
                jobs.Submit([], 0, 4, pool);
                Check(AwaitFloorReport(jobs, 4).Floors.IsEmpty, "Empty tower inherited floors.");
                jobs.Submit([new(1, [])], 1, 4, pool);
                jobs.Dispose();
                Check(!jobs.Pending && !jobs.Submit([], 2, 4, pool), "Shutdown left the report lane open.");
            }
        });

        test("Floor reports: live room occupants, grids and scoped operating revenue match the session", () =>
        {
            var game = InhabitedScenario.Create(Catalog, Rules, Locations);
            game.Advance(3600);
            string original = game.Serialize();
            var source = game.ReadAnalytics(new());
            var samples = game.CaptureFloorSamples(source);
            var scoped = game.ReadAnalytics(new(2, "Office"));
            var office = game.CaptureFloorSamples(scoped);
            var suite = game.PresentationFor(scoped.Conditions.Rooms.Single().RoomId);
            Check(original == game.Serialize(), "Reporting mutated the district.");
            using var pool = new TowerWorkerPool(4);
            using var jobs = new FloorReports();
            jobs.Submit(samples, source.Tick, 1, pool);
            game.Advance(120);
            var report = AwaitFloorReport(jobs, 1);
            Check(report.Totals.RevenueCents > 0 && report.Totals.RevenueCents == source.Finance.OperatingRevenueMinor &&
                report.Totals.Ratings == source.Conditions.Rooms.Length &&
                report.Totals.SatisfactionPercent == source.Conditions.Satisfaction &&
                report.Totals.Watts > 0, "Room ratings, power or gross income disagree with the source tick.");
            pool.RequestWidth(0);
            jobs.Submit(office, scoped.Tick, 1, pool);
            var details = AwaitFloorReport(jobs, 1).Floors.Single();
            Check(details.Level == 2 && details.Totals.Present > 0 && details.Totals.Present == suite.VisitorsInside &&
                details.Totals.Capacity == suite.Capacity && details.Totals.Waiting == suite.OutsideQueue &&
                details.Totals.RevenueCents == scoped.Finance.OperatingRevenueMinor,
                "Office occupants or receipts leaked between floors, categories or ticks.");
            try { game.CaptureFloorSamples(source); throw new Exception("Mixed two simulation ticks."); }
            catch (InvalidOperationException) { }
        });

        test("Floor reports: a tall entrance contributes once at ground level", () =>
        {
            var game = new GameSession(Catalog, Rules, Locations, sandbox: true);
            Succeed(game.BuildLobby(0, 8, 14, 3));
            for (int level = 1; level <= 2; level++) Succeed(game.BuildFloorSpan(level, 0, 8));
            Succeed(game.BuildFloorSpan(-1, 8, 14));
            var floors = game.CaptureFloorSamples(game.ReadAnalytics(new()));
            Check(floors.Length == 4 && floors.Sum(f => f.Rooms.Length) == 1 &&
                floors.Single(f => f.Level == 0).Rooms.Length == 1, "Tall room counted on a void or basement.");
        });
    }
}
