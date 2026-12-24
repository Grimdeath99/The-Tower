using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;

internal sealed class PoolCases(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
{
    internal void Register(List<(string Name, Action Test)> cases)
    {
        cases.Add(("Threading pool: FIFO and deferred capacity changes", Fifo));
        cases.Add(("Threading pool: failed partitions drain before recovery", Partitions));
        cases.Add(("Threading pool: in-flight save, queued report and focus loss", Mixed));
        cases.Add(("Threading pool: live worker to serial and back preserves all debt", ZeroBoundary));
        cases.Add(("Threading pool: growth, external load and recovery match every serial tick", Replay));
    }

    private static void Check(bool success, string detail)
    {
        if (!success) throw new InvalidOperationException(detail);
    }

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private static void Wait(ManualResetEventSlim gate) => Check(gate.Wait(Timeout), "Barrier timed out.");

    internal static GameSession Drain(SimulationLane lane, GameSession game)
    {
        Check(SpinWait.SpinUntil(() =>
        {
            game = lane.Advance(game, 0);
            return !lane.Pending;
        }, Timeout), "Simulation stalled.");
        Check(lane.Failure == null, lane.Failure ?? "");
        return game;
    }

    private static void Fifo()
    {
        using var start = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var pool = new TowerWorkerPool(1, 3);
        var head = pool.Submit(() => { start.Set(); Wait(release); return 0; });
        var seen = new List<int>();
        Task<int>[] items;
        try
        {
            Wait(start);
            items = Enumerable.Range(1, 40).Select(i => pool.Submit(() =>
            {
                Check(pool.Applied == 1 && TowerWorkers.Count == 1, "Early resize or non-serial leaf.");
                seen.Add(i);
                return i;
            })).ToArray();
            pool.RequestWidth(0);
            pool.RequestWidth(99);
            Check(pool.Metrics == new WorkerMetrics(1, 3, 1, 40, 3), "Incorrect pending width or queue depth.");
            Check(pool.TryCoordinate(() => { }) == null, "A world batch prolonged a pending resize.");
        }
        finally { release.Set(); }
        head.GetAwaiter().GetResult();
        Check(Task.WhenAll(items).Wait(Timeout), "FIFO did not drain.");
        Check(pool.Metrics == new WorkerMetrics(3, 3, 0, 0, 3) && seen.SequenceEqual(Enumerable.Range(1, 40)),
            "A newer request was lost or jobs ran out of order.");
        using var serial = new TowerWorkerPool(0, 0);
        serial.RequestWidth(8);
        var leaf = serial.Submit(() => Environment.CurrentManagedThreadId);
        Check(serial.Applied == 0 && leaf.IsCompletedSuccessfully && leaf.Result == Environment.CurrentManagedThreadId,
            "Serial host used a hidden worker.");
    }

    private static void Partitions()
    {
        using var ready = new CountdownEvent(3);
        using var release = new ManualResetEventSlim();
        using var pool = new TowerWorkerPool(3);
        var owners = new int[3];
        var job = pool.TryCoordinate(() => TowerWorkers.For(3, i =>
        {
            Check(TowerWorkers.Count == 1, "Nested work permitted.");
            owners[i] = Environment.CurrentManagedThreadId;
            ready.Signal();
            if (i == 0) throw new InvalidOperationException("Failed partition");
            Wait(release);
        }, minimumBatch: 1))!;
        try
        {
            Check(ready.Wait(Timeout), "Missing partition.");
            Check(!job.IsCompleted && pool.Metrics.Running == 3 && owners.Distinct().Count() == 3,
                "Coordinator did not join its children or exceeded the shared width.");
            Check(pool.TryCoordinate(() => { }) == null, "Two concurrent coordinators.");
            pool.RequestWidth(1);
        }
        finally { release.Set(); }
        try { job.GetAwaiter().GetResult(); throw new Exception("Missing exception."); }
        catch (InvalidOperationException ex) when (ex.Message == "Failed partition") { }
        Check(pool.Applied == 1 && pool.TryCoordinate(() => TowerWorkers.Count)!.Result == 1,
            "Worker context leaked after a failed batch.");
    }

    private void Mixed()
    {
        var game = OfficeCommuteScenario.Create(catalog, rules, locations);
        for (int i = 0; i < 900 && game.Transport.Metrics.Riding == 0; ++i) game.Step();
        Check(game.Transport.Metrics.Riding > 0, "Test needs a rider.");
        var state = game.Serialize();
        var checkpoint = game.CaptureSnapshot();
        var temp = Directory.CreateTempSubdirectory("district-mixed-");
        try
        {
            var library = new SaveLibrary(temp.FullName, Path.Combine(temp.FullName, "legacy"), catalog, rules, locations);
            using var batchStarted = new ManualResetEventSlim();
            using var fileStarted = new ManualResetEventSlim();
            using var releaseBatch = new ManualResetEventSlim();
            using var releaseFile = new ManualResetEventSlim();
            using var pool = new TowerWorkerPool(2);
            using var reports = new FloorReports();
            using var lane = new SimulationLane(new FixedStepRunner(rules), pool)
            {
                BeforeBatch = () => { batchStarted.Set(); Wait(releaseBatch); }
            };
            game = lane.Advance(game, .1);
            var save = pool.Submit(() =>
            {
                fileStarted.Set();
                Wait(releaseFile);
                return library.Quick(checkpoint, Guid.NewGuid().ToString("N"), 1);
            });
            try
            {
                Wait(batchStarted);
                Wait(fileStarted);
                Check(reports.Submit([new(1, [new(5, 6, 1, 20, 2, 1, 500)])], game.Tick, lane.Generation, pool),
                    "Report submission rejected.");
                var background = new CpuPolicy(8).Configure(new CpuSettings(), focused: false);
                pool.RequestWidth(background.Target);
                Check(pool.Metrics is { Applied: 2, Target: 1, Running: 2, Queued: 1 } &&
                    reports.Take(lane.Generation) == null && lane.PendingSteps == 6, "Unexpected focus transition.");
                releaseFile.Set();
                var item = save.GetAwaiter().GetResult();
                FloorReport? report = null;
                Check(SpinWait.SpinUntil(() => (report = reports.Take(lane.Generation)) != null, Timeout) &&
                    report!.Tick == game.Tick && report.Totals.RevenueCents == 500, "Missing queued report.");
                Check(pool.Applied == 2 && library.Load(item).Game.Serialize() == state, "Rider save changed.");
            }
            finally { releaseFile.Set(); releaseBatch.Set(); }
            game = Drain(lane, game);
            var reference = GameSession.Deserialize(catalog, rules, locations, state);
            reference.Advance(6);
            Check(pool.Applied == 1 && game.Serialize() == reference.Serialize(), "Focus loss changed world state.");
        }
        finally { temp.Delete(true); }
    }

    private void ZeroBoundary()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var pool = new TowerWorkerPool(3);
        var clock = new FixedStepRunner(rules);
        using var lane = new SimulationLane(clock, pool)
        {
            BeforeBatch = () => { entered.Set(); Wait(release); }
        };
        var original = OperatingExampleScenario.Create(catalog, rules, locations, floorCount: 20);
        var game = original.ForkForSimulation();
        game = lane.Advance(game, 1);
        try
        {
            Wait(entered);
            pool.RequestWidth(0);
            Check(pool.Applied == 3 && lane.PendingSteps > 0, "Batch retired prematurely.");
        }
        finally { release.Set(); }
        game = Drain(lane, game);
        Check(!lane.Threaded && clock.BacklogSeconds == 0 && lane.PendingSteps == 0, "Debt stranded after resize.");
        game = lane.Advance(game, .5);
        pool.RequestWidth(4);
        game = Drain(lane, lane.Advance(game, .25));
        original.Advance(105);
        Check(game.Serialize() == original.Serialize() && lane.LastBatchSteps == 15 &&
            lane.LastBatchSpeed == 1 && lane.LastElapsedMilliseconds >= lane.LastJobMilliseconds &&
            lane.LastSubmissionMilliseconds >= 0, "A stale continuation replaced serial progress.");
    }

    private void Replay()
    {
        var original = OperatingExampleScenario.Create(catalog, rules, locations, floorCount: 20);
        original.Advance(480);
        var game = original.ForkForSimulation();
        var policy = new CpuPolicy(12);
        using var pool = new TowerWorkerPool(policy.Status.Target);
        using var lane = new SimulationLane(new FixedStepRunner(rules), pool);
        for (int i = 0; i < 24; ++i)
        {
            var decision = policy.Sample(new CpuDemand(500, .9, 0), i is >= 9 and < 13 ? 1 : 0);
            pool.RequestWidth(decision.Target);
            if (i == 8 || i == 23) Check(pool.Applied == 5, "Did not grow to available ceiling.");
            if (i == 9) Check(pool.Applied == 1, "Did not yield under pressure.");
            game = Drain(lane, lane.Advance(game, 1d / rules.GameSecondsPerRealSecond));
            original.Step();
            Check(game.Serialize() == original.Serialize() && lane.LastBatchSteps == 1,
                $"CPU change altered tick {original.Tick}.");
        }
    }
}
