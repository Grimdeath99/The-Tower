using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

public partial class Main
{
    internal long? SelectedSkyId { get; private set; }
    internal int SkyHeight { get; private set; } = 1;
    internal bool IsSkyTool => ActiveTool is "sky-lobby" or "skybridge" or "sky-resize";
    private SkyStructure? SelectedSky => SelectedSkyId is long id ? World.SkyById(id) : null;
    private VBoxContainer _skyTools = null!, _skyControls = null!;
    private readonly Dictionary<int, Button> _skyHeights = [];
    private Label _skyPrice = null!, _skyStatus = null!, _skyMetrics = null!, _skyNote = null!;
    private Button _skyLink = null!, _skyTransport = null!, _skyUndo = null!, _skyResize = null!, _skyClose = null!, _skyRemove = null!, _skyPeriod = null!;
    private TextureRect _skyImage = null!, _skyInspectorArt = null!;
    private bool _allCrossings;

    private static TextureRect SkyPicture(bool bridge, int height) => new()
    {
        Texture = TowerCanvas.SkyThumbnail(bridge, height),
        TextureFilter = TextureFilterEnum.Nearest,
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        MouseFilter = MouseFilterEnum.Ignore,
        CustomMinimumSize = new Vector2(0, bridge ? 52 : 84)
    };

