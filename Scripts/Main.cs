using Godot;
using VerticalDistrict.Core;
using System.Globalization;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

/// <summary>Godot adapter. All construction mutations are validated core commands.</summary>
public partial class Main : Control
{
    public GameSession Session { get; private set; } = null!;
    internal bool SimulationPaused => _runner.Speed == 0 || SettingsActive || PrestigeOpen || LiftPickerOpen || LiftManagementOpen || Session?.CareerEnded == true || _cpu?.Status.TimeScale == 0 ||
        _smallPreview?.Visible == true || _leisurePreviewDialog?.Visible == true || _companyNamesDialog?.Visible == true;
    public ConstructionWorld World => Session.World;
    public ContentCatalog Catalog { get; private set; } = null!;
    public string ActiveTool { get; private set; } = "select";
    public string ActiveDefinition { get; private set; } = "office";
    public long? SelectedId { get; private set; }
    public TowerCanvas Canvas { get; private set; } = null!;
    public bool BlocksWorldInput => !_initialized || SettingsActive || _reset?.Visible == true || AnyManagementDialogVisible;
    public void ReleaseSearchFocus()
    {
        _search.ReleaseFocus();
        _roomFinder.ReleaseFocus();
        _manageSearch?.ReleaseFocus();
    }
    private Label _funds = null!, _summary = null!, _inspector = null!, _status = null!, _toolLabel = null!;
    private Button _demolishSelection = null!;
    private LineEdit _search = null!;
    private VBoxContainer _roomList = null!;
    private readonly Dictionary<string, Button> _toolButtons = new();
    private ConfirmationDialog _reset = null!;
    private DistrictStart _pendingDistrict = new();
    private bool _initialized;
    private static readonly Color Ink = new("eef5ff"), Muted = new("afc4db"), Accent = new("78d7ff");

    public override void _Ready()
    {
        try
        {
            FitDesktopWindow();
            Catalog = ContentCatalog.Load(Godot.FileAccess.GetFileAsString("res://Data/construction.catalog.json"));
            LoadSessionDefinitions();
            LoadOfficeCompanies();
            InitializeServices();
            InitializeCpu();
            CreateTheme();
            ApplyContrast(Preferences.HighContrast);
            InitializeInterfaceProfile();
            InitializeSaving();
            InitializeSettingsChecks();
            if (!IsSkyExample && IsInGroup("player_start") && !OS.GetCmdlineUserArgs().Contains("--construction-smoke"))
            {
                if (!OpenElevatorExample()) OpenTitle();
                return;
            }
            var placementFixture = IsInGroup("transport_fixture");
            var lobbyFixture = IsInGroup("lobby_fixture");
            var demolitionFixture = IsInGroup("demolition_fixture");
            Session = IsSkyExample ? SkySite(true) : IsInGroup("inhabited_fixture") ? InhabitedScenario.Create(Catalog, _rules, _locations) : demolitionFixture ? DemolitionSite() : lobbyFixture ? LobbySite() : placementFixture ? PlacementFixture(splitRoof: true) : MorningDistrictScenario.Create(Catalog, _rules, _locations);
            BuildInterface();
            BuildManagementDialogs();
            ResetSessionView();
            SelectOpeningOffice();
            Refresh();
            _statusPanel.Visible = false;
            _initialized = true;
            if (IsSkyExample) Callable.From(ShowSkyExample).CallDeferred();
            if (demolitionFixture)
            {
                _runner.SetSpeed(0);
                FramePlacement(13, 1);
                SetTool("demolish");
                Refresh();
            }
            if (lobbyFixture)
            {
                _runner.SetSpeed(0);
                ShowRoomsPalette();
                ChooseLobbyHeight(1);
            }
            if (placementFixture)
            {
                _runner.SetSpeed(0);
                ShowBuildCategory("Transport");
                SetTool("stair");
                Refresh();
            }
            if (OS.GetCmdlineUserArgs().Contains("--construction-smoke"))
                Callable.From(RunSmoke).CallDeferred();

        }
        catch (Exception ex)
        {
            GD.PushError($"Vertical District startup failed: {ex}");
            AddChild(new Label { Text = "Unable to open the construction catalogue.\n" + ex.Message, Position = new Vector2(30, 30) });
            if (OS.GetCmdlineUserArgs().Contains("--construction-smoke")) GetTree().Quit(1);
        }
    }

    private void FitDesktopWindow()
    {
        var window = GetWindow();
        if (DisplayServer.GetName() == "headless" || window.Mode != Window.ModeEnum.Windowed || Engine.IsEmbeddedInEditor()) return;
        var desktop = DisplayServer.ScreenGetUsableRect(window.CurrentScreen);
        var room = desktop.Size - new Vector2I(32, 54);
        if (room.X <= 0 || room.Y <= 0) return;
        var ratio = Math.Min((float)room.X / window.Size.X, (float)room.Y / window.Size.Y);
        if (ratio >= 1) return;
        window.Size = new Vector2I((int)(window.Size.X * ratio), (int)(window.Size.Y * ratio));
        window.Position = desktop.Position + (desktop.Size - window.Size) / 2;
    }

