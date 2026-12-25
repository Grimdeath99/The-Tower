using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

public partial class Main
{
    private static readonly (string Name, string Icon, string Contents)[] SidebarCategories =
    [
        ("Rooms", "cube", "Search all\nFloors, lobby"),
        ("Local", "location", "Country rooms"),
        ("Worldwide", "globe", "Global Icon"),
        ("Structure", "layers", "Floors, lobbies,\nskybridges"),
        ("Offices", "office", "Suites, corporate,\nheadquarters"),
        ("Shops", "storefront", "Retail stores"),
        (DiningCategory, "dining", ""),
        ("Residential", "residential", "Apartments,\ncondominiums"),
        ("Hotel", "bed", "Rooms, suites,\nservice"),
        ("Transport", "lift", "Lifts, stairs,\nsubway"),
        ("Utilities", "bolt", "Power, water,\noperations"),
        ("Leisure", "film", "Fitness, games,\nshows, attractions"),
        ("Services", "service", "Healthcare,\nschools, errands"),
        ("Decor", "plant", "Rooms, pieces")
    ];

    private VBoxContainer _sidebarHome = null!, _sidebarManage = null!, _sidebarPalette = null!;
    private VBoxContainer _sidebarStructure = null!, _sidebarTransport = null!, _sidebarSiteTools = null!;
    private Control _hotelSupport = null!;
    private ScrollContainer _sidebarScroll = null!;
    private Button _sidebarBuildTab = null!, _sidebarManageTab = null!, _categoryBack = null!;
    private Label _sidebarPaletteTitle = null!;
    private string _sidebarCategory = "Rooms";
    private readonly Dictionary<string, (Button Row, ColorRect Marker, TextureRect Icon, PanelContainer Tile)> _sidebarChoices = new();

