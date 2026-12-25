using Godot;
using VerticalDistrict.Core.Persistence;
using static Godot.Control;

namespace VerticalDistrict.Game;

internal partial class SaveBrowser
{
    private static readonly Color Ink = new("edf6ff"), Cyan = new("78dcf8"),
        Muted = new("aec7dc"), Amber = new("ffc18c");
    private Label _heading = null!, _status = null!, _count = null!;
    private LineEdit _name = null!, _search = null!, _renameField = null!;
    private HBoxContainer _newRow = null!;
    private VBoxContainer _rows = null!;
    private ScrollContainer _scroll = null!;
    private Button _new = null!, _primary = null!, _recover = null!, _export = null!,
        _import = null!, _close = null!, _refresh = null!, _setup = null!, _rename = null!, _delete = null!;
    private CheckButton _fork = null!;
    private ConfirmationDialog _confirm = null!, _renameDialog = null!;
    private FileDialog _file = null!;
    private readonly Dictionary<string, Button> _buttons = new();
    private readonly List<(TextureRect Target, TowerPreview Preview)> _previews = new();
    private bool _previewLayoutChanged;
    private VBoxContainer _body = null!;
    private StyleBoxFlat _padding = null!;
    private bool _compact;
    private float _typeFactor = 1;

    internal void FitControls(Vector2 size, float text)
    {
        _typeFactor = text;
        _compact = size.X < 1020 * text || size.Y < 650;
        _body.AddThemeConstantOverride("separation", _compact ? 6 : 14);
        _padding.ContentMarginLeft = _padding.ContentMarginRight = _compact ? 14 : 30;
        _padding.ContentMarginTop = _padding.ContentMarginBottom = _compact ? 10 : 24;
        _close.Text = _compact ? "Back" : "Back   ·   Esc";
        _search.PlaceholderText = _compact ? "Search saves…" : "Search files by name, tower, city or ID";
        _recover.Text = _compact ? "Recover" : "Recover previous";
        _recover.TooltipText = "Recover the previous version of this save";
        _status.CustomMinimumSize = new(0, _compact ? 24 : 42);
        foreach (var row in _buttons.Values) FitSlot(row);
        _previewLayoutChanged = true;
    }

    private void FitSlot(Button row)
    {
        var line = row.GetChild<HBoxContainer>(0);
        line.AddThemeConstantOverride("separation", _compact ? 8 : 18);
        line.GetChild<TextureRect>(0).CustomMinimumSize = _compact ? new(100,50) : new(144,72);
        row.CustomMinimumSize = new(0, Math.Max(94, (_compact ? 88 : 74) * _typeFactor));
        var meta = line.GetChild<VBoxContainer>(2);
        meta.CustomMinimumSize = _compact ? new(192 * _typeFactor, 0) : Vector2.Zero;
        foreach (var label in meta.GetChildren().OfType<Label>())
            label.AutowrapMode = _compact ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off;
    }


    private static T Add<T>(Node parent, T child) where T : Node
    {
        parent.AddChild(child);
        return child;
    }

    private static StyleBoxFlat Surface(string fill, string border, int x, int y, int line = 1)
    {
        var box = new StyleBoxFlat
        {
            BgColor = new(fill), BorderColor = new(border), ContentMarginLeft = x, ContentMarginRight = x,
            ContentMarginTop = y, ContentMarginBottom = y, AntiAliasing = false
        };
        box.SetBorderWidthAll(line);
        return box;
    }

