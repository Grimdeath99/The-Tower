using VerticalDistrict.Core.Simulation;

internal static class CpuPolicyCases
{
    private static readonly CpuDemand Peak = new(480, 0, 0);
    private static readonly CpuDemand Quiet = new(0, 0, 0);

    public static void Register(List<(string Name, Action Test)> cases)
    {
        cases.Add(("CPU scaling respects profiles, manual budgets and the half-CPU default", Limits));
        cases.Add(("CPU scaling uses the highest activity signal and waits for consecutive readings", Activity));
        cases.Add(("CPU scaling yields to external work immediately and recovers gradually", Pressure));
        cases.Add(("CPU scaling respects pause, focus changes, new towers and fixed mode", Transitions));
        cases.Add(("CPU scaling validates cumulative counters and subtracts all game CPU time", Counters));
    }

    private static void Check(bool value, string message)
    {
        if (!value) throw new Exception(message);
    }

    private static void Limits()
    {
        foreach (var (n, light, balanced, manual, performance) in new[]
        {
            (1, 0, 0, 0, 0), (2, 0, 0, 0, 0), (4, 1, 1, 2, 2), (6, 2, 2, 3, 4),
            (8, 3, 3, 5, 6), (12, 4, 5, 8, 9), (16, 4, 7, 8, 12), (24, 4, 8, 8, 12)
        })
        {
            Check(new CpuSettings(CpuProfile.Light).Limits(n) == ((n + 1) / 2, light, 30), $"Light on {n}");
            Check(new CpuSettings().Limits(n) == ((n + 3) / 4, balanced, 60), $"Balanced on {n}");
            Check(new CpuSettings(Reserve: (n + 3) / 4).Limits(n).Ceiling == manual, $"Manual on {n}");
            Check(new CpuSettings(CpuProfile.Performance).Limits(n) == ((n + 7) / 8, performance, 60), $"Performance on {n}");
        }
        for (int n = 1; n <= 256; n++)
            Check(new CpuSettings().Limits(n).Ceiling <= Math.Max(0, n / 2 - 1), $"Default exceeded half of {n}");
        foreach (var profile in Enum.GetValues<CpuProfile>())
        {
            var manual = new CpuSettings(profile, CpuScaling.Fixed, Reserve: 0, MaxWorkers: 2);
            Check(manual.Limits(8).Ceiling == 2 && manual.Limits(2).Ceiling == 1, "Manual cap or main slot");
            Check((manual with { Reserve = 8 }).Limits(8).Ceiling == 0, "Manual reserve");
            var forced = new CpuPolicy(24, singleCore: true);
            Check(forced.Configure(manual, true).Ceiling == 0 && forced.Sample(Peak, 0).Target == 0, "Forced serial");
            var one = new CpuPolicy(1);
            Check(one.Configure(manual, true).Target == 0 && one.Sample(Peak, 0).Target == 0, "Physical serial");
        }
        Check(new CpuSettings((CpuProfile)99, (CpuScaling)99, 99, 99, (CpuBackground)99).Normalized(8) ==
            new CpuSettings(Reserve: 8, MaxWorkers: 12), "Invalid local preferences");
    }

    private static void Activity()
    {
        foreach (var (tier, units, budget, debt, target) in new[]
        {
            (CpuActivity.Quiet, 31, .249, 1, 1), (CpuActivity.Steady, 32, .25, 2, 2),
            (CpuActivity.Busy, 160, .55, 4, 4), (CpuActivity.Peak, 480, .85, 8, 12)
        })
        {
            Check(new CpuDemand(units, 0, 0).Activity == tier && new CpuDemand(0, budget, 0).Activity == tier &&
                new CpuDemand(0, 0, debt).Activity == tier, $"Wrong tier for {tier}");
            var policy = new CpuPolicy(24);
            policy.Configure(new(CpuProfile.Performance), true);
            for (int i = 1; i <= 24; i++)
                Check(policy.Sample(new(units, budget, debt), null).Target == Math.Min(target, 1 + i / 2), $"Ramp at {tier} {i}");
        }
        var mixed = new CpuPolicy(8);
        for (int i = 0; i < 10; i++)
            Check(mixed.Sample(i % 2 == 0 ? Peak : Quiet, 0).Target == 1, "Thrash on alternating demand");
        mixed.Sample(Peak, 0);
        mixed.Sample(null, 0);
        Check(mixed.Sample(Peak, 0).Target == 1 && mixed.Sample(Peak, 0).Target == 2, "Missing tower observation");
        Check(mixed.Sample(Quiet, 0).Target == 2 && mixed.Sample(Quiet, 0).Target == 1, "Premature or late shrink");
    }

