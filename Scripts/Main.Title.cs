using Godot;
using System.IO;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private DistrictSettings _preferences = null!;
    private DistrictAudio _audio = null!;
    private ConfirmationDialog _returnPrompt = null!;
    private Control? _returnPauseFocus;
    private static bool _openedStartupScene;

    private bool OpenElevatorExample()
    {
        if (_openedStartupScene) return false;
        _openedStartupScene = true;
        var args = OS.GetCmdlineUserArgs();
        // Godot consumes --editor-pid before exposing arguments to the game.
        // F5 and plain project runs open the example. Exports keep the title.
        if (!args.Contains("--river-gate") && !(OS.HasFeature("editor") && args.Length == 0)) return false;
        var start = new DistrictStart(DistrictScenario.RiverGate);
        Session = start.Create(Catalog, _rules, _locations);
        BuildInterface();
        BuildManagementDialogs();
        EnterNewDistrict(Session, start);
        _initialized = true;
        GD.Print("River Gate opened at 07:55 in Tokyo.");
        return true;
    }

    private void InitializeServices()
    {
        var args = OS.GetCmdlineUserArgs();
        var config = args.Contains("--construction-smoke") ? null : "user://settings.cfg";
        if (args.Contains("--settings-smoke") || RestartProfile != Guid.Empty)
        {
            _saveDirectory = SettingsTestDirectory;
            Directory.CreateDirectory(_saveDirectory);
            config = Path.Combine(_saveDirectory, "settings.cfg");
        }
        if (args.Contains("--title-smoke"))
        {
            _saveDirectory = TitleTests.TestDirectory;
            config = Path.Combine(_saveDirectory, "settings.cfg");
        }
        _preferences = DistrictSettings.Load(config);
        LoadFavoriteHomes(config);
        LoadUtilityFilters();
        _preferences.Changed += PreferencesCommitted;
        _display = new DistrictDisplay(GetWindow());
        _display.Startup(Preferences);
        DistrictInput.Apply(Preferences.Bindings);
        ProjectSettings.SetSetting("gui/timers/tooltip_delay_sec", Preferences.TooltipDelay);
        _preferences.ApplyAudio();
        _audio = new DistrictAudio { Name = "DistrictAudio" };
        AddChild(_audio);
        AddChild(new DistrictHints { Name = "DistrictHints" });
    }

    private void OpenTitle()
    {
        var title = new TitleScreen { Name = "TitleScreen" };
        AddChild(title);
        title.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        title.Open(_preferences, _audio, _saves, _browser, Catalog, _rules, _locations, _workers, (game, checkpoint, start) =>
        {
            if (_initialized || !title.IsInsideTree()) return;
            _audio.StopTitleMusic();
            RemoveChild(title);
            title.QueueFree();
            Session = game;
            BuildInterface();
            BuildManagementDialogs();
            if (checkpoint != null) EnterSavedDistrict(checkpoint);
            else EnterNewDistrict(game, start!);
            _initialized = true;
            if (!_preferences.ReducedMotion)
            {
                Modulate = new Color(1, 1, 1, .6f);
                CreateTween().TweenProperty(this, "modulate", Colors.White, .16);
            }
        });
        FitTitleAndSettings();
        if (OS.GetCmdlineUserArgs().Contains("--title-smoke")) TitleTests.Attach(GetTree());
    }

    private void SelectOpeningOffice() => SelectedId = Session.Tenants.FirstOrDefault(t => t.Kind == "Office")?.RoomId
        ?? World.Rooms.FirstOrDefault(r => r.DefinitionId == "office")?.Id;

    private void ConfirmNewDistrict(DistrictStart start)
    {
        _pendingDistrict = start;
        _newGame.Hide();
        _menu.Hide();
        _reset.PopupCentered();
    }

    private void StartDistrict(DistrictStart start)
    {
        GameSession game;
        try { game = start.Create(Catalog, _rules, _locations); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        { SetStatus("Could not start the district. " + ex.Message); return; }
        EnterNewDistrict(game, start);
    }

    private void EnterNewDistrict(GameSession game, DistrictStart start)
    {
        _saves.BeginTower();
        Session = game;
        ResetSessionView();
        if (game.IsCivicCenter) _runner.SetSpeed(0);
        if (start.Scenario == DistrictScenario.RiverGate)
        {
            SelectBank(1);
            Callable.From(() =>
            {
                if (!IsInsideTree() || Session != game) return;
                Canvas.ChangeZoom(1.45f / Canvas.Zoom);
                Canvas.Pan(Canvas.Size * new Vector2(.46f, .46f) - Canvas.CellCenter(RiverGateScenario.LiftX, 4));
            }).CallDeferred();
        }
        if (start.Scenario is DistrictScenario.Morning or DistrictScenario.Inhabited) SelectOpeningOffice();
        Refresh();
        if (start.Scenario == DistrictScenario.Furnished || game.HasStarterDeck)
        {
            // On a fresh launch the sidebars finish layout after the title screen closes.
            if (_initialized) Canvas.FrameStarterTower();
            else Callable.From(Canvas.FrameStarterTower).CallDeferred();
        }
        SetStatus(start.Description);
    }

    private void BuildTitleReturn(VBoxContainer menu)
    {
        menu.AddChild(PauseAction("Return to title", "home", PromptForTitle));
        _returnPrompt = new ConfirmationDialog
        {
            Name = "ReturnPrompt", Title = "Return to title?", Exclusive = true,
            OkButtonText = "Save and return", CancelButtonText = "Cancel",
            DialogText = "Save the current district before leaving?\nUnbuilt blueprint changes are discarded on exit.",
            MinSize = new(620, 160)
        };
        _returnPrompt.AddButton("Leave without saving", true, "discard");
        _returnPrompt.CustomAction += action => { if (action == "discard") ReturnToTitle(); };
        _returnPrompt.Confirmed += () => OpenSaveBrowser(true, ReturnToTitle, pauseFocus: _returnPauseFocus);
        _returnPrompt.Canceled += () =>
        {
            if (_returnPauseFocus != null) RestorePauseMenu(_returnPauseFocus);
        };
        AddChild(_returnPrompt);
        _managementWindows.Add(_returnPrompt);
    }

    private void PromptForTitle()
    {
        _returnPauseFocus = _menu.Visible ? _menu.GuiGetFocusOwner() ?? _menu.GetOkButton() : null;
        _menu.Hide();
        _returnPrompt.PopupCentered();
        _returnPrompt.GetCancelButton().GrabFocus();
    }

    private void ReturnToTitle()
    {
        if (!_initialized) return;
        _initialized = false;
        // Defer removal until the confirmation dialog has finished dispatching input.
        Callable.From(() =>
        {
            if (!IsInsideTree()) return;
            var result = GetTree().ChangeSceneToFile("res://Scenes/Title.tscn");
            if (result == Error.Ok) return;
            _initialized = true;
            _returnPrompt.Hide();
            SetStatus("Could not open the title screen. " + result);
        }).CallDeferred();
    }
}
