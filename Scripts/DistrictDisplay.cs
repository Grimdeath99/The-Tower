using Godot;

namespace VerticalDistrict.Game;

/// <summary>Owns the physical game window. A trial never changes the saved preferences.</summary>
public sealed class DistrictDisplay(Window window, int confirmationSeconds = 15)
{
    private readonly record struct Geometry(Window.ModeEnum Mode, int Screen, Vector2I Size, Vector2I Position);
    private sealed record Trial(Geometry Original, Geometry Candidate, PlayerPrefs Prefs, ulong Deadline);

    private static readonly Vector2I ProjectSize = new(1672, 940);
    private static readonly Vector2I[] Presets =
    [
        new(960, 540), new(1024, 576), new(1152, 648), new(1280, 720), new(1366, 768),
        new(1600, 900), ProjectSize, new(1920, 1080), new(2560, 1080), new(2560, 1440), new(3440, 1440)
    ];
    private PlayerPrefs _applied = new();
    private Geometry? _windowed;
    private Trial? _trial;
    public string StartupWarning { get; private set; } = "";
    public static bool Available => DisplayServer.GetName() != "headless" && !Engine.IsEmbeddedInEditor()
        && (OS.HasFeature("windows") || OS.HasFeature("macos") || OS.HasFeature("linux"));
    public static bool VSyncAvailable { get; private set; }
    public static int MonitorCount => Available ? DisplayServer.GetScreenCount() : 0;
    public static bool ValidFrameLimit(int cap) => cap is 0 or 30 or 60 or 120 or 144;
    public static bool ValidMonitor(int monitor) => monitor == -1 || monitor >= 0 && monitor < (Available ? MonitorCount : 32);

    public static string MonitorName(int index)
    {
        if (index < 0 || index >= MonitorCount) return "Automatic";
        var size = DisplayServer.ScreenGetSize(index);
        return $"Display {index + 1}   ·   {size.X} × {size.Y}";
    }

    private static int Screen(int choice)
    {
        if (choice >= 0 && choice < MonitorCount) return choice;
        int current = DisplayServer.WindowGetCurrentScreen();
        return current >= 0 && current < MonitorCount ? current : DisplayServer.GetPrimaryScreen();
    }

    // Presets are client sizes, not monitor resolutions. Leave room for the title bar and task bar.
    private static Vector2I Room(Vector2I workArea)
    {
        var borders = DisplayServer.WindowGetSizeWithDecorations() - DisplayServer.WindowGetSize();
        return (workArea - borders.Max(new Vector2I(32, 72))).Max(Vector2I.One);
    }

    public static IEnumerable<Vector2I> Sizes(int monitor)
    {
        yield return Vector2I.Zero; // Fit the project window to this output.
        var room = Available && MonitorCount > 0
            ? Room(DisplayServer.ScreenGetUsableRect(Screen(monitor)).Size)
            : new Vector2I(int.MaxValue, int.MaxValue);
        foreach (var size in Presets)
            if (size.X <= room.X && size.Y <= room.Y) yield return size;
    }

    public static bool ValidSize(int monitor, int width, int height) =>
        ValidMonitor(monitor) && Sizes(monitor).Contains(new Vector2I(width, height));

    // The full-screen mode has no editable resolution. Retain the last windowed preset.
    public static bool Risky(PlayerPrefs a, PlayerPrefs b) => a.Fullscreen != b.Fullscreen || a.Monitor != b.Monitor
        || !b.Fullscreen && (a.WindowWidth != b.WindowWidth || a.WindowHeight != b.WindowHeight);

    public int ConfirmationSeconds { get; } = Math.Max(1, confirmationSeconds);
    public bool Pending => _trial != null;
    public int SecondsRemaining
    {
        get
        {
            ulong now = Time.GetTicksMsec();
            return _trial is { } trial && now < trial.Deadline ? (int)((trial.Deadline - now + 999) / 1000) : 0;
        }
    }

    public void Startup(PlayerPrefs current)
    {
        _applied = current;
        StartupWarning = "";
        if (Available && MonitorCount > 0)
        {
            var before = Snapshot();
            // A fullscreen launch still has a temporary default window before initialization.
            // A saved explicit window preset takes priority over that temporary geometry.
            _windowed = current.Fullscreen && current.WindowWidth == 0
                && before.Mode is Window.ModeEnum.Windowed or Window.ModeEnum.Maximized ? before : null;
            if (!ValidSize(current.Monitor, current.WindowWidth, current.WindowHeight))
            {
                RestoreSafeWindow();
                StartupWarning = "Your saved display is unavailable. Restored a window on the current screen.";
            }
            else if (current.Fullscreen || current.Monitor != -1 || current.WindowWidth != 0
                || before.Mode == Window.ModeEnum.Fullscreen)
            {
                var target = Place(current, before);
                if (!Matches(target))
                {
                    RestoreSafeWindow();
                    StartupWarning = "The display rejected your saved mode. Restored a window on the current screen.";
                }
            }
        }
        // Drivers can silently force VSync on. Probe both states before offering a switch.
        VSyncAvailable = Available && SetSync(false) && SetSync(true);
        if (Available && !VSyncAvailable) SetSync(true);
        if (!ApplyTiming(current, out string error)) StartupWarning = error;
    }

    private static bool SetSync(bool enabled)
    {
        var mode = enabled ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled;
        DisplayServer.WindowSetVsyncMode(mode);
        return DisplayServer.WindowGetVsyncMode() == mode;
    }

    private int _profileFps = 60;
    private int _frameLimit = -1;

