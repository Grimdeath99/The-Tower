using Godot;
using System.IO;
using VerticalDistrict.Core.Persistence;

namespace VerticalDistrict.Game;

/// <summary>Shared exclusive viewport. The tower keeps its speed while the browser holds its clock.</summary>
internal partial class SaveBrowser : Window
{
    private SaveSession _saves = null!;
    private SaveListing? _listing;
    private SaveEntry? _selected;
    private Action? _cancel, _confirmed, _startNew;
    private Action<SaveListing>? _listed;
    private Action<LoadedSave>? _loaded;
    private Action<SaveEntry>? _saved;
    private Control? _dialogFocus;
    private Action? _poll;
    private string? _droppedFile;
    private bool _reading;
    private bool Saving => _saved != null;
    private bool Busy => _poll != null;
    private bool ActiveTower => _startNew == null;
    private const string NameHint = "Use 1–64 visible characters. New save always creates a separate file.";

    internal void Open(Action cancel, Action<LoadedSave> loaded, string searchKey,
        Action<SaveEntry>? saved = null, string defaultName = "", Action<SaveListing>? listed = null,
        Action? startNew = null, string? error = null, bool recovered = false)
    {
        if (Visible) return;
        _cancel = cancel;
        _loaded = loaded;
        _saved = saved;
        _listed = listed;
        _startNew = startNew;
        _listing = null;
        _selected = null;
        _heading.Text = Title = Saving ? "Save game" : "Load game";
        _newRow.Visible = Saving;
        _name.Text = defaultName;
        _search.Text = "";
        _search.PlaceholderText = $"Search by name, tower, city or ID    ·    {searchKey}";
        _fork.ButtonPressed = false;
        _fork.Visible = _import.Visible = !Saving;
        _primary.Text = Saving ? "Overwrite" : "Load game";
        _primary.Icon = Main.HudIcon(Saving ? "save" : "folder", 18, "b5e0ff");
        _setup.Hide();
        Render(null);
        MinSize = Size = new Vector2I(1140, 800).Min((Vector2I)GetParent<Control>().GetViewportRect().Size - new Vector2I(40, 48));
        PopupCentered();
        if (Saving) { _name.GrabFocus(); _name.SelectAll(); }
        else _search.GrabFocus();
        Refresh(null, error, recovered ? "Previous version opened. Choose New save to keep a separate copy." : null);
    }

    private void Finish(Action next)
    {
        _poll = null;
        _droppedFile = null;
        ClearRows();
        _listing = null;
        _confirmed = _startNew = _cancel = null;
        _listed = null;
        _loaded = null;
        _saved = null;
        _dialogFocus = null;
        Hide();
        next();
    }

    private void Cancel()
    {
        if (Visible && (!Busy || _reading) && _cancel != null) Finish(_cancel);
    }

    // Poll on Godot's thread. No worker may capture live Controls or publish a stale
    // listing to a browser that was closed and reopened while it was scanning.
    private void Run<T>(string message, Func<Task<T>> start, Action<T> success, bool reading = false)
    {
        if (Busy) return;
        Task<T> task;
        try { task = start(); }
        catch (Exception ex) { Message(SaveLibrary.Explain(ex), true); return; }
        _reading = reading;
        _poll = () =>
        {
            if (!task.IsCompleted) return;
            _poll = null;
            _reading = false;
            UpdateActions();
            if (task.IsCompletedSuccessfully) success(task.Result);
            else Message(SaveLibrary.Explain(task.Exception?.GetBaseException() ?? new OperationCanceledException()), true);
        };
        UpdateActions();
        Message(message);
    }

    public override void _Process(double delta)
    {
        _poll?.Invoke();
        if (!Busy && _droppedFile is { } path)
        {
            _droppedFile = null;
            Ask("Import file", $"Import “{Path.GetFileName(path)}” as a separate manual save?\nReview the imported tower before choosing Load game.",
                () => Import(path));
        }
        if (_previewLayoutChanged && Visible) UpdatePreviews();
    }

    private void Refresh(string? id, string? error = null, string? success = null)
    {
        Run("Checking saved towers…", () => _saves.Discover(), listing =>
        {
            _listing = listing;
            _listed?.Invoke(listing);
            Render(id);
            if (id != null && _buttons.TryGetValue(id, out var selected)) selected.GrabFocus();
            if (error != null) Message(error, true);
            else if (success != null) Message(success);
            else if (listing.Warning != null) Message(listing.Warning, true);
            else if (_selected == null) Message(Saving ? NameHint : "Select a file to inspect it before loading.");
            if (_setup.Visible && _search.Text.Length == 0) _setup.GrabFocus();
        }, reading: success == null);
    }