    private static Label Caption(Node parent, string text, Color color, int size)
    {
        var label = new Label { Text = text, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        parent.AddChild(label);
        return label;
    }

    private static Button Command(Node parent, string id, string text, string icon, Action run, bool accent = false)
    {
        var button = Add(parent, new Button
        {
            Name = id, Text = text, CustomMinimumSize = new(0, 46),
            Icon = Main.HudIcon(icon, 18, icon == "trash" ? "ffc18c" : "b5e0ff"),
            TextureFilter = CanvasItem.TextureFilterEnum.Linear,
            MouseDefaultCursorShape = CursorShape.PointingHand, FocusMode = FocusModeEnum.All
        });
        button.AddThemeConstantOverride("h_separation", 6);
        if (accent)
        {
            button.AddThemeStyleboxOverride("normal", Surface("155576", "62c5e8", 22, 8));
            button.AddThemeStyleboxOverride("hover", Surface("1d698a", "97ebff", 22, 8));
        }
        button.AddThemeStyleboxOverride("focus", Surface("00000000", "89eeff", 0, 0, 2));
        button.Pressed += run;
        return button;
    }

    private static LineEdit Field(Node parent, string id, string hint) => Add(parent, new LineEdit
    {
        Name = id, PlaceholderText = hint, ClearButtonEnabled = true, CustomMinimumSize = new(0, 46),
        SizeFlagsHorizontal = SizeFlags.ExpandFill
    });

    internal void Build(SaveSession saves, Theme theme)
    {
        _saves = saves;
        Theme = theme;
        CloseRequested += Cancel;
        // Embedded windows can lose keyboard focus after clicking the veil.
        // Keep navigation and Escape in the frontmost dialog.
        FocusExited += () => Callable.From(() =>
        {
            if (IsInsideTree() && Visible && !_file.Visible && !_confirm.Visible && !_renameDialog.Visible
                && !HasFocus() && IsEmbedded()) GrabFocus();
        }).CallDeferred();
        var panel = Add(this, new PanelContainer());
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        panel.AddThemeStyleboxOverride("panel", _padding = Surface("0c1a2e", "547491", 30, 24, 2));
        var page = Add(panel, new ScrollContainer { Name = "SavePage", FollowFocus = true,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled });
        var body = _body = Add(page, new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill });
        body.AddThemeConstantOverride("separation", 14);
        var header = Add(body, new HBoxContainer());
        _heading = Caption(header, "", Ink, 48);
        _heading.AddThemeFontOverride("font", Main.HeadingFont);
        _heading.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _count = Caption(header, "", Cyan, 17);
        _close = Command(header, "SaveClose", "Back   ·   Esc", "back", Cancel);
        Add(body, new ColorRect { Color = new("33536e"), CustomMinimumSize = new(0, 2) });

        _newRow = Add(body, new HBoxContainer());
        _name = Field(_newRow, "SaveName", "Name this checkpoint");
        _new = Command(_newRow, "NewSave", "New save", "plus", () => Save(null), true);
        _name.TextSubmitted += _ => { if (!_new.Disabled) Save(null); };
        _name.TextChanged += _ => UpdateActions();

        var tools = Add(body, new HBoxContainer());
        _search = Field(tools, "SaveSearch", "Search files");
        _search.TextChanged += _ => Render(_selected?.Id);
        _refresh = Command(tools, "SaveRefresh", "Refresh", "refresh", () => Refresh(_selected?.Id));
        _import = Command(tools, "ImportFile", "Import file", "import", () => ChooseFile(true));
        _scroll = Add(body, new ScrollContainer
        {
            Name = "SaveList", CustomMinimumSize = new(0, 130), SizeFlagsVertical = SizeFlags.ExpandFill, FollowFocus = true,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        });
        _rows = Add(_scroll, new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        _rows.AddThemeConstantOverride("separation", 7);
        _rows.SortChildren += () => _previewLayoutChanged = true;
        _scroll.GetVScrollBar().ValueChanged += _ => _previewLayoutChanged = true;
        _status = Caption(body, "", Muted, 16);
        _status.Name = "SaveStatus";
        _status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _status.CustomMinimumSize = new(0, 42);

        var actions = Add(body, new HFlowContainer());
        _rename = Command(actions, "RenameSave", "Rename", "edit", Rename);
        _delete = Command(actions, "DeleteSave", "Delete", "trash", Delete);
        _delete.AddThemeColorOverride("font_color", Amber);
        _export = Command(actions, "ExportCopy", "Export copy", "export", () => ChooseFile(false));
        _recover = Command(actions, "RecoverPrevious", "Recover previous", "recover", () => Load(true));
        Add(actions, new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        _fork = Add(actions, new CheckButton { Text = "Independent tower", Name = "ForkTower",
            TooltipText = "Start a separate quick save and autosave history for this tower." });
        _setup = Command(actions, "CreateDistrict", "New Game", "plus", () => Finish(_startNew!));
        _primary = Command(actions, "SavePrimary", "Load game", "folder", Primary, true);

        _confirm = Add(this, new ConfirmationDialog
        {
            Name = "SaveConfirm", Exclusive = true, MinSize = new(630, 178), CancelButtonText = "Cancel",
            DialogAutowrap = true, Theme = theme
        });
        _confirm.Confirmed += () => { var run = _confirmed; _confirmed = null; run?.Invoke(); };
        _confirm.Canceled += () => { _confirmed = null; RestoreFocus(); };
        _renameDialog = Add(this, new ConfirmationDialog
        {
            Name = "RenameDialog", Title = "Rename save", OkButtonText = "Rename", Exclusive = true,
            MinSize = new(570, 160), Theme = theme
        });
        var editor = Add(_renameDialog, new VBoxContainer());
        Caption(editor, "New name  ·  1–64 visible characters", Muted, 17);
        _renameField = Field(editor, "RenameField", "Save name");
        _renameField.TextChanged += _ => ValidateRename();
        _renameDialog.RegisterTextEnter(_renameField);
        _renameDialog.Canceled += RestoreFocus;
        _renameDialog.Confirmed += CommitRename;
        _file = Add(this, new FileDialog
        {
            Name = "PortableFile", Exclusive = true, Access = FileDialog.AccessEnum.Filesystem,
            Filters = ["*.vdsave;Vertical District"], ModeOverridesTitle = false,
            OverwriteWarningEnabled = false, DeletingEnabled = false, Theme = theme,
            MinSize = new(740, 520)
        });
        var documents = OS.GetSystemDir(OS.SystemDir.Documents);
        if (System.IO.Directory.Exists(documents)) _file.CurrentDir = documents;
        _file.FileSelected += Transfer;
        _file.Canceled += RestoreFocus;
    }

    private static StyleBoxFlat RowStyle(bool selected)
    {
        var style = Surface(selected ? "143d55" : "122840", selected ? "71dfff" : "28465f", 17, 10);
        style.BorderWidthLeft = selected ? 5 : 1;
        return style;
    }

    // Keep textures only for visible rows and a one-row buffer. Large libraries
    // can still be searched without uploading hundreds of images per keystroke.
    private void UpdatePreviews()
    {
        _previewLayoutChanged = false;
        var area = _scroll.GetGlobalRect().Grow(100);
        foreach (var (target, preview) in _previews)
        {
            if (area.Intersects(target.GetGlobalRect()))
                target.Texture ??= TowerThumbnail.Render(preview, _saves.Thumbnail(preview));
            else target.Texture = null;
        }
    }

    private void AddRow(SaveEntry entry, bool duplicate)
    {
        var button = Add(_rows, new Button
        {
            Name = "Slot_" + entry.Id, CustomMinimumSize = new(0, 94), FocusMode = FocusModeEnum.All,
            MouseDefaultCursorShape = CursorShape.PointingHand, TooltipText = entry.Name + "\n" + entry.Id
        });
        _buttons.Add(entry.Id, button);
        button.AddThemeStyleboxOverride("normal", RowStyle(false));
        button.AddThemeStyleboxOverride("hover", Surface("1a3954", "548bad", 17, 10));
        button.AddThemeStyleboxOverride("focus", Surface("00000000", "84e5ff", 0, 0, 2));
        var line = Add(button, new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore });
        line.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        line.OffsetLeft = 12;
        line.OffsetRight = -18;
        line.AddThemeConstantOverride("separation", 18);
        var image = Add(line, new TextureRect
        {
            Name = "TowerPreview", MouseFilter = MouseFilterEnum.Ignore,
            CustomMinimumSize = new(144, 72), SizeFlagsVertical = SizeFlags.ShrinkCenter,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = CanvasItem.TextureFilterEnum.Linear
        });
        if (entry.Preview != null) _previews.Add((image, entry.Preview));
        else Caption(image, "Unavailable", Muted, 15).SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        var left = Add(line, new VBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore,
            Alignment = BoxContainer.AlignmentMode.Center
        });
        left.AddThemeConstantOverride("separation", 3);
        var title = Caption(left, entry.Name, entry.Usable ? Ink : Amber, 19);
        title.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        var details = Caption(left, entry.Usable ? $"{entry.Tower}   ·   {entry.Location}   ·   {entry.Clock}" :
            entry.Error ?? "Unavailable", entry.Usable ? Muted : Amber, 16);
        details.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;

        var right = Add(line, new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore,
            Alignment = BoxContainer.AlignmentMode.Center });
        right.AddThemeConstantOverride("separation", 3);
        string tag = entry.Kind.ToString().ToUpperInvariant();
        if (duplicate || !entry.Usable) tag += "    #" + entry.Id[..Math.Min(8, entry.Id.Length)];
        tag += entry.HasBackup ? "    ·    Backup available" : "    ·    No backup";
        Caption(right, tag, Cyan, 15).HorizontalAlignment = HorizontalAlignment.Right;
        Caption(right, entry.SavedUtc == default ? "" : $"{entry.SavedUtc:yyyy-MM-dd   HH:mm:ss} UTC",
            Muted, 15).HorizontalAlignment = HorizontalAlignment.Right;
        FitSlot(button);
        button.FocusEntered += () => Select(entry);
        button.Pressed += () => Select(entry);
    }
}
