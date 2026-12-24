using Godot;
using System.IO;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    // --title-smoke --cpu-smoke enters a real district with an isolated settings file.
    internal async Task VerifyPerformanceMenu()
    {
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("CPU settings. " + detail);
        }
        T Field<T>(string name) where T : Control => (T)(_settingsScreen!.FindChild(name, true, false)
            ?? throw new InvalidOperationException("Missing control " + name));
        async Task Frames()
        {
            for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task KeyPress(Key key)
        {
            foreach (bool down in new[] { true, false })
                GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down }, true);
            await Frames();
        }
        async Task Click(Control control)
        {
            var point = control.GetGlobalTransformWithCanvas() * (control.Size / 2);
            if (control.GetWindow() != GetWindow()) point += control.GetWindow().Position;
            GetViewport().PushInput(new InputEventMouseMotion { Position = point }, true);
            foreach (bool down in new[] { true, false })
                GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = point }, true);
            await Frames();
        }
        Task Hit(string name) => Click(Field<Button>(name));
        async Task Pick(string name, int index)
        {
            var picker = Field<OptionButton>(name);
            picker.Select(index);
            picker.EmitSignal(OptionButton.SignalName.ItemSelected, index);
            await Frames();
        }

        Check(_saveDirectory == TitleTests.TestDirectory && !BlocksWorldInput, "Expected isolated gameplay.");
        string file = Path.Combine(_saveDirectory, "settings.cfg");
        var original = Preferences;
        var speed = _runner.Speed;
        await KeyPress(Key.F8);
        Check(SettingsActive && _settingsScreen!.PerformanceOpen && BlocksWorldInput && _settingsScreen.Draft.Cpu == new CpuSettings(),
            "F8 should open the performance tab with the default preferences and block gameplay.");
        var state = Session.Serialize();
        await Hit("InterfaceButton");
        Check(InterfaceOpen && SettingsActive && !_settingsScreen!.PerformanceOpen && Session.Serialize() == state,
            "Standalone CPU must switch directly to the Interface page.");
        await KeyPress(Key.F6);
        Check(!InterfaceOpen && !SettingsActive && _runner.Speed == speed, "F6 did not restore gameplay after the CPU shortcut.");
        await KeyPress(Key.F8);
        state = Session.Serialize();
        var lastActivity = _cpu.Status.Activity;
        await ToSignal(GetTree().CreateTimer(1.1), SceneTreeTimer.SignalName.Timeout);
        Check(Session.Serialize() == state && _runner.Speed == speed && _cpu.Status.Activity == lastActivity,
            "Menu changed tower state or discarded the last activity.");
        var status = _cpu.Status;
        var readout = Field<Label>("CpuStatus").Text;
        string estimated = status.External is double share ? $"{share * 100:0}%" : "—";
        Check(readout.Contains(status.Activity?.ToString() ?? "—") && readout.Contains(estimated)
            && readout.Contains($"{_workers.Applied} / {Math.Min(_workers.Capacity, status.Ceiling)}")
            && (status.Ceiling > _workers.Capacity || readout.Contains(status.Reason)),
            "Missing tower activity, CPU estimate, worker count or reason in " + readout);

        await Pick("CpuProfile", (int)CpuProfile.Performance);
        Check(_settingsScreen!.Dirty && _settingsScreen.Draft.Cpu.Profile == CpuProfile.Performance && Preferences == original,
            "Selecting a profile should edit only the draft.");
        await KeyPress(Key.F8);
        Check(!SettingsActive && !BlocksWorldInput && Preferences == original, "F8 should discard unapplied edits.");
        await KeyPress(Key.F8);
        Check(SettingsActive && _settingsScreen!.PerformanceOpen && _settingsScreen.Draft.Cpu == original.Cpu,
            "Canceled changes leaked into the next draft.");
        await Pick("CpuProfile", (int)CpuProfile.Light);
        await Pick("CpuScaling", (int)CpuScaling.Fixed);
        await Pick("CpuReserve", 1);
        await Pick("CpuMaxWorkers", 1);
        await Pick("CpuBackground", (int)CpuBackground.Pause);
        var serial = new CpuSettings(CpuProfile.Light, CpuScaling.Fixed, 0, 0, CpuBackground.Pause);
        Check(_settingsScreen!.Draft.Cpu == serial && Field<Label>("CpuPreview").Text.Contains("Single core") && Preferences == original,
            "Serial preview or apply boundary.");
        await Hit("Apply");
        Check(SettingsActive && _settingsScreen!.PerformanceOpen && !_settingsScreen.Dirty &&
            Preferences == original with { Cpu = serial } && DistrictSettings.Load(file).Current == Preferences &&
            _cpu.Status.Ceiling == 0 && _workers.Target == 0,
            "Changes did not reach the scheduler or local preferences.");
        await KeyPress(Key.Escape);
        Check(!SettingsActive && !BlocksWorldInput && Preferences.Cpu == serial && _runner.Speed == speed,
            "Escape after Apply should resume play with the saved profile.");

        OpenPauseMenu();
        await Frames();
        var tick = Session.Tick;
        await Click(_pauseSettings);
        Check(SettingsActive && !_menu.Visible && !_settingsScreen!.PerformanceOpen, "Regular pause settings entry.");
        await Hit("TabPerformance");
        Check(_settingsScreen!.PerformanceOpen && _settingsScreen.Draft.Cpu == serial, "Pause settings lost the saved profile.");
        await Hit("ResetCategory");
        Check(_settingsScreen.Draft.Cpu == original.Cpu && Preferences.Cpu == serial, "Reset should edit only the draft.");
        await Hit("TabAudio");
        await Hit("TabPerformance");
        await KeyPress(Key.F8);
        Check(SettingsActive && _settingsScreen!.PerformanceOpen && _settingsScreen.Draft.Cpu == original.Cpu,
            "Tab navigation or F8 discarded the pending settings opened from pause.");
        await Hit("Apply");
        Check(SettingsActive && _settingsScreen!.PerformanceOpen && !_settingsScreen.Dirty && Preferences == original &&
            DistrictSettings.Load(file).Current == original, "Restoring defaults should keep settings open.");
        await Pick("CpuProfile", (int)CpuProfile.Performance);
        await Hit("Cancel");
        Check(!SettingsActive && _menu.Visible && Preferences == original && Session.Tick == tick && _runner.Speed == speed,
            "Cancel should discard the new draft and return to pause without advancing the tower.");
        _menu.Hide();
        GD.Print("CPU_MENU_PASS: F8, live readings, draft and reset, serial limits, Apply, Escape and pause settings.");
    }
}