    internal void LimitFrames(int requested, int profile)
    {
        if (_frameLimit == requested && _profileFps == profile) return;
        _frameLimit = requested;
        _profileFps = profile;
        Engine.MaxFps = requested > 0 ? Math.Min(requested, profile) : profile;
    }

    public bool ApplyTiming(PlayerPrefs prefs, out string error)
    {
        error = "";
        if (!ValidFrameLimit(prefs.FrameLimit)) error = "Choose a supported frame rate limit.";
        else if (VSyncAvailable && !SetSync(prefs.VSync))
            error = "This display did not accept the requested VSync mode.";
        else LimitFrames(prefs.FrameLimit, _profileFps);
        return error.Length == 0;
    }

    public bool BeginTrial(PlayerPrefs candidate, out string error)
    {
        error = "";
        if (Pending) error = "Finish the current display confirmation first.";
        else if (!Available || MonitorCount == 0) error = "Run the game in its own window to change displays.";
        else if (!ValidMonitor(candidate.Monitor)) error = "The selected display is no longer available.";
        else if (!ValidSize(candidate.Monitor, candidate.WindowWidth, candidate.WindowHeight))
            error = "This window size no longer fits the selected display. Choose Automatic.";
        if (error.Length != 0) return false;

        var before = Snapshot();
        var target = Place(candidate, before);
        _trial = new(before, target, candidate, Time.GetTicksMsec() + (ulong)ConfirmationSeconds * 1000);
        return true;
    }

    public bool VerifyTrial(out string error)
    {
        error = "";
        if (_trial == null) error = "There is no active display change.";
        else if (SecondsRemaining == 0) error = "Display confirmation timed out.";
        else if (!Matches(_trial.Candidate)) error = "The display could not apply the requested window mode or size.";
        return error.Length == 0;
    }

    public void Accept()
    {
        if (_trial == null) return;
        if (_trial.Original.Mode is Window.ModeEnum.Windowed or Window.ModeEnum.Maximized)
            _windowed = _trial.Prefs.WindowWidth == _applied.WindowWidth
                && _trial.Prefs.WindowHeight == _applied.WindowHeight ? _trial.Original : null;
        _applied = _trial.Prefs;
        _trial = null;
    }

    public void Revert()
    {
        if (_trial == null) return;
        var target = _trial.Original;
        _trial = null;
        if (!Available || MonitorCount == 0) return;
        if (target.Screen < 0 || target.Screen >= MonitorCount)
        {
            RestoreSafeWindow();
            return;
        }
        SetWindow(target);
        if (!Matches(target)) RestoreSafeWindow();
    }

    private Geometry Snapshot() => new(window.Mode, window.CurrentScreen, window.Size, window.Position);

    private bool Matches(Geometry target) => target.Screen >= 0 && target.Screen < MonitorCount
        && window.CurrentScreen == target.Screen && window.Mode == target.Mode
        && (target.Mode != Window.ModeEnum.Windowed || window.Size == target.Size);

    private Geometry Place(PlayerPrefs prefs, Geometry before)
    {
        int screen = Screen(prefs.Monitor);
        var work = DisplayServer.ScreenGetUsableRect(screen);
        Geometry target;
        if (prefs.Fullscreen)
            target = new(Window.ModeEnum.Fullscreen, screen, DisplayServer.ScreenGetSize(screen),
                DisplayServer.ScreenGetPosition(screen));
        else if (before.Mode == Window.ModeEnum.Fullscreen && _windowed is { } restore && restore.Screen == screen
            && prefs.WindowWidth == _applied.WindowWidth && prefs.WindowHeight == _applied.WindowHeight)
            target = restore;
        else
        {
            Vector2I size = prefs.WindowWidth > 0 ? new(prefs.WindowWidth, prefs.WindowHeight) : FittedSize(work);
            target = new(Window.ModeEnum.Windowed, screen, size, work.Position + (work.Size - size) / 2);
        }
        SetWindow(target);
        return target;
    }

    private static Vector2I FittedSize(Rect2I work)
    {
        var room = Room(work.Size);
        var ratio = Math.Min(1d, Math.Min((double)room.X / ProjectSize.X, (double)room.Y / ProjectSize.Y));
        return new(Math.Max(1, (int)(ProjectSize.X * ratio)), Math.Max(1, (int)(ProjectSize.Y * ratio)));
    }

    private void RestoreSafeWindow()
    {
        int screen = Screen(-1);
        var work = DisplayServer.ScreenGetUsableRect(screen);
        var size = FittedSize(work);
        SetWindow(new(Window.ModeEnum.Windowed, screen, size, work.Position + (work.Size - size) / 2));
    }

    private void SetWindow(Geometry target)
    {
        if (window.Mode != Window.ModeEnum.Windowed) window.Mode = Window.ModeEnum.Windowed;
        if (window.CurrentScreen != target.Screen) window.CurrentScreen = target.Screen;
        if (target.Mode != Window.ModeEnum.Windowed)
        {
            window.Mode = target.Mode;
            return;
        }
        // Positions describe the client area. Keep all decorations reachable, even on a
        // display with a negative desktop origin or a newly moved task bar.
        var work = DisplayServer.ScreenGetUsableRect(target.Screen);
        var borders = (window.GetSizeWithDecorations() - window.Size).Max(Vector2I.Zero);
        var inset = window.Position - window.GetPositionWithDecorations();
        var size = target.Size.Min((work.Size - borders).Max(Vector2I.One));
        window.Size = size;
        var minimum = work.Position + inset;
        window.Position = target.Position.Max(minimum).Min((work.End - size - borders + inset).Max(minimum));
    }
}
