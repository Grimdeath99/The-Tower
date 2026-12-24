using Godot;
using System.Diagnostics;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    internal async Task CheckCpuClock()
    {
        static void Check(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException("CPU clock. " + detail);
        }
        async Task Drain()
        {
            var guard = Stopwatch.StartNew();
            while (_simulation.Pending || _runner.BacklogSeconds >= .999999999)
            {
                Check(guard.ElapsedMilliseconds < 5000, "Batch stalled");
                _Process(0);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
        }

        SetProcess(false);
        var original = Preferences;
        try
        {
            Session = MorningDistrictScenario.Create(Catalog, _rules, _locations);
            ResetSessionView();
            SwitchSpeed(4);
            var baseline = Session.ForkForSimulation();
            _Process(1d / 60);
            Notification((int)NotificationApplicationFocusOut);
            Check(_cpu.Status.Ceiling <= 1 && _workers.Target <= 1 && Engine.MaxFps == 15 &&
                _cpu.Status.TimeScale == .25 && _runner.Speed == 4, "Immediate background limits");
            _Process(.5);
            await Drain();
            int elapsed = 4 + _rules.GameSecondsPerRealSecond / 2;
            baseline.Advance(elapsed);
            Check(Session.Serialize() == baseline.Serialize(), "Quarter speed changed state");
            foreach (var mode in new[] { CpuBackground.Pause, CpuBackground.Continue })
            {
                Check(_preferences.TryCommit(original with { Cpu = new(Background: mode) }, out var error), error);
                _Process(.25);
                if (mode == CpuBackground.Continue)
                {
                    await Drain();
                    baseline.Advance(_rules.GameSecondsPerRealSecond);
                }
                Check(Session.Serialize() == baseline.Serialize() && _runner.Speed == 4, "Background " + mode);
            }
            Notification((int)NotificationApplicationFocusIn);
            _Process(0);
            Check(Engine.MaxFps == 60 && _cpu.Status.TimeScale == 1 && Session.Tick == baseline.Tick &&
                !_simulation.Pending, "Focus return added time");
            Check(_preferences.TryCommit(original with { FrameLimit = 30 }, out var message), message);
            Check(Engine.MaxFps == 30, "Stricter frame limit");
            _cpu.Sample(new(500, .5, 0), .86);
            ResetTowerCpu();
            Check(_cpu.Status.Activity == null && _cpu.Status.External == .86, "Replacement leaked tower demand or lost pressure");
            Check(_simulation.Failure == null, "Worker failed");
        }
        finally
        {
            Notification((int)NotificationApplicationFocusIn);
            _preferences.TryCommit(original, out _);
            SetProcess(true);
        }
        GD.Print($"CPU_SMOKE_PASS: {DistrictProcessors.Available} logical processors, ceiling {_cpu.Status.Ceiling}. F8, preferences, focus, speed, FPS, resume and reset.");
    }

    // Real wall time, production frame callback, and the same tower used for the fixed-width comparison.
    internal async Task ProfileCpu()
    {
        SetProcess(false);
        Notification((int)NotificationApplicationFocusIn);
        Session = CommuterTower();
        Session.Advance(480);
        ResetSessionView();
        SwitchSpeed(OS.GetCmdlineUserArgs().Contains("--fast-profile") ? 4 : 1);
        FramePlacement(14, 245);
        Refresh();
        var reference = Session.ForkForSimulation();
        var wall = Stopwatch.StartNew();
        var elapsed = new List<double>();
        var submit = new List<double>();
        GD.Print($"CPU_LIVE_START processors={DistrictProcessors.Available} ceiling={_cpu.Status.Ceiling}");
        ulong last = _sampleTime;
        double previous = 0;
        while (previous < 13)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            double now = wall.Elapsed.TotalSeconds;
            long jobs = _simulation.CompletedBatches;
            _Process(now - previous);
            previous = now;
            if (_simulation.CompletedBatches != jobs)
            {
                elapsed.Add(_simulation.LastElapsedMilliseconds);
                submit.Add(_simulation.LastSubmissionMilliseconds);
            }
            if (_sampleTime == last) continue;
            last = _sampleTime;
            var cpu = _cpu.Status;
            GD.Print($"CPU_LIVE {now:F1}s tick={Session.Tick} people={Session.PhysicalPopulation} work={cpu.Demand?.WorkUnits:F1} " +
                $"activity={cpu.Activity} external={cpu.External:P1} width={_workers.Applied}/{cpu.Ceiling} target={cpu.Target} {cpu.Reason}");
        }
        while (_simulation.Pending || _runner.BacklogSeconds >= .999999999)
        {
            if (wall.Elapsed.TotalSeconds > 60) throw new TimeoutException("Profile stalled");
            _Process(0);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        reference.Advance((int)(Session.Tick - reference.Tick));
        if (reference.Serialize() != Session.Serialize() || _simulation.Failure != null)
            throw new InvalidOperationException("Adaptive simulation diverged. " + _simulation.Failure);
        GD.Print($"CPU_PROFILE_PASS: {elapsed.Count} batches, median submit={submit.Order().ElementAt(submit.Count / 2):F3} ms, " +
            $"median elapsed={elapsed.Order().ElementAt(elapsed.Count / 2):F3} ms, tick={Session.Tick} matches serial");
    }
}