    private Control BuildSidebar()
    {
        var root = new PanelContainer { Name = "DistrictSidebar", CustomMinimumSize = new Vector2(218, 0) };
        var shell = SidebarStyle("101d2d", "3b5f7c", 2);
        root.AddThemeStyleboxOverride("panel", shell);
        var column = Column(0);
        root.AddChild(column);
        var tabs = new HBoxContainer { Name = "SidebarTabs" };
        tabs.AddThemeConstantOverride("separation", 0);
        column.AddChild(tabs);
        _sidebarBuildTab = SidebarTab("BUILD", () => ShowSidebarHome(false));
        _sidebarManageTab = SidebarTab("MANAGE", () => ShowSidebarHome(true));
        tabs.AddChild(_sidebarBuildTab);
        tabs.AddChild(_sidebarManageTab);

        _sidebarScroll = new ScrollContainer { Name = "SidebarScroll", FollowFocus = true, SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        column.AddChild(_sidebarScroll);
        var pages = Column(0);
        pages.SizeFlagsHorizontal = pages.SizeFlagsVertical = SizeFlags.ExpandFill;
        _sidebarScroll.AddChild(pages);
        _sidebarHome = Column(0);
        _sidebarHome.SizeFlagsVertical = SizeFlags.ExpandFill;
        pages.AddChild(_sidebarHome);
        foreach (var category in SidebarCategories)
            AddCategoryRow(category.Name, category.Icon, category.Contents);

        _sidebarPalette = Column(7);
        pages.AddChild(SidebarInset(_sidebarPalette));
        _sidebarPalette.GetParent<Control>().Visible = false;
        BuildSidebarPalette();
        _sidebarManage = Column(5);
        pages.AddChild(SidebarInset(_sidebarManage));
        _sidebarManage.GetParent<Control>().Visible = false;
        BuildSidebarManagement();

        BuildDemolitionButton(column);
        ShowSidebarHome(false);
        RefreshRoomList();
        return root;
    }

    private static StyleBoxFlat SidebarStyle(string fill, string edge, int radius = 0)
    {
        var style = Box(fill, edge, radius);
        style.AntiAliasing = false;
        style.ContentMarginLeft = style.ContentMarginTop = style.ContentMarginRight = style.ContentMarginBottom = 0;
        return style;
    }

    private static MarginContainer SidebarInset(Control child)
    {
        var margins = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (var edge in new[] { "left", "right", "top", "bottom" })
            margins.AddThemeConstantOverride("margin_" + edge, 9);
        margins.AddChild(child);
        return margins;
    }

    private Button SidebarTab(string title, Action activate)
    {
        var button = Button(title, activate);
        button.Name = title == "BUILD" ? "BuildTab" : "ManageTab";
        button.FocusMode = FocusModeEnum.All;
        button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        button.CustomMinimumSize = new Vector2(0, 50);
        button.AddThemeFontSizeOverride("font_size", 16);
        var underline = new ColorRect { Name = "ActiveTabLine", Color = new Color("56c8fd"),
            AnchorTop = 1, AnchorRight = 1, AnchorBottom = 1, OffsetTop = -3, MouseFilter = MouseFilterEnum.Ignore };
        button.AddChild(underline);
        return button;
    }

    // The same four style resources survive district resets. Replacing short-lived
    // overrides on every refresh could release their managed handles during a swap.
    private readonly StyleBoxFlat _tabNormal = SidebarStyle("132334", "39536a");
    private readonly StyleBoxFlat _tabSelected = SidebarStyle("203f67", "39536a");
    private readonly StyleBoxFlat _tabHover = SidebarStyle("1a354e", "54758c");
    private readonly StyleBoxFlat _tabSelectedHover = SidebarStyle("254c79", "54758c");

    private void HighlightSidebarTab(Button button, bool active)
    {
        button.AddThemeStyleboxOverride("normal", active ? _tabSelected : _tabNormal);
        button.AddThemeStyleboxOverride("hover", active ? _tabSelectedHover : _tabHover);
        button.AddThemeColorOverride("font_color", new Color(active ? "e8f4ff" : "becbd8"));
        button.GetNode<ColorRect>("ActiveTabLine").Visible = active;
    }

    private void AddCategoryRow(string category, string symbol, string content)
    {
        var row = Button("", () => { SetTool("select"); ShowBuildCategory(category); }, $"Open {category.ToLowerInvariant()} construction tools");
        row.Name = category + "Category";
        row.FocusMode = FocusModeEnum.All;
        row.AccessibilityName = category;
        const int rowHeight = 60;
        row.CustomMinimumSize = new Vector2(0, rowHeight);
        row.SizeFlagsVertical = SizeFlags.ExpandFill;
        _sidebarHome.AddChild(row);
        var line = new ColorRect { Color = new Color("47c8ff"), AnchorBottom = 1, OffsetRight = 3,
            MouseFilter = MouseFilterEnum.Ignore };
        row.AddChild(line);
        var body = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        body.AddThemeConstantOverride("separation", 9);
        row.AddChild(body);
        body.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        body.OffsetLeft = 10;
        body.OffsetRight = -6;
        var tile = new PanelContainer { CustomMinimumSize = new Vector2(56, 54), SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore };
        var icon = new TextureRect { Name = "Pictogram", CustomMinimumSize = new Vector2(42, 42),
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            SizeFlagsVertical = SizeFlags.ShrinkCenter, SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.Linear, Texture = HudIcon(symbol, 42) };
        tile.AddChild(icon);
        body.AddChild(tile);
        var captions = Column(4);
        captions.MouseFilter = MouseFilterEnum.Ignore;
        captions.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        captions.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        body.AddChild(captions);
        var heading = Heading(category, 19);
        heading.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        heading.AddThemeConstantOverride("line_spacing", 0);
        captions.AddChild(heading);
        if (content.Length != 0)
        {
            var note = Wrap(content, 13, new Color("b8c5d5"));
            if (category == "Local") _localCountry = note;
            if (category == "Worldwide") _worldwideStatus = note;
            note.AddThemeConstantOverride("line_spacing", 0);
            captions.AddChild(note);
        }
        // Fit the category rows at the design size. Let longer or scaled captions
        // grow inside SidebarScroll, above the fixed demolition button.
        body.MinimumSizeChanged += () => row.CustomMinimumSize =
            new Vector2(0, Math.Max(rowHeight, body.GetCombinedMinimumSize().Y + (UiTextFactor > 1 ? 14 : 4)));
        _sidebarChoices.Add(category, (row, line, icon, tile));
    }

    private void RefreshSidebarSelection()
    {
        RefreshCollections();
        foreach (var category in SidebarCategories)
        {
            var (row, marker, icon, tile) = _sidebarChoices[category.Name];
            var active = _sidebarCategory == category.Name;
            marker.Visible = active;
            var rowStyle = SidebarStyle(active ? "1c324a" : "101e2e", "324353");
            rowStyle.BorderWidthTop = rowStyle.BorderWidthLeft = rowStyle.BorderWidthRight = 0;
            row.AddThemeStyleboxOverride("normal", rowStyle);
            row.AddThemeStyleboxOverride("hover", SidebarStyle("233b52", "3b596d"));
            var iconStyle = SidebarStyle(active ? "25415b" : "263748", active ? "73b4d2" : "536477", 1);
            iconStyle.BorderWidthBottom = iconStyle.BorderWidthRight = 2;
            tile.AddThemeStyleboxOverride("panel", iconStyle);
            icon.Texture = HudIcon(category.Icon, 42, active ? "62d9ff" : category.Icon == "plant" ? "77e2d4" : "e2ecfe");
        }
    }

    private void ShowSidebarHome(bool manage)
    {
        bool leavingCards = CardCatalogueOpen;
        if (leavingCards || IsSkyTool || _liftPlan != null || ActiveTool is "piece" or "pick-piece" || (ActiveTool == "room" && Catalog.Get(ActiveDefinition).Operations.Model is "Home" or "Condo" or "Hotel"))
            SetTool("select");
        _sidebarHome.Visible = !manage;
        _sidebarManage.GetParent<Control>().Visible = manage;
        _sidebarPalette.GetParent<Control>().Visible = false;
        HighlightSidebarTab(_sidebarBuildTab, !manage);
        HighlightSidebarTab(_sidebarManageTab, manage);
        RefreshSidebarSelection();
        _sidebarScroll.ScrollVertical = 0;
        if (manage) OpenManage(); else CloseManage();
        if (leavingCards && !manage) _sidebarChoices[_sidebarCategory].Row.GrabFocus();
    }

    private void BuildSidebarPalette()
    {
        _categoryBack = Button("‹   All building tools", () => ShowSidebarHome(false));
        _categoryBack.Name = "BackToCategories";
        _categoryBack.FocusMode = FocusModeEnum.All;
        _categoryBack.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _sidebarPalette.AddChild(_categoryBack);
        _sidebarPaletteTitle = Heading("Rooms", 23);
        _sidebarPaletteTitle.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _sidebarPaletteTitle.AddThemeConstantOverride("line_spacing", 0);
        _sidebarPalette.AddChild(_sidebarPaletteTitle);
        _sidebarStructure = Column(4);
        _sidebarPalette.AddChild(_sidebarStructure);
        AddTool(_sidebarStructure, "floor", "Floor   ·   Drag   [F]", "Build a lobby on G first. Drag along a level to add or extend a floor. A full floor costs " + ExactMoney(World.FloorCostMinor) + ".");
        _toolButtons["floor"].Name = "FloorSpan";
        BuildLobbyControls();
        BuildSkyControls();
        _sidebarStructure.AddChild(Button("Blueprint", OpenSidebarBlueprint));
        _sidebarTransport = Column(4);
        BuildTransportToolPalette(_sidebarTransport);
        _sidebarPalette.AddChild(_sidebarTransport);
        _search = new LineEdit { Name = "FacilitySearch", PlaceholderText = "Search facilities…", ClearButtonEnabled = true };
        _search.TextChanged += _ =>
        {
            if (_sidebarCategory == "Decor") ResetDecorFilter();
            else RefreshRoomList();
        };
        _sidebarPalette.AddChild(BuildDecorTabs());
        _sidebarPalette.AddChild(_search);
        _localFilter = CatalogueSelector("LocalRooms", "All rooms", []);
        _sidebarPalette.AddChild(_localFilter);
        _sidebarPalette.AddChild(BuildUtilityTabs());
        _sidebarPalette.AddChild(BuildDecorFilters());
        _shopGroup = CatalogueSelector("ShopGroup", "All shop groups",
            Catalog.Definitions.Where(d => d.Shop != null).Select(d => d.Shop!.Group).Distinct());
        _sidebarPalette.AddChild(_shopGroup);
        _sidebarPalette.AddChild(BuildDiningTabs());
        _sidebarPalette.AddChild(BuildLeisureTabs());
        _sidebarPalette.AddChild(BuildServiceTabs());
        _sidebarPalette.AddChild(BuildOfficeTabs());
        _sidebarPalette.AddChild(BuildHotelTabs());
        _homeTenure = CatalogueSelector("HomeTenure", "All", ["Rentals", "Condominiums"]);
        _sidebarPalette.AddChild(_homeTenure);
        var filters = Column(4);
        var filterButton = Button("Catalogue filters", () => filters.Visible = !filters.Visible);
        _ordinaryFilters = filters;
        _ordinaryFilterButton = filterButton;
        filterButton.FocusMode = FocusModeEnum.All;
        filterButton.ToggleMode = true;
        _sidebarPalette.AddChild(filterButton);
        BuildCatalogueFilters(filters);
        filters.Visible = false;
        _sidebarPalette.AddChild(filters);
        _sidebarSiteTools = Column(3);
        _sidebarPalette.AddChild(_sidebarSiteTools);
        var siteTools = new HBoxContainer();
        siteTools.AddThemeConstantOverride("separation", 3);
        _sidebarSiteTools.AddChild(siteTools);
        AddTool(siteTools, "select", "Inspect", "V · Inspect a room or slab.");
        AddTool(siteTools, "remove-floor", "Remove floor", "Remove all built sections of an empty outer level. No salvage.");
        _toolButtons["remove-floor"].Name = "RemoveFloor";
        _toolButtons["remove-floor"].AddThemeFontSizeOverride("font_size", 13);
        _roomList = Column(4);
        _sidebarPalette.AddChild(_roomList);
        _hotelSupport = HotelSupportPanel();
        _sidebarPalette.AddChild(_hotelSupport);
    }

    private VBoxContainer BuildGroupFilters(string name, IEnumerable<string> groups, Dictionary<string, Button> tabs,
        Action<string> select, out GridContainer grid)
    {
        var panel = Column(4);
        panel.Name = name + "Tabs";
        panel.Visible = false;
        grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 1);
        grid.AddThemeConstantOverride("v_separation", 1);
        panel.AddChild(grid);
        foreach (var group in groups.Prepend("All"))
        {
            string key = group.ToLowerInvariant();
            var tab = SidebarTab(group, () => select(key));
            tab.Name = key;
            tab.CustomMinimumSize = new Vector2(0, 34);
            var focus = SidebarStyle("00000000", "8ddfff");
            focus.DrawCenter = false;
            focus.SetBorderWidthAll(2);
            tab.AddThemeStyleboxOverride("focus", focus);
            tab.AddThemeStyleboxOverride("pressed", _tabSelected);
            tab.AddThemeFontSizeOverride("font_size", 13);
            tab.AccessibilityName = Tr(group);
            grid.AddChild(tab);
            tabs.Add(key, tab);
        }
        return panel;
    }

