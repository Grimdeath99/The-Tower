using Godot;
using System.IO;

namespace VerticalDistrict.Game;

public partial class Main
{
    private static readonly Guid RestartProfile = OS.GetCmdlineUserArgs()
        .Where(arg => arg.StartsWith("--settings-restart=", StringComparison.Ordinal))
        .Select(arg => Guid.TryParseExact(arg.Split('=')[1], "N", out var id) ? id : Guid.Empty)
        .FirstOrDefault();
    private static readonly string SettingsTestDirectory = ProjectSettings.GlobalizePath("res://artifacts/settings-tests/" +
        (RestartProfile == Guid.Empty ? Guid.NewGuid() : RestartProfile).ToString("N"));

    private void InitializeSettingsChecks()
    {
        if (RestartProfile != Guid.Empty || OS.GetCmdlineUserArgs().Contains("--settings-smoke"))
            Callable.From(VerifySettings).CallDeferred();
    }

    private async Task DrainSettingsTestAudio()
    {
        // A simulated month or a long file test can consume a whole timer in one frame.
        // Stop dispatching alerts and give the mixer actual wall time to retire the final save cue.
        SetProcess(false);
        _audio.StopAll();
        ulong deadline = Time.GetTicksMsec() + 450;
        do await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        while (Time.GetTicksMsec() < deadline);
    }

