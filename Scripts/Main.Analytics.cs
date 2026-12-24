using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using System.Globalization;

namespace VerticalDistrict.Game;

public partial class Main
{
    private static readonly string[] AnalyticsTabs = ["Overview", "Traffic", "Satisfaction", "Utilities", "Finance", "Dining", "Services", "Offices", "Hotel"];
    private static readonly int[] PeriodDays = [0, 1, 7, 30];
    private static readonly string[] PeriodLabels = ["Today so far", "Previous day", "Last 7 full days", "Last 30 full days"];
    private PanelContainer _analyticsPanel = null!;
    private Control _analyticsSidebar = null!, _analyticsProperty = null!, _analyticsFloat = null!;
    private VBoxContainer _analyticsHeader = null!, _analyticsBody = null!;
    private ScrollContainer _analyticsScroll = null!;
    private AnalyticsScope _scope = new();
    private AnalyticsScope? _returnScope;
    private TowerReport _report = null!;
    private string _analyticsTab = "Overview";
    private bool _analyticsExpanded, _allFloors, _editCards;
    private readonly HashSet<string> _hiddenCards = new();
    public int? AnalyticsLevel => AnalyticsOpen && _analyticsTab is not ("Dining" or "Services" or "Offices" or "Hotel") ? (_analyticsTab == "Overview" ? _expandedFloor : null) ?? _scope.Floor : null;
    private int? _expandedFloor;
    private int _floorOrder, _floorSeverity, _alertSeverity, _alertTopic, _overviewScroll, _transactionPage, _roomPage;
    private string? _investigating;
    private int _analyticsStamp, _analyticsRevision;
    private double _analyticsElapsed;
    private readonly Dictionary<string,Control> _analyticsControls = new();
    private bool AnalyticsOpen => _analyticsPanel?.Visible == true;
    public bool AnalyticsFocused => AnalyticsOpen && GetViewport().GuiGetFocusOwner() is { } focus && _analyticsPanel.IsAncestorOf(focus);
    private string PeriodLabel => PeriodLabels[Array.IndexOf(PeriodDays, _scope.Days)];
    private long? _analyticsFinanceRoom;
    private string ScopeName => _analyticsTab is "Offices" or "Hotel" ? "Tower" : _analyticsTab is "Dining" or "Services" ? "Today" : (_scope.Floor is int f ? "Floor " + FloorName(f) : "Tower")
        + (_scope.Model is string model ? " · " + UseName(model) : "")
        + (_analyticsTab == "Finance" && _analyticsFinanceRoom is long id ? " · #" + id : "");
    private static string UseName(string? model) => model switch
    {
        null => "Structure", "PublicService" => "Public services", "Home" => "Rental", "Terminal" => "Transit", "Advertising" => "Ads", _ => model
    };
    private static string Score(double? number, string unit = "") =>
        number.HasValue ? number.Value.ToString("N1", CultureInfo.InvariantCulture) + unit : "—";

