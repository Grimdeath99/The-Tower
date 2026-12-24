using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

/// <summary>Global player choices. A draft can share an immutable snapshot with both settings views.</summary>
public sealed record PlayerPrefs
{
    public double MasterVolume { get; init; } = 1;
    public double MusicVolume { get; init; } = .4;
    public double Volume { get; init; } = .3;
    public double InterfaceVolume { get; init; } = .3;
    public bool Fullscreen { get; init; }
    public int Monitor { get; init; } = -1;
    public int WindowWidth { get; init; }
    public int WindowHeight { get; init; }
    public bool VSync { get; init; } = true;
    public int FrameLimit { get; init; }
    public CpuSettings Cpu { get; init; } = new();
    public int BackgroundQuality { get; init; } = 2;
    public bool AmbientAnimation { get; init; } = true;
    public bool BackgroundParallax { get; init; } = true;
    public bool DecorativeWeather { get; init; } = true;
    public int TextSize { get; init; } = 15;
    public double TooltipDelay { get; init; } = .5;
    public bool HighContrast { get; init; }
    public bool ReducedMotion { get; init; }
    public int PanSpeed { get; init; } = 460;
    public double DragSensitivity { get; init; } = 1;
    public double ZoomSensitivity { get; init; } = 1;
    public bool EdgeScroll { get; init; }
    public int EdgeSpeed { get; init; } = 460;
    public string Bindings { get; init; } = "";
    public bool AutosaveEnabled { get; init; } = true;
    public int AutosaveMinutes { get; init; } = 5;
    public int AutosaveSlots { get; init; } = 3;
}

/// <summary>Only a validated, durably saved transaction can advance Current. Tests can opt out of disk I/O.</summary>
public sealed partial class DistrictSettings
{
    private readonly string? _path;
    public PlayerPrefs Current { get; private set; } = new();
    public string LoadWarning { get; private set; } = "";
    public event Action<PlayerPrefs>? Changed;
    public int TextSize => Current.TextSize;
    public bool ReducedMotion => Current.ReducedMotion;
    public int AutosaveMinutes => Current.AutosaveEnabled ? Current.AutosaveMinutes : 0;
    public double Volume => Current.Volume;
    public double MusicVolume => Current.MusicVolume;
    public bool Fullscreen => Current.Fullscreen;
    public static bool CanSetFullscreen => DistrictDisplay.Available;

    private DistrictSettings(string? path) => _path = string.IsNullOrEmpty(path) ? null : ProjectSettings.GlobalizePath(path);

    public static DistrictSettings Load(string? path = "user://settings.cfg")
    {
        var settings = new DistrictSettings(path);
        if (settings._path != null) settings.Restore();
        return settings;
    }