    private void ClearRows()
    {
        foreach (var child in _rows.GetChildren()) { _rows.RemoveChild(child); child.QueueFree(); }
        _buttons.Clear();
        _previews.Clear();
        _selected = null;
    }

    private void Render(string? selectedId)
    {
        ClearRows();
        _scroll.ScrollVertical = 0;
        var query = _search.Text.Trim();
        var entries = _listing?.Entries ?? [];
        var duplicates = entries.GroupBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in entries)
        {
            var fields = $"{entry.Name} {entry.Kind} {entry.Tower} {entry.Location} {entry.Clock} {entry.Id}";
            if (!fields.Contains(query, StringComparison.OrdinalIgnoreCase)) continue;
            AddRow(entry, duplicates.Contains(entry.Name));
            if (entry.Id == selectedId) Select(entry);
        }
        _count.Text = _listing == null ? "" : _buttons.Count == 1 ? "1 file" : $"{_buttons.Count} files";
        _setup.Visible = !ActiveTower && _listing != null && _listing.Continue == null;
        _primary.Visible = !_setup.Visible;
        if (_buttons.Count == 0 && _listing != null)
        {
            var text = entries.Count > 0 ? "No files match your search." :
                Saving ? "Your first checkpoint will appear here." : "No saves yet. Import a .vdsave file or start a new tower.";
            var label = Caption(_rows, text, Muted, 19);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.CustomMinimumSize = new(0, 100);
        }
        if (!Busy && _selected == null) Message(Saving ? NameHint : "Select a file to inspect it before loading.");
        UpdateActions();
    }

    private void Select(SaveEntry entry)
    {
        if (Busy) return;
        if (_selected != null && _buttons.TryGetValue(_selected.Id, out var old))
            old.AddThemeStyleboxOverride("normal", RowStyle(false));
        _selected = entry;
        _buttons[entry.Id].AddThemeStyleboxOverride("normal", RowStyle(true));
        UpdateActions();
        if (entry.Error != null) Message(entry.Error, true);
        else if (Saving && entry.Kind != SaveKind.Manual) Message("Only manual files can be overwritten.");
        else Message($"{entry.Name}    ·    #{entry.Id[..8]}    ·    {entry.Tower}    ·    {entry.Location}");
    }

    private void Message(string text, bool error = false)
    {
        _status.Text = text;
        _status.AddThemeColorOverride("font_color", error ? Amber : Muted);
    }

    private void UpdateActions()
    {
        foreach (var button in _buttons.Values) button.Disabled = Busy;
        _close.Disabled = Busy && !_reading;
        _refresh.Disabled = _import.Disabled = _setup.Disabled = Busy;
        _export.Disabled = Busy || _selected?.Usable != true;
        _rename.Disabled = _export.Disabled;
        _delete.Disabled = Busy || _selected == null;
        _recover.Disabled = Busy || _selected?.HasBackup != true;
        _new.Disabled = Busy || !SaveLibrary.ValidName(_name.Text);
        _primary.Disabled = _export.Disabled || (Saving && _selected?.Kind != SaveKind.Manual);
        _fork.Disabled = Busy;
        _name.Editable = _search.Editable = !Busy || _reading;
    }

    private void Primary()
    {
        if (_primary.Disabled || _selected is not { } entry) return;
        if (!Saving) { Load(false); return; }
        Ask("Overwrite", $"Overwrite “{entry.Name}” (#{entry.Id[..8]}) in {entry.Tower}?\nThe current version will become its backup.", () => Save(entry));
    }

    private void Rename()
    {
        if (_selected == null || _rename.Disabled) return;
        _dialogFocus = GuiGetFocusOwner();
        _renameField.Text = _selected.Name;
        ValidateRename();
        _renameDialog.PopupCentered();
        _renameField.GrabFocus();
        _renameField.SelectAll();
    }

    private void ValidateRename() => _renameDialog.GetOkButton().Disabled =
        !SaveLibrary.ValidName(_renameField.Text) || _renameField.Text.Trim() == _selected?.Name;

    private void CommitRename()
    {
        if (_selected is not { } entry || _renameDialog.GetOkButton().Disabled) return;
        Run("Renaming the save…", () => _saves.Rename(entry, _renameField.Text), changed =>
        {
            _search.Text = "";
            Refresh(changed.Id, success: $"Renamed the save to “{changed.Name}”.");
        });
    }

    private void Delete()
    {
        if (_selected is not { } entry || _delete.Disabled) return;
        var target = entry.HasBackup ? "this file and its previous version" : "this file";
        Ask("Delete save", $"Permanently delete “{entry.Name}” (#{entry.Id[..8]})?\nThis removes {target}. You cannot undo this.",
            () => Run("Deleting the save…", () => _saves.Delete(entry),
                name => Refresh(null, success: $"Deleted “{name}”.")));
    }

    private void Save(SaveEntry? overwrite)
    {
        Run("Saving this checkpoint…", () => _saves.Write(SaveKind.Manual, _name.Text, overwrite), entry =>
        {
            var saved = _saved!;
            Finish(() => saved(entry));
        });
    }

    private void Load(bool previous)
    {
        if (_selected is not { } entry || Busy) return;
        bool fork = _fork.Visible && _fork.ButtonPressed;
        void Read() => Run("Validating the tower…", () => _saves.Load(entry, previous), result =>
        {
            var loaded = _loaded!;
            if (fork) result = result with { TowerId = Guid.NewGuid().ToString("N") };
            Finish(() => loaded(result));
        });
        if (!ActiveTower) { Read(); return; }
        string action = previous ? "Recover the previous version of" : "Load";
        Ask(previous ? "Recover previous" : "Load game",
            $"{action} “{entry.Name}” (#{entry.Id[..8]})?\nThis replaces the active tower. Unsaved changes will be lost.", Read);
    }

    private void Ask(string title, string body, Action run)
    {
        _dialogFocus = GuiGetFocusOwner();
        _confirmed = run;
        _confirm.Title = _confirm.OkButtonText = title;
        _confirm.DialogText = body;
        _confirm.PopupCentered(new Vector2I(670, 224));
        _confirm.GetCancelButton().GrabFocus();
    }

    private void RestoreFocus()
    {
        if (IsInstanceValid(_dialogFocus) && _dialogFocus!.IsVisibleInTree()) _dialogFocus.GrabFocus();
    }

    private void ChooseFile(bool import)
    {
        _dialogFocus = GuiGetFocusOwner();
        _file.FileMode = import ? FileDialog.FileModeEnum.OpenFile : FileDialog.FileModeEnum.SaveFile;
        _file.Title = import ? "Import file" : "Export copy to a new file";
        _file.CurrentFile = import ? "" : $"district-{_selected!.Id[..8]}.vdsave";
        _file.PopupCentered(new Vector2I(880, 610));
    }

    internal void OfferImport(string path)
    {
        // Opening the browser starts a library scan. Let it finish before asking,
        // and never replace a pending confirmation, edit or disk operation.
        if (Saving || _file.Visible || _confirm.Visible || _renameDialog.Visible || Busy && !_reading) return;
        _droppedFile ??= path;
    }

    private void Import(string path)
    {
        Run("Checking the portable file…", () => _saves.Import(path), entry =>
        {
            _search.Text = "";
            Refresh(entry.Id, success: "Imported a new manual save. Review it before loading.");
        });
    }

    private void Transfer(string path)
    {
        if (_file.FileMode == FileDialog.FileModeEnum.OpenFile) Import(path);
        else if (_selected is { } entry)
        {
            if (!path.EndsWith(".vdsave", StringComparison.OrdinalIgnoreCase)) path += ".vdsave";
            Run("Exporting a portable copy…", () => _saves.Export(entry, path),
                target => Message("Exported " + Path.GetFileName(target) + "."));
        }
    }

    public override void _Input(InputEvent input)
    {
        if (!Visible || _file.Visible || _confirm.Visible || _renameDialog.Visible ||
            input is not InputEventKey { Pressed: true } key) return;
        if (key.Keycode == Key.Escape)
        {
            SetInputAsHandled();
            if (!key.Echo) Cancel();
            return;
        }
        if ((GuiGetFocusOwner() is not LineEdit || key.CtrlPressed || key.MetaPressed || key.Unicode == 0)
            && DistrictInput.Match(key, false) == "save_search")
        {
            SetInputAsHandled();
            _search.GrabFocus();
            _search.SelectAll();
            return;
        }
        if (Busy) return;
        var focus = GuiGetFocusOwner();
        if (key.Keycode is Key.Down or Key.Up && (focus == _search || focus == _name || focus?.GetParent() == _rows)
            && _buttons.Count > 0)
        {
            var buttons = _buttons.Values.ToArray();
            int index = Array.IndexOf(buttons, focus as Button);
            var next = index < 0 ? 0 : Math.Clamp(index + (key.Keycode == Key.Down ? 1 : -1), 0, buttons.Length - 1);
            buttons[next].GrabFocus();
            SetInputAsHandled();
        }
        else if (!key.Echo && key.Keycode is Key.Enter or Key.KpEnter && focus?.GetParent() == _rows)
        {
            SetInputAsHandled();
            Primary();
        }
    }
}
