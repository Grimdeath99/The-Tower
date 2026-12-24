using Godot;
using System.Diagnostics;
using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    // Paid floors and offices, two lift stages and a constrained interchange.
    private GameSession CommuterTower()
    {
        static void Build(CommandResult result)
        {
            if (!result.Success) throw new InvalidOperationException(result.Message);
        }
        var game = new GameSession(Catalog, _rules, _locations, sandbox: true);
        Build(game.BuildRoom("lobby", 0, 0));
        for (int level = 1; level < 250; ++level)
            Build(game.BuildFloorSpan(level, 0, ConstructionWorld.LegacyWidth));
        Build(game.BuildRoom("service-room", 6, 0));
        Build(game.BuildRoom("utility-room", 10, 0));
        Build(game.BuildRoom("lobby", 16, 124));
        for (int i = 0; i < 36; ++i) Build(game.BuildRoom("office", i % 4 * 5, 249 - i / 4));
        int[] stops = [124, .. Enumerable.Range(241, 9)];
        Build(game.Transport.InstallBank(new(1, 22, 0, 124, [0, 124], 16, 1, 2), _rules.ElevatorCostMinor));
        Build(game.Transport.AddCar(1, 2, 23, _rules.ElevatorCostMinor));
        Build(game.Transport.InstallBank(new(2, 25, 124, 249, stops, 16, 1, 2), _rules.ElevatorCostMinor));
        Build(game.Transport.AddCar(2, 2, 26, _rules.ElevatorCostMinor));
        for (int level = 241; level < 249; ++level)
        {
            Build(game.Transport.BuildStair(level, 0, _rules.StairCostMinor));
            Build(game.Transport.BuildEscalator(level, 7, 1, _rules.EscalatorCostMinor));
        }
        return game;
    }

    // Run with -- --title-smoke --thread-profile in a new, isolated test directory.
    // Wall time measures the renderer. Fixed input deltas keep tick budgets identical.
    internal async Task ProfileSimulation()
    {
        if (DisplayServer.GetName() == "headless") throw new InvalidOperationException("Use a desktop renderer");
        SetProcess(false);
        // A hidden benchmark window can start without application focus.
        Notification((int)NotificationApplicationFocusIn);
        Engine.MaxFps = 0;
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        const int frames = 180, warmup = 48;
        static double Quantile(List<double> values, double p) =>
            Math.Round(values.Order().ElementAt((int)Math.Ceiling(p * values.Count)-1), 3);
        using var process = Process.GetCurrentProcess();
        GD.Print($"THREAD_MACHINE {RenderingServer.GetVideoAdapterName()} {GetWindow().Size} processors={DistrictProcessors.Available} limit={DistrictProcessors.Limit} ceiling={_cpu.Status.Ceiling}");
        foreach (string tower in new[] { "Operating", "Sky", "Commuter" })
        {
            var seed = tower switch
            {
                "Sky" => SkySite(true),
                "Commuter" => CommuterTower(),
                _ => OperatingExampleScenario.Create(Catalog, _rules, _locations, floorCount: 20)
            };
            seed.Advance(480);
            string? expected = null;
            int ceiling = _cpu.Status.Ceiling;
            foreach (int width in new[] { 0, Math.Min(1, ceiling), ceiling }.Distinct())
            {
                _cpuPaused = false;
                _cpu.Configure(new(Scaling: CpuScaling.Fixed, MaxWorkers: width), focused: true, paused: false);
                Session = GameSession.Deserialize(Catalog, _rules, _locations, seed.Serialize());
                _saves.BeginTower();
                ResetSessionView();
                Engine.MaxFps = 0;
                _hudTime = 0;
                SwitchSpeed(4);
                if (tower == "Sky") FramePlacement(19, 25);
                if (tower == "Commuter") FramePlacement(14, 245);
                Refresh();

                var timing = new List<double>();
                var jobs = new List<double>();
                var submitMs = new List<double>();
                var elapsedMs = new List<double>();
                var backlog = new List<double>();
                var foreground = new List<double>();
                var submission = new List<double>();
                var checkpoints = new List<Task<double>>();
                long allocated = 0, start = 0;
                int people = 0;
                for (int i = -warmup; i < frames; ++i)
                {
                    if (i == 0)
                    {
                        people = Session.PhysicalPopulation;
                        allocated = GC.GetTotalAllocatedBytes(true);
                        start = Stopwatch.GetTimestamp();
                    }
                    long frame = Stopwatch.GetTimestamp();
                    long count = _simulation.CompletedBatches;
                    _Process(1d / 60);
                    if (i >= 0)
                    {
                        if (_simulation.CompletedBatches != count)
                        {
                            jobs.Add(_simulation.LastJobMilliseconds);
                            submitMs.Add(_simulation.LastSubmissionMilliseconds);
                            elapsedMs.Add(_simulation.LastElapsedMilliseconds);
                        }
                        backlog.Add(_runner.BacklogSeconds);
                        foreground.Add(_lastAdvanceMs);
                        if (i % 60 == 30)
                        {
                            long capture = Stopwatch.GetTimestamp();
                            var save = _saves.Write(SaveKind.Quick);
                            submission.Add(Stopwatch.GetElapsedTime(capture).TotalMilliseconds);
                            checkpoints.Add(save.ContinueWith(done =>
                            {
                                done.GetAwaiter().GetResult();
                                return Stopwatch.GetElapsedTime(capture).TotalMilliseconds;
                            }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default));
                        }
                    }
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    if (i >= 0) timing.Add(Stopwatch.GetElapsedTime(frame).TotalMilliseconds);
                }
                double seconds = Stopwatch.GetElapsedTime(start).TotalSeconds;
                double alloc = (GC.GetTotalAllocatedBytes(true) - allocated) / 1048576d / seconds;
                process.Refresh();
                var memory = process.WorkingSet64;
                long last = Session.Tick;
                while (_simulation.Pending)
                {
                    Session = _simulation.Advance(Session, 0);
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                }
                if (_workers.Applied != width) throw new InvalidOperationException("Benchmark width changed during a pass.");
                if (_simulation.Failure != null || Session.Tick != seed.Tick + 4*(warmup+frames))
                    throw new InvalidOperationException("Profile lost ticks. " + _simulation.Failure);
                string state = Session.Serialize();
                expected ??= state;
                if (state != expected) throw new InvalidOperationException("Profile modes diverged");
                var write = await Task.WhenAll(checkpoints);
                GD.Print("THREAD_PROFILE " + JsonSerializer.Serialize(new
                {
                    tower, width, rooms = World.Rooms.Count, people, last, tick = Session.Tick, frames, speed = 4,
                    median = Quantile(timing,.5), p95 = Quantile(timing,.95),
                    outstandingMedian = Quantile(backlog,.5), outstandingP95 = Quantile(backlog,.95), maxOutstanding = backlog.Max(),
                    submitMedian = Quantile(submitMs,.5), elapsedMedian = Quantile(elapsedMs,.5),
                    jobMedian = Quantile(jobs,.5), jobP95 = Quantile(jobs,.95),
                    foregroundMedian = Quantile(foreground,.5), foregroundP95 = Quantile(foreground,.95),
                    allocMiBPerSecond = Math.Round(alloc,1), residentMiB = memory / 1048576,
                    captureMedian = Quantile(submission,.5), checkpointMedian = Quantile(write.ToList(),.5)
                }));
            }
            _cpu.Configure(Preferences.Cpu, focused: true);
        }
        GD.Print(DistrictProcessors.Limit == 1 ? "THREAD_PROFILE_PASS: one processor." : "THREAD_PROFILE_PASS: identical committed states.");
    }
}