    /// <summary>A single set of bounds. On load repair fields individually. At Apply require a valid draft.</summary>
    private static PlayerPrefs Normalize(PlayerPrefs p, out string error)
    {
        string issue = "";
        T Use<T>(bool valid, T value, T fallback, string reason)
        {
            if (valid) return value;
            if (issue.Length == 0) issue = reason;
            return fallback;
        }
        var d = new PlayerPrefs();
        double Gain(double v, double fallback) => Use(v is >= 0 and <= 1, v, fallback, "Volume must be between 0 and 100%.");
        int Speed(int v) => Use(v is >= 100 and <= 1200, v, d.PanSpeed, "Camera speed must be between 100 and 1200.");
        double Sensitivity(double v) => Use(v is >= .25 and <= 3, v, 1d, "Sensitivity must be between 0.25 and 3.");
        bool monitor = DistrictDisplay.ValidMonitor(p.Monitor);
        bool size = monitor && DistrictDisplay.ValidSize(p.Monitor, p.WindowWidth, p.WindowHeight);
        var bindings = DistrictInput.Normalize(p.Bindings ?? "");
        var cpu = p.Cpu?.Normalized(DistrictProcessors.Available) ?? d.Cpu;
        var repaired = p with
        {
            Monitor = Use(monitor, p.Monitor, -1, "The selected display is unavailable."),
            Fullscreen = size && p.Fullscreen,
            WindowWidth = Use(size, p.WindowWidth, 0, "The window size is unavailable on this display."),
            WindowHeight = size ? p.WindowHeight : 0,
            FrameLimit = Use(DistrictDisplay.ValidFrameLimit(p.FrameLimit), p.FrameLimit, d.FrameLimit, "Select a supported frame limit."),
            Cpu = cpu,
            BackgroundQuality = Use(p.BackgroundQuality is >= 0 and <= 2, p.BackgroundQuality, d.BackgroundQuality,
                "Choose Low, Medium or High background quality."),
            MasterVolume = Gain(p.MasterVolume, d.MasterVolume),
            MusicVolume = Gain(p.MusicVolume, d.MusicVolume),
            Volume = Gain(p.Volume, d.Volume),
            InterfaceVolume = Gain(p.InterfaceVolume, d.InterfaceVolume),
            TextSize = Use(p.TextSize is >= 14 and <= 20, p.TextSize, d.TextSize, "Interface text must be between 14 and 20."),
            TooltipDelay = Use(p.TooltipDelay is >= .1 and <= 2, p.TooltipDelay, d.TooltipDelay, "Tooltip delay must be between 0.1 and 2 seconds."),
            PanSpeed = Speed(p.PanSpeed), EdgeSpeed = Speed(p.EdgeSpeed),
            DragSensitivity = Sensitivity(p.DragSensitivity), ZoomSensitivity = Sensitivity(p.ZoomSensitivity),
            Bindings = bindings,
            AutosaveMinutes = Use(p.AutosaveMinutes is >= 1 and <= 60, p.AutosaveMinutes, d.AutosaveMinutes, "Autosave interval must be 1 to 60 minutes."),
            AutosaveSlots = Use(p.AutosaveSlots is >= 1 and <= 10, p.AutosaveSlots, d.AutosaveSlots, "Keep between 1 and 10 autosaves per tower.")
        };
        if (issue.Length == 0 && p.Bindings != bindings)
            issue = "Check the selected key bindings for invalid or conflicting shortcuts.";
        if (issue.Length == 0 && p.Cpu != cpu)
            issue = "Check the CPU profile, worker limit and processor reserve for this computer.";
        error = issue;
        return repaired;
    }

    public static bool TryValidate(PlayerPrefs draft, out string error)
    {
        Normalize(draft, out error);
        return error.Length == 0;
    }

    public bool TryCommit(PlayerPrefs draft, out string error)
    {
        if (!TryValidate(draft, out error)) return false;
        if (_path != null && !TryPersist(_path, draft, out error)) return false;
        var previous = Current;
        Current = draft;
        LoadWarning = "";
        if (previous != draft) Changed?.Invoke(draft);
        return true;
    }

    public void ApplyAudio() => ApplyAudio(Current);

    public static void ApplyAudio(PlayerPrefs prefs)
    {
        SetGain("Master", prefs.MasterVolume);
        SetGain("Music", prefs.MusicVolume);
        SetGain("Effects", prefs.Volume);
        SetGain("Interface", prefs.InterfaceVolume);
    }

    // Percent / 100 is linear amplitude. Zero mutes the bus without evaluating log(0).
    private static void SetGain(string name, double gain)
    {
        int bus = AudioServer.GetBusIndex(name);
        if (bus == -1)
        {
            AudioServer.AddBus();
            bus = AudioServer.BusCount - 1;
            AudioServer.SetBusName(bus, name);
            AudioServer.SetBusSend(bus, "Master");
        }
        if (gain > 0) AudioServer.SetBusVolumeLinear(bus, (float)gain);
        AudioServer.SetBusMute(bus, gain <= 0);
    }
}
