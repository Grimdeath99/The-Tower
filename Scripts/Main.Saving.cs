using Godot;
using System.IO;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private SaveSession _saves = null!;
    private SaveBrowser _browser = null!;
    private Task<SaveEntry>? _backgroundSave;
    private bool _smokeSession;

    private void InitializeSaving()
    {
        _smokeSession = OS.GetCmdlineUserArgs().Contains("--construction-smoke");
        // Fixture scenes and viewport tests have separate roots, including their legacy files.
        var directory = _saveDirectory == ProjectSettings.GlobalizePath("user://saves")
            ? ProjectSettings.GlobalizePath("user://vd_saves") : Path.Combine(_saveDirectory, "vd_saves");
        var library = new SaveLibrary(directory, _saveDirectory, Catalog, _rules, _locations);
        _saves = new SaveSession(library, () => (Session, _runner.Speed), pool: _workers);
        _saves.Configure(_preferences.AutosaveMinutes, Preferences.AutosaveSlots);
        _browser = new SaveBrowser
        {
            Name = "SaveBrowser", Visible = false, Transient = true, Exclusive = true,
            PopupWindow = true, Borderless = true, Unresizable = true
        };
        AddChild(_browser);
        _managementWindows.Add(_browser);
        _browser.Build(_saves, Theme);
        GetWindow().FilesDropped += OnSaveFilesDropped;
        _browser.FilesDropped += OnSaveFilesDropped;
        var veil = new ColorRect { Color = new("010a18af"), Visible = false };
        AddChild(veil);
        veil.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _browser.VisibilityChanged += () =>
        {
            if (_browser.Visible) MoveChild(veil, -1);
            veil.Visible = _browser.Visible;
        };
    }

    private void OpenSaveGame() => OpenSaveBrowser(true);
    private void OpenLoadGame() => OpenSaveBrowser(false);

    private void OnSaveFilesDropped(string[] files)
    {
        if (files.Length != 1 || !string.Equals(Path.GetExtension(files[0]), ".vdsave", StringComparison.OrdinalIgnoreCase)
            || SettingsActive) return;
        if (!_browser.Visible)
        {
            if (!_initialized) TitleMenu?.OpenLoadFromHome();
            else if (!BlocksWorldInput || _menu.Visible) OpenLoadGame();
        }
        if (_browser.Visible) _browser.OfferImport(files[0]);
    }

    private void RestorePauseMenu(Control focus)
    {
        _menu.PopupCentered();
        focus.GrabFocus();
    }

    private void OpenSaveBrowser(bool saving, Action? afterSave = null, string? suggested = null, Control? pauseFocus = null)
    {
        if (_browser.Visible) return;
        var focus = GetViewport().GuiGetFocusOwner();
        if (_menu.Visible)
        {
            pauseFocus = _menu.GuiGetFocusOwner() ?? _menu.GetOkButton();
            _menu.Hide();
        }
        Canvas.CancelFloorDrag();
        Canvas.CancelTransportDraft();
        void Restore()
        {
            if (pauseFocus != null) RestorePauseMenu(pauseFocus);
            else if (IsInstanceValid(focus) && focus!.IsVisibleInTree()) focus.GrabFocus();
        }
        void Saved(SaveEntry entry)
        {
            SetStatus($"Saved “{entry.Name}”  ·  #{entry.Id[..8]}");
            if (afterSave != null) afterSave();
            else { PlayCue(880); Restore(); }
        }
        _browser.Open(Restore, EnterSavedDistrict, BoundKey("save_search"), saving ? Saved : null,
            suggested ?? Session.TowerName ?? _locations.Get(Session.LocationId).Name, recovered: suggested != null);
    }

    private void EnterSavedDistrict(LoadedSave checkpoint)
    {
        // The worker has rebuilt and validated the whole candidate, including its
        // transport graph and outstanding payments. No live object enters the codec.
        Session = checkpoint.Game;
        _saves.BeginTower(checkpoint.TowerId);
        ResetSessionView();
        _runner.SetSpeed(checkpoint.Speed);
        if (checkpoint.Recovered) SwitchSpeed(0);
        Refresh();
        SetStatus($"Loaded “{checkpoint.Name}” at {Session.ClockText}.");
        if (checkpoint.Recovered)
        {
            // Let the confirmation window finish closing before the next popup.
            Callable.From(() => OpenSaveBrowser(true, suggested: checkpoint.Name)).CallDeferred();
        }
    }

    private ulong? _lastQuickFrame;
    private void QuickSave()
    {
        if (_lastQuickFrame == Engine.GetProcessFrames()) return;
        PollBackgroundSave();
        if (_backgroundSave != null) { SetStatus("A save is still in progress."); return; }
        _lastQuickFrame = Engine.GetProcessFrames();
        try { _backgroundSave = _saves.Write(SaveKind.Quick); }
        catch (Exception ex) { SaveFailed(ex); }
    }

    private void AdvanceAutosaves(double delta)
    {
        if (Engine.TimeScale <= 0) return;
        try
        {
            if (_saves.Advance(delta / Engine.TimeScale) is { } task) _backgroundSave = task;
        }
        catch (Exception ex) { SaveFailed(ex); }
    }

    private void SaveFailed(Exception error) => SetStatus("Save failed. " + SaveLibrary.Explain(error));

    private void PollBackgroundSave()
    {
        if (_backgroundSave is not { IsCompleted: true } task) return;
        _backgroundSave = null;
        if (!task.IsCompletedSuccessfully) SaveFailed(task.Exception?.GetBaseException() ?? new OperationCanceledException());
        else if (task.Result.TowerId == _saves.TowerId)
        {
            SetStatus(task.Result.Kind == SaveKind.Quick ? "Quick save complete." : "Autosaved.");
            if (task.Result.Kind == SaveKind.Quick) PlayCue(880);
        }
    }

    // Existing construction regression fixtures intentionally inspect raw historical JSON.
    private bool SaveTo(string path)
    {
        Directory.CreateDirectory(_saveDirectory);
        SaveFileStore.Save(path, Session.Serialize(), value =>
        {
            GameSession.Deserialize(Catalog, _rules, _locations, value);
            return true;
        });
        return true;
    }

    private void LoadFrom(string path)
    {
        var game = GameSession.Deserialize(Catalog, _rules, _locations, SaveFileStore.Load(path));
        EnterSavedDistrict(new(game, _saves.TowerId, 0, Path.GetFileName(path)));
    }
}
