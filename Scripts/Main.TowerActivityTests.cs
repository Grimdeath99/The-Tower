using Godot;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task RunTowerActivitySmoke()
    {
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("Tower Activity · " + detail);
        }
        async Task Layout(int frames = 4)
        {
            for (int i = 0; i < frames; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Press(Key key)
        {
            foreach (bool down in new[] { true, false })
                GetViewport().PushInput(new InputEventKey { Pressed = down, Keycode = key, PhysicalKeycode = key }, true);
            await Layout();
        }
        async Task WaitReport()
        {
            for (int i = 0; i < 300 && _activityReport == null; i++) await Layout(1);
            Check(_activityReport != null, "Refresh timed out");
            await Layout();
        }
        async Task Capture(string suffix)
        {
            if (!OS.GetCmdlineUserArgs().Contains("--activity-captures") || DisplayServer.GetName() == "headless") return;
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            Check(image.SavePng($"res://artifacts/tower-activity{suffix}.png") == Error.Ok, "Capture failed");
        }
        DistrictInput.Apply("");
        Session = InhabitedScenario.Create(Catalog, _rules, _locations);
        var bank = Session.Transport.InstallBank(new BankDefinition(3, 21, 0, 3, [0, 1, 2, 3], 8, 3, 3,
            AdditionalShafts: [new(2, 22)]), _rules.ElevatorCostMinor);
        Check(bank.Success, bank.Message);
        Session.Advance(16_200);
        ResetSessionView();
        _runner.SetSpeed(2);
        long first = Session.Tick;
        await Press(Key.F4);
        await WaitReport();
        Check(ActivityOpen && !ClockHeld && !SimulationPaused && BlocksWorldInput && Session.Tick > first, "Running clock");
        Check(_shaftLines.Count == 4 && _activityReport!.Periods[0].Trips > 0 && _activityReport.Sales > 0,
            "Missing physical shafts or real commuters and sales");
        long shown = _activityReport!.Tick;
        for (int i = 0; i < 400 && _activityReport.Tick == shown; i++) await Layout(1);
        Check(_activityReport.Tick > shown, "Live refresh");
        await Capture("");
        _activitySwitch.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitReport();
        Check(_activityRoomMode && _activityReport!.Rooms.Length == Session.World.Rooms.Count &&
            _activityReport.Rooms.Sum(r => r.Activity.Present) == _activityReport.Present, "Room tally");
        await Capture("-rooms");
        _activityTraffic.EmitSignal(BaseButton.SignalName.Pressed);
        Check(!Session.DailyTrafficEnabled, "Arrival switch");
        _activityTraffic.EmitSignal(BaseButton.SignalName.Pressed);
        Check(Session.DailyTrafficEnabled, "Resume arrivals");
        _activitySwitch.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitReport();
        await Press(Key.F4);
        Check(!ActivityOpen && _runner.Speed == 2, "F4 toggle altered speed");
        _runner.SetSpeed(0);
        string before = Session.Serialize();
        PreviewSizing(new InterfaceChoice(175, 130));
        await Layout();
        await Press(Key.F4);
        await WaitReport();
        await Press(Key.End);
        var control = _shaftLines[(3, 2)].Manage;
        control.GrabFocus();
        _activityScroll.EnsureControlVisible(control);
        await Layout();
        Check(_activityScroll.GetGlobalRect().Encloses(control.GetGlobalRect()) &&
            _activityScroll.GetHScrollBar().MaxValue <= _activityScroll.Size.X + 2, "Offscreen Manage control");
        await Capture("-compact");
        await Press(Key.Enter);
        Check(!ActivityOpen && LiftManagementOpen && _lmBankId == 3 && _lmShaftId == 2 && ClockHeld, "Wrong parallel shaft");
        await Press(Key.Escape);
        await Press(Key.F4);
        await Press(Key.Escape);
        Check(!ActivityOpen && _runner.Speed == 0 && Session.Serialize() == before, "Report changed a paused tower");
        Session = new GameSession(Catalog, _rules, _locations, sandbox: true);
        ResetSessionView();
        _runner.SetSpeed(0);
        await Press(Key.F4);
        await WaitReport();
        Check(_shaftLines.Count == 0 && _activityReport!.Sales == 0 && _activityReport.People == 0,
            "Stale activity survived a replacement world");
        await Press(Key.Escape);
    }
}
