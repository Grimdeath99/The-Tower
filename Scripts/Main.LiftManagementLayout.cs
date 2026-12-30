using Godot;

namespace VerticalDistrict.Game;

public partial class Main
{
    private DistrictShortcutWindow _lmWindow = null!;
    private OptionButton _lmBanks = null!, _lmStandby = null!;
    private readonly Dictionary<int, Button> _lmCars = new(), _lmFloors = new();
    private Button _lmApply = null!, _lmReset = null!, _lmAll = null!, _lmEnds = null!, _lmClose = null!;
    private Button _lmAdd = null!, _lmRemove = null!, _lmService = null!, _lmConfirm = null!, _lmCancel = null!;
    private Label _lmHeading = null!, _lmNotice = null!, _lmCash = null!, _lmPrice = null!, _lmBankInfo = null!;
    private Label _lmRouteInfo = null!, _lmCarTitle = null!, _lmStopCount = null!, _lmHelp = null!, _lmEmpty = null!;
    private Control _lmCoveragePanel = null!;
    private BoxContainer _lmHeader = null!;
    private HBoxContainer _lmCoverageStrip = null!;
    private Label _lmCoverageText = null!;
    private TextureRect _lmImage = null!;
    private GridContainer _lmWorkspace = null!, _lmGrid = null!, _lmFoot = null!, _lmActions = null!;
    private ScrollContainer _lmScroll = null!, _lmGridScroll = null!, _lmCarScroll = null!;
    private GridContainer _lmList = null!;
    private Control _lmRouteBody = null!, _lmVacancy = null!;
    private Control _lmFleetPanel = null!, _lmPill = null!, _lmStandbyPanel = null!;
    private GridContainer _lmPickerBar = null!;
    private readonly StyleBoxFlat _lmStopBox = CompactStopBox("12304c", "426586"),
        _lmServedBox = CompactStopBox("154f72", "5fc9f7"), _lmBaseBox = CompactStopBox("155451", "66d6ba");

    private static StyleBoxFlat CompactStopBox(string background, string border)
    {
        var box = Box(background, border);
        box.ContentMarginLeft = box.ContentMarginRight = 4;
        box.ContentMarginTop = box.ContentMarginBottom = 5;
        return box;
    }

    private Button FleetButton(string name, string label, Action click, bool primary = false)
    {
        var button = Button(label, click);
        button.Name = name;
        button.FocusMode = FocusModeEnum.All;
        button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        if (primary)
        {
            button.AddThemeStyleboxOverride("normal", Box("195884", "68c6ff"));
            button.AddThemeStyleboxOverride("hover", Box("246995", "94dfff"));
        }
        return button;
    }

    private static OptionButton FleetChoice(string name, string caption) => new()
    {
        Name = name, AccessibilityName = caption, FitToLongestItem = false, ClipText = true,
        TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        CustomMinimumSize = new(0, 40), SizeFlagsHorizontal = SizeFlags.ExpandFill, FocusMode = FocusModeEnum.All
    };

    private static ScrollContainer FleetScroll(int height = 0) => new()
    {
        CustomMinimumSize = new(0, height), SizeFlagsVertical = SizeFlags.ExpandFill, FollowFocus = true,
        HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
    };