    private VBoxContainer BuildGroupFilters(string name, IEnumerable<string> groups, Dictionary<string, Button> tabs,
        Action<string> select, out GridContainer grid, out Button favorites)
    {
        var panel = BuildGroupFilters(name, groups, tabs, select, out grid);
        favorites = Button("Favorites only", () =>
        {
            RefreshRoomList();
            _sidebarScroll.ScrollVertical = 0;
        }, "Filter this group to show starred rooms.");
        favorites.Name = name + "Favorites";
        favorites.ToggleMode = true;
        favorites.Icon = HudIcon("star", 16, Gold);
        favorites.FocusMode = FocusModeEnum.All;
        favorites.CustomMinimumSize = new(0, 32);
        favorites.AddThemeFontSizeOverride("font_size", 14);
        panel.AddChild(favorites);
        return panel;
    }

    private static bool IsHousing(FacilityDefinition d) =>
        d.Category == "Homes" && d.Operations.Model is "Home" or "Condo";

    // Use the permanent operating model, even during vacancies and cleaning.
    private static bool IsHotel(FacilityDefinition d) => d.Operations.Model == "Hotel" || HotelCatalog.Find(d.Id) != null;

    private static string CatalogueGroup(FacilityDefinition d) =>
        IsOffice(d) ? "Offices" : IsHotel(d) ? "Hotel" : IsHousing(d) ? "Residential" : d.Dining != null ? DiningCategory : IsLeisure(d) ? "Leisure" :
        d.Service is { IsOperations: true } ? "Utilities" : IsServiceRoom(d) ? "Services" : d.Category;
    private bool UsesCards => CollectionBrowser || _sidebarCategory is "Decor" or "Shops" or "Residential" or "Hotel" or DiningCategory or "Leisure" or "Services" or "Offices" or "Utilities";
    private bool CardCatalogueOpen => (UsesCards || _sidebarCategory == "Transport") && _sidebarPalette.IsVisibleInTree();
    private bool ShopsOpen => _sidebarCategory == "Shops" && _sidebarPalette.IsVisibleInTree();

