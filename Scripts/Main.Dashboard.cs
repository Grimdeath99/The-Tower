using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using System.Globalization;

namespace VerticalDistrict.Game;

public partial class Main
{
    private Button _tutorialEntry = null!, _alerts = null!, _pauseMenuButton = null!;
    private Label _populationValue = null!, _satisfactionValue = null!, _operatingValue = null!, _calendar = null!;
    private TextureRect _weather = null!;
    private readonly TextureRect[] _stars = new TextureRect[5];
    private readonly Dictionary<int, Button> _speedControls = new();
    private readonly Dictionary<string, Button> _views = new();
    private OptionButton _speedPicker = null!;
    private HBoxContainer _topBar = null!, _bottomBar = null!;
    private Button _brandBadge = null!;
    private TextureRect _moneyIcon = null!;
    private VBoxContainer _speedDetails = null!;

    private LineEdit _roomFinder = null!;
    private VBoxContainer _matches = null!;
    private Control _finderPanel = null!, _statusPanel = null!, _toolPanel = null!;
    private double _statusSeconds;
    private static Font? _headingFont;
    internal static Font HeadingFont => _headingFont ??= new FontVariation
    {
        BaseFont = ThemeDB.FallbackFont,
        VariationEmbolden = 0.6f
    };
    private readonly Dictionary<string, Texture2D> _propertyPhotos = new();

    private Texture2D PropertyPhoto(string id)
    {
        // The souvenir display uses the current location. The cutaway already
        // caches it by location, unlike the generic facility atlas below.
        var definition = Catalog.Get(id);
        if (UtilityCatalog.IsRoom(id)) return TowerCanvas.UtilityThumbnail(id);
        if (id == "subway") return SubwayArt.Preview(Session.LocationId);
        if (definition.Local != null || id == "office" || IsHousing(definition) || definition.Operations.Model == "Shop")
            return Canvas.RoomPreview(definition);
        if (_propertyPhotos.TryGetValue(id, out var existing)) return existing;
        if (definition.Office != null) return _propertyPhotos[id] = OfficeArt.Preview(definition, 0, "busy");
        if (definition.Service != null) return _propertyPhotos[id] = ServiceArt.Preview(definition);
        if (definition.Leisure != null) return _propertyPhotos[id] = LeisureArt.Preview(definition);
        var atlas = GD.Load<Texture2D>("res://Assets/Cutaway/interiors.png");
        int tile = TowerCanvas.InteriorCell(id);
        if (tile < 0) return _propertyPhotos[id] = Canvas.RoomPreview(Catalog.Get(id));
        var size = atlas.GetSize() / 4;
        var region = new Rect2(new Vector2(tile%4, tile/4) * size, size).Grow(-4);
        return _propertyPhotos[id] = new AtlasTexture { Atlas = atlas, Region = region, FilterClip = true };
    }

