using Godot;
using System.IO;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private DistrictSettings _preferences = null!;
    private DistrictAudio _audio = null!;
    private DistrictSaves _storage = null!;
    private ConfirmationDialog _returnPrompt = null!;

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
        _interfaceTextSize = _preferences.TextSize;
        _storage = new DistrictSaves(_saveDirectory, Catalog, _rules, _locations);
        _audio = new DistrictAudio { Name = "DistrictAudio" };
        AddChild(_audio);
        AddChild(new DistrictHints { Name = "DistrictHints" });
    }

    private void OpenTitle()
    {
        var title = new TitleScreen { Name = "TitleScreen" };
        AddChild(title);
        title.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        title.Open(_preferences, _audio, _storage, Catalog, _rules, _locations, (game, path, start) =>
        {
            if (_initialized || !title.IsInsideTree()) return;
            _audio.StopTitleMusic();
            RemoveChild(title);
            title.QueueFree();
            _interfaceTextSize = _preferences.TextSize;
            Session = game;
            BuildInterface();
            BuildManagementDialogs();
            if (path != null) EnterSavedDistrict(game, path);
            else EnterNewDistrict(game, start!);
            _initialized = true;
            if (!_preferences.ReducedMotion)
            {
                Modulate = new Color(1, 1, 1, .6f);
                CreateTween().TweenProperty(this, "modulate", Colors.White, .16);
            }
        });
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
        Session = game;
        ResetSessionView();
        if (game.IsCivicCenter) _runner.SetSpeed(0);
        if (start.Scenario is DistrictScenario.Morning or DistrictScenario.Inhabited) SelectOpeningOffice();
        Refresh();
        SetStatus(start.Description);
    }

    private void EnterSavedDistrict(GameSession game, string path)
    {
        Session = game;
        ResetSessionView();
        _runner.SetSpeed(0);
        _lastAutosaveBucket = AutosaveHours == 0 ? 0 : Session.Tick / (AutosaveHours * 3600);
        if (path.EndsWith(".bak", StringComparison.OrdinalIgnoreCase) || Path.GetFileName(path) == "recovered.json")
            _manualFileName = "recovered.json";
        Refresh();
        var remembered = DistrictSaves.Remember(path);
        SetStatus($"Loaded {Session.TowerName ?? Path.GetFileName(path)}. Paused at {Session.ClockText}."
            + (remembered ? "" : " Could not update Continue."));
    }

    private void BuildTitleReturn(VBoxContainer menu)
    {
        menu.AddChild(Button("Return to title", PromptForTitle));
        _returnPrompt = new ConfirmationDialog
        {
            Name = "ReturnPrompt", Title = "Return to title?", Exclusive = true,
            OkButtonText = "Save and return", CancelButtonText = "Cancel",
            DialogText = "Save the current district before leaving?\nUnbuilt blueprint changes are discarded on exit.",
            MinSize = new(620, 160)
        };
        _returnPrompt.AddButton("Leave without saving", true, "discard");
        _returnPrompt.CustomAction += action => { if (action == "discard") ReturnToTitle(); };
        _returnPrompt.Confirmed += () =>
        {
            if (SaveTo(Path.Combine(_saveDirectory, _manualFileName))) ReturnToTitle();
        };
        AddChild(_returnPrompt);
        _managementWindows.Add(_returnPrompt);
    }

    private void PromptForTitle()
    {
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