    private void BuildLiftManagement()
    {
        _lmWindow = new DistrictShortcutWindow
        {
            Name = "LiftManagement", Title = "Elevator Management", Borderless = true,
            Exclusive = true, Transient = true, Visible = false, Theme = Theme, Size = new(1160, 838),
            OnShortcut = HandleFleetKey
        };
        var veil = new ColorRect { Color = new("010a18a0"), Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(veil);
        veil.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_lmWindow);
        _managementWindows.Add(_lmWindow);
        _lmWindow.CloseRequested += _lmWindow.Hide;
        _lmWindow.SizeChanged += FitLiftManagement;
        _lmWindow.VisibilityChanged += () =>
        {
            veil.Visible = LiftManagementOpen;
            if (LiftManagementOpen) FitLiftManagement();
            else FinishLiftManagement();
            RefreshOperationsHud();
        };

        var root = Column(12);
        var shell = Surface(root, "091928", 16, 14);
        _lmWindow.AddChild(shell);
        shell.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _lmHeader = new BoxContainer();
        _lmHeader.AddThemeConstantOverride("separation", 8);
        var header = Row(10);
        header.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _lmHeader.AddChild(header);
        header.AddChild(Glyph("lift", 30, "80d5ff"));
        _lmHeading = Heading("Elevator Management", 28);
        _lmHeading.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _lmHeading.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        header.AddChild(_lmHeading);
        var pause = Row();
        pause.AddChild(Glyph("pause", 15, "9ac6e7"));
        pause.AddChild(Text("Paused", 15, Muted));
        header.AddChild(_lmPill = pause);
        var actions = Row(8);
        _lmHeader.AddChild(actions);
        _lmCopy = FleetButton("CopyToAllCars", "Copy to all cars", () => OpenFleetCopy(false), true);
        _lmCopyShaft = FleetButton("CopyToShafts", "Copy to shafts", () => OpenFleetCopy(true), true);
        actions.AddChild(_lmCopy);
        actions.AddChild(_lmCopyShaft);
        _lmClose = FleetButton("Close", "Close  ·  Esc", _lmWindow.Hide);
        _lmClose.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        _lmClose.AutowrapMode = TextServer.AutowrapMode.Off;
        actions.AddChild(_lmClose);
        root.AddChild(_lmHeader);

        _lmScroll = FleetScroll();
        root.AddChild(_lmScroll);
        var content = Column(12);
        content.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _lmScroll.AddChild(content);
        _lmEmpty = Wrap("No elevator banks yet. Choose Build → Transport and drag an elevator between two floors.", 18, Muted);
        content.AddChild(_lmEmpty);
        _lmPickerBar = new GridContainer { Columns = 2 };
        _lmPickerBar.AddThemeConstantOverride("h_separation", 12);
        _lmPickerBar.AddThemeConstantOverride("v_separation", 8);
        _lmCarsTab = FleetButton("Cars", "Cars", () => SwitchFleetTab(false));
        _lmBankTab = FleetButton("ConfigureBank", "Configure bank", () => SwitchFleetTab(true));
        _lmPickerBar.AddChild(FleetModeButtons(_lmCarsTab, _lmBankTab));
        var bankLine = Row(12);
        bankLine.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _lmBanks = FleetChoice("Shafts", "Elevator shaft");
        _lmBanks.ItemSelected += index =>
        {
            if (!FleetLocked && index >= 0) LoadFleet((int)index, null);
        };
        bankLine.AddChild(_lmBanks);
        _lmBankPicker = FleetChoice("Banks", "Elevator bank");
        _lmBankPicker.ItemSelected += index =>
        {
            if (FleetLocked || index < 0) return;
            int id = _lmBankPicker.GetItemId((int)index);
            if (_lmBankId != id) LoadFleet(_lmShafts.FindIndex(e => e.BankId == id), null);
        };
        bankLine.AddChild(_lmBankPicker);
        _lmCash = Text("", 16, new("90ebbf"));
        bankLine.AddChild(_lmCash);
        _lmPickerBar.AddChild(bankLine);
        content.AddChild(_lmPickerBar);

        _lmWorkspace = new GridContainer { Columns = 2, SizeFlagsVertical = SizeFlags.ExpandFill };
        _lmWorkspace.AddThemeConstantOverride("h_separation", 12);
        _lmWorkspace.AddThemeConstantOverride("v_separation", 12);
        content.AddChild(_lmWorkspace);
        BuildFleetList();
        BuildBankSettings();
        BuildFleetStops();

        var coverage = Column(6);
        _lmCoverageText = Wrap("", 15, Ink);
        coverage.AddChild(_lmCoverageText);
        _lmCoverageStrip = Row(2);
        _lmCoverageStrip.CustomMinimumSize = new(0, 10);
        coverage.AddChild(_lmCoverageStrip);
        content.AddChild(_lmCoveragePanel = Surface(coverage, "102338", 13, 10));

        BuildFleetCopyReview(content);
        _lmFoot = new GridContainer { Columns = 2 };
        _lmFoot.AddThemeConstantOverride("h_separation", 14);
        _lmFoot.AddThemeConstantOverride("v_separation", 8);
        _lmNotice = Wrap("", 16, Muted);
        _lmNotice.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _lmNotice.VerticalAlignment = VerticalAlignment.Center;
        _lmFoot.AddChild(_lmNotice);
        var controls = Row(8);
        controls.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        _lmReset = FleetButton("Reset", "Reset", () =>
        {
            if (_lmConfiguringBank) ResetBankDraft();
            else ResetFleetCar();
        });
        _lmApply = FleetButton("Apply", "Apply", SubmitFleetDraft, true);
        _lmCancel = FleetButton("Cancel", "Cancel", CancelFleetAction);
        _lmConfirm = FleetButton("Confirm", "Confirm", () => RunFleetAction(_lmPending), true);
        foreach (var b in new[] { _lmReset, _lmApply, _lmCancel, _lmConfirm })
        {
            b.AutowrapMode = TextServer.AutowrapMode.Off;
            b.CustomMinimumSize = new(94, 40);
            controls.AddChild(b);
        }
        _lmFoot.AddChild(controls);
        root.AddChild(_lmFoot);
    }

