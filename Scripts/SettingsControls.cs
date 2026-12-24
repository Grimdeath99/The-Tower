using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

/// <summary>One draft and one modal stack for both ways into the settings screen.</summary>
public partial class SettingsControls : Control
{
    internal enum Section { Display, Audio, Controls, Interface, Saving, Backgrounds, Performance }
    private enum Overlay { None, Listening, Conflict, Trial }
    private Overlay _overlay;
    private Section _category;
    private DistrictSettings _store = null!;
    private DistrictDisplay _display = null!;
    private DistrictAudio _audio = null!;
    private Action<PlayerPrefs> _runtime = null!;
    private Action<bool> _motion = null!;
    private Action _close = null!;
    private bool _closing, _openedFromCpu;
    private ulong _verifyAfter;
    private Control? _dialogOrigin;
    private (string Id, string Name, int Slot)? _capture;
    private Key _openingKey, _downKey;
    private bool _openingMouse;
    private string _replacement = "";
    private int _seconds;
    internal PlayerPrefs Draft { get; private set; } = null!;
    internal PlayerPrefs? EnvironmentPreview { get; private set; }
    internal bool Dirty => Draft != _store.Current || Game.SizingDirty;
    internal bool Listening => _overlay == Overlay.Listening;

    internal void Open(SettingsOrigin origin, DistrictSettings store, DistrictDisplay display, DistrictAudio audio,
        Action<PlayerPrefs> runtime, Action<bool> motion, Action close, bool toggleScreen, bool performance,
        Func<(CpuStatus Status, WorkerMetrics Pool)> readCpu)
    {
        _openedFromCpu = performance;
        _readCpu = readCpu;
        _store = store;
        _display = display;
        _audio = audio;
        _runtime = runtime;
        _motion = motion;
        _close = close;
        Draft = store.Current;
        BuildScreen(origin);
        Select(performance ? Section.Performance : Section.Display);
        Message(string.Join(" ", new[] { store.LoadWarning, display.StartupWarning }.Where(s => s.Length > 0)), true);
        if (toggleScreen)
        {
            Edit(Draft with { Fullscreen = !Draft.Fullscreen });
            Populate();
            Apply();
        }
    }

    private void Edit(PlayerPrefs next, bool preview = false)
    {
        Draft = next;
        if (preview) Preview(next);
        Message("");
        UpdateActions();
    }

    private void Preview(PlayerPrefs values)
    {
        EnvironmentPreview = values;
        DistrictSettings.ApplyAudio(values);
        _motion(values.ReducedMotion);
    }

    private void ResetCategory()
    {
        var d = new PlayerPrefs();
        var next = _category switch
        {
            Section.Display => Draft with {
                Fullscreen = DistrictDisplay.Available ? d.Fullscreen : Draft.Fullscreen,
                WindowWidth = DistrictDisplay.Available ? d.WindowWidth : Draft.WindowWidth,
                WindowHeight = DistrictDisplay.Available ? d.WindowHeight : Draft.WindowHeight,
                Monitor = DistrictDisplay.Available ? d.Monitor : Draft.Monitor,
                FrameLimit = d.FrameLimit, VSync = DistrictDisplay.VSyncAvailable ? d.VSync : Draft.VSync },
            Section.Performance => Draft with { Cpu = d.Cpu },
            Section.Audio => Draft with { MasterVolume = d.MasterVolume, Volume = d.Volume,
                InterfaceVolume = d.InterfaceVolume, MusicVolume = d.MusicVolume },
            Section.Controls => Draft with { Bindings = d.Bindings, PanSpeed = d.PanSpeed,
                DragSensitivity = d.DragSensitivity, ZoomSensitivity = d.ZoomSensitivity,
                EdgeScroll = d.EdgeScroll, EdgeSpeed = d.EdgeSpeed },
            Section.Interface => Draft with { TooltipDelay = d.TooltipDelay,
                ReducedMotion = d.ReducedMotion, HighContrast = d.HighContrast },
            Section.Saving => Draft with { AutosaveMinutes = d.AutosaveMinutes, AutosaveEnabled = d.AutosaveEnabled,
                AutosaveSlots = d.AutosaveSlots },
            Section.Backgrounds => Draft with { BackgroundQuality = d.BackgroundQuality, AmbientAnimation = d.AmbientAnimation,
                BackgroundParallax = d.BackgroundParallax, DecorativeWeather = d.DecorativeWeather },
            _ => Draft
        };
        if (InterfaceActive) Game.PreviewSizing(InterfaceChoice.Default);
        Edit(next, true);
        Populate();
        _reset.GrabFocus();
    }