    private void BuildSkyControls()
    {
        var rates = Catalog.SkyRates;
        _skyTools = Column(5);
        _skyTools.Name = "SkyStructures";
        _skyTools.Visible = false;
        _sidebarStructure.AddChild(_skyTools);
        void Card(string tool, string label, string hint, bool bridge)
        {
            var b = Button("", () => SetTool(tool), hint);
            b.ToggleMode = true;
            b.Name = bridge ? "Skybridge" : "SkyLobby";
            _toolButtons[tool] = b;
            var content = Column(2);
            content.MouseFilter = MouseFilterEnum.Ignore;
            var title = Heading(label, 21);
            title.MouseFilter = MouseFilterEnum.Ignore;
            title.HorizontalAlignment = HorizontalAlignment.Center;
            content.AddChild(title);
            var art = SkyPicture(bridge, 1);
            if (!bridge) _skyImage = art;
            content.AddChild(art);
            b.AddChild(content);
            content.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 5);
            b.CustomMinimumSize = new Vector2(0, bridge ? 92 : 124);
            _skyTools.AddChild(b);
        }
        Card("sky-lobby", "Sky Lobby", "Drag at least two bays along an elevated floor. Only the base is walkable.", false);
        var heights = new HBoxContainer();
        foreach (int height in new[] { 1, 2, 3 })
        {
            var b = Button(height + "F", () => { SkyHeight = height; SetTool("sky-lobby"); },
                $"{height} storey hall · {ExactMoney(rates.LobbyBayMinor * height)} per bay");
            b.ToggleMode = true;
            b.Name = $"SkyHeight{height}";
            b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            heights.AddChild(b);
            _skyHeights.Add(height, b);
        }
        _skyTools.AddChild(heights);
        _skyPrice = Text("", 14, Accent);
        _skyPrice.HorizontalAlignment = HorizontalAlignment.Center;
        _skyTools.AddChild(_skyPrice);
        Card("skybridge", "Skybridge", "Drag between facing Sky Lobbies on the same floor. Only the air gap is priced.", true);
        var span = Wrap($"{ExactMoney(rates.ConnectionMinor)} + {ExactMoney(rates.BridgeBayMinor)} / bay", 14, Accent);
        span.HorizontalAlignment = HorizontalAlignment.Center;
        _skyTools.AddChild(span);
        _skyUndo = Button("Undo structure", UndoSkyEdit);
        _skyTools.AddChild(_skyUndo);
        RefreshSkyTools();
    }

    private void RefreshSkyTools()
    {
        foreach (var (height, button) in _skyHeights) button.SetPressedNoSignal(height == SkyHeight);
        _skyPrice.Text = $"{ExactMoney(Catalog.SkyRates.LobbyBayMinor * SkyHeight)} / bay  ·  {SkyHeight}F";
        _skyImage.Texture = TowerCanvas.SkyThumbnail(false, SkyHeight);
        _skyUndo.Disabled = IsPlanning || !World.CanUndoSky;
    }

    private void BuildSkyInspector(VBoxContainer content)
    {
        _skyControls = Column(9);
        _skyControls.Visible = false;
        _skyInspectorArt = SkyPicture(false, 1);
        _skyControls.AddChild(_skyInspectorArt);
        _skyStatus = Heading("", 23);
        _skyControls.AddChild(_skyStatus);
        _skyMetrics = Wrap("", 16, PropertyInk);
        _skyControls.AddChild(_skyMetrics);
        _skyNote = Wrap("", 14, PropertyMuted);
        _skyControls.AddChild(_skyNote);
        PropertyLine(_skyControls);
        var tools = new GridContainer { Columns = 2 };
        tools.AddThemeConstantOverride("h_separation", 6);
        tools.AddThemeConstantOverride("v_separation", 6);
        _skyPeriod = PropertyButton("Today", "chart", () => { _allCrossings = !_allCrossings; Refresh(); });
        tools.AddChild(_skyPeriod);
        tools.AddChild(PropertyButton("Traffic", "people", () => SelectView(Overlay == "Traffic" ? "None" : "Traffic")));
        _skyResize = PropertyButton("Resize lobby", "edit", () => { ShowBuildCategory("Structure"); SetTool("sky-resize"); });
        _skyClose = PropertyButton("Close", "status", () =>
        {
            if (SelectedSky is { } s) SkyResult(EditSession().World.SetSkyClosed(s.Id, !s.Closed));
        });
        tools.AddChild(_skyClose);
        tools.AddChild(_skyResize);
        _skyControls.AddChild(tools);
        _skyTransport = PropertyButton("Add transport", "lift", () =>
        {
            SetTool("select");
            ShowBuildCategory("Transport");
            SetStatus(SelectedSky is { IsBridge: true } deck && Session.SkyApproachHint(deck) is { } hint
                ? hint : "Drag a lift through the hall or click its base with Stairs or Escalator.");
        });
        _skyControls.AddChild(_skyTransport);
        _skyLink = PropertyButton("Connect utilities", "bolt", () =>
        {
            if (SelectedSky is { IsBridge:true } span)
                SkyResult(EditSession().SetUtilityLink(span.Id,!Session.UtilityLink(span.Id)));
        });
        _skyControls.AddChild(_skyLink);
        _skyRemove = PropertyButton("Remove", "trash", () =>
        {
            if (SelectedSky is { } s) SkyResult(s.PendingRemoval ? EditSession().CancelSkyRemoval(s.Id) : EditSession().RequestSkyRemoval(s.Id));
        }, true);
        _skyControls.AddChild(_skyRemove);
        content.AddChild(_skyControls);
    }

    private void SkyResult(CommandResult result)
    {
        if (result.Success)
        {
            if (ActiveTool == "sky-resize") SetTool("select");
            PlayCue(660);
        }
        Refresh();
        SetStatus(result.Message);
    }

    private void UndoSkyEdit()
    {
        if (IsPlanning) return;
        var target = World.SkyUndoTarget;
        var result = EditSession().UndoSky();
        if (result.Success) { ClearEntitySelection(); SelectedSkyId = target?.Id; }
        SkyResult(result);
    }

    internal void SelectSky(long id)
    {
        ClearEntitySelection();
        SelectedSkyId = id;
        _propertyScroll.ScrollVertical = 0;
        if (Managing) { _manageInspector = true; LayoutManage(); }
        Refresh();
    }

    private void RefreshSkyInspector()
    {
        _skyUndo.Disabled = IsPlanning || !World.CanUndoSky;
        if (SelectedPersonId != null || SelectedId != null || SelectedBankId != null ||
            SelectedConnection != null || SelectedSky == null) SelectedSkyId = null;
        _skyControls.Visible = SelectedSkyId.HasValue;
        if (SelectedSky is not { } s) return;
        _inspector.Visible = false;
        _propertyDefault.Visible = false;
        _propertyName.Text = s.IsBridge ? "Skybridge" : "Sky Lobby";
        _propertyAddress.Text = $"{FloorName(s.Floor)}F · #{s.Id}";
        _propertyEmblem.Texture = HudIcon(s.IsBridge ? "layers" : "office", 36, "8ee8ff");
        var image = TowerCanvas.SkyThumbnail(s.IsBridge, s.Height);
        if (_skyInspectorArt.Texture != image)
        {
            _skyInspectorArt.Texture = image;
            _skyInspectorArt.CustomMinimumSize = new Vector2(0, Math.Min(210, s.Height * 92));
        }
        var state = Session.SkyStatus(s.Id);
        _skyStatus.Text = state.ToUpperInvariant() + $"    ·    {s.Width} bays" + (s.IsBridge ? "" : $" × {s.Height}F");
        _skyStatus.AddThemeColorOverride("font_color", state == "Open" ? new Color("80eab1") :
            state == "Building" ? Accent : new Color("ffbf85"));
        var links = World.SkyStructures.Where(b => b.IsBridge &&
            (s.IsBridge ? b.Id == s.Id : b.LeftLobbyId == s.Id || b.RightLobbyId == s.Id)).ToList();
        string wings = s.IsBridge ? $"Wings {World.SkyById(s.LeftLobbyId)?.WingId} ↔ {World.SkyById(s.RightLobbyId)?.WingId}"
            : $"Wing {s.WingId}  ·  {links.Count} linked " + (links.Count == 1 ? "bridge" : "bridges");
        var crossings = links.Sum(b => _allCrossings ? b.Crossings : b.CrossingsToday);
        _skyMetrics.Text = $"{wings}\nFloor {FloorName(s.Floor)}    ·    Bays {s.X + 1}–{s.End}\n\n"
            + (s.IsBridge ? "" : $"In lobby     {Session.SkyPeople(s.Id):N0}\n")
            + $"On bridges     {links.Sum(b => Session.SkyPeople(b.Id)):N0}\n"
            + $"Crossings     {crossings:N0}   ·   {(_allCrossings ? "all time" : "today")}";
        _skyPeriod.Text = _allCrossings ? "Show today" : "Show all time";
        _skyLink.Visible = s.IsBridge;
        _skyLink.Disabled = s.PendingRemoval || s.WorkRemaining > 0 || IsPlanning;
        _skyLink.Text = Session.UtilityLink(s.Id) ? "Disconnect utilities" : "Connect utilities";
        _skyResize.Visible = !s.IsBridge;
        _skyTransport.Visible = !s.IsBridge || World.SkyOpen(s.LeftLobbyId) && World.SkyOpen(s.RightLobbyId)
            && Session.SkyApproachHint(s) != null;
        _skyTransport.Disabled = s.PendingRemoval || !s.IsBridge && s.WorkRemaining > 0 || IsPlanning;
        _skyResize.Disabled = _skyClose.Disabled = s.PendingRemoval || s.WorkRemaining > 0 || IsPlanning;
        _skyClose.Text = s.Closed ? "Reopen" : "Close";
        var removal = Session.QuoteSkyRemoval(s.Id);
        _skyNote.Text = Session.SkyAccessNote(s) + (!s.PendingRemoval && !removal.Success ? "\n" + removal.Message : "");
        _skyRemove.Text = s.PendingRemoval ? "Cancel removal" : !removal.Success ? "Removal blocked"
            : $"Remove   ·   Refund {ExactMoney(Math.Abs(removal.CostMinor))}";
        _skyRemove.Disabled = IsPlanning || !s.PendingRemoval && !removal.Success;
    }
}