    public static string Money(long value) => "$" + (value / 100m).ToString("N0", CultureInfo.InvariantCulture);
    private void CreateTheme()
    {
        Theme = new Theme { DefaultFontSize = FontPixels(DesignTextSize), DefaultFont = ThemeDB.FallbackFont };
        Theme.SetColor("font_color", "Label", Ink);
        Theme.SetColor("font_color", "Button", Ink);
        Theme.SetColor("font_hover_color", "Button", Colors.White);
        Theme.SetColor("font_pressed_color", "Button", Accent);
        Theme.SetColor("font_disabled_color", "Button", Muted.Darkened(.25f));
        Theme.SetStylebox("normal", "Button", Box("14263c", "415c79", 6));
        Theme.SetStylebox("hover", "Button", Box("234765", "76cff7", 6));
        Theme.SetStylebox("pressed", "Button", Box("21436a", "76cdfa", 6));
        Theme.SetStylebox("disabled", "Button", Box("101a29", "2b4056", 6));
        Theme.SetStylebox("focus", "Button", Box("183453", "76cdfa", 6));
        foreach (var state in new[] { "normal", "hover", "pressed", "disabled" })
            Theme.SetStylebox(state, "OptionButton", Theme.GetStylebox(state, "Button"));
        Theme.SetStylebox("panel", "AcceptDialog", Box("0e1e32", "3f6387", 5));
        Theme.SetStylebox("panel", "PopupMenu", Box("0e1e32", "3f6387", 4));
        Theme.SetColor("font_color", "OptionButton", Ink);
        Theme.SetStylebox("normal", "LineEdit", Box("0b1727", "415c79", 5));
        Theme.SetColor("font_color", "LineEdit", Ink);
        Theme.SetColor("font_placeholder_color", "LineEdit", Muted);
        Theme.SetConstant("separation", "VBoxContainer", 10);
        Theme.SetConstant("separation", "HBoxContainer", 10);
    }