    private void Apply()
    {
        if (_overlay != Overlay.None) return;
        PreviewDraftSize();
        if (!Dirty)
        {
            if (_sizingShortcut && InterfaceActive) Cancel();
            return;
        }
        if (!DistrictSettings.TryValidate(Draft, out var error)) { Failed(error); return; }
        if (!DistrictDisplay.Risky(_store.Current, Draft)) { Commit(); return; }
        if (!_display.BeginTrial(Draft, out error)) { Failed(error); return; }
        _verifyAfter = Time.GetTicksMsec() + 450;
        _seconds = _display.SecondsRemaining;
        ShowDialog(Overlay.Trial, _apply, "Keep this display?", Countdown(), "Keep", "Revert");
    }

    private string Countdown() => $"The previous window will return in {_seconds} seconds. Keep applies all pending changes.";

    private void Commit()
    {
        if (_display.Pending && !_display.VerifyTrial(out var failure)) { Revert(failure); return; }
        var previousSize = Game.AppliedSizing;
        // A size-only edit doesn't need to touch settings.cfg or the CPU profile.
        if (!Game.SaveSizing())
        {
            Failed("Could not save vd_interface.cfg. Check that the profile is writable, then retry Apply or Cancel.");
            return;
        }
        if (Draft != _store.Current)
        {
            try
            {
                if (!_display.ApplyTiming(Draft, out var error)) { RestoreAfterFailure(error); return; }
                _runtime(Draft);
                if (!_store.TryCommit(Draft, out error)) { RestoreAfterFailure(error); return; }
                _display.Accept();
            }
            catch (Exception ex) { RestoreAfterFailure("Could not apply preferences. " + ex.Message); return; }
        }

        void RestoreAfterFailure(string error)
        {
            // Leave both drafts available for retry if the general preferences write failed.
            var pending = Game.CurrentSizing;
            if (previousSize != pending)
            {
                Game.PreviewSizing(previousSize);
                if (!Game.SaveSizing()) error += " Could not restore vd_interface.cfg.";
                Game.PreviewSizing(pending);
            }
            Failed(error);
        }
        Dismiss();
        Draft = _store.Current;
        EnvironmentPreview = null;
        if (_sizingShortcut && InterfaceActive) { Cancel(); return; }
        StyleScreen();
        Populate();
        _tabs[(int)_category].GrabFocus();
        Message("Settings applied.");
    }

    private void Failed(string reason)
    {
        _display.Revert();
        Dismiss();
        _display.ApplyTiming(_store.Current, out var rollbackError);
        EnvironmentPreview = null;
        _runtime(_store.Current);
        _audio.StopTest();
        UpdateActions();
        Message((reason + " " + rollbackError).Trim(), true);
    }

    private void Revert(string reason)
    {
        _display.Revert();
        var saved = _store.Current;
        Draft = Draft with { Fullscreen = saved.Fullscreen, Monitor = saved.Monitor,
            WindowWidth = saved.WindowWidth, WindowHeight = saved.WindowHeight };
        Dismiss();
        Populate();
        if (_apply.Disabled) _tabs[(int)_category].GrabFocus();
        Message(reason, true);
    }

    private void StopPreviews()
    {
        _display.Revert();
        _audio.StopTest();
        Preview(_store.Current);
    }

    private void Cancel()
    {
        if (_closing) return;
        _closing = true;
        Game.CancelSizing();
        StopPreviews();
        SetProcessInput(false);
        _close();
    }

    public override void _ExitTree()
    {
        if (!_closing && _store != null) StopPreviews();
    }

    public override void _Process(double delta)
    {
        if (PerformanceOpen && !_closing) RefreshCpuStatus();
        if (_overlay != Overlay.Trial || _closing) return;
        var left = _display.SecondsRemaining;
        if (left == 0) { Revert("Time expired. Previous display restored."); return; }
        if (Time.GetTicksMsec() >= _verifyAfter && !_display.VerifyTrial(out var error))
        { Revert(error); return; }
        if (_seconds == left) return;
        _seconds = left;
        _dialogBody.Text = Countdown();
    }

    public override void _Notification(int what)
    {
        if ((what == NotificationApplicationFocusIn || what == NotificationWMWindowFocusIn)
            && _overlay == Overlay.Trial && !_closing && _display.SecondsRemaining == 0)
            Revert("Time expired. Previous display restored.");
    }

