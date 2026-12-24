using Godot;

namespace VerticalDistrict.Game;

internal enum SettingsOrigin { Title, Pause, Manage, Gameplay }

public partial class Main
{
    private DistrictDisplay _display = null!;
    private SettingsControls? _settingsScreen;
    private Button _pauseSettings = null!;
    internal PlayerPrefs Preferences => _preferences.Current;
    internal PlayerPrefs EnvironmentPreferences => _settingsScreen?.EnvironmentPreview ?? Preferences;
    internal Window? HintDialog => _managementWindows.FirstOrDefault(w => w.Visible && w.HasFocus());
    internal bool SettingsActive => _settingsScreen != null;
    private TitleScreen? TitleMenu => GetNodeOrNull<TitleScreen>("TitleScreen");

    private bool CanOpenTitleInterface => !SettingsActive && TitleMenu?.AllowInterface == true &&
        !_managementWindows.Any(w => w.Visible);

    // Independent full-screen roots. The backdrop keeps the original unscaled viewport.
    private void FitTitleAndSettings()
    {
        if (UiSize.X < 1 || UiSize.Y < 1) return;
        TitleMenu?.FitInterface(UiSize, UiScale, UiTextFactor);
        _settingsScreen?.FitInterface(UiSize, UiScale, UiTextFactor);
    }

    internal void OpenPauseMenu()
    {
        if (!_initialized || BlocksWorldInput) return;
        ReleaseSearchFocus();
        Canvas.CancelFloorDrag();
        Canvas.CancelTransportDraft();
        _menu.PopupCentered();
        _menu.GetOkButton().GrabFocus();
    }

    internal void OpenSettings(SettingsOrigin origin, bool toggleScreen = false, bool performance = false, bool sizing = false)
    {
        if (SettingsActive) return;
        var priorFocus = origin == SettingsOrigin.Pause ? _menu.GuiGetFocusOwner() : GetViewport().GuiGetFocusOwner();
        if (origin != SettingsOrigin.Title)
        {
            if (!_initialized || _reset.Visible || _managementWindows.Any(w => w != _menu && w.Visible)) return;
            if (!sizing)
            {
                ReleaseSearchFocus();
                Canvas.CancelFloorDrag();
                Canvas.CancelTransportDraft();
            }
            _menu.Hide();
        }
        var screen = GD.Load<PackedScene>("res://Scenes/Settings.tscn").Instantiate<SettingsControls>();
        _settingsScreen = screen;
        AddChild(screen);
        screen.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        screen.Open(origin, _preferences, _display, _audio, ApplyRuntime,
            PreviewMotion, () => CloseSettings(origin, sizing, priorFocus), toggleScreen, performance, () => (_cpu.Status, _workers.Metrics));
        if (sizing) screen.OpenSizing(true);
        FitTitleAndSettings();
        ConfigureCpu();
    }

    private void PreviewMotion(bool reduced)
    {
        TitleMenu?.PreviewMotion(reduced);
        // Settings holds the simulation and its normal per-frame canvas redraws.
        if (_initialized && IsInstanceValid(Canvas)) Canvas.QueueRedraw();
    }

    private void CloseSettings(SettingsOrigin origin, bool sizing, Control? priorFocus)
    {
        if (_settingsScreen == null) return;
        _settingsScreen.Hide();
        _settingsScreen.QueueFree();
        _settingsScreen = null;
        if (origin == SettingsOrigin.Title && !sizing) TitleMenu?.CloseSettings();
        else if (origin == SettingsOrigin.Manage)
        {
            RefreshManage();
            _manageNav[AnalyticsOpen ? "Analytics" : _managePage].GrabFocus();
        }
        else if (origin == SettingsOrigin.Pause)
        {
            // The pause window owns the clock again on the same input tick.
            _menu.PopupCentered();
            _pauseSettings.GrabFocus();
        }
        if (sizing && IsInstanceValid(priorFocus) && priorFocus!.IsVisibleInTree()) priorFocus.GrabFocus();
        ConfigureCpu();
    }

    // Called with either the candidate or the last committed preferences on rollback.
    // No setting advances the clock, reopens a save or changes the runner's chosen speed.
    private void ApplyRuntime(PlayerPrefs values)
    {
        DistrictSettings.ApplyAudio(values);
        DistrictInput.Apply(values.Bindings);
        ProjectSettings.SetSetting("gui/timers/tooltip_delay_sec", values.TooltipDelay);
        ApplyContrast(values.HighContrast);
        TitleMenu?.UpdateSettings(values);
        if (_initialized && IsInstanceValid(Canvas)) Canvas.QueueRedraw();
    }

    private void PreferencesCommitted(PlayerPrefs values)
    {
        _saves.Configure(_preferences.AutosaveMinutes, values.AutosaveSlots);
        ConfigureCpu();
        if (!_initialized) return;
        RefreshBindingHints();
        Refresh();
    }

    private void ApplyContrast(bool strong)
    {
        Theme.SetColor("font_color", "Label", strong ? Colors.White : Ink);
        foreach (var type in new[] { "Button", "OptionButton", "LineEdit" })
        {
            Theme.SetColor("font_color", type, strong ? Colors.White : Ink);
            Theme.SetColor("font_disabled_color", type, strong ? new Color("bdd1e6") : Muted.Darkened(.25f));
            var normal = type == "LineEdit" ? Box("0b1727","415c79",5) : Box("14263c","415c79",6);
            Theme.SetStylebox("normal", type, strong ? Box("040e1a", "97bddc", 2) : normal);
            Theme.SetStylebox("focus", type, strong ? Box("10334a", "fff2a1", 2) : Box("183453", "76cdfa", 6));
        }
        Theme.SetStylebox("panel", "AcceptDialog", strong ? Box("030d19", "badfff", 2) : Box("0e1e32", "3f6387", 5));
    }
}