    private void ShowRoomsPalette() => ShowBuildCategory("Rooms");

    private void ShowBuildCategory(string category, string? utilityFilter = null)
    {
        CloseManage();
        // Old Leisure links can contain just the group name or its filter key.
        var diningFilter = DiningFilterKey(category);
        var leisureFilter = LeisureFilterKey(category);
        var serviceFilter = ServiceFilterKey(category);
        var officeFilter = OfficeFilterKey(category);
        if (IsSkyTool || _liftPlan != null || ActiveTool is "piece" or "pick-piece") SetTool("select");
        // Old crew links, including Find crews in the Services report, use this group name.
        if (category.Equals("Operations", StringComparison.OrdinalIgnoreCase))
        {
            category = "Utilities";
            utilityFilter = "operations";
        }
        else if (diningFilter != null) category = DiningCategory;
        else if (leisureFilter != null) category = "Leisure";
        else if (serviceFilter != null) category = "Services";
        else if (officeFilter != null) category = "Offices";
        category = category switch { "Workplaces" => "Offices", "Homes" => "Residential", "Hospitality" => "Hotel", _ => category };
        if (CardCatalogueOpen && (_sidebarCategory != category || category is DiningCategory or "Leisure" or "Services" or "Offices" or "Utilities") && ActiveTool == "room" && !IsLobbyTool)
            SetTool("select");
        _sidebarCategory = category;
        _sidebarPaletteTitle.Text = UsesCards ? category.ToUpperInvariant() : category;
        if (CollectionBrowser) PopulateLocalFilter();
        _search.PlaceholderText = category switch
        {
            "Local" => "Room, city or role…",
            "Worldwide" => "Room, country or role…",
            "Shops" => "Search name or tag…",
            "Residential" => "Search homes, features…",
            "Hotel" => "Room, beds, service…",
            DiningCategory => "Name, dish or service…",
            "Leisure" => "Name or activity…",
            "Services" => "Room or visit…",
            "Offices" => "Name, size or hours…",
            "Utilities" => "Utility, HVAC or crew…",
            "Transport" => "Station, line or parking…",
            _ => "Search facilities…"
        };
        SetDecorVisibility(category == "Decor");
        _utilityTabBar.Visible = category == "Utilities";
        _utilityFilter = utilityFilter ?? _preferredUtilityFilter;
        _favoriteCrewsOnly.SetPressedNoSignal(false);
        _shopGroup.Visible = category == "Shops";
        _diningTabBar.Visible = category == DiningCategory;
        _diningFilter = diningFilter ?? "all";
        _serviceTabBar.Visible = category == "Services";
        _serviceFilter = serviceFilter ?? "all";
        _favoriteServicesOnly.SetPressedNoSignal(false);
        _officeTabBar.Visible = category == "Offices";
        _officeFilter = officeFilter ?? "all";
        _favoriteOfficesOnly.SetPressedNoSignal(false);
        _leisureTabBar.Visible = category == "Leisure";
        _leisureFilter = leisureFilter ?? "all";
        _favoriteLeisureOnly.SetPressedNoSignal(false);
        _hotelTabBar.Visible = category == "Hotel";
        _hotelFilter = "all";
        _favoriteHotelsOnly.SetPressedNoSignal(false);
        _homeTenure.Visible = category == "Residential";
        _homeTenure.Select(0);
        _homeTenure.TooltipText = "";
        _favoriteHomesOnly.Visible = category == "Residential";
        _favoriteHomesOnly.SetPressedNoSignal(false);
        _catalogueSort.Visible = UsesCards;
        _catalogueSort.SetItemText(0, category == "Local" ? "Home city first" : category is "Worldwide" or "Utilities" ? "Default order" : "Local first");
        _catalogueSort.TooltipText = "";
        _catalogueCategory.Visible = !UsesCards;
        PopulateCategoryFilter();
        _catalogueFilter.SetItemText(0, UsesCards ? "All ranks" : "All facilities");
        _catalogueFilter.SetItemText(2, category switch
        {
            "Local" or "Worldwide" or "Hotel" or "Services" => "Locked rooms", "Residential" => "Locked homes", "Shops" => "Locked shops",
            "Offices" => "Locked offices", "Utilities" => "Locked utilities",
            DiningCategory or "Leisure" => "Locked venues",
            _ => "Management models"
        });
        _shopGroup.Select(0);
        _shopGroup.TooltipText = "";
        _catalogueSort.Select(0);
        _sidebarStructure.Visible = category is "Rooms" or "Structure";
        _skyTools.Visible = category == "Structure";
        _roomList.Visible = _search.Visible = category != "Structure";
        if (category == "Structure") _ordinaryFilters.Visible = _ordinaryFilterButton.Visible = false;
        _sidebarTransport.Visible = category == "Transport";
        _sidebarSiteTools.Visible = category is "Rooms" or "Structure";
        _sidebarHome.Visible = false;
        _sidebarManage.GetParent<Control>().Visible = false;
        _sidebarPalette.GetParent<Control>().Visible = true;
        HighlightSidebarTab(_sidebarBuildTab, true);
        HighlightSidebarTab(_sidebarManageTab, false);
        _catalogueCategory.Select(0);
        _catalogueFilter.Select(0);
        _search.Clear();
        RefreshRoomList();
        _sidebarScroll.ScrollVertical = 0;
        if (UsesCards) _categoryBack.GrabFocus();
    }

