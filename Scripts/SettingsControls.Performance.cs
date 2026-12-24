using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class SettingsControls
{
    internal bool PerformanceOpen => _category == Section.Performance;
    private Func<(CpuStatus Status, WorkerMetrics Pool)> _readCpu = null!;
    private (CpuStatus, int Applied, int Capacity)? _cpuReading;
    private Label _cpuLive = null!, _cpuPreview = null!;
    private OptionButton _reserve = null!;

    private void PerformancePage()
    {
        int count = DistrictProcessors.Available;
        var cpu = Draft.Cpu;
        var live = Stack(Panel(_page, new("122d43"), 16, 11), new VBoxContainer(), 6);
        _cpuLive = TextLine(live, "", 18, Ink, wrap: true);
        _cpuLive.Name = "CpuStatus";
        _cpuPreview = TextLine(live, "", 18, Mint, wrap: true);
        _cpuPreview.Name = "CpuPreview";
        Picker("CpuProfile", "CPU profile", "Balanced uses up to half your CPU threads.",
            ["Light", "Balanced", "Performance"], (int)cpu.Profile,
            i => EditCpu(Draft.Cpu with { Profile = (CpuProfile)i }));
        Picker("CpuScaling", "Worker scaling", "Automatic adapts to tower load and other apps.",
            ["Automatic", "Fixed"], (int)cpu.Scaling, i => EditCpu(Draft.Cpu with { Scaling = (CpuScaling)i }));
        _reserve = Picker("CpuReserve", "Reserve for other apps", "A number overrides the default CPU budget.",
            ["Automatic", .. Enumerable.Range(0, count + 1).Select(i => i == 1 ? "1 processor" : $"{i} processors")],
            cpu.Reserve + 1, i => EditCpu(Draft.Cpu with { Reserve = i - 1 }));
        _reserve.GetPopup().MaxSize = new(0, 360);
        Picker("CpuMaxWorkers", "Worker limit", "Choose 0 for single-core play.",
            ["Profile limit", "0 · Single core", "1 worker", .. Enumerable.Range(2, 11).Select(i => $"{i} workers")],
            cpu.MaxWorkers + 1, i => EditCpu(Draft.Cpu with { MaxWorkers = i - 1 }));
        Picker("CpuBackground", "When in the background", "At most one worker and 15 FPS.",
            ["Quarter speed", "Pause", "Continue"], (int)cpu.Background,
            i => EditCpu(Draft.Cpu with { Background = (CpuBackground)i }));
        Note("Fixed uses the full allowance in play. The reserve is a scheduling target. Godot and your system manage other threads independently.");
        _cpuReading = null;
        RefreshCpuStatus();
    }

    private void EditCpu(CpuSettings cpu)
    {
        Edit(Draft with { Cpu = cpu });
        RefreshCpuPreview(_readCpu().Pool.Capacity);
    }

    private void RefreshCpuPreview(int capacity)
    {
        int count = DistrictProcessors.Available;
        var defaults = new CpuSettings(Draft.Cpu.Profile).Limits(count);
        _reserve.SetItemText(0, $"Automatic · {defaults.Reserve}");
        var (_, ceiling, fps) = Draft.Cpu.Limits(count);
        ceiling = Math.Min(ceiling, capacity);
        if (Draft.FrameLimit > 0) fps = Math.Min(fps, Draft.FrameLimit);
        string mode = ceiling switch { 0 => "Single core", 1 => "Main + 1 worker", _ => $"Main + {ceiling} workers" };
        _cpuPreview.Text = $"{(Draft.Cpu == _store.Current.Cpu && Draft.FrameLimit == _store.Current.FrameLimit ? "Limit" : "After Apply")}   ·   {mode}   ·   " +
            $"Up to {1 + ceiling} of {count} logical {(count == 1 ? "processor" : "processors")}   ·   {fps} FPS";
    }

    private void RefreshCpuStatus()
    {
        var (status, pool) = _readCpu();
        if (_cpuReading == (status, pool.Applied, pool.Capacity)) return;
        _cpuReading = (status, pool.Applied, pool.Capacity);
        string activity = status.Activity?.ToString() ?? "—";
        string other = status.External is double share ? $"{share * 100:0}%" : "—";
        int ceiling = Math.Min(status.Ceiling, pool.Capacity);
        string reason = pool.Target != pool.Applied ? "Finishing current work" :
            status.Ceiling > pool.Capacity ? "Limited worker availability" :
            _origin == SettingsOrigin.Title ? "On title screen" : status.Reason;
        _cpuLive.Text = $"Tower  {activity}     ·     Other apps  {other}     ·     Workers  {pool.Applied} / {ceiling}     ·     {reason}";
        RefreshCpuPreview(pool.Capacity);
    }
}