    private void Listen(Button button, string id, string name, int slot)
    {
        _capture = (id, name, slot);
        _openingKey = _downKey;
        _openingMouse = Input.IsMouseButtonPressed(MouseButton.Left);
        ShowDialog(Overlay.Listening, button, "Press a key", $"Choose a key for {name}. Escape cancels listening.", "", "Cancel");
    }

    private void CaptureKey(Key key)
    {
        if (_capture is not { } target) return;
        var conflict = DistrictInput.Conflict(Draft.Bindings, target.Id, target.Slot, key);
        _replacement = DistrictInput.Assign(Draft.Bindings, target.Id, target.Slot, key);
        if (conflict == null) { ReplaceBinding(); return; }
        ShowDialog(Overlay.Conflict, _dialogOrigin!, "Key already assigned",
            $"Use {DistrictInput.Label(key)} for {target.Name} instead of {conflict}? " + DistrictInput.Replacement(Draft.Bindings, target.Id, target.Slot, key),
            "Replace", "Cancel");
    }

    private void ReplaceBinding()
    {
        Edit(Draft with { Bindings = _replacement });
        foreach (var (key, button) in _keys)
            button.Text = DistrictInput.Label(DistrictInput.Get(Draft.Bindings, key.Id, key.Slot));
        Dismiss();
    }

    private void Decline()
    {
        if (_overlay == Overlay.Trial) Revert("Previous display restored.");
        else Dismiss();
    }

    public override void _Input(InputEvent input)
    {
        if (_closing || _store == null || !Visible) return;
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }) _openingMouse = false;
        if (input is not InputEventKey e) return;
        var key = e.Keycode != Key.None ? e.Keycode : e.PhysicalKeycode;
        if (!e.Echo) _downKey = e.Pressed ? key : Key.None;
        if (!e.Pressed && key == _openingKey) _openingKey = Key.None;
        if (e.Pressed && !e.Echo && key == Key.Escape)
        {
            GetViewport().SetInputAsHandled();
            if (_overlay != Overlay.None) Decline();
            else Cancel();
            return;
        }
        if (Listening)
        {
            GetViewport().SetInputAsHandled();
            if (!e.Pressed || e.Echo || _openingKey != Key.None || _openingMouse) return;
            bool allowCommand = _capture is { } target && DistrictInput.SupportsCommand(target.Id);
            if (allowCommand && key is Key.Ctrl or Key.Meta) return;
            bool command = allowCommand && e.IsCommandOrControlPressed() && !(e.CtrlPressed && e.MetaPressed);
            if (DistrictInput.IsSizingKey(command ? key | DistrictInput.Command : key))
            {
                _dialogBody.Text = "That key controls interface size. Choose another key or press Escape.";
                return;
            }
            if (e.AltPressed || e.ShiftPressed || (!command && (e.CtrlPressed || e.MetaPressed)) || !DistrictInput.Supported(key))
            {
                _dialogBody.Text = allowCommand
                    ? $"Choose a key on its own or with {DistrictInput.CommandLabel}. Escape cancels."
                    : "Choose one unmodified letter, number, function or navigation key. Escape cancels.";
                return;
            }
            CaptureKey(command ? key | DistrictInput.Command : key);
            return;
        }
        if (!e.Pressed) return;
        if (_overlay == Overlay.None && GetViewport().GuiGetFocusOwner() is not (LineEdit or TextEdit) && !e.Echo && key == Key.F6 && !e.CtrlPressed && !e.MetaPressed && !e.AltPressed && !e.ShiftPressed)
        {
            GetViewport().SetInputAsHandled();
            if (InterfaceActive) Cancel();
            else OpenSizing();
            return;
        }
        if (InterfaceActive && _overlay == Overlay.None && !e.Echo && (e.CtrlPressed || e.MetaPressed) &&
            key is Key.Enter or Key.KpEnter)
        {
            GetViewport().SetInputAsHandled();
            Apply();
            return;
        }
        if (_overlay == Overlay.None && _origin == SettingsOrigin.Gameplay && PerformanceOpen &&
            DistrictInput.Match(e, false) == "performance")
        {
            GetViewport().SetInputAsHandled();
            Cancel();
            return;
        }
        if (HandleNavigation(e, key)) GetViewport().SetInputAsHandled();
    }
}