    private static StyleBoxFlat Box(string color, string border, int radius = 0)
    {
        radius = Math.Min(radius, 2);
        var s = new StyleBoxFlat { BgColor = new Color(color), BorderColor = new Color(border),
            BorderWidthBottom = 1, BorderWidthTop = 1, BorderWidthLeft = 1, BorderWidthRight = 1,
            CornerRadiusTopLeft = radius, CornerRadiusTopRight = radius, CornerRadiusBottomLeft = radius,
            CornerRadiusBottomRight = radius, ContentMarginLeft = 11, ContentMarginRight = 11,
            ContentMarginTop = 7, ContentMarginBottom = 7 };
        return s;
    }
    private static Label Text(string text, int size = 15, Color? color = null)
    {
        var label = new Label { Text = text, MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.Linear };
        label.AddThemeFontSizeOverride("font_size", size);
        if (color.HasValue) label.AddThemeColorOverride("font_color", color.Value);
        return label;
    }
    private static Label Wrap(string text, int size = 14, Color? color = null)
    {
        var label = Text(text, size, color);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return label;
    }
    private Button Button(string text, Action action, string hint = "")
    {
        var button = new Button { Text = text, MouseDefaultCursorShape = CursorShape.PointingHand, TextureFilter = TextureFilterEnum.Linear,
            FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 38) };
        DistrictHints.Set(button, hint);
        button.Pressed += action;
        return button;
    }
    private static PanelContainer Panel(Control child, string background = "112330")
    {
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", Box(background, "2b414e"));
        panel.AddChild(child);
        return panel;
    }

    private void BuildInterface()
    {
        // The camera is mounted on its own fixed stage. UI layout has no authority
        // over the tower origin, zoom, drafts or point-to-bay conversion.
        var world = new Control { Name = "WorldStage", MouseFilter = MouseFilterEnum.Ignore };
        AddChild(world);
        world.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        world.OffsetTop = TowerCanvas.WorldTop;
        world.OffsetBottom = -TowerCanvas.WorldBottom;
        _uiRoot = new Control { Name = "GameInterface", MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_uiRoot);
        _uiRoot.Scale = Vector2.One * UiScale;
        _uiRoot.Size = UiSize;
        var page = Column(0);
        page.MouseFilter = MouseFilterEnum.Ignore;
        _uiRoot.AddChild(page);
        page.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        page.AddChild(BuildMasthead());
        var stage = _uiStage = new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        page.AddChild(stage);
        Canvas = new TowerCanvas { Name = "TowerCanvas", OwnerGame = this, ClipContents = true, MouseFilter = MouseFilterEnum.Stop };
        Canvas.CreateScenery(world);
        world.AddChild(Canvas);
        Canvas.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var sidebar = _uiSidebar = BuildSidebar();
        stage.AddChild(sidebar);
        sidebar.SetAnchorsPreset(LayoutPreset.LeftWide);
        sidebar.OffsetTop = 15; sidebar.OffsetBottom = -5; sidebar.OffsetRight = 218;
        var property = _uiProperty = BuildPropertyPanel();
        stage.AddChild(property);
        property.SetAnchorsPreset(LayoutPreset.RightWide);
        property.OffsetLeft = -420; property.OffsetRight = -10;
        property.OffsetTop = 25; property.OffsetBottom = -50;
        var floating = _uiFloating = Column(4);
        floating.MouseFilter = MouseFilterEnum.Ignore;
        floating.GrowVertical = GrowDirection.Begin;
        stage.AddChild(floating);
        floating.SetAnchorsPreset(LayoutPreset.CenterBottom);
        floating.OffsetLeft = -365; floating.OffsetRight = 365;
        floating.OffsetTop = floating.OffsetBottom = -10;
        _toolLabel = Text("",14,Accent);
        _toolPanel = Surface(_toolLabel, "112644", 8, 4);
        _toolPanel.Visible = false;
        floating.AddChild(_toolPanel);
        _status = Wrap("",14,Ink);
        _statusPanel = Surface(_status,"102035",10,6);
        _statusPanel.Visible = false;
        floating.AddChild(_statusPanel);
        Canvas.SetHudBounds(sidebar, property, floating);
        BuildAnalytics(stage, sidebar, property, floating);
        BuildManageDock(stage);
        page.AddChild(BuildUtilityView());
        page.AddChild(BuildOperationsBar(floating));
        stage.AddChild(_finderPanel);
        _finderPanel.SetAnchorsPreset(LayoutPreset.BottomRight);
        _finderPanel.GrowVertical = GrowDirection.Begin;
        _finderPanel.OffsetLeft = -390; _finderPanel.OffsetRight = -14;
        _finderPanel.OffsetTop = _finderPanel.OffsetBottom = -5;
        RefreshRoomList();
        _reset = new ConfirmationDialog { Title = "Start a new district?", DialogText = "Unsaved changes in the current district will be discarded. Use Save before starting over.", MinSize = new Vector2I(440, 140) };
        _reset.Confirmed += () => StartDistrict(_pendingDistrict);
        AddChild(_reset);
    }

    private void AddTool(Container target, string id, string caption, string hint)
    {
        var b = Button(caption, () => SetTool(id), hint);
        b.Alignment = HorizontalAlignment.Left;
        b.ToggleMode = true;
        _toolButtons[id] = b;
        target.AddChild(b);
    }
    private void RefreshRoomList()
    {
        _cardStates.Clear();
        foreach (var child in _roomList.GetChildren()) { _roomList.RemoveChild(child); child.QueueFree(); }
        if (!ShowCollectionFilters()) return;
        if (_sidebarCategory == "Decor") { RefreshDecorList(); return; }
        foreach (var d in FilteredCatalogue())
        {
            if (d.Id == "lobby" && string.IsNullOrWhiteSpace(_search.Text)) continue;
            var gate = CatalogueGate(d);
            if (UsesCards || _sidebarCategory == "Transport" && d.Id == "subway")
            {
                _roomList.AddChild(CatalogueCard(d, gate));
                continue;
            }
            var location = d.Local is { } local ? $"\n{local.Role} · {local.Origin}" : "";
            var b = Button(d.Id == "lobby" ? "Entrance Lobby\nDrag on G  ·  1–3 floors" : $"{d.Service?.Name ?? d.Name}{location}\n{d.Width} × {d.Height}  ·  {Money(d.CostMinor)}" + (gate.Length > 0 ? "\nLocked" : ""),
                () =>
                {
                    if (d.Local != null) FocusBuildEntry(CollectionFor(d.Local), d.Id);
                    else if (DecorCatalog.IsRoom(d.Id)) FocusBuildEntry("Decor", d.Id);
                    else if (UtilityCatalog.IsRoom(d.Id)) FocusBuildEntry("Utilities", d.Id);
                    else if (d.Office != null) FocusBuildEntry("Offices", d.Id);
                    else if (d.Dining != null) FocusBuildEntry(DiningCategory, d.Id);
                    else if (IsServiceRoom(d)) FocusBuildEntry(CatalogueGroup(d), d.Id);
                    else if (IsLeisure(d)) FocusBuildEntry("Leisure", d.Id);
                    else if (gate.Length == 0) SetTool("room", d.Id);
                    else OpenCatalogueEntry(d.Id);
                }, CatalogueDescription(d));
            b.Alignment = HorizontalAlignment.Left;
            b.FocusMode = FocusModeEnum.All;
            b.Icon = FacilityIcon(d, 22);
            b.AddThemeConstantOverride("h_separation", 10);
            b.CustomMinimumSize = new Vector2(0, 51);
            b.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            b.AddThemeFontSizeOverride("font_size", 14);
            b.ToggleMode = true;
            b.ButtonPressed = ActiveTool == "room" && ActiveDefinition == d.Id;
            b.Name = d.Id;
            _roomList.AddChild(b);
        }
        if (CardCatalogueOpen && ActiveTool == "room" && InSidebarCategory(Catalog.Get(ActiveDefinition)) &&
            !_roomList.GetChildren().OfType<Button>().Any(b => b.Name == ActiveDefinition))
        {
            // A filtered-out card must not leave an invisible placement tool armed.
            bool typing = _search.HasFocus();
            SetTool("select");
            if (typing) _search.GrabFocus();
        }
        _hotelSupport.Visible = _sidebarCategory == "Hotel" && _roomList.GetChildCount() != 0;
        if (_roomList.GetChildCount() == 0)
        {
            string empty = _sidebarCategory switch
            {
                "Local" => $"No matching rooms in {HomeCountry}. Try another role or clear the search.",
                "Worldwide" => "No matching imports. Try another country or clear the search.",
                "Hotel" => "No matching hotel designs. Clear your search or change the filters.",
                DiningCategory => "No matches in this tab. Try another tab or clear the filters.",
                "Utilities" when _utilityFilter == "operations" && _favoriteCrewsOnly.ButtonPressed => "No matching crews. Star a crew room or turn off Favorites only.",
                "Services" when _favoriteServicesOnly.ButtonPressed => "No matching favorites. Star a service or turn off Favorites only.",
                "Offices" when _favoriteOfficesOnly.ButtonPressed => "No matching favorites. Star an office or turn off Favorites only.",
                "Offices" => "No matching offices. Try All or clear the search.",
                "Leisure" when _favoriteLeisureOnly.ButtonPressed => "No matching favorites. Star a venue or turn off Favorites only.",
                "Leisure" or "Services" or "Utilities" => "No matches in this group. Try All or clear the filters.",
                "Residential" when _favoriteHomesOnly.ButtonPressed => "No matching favorites. Turn off Favorites only to see all homes.",
                "Residential" => "No matching homes. Clear your search or change the filters.",
                "Shops" => "No matching shops. Clear your search or change the filters.",
                _ => "No matching facilities."
            };
            _roomList.AddChild(Wrap(empty, 14, Muted));
            if (CollectionBrowser || _sidebarCategory is DiningCategory or "Leisure" or "Services" or "Offices" or "Utilities")
            {
                var reset = Button(_sidebarCategory switch { "Local" => "All local rooms", "Worldwide" => "All imports", "Services" => "All services", "Offices" => "All offices", "Utilities" => "All utilities", _ => "Show all venues" }, () => ShowBuildCategory(_sidebarCategory, "all"));
                reset.FocusMode = FocusModeEnum.All;
                var actions = Column(0);
                actions.AddChild(reset);
                _roomList.AddChild(actions);
            }
        }
    }
    public void SetTool(string tool, string? definition = null)
    {
        if (_draftWorld != null && tool is not ("floor" or "room" or "select" or "sky-lobby" or "skybridge"))
        {
            if (_toolButtons.TryGetValue(tool, out var unavailable)) unavailable.SetPressedNoSignal(false);
            SetStatus("Blueprints accept floor slabs and facilities. Build or discard this plan to edit transport or salvage.");
            return;
        }
        if (tool != "select")
        {
            if (Managing) ShowSidebarHome(false);
            CloseAnalytics();
        }
        // Global results and the facility guide resolve the same stable ID.
        // Route before arming placement, since switching pages cancels a preview.
        if (tool == "room" && definition != null)
        {
            if (!Catalog.TryGet(definition, out _) && (LeisureCatalog.ResolvePackId(definition) ?? ServiceCatalog.ResolvePackId(definition) ?? OfficeCatalog.ResolvePackId(definition) ?? UtilityCatalog.ResolvePackId(definition)) is { } canonical) definition = canonical;
            var facility = Catalog.Get(definition);
            if (!AvailableAtLocation(facility))
            {
                SetTool("select");
                SetStatus(CatalogueGate(facility));
                return;
            }
            string? category = facility.Local != null ? (CardCatalogueOpen && _roomList.HasNode(definition) ? _sidebarCategory : CollectionFor(facility.Local)) :
                UtilityCatalog.IsRoom(definition) || facility.Service is { IsOperations: true } ? "Utilities" :
                facility.Office != null ? "Offices" : definition == "subway" ? "Transport" : DecorCatalog.IsRoom(definition) ? "Decor" : IsHotel(facility) ? "Hotel" : IsHousing(facility) ? "Residential" : IsLeisure(facility) ? "Leisure" : IsServiceRoom(facility) ? "Services" : facility.Dining != null ? DiningCategory
                : facility.Shop != null && _sidebarCategory == "Rooms" && _search.Text.Length > 0 ? "Shops" : null;
            if (category != null && (_sidebarCategory != category || !CardCatalogueOpen || !_roomList.HasNode(definition)))
                FocusBuildEntry(category, definition);
        }
        ReleaseSearchFocus();
        Canvas.CancelFloorDrag();
        Canvas.CancelTransportDraft();
        if (tool != "piece") _movingPiece = null;
        MovingUtility = null;
        ActiveTool = tool;
        _liftPlan = null;
        if (HighCapacityLift.Find(tool) is { } selectedLift) _liftType = selectedLift;
        if (definition != null) ActiveDefinition = definition;
        if (IsLobbyTool && !_sidebarStructure.IsVisibleInTree()) ShowRoomsPalette();
        RefreshLobbyControls();
        if (IsSkyTool) RefreshSkyTools();
        foreach (var entry in _toolButtons) entry.Value.SetPressedNoSignal(entry.Key == tool);
        foreach (var child in _roomList.GetChildren()) if (child is Button { ToggleMode: true } b) b.SetPressedNoSignal(tool == "room" && b.Name == ActiveDefinition || tool == "piece" && b.Name == PieceDefinition);
        var transportChoice = Array.FindIndex(ConstructionTools, choice => choice.Tool == tool);
        _toolPanel.Visible = !IsLobbyTool && !IsSkyTool && tool is not ("select" or "floor" or "demolish");
        _toolLabel.Text = tool == "piece" ? (_movingPiece.HasValue ? "MOVE  /  " : "PLACE  /  ") + DecorCatalog.Get(PieceDefinition).Name.ToUpperInvariant()
            : tool == "pick-piece" ? "INSPECT DECOR" : tool == "room" ? "BUILD  /  " + (Catalog.Get(ActiveDefinition).Service?.Name ?? Catalog.Get(ActiveDefinition).Name).ToUpperInvariant()
            : tool == "remove-floor" ? "REMOVE FLOOR   /   ENTIRE LEVEL" : transportChoice >= 0 ? _toolButtons[tool].Text.ToUpperInvariant()
            : (HighCapacityLift.Find(tool)?.Name ?? tool).ToUpperInvariant();
        if (tool == "select") _statusPanel.Hide();
        else if (tool == "floor" && !BuildingSession.HasGroundLobby) SetStatus(GameSession.LobbyRequired);
        else if (IsLobbyTool) SetStatus($"{LobbyHeight}-floor lobby   ·   Drag along G. Change height with {BoundKey("lobby_1")}, {BoundKey("lobby_2")} or {BoundKey("lobby_3")}. Escape cancels.");
        else if (IsSkyTool) SetStatus(tool switch
        {
            "skybridge" => "Drag between facing arrows. Amber means the lobby needs public access.",
            "sky-resize" => "Drag an end handle. The opposite end stays fixed.",
            _ => "Drag two or more bays on an elevated floor. Choose 1F, 2F or 3F."
        });
        else SetStatus(tool switch { "floor" => "Drag across a level and release to build. Click for one bay. Right click or Escape cancels.",
            "piece" => "Click a free bay in a lobby or Double-height Atrium. Right click to cancel.",
            "pick-piece" => "Click a furnished bay. Repeat to select a different layer.",
            "room" when UtilityCatalog.Find(ActiveDefinition) is { } plant => plant.Connections,
            "room" when ActiveDefinition == "subway" => "24 × 3  ·  Click the bottom-left bay on B3 or deeper. Keep a two-way route from here to G.",
            "room" when Catalog.Get(ActiveDefinition) is { Local: { } local } room =>
                $"From {local.Origin}  ·  {room.Width} bays  ·  {ExactMoney(room.CostMinor)}  ·  Select the leftmost bay. Right-click to cancel.",
            "room" when Catalog.Get(ActiveDefinition).Office is { } office =>
                $"{office.Width} × {office.Height}  ·  {ExactMoney(office.CostMinor)}  ·  Place the bottom-left bay. Every level needs a route to and from G.",
            "room" when Catalog.Get(ActiveDefinition).Service is { } service =>
                $"{service.Width} × {service.Height}  ·  {ExactMoney(service.CostMinor)}  ·  Bottom-left entrance. " + ServiceTradeoff(service),
            "room" when Catalog.Get(ActiveDefinition).Leisure is { } venue =>
                $"{venue.Width} × {venue.Height}  ·  {ExactMoney(venue.CostMinor)}  ·  Place the bottom-left entrance. " +
                (venue.Height == 1 ? "Leave room for the line." : "Transport can cross each level."),
            "room" when Catalog.Get(ActiveDefinition) is { Residential: not null } home =>
                $"{home.Width} × {home.Height}  ·  {HousingPrice(home)}  ·  " +
                (home.Height == 2 ? "Place the lower entrance. Both floors can share space with transport." : "Choose a supported floor. Transport can pass through the home."),
            "room" => "Move over a floor to preview placement, including over transport. Left click to build. Right click to cancel.",
            "stair" => "Click the lower left bay. Build the floor above an entrance or Sky Lobby for full-height stairs.",
            "escalator" => "Click the lower left bay for both lanes. Build the floor above a lobby for a full-height run.",
            "elevator" or "elevator-express" or "elevator-service" or "elevator-deluxe" => "Drag up or down through any room. Stops need built floors. Inspect the elevator to change its stops.",
            HighCapacityLift.LargeId or HighCapacityLift.ExpressLargeId =>
                $"Drag up or down through rooms and lobbies. Stops need built floors. {BoundKey("elevators")} for bank options.",
            "extend-elevator" => "Drag an elevator's top or bottom handle to change its extent. Existing stops and cars are preserved; new landings begin disabled.",
            "inspect-transport" => "Click a connection or elevator to inspect transport over a room. Use Inspect room to select the room beneath it.",
            "inspect-room" => "Transport hidden. Click a room to inspect it. Escape restores the transport view.",
            "remove-transport" => "Click transport to remove only that installation. Rooms are preserved; occupied connections cannot be removed.",
            "demolish" => "Click a room, elevator, stair or escalator. Shift-click for the room behind transport.",
            "remove-floor" => "Click an empty outer level to remove all its floor sections. No salvage. Escape cancels.",
            _ => $"Select a room, person or elevator to inspect it. People lists riders and off-screen workers. {BoundKey("pause")} pauses time." });
        RefreshPlacementHud();
        Canvas.QueueRedraw();
    }
    private void StartSite(bool example) => StartDistrict(new(example ? DistrictScenario.Compact : DistrictScenario.Empty));
    public RoomInstance? RoomAt(int x, int floor) => World.Rooms.FirstOrDefault(r =>
        x >= r.X && x < r.X + World.RoomWidth(r) && floor >= r.Floor && floor < r.Floor + World.RoomHeight(r));
    public CommandResult PreviewAt(int x, int floor)
    {
        if (x < 0 || x >= World.SiteWidth) return new CommandResult(false, $"Outside the {World.SiteWidth}-bay building boundary.");
        if (IsTransportTool(ActiveTool)) return PreviewTransportDraft(Canvas.TransportDraftAt(x, floor));
        return ActiveTool switch
        {
            "floor" => BuildingSession.QuoteFloorSpan(floor, x, x + 1).Check,
            "room" when IsLobbyTool => BuildingSession.QuoteLobby(floor, x, x + 1, LobbyHeight).Check,
            "piece" => PiecePreview(x, floor).Check,
            "pick-piece" => new(PiecesAt(x, floor).Any(), "Inspect furniture at this bay."),
            "room" when MovingUtility is long source => Session.QuoteUtilityMove(source, x, floor),
            "room" => RoomBuildPreview(x, floor),
            "inspect-room" => RoomAt(x, floor) is { } room ? new(true, $"Inspect {Catalog.Get(room.DefinitionId).Name} #{room.Id}.")
                : new(false, "No room at this location."),
            "demolish" => TransportRemovalAt(x, floor)?.Check ??
                (RoomAt(x, floor) is { } r ? Session.QuoteDemolition(r.Id).Check : new(false, "No room or transport here.")),
            "remove-floor" => World.HasFloor(floor, x) ? Session.ValidateDemolishFloor(floor) : new(false, "No floor here."),
            _ => new CommandResult(true, "Click to inspect this bay.")
        };
    }
    public void ClickAt(int x, int floor)
    {
        if (ActiveTool == "demolish")
        {
            DemolishAt(x, floor);
            return;
        }
        _search.ReleaseFocus();
        if (ActiveTool is "select" or "inspect-room" && World.SkyAt(x, floor) is { } sky)
        {
            SelectSky(sky.Id);
            return;
        }
        if (ActiveTool == "piece") { PlaceDecorPiece(x, floor); return; }
        if (!Managing && ActiveTool is "select" or "pick-piece" && PickDecorPiece(x, floor)) return;
        SelectedPieceId = null;
        if (ActiveTool == "floor") { CommitFloor(floor, x, x == int.MaxValue ? x : x + 1); return; }
        if (IsLobbyTool) { CommitLobby(floor, x, x == int.MaxValue ? x : x + 1, LobbyHeight); return; }
        if (_draftWorld != null && ActiveTool == "room") { StageBlueprint(new("room", ActiveDefinition, x, floor)); return; }
        if (IsTransportTool(ActiveTool)) { CommitTransportDraft(Canvas.TransportDraftAt(x, floor)); return; }
        if (ActiveTool is "select" or "inspect-room")
        {
            ClearEntitySelection();
            var selected = RoomAt(x, floor);
            SelectedId = selected?.Id;
            if (Managing) ManageWorldRoom(SelectedId);
            else if (selected != null && DecorCatalog.IsSmallRoom(selected.DefinitionId)) FocusBuildEntry("Decor", selected.DefinitionId);
            Refresh();
            if (SelectedId == null) SetStatus(World.HasFloor(floor, x) ? $"Floor {FloorName(floor)} · bay {x + 1} · {ConstructionWorld.BayCount(World.FloorMask(floor))} of {World.SiteWidth} bays built. Choose a room to build here." : $"Unbuilt space. Choose Floor or press {BoundKey("floor")} to extend your tower.");
            return;
        }
        var valid = PreviewAt(x, floor);
        if (!valid.Success) { SetStatus("CANNOT BUILD: " + valid.Message); return; }
        if (ActiveTool == "room" && UtilityCatalog.IsRoom(ActiveDefinition)) { PlaceUtility(x, floor); return; }
        var result = ActiveTool switch
        {
            "room" => EditSession().BuildRoom(ActiveDefinition, x, floor),
            "remove-floor" => EditSession().DemolishFloor(floor),
            _ => valid
        };
        if (result.Success && ActiveTool == "room") { ClearEntitySelection(); SelectedId = result.EntityId; }
        Refresh();
        if (result.Success) PlayCue(660);
        SetStatus((result.Success ? "DONE: " : "NOT CHANGED: ") + result.Message);
    }
    private void DemolishSelection()
    {
        if (SelectedBankId is int bankId && Session.Transport.Banks.FirstOrDefault(b => b.Definition.Id == bankId) is { } bank)
            RequestTransportDemolition(QuoteBank(bank));
        else if (SelectedConnection is { } c && ConnectionAt(c.X, c.Floor) is { } flight && flight.LowerFloor == c.Floor)
            RequestTransportDemolition(QuoteFlight(flight));
        else if (SelectedId is { } id) RequestDemolition(id);
    }
    public void SetStatus(string value)
    {
        _status.Text = value;
        _statusPanel.Visible = true;
        _statusSeconds = 4;
    }
    public static string FloorName(int floor) => floor == 0 ? "G" : floor < 0 ? "B" + -floor : floor.ToString("00");
    private void Refresh()
    {
        RefreshPlacementHud();
        RefreshCatalogueUnlocks();
        RefreshDecorTools();
        _leisureUndo.Visible = SimulationPaused && !IsPlanning && CanUndoRoom && _removedRoom is { Venue: true };
        if (_leisureUndo.Visible) _leisureUndo.Text = "Undo room " + _removedRoom!.Value.Change;
        RefreshCivicGuide();
        _funds.Text = ExactMoney(World.CashMinor);
        RefreshOperationsHud();
        RefreshUtilityMap();
        var room = World.Rooms.FirstOrDefault(r => r.Id == SelectedId);
        _demolishSelection.Text = SelectedBankId.HasValue ? "Remove bank" : "Demolish room";
        _demolishSelection.Disabled = room == null && !SelectedBankId.HasValue;
        _manageSelection.Disabled = room == null;
        _manageSelection.Text = "Manage selected facility";
        var inspectingEntity = RefreshEntityInspector();
        if (!inspectingEntity && room != null) _inspector.Text = RoomInspectorText(room);
        else if (!inspectingEntity)
        {
            SelectedId = null;
            _inspector.Text = "Click a room, passenger or elevator to see its activity and controls.";
        }
        RefreshPropertyPanel(inspectingEntity || room != null);
        RefreshUtilityWarning(room);
        RefreshSkyInspector();
        RefreshPeopleBrowser();
        RefreshFinances();
        RefreshReports();
        RefreshManagementLoop();
        Canvas.QueueRedraw();
    }
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false } sizing && HandleInterfaceKey(sizing))
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        if (BlocksWorldInput) return;
        if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: >= Key.F1 and <= Key.F12 } bankKey &&
            DistrictInput.Match(bankKey, false) is "elevators" or "lift_management" or "tower_activity")
        {
            GetViewport().SetInputAsHandled();
            if (DistrictInput.Match(bankKey, false) == "tower_activity") OpenTowerActivity();
            else if (DistrictInput.Match(bankKey, false) == "lift_management") OpenLiftManagement();
            else OpenLiftPicker();
            return;
        }
        if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: >= Key.F1 and <= Key.F12 } shortcut &&
            DistrictInput.Match(shortcut, false) == "prestige")
        {
            GetViewport().SetInputAsHandled();
            OpenPrestige();
            return;
        }
        if (@event is InputEventKey { Pressed: true, Echo: false } key && (key.CtrlPressed || key.MetaPressed ||
            key.Keycode is >= Key.F1 and <= Key.F12) && GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit
            && RunSaveShortcut(DistrictInput.Match(key, false)))
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        if (@event is not InputEventKey { Pressed: true, Keycode: Key.Escape }) return;
        if (_roomFinder.HasFocus())
        {
            _roomFinder.Clear();
            _roomFinder.ReleaseFocus();
            _finderPanel.Hide();
        }
        else if (_search.HasFocus())
        {
            _search.Clear();
            _search.ReleaseFocus();
            RefreshRoomList();
        }
        else if (AnalyticsOpen) CloseAnalytics();
        else if (Managing) BackFromManage();
        else return;
        GetViewport().SetInputAsHandled();
    }
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (BlocksWorldInput || @event is not InputEventKey { Pressed: true, Echo: false } key
            || GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit) return;
        if (RunGameplayKey(key)) GetViewport().SetInputAsHandled();
    }

    private async void RunSmoke()
    {
        try
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (OS.GetCmdlineUserArgs().Contains("--local-rooms-smoke"))
            {
                await VerifyLocalRooms();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--activity-smoke"))
            {
                await RunTowerActivitySmoke();
                GD.Print("TOWER_ACTIVITY_PASS: live refresh, physical shafts, scaled controls, F10 handoff and empty tower.");
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--elevator-cars-smoke"))
            {
                await VerifyElevatorCars();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--lift-management-smoke"))
            {
                await RunLiftManagementSmoke();
                GD.Print(OS.GetCmdlineUserArgs().Contains("--multi-shaft-only")
                    ? "MULTI_SHAFT_SMOKE_PASS: selection, conflict, rollback, retry and scaled keyboard and pointer access."
                    : "LIFT_MANAGEMENT_SMOKE_PASS: bank selection, car controls, service plans, daily stop and standby schedules, copy settings and operating hours, shaft matching and templates, multi-shaft selection and rollback, keyboard and pause.");
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--high-lifts-smoke"))
            {
                await VerifyHighLifts();
                GD.Print("HIGH_LIFTS_SMOKE_PASS: picker, keyboard, pricing, world input, room overlap, lobby crossings and save replay.");
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--transit-smoke"))
            {
                await VerifyTransportDemolition();
                await VerifyElevatorMaintenance();
                GD.Print("TRANSIT_SMOKE_PASS: transport demolition and elevator service.");
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--menu-icons-smoke"))
            {
                VerifyMenuIcons();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--interface-smoke"))
            {
                await VerifyInterface();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--prestige-smoke"))
            {
                await VerifyPrestige();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--utility-smoke") || OS.GetCmdlineUserArgs().Contains("--utility-capture"))
            {
                await UtilitySmoke();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--shop-motion-capture"))
            {
                if (DisplayServer.GetName() == "headless") throw new InvalidOperationException("Shop capture requires a graphics renderer.");
                await CaptureShoppingPreview();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--room-motion-capture") && DisplayServer.GetName() != "headless")
            {
                await CaptureRoomMotion();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--rooms-smoke"))
            {
                await VerifyRoomPresentations();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--scenery-performance"))
            {
                await MeasureSceneryPerformance();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--scenery-smoke"))
            {
                await VerifyScenery();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--manage-smoke"))
            {
                await VerifyManage();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--analytics-smoke"))
            {
                await VerifyAnalytics();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--inhabited-smoke"))
            {
                await VerifyInhabited();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--placement-smoke"))
            {
                await VerifyTransportPlacement();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--wide-site-smoke"))
            {
                await VerifyWideSite();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--shop-gallery"))
            {
                await CaptureShopGallery();
                GD.Print("SHOP_GALLERY_PASS");
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--decor-smoke"))
            {
                await VerifyDecor();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--subway-smoke"))
            {
                await SubwaySmoke();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--sky-smoke"))
            {
                await SkySmoke();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--passage-smoke"))
            {
                await PassageSmoke();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--company-smoke"))
            {
                await CompanySmoke();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--offices-smoke"))
            {
                await OfficesSmoke();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--services-smoke"))
            {
                await ServicesSmoke();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--leisure-smoke"))
            {
                await LeisureSmoke();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--dining-smoke"))
            {
                await VerifyDining();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--hotel-smoke"))
            {
                await VerifyHotel();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--residential-smoke"))
            {
                await VerifyResidential();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--shops-smoke"))
            {
                await VerifyShops();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--demolition-smoke"))
            {
                await VerifyDemolition();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--lobby-smoke"))
            {
                await VerifyLobbyDragging();
                GetTree().Quit(); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--floor-smoke"))
            {
                await VerifyFloorDragging();
                GetTree().Quit(); return;
            }
            await VerifyDashboard();
            VerifyCivicCenterControls();
            await VerifyShops();
            StartSite(false);
            VerifyBlueprintCommands();
            await VerifyFloorDragging();
            await VerifyLobbyDragging();
            await VerifyDemolition();
            await VerifyWideSite();
            await VerifyInhabited();
            StartSite(false);
            if (!Session.BuildLobby(0, 0, 6, 1).Success) throw new Exception("Street entrance construction failed.");
            var initial = World.CashMinor;
            SetTool("floor");
            CommitFloor(1, 0, World.SiteWidth);
            if (!World.Covers(1, 0, World.SiteWidth) || World.CashMinor != initial - World.FloorCostMinor) throw new Exception("Slab command/UI integration failed.");
            SetTool("room", "office");
            var buildPoint = Canvas.GetGlobalRect().Position + Canvas.CellCenter(0, 1);
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = buildPoint }, true);
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = buildPoint }, true);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (World.Rooms.Count != 2) throw new Exception("Canvas input did not construct room.");
            var after = World.CashMinor;
            ClickAt(0, 1);
            if (World.Rooms.Count != 2 || World.CashMinor != after) throw new Exception("Invalid placement changed session.");
            // A real viewport pointer event over the library must never reach construction input.
            ShowRoomsPalette();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            _search.GrabFocus();
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = _toolButtons["floor"].GetGlobalRect().GetCenter() }, true);
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = _toolButtons["floor"].GetGlobalRect().GetCenter() }, true);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (World.Rooms.Count != 2 || World.CashMinor != after) throw new Exception("UI click leaked into tower.");
            if (_search.HasFocus()) throw new Exception("Choosing a construction tool left keyboard focus in search.");
            SetTool("select"); ClickAt(0, 1);
            if (SelectedId == null || _demolishSelection.Disabled) throw new Exception("Room inspection failed.");
            _demolishSelection.EmitSignal(BaseButton.SignalName.Pressed);
            if (World.Rooms.Count != 1 || !Session.HasGroundLobby) throw new Exception("Inspector salvage did not run.");
            Canvas.ChangeZoom(1.25f); Canvas.Pan(new Vector2(20, 20)); Canvas.ResetView();
            StartSite(true);
            Session.Advance(600);
            if (Session.Population == 0 || Session.CompletedTrips == 0) throw new Exception("Operating example did not produce completed physical journeys.");
            var savedState = Session.Serialize();
            var savePath = System.IO.Path.Combine(_saveDirectory, "district.json");
            if (!SaveTo(savePath)) throw new Exception("In-game save failed.");
            Session.Advance(300);
            LoadFrom(savePath);
            if (Session.Serialize() != savedState) throw new Exception("In-game load changed authoritative state.");
            _transportPanel.OpenFor(Session);
            if (!_transportPanel.Visible || !BlocksWorldInput) throw new Exception("Transport dialog did not block world input.");
            _transportPanel.Hide();
            OpenReports(); _reportsDialog.Hide();
            VerifyInterfaceTextScaling();
            await VerifyOfficeCommuteInspection();
            await VerifyFinanceInspection();
            await VerifyManagementLoopInspection();
            await VerifyOwnershipInspection();
            await VerifyRetailInspection();
            await VerifyTransferInspection();
            await VerifyTransportAccessInspection();
            await VerifyTransportPlacement();
            GD.Print("CONSTRUCTION_SMOKE_PASS: scene, catalogue, viewport input, atomic construction, selection, salvage, UI isolation, camera, office journeys, save/load, transport controls, reports, text scaling, commute scenario, person/car selection, rider inspection, paused inspection invariance, finance overview, transactions, scheduled bills, midnight save continuity, twenty-floor management, service tasks, demand, satisfaction, progression, live contracts, ownership transactions and repurchase controls, catalogue categories and site filters.");
            GetTree().Quit();
        }
        catch (Exception ex) { GD.PushError("CONSTRUCTION_SMOKE_FAIL: " + ex); GetTree().Quit(1); }
    }
}
