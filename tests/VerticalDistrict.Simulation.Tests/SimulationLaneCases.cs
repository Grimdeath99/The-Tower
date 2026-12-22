using System.Diagnostics;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;

internal sealed class SimulationLaneCases(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
{
    internal void Register(List<(string Name, Action Test)> cases)
    {
        cases.Add(("Threading: adaptive worker limits and no nested fan-out", Budget));
        cases.Add(("Threading: slow job, command race, stale load, pause and retained time", Races));
        cases.Add(("Threading: failure recovers on the serial clock", Failure));
        foreach (int count in new[] { 1, 2, 4 })
            cases.Add(($"Threading: {count} workers, replay with quick save, closure and removal", () => Replay(count)));
        cases.Add(("Threading: populated tower commutes, utility outage and recovery", District));
        cases.Add(("Threading: 128 clients and two independent utility networks", Utilities));
    }

    private static void Check(bool success, string detail)
    {
        if (!success) throw new InvalidOperationException(detail);
    }
    private static void Must(CommandResult result) => Check(result.Success, result.Message);

    private static void Budget()
    {
        Check(WorkerBudget.ForProcessors(1) == default, "single processor should stay serial");
        for (int count = 1; count <= 128; count++)
        {
            var b = WorkerBudget.ForProcessors(count);
            int limit = Math.Max(1, count / 2);
            Check(b.Simulation <= 12 && b.Reports is >= 0 and <= 4, "unbounded worker count");
            Check((b.Simulation > 0) == (limit > 1), "serial cutoff");
            Check(b.Simulation + b.Reports + 1 + (limit >= 3 ? 1 : 0) <= limit, "exceeded half the CPU");
            if (count > 64) continue;
            ulong allowed = ulong.MaxValue >> (64 - count);
            ulong selected = WorkerBudget.SelectProcessors(allowed, limit);
            Check(System.Numerics.BitOperations.PopCount(selected) == limit && (selected & ~allowed) == 0, "wrong CPU mask");
        }
        Check(WorkerBudget.SelectProcessors(0b11010010, 2) == 0b01000010, "restricted processor mask");
        try
        {
            TowerWorkers.SetBudget(4);
            var results = new int[501];
            TowerWorkers.For(results.Length, i => { Check(TowerWorkers.Count == 1, "nested fan-out"); results[i]++; });
            Check(results.All(n => n == 1) && TowerWorkers.Count == 4, "duplicate or missing partition");
        }
        finally { TowerWorkers.SetBudget(1); }
    }

    private static GameSession Drain(SimulationLane lane, GameSession game)
    {
        var watch = Stopwatch.StartNew();
        while (lane.Pending)
        {
            game = lane.Advance(game, 0);
            if (watch.Elapsed.TotalSeconds > 20) throw new TimeoutException("Simulation worker stalled");
            Thread.Yield();
        }
        return game;
    }

    private void Races()
    {
        var clock = new FixedStepRunner(rules);
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        int thread = 0;
        using var lane = new SimulationLane(clock, new WorkerBudget(2, 0))
        {
            BeforeBatch = () =>
            {
                thread = Environment.CurrentManagedThreadId;
                started.Set();
                if (!release.Wait(TimeSpan.FromSeconds(5))) throw new TimeoutException("test barrier timed out");
            }
        };
        var game = new GameSession(catalog, rules, locations, sandbox: true);
        game = lane.Advance(game, .5);
        Check(started.Wait(TimeSpan.FromSeconds(3)) && thread != Environment.CurrentManagedThreadId, "not a worker");
        Must(lane.Command(game).BuildLobby(0, 0, 6, 1));
        var first = lane.LastCommand;
        Must(lane.Command(game).BuildFloorSpan(1, 0, 12));
        Check(lane.LastCommand == first with { Sequence = first.Sequence + 1 }, "unordered same tick commands");
        var expected = game.Serialize();
        clock.SetSpeed(0);
        for (int i = 0; i < 50; ++i) game = lane.Advance(game, 30);
        Check(clock.BacklogSeconds == 30 && game.Serialize() == expected, "pause changed the tower");
        release.Set();
        clock.SetSpeed(2);
        game = Drain(lane, lane.Advance(game, .25));
        var original = GameSession.Deserialize(catalog, rules, locations, expected);
        original.Advance(60);
        Check(lane.DiscardedBatches == 1 && game.Serialize() == original.Serialize() && clock.BacklogSeconds == 0,
            "an obsolete batch undid a build, charged twice or discarded elapsed time");
        release.Reset();
        started.Reset();
        game = lane.Advance(game, .4);
        Check(started.Wait(TimeSpan.FromSeconds(3)), "second barrier");
        var replacement = new GameSession(catalog, rules, locations, "osaka");
        expected = replacement.Serialize();
        lane.ReplaceWorld();
        release.Set();
        replacement = Drain(lane, replacement);
        Check(lane.DiscardedBatches == 2 && replacement.Serialize() == expected && clock.BacklogSeconds == 0,
            "previous tower leaked into new state");
        Check(lane.Failure == null, lane.Failure ?? "");
    }

    private void Failure()
    {
        var clock = new FixedStepRunner(rules);
        using var lane = new SimulationLane(clock, new WorkerBudget(1, 0))
            { BeforeBatch = () => throw new InvalidOperationException("test failure") };
        var game = new GameSession(catalog, rules, locations);
        game = Drain(lane, lane.Advance(game, 1));
        Check(!lane.Threaded && lane.Failure == "test failure" && game.Tick == 0, "partial publication");
        game = lane.Advance(game, 0);
        Check(game.Tick == 60 && clock.BacklogSeconds == 0, "failed work lost time");
    }

    private void Replay(int workers)
    {
        var game = new GameSession(catalog, rules, locations, sandbox: true);
        var original = new GameSession(catalog, rules, locations, sandbox: true);
        var clock = new FixedStepRunner(rules);
        using var lane = new SimulationLane(clock, new WorkerBudget(workers, 0));
        void Edit(Func<GameSession, CommandResult> edit)
        {
            Must(edit(original));
            Must(edit(lane.Command(game)));
        }
        void Steps(int count, int speed = 4)
        {
            clock.SetSpeed(speed);
            game = Drain(lane, lane.Advance(game, count / (double)(speed * rules.GameSecondsPerRealSecond)));
            original.Advance(count);
            Check(lane.Failure == null && original.Serialize() == game.Serialize(),
                $"Diverged at {original.Tick} with {workers} workers. {lane.Failure}");
        }
        Edit(g => g.BuildLobby(0, 6, 18, 1));
        for (int f = 1; f <= 28; f++)
        {
            Edit(g => g.BuildFloorSpan(f, 6, 26));
            Edit(g => g.BuildFloorSpan(f, 34, 54));
        }
        Edit(g => g.Transport.InstallBank(new(1, 12, 0, 25, [0, 25], TypeId: "express"), rules.ElevatorCostMinor));
        Edit(g => g.Transport.InstallBank(new(2, 45, 25, 28, [25, 28]), rules.ElevatorCostMinor));
        Edit(g => g.BuildSkyLobby(25, 18, 26, 3));
        Edit(g => g.BuildSkyLobby(25, 34, 42, 2));
        Steps(catalog.SkyRates.LobbyWorkTicks, 1);
        Edit(g => g.BuildSkybridge(25, 25, 34));
        Steps(catalog.SkyRates.BridgeWorkTicks, 2);
        Edit(g => g.BuildRoom("office", 48, 28));
        var bridge = game.World.SkyAt(28, 25)!.Id;
        int n = 0;
        while (original.SkyPeople(bridge) == 0 && n < 3600) { original.Step(); n++; }
        Check(n < 3600, "no active crossing");
        game = Drain(lane, lane.Advance(game, n / (2d * rules.GameSecondsPerRealSecond)));
        Check(original.Serialize() == game.Serialize(), "different crossing or queue");
        var temp = Directory.CreateTempSubdirectory("district-thread-");
        try
        {
            var files = new SaveLibrary(temp.FullName, Path.Combine(temp.FullName, "legacy"), catalog, rules, locations);
            var entry = files.Quick(game.CaptureSnapshot(), Guid.NewGuid().ToString("N"), 4);
            var before = original.Serialize();
            Steps(10);
            game = files.Load(entry).Game;
            lane.ReplaceWorld();
            original = GameSession.Deserialize(catalog, rules, locations, before);
            Check(original.Serialize() == game.Serialize(), "different quick save");
            Check(game.SkyPeople(bridge) > 0, "lost active crossing");
            Edit(g => g.World.SetSkyClosed(bridge, true));
            Edit(g => g.RequestSkyRemoval(bridge));
            Steps(120);
            Check(game.World.SkyById(bridge) == null, "pending bridge never cleared");
            Steps(80);
        }
        finally { temp.Delete(true); }
    }

    private void Utilities()
    {
        var reference = new GameSession(catalog, rules, locations, sandbox: true);
        Must(reference.BuildLobby(0, 0, 8, 1));
        for (int level = 1; level <= 16; ++level)
        {
            Must(reference.BuildFloorSpan(level, 0, 56));
            Must(reference.BuildFloorSpan(level, 64, 80));
            for (int i = 0; i < 8; ++i)
                Must(reference.BuildRoom("cafe", i * catalog.Get("cafe").Width, level));
        }
        var left = reference.BuildRoom("battery-bank", 52, 1);
        var right = reference.BuildRoom("battery-bank", 68, 1);
        Must(left);
        Must(right);
        Check(reference.UtilityInfo(left.EntityId!.Value)!.Zone != reference.UtilityInfo(right.EntityId!.Value)!.Zone,
            "expected independent networks");
        var game = reference.ForkForSimulation();
        var clock = new FixedStepRunner(rules);
        using var lane = new SimulationLane(clock, new WorkerBudget(4, 0));
        foreach (bool online in new[] { true, false, true })
        {
            Must(reference.SetUtilitySupply("Grid", online));
            Must(lane.Command(game).SetUtilitySupply("Grid", online));
            game = Drain(lane, lane.Advance(game, 2));
            reference.Advance(120);
            Check(lane.Failure == null && reference.Serialize() == game.Serialize(),
                $"Network balances or inventory diverged at {game.Tick}. {lane.Failure}");
        }
    }

    private void District()
    {
        var original = OperatingExampleScenario.Create(catalog, rules, locations, floorCount: 20);
        var game = GameSession.Deserialize(catalog, rules, locations, original.Serialize());
        var clock = new FixedStepRunner(rules);
        using var lane = new SimulationLane(clock, new WorkerBudget(4, 0));
        clock.SetSpeed(4);
        for (int interval = 0; interval < 8; ++interval)
        {
            if (interval == 2 || interval == 5)
            {
                Must(original.SetUtilitySupply("Grid", interval == 5));
                Must(lane.Command(game).SetUtilitySupply("Grid", interval == 5));
            }
            game = Drain(lane, lane.Advance(game, .5));
            original.Advance(120);
            Check(lane.Failure == null && original.Serialize() == game.Serialize(), $"district tick {original.Tick} {lane.Failure}");
        }
    }
}
