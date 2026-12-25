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
        Refresh();
        await Layout();
        Check(_prestigeHud.IsVisibleInTree() && _prestigeHud.Text.Contains("1/7") &&
            _prestigeHud.AccessibilityName.Contains("rank 1 of 7"), "Missing earned rank on the HUD.");
        Check(_moneyIcon.IsVisibleInTree() && _moneyIcon.Texture != null, "Missing money icon.");
        var daytime = _weather.Texture;
        var quietBell = _alerts.Icon;
        Check(daytime != null && quietBell != null && Session.AnalyticsAlerts.Count == 0, "Daytime HUD icons.");
        Check(Theme.DefaultFont == ThemeDB.FallbackFont &&
            HeadingFont is FontVariation heading && heading.BaseFont == ThemeDB.FallbackFont, "UI font mismatch.");
        Check(Session.CareerGoal == 6 && Session.CareerDifficulty == "Relaxed", "Setup choices were not applied.");
        var state = Session.Serialize();
        SwitchSpeed(2);
        await Press(Key.F7);
        Check(PrestigeOpen && BlocksWorldInput && SimulationPaused && ClockHeld && _rankCards.Count == 7 &&
            _selectedRank == 2 && _prestigeTabs.Count == 5 && _runner.Speed == 2, "F7, rank cards or clock hold.");
        Check(state == Session.Serialize(), "Opening the panel changed the simulation.");
        Check(_rankCards[0].Text.Contains("Current rank") && _rankCards[1].Text.Contains("Next rank") &&
            _rankCards.Skip(2).All(b => b.Text.Contains("Locked")), "Missing rank states.");
        await Capture("objective");
        foreach (var button in _rankCards)
        {
            button.EmitSignal(BaseButton.SignalName.Pressed);
            Check(_rankCards.Count(b => b.ButtonPressed) == 1, "Rank selection.");
            var meters = _prestigeDetails.FindChildren("*", "ProgressBar", true, false).OfType<ProgressBar>().ToArray();
            var card = Session.ProgressReport().Ranks[_selectedRank - 1];
            Check(meters.Length == (_selectedRank switch { 1 => 0, 2 => 3, _ => 2 }) &&
                (meters.Length == 0 || meters[0].MaxValue == card.Population && meters[1].MaxValue == card.Satisfaction) &&
                (meters.Length != 3 || meters[2].MaxValue == card.Days), "Progress for " + card.Name);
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
        _pauseMenuButton.EmitSignal(BaseButton.SignalName.Pressed);
        await Layout();
        Check(_menu.Visible && ClockHeld, "Pause icon did not open the menu.");
        _pausePrestige.EmitSignal(BaseButton.SignalName.Pressed);
        await Layout();
        Check(PrestigeOpen && !_menu.Visible && _runner.Speed == 0, "Pause menu route.");
        await Press(Key.Escape);
        Check(_menu.Visible && !PrestigeOpen && ClockHeld && _runner.Speed == 0, "Escape did not restore the pause menu.");
        _menu.Hide();

        // Check the meters against an actual settlement, including values
        // above the targets that fill the entire bar.
        var example = new DistrictStart(DistrictScenario.Compact).Create(Catalog, _rules, _locations);
        example.Advance((int)(example.Billing.NextDueTick - example.Tick));
        Session = example;
        ResetSessionView();
        Refresh();
        Check(_weather.Texture != null && _weather.Texture != daytime, "Midnight still shows the sun.");
        Check(_alerts.Icon != null && (_alerts.Icon != quietBell) == (Session.AnalyticsAlerts.Count > 0),
            "Alert indicator disagrees with the active issues.");
        await Capture("night");
        _prestigeHud.EmitSignal(BaseButton.SignalName.Pressed);
        await Layout();
        var report = example.ProgressReport();
        var progress = _prestigeDetails.FindChildren("*", "ProgressBar", true, false).OfType<ProgressBar>().ToArray();
        Check(report.CommittedPopulation > 0 && report.LastSatisfaction is decimal rating && progress.Length == 3 &&
            Math.Abs(progress[0].Value - Math.Min(progress[0].MaxValue, (double)report.CommittedPopulation)) < 0.001 &&
            Math.Abs(progress[1].Value - Math.Min(progress[1].MaxValue, (double)rating)) < 0.001 &&
            progress[2].Value == report.Streak, "Progress did not reflect the settled day.");
        await Capture("progress");
        _prestige.Hide();

        Session = new DistrictStart(Sandbox: true).Create(Catalog, _rules, _locations);
        ResetSessionView();
        _prestigeHud.EmitSignal(BaseButton.SignalName.Pressed);
        await Layout();
        Check(PrestigeOpen && World.Rank == 7 && Session.EarnedRank == 1 && Session.ProgressReport().Sandbox &&
            _prestigeHud.Text.Contains("1/7") && _rankCards[0].Text.Contains("Current rank"),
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