    private async void VerifySettings()
    {
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException(detail);
        }
        async Task Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        T Field<T>(string name) where T : Control => (T)(_settingsScreen!.FindChild(name, true, false)
            ?? throw new InvalidOperationException("Missing control " + name));
        void Send(Key key, bool pressed, bool repeat = false) => GetViewport().PushInput(
            new InputEventKey { Keycode = key, PhysicalKeycode = key, Echo = repeat, Pressed = pressed }, true);
        void KeyPress(Key key) { Send(key, true); Send(key, false); }
        async Task Click(Control target)
        {
            var position = target.GetGlobalTransformWithCanvas() * (target.Size / 2);
            var view = GetViewport();
            if (target.GetViewport() is Window popup && popup != GetWindow()) position += popup.Position;
            view.PushInput(new InputEventMouseMotion { Position = position }, true);
            foreach (bool down in new[] { true, false })
                view.PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = position }, true);
            await Frames();
        }
        Task Hit(string name) => Click(Field<Button>(name));
        async Task Capture(string name)
        {
            if (DisplayServer.GetName() == "headless") return;
            await Frames();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            Check(image.SavePng(ProjectSettings.GlobalizePath("res://artifacts/settings-" + name + ".png")) == Error.Ok, "Capture " + name);
        }
        string config = Path.Combine(SettingsTestDirectory, "settings.cfg");
        try
        {
            await Frames(8);
            if (RestartProfile != Guid.Empty)
            {
                Check(TitleMenu != null && !_initialized && _preferences.LoadWarning == ""
                    && Mathf.IsEqualApprox(UiTextFactor, 1.3f) && Preferences is { HighContrast: true, AutosaveMinutes: 7, AutosaveSlots: 2, MusicVolume: .23,
                        BackgroundQuality: 1, AmbientAnimation: false, BackgroundParallax: false, DecorativeWeather: false }
                    && Math.Abs(AudioServer.GetBusVolumeLinear(AudioServer.GetBusIndex("Music")) - .23) < .001
                    && Engine.MaxFps == (Preferences.FrameLimit == 30 ? 30 : 60)
                    && InputMap.ActionGetEvents("vd_pause").OfType<InputEventKey>().Any(e => e.Keycode == Key.Y),
                    "Fresh process lost preferences");
                if (DistrictDisplay.Available)
                {
                    Check(GetWindow().Mode == Window.ModeEnum.Windowed && GetWindow().Size == new Vector2I(960, 540)
                        && Engine.MaxFps == 30, "Startup lost accepted display");
                    var invalid = new DistrictDisplay(GetWindow());
                    invalid.Startup(Preferences with { Fullscreen = true, Monitor = 99999 });
                    Check(invalid.StartupWarning.Length > 0 && GetWindow().Mode == Window.ModeEnum.Windowed
                        && DisplayServer.ScreenGetUsableRect(GetWindow().CurrentScreen).Encloses(
                            new Rect2I(GetWindow().Position, GetWindow().Size)), "Missing display fallback");
                }
                await DrainSettingsTestAudio();
                GD.Print("SETTINGS_RESTART_PASS: fresh startup, audio levels, key bindings, presentation and schedule.");
                GetTree().Quit();
                return;
            }
            SettingsStorageTests.Verify(SettingsTestDirectory);
            var title = TitleMenu!;
            var entry = title.GetNode<Button>("Home/Settings");
            await Click(entry);
            Check(SettingsActive && !_initialized && _settingsScreen!.Draft == Preferences && Field<Button>("Apply").Disabled,
                "Title settings opened a tower or an uncommitted draft");
            await Capture("display");
            await Hit("TabPerformance");
            Check(_settingsScreen!.PerformanceOpen && Field<Button>("Apply").Disabled &&
                Field<OptionButton>("CpuProfile").Selected == 1 && Field<OptionButton>("CpuScaling").Selected == 0,
                "CPU defaults missing on title screen");
            await Choose("CpuMaxWorkers", 1);
            Check(_settingsScreen.Draft.Cpu.MaxWorkers == 0 && Preferences.Cpu.MaxWorkers == -1 &&
                Field<Label>("CpuPreview").Text.Contains("Single core") && !_initialized, "CPU draft changed the title session");
            await Hit("InterfaceButton");
            Check(!InterfaceOpen && _settingsScreen.PerformanceOpen && _settingsScreen.Draft.Cpu.MaxWorkers == 0 &&
                Field<Label>("Status").Text.Contains("Apply"), "Pending CPU edits were lost or silently committed");
            await Hit("ResetCategory");
            Check(!_settingsScreen.Dirty && _settingsScreen.Draft.Cpu == Preferences.Cpu, "CPU reset changed other settings");
            KeyPress(Key.F6);
            await Frames();
            Check(InterfaceOpen && !_settingsScreen.PerformanceOpen, "CPU page did not yield to Interface");
            KeyPress(Key.Escape);
            await Frames();
            Check(!InterfaceOpen && !SettingsActive && Preferences.Cpu.MaxWorkers == -1, "CPU sizing cancel");
            await Click(entry);
            await Hit("TabDisplay");
            KeyPress(Key.Down);
            KeyPress(Key.Right);
            Check(GetViewport().GuiGetFocusOwner() == Field<HSlider>("MasterVolume"), "Keyboard navigation to volume");
            KeyPress(Key.Home);
            Check(AudioServer.IsBusMute(0) && _settingsScreen!.Dirty && !File.Exists(config), "Audio preview");
            await Hit("TestSound");
            KeyPress(Key.Escape);
            await Frames();
            Check(!SettingsActive && GetViewport().GuiGetFocusOwner() == entry && !AudioServer.IsBusMute(0)
                && _audio.GetNode<AudioStreamPlayer>("TestCue").Stream == null, "Preview rollback or title focus");
            await Click(entry);
            await Hit("TabAudio");
            Field<HSlider>("MusicVolume").Value = .23;
            await Capture("audio");
            await Hit("Apply");
            Check(File.Exists(config) && Preferences.MusicVolume == .23 && !_settingsScreen!.Dirty, "Apply");
            Field<HSlider>("MusicVolume").Value = 0;
            await Hit("Cancel");
            Check(!AudioServer.IsBusMute(AudioServer.GetBusIndex("Music")) && Preferences.MusicVolume == .23, "Apply then Cancel");
            await Click(entry);
            await Hit("TabAudio");
            await Hit("ResetCategory");
            Check(_settingsScreen!.Dirty && _settingsScreen.Draft.MusicVolume == .4, "Reset preview");
            await Hit("Cancel");
            Check(DistrictSettings.Load(config).Current == Preferences && Preferences.MusicVolume == .23, "Reset committed early");
            await Click(entry);
            await Hit("TabAudio");
            Field<HSlider>("MasterVolume").Value = 0;
            await Hit("TabBackgrounds");
            await Hit("AmbientAnimation");
            Check(!EnvironmentPreferences.AmbientAnimation && Preferences.AmbientAnimation && !_initialized,
                "Preview opened a tower or changed the settings store");
            using (var locked = File.Open(config, FileMode.Open, System.IO.FileAccess.Read, FileShare.None))
                await Hit("Apply");
            Check(_settingsScreen!.Dirty && !AudioServer.IsBusMute(0) && Field<Label>("Status").Text.Contains("Could not write")
                && EnvironmentPreferences == Preferences && !_settingsScreen.Draft.AmbientAnimation,
                "Write failure did not preserve draft and roll back runtime");
            await Hit("Cancel");
            await Click(entry);
            await Hit("TabControls");
            var floor = Field<Button>("Key_floor_0");
            floor.GrabFocus();
            await Frames();
            KeyPress(Key.Enter);
            Check(_settingsScreen!.Listening, "Capture did not start");
            Send(Key.F, true, true);
            Check(_settingsScreen.Listening, "Key echo was captured");
            KeyPress(Key.Escape);
            Check(SettingsActive && !_settingsScreen.Listening && !_settingsScreen.Dirty, "Escape exited too far");
            KeyPress(Key.Enter);
            KeyPress(Key.L);
            Check(Field<Button>("AcceptChoice").Visible && !_settingsScreen.Dirty, "Conflict did not ask for confirmation");
            await Capture("conflict");
            KeyPress(Key.Escape);
            Check(!_settingsScreen.Dirty && GetViewport().GuiGetFocusOwner() == floor, "Declining conflict");
            KeyPress(Key.Enter);
            KeyPress(Key.L);
            KeyPress(Key.Tab);
            KeyPress(Key.Enter);
            Check(_settingsScreen.Dirty && DistrictInput.Get(_settingsScreen.Draft.Bindings, "lobby", 0) == Key.F &&
                InputMap.ActionGetEvents("vd_floor").OfType<InputEventKey>().First().Keycode == Key.F, "Premature or broken key swap");
            await Hit("Apply");
            Check(InputMap.ActionGetEvents("vd_floor").OfType<InputEventKey>().First().Keycode == Key.L, "Key swap not active");
            await Hit("ResetCategory");
            await Hit("Cancel");
            Check(Preferences.Bindings != "" && DistrictSettings.Load(config).Current == Preferences, "Binding reset cancel");
            await Click(entry);
            await Hit("TabControls");
            await Hit("ResetCategory");
            await Hit("TabInterface");
            var controlsDraft = _settingsScreen!.Draft;
            Check(Field<CheckButton>("InterfaceAuto").ButtonPressed && !Field<HSlider>("MenuScale").Editable,
                "Interface should contain the size controls with Auto enabled");
            Field<HSlider>("TextScale").Value = 130;
            await Frames(5);
            Check(InterfaceOpen && Mathf.IsEqualApprox(UiTextFactor, 1.3f) && _settingsScreen.Draft == controlsDraft,
                "Sizing preview lost other settings edits");
            Check(SizingDirty && AppliedSizing.Text == 100, "Preview saved before Apply");
            Field<HSlider>("TooltipDelay").Value = .1;
            Field<CheckButton>("HighContrast").ButtonPressed = true;
            Check(InterfaceOpen && Preferences != _settingsScreen.Draft && Mathf.IsEqualApprox(UiTextFactor, 1.3f), "Combined size and preference draft");
            await Hit("Apply");
            Check(!SizingDirty && AppliedSizing.Text == 130 && Mathf.IsEqualApprox(UiTextFactor, 1.3f)
                && Preferences.Bindings == "" && Preferences.HighContrast, "Scale & controls Apply");
            await Capture("interface");
            var hintTarget = Field<HSlider>("TooltipDelay");
            Field<ScrollContainer>("Options").EnsureControlVisible(hintTarget);
            await Frames(4);
            var tip = GetNode<Label>("DistrictHints/DistrictTip");
            var hoverStart = Time.GetTicksMsec();
            // The desktop can deliver another pointer position between injected frames.
            do
            {
                GetViewport().PushInput(new InputEventMouseMotion {
                    Position = hintTarget.GetGlobalTransformWithCanvas() * (hintTarget.Size / 2) }, true);
                await Frames(1);
            } while (!tip.Visible && Time.GetTicksMsec() - hoverStart < 1500);
            var hoverTime = Time.GetTicksMsec() - hoverStart;
            Check(hoverTime >= 100 && tip.Visible && tip.Text.Contains("applied delay") && Preferences.TooltipDelay == .1,
                $"Tooltip delay {hoverTime} ms, hovered {GetViewport().GuiGetHoveredControl()?.Name}");
            GD.Print($"SETTINGS_TOOLTIP_PASS: {hoverTime} ms including frame delivery.");
            await Hit("Cancel");

            // Open and close repeatedly. Returning to the title must never instantiate a session.
            for (int i = 0; i < 5; i++)
            {
                KeyPress(Key.Enter);
                await Frames();
                Check(SettingsActive && GetViewport().GuiGetFocusOwner() == Field<Button>("TabDisplay"), "Entry " + i);
                KeyPress(Key.Escape);
                await Frames();
                Check(!SettingsActive && GetViewport().GuiGetFocusOwner() == entry && !_initialized, "Exit " + i);
            }
            Check(FindChildren("TitleMusic", "", true, false).Count == 1, "Duplicate music player");
            await Click(title.GetNode<Button>("Home/NewGame"));
            await Click((Button)title.FindChild("StartGame", true, false));
            var start = Time.GetTicksMsec();
            while (!_initialized && Time.GetTicksMsec() < start + 8000) await Frames();
            Check(_initialized, "Tower startup");
            _runner.SetSpeed(4);
            KeyPress(Key.P);
            await Frames();
            Check(_menu.Visible && _runner.Speed == 4, "Open pause");
            await Click(_menu.GetOkButton());
            Check(!_menu.Visible && _runner.Speed == 4, "Resume after keyboard pause");
            await Click(_pauseMenuButton);
            Check(_menu.Visible && !SettingsActive && BlocksWorldInput && _runner.Speed == 4,
                "The top-right gear must pause the game and preserve speed");
            var snapshot = Session.Serialize();
            await Click(_pauseSettings);
            Check(SettingsActive && !_menu.Visible && BlocksWorldInput && Session.Serialize() == snapshot, $"Pause origin. Active {SettingsActive}, menu {_menu.Visible}, focus {_menu.GuiGetFocusOwner()?.Name}, same {Session.Serialize()==snapshot}");
            KeyPress(Key.Space);
            KeyPress(Key.F);
            Check(ActiveTool == "select" && _runner.Speed == 4, "World input leaked");
            await Capture("paused");
            async Task Choose(string name, int index)
            {
                var choice = Field<OptionButton>(name);
                choice.Select(index);
                choice.EmitSignal(OptionButton.SignalName.ItemSelected, index);
                await Frames();
            }
            await Hit("TabBackgrounds");
            await Capture("backgrounds");
            var beforeScenery = Preferences;
            await Choose("BackgroundQuality", 0);
            foreach (var name in new[] { "AmbientAnimation", "BackgroundParallax", "DecorativeWeather" })
            {
                Field<ScrollContainer>("Options").EnsureControlVisible(Field<CheckButton>(name));
                await Frames();
                await Hit(name);
            }
            Check(EnvironmentPreferences is { BackgroundQuality: 0, AmbientAnimation: false,
                BackgroundParallax: false, DecorativeWeather: false } && Preferences == beforeScenery,
                "Low quality or background toggles failed to preview");
            await Hit("TabInterface");
            Field<CheckButton>("ReducedMotion").ButtonPressed = true;
            Check(EnvironmentPreferences.ReducedMotion && !Preferences.ReducedMotion, "Motion preference did not preview");
            await Hit("TabBackgrounds");
            await Hit("ResetCategory");
            Check(EnvironmentPreferences == beforeScenery with { ReducedMotion = true }, "Background reset crossed categories");
            await Hit("Cancel");
            Check(EnvironmentPreferences == beforeScenery && DistrictSettings.Load(config).Current == beforeScenery,
                "Cancelling a background preview changed the profile");
            await Click(_pauseSettings);
            await Hit("TabBackgrounds");
            await Choose("BackgroundQuality", 1);
            Field<CheckButton>("AmbientAnimation").ButtonPressed = false;
            Field<CheckButton>("BackgroundParallax").ButtonPressed = false;
            Field<CheckButton>("DecorativeWeather").ButtonPressed = false;
            await Hit("Apply");
            Check(!_settingsScreen!.Dirty && Preferences == beforeScenery with { BackgroundQuality = 1,
                AmbientAnimation = false, BackgroundParallax = false, DecorativeWeather = false }
                && EnvironmentPreferences == Preferences && DistrictSettings.Load(config).Current == Preferences,
                "Background Apply or reload failed");
            await Hit("ResetCategory");
            await Hit("Cancel");
            Check(EnvironmentPreferences == Preferences && Preferences.BackgroundQuality == 1
                && Session.Serialize() == snapshot && _runner.Speed == 4, "Preview rollback changed the paused tower");
            GD.Print("SETTINGS_BACKGROUND_PASS: low, medium, high, motion, weather, parallax, rollback and reload.");
            await Click(_pauseSettings);
            if (DistrictDisplay.Available)
            {
                var window = GetWindow();
                var original = (window.Size, window.Position, window.Mode);
                await Choose("FrameLimit", 0);
                // Use a fitting window for the unattended wait so a full-screen viewport needn't
                // cover another application for 15 seconds. The same trial handles either mode.
                await Choose("WindowSize", 1);
                Check(window.Size == original.Size && Engine.MaxFps == 60, "Display applied before confirmation");
                Engine.TimeScale = .05;
                var before = Time.GetTicksMsec();
                await Hit("Apply");
                Check(_display.Pending && window.Size == new Vector2I(960, 540) && DistrictSettings.Load(config).Current == Preferences,
                    "Unconfirmed geometry was saved or not shown");
                var heading = Field<ColorRect>("Confirm").FindChildren("*", "Label", true, false).OfType<Label>().First();
                heading.Text = "Testing timeout — please wait";
                while (_display.Pending && Time.GetTicksMsec() - before < 18000) await Frames(1);
                var elapsed = Time.GetTicksMsec() - before;
                Engine.TimeScale = 1;
                await Frames();
                Check(elapsed is >= 15000 and < 18000 && !_display.Pending && (window.Size,window.Position,window.Mode) == original,
                    $"Trial ended at {elapsed} ms. {Field<Label>("Status").Text} Window {window.Size} at {window.Position}");
                Check(_settingsScreen!.Draft.WindowWidth == 0 && _settingsScreen.Draft.FrameLimit == 30 && Preferences.FrameLimit == 0
                    && Session.Serialize() == snapshot, "Revert lost other edits or changed tower");
                GD.Print($"SETTINGS_TIMEOUT_PASS: {elapsed} ms at time scale 0.05, paused with 4x selected.");
                await Choose("WindowSize", 1);
                await Hit("Apply");
                await Capture("confirm");
                KeyPress(Key.Escape);
                await Frames();
                Check(!_display.Pending && SettingsActive && (window.Size, window.Position, window.Mode) == original, "Escape did not revert");
                await Choose("WindowSize", 1);
                await Hit("Apply");
                await Hit("AcceptChoice");
                Check(Preferences.WindowWidth == 960 && Preferences.FrameLimit == 30 && Engine.MaxFps == 30
                    && DistrictSettings.Load(config).Current == Preferences && window.Size == new Vector2I(960, 540), "Keep and persist");
                await Capture("small");
                window.Size = new Vector2I(2560, 1080);
                await Frames(6);
                Check(Field<Button>("Apply").GetGlobalRect().End.X < Size.X, "Ultrawide bounds");
                await Capture("wide");
                window.Size = new Vector2I(960, 540);
                await Frames(6);
            }
            await Hit("TabControls");
            var scroll = Field<ScrollContainer>("Options");
            KeyPress(Key.Right);
            for (int i = 0; i < 2 * DistrictInput.Actions.Length + 8 && GetViewport().GuiGetFocusOwner()?.Name != "Key_save_search_1"; i++) KeyPress(Key.Tab);
            await Frames();
            Check(GetViewport().GuiGetFocusOwner()?.Name == "Key_save_search_1" && scroll.ScrollVertical > 0
                && scroll.GetGlobalRect().Encloses(Field<Button>("Key_save_search_1").GetGlobalRect())
                && GetViewportRect().Encloses(Field<HBoxContainer>("ActionBar").GetGlobalRect()), "Scrolled keyboard focus or bar clipped");
            await Capture("keyboard");
            KeyPress(Key.Tab);
            Check(GetViewport().GuiGetFocusOwner() == Field<Button>("ResetCategory"), "Keyboard path to fixed actions");
            Field<Button>("Key_load_1").GrabFocus();
            KeyPress(Key.Enter);
            foreach (bool down in new[] { true, false })
                GetViewport().PushInput(new InputEventKey { Keycode = Key.K, Pressed = down, CommandOrControlAutoremap = true }, true);
            Check(!_settingsScreen!.Listening &&
                DistrictInput.Get(_settingsScreen.Draft.Bindings, "load", 1) == (DistrictInput.Command | Key.K),
                "Could not capture a modified Load shortcut");
            Field<Button>("Key_pause_1").GrabFocus();
            KeyPress(Key.Enter);
            KeyPress(Key.Y);
            Check(_settingsScreen!.Dirty && DistrictInput.Get(_settingsScreen.Draft.Bindings, "pause", 1) == Key.Y, "Alternate binding");
            await Hit("TabSaving");
            Field<HSlider>("AutosaveMinutes").Value = 7;
            Field<HSlider>("AutosaveSlots").Value = 2;
            await Hit("Apply");
            Check(Preferences.AutosaveMinutes == 7 && Preferences.AutosaveSlots == 2, "Saving controls");
            if (DistrictDisplay.Available)
            {
                await Hit("TabDisplay");
                await Choose("WindowMode", 1);
                await Hit("Apply");
                Check(_display.Pending, "Missing teardown trial");
                CloseSettings(SettingsOrigin.Pause, false, null);
                await Frames(5);
                Check(!_display.Pending && GetWindow().Size == new Vector2I(960,540) && !DistrictSettings.Load(config).Current.Fullscreen,
                    "Closing trial must restore committed geometry");
            }
            else await Hit("Cancel");
            Check(_menu.Visible && _menu.GuiGetFocusOwner() == _pauseSettings && Session.Serialize() == snapshot && _runner.Speed == 4,
                "Pause focus, speed or tower state");
            await Click(_pauseSettings);
            KeyPress(Key.Escape);
            await Frames();
            Check(_menu.Visible && _menu.GuiGetFocusOwner() == _pauseSettings && Session.Serialize() == snapshot && _runner.Speed == 4,
                "Escape did not restore pause focus");
            _menu.Hide();
            await VerifyMappedInputs();
            VerifySettingsSchedule();
            Check(DistrictSettings.Load(config).Current == Preferences, "Preferences did not round-trip");
            _runner.SetSpeed(0);
            await DrainSettingsTestAudio();
            GD.Print("SETTINGS_PROFILE: " + Path.GetFileName(SettingsTestDirectory));
            GD.Print("SETTINGS_SMOKE_PASS: title and paused gameplay, drafts, recovery, shortcuts, accessible layout and save timing.");
            GetTree().Quit();
        }
        catch (Exception ex)
        {
            GD.PushError("SETTINGS_SMOKE_FAIL: " + ex);
            await Capture("failure");
            GetTree().Quit(1);
        }
    }
}