    private bool InSidebarCategory(FacilityDefinition d) => AvailableAtLocation(d) && _sidebarCategory switch
    {
        "Local" or "Worldwide" => d.Local is { } room && CollectionFor(room) == _sidebarCategory,
        "Shops" => d.Operations.Model == "Shop",
        "Residential" => IsHousing(d),
        "Hotel" => IsHotel(d),
        "Transport" => d.Id is "parking" or "subway" or "dock",
        "Utilities" => UtilityGroup(d.Id) != null,
        DiningCategory => d.Dining != null,
        "Leisure" => IsLeisure(d),
        "Services" => IsServiceRoom(d) && d.Service?.IsOperations != true,
        "Offices" => IsOffice(d),
        "Decor" => d.Local?.Role == "Decor room" || DecorCatalog.IsRoom(d.Id) || d.Id is "atrium" or "billboard",
        _ => true
    };

    // A link only navigates. Arming a build preview still requires the card.
    private void FocusBuildEntry(string category, string id)
    {
        SetTool("select");
        // Keep the original Screening Room when resolving a saved "cinema" link.
        if (!Catalog.TryGet(id, out _) && (LeisureCatalog.ResolvePackId(id) ?? ServiceCatalog.ResolvePackId(id) ?? OfficeCatalog.ResolvePackId(id) ?? UtilityCatalog.ResolvePackId(id)) is { } canonical) id = canonical;
        if (Catalog.TryGet(id, out var facility) && facility != null)
        {
            if (facility.Local != null) category = CollectionFor(facility.Local);
            else if (facility.Dining is { } venue) category = venue.Group;
            else if (IsLeisure(facility)) category = LeisureGroup(facility);
            else if (IsServiceRoom(facility)) category = ServiceGroup(facility);
            else if (IsOffice(facility)) category = OfficeGroup(facility);
            else if (UtilityCatalog.IsRoom(id)) category = "Utilities";
            else if (DecorCatalog.IsRoom(id)) category = "Decor";
            else if (id == "subway") category = "Transport";
            else if (id == "cafe") category = "Rooms";
        }
        ShowBuildCategory(category);
        if (category == "Decor") ShowDecorDesign(id);
        if (category == "Utilities" && UtilityGroup(id) is {} system && _utilityFilter != "all" &&
            _utilityFilter != system.ToLowerInvariant())
        {
            _utilityFilter = "all";
            RefreshRoomList();
        }
        var card = _roomList.GetNodeOrNull<Button>(id);
        if (card == null) return;
        card.GrabFocus();
        _ = RevealBuildCard(card);
    }

    private async Task RevealBuildCard(Button card)
    {
        // Wait for wrapping and card heights to settle after the scrollbar appears.
        var tree = GetTree();
        await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        if (IsInstanceValid(card) && card.IsInsideTree() && card.HasFocus())
            _sidebarScroll.EnsureControlVisible(card);
    }

    private Control HotelSupportPanel()
    {
        var info = Column(5);
        var title = Row(6);
        title.AddChild(Glyph("service", 22, "76dcff"));
        var heading = Heading("Housekeeping", 21);
        heading.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        heading.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.AddChild(heading);
        info.AddChild(title);
        info.AddChild(Wrap("Use a Hotel Housekeeping Station or the shared Janitor Station for checkout cleaning.", 14, Muted));
        var link = Button("Janitor Station  ›", () => FocusBuildEntry("Utilities", "service-room"),
            "Open the Janitor Station in Build → Utilities → Operations.");
        link.Name = "HotelCleaningLink";
        link.FocusMode = FocusModeEnum.All;
        link.ClipText = true;
        info.AddChild(link);
        return Panel(info, "12283b");
    }

    private void OpenSidebarBlueprint()
    {
        ShowRoomsPalette();
        if (!_planStart.Disabled) BeginBlueprint();
    }
}
