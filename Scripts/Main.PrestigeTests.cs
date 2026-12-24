using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    // Run in the isolated construction harness. Only the ordinary controls change
    // career settings. No awards or daily evidence are injected for screenshots.
    private async Task VerifyPrestige()
    {
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("Tower prestige. " + detail);
        }
        async Task Layout()
        {
            for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Press(Key key)
        {
            foreach (bool down in new[] {true, false})
                GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down }, true);
            await Layout();
        }
        async Task Capture(string name)
        {
            if (!OS.GetCmdlineUserArgs().Contains("--management-captures")) return;
            await Layout();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath("res://artifacts"));
            Check(image.SavePng($"res://artifacts/prestige-{name}.png") == Error.Ok, "Capture failed " + name);
        }
        DistrictInput.Apply("");
        Session = new DistrictStart(Goal: 6, Difficulty: "Relaxed").Create(Catalog, _rules, _locations);
        ResetSessionView();
        await Layout();
        Check(Session.CareerGoal == 6 && Session.CareerDifficulty == "Relaxed", "Setup choices were not applied.");
        var state = Session.Serialize();
        SwitchSpeed(2);
        await Press(Key.F7);
        Check(PrestigeOpen && BlocksWorldInput && SimulationPaused && ClockHeld && _rankCards.Count == 7 &&
            _selectedRank == 2 && _prestigeTabs.Count == 5 && _runner.Speed == 2, "F7, rank cards or clock hold.");
        Check(state == Session.Serialize(), "Opening the panel changed the simulation.");
        await Capture("objective");
        foreach (var button in _rankCards)
        {
            button.EmitSignal(BaseButton.SignalName.Pressed);
            Check(_rankCards.Count(b => b.ButtonPressed) == 1, "Rank selection.");
        }
        Check(_selectedRank == 7 && _prestigePage.FindChild("Assess", true, false) == null,
            "The player must reach Global Icon first.");
        var goal = _prestigeDetails.GetChildren().OfType<Button>().Single(b => b.Text.Contains("career goal"));
        goal.EmitSignal(BaseButton.SignalName.Pressed);
        await Layout();
        Check(Session.CareerGoal == 7 && Session.EarnedRank == 1 && _selectedRank == 7, "Goal change bypassed promotion.");
        foreach (var tab in _prestigeTabs)
        {
            tab.EmitSignal(BaseButton.SignalName.Pressed);
            Check(_prestigeTabs.Count(b => b.ButtonPressed) == 1 && _prestigeDetails.GetChildCount() > 0, "Empty tab " + tab.Text);
        }
        _prestigeTabs[2].EmitSignal(BaseButton.SignalName.Pressed);
        await Capture("hotel");
        ApplyInterfaceTextSize(20);
        await Layout();
        Check(_prestigePage.GetParent<ScrollContainer>().GetHScrollBar().Visible == false, "Large text overflow.");
        ApplyInterfaceTextSize(15);
        await Press(Key.F7);
        Check(!PrestigeOpen && !BlocksWorldInput && _runner.Speed == 2, "F7 did not restore play.");
        SwitchSpeed(0);
        OpenPauseMenu();
        await Layout();
        _pausePrestige.EmitSignal(BaseButton.SignalName.Pressed);
        await Layout();
        Check(PrestigeOpen && !_menu.Visible && _runner.Speed == 0, "Pause menu route.");
        await Press(Key.Escape);
        Check(_menu.Visible && !PrestigeOpen && ClockHeld && _runner.Speed == 0, "Escape did not restore the pause menu.");
        _menu.Hide();
        Session = new DistrictStart(Sandbox: true).Create(Catalog, _rules, _locations);
        ResetSessionView();
        _prestigeHud.EmitSignal(BaseButton.SignalName.Pressed);
        await Layout();
        Check(PrestigeOpen && World.Rank == 7 && Session.EarnedRank == 1 && Session.ProgressReport().Sandbox,
            "Free permits became earned ranks.");
        _prestigeTabs[1].EmitSignal(BaseButton.SignalName.Pressed);
        bool enabled = Session.ShowcasesEnabled;
        _prestigeDetails.GetChildren().OfType<Button>().Single().EmitSignal(BaseButton.SignalName.Pressed);
        await Layout();
        Check(Session.ShowcasesEnabled != enabled, "Showcase toggle.");
        _prestige.Hide();
        DistrictInput.Apply(Preferences.Bindings);
        GD.Print("PRESTIGE_UI_PASS: career setup, seven ranks, evidence, F7, navigation, clock, goals and sandbox demand.");
    }
}
