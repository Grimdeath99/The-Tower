using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private static readonly Color PropertyInk = new("ebf2ff"), PropertyMuted = new("a6b8cf"),
        PropertyGreen = new("8bda8b");
    // Legacy artwork and industry descriptions are presentation metadata only.
    // The authoritative display name follows the company, including after a move.
    private sealed record OfficeCompany(string Name, string Industry, bool OfficeArtwork = false);
    private OfficeCompany[] _officeCompanies = [];
    private void LoadOfficeCompanies()
    {
        var file = Godot.FileAccess.GetFileAsString("res://Data/office-companies.json");
        var companies = System.Text.Json.JsonSerializer.Deserialize<OfficeCompany[]>(file);
        if (companies == null || companies.Length == 0 || companies.Any(c =>
            string.IsNullOrWhiteSpace(c.Name) || string.IsNullOrWhiteSpace(c.Industry)))
            throw new InvalidOperationException("Office companies require a name and industry.");
        _officeCompanies = companies;
    }
    private readonly Button[] _propertyTabs = new Button[4];
    private readonly List<PropertyMetric> _propertyMetrics = new();
    private sealed record PropertyMetric(Label Name, Label Value, ProgressBar Bar, Label Note, TextureRect Icon);
    private Label _propertyName = null!, _propertyAddress = null!, _propertyTenant = null!,
        _propertyIndustry = null!, _propertyAlternate = null!, _propertySignals = null!;
    private TextureRect _propertyEmblem = null!;
    private Control _propertyPhoto = null!;
    private VBoxContainer _propertySummary = null!, _propertyRoom = null!, _propertyDefault = null!;
    private GridContainer _propertyTabStrip = null!, _propertyActions = null!;
    private BoxContainer _propertyOtherActions = null!;
    private readonly List<BoxContainer> _propertyMetricRows = [];
    private Button _propertyService = null!, _propertyPrice = null!, _propertySale = null!, _propertyEvict = null!,
        _propertyPeople = null!, _propertyLedger = null!, _propertyCompany = null!;
    private Control _propertyTenantRow = null!;
    private ScrollContainer _propertyScroll = null!;
    private long? _propertyLastRoom;
    private int _propertyTab;
    private RoomPresentation? _propertyView;

    private static StyleBoxFlat PropertyStyle(string fill, string stroke, int radius, int x = 0, int y = 0)
    {
        var style = Box(fill, stroke, radius);
        style.ContentMarginLeft = style.ContentMarginRight = x;
        style.ContentMarginTop = style.ContentMarginBottom = y;
        return style;
    }

    private static Label PropertyLabel(string text, int size, Color color, bool bold = false)
    {
        var label = bold ? Heading(text, size) : Text(text, size);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    private static TextureRect PropertyIcon(string name, int size, string color = "d1e1f4") => new()
    {
        Texture = HudIcon(name, size, color), CustomMinimumSize = new Vector2(size, size),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.Nearest
    };

    private static PanelContainer PropertyFrame(Control child, string fill, string border, int radius, int x, int y)
    {
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", PropertyStyle(fill, border, radius, x, y));
        panel.AddChild(child);
        return panel;
    }

    private static void PropertyLine(VBoxContainer box)
    {
        box.AddChild(new ColorRect { Color = new("263b52"), CustomMinimumSize = new Vector2(0, 1),
            MouseFilter = MouseFilterEnum.Ignore });
    }

    private Button PropertyButton(string text, string icon, Action onPress, bool danger = false)
    {
        var b = Button(text, onPress);
        b.Icon = HudIcon(icon, 17, danger ? "f3a5ab" : "d3e2f5");
        b.CustomMinimumSize = new Vector2(0, 43);
        b.AddThemeFontSizeOverride("font_size", 14);
        b.AddThemeColorOverride("font_color", danger ? new Color("f1adb3") : PropertyInk);
        b.AddThemeStyleboxOverride("normal", PropertyStyle(danger ? "452b37" : "172d45", danger ? "784856" : "405775", 4, 8, 3));
        b.AddThemeStyleboxOverride("hover", PropertyStyle(danger ? "5d3643" : "234365", danger ? "c46a77" : "7495b8", 4, 8, 3));
        b.AddThemeConstantOverride("h_separation", 7);
        b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        b.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        b.FocusMode = FocusModeEnum.All;
        return b;
    }

    private Control BuildPropertyPanel()
    {
        var layout = Column(0);
        var header = new HBoxContainer { CustomMinimumSize = new Vector2(0, 55) };
        header.AddThemeConstantOverride("separation", 12);
        _propertyEmblem = PropertyIcon("office", 36, "e6f4ff");
        var badge = PropertyFrame(_propertyEmblem, "22557f", "377ea9", 2, 10, 4);
        badge.CustomMinimumSize = new Vector2(56, 55);
        header.AddChild(badge);
        _propertyName = PropertyLabel("Office", 32, PropertyInk, true);
        _propertyName.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _propertyName.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _propertyName.AddThemeConstantOverride("line_spacing", 0);
        header.AddChild(_propertyName);
        _propertyAddress = PropertyLabel("", 16, PropertyMuted);
        header.AddChild(_propertyAddress);
        header.AddChild(new Control { CustomMinimumSize = new Vector2(3, 0) });
        layout.AddChild(header);
        PropertyLine(layout);

        var content = Column(10);
        content.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var inset = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (var side in new[] { "left", "right", "top", "bottom" })
            inset.AddThemeConstantOverride("margin_" + side, side is "left" or "right" ? 13 : 10);
        inset.AddChild(content);
        _propertyScroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = SizeFlags.ExpandFill, FollowFocus = true };
        _propertyScroll.AddChild(inset);
        layout.AddChild(_propertyScroll);
        BuildCivicGuide(content);

        _propertyPhoto = new Control { CustomMinimumSize = new Vector2(0, 128),
            ClipContents = true, MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.Nearest };
        _propertyPhoto.Draw += () =>
        {
            if (_propertyView != null) Canvas.DrawRoomPortrait(_propertyPhoto, _propertyView);
        };
        content.AddChild(BuildPieceInspector());
        content.AddChild(_propertyPhoto);
        var identity = new HBoxContainer { CustomMinimumSize = new Vector2(0, 55) };
        _propertyTenantRow = identity;
        var nameStack = Column(0);
        nameStack.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        nameStack.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _propertyTenant = PropertyLabel("", 27, PropertyInk, true);
        _propertyIndustry = PropertyLabel("", 15, PropertyMuted);
        _propertyTenant.AutowrapMode = _propertyIndustry.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        nameStack.AddChild(_propertyTenant);
        nameStack.AddChild(_propertyIndustry);
        identity.AddChild(nameStack);
        _manageSelection = PropertyButton("Manage", "edit", ManageInspectedRoom);
        _manageSelection.AutowrapMode = TextServer.AutowrapMode.Off;
        _manageSelection.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        _manageSelection.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        identity.AddChild(_manageSelection);
        content.AddChild(identity);
        _propertyCompany = PropertyButton("Company names", "edit", () =>
        {
            if (_propertyView?.Room is { } selected) OpenCompanyNames(selected.Id);
        });
        _propertyCompany.Name = "PropertyCompanyNames";
        _propertyCompany.CustomMinimumSize = new Vector2(0, 35);
        content.AddChild(_propertyCompany);
        BuildElevatorControls(content);

        _propertyTabStrip = new GridContainer { Columns = 4 };
        _propertyTabStrip.AddThemeConstantOverride("h_separation", 1);
        _propertyTabStrip.AddThemeConstantOverride("v_separation", 1);
        string[] tabNames = ["Overview", "Tenants", "Finances", "Details"];
        for (var i = 0; i < tabNames.Length; i++)
        {
            var tab = i;
            var button = Button(tabNames[i], () => ShowPropertyTab(tab));
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            button.FocusMode = FocusModeEnum.All;
            button.CustomMinimumSize = new Vector2(0, 38);
            button.AddThemeFontSizeOverride("font_size", 14);
            _propertyTabs[i] = button;
            _propertyTabStrip.AddChild(button);
        }
        content.AddChild(_propertyTabStrip);
        StylePropertyTabs();
        _propertyRoom = Column(6);
        content.AddChild(_propertyRoom);
        _propertySummary = Column(0);
        _propertyRoom.AddChild(_propertySummary);
        foreach (var icon in new[] { "people", "dollar", "smile", "wrench", "status" })
            AddPropertyMetric(icon);
        _propertySignals = Wrap("", 14, PropertyMuted);
        _propertySummary.AddChild(_propertySignals);
        _utilityWarning = PropertyButton("", "bolt", TraceSelectedUtility);
        _utilityWarning.Name = "UtilityWarning";
        _utilityWarning.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _utilityWarning.Visible = false;
        _propertySummary.AddChild(_utilityWarning);
        BuildLeisureActions(_propertySummary);
        BuildDecorActions(_propertySummary);
        _propertyAlternate = Wrap("", 15, PropertyInk);
        _propertyRoom.AddChild(_propertyAlternate);
        _propertyLedger = PropertyButton("View transactions", "chart", () => OpenFinances(SelectedId));
        _propertyRoom.AddChild(_propertyLedger);

        _propertyOtherActions = new BoxContainer();
        _locateSelection = PropertyButton("Locate selection", "lift", LocateSelection);
        _demolishSelection = PropertyButton("Demolish room", "trash", DemolishSelection, true);
        _propertyOtherActions.AddChild(_locateSelection);
        _propertyOtherActions.AddChild(_demolishSelection);
        content.AddChild(_propertyOtherActions);

        _inspector = Wrap("", 15, PropertyInk);
        content.AddChild(_inspector);
        BuildSkyInspector(content);
        _propertyRoom.AddChild(PropertyLabel("Actions", 23, PropertyInk, true));
        var actions = _propertyActions = new GridContainer { Columns = 2 };
        actions.AddThemeConstantOverride("h_separation", 7);
        actions.AddThemeConstantOverride("v_separation", 6);
        _propertyPeople = PropertyButton("View tenants", "people", () => ShowPropertyTab(1));
        _propertyService = PropertyButton("Manage service", "upgrade", PropertyService);
        _propertyPrice = PropertyButton("Set Rent", "dollar", EditPropertyPrice);
        _propertyPrice.FocusMode = FocusModeEnum.All;
        _propertySale = PropertyButton("View sale record", "cash", () =>
        {
            if (SelectedId is long id) OpenPricing(id);
        });
        _propertySale.Name = "PropertySaleRecord";
        _propertySale.FocusMode = FocusModeEnum.All;
        _propertyEvict = PropertyButton("Evict Tenant", "trash", PropertyCloseOrEvict, true);
        foreach (var b in new[] { _propertyPeople, _propertyService, _propertyPrice, _propertySale, _propertyEvict }) actions.AddChild(b);
        _propertyRoom.AddChild(actions);

        _propertyDefault = Column(6);
        _propertyDefault.AddChild(PropertyButton("View daily reports", "chart", OpenReports));
        _tutorialEntry = PropertyButton("Play Civic Center tutorial", "office", RequestCivicCenter);
        _propertyDefault.AddChild(_tutorialEntry);
        content.AddChild(_propertyDefault);
        var panel = PropertyFrame(layout, "0b1728", "476684", 3, 1, 1);
        panel.CustomMinimumSize = new Vector2(350, 0);
        panel.Size = new Vector2(410, 720);
        return panel;
    }

    private void AddPropertyMetric(string icon)
    {
        var row = new BoxContainer { CustomMinimumSize = new Vector2(0, 48) };
        _propertyMetricRows.Add(row);
        row.AddThemeConstantOverride("separation", 9);
        var caption = Row(9);
        caption.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(caption);
        var reading = Row(9);
        row.AddChild(reading);
        var metricIcon = PropertyIcon(icon, 24);
        caption.AddChild(metricIcon);
        var name = PropertyLabel("", 15, PropertyInk);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        caption.AddChild(name);
        var value = PropertyLabel("", 19, PropertyInk, true);
        if (icon == "status") value.MouseFilter = MouseFilterEnum.Pass;
        reading.AddChild(value);
        var bar = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Vector2(92, 8),
            SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
        bar.AddThemeStyleboxOverride("background", PropertyStyle("2a3c4b", "2a3c4b", 2));
        bar.AddThemeStyleboxOverride("fill", PropertyStyle(icon == "wrench" ? "74b7e7" : "94d887",
            icon == "wrench" ? "74b7e7" : "94d887", 2));
        reading.AddChild(bar);
        var note = PropertyLabel("", 14, PropertyMuted);
        reading.AddChild(note);
        _propertyMetrics.Add(new(name, value, bar, note, metricIcon));
        _propertySummary.AddChild(row);
        PropertyLine(_propertySummary);
    }

    private void FitPropertyText()
    {
        if (_propertyActions == null) return;
        bool stack = UiTextFactor > 1.10f;
        _propertyTabStrip.Columns = stack ? 2 : 4;
        _propertyActions.Columns = stack ? 1 : 2;
        _propertyOtherActions.Vertical = stack;
        foreach (var row in _propertyMetricRows)
        {
            row.Vertical = stack;
            row.AddThemeConstantOverride("separation", stack ? 3 : 9);
        }
        foreach (var metric in _propertyMetrics)
        {
            metric.Bar.CustomMinimumSize = new(stack ? 62 : 92, 8);
            metric.Value.AutowrapMode = stack ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off;
            metric.Value.SizeFlagsHorizontal = stack ? SizeFlags.ExpandFill : SizeFlags.Fill;
        }
    }

    private void SetPropertyMetric(int index, string title, string value, int bar = -1, string note = "", Color? color = null)
    {
        var row = _propertyMetrics[index];
        row.Name.Text = title;
        row.Value.Text = value;
        row.Value.AddThemeColorOverride("font_color", color ?? PropertyInk);
        row.Bar.Visible = bar >= 0;
        row.Bar.Value = Math.Clamp(bar, 0, 100);
        row.Note.Visible = note.Length > 0;
        row.Note.Text = note;
    }

    private void ShowPropertyTab(int tab)
    {
        _propertyTab = tab;
        _propertyScroll.ScrollVertical = 0;
        StylePropertyTabs();
        Refresh();
    }

    private void StylePropertyTabs()
    {
        for (var i = 0; i < _propertyTabs.Length; i++)
        {
            bool active = i == _propertyTab;
            var style = PropertyStyle(active ? "234567" : "14253b", active ? "76bde9" : "2a3e57", 1, 3, 3);
            style.BorderWidthLeft = style.BorderWidthRight = style.BorderWidthTop = 0;
            style.BorderWidthBottom = active ? 3 : 1;
            _propertyTabs[i].AddThemeStyleboxOverride("normal", style);
            _propertyTabs[i].AddThemeColorOverride("font_color", active ? Colors.White : PropertyMuted);
        }
    }

    private void RefreshPropertyPanel(bool inspecting)
    {
        RefreshElevatorControls();
        var room = World.Rooms.FirstOrDefault(r => r.Id == SelectedId);
        RefreshPieceInspector(room);
        if (_propertyLastRoom != room?.Id)
        {
            _propertyLastRoom = room?.Id;
            _propertyTab = 0;
            _propertyScroll.ScrollVertical = 0;
            StylePropertyTabs();
        }
        _propertyRoom.Visible = _propertyPhoto.Visible = _propertyTabStrip.Visible = room != null;
        _propertyView = room != null ? Session.PresentationFor(room.Id) : null;
        if (_propertyView != null) _propertyPhoto.QueueRedraw();
        _propertyTenantRow.Visible = room != null || SelectedBankId.HasValue;
        bool workplace = room != null && IsOffice(Catalog.Get(room.DefinitionId));
        _propertyCompany.Visible = workplace;
        _propertyDefault.Visible = !inspecting;
        _tutorialEntry.Visible = !Session.IsCivicCenter;
        _inspector.Visible = room == null || _propertyTab == 3;
        _demolishSelection.Visible = (room != null && _propertyTab == 3) || SelectedConnection.HasValue || SelectedBankId.HasValue;
        _locateSelection.Visible = SelectedPersonId.HasValue || SelectedBankId.HasValue;
        _propertyOtherActions.Visible = _locateSelection.Visible || _demolishSelection.Visible;
        if (room == null)
        {
            string title = SelectedBankId.HasValue ? "Elevator bank" : SelectedPersonId.HasValue ? "Person"
                : SelectedConnection.HasValue ? "Connection" : Session.TowerName ?? (Session.IsCivicCenter ? "Civic Center" : "District overview");
            _propertyName.Text = title;
            _propertyAddress.Text = SelectedBankId is { } bank ? $"Bank {bank}" : SelectedPersonId is { } person ? $"#{person}"
                : inspecting ? "" : _locations.Get(Session.LocationId).Name;
            _propertyEmblem.Texture = HudIcon(SelectedPersonId.HasValue ? "people" : inspecting ? "lift" : "office", 36, "e6f4ff");
            _propertyIndustry.Text = "";
            _manageSelection.Visible = SelectedBankId.HasValue;
            return;
        }
        var definition = Catalog.Get(room.DefinitionId);
        var leisure = Session.LeisureFor(room.Id);
        var services = Session.ServiceFor(room.Id);
        var office = definition.Office == null ? null : Session.OfficeFor(room.Id);
        _leisureActions.Visible = leisure != null;
        _decorActions.Visible = DecorCatalog.IsSmallRoom(definition.Id);
        // A 2× portrait leaves both action rows visible at the standard HUD scale.
        _propertyPhoto.CustomMinimumSize = new Vector2(0, _decorActions.Visible ? 96 : _interfaceTextSize > 17 ? 118 : 128);
        var rule = _rules.For(room.DefinitionId)!;
        var op = Session.OperationFor(room.Id)!;
        var tenant = Session.TenantFor(room.Id);
        var deed = rule.Model == "Condo" ? Session.OwnershipFor(room.Id) : null;
        bool leaseRoom = rule.Model is "Office" or "Home";
        _propertyName.Text = room.LobbyHeight is int stories ? Catalog.GetLobby(stories).Name : definition.Service?.Name ?? definition.Name;
        int floorOrder = World.Rooms.Count(r => r.Floor == room.Floor && r.X < room.X) + 1;
        _propertyAddress.Text = $"{(room.Floor > 0 ? room.Floor + "F" : FloorName(room.Floor))}-{floorOrder}";
        string icon = rule.Model switch { "Office" => "office", "Home" or "Condo" or "Hotel" => "home",
            "Food" => "cup", "Shop" => "cube", "Leisure" => "film", "Utility" => "bolt", "Terminal" or "Parking" => "lift", _ => "service" };
        _propertyEmblem.Texture = definition.Shop is { } shop ? ShopIcon(shop.Icon) : HudIcon(icon, 36, "e6f4ff");
        bool customLobby = room.LobbyHeight.HasValue;
        if (definition.Utility is { } device)
        {
            _propertyTenant.Text = device.Group;
            _propertyIndustry.Text = device.Capacity;
        }
        else if (definition.Office is { } design && office != null)
        {
            _propertyName.Text = design.Name == "International Headquarters" ? "International HQ" : design.Name;
            _propertyAddress.Text = OfficeSpan(room.Floor, design.Height);
            _propertyTenant.Text = tenant == null ? "Vacant" : Session.CompanyName(tenant.CompanyId);
            _propertyIndustry.Text = $"{design.Group}  ·  {design.Hours}";
        }
        else if (rule.Model == "Office")
        {
            var company = tenant == null ? null : OfficeTenantIdentity(tenant);
            _propertyTenant.Text = company?.Name ?? "Vacant";
            _propertyIndustry.Text = company?.Industry ?? "Available to lease";
        }
        else if (definition.Id == "subway")
        {
            _propertyEmblem.Texture = HudIcon("subway", 36, SubwayColor);
            _propertyTenant.Text = $"{SubwayStation} · {SubwayLine}";
            _propertyIndustry.Text = $"{_locations.Get(Session.LocationId).Name}  ·  {SubwaySize(room)}";
        }
        else if (definition.Service is { } service && services != null)
        {
            var mark = ServiceMark(service);
            _propertyEmblem.Texture = HudIcon(mark.Icon, 36, mark.Ink);
            _propertyTenant.Text = service.Group;
            _propertyIndustry.Text = $"{ServiceHours(services.OpenHour, services.CloseHour)}  ·  {service.VisitMinutes} min per request";
        }
        else if (DecorCatalog.IsSmallRoom(definition.Id))
        {
            var amenity = DecorCatalog.Get(definition.Id);
            _propertyEmblem.Texture = HudIcon("plant", 36, "8cffe3");
            _propertyTenant.Text = "Public amenity";
            _propertyIndustry.Text = $"{amenity.Width} × 1  ·  {DecorCapacityText(amenity)}";
        }
        else if (definition.Leisure is { } venue)
        {
            var mark = LeisureMark(venue);
            _propertyEmblem.Texture = HudIcon(mark.Icon, 36, mark.Ink);
            _propertyTenant.Text = room is { DefinitionId: "multiplex-cinema", LegacyCinema: false } && leisure?.Occupied > 0
                ? CinemaFilms.Titles[CinemaFilms.Current(Session, room.Id)]
                : $"{venue.Group}  ·  {LeisureEntry(venue)}";
            _propertyIndustry.Text = $"{RoomHours(rule)}  ·  {venue.VisitMinutes} min + {venue.ResetMinutes} min reset";
        }
        else if (IsHousing(definition))
        {
            _propertyTenant.Text = tenant != null ? $"Household #{tenant.Id}" : deed?.Status switch
            {
                CondoOwnershipStatus.PendingSale => $"Buyer #{deed.OwnerId}",
                CondoOwnershipStatus.Owned => $"Owner #{deed.OwnerId}",
                CondoOwnershipStatus.Evacuating => "Moving out",
                _ => _propertyView!.State == RoomVisualState.Vacant ? _propertyView.Label : "Unavailable"
            };
            int assigned = tenant?.MemberIds.Length ?? deed?.ResidentIds.Length ?? 0;
            _propertyIndustry.Text = (leaseRoom ? "Rental" : "Condominium") +
                $"  ·  {assigned} / {rule.Capacity} assigned";
        }
        else
        {
            _propertyTenant.Text = leaseRoom ? "Available to lease" : definition.Name;
            _propertyIndustry.Text = customLobby ? $"{World.RoomWidth(room)} {(World.RoomWidth(room) == 1 ? "bay" : "bays")}  ·  {World.RoomHeight(room)}F  ·  {ExactMoney(World.RoomConstructionCost(room))}"
                : definition.Shop?.Group ?? definition.Dining?.Group ?? definition.Category;
        }
        _manageSelection.Visible = true;
        _manageSelection.Text = office != null ? "Lease" : services != null || definition.Utility != null ? "Controls" : leisure != null ? "Tickets" : Managing ? "Room actions" : "Manage";
        _propertyTabs[1].Text = services != null ? "Queue" : leaseRoom ? "Tenants" : rule.Model == "Condo" ? "Owners" : "People";
        _propertySummary.Visible = _propertyTab == 0;
        _propertyAlternate.Visible = _propertyTab is 1 or 2;
        _propertyLedger.Visible = _propertyTab == 2;
        _propertyPeople.Text = services != null ? "View queue" : leaseRoom ? "View Tenants" : "View People";
        var choices = Session.RoomEdits(room.Id);
        _propertyPrice.Visible = office != null || choices.Contains(RoomEdit.Price);
        _propertySale.Visible = deed != null && !_propertyPrice.Visible;
        _propertyPrice.Text = leaseRoom ? tenant == null ? "Asking rent" : "Renewal offer"
            : rule.Model == "Condo" ? "Sale price" : rule.Model == "Hotel" ? "Nightly rate"
            : leisure != null ? "Set admission" : services != null ? "Set fee" : "Set price";
        _propertyEvict.Visible = choices.Contains(tenant == null ? RoomEdit.Open : RoomEdit.EndLease);
        _propertyService.Icon = HudIcon(services == null && office == null && definition.Utility == null ? "upgrade" : "chart", 17, "d3e2f5");
        _propertyService.Text = definition.Utility != null ? "Utility report" : office != null ? "Office report" : services != null ? "Service report" : GameSession.CanInsulateModel(rule.Model) && !op.Insulated
            ? "Insulate · " + Money(GameSession.InsulationCostMinor) : "Manage Service";
        _propertyEvict.Text = tenant != null ? "End lease" : op.Open ? "Close Facility" : "Open Facility";
        _propertyEvict.Disabled = tenant?.Status == TenancyStatus.Departing;
        if (definition.Utility is { } unit && _propertyTab == 0 && Session.UtilityInfo(room.Id) is { } meter)
        {
            UtilityMetrics(unit, meter, op);
            return;
        }
        if (office != null && _propertyTab == 0)
        {
            OfficeMetrics(office, definition.Office!, tenant);
            return;
        }
        if (services != null && _propertyTab == 0)
        {
            ServiceMetrics(definition.Service!, services, op);
            return;
        }
        _propertyMetrics[3].Icon.Texture = HudIcon("wrench", 24);
        if (definition.Id == "subway" && _propertyTab == 0)
        {
            SubwayMetrics(room, rule, op);
            return;
        }
        if (leisure != null && _propertyTab == 0)
        {
            LeisureMetrics(leisure, rule, op);
            return;
        }
        if (_propertyTab == 0)
        {
            _propertyMetrics[2].Icon.Texture = HudIcon("smile", 24);
            var view = Session.PresentationFor(room.Id);
            bool store = definition.Id is "shop" or "electronics", home = IsHousing(definition);
            int count = store ? view.VisitorsInside + view.OutsideQueue : home ? view.VisitorsInside : view.Inside;
            int pct = view.Capacity > 0 && (view.StaffInside == 0 || home || store) ? count * 100 / view.Capacity : -1;
            SetPropertyMetric(0, store ? "At store" : home ? "At home" : "In room",
                home || store ? WithCapacity(count, view.Capacity) : InsideCount(view), pct, pct >= 0 ? $"{pct}%" : "");
            if (DecorCatalog.IsRoom(definition.Id))
            {
                var use = Session.DecorUseFor(room.Id);
                SetPropertyMetric(0, "In room", $"{use.Occupied} / {rule.Capacity}", use.Occupied * 100 / rule.Capacity);
                SetPropertyMetric(1, "Upkeep", ExactMoney(rule.UpkeepMinor), note: "/ day");
            }
            else if (Session.PiecesFor(room.Id).Any())
                SetPropertyMetric(1, "Decor upkeep", ExactMoney(Session.PieceUpkeep(room.Id)), note: "/ day");
            else if (leaseRoom) SetPropertyMetric(1, tenant == null ? "Asking Rent" : "Agreed rent",
                ExactMoney(tenant?.AgreedRentMinor ?? op.PriceMinor), note: "/ day");
            else if (rule.Model == "Condo") SetPropertyMetric(1, deed == null ? "Asking price" : "Agreed sale",
                ExactMoney(deed?.AgreedPriceMinor ?? op.PriceMinor), note: "once");
            else SetPropertyMetric(1, "Revenue Today", Money(Session.FinanceTransactions(Session.Day)
                .Where(e => e.EntityId == room.Id && FinanceClassification.Classify(e.Category, e.AmountMinor) == FinancialFlowKind.OperatingRevenue)
                .Sum(e => e.AmountMinor)));
            int satisfaction = Session.DemandFor(room.Id).Satisfaction;
            if (DecorCatalog.IsRoom(definition.Id))
            {
                var use = Session.DecorUseFor(room.Id);
                SetPropertyMetric(2, "Free seats", $"{use.AvailableSeats} / {DecorCatalog.Get(definition.Id).Seats}", note: use.Visits == 1 ? "1 visit" : $"{use.Visits} visits");
            }
            else SetPropertyMetric(2, "Satisfaction", $"{satisfaction} / 100", satisfaction);
            SetPropertyMetric(3, "Maintenance", $"{op.Condition}%", op.Condition);
            bool attention = view.ClosureReason.Length > 0 || view.State is RoomVisualState.Dirty or RoomVisualState.Maintenance;
            SetPropertyMetric(4, "Status", view.Label,
                note: tenant == null ? "" : $"Day {Session.Day - tenant.StartDay + 1} of lease",
                color: attention ? new Color("efbd83") : PropertyGreen);
            if (Session.DecorFittingProgress(room) is double installation)
                SetPropertyMetric(4, "Installing", $"{(int)(installation * 100)}%", (int)(installation * 100), "No visits");
            _propertySignals.Text = RoomSignals(view);
            if (tenant?.Status is TenancyStatus.Active or TenancyStatus.Notice)
                _propertySignals.Text += $"\nRenewal offer   {ExactMoney(op.PriceMinor)} / day";
            if (rule.Model == "Hotel")
            {
                _propertySignals.Text += $"\nNew bookings   {ExactMoney(op.PriceMinor)} / night";
                if (Session.HotelBookingFor(room.Id) is { } stay)
                    _propertySignals.Text += $"\nBooking #{stay.Id}   {ExactMoney(stay.AgreedNightlyPriceMinor)} / night";
            }
            if (deed?.Status == CondoOwnershipStatus.PendingSale && _propertyPrice.Visible)
                _propertySignals.Text += $"\nNext listing   {ExactMoney(op.PriceMinor)}";
            if (IsHousing(definition) && tenant == null && deed == null && op.PriceMinor > Session.HousingBudgetLimit(rule.Model))
                _propertySignals.Text += $"\nAbove budget. Ask at most {HomeBudget(rule.Model)}.";
            _propertySignals.Text = _propertySignals.Text.TrimStart('\n');
            _propertySignals.Visible = _propertySignals.Text.Length > 0;
            DistrictHints.Set(_propertyMetrics[4].Value, RoomNow(view) + "\n" + RoomDemandNote(room.Id));
            _propertyMetrics[4].Icon.Texture = HudIcon("status", 24, attention ? "efbd83" : "73d79d");
        }
        else if (_propertyTab == 1 && services != null)
            _propertyAlternate.Text = ServiceActivity(room.Id, definition.Service!, services);
        else if (_propertyTab == 1 && leisure != null)
            _propertyAlternate.Text = LeisureGuestList(room.Id, leisure);
        else if (_propertyTab == 1)
        {
            var people = Session.People;
            var members = people.Where(p => !p.IsDisplaced && p.RoomId == room.Id && p.Role != "Staff").ToArray();
            var view = Session.PresentationFor(room.Id);
            var lines = new List<string> { RoomNow(view), RoomActivitySummary(room.Id) };
            string MemberStatus(long memberId)
            {
                var member = people.FirstOrDefault(p => p.Id == memberId);
                if (member == null) return $"#{memberId}   Outside the district";
                string destination = member.RoomId == room.Id ? "" : " · " + FinanceRoomName(member.RoomId);
                return $"#{memberId}   {PersonPhase(member)}{destination}";
            }
            if (tenant != null)
            {
                if (tenant.Kind == "Office") lines.Add($"Company #{tenant.CompanyId}  ·  {Session.CompanyName(tenant.CompanyId)}");
                lines.Add(office == null
                    ? $"Lease {tenant.Id}  ·  {tenant.Status}\n{tenant.MemberIds.Length} assigned  ·  renewal Day {tenant.RenewalDay}"
                    : $"Lease {tenant.Id}  ·  {office.Status}  ·  {tenant.MemberIds.Length} assigned\n" + OfficeReview(office,tenant) +
                        "\n" + office.AttendanceNote + "\n" + string.Join("\n", office.Levels.Select(OfficeLevelText)));
                lines.AddRange(tenant.MemberIds.Select(MemberStatus));
                if (tenant.DepartureReason.Length > 0) lines.Add(tenant.DepartureReason);
            }
            else if (Session.OwnershipFor(room.Id) is { } owner)
            {
                lines.Add($"Ownership {owner.Id}  ·  {owner.Status}");
                lines.AddRange(owner.ResidentIds.Select(MemberStatus));
            }
            else if (Session.HotelBookingFor(room.Id) is { } booking)
            {
                lines.Add($"Stay {booking.Id}  ·  {booking.Status}");
                lines.Add(MemberStatus(booking.PersonId));
            }
            else if (view.Profile.Activity == RoomActivityPolicy.Circulation)
                lines.AddRange(view.Occupants.Select(p => $"{p.Role} #{p.Id}   {PersonPhase(p)}"));
            else if (members.Length > 0) lines.AddRange(members.Select(p => $"{p.Role} #{p.Id}   {PersonPhase(p)}"));
            else lines.Add(IsHousing(definition) ? "No household assigned."
                : leaseRoom ? "This facility is seeking a tenant." : "No visitors are assigned to this facility.");
            if (view.Profile.Activity != RoomActivityPolicy.Circulation)
                lines.AddRange(view.Occupants.Where(p => p.Role == "Staff" && p.RoomId != room.Id)
                    .Select(p => $"Staff #{p.Id}   {PersonPhase(p)}"));
            if (rule.Model == "Service")
                lines.AddRange(people.Where(p => p.Role == "Staff" && p.RoomId == room.Id)
                    .Select(p => $"Staff #{p.Id}   {PersonPhase(p)}" + (p.ServiceTargetId is { } target ? " · " + FinanceRoomName(target) : "")));
            _propertyAlternate.Text = string.Join("\n", lines);
        }
        else if (_propertyTab == 2)
        {
            string totals = services != null ? ServiceTotals(services) : leisure != null ? LeisureTotals(leisure) : Session.RetailPerformanceFor(room.Id) is { } sales
                ? $"LIFETIME\nSales     {ExactMoney(sales.RevenueMinor)}\nOperating costs     {ExactMoney(sales.ExpensesMinor)}\n"
                    + $"Included supplies     {ExactMoney(sales.GoodsMinor)}\nOperating profit     {ExactMoney(sales.OperatingProfitMinor)}\n\n"
                : $"Cash received     {ExactMoney(op.GrossRevenueMinor)}\nCash paid     {ExactMoney(op.CostsMinor)}\n";
            _propertyAlternate.Text = totals
                + $"Daily upkeep     {ExactMoney(rule.UpkeepMinor)}\nDaily wages     {ExactMoney(rule.StaffSalaryMinor * op.Staff)}"
                + (tenant == null ? "" : $"\nAgreed daily rent     {ExactMoney(tenant.AgreedRentMinor)}")
                + (deed == null ? "" : $"\nAgreed sale price     {ExactMoney(deed.AgreedPriceMinor)}"
                    + (deed.SaleLedgerSequence is long sale ? $"\nSale transaction     #{sale}"
                        : deed.Status == CondoOwnershipStatus.PendingSale ? "\nPayment pending" : "")
                    + (deed.BuybackLedgerSequence is long refund ? $"\nBuyback transaction     #{refund}" : ""));
        }
        else if (_propertyTab == 3)
        {
            if (definition.Id == "subway") _inspector.Text += $"\n\n{SubwayLine}  ·  {SubwaySize(room)}\n" +
                SubwayEntrance(room) + "\nDemolition removes the entire station and leaves the basement floors in place.";
            _inspector.Text += "\n\n" + RoomActivitySummary(room.Id);
        }
    }

    private string RoomActivitySummary(long roomId)
    {
        var lines = new List<string>
        {
            RoomDemandNote(roomId),
            Session.IsAccessible(roomId) ? "Connected to lobby" : Session.DiagnoseRoomAccess(roomId).Reason
        };
        if (Session.LeisureFor(roomId) is { } report)
        {
            lines.Add(LeisurePulse(report));
            lines.Add(LeisureTotals(report).TrimEnd());
        }
        else
        {
            int reserved = Session.ReservedCapacity(roomId);
            if (reserved > 0) lines.Add($"Places reserved including occupants  ·  {reserved}");
        }
        if (Session.RetailPerformanceFor(roomId) is { } sales)
        {
            if (Session.ProductForRoom(roomId)?.Model == "Shop")
                lines.Add($"Arriving {sales.Traveling}  ·  browsing {sales.Browsing}  ·  queued {sales.Queued}");
            lines.Add($"Currently serving {WithCapacity(sales.Serving, sales.ServiceSlots)}");
            lines.Add($"Retained orders  ·  {sales.Visits} arrived  ·  {sales.Completed} served  ·  {sales.Abandoned} abandoned");
            lines.Add($"Lifetime sales {ExactMoney(sales.RevenueMinor)}  ·  profit {ExactMoney(sales.OperatingProfitMinor)}");
        }
        lines.AddRange(Session.OpenServiceTasksFor(roomId).Select(ServiceTaskLine));
        lines.AddRange(Session.ActiveComplaints.Where(c => c.RoomId == roomId).Take(2).Select(c => c.Message));
        return string.Join("\n", lines);
    }

    private void ManageInspectedRoom()
    {
        if (SelectedId is not long id) { OpenSelectedFacility(); return; }
        if (_propertyView?.Room is { } room && UtilityCatalog.IsRoom(room.DefinitionId)) { OpenUtilityControls(id); return; }
        if (Session.ServiceFor(id) != null) { OpenServiceControls(id); return; }
        if (Session.OfficeFor(id) != null) { OpenOfficeControls(id); return; }
        if (!Managing) ShowSidebarHome(true);
        if (Session.LeisureFor(id) != null)
        {
            _roomDetailSelection = id;
            _roomDetailTab = "Tickets";
        }
        ManageWorldRoom(id);
    }

    private void EditPropertyPrice()
    {
        if (SelectedId is long id) OpenRoomEdit(id, RoomEdit.Price);
    }

    private OfficeCompany OfficeTenantIdentity(TenantContract tenant)
    {
        var name = Session.CompanyName(tenant.CompanyId);
        return _officeCompanies.FirstOrDefault(c => c.Name == name) ?? new(name, $"Company #{tenant.CompanyId}");
    }

    private string TenantDisplayName(long roomId)
    {
        var tenant = Session.TenantFor(roomId);
        if (tenant == null) return Session.OwnershipFor(roomId) switch
        {
            { Status: CondoOwnershipStatus.Owned } deed => $"Owner {deed.OwnerId}",
            { Status: CondoOwnershipStatus.PendingSale } offer => $"Buyer {offer.OwnerId}",
            _ => ""
        };
        return tenant.Kind == "Office" ? Session.CompanyName(tenant.CompanyId) : $"Household {tenant.Id}";
    }

    private void PropertyService()
    {
        if (SelectedId is not { } id || Session.OperationFor(id) is not { } op) return;
        var room = World.Rooms.First(r => r.Id == id);
        if (UtilityCatalog.Find(room.DefinitionId) is { } plant) { OpenUtilityReport(plant.Group); return; }
        if (Session.ServiceFor(id) != null) { OpenServicesReport(); return; }
        if (OfficeCatalog.IsRoom(room.DefinitionId)) { OpenOfficesReport(); return; }
        if (GameSession.CanInsulateModel(_rules.For(room.DefinitionId)!.Model) && !op.Insulated)
            OpenRoomEdit(id, RoomEdit.Insulation);
        else { _managementView.Select(0); OpenManagementLoop(); }
    }

    private void PropertyCloseOrEvict()
    {
        if (SelectedId is long id)
            OpenRoomEdit(id, Session.TenantFor(id) == null ? RoomEdit.Open : RoomEdit.EndLease);
    }
}