    private static void Pressure()
    {
        var policy = new CpuPolicy(8);
        policy.Configure(new(Reserve: 2), true);
        foreach (int target in new[] { 1, 2, 2, 3, 3, 4, 4, 5 })
            Check(policy.Sample(Peak, .262).Target == target, "Tolerance or double-counted reserve");
        Check(policy.Sample(Peak, .264).Target == 4 && policy.Sample(Peak, .43).Target == 3, "Rising pressure");
        foreach (int target in new[] { 3, 4, 4, 5 })
            Check(policy.Sample(Peak, 0).Target == target, "Recovery ramp");
        Check(policy.Sample(Peak, 1).Target == 1, "Pressure removed the last worker or dropped too late");
        Check(policy.Sample(Peak, .5).Target == 1 && policy.Sample(Peak, .5).Target == 1, "Falling pressure not smoothed");
        Check(policy.Sample(Peak, 1).Target == 1, "Saturation");
        foreach (double? bad in new double?[] { null, double.NaN, 1.1 })
            Check(policy.Sample(Peak, bad) is { Target: 1, External: null }, "Invalid measurement or early fallback");
        Check(policy.Sample(Peak, null).Target == 2, "Missing counter fallback");
    }

    private static void Transitions()
    {
        var policy = new CpuPolicy(16);
        for (int i = 0; i < 12; i++) policy.Sample(Peak, 0);
        Check(policy.Configure(new(MaxWorkers: 2), true).Target == 2, "Immediate lower player cap");
        Check(policy.Configure(new(MaxWorkers: 0), true).Target == 0, "Serial override");
        var fixedMode = new CpuSettings(Scaling: CpuScaling.Fixed);
        Check(policy.Configure(fixedMode, false, paused: true).Target == 0, "Background woke a paused serial worker");
        Check(policy.Configure(fixedMode, true, paused: false).Target == 7 && policy.Sample(Quiet, 1).Target == 7, "Fixed limit");
        foreach (var (background, speed) in new[] { (CpuBackground.QuarterSpeed, .25), (CpuBackground.Pause, 0), (CpuBackground.Continue, 1) })
        {
            var settings = fixedMode with { Background = background };
            var status = policy.Configure(settings, false);
            Check(status is { Target: 1, Ceiling: 1, Fps: 15 } && status.TimeScale == speed, $"Background {background}");
            Check(policy.Configure(settings, true) is { Target: 7, Fps: 60, TimeScale: 1 }, "Restore fixed mode");
        }
        Check(policy.Configure(new(), true).Target == 1, "Automatic restart");
        for (int i = 0; i < 8; i++) policy.Sample(Peak, 0);
        Check(policy.Status.Target == 5, "Automatic ramp");
        Check(policy.Sample(Quiet, 1, paused: true) is { Activity: CpuActivity.Peak, Target: 1 }, "Panel changed tower demand or ignored pressure");
        for (int i = 0; i < 5; i++)
            Check(policy.Sample(null, 0, paused: true).Target == 1, "Grew while paused");
        Check(policy.Configure(fixedMode, true, paused: true).Target == 1, "Fixed grew while paused");
        policy.Configure(new(), true, paused: false);
        policy.Sample(Peak, .95);
        Check(policy.ResetTower() is { Demand: null, Activity: null, External: .95, Target: 1 }, "Tower reset");
        Check(policy.Sample(Peak, null).Target == 1 && policy.Sample(Peak, null).Target == 1, "Lost pressure on reset");
    }

    private static void Counters()
    {
        var monitor = new CpuMonitor();
        Check(monitor.Observe(new(100, 50, 10), 0) == null, "Missing baseline");
        Check(monitor.Observe(new(200, 140, 30), 1) == .7, "Incorrect external CPU");
        Check(monitor.Observe(new(300, 150, 50), 2) == 0, "Negative CPU share");
        Check(monitor.Observe(new(400, 200, 60), 7) == null, "Stale reading");
        Check(monitor.Observe(new(500, 300, 70), 11) == .9, "Did not re-baseline");
        foreach (CpuCounters? bad in new CpuCounters?[]
        {
            null, new(-1, 0, 0), new(200, 201, 1), new(200, 100, 201), new(90, 60, 20),
            new(100, 60, 20), new(200, 49, 20), new(200, 60, 9), new(200, 151, 20), new(200, 60, 111)
        })
        {
            monitor = new CpuMonitor();
            monitor.Observe(new(100, 50, 10), 0);
            Check(monitor.Observe(bad, 1) == null, $"Accepted invalid counters {bad}");
        }
        Check(new CpuMonitor(() => throw new UnauthorizedAccessException()).Sample() == null, "Denied counters");
        Check(CpuMonitor.LinuxCounters("cpu  10 5 5 70 3 2 2 3 11 4", "123 (foo ) name) R 1 2 3 4 5 6 7 8 9 10 7 8")
            == new CpuCounters(100, 27, 15), "Linux aggregate or process field indexing");
    }
}