    private static VBoxContainer Column(int gap = 6)
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", gap);
        return box;
    }

    private static Label Heading(string caption, int size)
    {
        var label = Text(caption, size, Ink);
        label.AddThemeFontOverride("font", HeadingFont);
        return label;
    }

    private static Control Space() => new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill };

    private static PanelContainer Surface(Control child, string color, float sides, float vertical)
    {
        var panel = new PanelContainer();
        var box = Box(color, "35516f", 1);
        box.ContentMarginLeft = box.ContentMarginRight = sides;
        box.ContentMarginTop = box.ContentMarginBottom = vertical;
        panel.AddThemeStyleboxOverride("panel", box);
        panel.AddChild(child);
        return panel;
    }

    private static TextureRect Glyph(string name, int size, string color) => new()
    {
        Texture = HudIcon(name, size, color), CustomMinimumSize = new Vector2(size, size),
        TextureFilter = TextureFilterEnum.Linear,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore,
        SizeFlagsVertical = SizeFlags.ShrinkCenter
    };

    private static HBoxContainer Row(int gap = 6)
    {
        var box = new HBoxContainer();
        box.AddThemeConstantOverride("separation", gap);
        return box;
    }

    private static void Separator(HBoxContainer row, int height = 32)
    {
        row.AddChild(new ColorRect { CustomMinimumSize = new Vector2(1,height),
            SizeFlagsVertical = SizeFlags.ShrinkCenter, Color = new("3b5875") });
    }

    private Button IconAction(string icon, Action action, string hint, int size = 25, string color = "d4e5ff")
    {
        var b = Button("", action, hint);
        b.Icon = HudIcon(icon, size, color);
        b.IconAlignment = HorizontalAlignment.Center;
        b.CustomMinimumSize = new Vector2(46,45);
        b.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return b;
    }

    private Control BuildMasthead()
    {
        var row = _topBar = Row(10);
        _brandBadge = IconAction("district", () => OpenPrestige(), "Rankings", 40, "86c6ff");
        _brandBadge.Flat = true;
        _brandBadge.AddThemeStyleboxOverride("normal", new StyleBoxEmpty());
        row.AddChild(_brandBadge);
        var brand = Column(0);
        brand.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        brand.AddChild(Heading("Vertical District", 22));
        _summary = Text("",14,Accent);
        _summary.MouseFilter = MouseFilterEnum.Stop;
        _summary.MouseDefaultCursorShape = CursorShape.PointingHand;
        _summary.GuiInput += input =>
        {
            if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) OpenPrestige();
        };
        brand.AddChild(_summary);
        row.AddChild(brand);
        void Divide() { row.AddChild(Space()); Separator(row); row.AddChild(Space()); }
        Divide();
        _weather = Glyph("sun", 34, "ffc45e");
        row.AddChild(_weather);
        VBoxContainer Numbers()
        {
            var numbers = Column(0);
            numbers.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(numbers);
            return numbers;
        }
        var time = Numbers();
        _calendar = Text("",15);
        _clockLabel = Text("",16);
        time.AddChild(_calendar);
        time.AddChild(_clockLabel);
        Divide();
        _moneyIcon = Glyph("cash", 34, "7cefa7");
        _moneyIcon.Name = "MoneyIcon";
        row.AddChild(_moneyIcon);
        var finance = _hudFinance = Numbers();
        _funds = Heading("",25);
        _operatingValue = Text("",15,new Color("78e6a3"));
        finance.AddChild(_funds);
        finance.AddChild(_operatingValue);
        Divide();
        var populationIcon = Glyph("population", 36, "a6cff7");
        populationIcon.Name = "PopulationIcon";
        row.AddChild(populationIcon);
        var people = _hudPeople = Numbers();
        people.AddChild(Text("INSIDE / REGISTERED",14));
        _populationValue = Heading("",25);
        _populationValue.MouseFilter = MouseFilterEnum.Pass;
        DistrictHints.Set(_populationValue, "Inside counts people here now, including visitors and dispatched staff. Registered counts residents and office workers, including those away.");
        people.AddChild(_populationValue);
        Divide();
        row.AddChild(Glyph("smile",36,"72d9ed"));
        var rating = _hudRating = Numbers();
        rating.AddChild(Text("TOWER RATING",14));
        var stars = Row(3);
        _satisfactionValue = Heading("",25);
        _satisfactionValue.CustomMinimumSize = new(45,0);
        stars.AddChild(_satisfactionValue);
        for (int i=0; i<_stars.Length; i++)
        {
            _stars[i] = Glyph("rating-star",20,"ffc35f");
            stars.AddChild(_stars[i]);
        }
        rating.AddChild(stars);
        Divide();
        foreach (var child in row.GetChildren().OfType<Control>())
            if (child != _moneyIcon && child != time && child != finance) _hudSecondary.Add(child);
        _hudStats = Button("Stats", OpenHudStats, "District details · population, tower rating and operating result");
        _hudStats.Name = "DistrictDetails";
        _hudStats.FocusMode = FocusModeEnum.All;
        _hudStats.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _hudStats.Visible = false;
        row.AddChild(_hudStats);
        row.AddChild(_prestigeHud = RankingsButton());
        _alerts = Button("ALERTS", OpenAlerts);
        DistrictHints.Set(_alerts, "All active alerts across the tower · open Analytics to investigate.");
        _alerts.TextureFilter = TextureFilterEnum.Linear;
        _alerts.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _alerts.CustomMinimumSize = new Vector2(158,39);
        _alerts.AddThemeStyleboxOverride("normal", Box("2a2029","834849",2));
        _alerts.AddThemeColorOverride("font_color",new Color("ffac98"));
        _alerts.AddThemeConstantOverride("h_separation",12);
        _alerts.FocusMode = _prestigeHud.FocusMode = FocusModeEnum.All;
        row.AddChild(_alerts);
        Separator(row);
        _pauseMenuButton = IconAction("pause-menu", OpenPauseMenu, "Pause menu", 30, "c3d9f5");
        _pauseMenuButton.TextureFilter = TextureFilterEnum.Linear;
        _pauseMenuButton.AccessibilityName = "Pause menu";
        _pauseMenuButton.Name = "PauseMenuButton";
        _pauseMenuButton.Flat = true;
        _pauseMenuButton.FocusMode = FocusModeEnum.All;
        row.AddChild(_pauseMenuButton);
        var shell = Surface(row,"0c192b",15,6);
        shell.CustomMinimumSize = new Vector2(0,66);
        return shell;
    }

    private void OpenAlerts()
    {
        OpenAnalytics(true);
    }

    private Control BuildOperationsBar(VBoxContainer floating)
    {
        var bar = _bottomBar = Row(13);
        var speeds = Row(2);
        foreach (var (speed, icon) in new[] { (0,"pause"), (1,"play"), (2,"fast"), (4,"fastest") })
        {
            var b = IconAction(icon, () => SwitchSpeed(speed), speed == 0 ? "Pause" : speed + "× speed", 23);
            b.ToggleMode = true;
            b.AddThemeStyleboxOverride("normal", new StyleBoxEmpty());
            b.CustomMinimumSize = new Vector2(48,46);
            speeds.AddChild(b);
            b.FocusMode = FocusModeEnum.All;
            _speedControls.Add(speed,b);
        }
        Separator(speeds,36);
        var picker = _speedDetails = Column(0);
        picker.CustomMinimumSize = new(124,0);
        picker.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        picker.AddChild(Text(" Game Speed",13,Muted));
        _speedPicker = new OptionButton { Flat = true, FocusMode = FocusModeEnum.None };
        foreach (var name in new[] {"Paused","Normal","Fast","Fastest"}) _speedPicker.AddItem(name);
        _speedPicker.AddThemeStyleboxOverride("normal",new StyleBoxEmpty());
        _speedPicker.ItemSelected += index => SwitchSpeed(index == 3 ? 4 : (int)index);
        picker.AddChild(_speedPicker);
        speeds.AddChild(picker);
        bar.AddChild(Surface(speeds,"0e1e30",3,2));
        bar.AddChild(Space());
        _hudViewPicker = new OptionButton { Name = "CompactViews", AccessibilityName = "Tower view",
            FitToLongestItem = false, ClipText = true, FocusMode = FocusModeEnum.All,
            CustomMinimumSize = new Vector2(156, 46), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        var modes = Row(2);
        modes.AddChild(Text(" View ",15));
        foreach (var (label, mode, icon) in new[] {
            ("All","None","layers"), ("Transport","Access","bus"), ("Tenants","Tenants","people"),
            ("Utilities","Utilities","bolt"), ("Satisfaction","Satisfaction","smile"), ("Traffic","Traffic","traffic") })
        {
            var button = Button(label, () => SelectView(mode));
            button.ToggleMode = true;
            button.FocusMode = FocusModeEnum.All;
            button.Icon = HudIcon(icon,21);
            button.AddThemeConstantOverride("h_separation",6);
            button.AddThemeFontSizeOverride("font_size",14);
            button.AddThemeStyleboxOverride("normal", Box("0d1b2b","122338",1));
            _views.Add(mode, button);
            _hudViewPicker.AddItem(label == "All" ? "All views" : label);
            modes.AddChild(button);
        }
        bar.AddChild(_hudViews = Surface(modes,"0d1b2b",5,4));
        _hudViewPicker.ItemSelected += index => SelectView(_views.Keys.ElementAt((int)index));
        _hudViewPicker.Visible = false;
        bar.AddChild(_hudViewPicker);
        bar.AddChild(Space());
        if (DistrictDisplay.Available) bar.AddChild(_hudFullscreen = IconAction("expand", ToggleFullscreen, "Preview fullscreen  ·  F11"));
        BuildBlueprintControls(bar, floating);
        bar.AddChild(IconAction("chart", ToggleAnalytics, "Analytics · tower performance and active alerts",25,"7bc6ff"));
        _hudInspector = IconAction("cube", ToggleHudInspector, "Room inspector · show or hide selection", 24, "8bd7ff");
        _hudInspector.Name = "ToggleInspector";
        _hudInspector.AccessibilityName = "Room inspector";
        _hudInspector.ToggleMode = true;
        _hudInspector.FocusMode = FocusModeEnum.All;
        _hudInspector.Visible = false;
        bar.AddChild(_hudInspector);
        _roomFinder = new LineEdit { Name = "FindRoom", PlaceholderText = "Search rooms, tenants…",
            CustomMinimumSize = new Vector2(242,48), SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsStretchRatio = 3, SizeFlagsVertical = SizeFlags.ShrinkCenter, ClearButtonEnabled = true,
            TextureFilter = TextureFilterEnum.Linear, RightIcon = HudIcon("search",23) };
        _roomFinder.TextChanged += UpdateSearch;
        _roomFinder.TextSubmitted += _ => ActivateFirstMatch();
        _roomFinder.FocusEntered += () => UpdateSearch(_roomFinder.Text);
        _roomFinder.FocusExited += () => Callable.From(() => { if (!_roomFinder.HasFocus()) _finderPanel.Hide(); }).CallDeferred();
        bar.AddChild(_roomFinder);
        _matches = Column(2);
        _matches.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _finderResults = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            FollowFocus = true, VerticalScrollMode = ScrollContainer.ScrollMode.Auto };
        _finderResults.AddChild(_matches);
        _matches.MinimumSizeChanged += FitFinderResults;
        _finderPanel = Surface(_finderResults,"101e32",7,7);
        _finderPanel.Visible = false;
        SelectView("None");
        var shell = Surface(bar,"091625",14,9);
        shell.CustomMinimumSize = new(0,76);
        return shell;
    }

    private void SwitchSpeed(int speed)
    {
        if (Session.CareerEnded) speed = 0;
        if (speed == 0 && _runner.Speed != 0) _resumeSpeed = _runner.Speed;
        _runner.SetSpeed(speed);
        RefreshOperationsHud();
    }

    private void ResetDashboard()
    {
        ResetManage();
        ResetAnalytics();
        _roomFinder.Clear();
        _finderPanel.Hide();
        _sidebarCategory = "Rooms";
        ShowSidebarHome(false);
        SelectView("None");
    }

    private void SelectView(string view)
    {
        Overlay = view;
        foreach (var (mode, b) in _views) b.SetPressedNoSignal(mode == view);
        _hudViewPicker.Select(Array.IndexOf(_views.Keys.ToArray(), view));
        if (UtilityViewBar.Visible || view == "Utilities") SyncUtilityView();
        Canvas.QueueRedraw();
    }

    private void ToggleFullscreen()
    {
        if (DistrictDisplay.Available) OpenSettings(Managing ? SettingsOrigin.Manage : SettingsOrigin.Pause, true);
    }

    private void UpdateSearch(string query)
    {
        Clear(_matches);
        query = query.Trim();
        _finderPanel.Visible = query.Length > 0;
        if (query.Length == 0) return;
        // A company called "Office" must win over the generic facility
        // match, even in a tower with more results than the quick list shows.
        var rooms = World.Rooms.OrderByDescending(r => Session.OfficeCompany(r.Id)
                .Equals(query, StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(r => r.Floor).ThenBy(r => r.X);
        foreach (var room in rooms)
        {
            var tenant = IsOffice(Catalog.Get(room.DefinitionId))
                ? Session.OfficeCompany(room.Id) is { Length: > 0 } employer ? employer : "Vacant"
                : TenantDisplayName(room.Id);
            var name = ServiceCatalog.Find(room.DefinitionId)?.Name ?? Catalog.Get(room.DefinitionId).Name;
            var aliases = room.DefinitionId == "studio" ? "Studio Apartment" : room.DefinitionId;
            if (Catalog.Get(room.DefinitionId).Local is { } local)
            {
                aliases += " " + LocalTerms(local);
                name += " · " + local.Origin;
            }
            if (room.DefinitionId == "shop") aliases += " Corner Store Corner Shop";
            if (room.DefinitionId == "subway") aliases += " " + SubwayTerms;
            if (UtilityCatalog.Find(room.DefinitionId) is { } utility) aliases += " " + UtilityTerms(utility);
            if (OfficeCatalog.Find(room.DefinitionId) is { } studio)
                aliases += " " + OfficeTerms(Catalog.Get(room.DefinitionId)) + " " +
                    string.Join(' ', Enumerable.Range(room.Floor, studio.Height).Select(FloorName));
            if (Catalog.Get(room.DefinitionId).Service is { } service) aliases += " " + ServiceTerms(service);
            if (Catalog.Get(room.DefinitionId).Leisure is { } venue) aliases += " " + LeisureTerms(venue);
            if (!SearchTerms($"{name} {aliases} {tenant} {FloorName(room.Floor)}")
                .Contains(SearchTerms(query), StringComparison.OrdinalIgnoreCase)) continue;
            var caption = tenant.Length == 0 ? name : tenant + "  ·  " + name;
            var address = OfficeCatalog.Find(room.DefinitionId) is { } office ? OfficeSpan(room.Floor, office.Height) : FloorName(room.Floor);
            var match = Button($"{address}   {caption}", () => LocateRoom(room.Id));
            match.Alignment = HorizontalAlignment.Left;
            match.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            DistrictHints.Set(match, match.Text);
            match.ActionMode = BaseButton.ActionModeEnum.Press;
            _matches.AddChild(match);
            if (_matches.GetChildCount() == 8) break;
        }
        if (_matches.GetChildCount() == 0) _matches.AddChild(Text("No matching rooms",15,Muted));
    }

    private void ActivateFirstMatch()
    {
        if (_matches.GetChildren().OfType<Button>().FirstOrDefault() is { } first)
            first.EmitSignal(BaseButton.SignalName.Pressed);
    }

    private void LocateRoom(long id)
    {
        var room = World.Rooms.FirstOrDefault(r => r.Id == id);
        if (room == null) return;
        _roomFinder.Clear();
        _roomFinder.ReleaseFocus();
        _finderPanel.Hide();
        ClearEntitySelection();
        SelectedId = id;
        SetTool("select");
        if (Managing) { ManageWorldRoom(id); LocateManagedRoom(id); }
        else if (OfficeCatalog.IsRoom(room.DefinitionId)) Canvas.FrameOffice(room);
        else
        {
            if (DecorCatalog.IsSmallRoom(room.DefinitionId)) FocusBuildEntry("Decor", room.DefinitionId);
            Canvas.Pan(Canvas.Size * .5f - Canvas.CellCenter(room.X + World.RoomWidth(room) / 2,room.Floor));
        }
        Refresh();
    }

    private async Task VerifyDashboard()
    {
        async Task Layout()
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Click(Control target)
        {
            var point = target.GetGlobalRect().GetCenter();
            foreach (var down in new[] { true, false })
                GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = point }, true);
            await Layout();
        }
        await Layout();
        var saved = Session.Serialize();
        var openingOffice = SelectedId;
        string company = TenantDisplayName(openingOffice ?? -1);
        if (World.Floors.Count != 15 || company.Length == 0 || _propertyTenant.Text != company || _propertyView == null
            || !ResourceLoader.Exists("res://Assets/Cutaway/skyline.png") || !ResourceLoader.Exists("res://Assets/Cutaway/interiors.png"))
            throw new InvalidOperationException("The pixel-art Tokyo opening is incomplete.");
        await Click(_propertyTabs[2]);
        if (!_propertyLedger.IsVisibleInTree()) throw new InvalidOperationException("Room ledger is inaccessible.");
        await Click(_sidebarManageTab);
        if (!_sidebarManage.IsVisibleInTree()) throw new InvalidOperationException("Manage tab failed.");
        await Click(_sidebarBuildTab);
        await ClickPlacementControl(_sidebarChoices[DiningCategory].Row);
        if (!_roomList.IsVisibleInTree() || _roomList.GetChildCount() != Catalog.Definitions.Count(d => d.Dining != null && AvailableAtLocation(d)))
            throw new InvalidOperationException("Dining tools unavailable.");
        await ClickPlacementControl(_categoryBack);
        await ClickPlacementControl(_sidebarChoices["Leisure"].Row);
        if (!_roomList.IsVisibleInTree() || _roomList.GetChildCount() != LeisureCatalog.Venues.Count + 2 + ThemedRooms.Count(r => r.Role == "Leisure") || !_roomList.HasNode("cinema") || !_roomList.HasNode("event-hall"))
            throw new InvalidOperationException("Leisure tools unavailable.");
        await Click(_views["Satisfaction"]);
        if (Overlay != "Satisfaction") throw new InvalidOperationException("Satisfaction overlay failed.");
        await Click(_roomFinder);
        _roomFinder.Text = "Parking";
        _roomFinder.EmitSignal(LineEdit.SignalName.TextChanged, _roomFinder.Text);
        await Layout();
        if (!_finderPanel.IsVisibleInTree() || _matches.GetChildCount() == 0) throw new InvalidOperationException("Search dropdown unavailable.");
        await Click(_matches.GetChild<Button>(0));
        if (_finderPanel.Visible || _roomFinder.HasFocus() || World.Rooms.FirstOrDefault(r => r.Id == SelectedId)?.DefinitionId != "parking")
            throw new InvalidOperationException("Clicking a search result did not select a garage.");
        await Click(_roomFinder);
        _roomFinder.Text = company.ToLowerInvariant();
        _roomFinder.EmitSignal(LineEdit.SignalName.TextChanged, _roomFinder.Text);
        _roomFinder.EmitSignal(LineEdit.SignalName.TextSubmitted, _roomFinder.Text);
        await Layout();
        if (SelectedId != openingOffice || TenantDisplayName(SelectedId ?? -1) != company || _propertyTab != 0 ||
            _propertyView.Room.Id != openingOffice || _propertyView.Room.DefinitionId != "office" ||
            _propertyView != Session.PresentationFor(openingOffice!.Value))
            throw new InvalidOperationException("Searching by tenant did not open the correct office.");
        if (saved != Session.Serialize()) throw new InvalidOperationException("Inspecting the paused tower changed the simulation.");
        SelectedId = openingOffice;
        ResetDashboard();
        Canvas.ResetView();
        Refresh();
        GD.Print("DASHBOARD_PASS: Tokyo art, sidebar, category, inspector tabs, overlay, room click and tenant search with paused-state invariance.");
    }

    private static DateTime CalendarDate(long day) => new DateTime(2025,4,14).AddDays((day-1) % 146097);
    private static string DistrictDate(long day) => CalendarDate(day).ToString("MMM d",CultureInfo.InvariantCulture) + $" · Y{(day-1)/365+1}";

    private void RefreshOperationsHud()
    {
        RefreshPrestigeHud();
        var date = CalendarDate(Session.Day);
        _calendar.Text = $"YEAR {(Session.Day-1)/365+1}   " + date.ToString("MMM dd", CultureInfo.InvariantCulture).ToUpperInvariant();
        _clockLabel.Text = date.AddHours(Session.Hour).AddMinutes(Session.Minute).ToString("ddd hh:mm tt", CultureInfo.InvariantCulture).ToUpperInvariant();
        _weather.Texture = Session.Hour is >= 6 and < 19 ? HudIcon("sun",34,"ffc45e") : HudIcon("moon",34,"c4ceff");
        _operatingValue.Text = Session.Billing.LastSettledDay == Session.Day-1
            ? (Session.TodayProfitMinor >= 0 ? "+" : "") + FinanceMoney(Session.TodayProfitMinor) + " operating today"
            : "Awaiting settlement";
        _operatingValue.AddThemeColorOverride("font_color", Session.TodayProfitMinor < 0 ? new Color("ffa289") : new Color("78e6a3"));
        _populationValue.Text = $"{Session.PhysicalPopulation:N0} / {Session.RegisteredPopulation:N0}";
        var score = Session.Satisfaction / 20d;
        _satisfactionValue.Text = score.ToString("0.0", CultureInfo.InvariantCulture);
        for (int i=0; i<_stars.Length; i++)
            _stars[i].Texture = HudIcon("rating-star",20, score >= i+.5 ? "ffc35f" : "48596e");
        var alertCount = AnalyticsOpen && _report != null && _scope.Floor == null && _scope.Model == null
            ? _report.Conditions.Alerts.Length : Session.AnalyticsAlerts.Count;
        _alerts.Icon = HudIcon(alertCount > 0 ? "bell-active" : "bell", 24, "ffa293");
        _alerts.Text = alertCount == 1 ? "1 ALERT" : alertCount + " ALERTS";
        UpdateHudFigures(date, alertCount);
        var speed = _draftWorld == null && !PrestigeOpen && !Session.CareerEnded ? _runner.Speed : 0;
        _speedPicker.Select(speed == 4 ? 3 : speed);
        DistrictHints.Set(_speedPicker, _draftWorld != null ? "Planning holds the clock." :
            _runner.BacklogSeconds > 60 ? $"{_runner.EffectiveSpeed:0.0}× effective · {_runner.BacklogSeconds:0}s queued" : "Choose game speed");
        foreach (var (value,b) in _speedControls) b.SetPressedNoSignal(speed == value);
    }
}