    private void BuildFleetList()
    {
        var fleet = Column(9);
        _lmFleetPanel = Surface(fleet, "102338", 13, 12);
        _lmWorkspace.AddChild(_lmFleetPanel);
        fleet.AddChild(Text("CARS IN THIS SHAFT", 14, Accent));
        _lmBankInfo = Wrap("", 16, Ink);
        fleet.AddChild(_lmBankInfo);
        _lmCarScroll = FleetScroll(264);
        _lmList = new GridContainer { Columns = 2 };
        _lmList.AddThemeConstantOverride("h_separation", 6);
        _lmList.AddThemeConstantOverride("v_separation", 6);
        _lmList.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _lmCarScroll.AddChild(_lmList);
        fleet.AddChild(_lmCarScroll);
        BuildFleetHours(fleet);
        _lmActions = new GridContainer { Columns = 2 };
        _lmActions.AddThemeConstantOverride("h_separation", 8);
        _lmAdd = FleetButton("AddCar", "Add car", () => OfferFleetAction(FleetAction.Add));
        _lmRemove = FleetButton("RemoveCar", "Remove car", () => OfferFleetAction(FleetAction.Remove));
        _lmActions.AddChild(_lmAdd);
        _lmActions.AddChild(_lmRemove);
        fleet.AddChild(_lmActions);
        _lmService = FleetButton("CarService", "Suspend car", () => OfferFleetAction(FleetAction.Service));
        fleet.AddChild(_lmService);
        _lmPrice = Wrap("", 14, Muted);
        fleet.AddChild(_lmPrice);
    }