    private void BuildAnalytics(Control stage, Control sidebar, Control property, Control floating)
    {
        _analyticsSidebar = sidebar; _analyticsProperty = property; _analyticsFloat = floating;
        var root = Column(8);
        _analyticsHeader = Column(6);
        root.AddChild(_analyticsHeader);
        _analyticsScroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = SizeFlags.ExpandFill, FollowFocus = true,
            MouseForcePassScrollEvents = false
        };
        EnableReportScrolling(_analyticsScroll);
        _analyticsBody = Column(8);
        _analyticsBody.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _analyticsScroll.AddChild(_analyticsBody);
        root.AddChild(_analyticsScroll);
        _analyticsPanel = Surface(root, "09192d", 13, 10);
        _analyticsPanel.Name = "Analytics";
        _analyticsPanel.MouseFilter = MouseFilterEnum.Stop;
        _analyticsPanel.MouseForcePassScrollEvents = false;
        _analyticsPanel.Hide();
        stage.AddChild(_analyticsPanel);
        _analyticsPanel.SetAnchorsPreset(LayoutPreset.RightWide);
        _analyticsPanel.GrowHorizontal = GrowDirection.Begin;
        _analyticsPanel.OffsetRight = -8;
        _analyticsPanel.OffsetTop = 13;
        _analyticsPanel.OffsetBottom = -5;
    }

    private void ResetAnalytics()
    {
        CloseAnalytics();
        _scope = new(); _returnScope = null; _investigating = null; _diningRoom = null;
        _analyticsTab = "Overview";
        _allFloors = _analyticsExpanded = false; _expandedFloor = null;
        _floorOrder = _floorSeverity = _alertSeverity = _alertTopic = _overviewScroll = _transactionPage = _roomPage = 0;
    }

    private void ToggleAnalytics()
    {
        if (AnalyticsOpen) CloseAnalytics(); else OpenAnalytics();
    }

    private void OpenAnalytics(bool alerts = false)
    {
        SetTool("select");
        if (Managing) SuspendManageForReport();
        _finderPanel.Hide();
        _analyticsProperty.Hide();
        _analyticsPanel.Show();
        if (Managing) LayoutManage(); else FitAdaptiveHud();
        Canvas.SetHudBounds(_analyticsSidebar, _analyticsPanel, _analyticsFloat);
        if (alerts)
        {
            _analyticsFinanceRoom = null;
            _analyticsTab = "Overview"; _scope = new(Days: _scope.Days); _returnScope = null;
            _alertSeverity = _alertTopic = 0; _investigating = null;
        }
        RenderAnalytics(alerts ? 0 : _analyticsTab == "Overview" ? _overviewScroll : 0, alerts ? "alerts" : null);
        _analyticsControls["tab-" + _analyticsTab].GrabFocus();
    }

    private void CloseAnalytics()
    {
        if (!AnalyticsOpen) return;
        if (_analyticsTab == "Overview") _overviewScroll = _analyticsScroll.ScrollVertical;
        _editCards = false;
        _analyticsPanel.Hide();
        _analyticsProperty.Show();
        Canvas.SetHudBounds(_analyticsSidebar, _analyticsProperty, _analyticsFloat);
        _analyticsControls.Clear();
        Clear(_analyticsBody); Clear(_analyticsHeader);
        _report = null!;
        _analyticsFinanceRoom = null;
        if (Managing) ResumeManageAfterReport(); else FitAdaptiveHud();
    }

    private int AnalyticsStamp()
    {
        var stamp = new HashCode();
        stamp.Add(Session.Tick); stamp.Add(World.TopologyVersion); stamp.Add(Session.Transport.TopologyVersion);
        stamp.Add(World.Ledger.Count); stamp.Add(_interfaceTextSize); stamp.Add(UiSize); stamp.Add(Overlay);
        if (_runner.Speed == 0 || _draftWorld != null)
            foreach (var operation in Session.Operations) stamp.Add(operation);
        return stamp.ToHashCode();
    }

    private void TickAnalytics(double delta)
    {
        if (!AnalyticsOpen || (_analyticsElapsed += delta) < 1) return;
        if (Input.IsMouseButtonPressed(MouseButton.Left) ||
            _analyticsControls.Values.OfType<OptionButton>().Any(x => x.GetPopup().Visible)) return;
        _analyticsElapsed = 0;
        if (_analyticsStamp != AnalyticsStamp()) RenderAnalytics();
    }

    private void SwitchAnalytics(string tab, AnalyticsAlert? alert = null)
    {
        _utilityReportRoom = alert?.RoomId;
        if (tab == "Utilities" && alert?.RoomId is long target && Session.UtilityInfo(target) is { } report)
        {
            ClearEntitySelection();
            SelectedId = target;
            UtilityOverlay = UtilitySystems.Contains(report.Group) ? report.Group : "All";
            SelectView("Utilities");
        }
        if (_analyticsTab == "Overview") _overviewScroll = _analyticsScroll.ScrollVertical;
        if (alert != null)
        {
            _returnScope = _scope;
            _analyticsFinanceRoom = null;
            _scope = _scope with { Floor = alert.Floor, Model = alert.Model };
        }
        else if (tab == "Overview" && _returnScope != null)
        {
            _scope = _returnScope with { Days = _scope.Days };
            _returnScope = null;
        }
        _editCards = false;
        _analyticsTab = tab; _investigating = alert?.Id;
        _transactionPage = _roomPage = 0;
        RenderAnalytics(tab == "Overview" ? _overviewScroll : 0);
        _analyticsControls["tab-" + tab].GrabFocus();
    }

    private void FilterAnalytics(AnalyticsScope scope)
    {
        _utilityReportRoom = null;
        if (scope.Floor != _scope.Floor || scope.Model != _scope.Model)
        {
            _analyticsFinanceRoom = null;
            _expandedFloor = null;
            _returnScope = null; _investigating = null;
        }
        _scope = scope; _transactionPage = _roomPage = _overviewScroll = 0;
        RenderAnalytics(0);
    }

    private void RenderAnalytics(int? position = null, string? anchor = null)
    {
        if (!AnalyticsOpen) return;
        int revision = ++_analyticsRevision, scroll = position ?? _analyticsScroll.ScrollVertical;
        int horizontal = position.HasValue ? 0 : _analyticsScroll.ScrollHorizontal;
        var focus = GetViewport().GuiGetFocusOwner();
        var key = focus == null ? null : _analyticsControls.FirstOrDefault(e => e.Value == focus).Key;
        var chartIndex = (focus as AnalyticsChart)?.CursorIndex;
        _analyticsControls.Clear();
        Clear(_analyticsHeader); Clear(_analyticsBody);
        _analyticsElapsed = 0; _analyticsStamp = AnalyticsStamp();
        _report = Session.ReadAnalytics(_scope,_analyticsTab == "Finance" ? _analyticsFinanceRoom : null);
        RefreshOperationsHud();
        float available = UiSize.X - 20 - (_analyticsSidebar.Visible ? _analyticsSidebar.OffsetRight : 0);
        float width = Math.Min(available, _analyticsExpanded || NarrowReports
            ? 1030 : 606 + Math.Max(0, _interfaceTextSize - 15) * 43);
        _analyticsPanel.OffsetLeft = -(width + 8);
        AnalyticsHeader();
        if (_analyticsTab == "Overview") AnalyticsOverview();
        else if (_analyticsTab == "Dining") DiningDetails();
        else if (_analyticsTab == "Services") ServicesDetails();
        else if (_analyticsTab == "Offices") OfficesDetails();
        else if (_analyticsTab == "Hotel") HotelDetails();
        else AnalyticsDetails();
        if (key != null && _analyticsControls.TryGetValue(key, out var replacement))
        {
            if (replacement is AnalyticsChart chart && chartIndex.HasValue) chart.CursorIndex = chartIndex.Value;
            replacement.GrabFocus();
        }
        Callable.From(() =>
        {
            if (!AnalyticsOpen || revision != _analyticsRevision) return;
            _analyticsScroll.ScrollHorizontal = horizontal;
            _analyticsScroll.ScrollVertical = anchor != null && _analyticsControls.TryGetValue(anchor, out var target)
                ? Mathf.RoundToInt((target.GlobalPosition.Y - _analyticsBody.GlobalPosition.Y) / UiScale) : scroll;
            if (anchor == null && GetViewport().GuiGetFocusOwner() is { } current && _analyticsBody.IsAncestorOf(current))
                _analyticsScroll.EnsureControlVisible(current);
        }).CallDeferred();
    }

    private Button AnalyticsAction(string key, string label, Action action, string hint = "", bool selected = false)
    {
        var button = Button(label, action, hint);
        button.FocusMode = FocusModeEnum.All;
        button.CustomMinimumSize = new(0, 30);
        var style = Box(selected ? "193c60" : "112943", selected ? "438cc0" : "284868", 2);
        style.ContentMarginTop = style.ContentMarginBottom = 4;
        style.ContentMarginLeft = style.ContentMarginRight = 8;
        if (selected)
        {
            style.BorderWidthBottom = 3; style.BorderColor = Accent;
            button.AddThemeColorOverride("font_color", Accent);
        }
        button.AddThemeStyleboxOverride("normal", style);
        var focus = Box("00000000","ffc667",2);
        focus.BorderWidthTop = focus.BorderWidthLeft = focus.BorderWidthRight = 2;
        focus.BorderWidthBottom = selected ? 4 : 2;
        button.AddThemeStyleboxOverride("focus",focus);
        _analyticsControls[key] = button;
        return button;
    }

    private OptionButton AnalyticsPicker(string key, string[] items, int selected, Action<int> action, string hint)
    {
        var picker = new OptionButton { FocusMode = FocusModeEnum.All, SizeFlagsHorizontal = SizeFlags.ExpandFill,
            FitToLongestItem = false, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
        foreach (var item in items) picker.AddItem(item);
        picker.Select(Math.Max(0, selected));
        picker.ItemSelected += i => action((int)i);
        DistrictHints.Set(picker, hint);
        _analyticsControls[key] = picker;
        return picker;
    }

    private void AnalyticsHeader()
    {
        var title = Row(9);
        title.AddChild(Glyph("chart", 27, "60e0ff"));
        title.AddChild(Heading("Analytics", 30));
        if (CompactReport) _analyticsBody.AddChild(Wrap(ScopeName, 15, Accent));
        else title.AddChild(Text(ScopeName, 15, Accent));
        title.AddChild(Space());
        if (!CompactReport && (ScopeName.Length < 14 || _analyticsExpanded))
            title.AddChild(Text($"D{Session.Day}   {Session.Hour:00}:{Session.Minute:00}", 15, Muted));
        if (_analyticsTab == "Overview")
            title.AddChild(AnalyticsAction("cards",_editCards ? "Done" : "Cards",() =>
            {
                _editCards = !_editCards;
                RenderAnalytics(0);
            }, "Choose summary cards for this play session",_editCards));
        if (!NarrowReports) title.AddChild(AnalyticsAction("expand", _analyticsExpanded ? "Dock" : "Expand",
            () => { _analyticsExpanded = !_analyticsExpanded; RenderAnalytics(); }, "Toggle expanded view"));
        title.AddChild(AnalyticsAction("close", Managing ? "‹ Manage" : " × ", CloseAnalytics, "Close Analytics  ·  Esc"));
        _analyticsHeader.AddChild(title);
        if (_analyticsTab is not ("Dining" or "Services" or "Offices" or "Hotel")) AnalyticsFilters();
        Container tabs = CompactReport || _interfaceTextSize >= 21
            ? new GridContainer { Columns = 5 } : Row(2);
        foreach (var tab in AnalyticsTabs)
        {
            var button = AnalyticsAction("tab-" + tab, tab, () => SwitchAnalytics(tab), selected: _analyticsTab == tab);
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            button.CustomMinimumSize = new(0,36);
            if (button.GetThemeStylebox("normal") is StyleBoxFlat style)
                style.ContentMarginLeft = style.ContentMarginRight = 4;
            button.AddThemeFontSizeOverride("font_size", 14);
            tabs.AddChild(button);
        }
        _analyticsHeader.AddChild(tabs);
    }

    private void AnalyticsFilters()
    {
        var filters = Row(5);
        var floors = World.Floors.Cast<int?>().Append(_scope.Floor).Distinct().OrderByDescending(x => x)
            .Where(x => x != null).Prepend(null).ToArray();
        filters.AddChild(AnalyticsPicker("floor", floors.Select(f => f.HasValue ? "Floor " + FloorName(f.Value) : "Whole tower").ToArray(),
            Array.IndexOf(floors,_scope.Floor), i => FilterAnalytics(_scope with { Floor = floors[i] }), "Floor scope · boarding floor for traffic"));
        filters.AddChild(AnalyticsPicker("period", PeriodLabels, Array.IndexOf(PeriodDays,_scope.Days),
            i => FilterAnalytics(_scope with { Days = PeriodDays[i] }), "Simulation days · current readings stay live"));
        var models = _rules.Businesses.Select(r => r.Model).Distinct().OrderBy(UseName).Cast<string?>().Prepend(null).ToArray();
        filters.AddChild(AnalyticsPicker("model", models.Select(m => m == null ? "All categories" : UseName(m)).ToArray(),
            Array.IndexOf(models,_scope.Model), i => FilterAnalytics(_scope with { Model = models[i] }), "Facility category · journey purpose for traffic"));
        (CompactReport ? _analyticsBody : _analyticsHeader).AddChild(filters);
    }
}
