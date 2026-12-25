using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private CpuPolicy _cpu = null!;
    private TowerWorkerPool _workers = null!;
    private readonly CpuMonitor _cpuMonitor = new();
    private bool _focused = true, _cpuPaused;
    private ulong _sampleTime;
    private double _weightedWork, _usedMs, _budgetMs;
    private int _steps, _overdue;

    private bool ClockHeld => SettingsActive || LiftPickerOpen || LiftManagementOpen || _draftWorld != null || _menu.Visible || _newGame.Visible ||
        _reset.Visible || _returnPrompt.Visible || PrestigeOpen || _prestigeFromPause || Session?.CareerEnded == true || _cpu.Status.TimeScale == 0;
    private bool CpuPaused => !_initialized || ClockHeld || SimulationPaused ||
        _browser.Visible || _demolitionConfirm.Visible || _stayWindow != null || EditingOffers;

    private void InitializeCpu()
    {
        int count = DistrictProcessors.Available;
        _cpu = new CpuPolicy(count, DistrictProcessors.SingleCore);
        var status = _cpu.Configure(Preferences.Cpu, _focused);
        _workers = new TowerWorkerPool(status.Target, DistrictProcessors.SingleCore ? 0 : Math.Min(count - 1, 12));
        _simulation = new SimulationLane(_runner, _workers);
        _cpuMonitor.Sample();
        _sampleTime = Time.GetTicksMsec();
        ApplyCpuLimit();
    }

    public override void _Notification(int what)
    {
        if (what != NotificationApplicationFocusIn && what != NotificationApplicationFocusOut) return;
        _focused = what == NotificationApplicationFocusIn;
        if (_workers != null && IsInsideTree()) ConfigureCpu();
    }

    private void ConfigureCpu()
    {
        _cpuPaused = CpuPaused;
        _cpu.Configure(Preferences.Cpu, _focused, _cpuPaused);
        ApplyCpuLimit();
    }

    private void ResetTowerCpu()
    {
        ClearWindow();
        _cpu.ResetTower();
        ApplyCpuLimit();
    }

    private void ApplyCpuLimit()
    {
        var status = _cpu.Status;
        if (_workers.Target != status.Target) _workers.RequestWidth(status.Target);
        _display.LimitFrames(Preferences.FrameLimit, status.Fps);
    }

    private void ClearWindow()
    {
        _weightedWork = _usedMs = _budgetMs = 0;
        _steps = _overdue = 0;
    }

    private void ObserveSimulation(long before)
    {
        if (_runner.Speed == 0) return;
        // Pending steps are still owed by the clock until publication, but
        // a normal batch already in service does not indicate a missed deadline.
        double debt = Math.Floor(_runner.BacklogSeconds + 1e-9) - _simulation.PendingSteps;
        _overdue = Math.Max(_overdue, (int)Math.Min(int.MaxValue, debt));
        if (_simulation.CompletedBatches == before) return;
        int count = _simulation.LastBatchSteps;
        _steps += count;
        _weightedWork += count * Session.SchedulingWorkUnits;
        _usedMs += _simulation.LastElapsedMilliseconds;
        _budgetMs += 1000d * count / (_rules.GameSecondsPerRealSecond * _simulation.LastBatchSpeed * _cpu.Status.TimeScale);
    }

    private void TickCpu()
    {
        // Pausing, resuming and choosing Fixed take effect at the next frame,
        // independently of the one-second counter sampling cadence.
        if (CpuPaused != _cpuPaused) ConfigureCpu();
        ulong now = Time.GetTicksMsec();
        if (now - _sampleTime >= 1000)
        {
            _sampleTime = now;
            CpuDemand? demand = _steps == 0 && _overdue == 0 ? null :
                new(_weightedWork / Math.Max(1, _steps), _budgetMs > 0 ? _usedMs / _budgetMs : 0, _overdue);
            _cpu.Sample(demand, _cpuMonitor.Sample(), _cpuPaused);
            ClearWindow();
            ApplyCpuLimit();
        }
    }
}