    private void BuildFleetStops()
    {
        var route = Column(8);
        var sheet = Column(8);
        var vacant = Column(12);
        vacant.AddChild(Heading("Empty shaft", 22));
        vacant.AddChild(Wrap("Add a car to restore this shaft’s original stops. Its standby setting will start at Hold position.", 16, Muted));
        sheet.AddChild(_lmVacancy = vacant);
        sheet.AddChild(_lmRouteBody = route);
        route.SizeFlagsVertical = SizeFlags.ExpandFill;
        var routePanel = Surface(sheet, "102338", 14, 12);
        routePanel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _lmWorkspace.AddChild(routePanel);
        var overview = Row(12);
        overview.AddChild(_lmImage = FleetPicture());
        var summary = Column(3);
        summary.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _lmCarTitle = Heading("", 22);
        _lmCarTitle.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _lmRouteInfo = Wrap("", 15, Muted);
        summary.AddChild(_lmCarTitle);
        summary.AddChild(_lmRouteInfo);
        overview.AddChild(summary);
        BuildFleetStopModes(route, overview);
        route.AddChild(_lmBankHeader);

        var tools = Row(8);
        _lmStopCount = Wrap("", 16, Accent);
        _lmStopCount.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        tools.AddChild(_lmStopCount);
        _lmAll = FleetButton("AllFloors", "All floors", () => SetFleetRange(false));
        _lmEnds = FleetButton("Endpoints", "Endpoints", () => SetFleetRange(true));
        foreach (var b in new[] { _lmAll, _lmEnds })
        {
            b.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
            b.AutowrapMode = TextServer.AutowrapMode.Off;
            tools.AddChild(b);
        }
        route.AddChild(tools);
        _lmGridScroll = FleetScroll(174);
        _lmGrid = new GridContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _lmGrid.Resized += FitFleetGrid;
        _lmGrid.AddThemeConstantOverride("h_separation", 6);
        _lmGrid.AddThemeConstantOverride("v_separation", 6);
        _lmGridScroll.AddChild(_lmGrid);
        route.AddChild(_lmGridScroll);
        var standby = Column(8);
        route.AddChild(_lmStandbyPanel = standby);
        standby.AddChild(Wrap("●  Served      S  Standby      Unmarked  Bypassed", 14, Accent));
        BuildFleetStandby(standby);
        _lmHelp = Wrap("", 14, Muted);
        standby.AddChild(_lmHelp);
        route.AddChild(_lmBankEquipment);
    }

    private static TextureRect FleetPicture() => new()
    {
        CustomMinimumSize = new(115, 58), TextureFilter = TextureFilterEnum.Nearest,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize
    };

    private void FitLiftManagement()
    {
        if (!LiftManagementOpen || _lmWorkspace == null) return;
        var width = _lmWindow.Size.X / _lmWindow.ContentScaleFactor;
        float unit = width / UiTextFactor;
        _lmWorkspace.Columns = unit < 920 ? 1 : 2;
        _lmPickerBar.Columns = unit < 720 ? 1 : 2;
        _lmList.Columns = unit < 430 ? 1 : 2;
        _lmBankPanel.CustomMinimumSize = _lmFleetPanel.CustomMinimumSize = new(_lmWorkspace.Columns == 1 ? 0 : 418 * UiTextFactor, 0);
        _lmFoot.Columns = unit < 670 ? 1 : 2;
        _lmActions.Columns = unit < 330 ? 1 : 2;
        _lmCash.Visible = unit >= 560;
        bool reviewing = _lmCopyReview.Visible;
        _lmHeader.Vertical = unit < 675 && !reviewing && !_lmConfiguringBank;
        _lmPill.Visible = unit >= 880 || reviewing && unit >= 540;
        _lmCopy.Text = unit < 420 ? "Copy to cars" : "Copy to all cars";
        _lmCopy.AccessibilityName = "Copy to all cars";
        _lmCopyShaft.AccessibilityName = "Copy to shafts";
        _lmCopy.AutowrapMode = _lmCopyShaft.AutowrapMode = _lmHeader.Vertical
            ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off;
        _lmServiceHours.Columns = unit < 430 ? 2 : 4;
        FitFleetCopy();
        _lmClose.Text = reviewing || unit < 775 ? "Close" : "Close  ·  Esc";
        _lmHeading.Text = reviewing && _lmAcrossShafts ? "Copy to shafts" :
            unit < 395 || unit is >= 675 and < 760 ? "Elevators" : "Elevator Management";
        _lmBankImage.Visible = _lmImage.Visible = unit >= 440;
        FitFleetStandby();
        FitFleetGrid();
    }

    private void FitFleetGrid()
    {
        if (_lmGrid == null) return;
        int columns = Math.Clamp((int)((_lmGrid.Size.X + 6) / (73 * UiTextFactor + 6)), 1, 10);
        if (_lmGrid.Columns != columns) _lmGrid.Columns = columns;
    }
}
