namespace VerticalDistrict.Core.Simulation;

public enum CpuProfile { Light, Balanced, Performance }
public enum CpuScaling { Automatic, Fixed }
public enum CpuBackground { QuarterSpeed, Pause, Continue }
public enum CpuActivity { Quiet, Steady, Busy, Peak }

/// <summary>Machine preferences. -1 selects the automatic reserve or worker ceiling.</summary>
public sealed record CpuSettings(CpuProfile Profile = CpuProfile.Balanced,
    CpuScaling Scaling = CpuScaling.Automatic, int Reserve = -1, int MaxWorkers = -1,
    CpuBackground Background = CpuBackground.QuarterSpeed)
{
    public CpuSettings Normalized(int processors) => new(
        Enum.IsDefined(Profile) ? Profile : CpuProfile.Balanced,
        Enum.IsDefined(Scaling) ? Scaling : CpuScaling.Automatic,
        Math.Clamp(Reserve, -1, Math.Max(1, processors)), Math.Clamp(MaxWorkers, -1, 12),
        Enum.IsDefined(Background) ? Background : CpuBackground.QuarterSpeed);

    public (int Reserve, int Ceiling, int Fps) Limits(int processors)
    {
        int count = Math.Max(1, processors);
        var (fraction, maximum, fps) = Profile switch
        {
            CpuProfile.Light => (.5, 4, 30),
            CpuProfile.Performance => (.125, 12, 60),
            _ => (.25, 8, 60)
        };
        int reserve = Reserve < 0 ? (int)Math.Ceiling(count * fraction) : Math.Min(count, Reserve);
        int ceiling = Math.Min(maximum, Math.Max(0, count - reserve - 1));
        // Preserve the game's half-CPU default including the main thread.
        // Explicit headroom overrides let the player choose a different budget.
        if (Profile == CpuProfile.Balanced && Reserve < 0)
            ceiling = Math.Min(ceiling, Math.Max(0, count / 2 - 1));
        if (MaxWorkers >= 0) ceiling = Math.Min(ceiling, MaxWorkers);
        return (reserve, ceiling, fps);
    }
}

/// <summary>One wall-clock interval, with work and tick budget weighted by completed steps.</summary>
public readonly record struct CpuDemand(double WorkUnits, double BudgetShare, int OverdueTicks)
{
    public CpuActivity Activity =>
        WorkUnits >= 480 || BudgetShare >= .85 || OverdueTicks >= 8 ? CpuActivity.Peak :
        WorkUnits >= 160 || BudgetShare >= .55 || OverdueTicks >= 4 ? CpuActivity.Busy :
        WorkUnits >= 32 || BudgetShare >= .25 || OverdueTicks >= 2 ? CpuActivity.Steady :
        CpuActivity.Quiet;
}

public readonly record struct CpuStatus(CpuActivity? Activity, double? External, int Target, int Ceiling,
    int Reserve, string Reason, int Fps, double TimeScale, CpuDemand? Demand);

/// <summary>
/// Scene-owned scheduling policy. Only Sample counts a new observation. Configure
/// and ResetTower may reduce the target without advancing the growth timer.
/// </summary>
public sealed class CpuPolicy
{
    private readonly int _processors;
    private readonly bool _singleCore;
    private bool _focused = true, _paused;
    private int _missed, _higher, _lower;
    private double? _pressure, _external;
    private CpuDemand? _demand;

    public CpuSettings Settings { get; private set; } = new();
    public CpuStatus Status { get; private set; }

    public CpuPolicy(int processors, bool singleCore = false)
    {
        _processors = Math.Max(1, processors);
        _singleCore = singleCore;
        ResetTower();
    }

    public CpuStatus Configure(CpuSettings settings, bool focused, bool? paused = null)
    {
        settings = settings.Normalized(_processors);
        bool restart = Settings.Scaling != settings.Scaling;
        if (Settings != settings || _focused != focused || (paused.HasValue && _paused != paused.Value))
            _higher = _lower = 0;
        Settings = settings;
        _focused = focused;
        _paused = paused ?? _paused;
        return Decide(observation: false, restart);
    }

    public CpuStatus ResetTower()
    {
        _demand = null;
        _higher = _lower = 0;
        // A new tower discards tower demand only. Other applications may still be busy.
        return Decide(observation: false, restart: true);
    }

    public CpuStatus Sample(CpuDemand? demand, double? external, bool paused = false)
    {
        _paused = paused;
        if (!paused && demand.HasValue) _demand = demand;
        else _higher = _lower = 0;
        if (external is >= 0 and <= 1)
        {
            _missed = 0;
            _external = external;
            _pressure = _pressure is double old && old > external.Value
                ? (old + external.Value) / 2 : external.Value;
        }
        else
        {
            _external = null;
            if (++_missed >= 3) _pressure = null;
        }
        return Decide(observation: demand.HasValue && !paused, restart: false);
    }

    private CpuStatus Decide(bool observation, bool restart)
    {
        var (reserve, ceiling, fps) = Settings.Limits(_processors);
        double speed = 1;
        if (_singleCore) ceiling = 0;
        if (!_focused)
        {
            ceiling = Math.Min(1, ceiling);
            fps = 15;
            speed = Settings.Background switch { CpuBackground.Pause => 0, CpuBackground.Continue => 1, _ => .25 };
        }

        int target = Status.Target;
        string reason;
        if (ceiling == 0)
        {
            target = 0;
            reason = _singleCore ? "Single-core mode" : "No worker budget";
        }
        else if (!_focused)
        {
            target = _paused ? Math.Min(target, ceiling) : ceiling;
            reason = "Background limit";
        }
        else if (Settings.Scaling == CpuScaling.Fixed)
        {
            target = _paused ? Math.Min(target, ceiling) : ceiling;
            reason = target < ceiling ? "Growth paused" : "Fixed worker limit";
        }
        else
        {
            int occupied = Math.Max(0, (int)Math.Ceiling((_pressure ?? 0) * _processors - .1));
            // Reserved processors can already accommodate some external work.
            int allowed = Math.Min(ceiling, Math.Max(1, _processors - 1 - Math.Max(reserve, occupied)));
            int wanted = _demand?.Activity switch
            {
                CpuActivity.Peak => 12, CpuActivity.Busy => 4, CpuActivity.Steady => 2, _ => 1
            };
            int goal = Math.Min(wanted, allowed);
            if (restart) target = Math.Min(1, target);
            if (!_paused && target == 0) target = 1;
            if (target > allowed)
            {
                target = allowed;
                _higher = _lower = 0;
            }
            if (observation)
            {
                _higher = goal > target ? _higher + 1 : 0;
                _lower = goal < target ? _lower + 1 : 0;
                if (_higher >= 2) { target++; _higher = 0; }
                if (_lower >= 2) { target = goal; _lower = 0; }
            }
            reason = allowed < ceiling && wanted > allowed ? "Other apps need CPU" :
                _paused ? "Growth paused" :
                target < goal ? "Checking spare capacity" :
                target > goal ? "Checking lower demand" :
                wanted > ceiling ? "Worker limit reached" :
                _demand.HasValue ? "Tower demand" : "Waiting for tower activity";
        }
        return Status = new(_demand?.Activity, _external, target, ceiling, reserve, reason, fps, speed, _demand);
    }
}
