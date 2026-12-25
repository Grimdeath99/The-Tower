using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using System.Globalization;

namespace VerticalDistrict.Game;

public partial class Main
{
    private const string Green = "70edbd", Blue = "73c6ff", Gold = "ffda80", Lilac = "bda5ff", Aqua = "59e3eb", Peach = "ffbe9d";
    private static Color IssueColor(int level) => new(level switch { 2 => "ff928b", 1 => "ffd080", _ => Green });
    private static string RatioName(string? model) => model switch
    {
        "Office" => "Office leases", "Home" => "Rental leases", "Hotel" => "Hotel rooms", "Condo" => "Condos sold", _ => "Occupancy"
    };

    private record MetricCard(string Title, string Icon, string Color, string Value, string When, string Note,
        string Destination, string Hint, IReadOnlyList<AnalyticsPoint>? Points = null);

    private IEnumerable<MetricCard> OverviewCards()
    {
        var money = _report.Finance;
        var basis = money.PreviousProfitMinor;
        var result = money.OperatingProfitMinor;
        string comparison = basis switch
        {
            null => "No prior period",
            0 => result == 0 ? "Zero baseline" : "New activity",
            _ => TowerReport.RelativeChange(result,basis.Value)!.Value.ToString("+0.#;-0.#;0",CultureInfo.InvariantCulture)
                + "% vs prior"
        };
        yield return new("Operating result","dollar",Green, money.Available ? ShortCash(result) : "—",
            PeriodLabel, money.Available ? comparison : "No history", "Finance",
            money.Available ? FinanceMoney(result) + " · Income less operating expenses. Comparisons use matching elapsed time and the absolute prior result."
                : money.Coverage, money.Trend);
        var inventory = _report.Inventory.FirstOrDefault(r => r.Total > 0) ?? _report.Inventory.FirstOrDefault();
        yield return new(RatioName(inventory?.Model), "people",Blue,Score(inventory?.Percent,"%"),
            inventory == null ? "Current" : $"Current · {inventory.Occupied:N0} / {inventory.Total:N0}",
            inventory?.Model switch { "Office" => "Leased offices", "Home" => "Rented homes",
                "Condo" => "Owned units", "Hotel" => $"{inventory.Ready} ready", _ => "Not applicable" },
            "Satisfaction", "Current eligible units. See Satisfaction for all categories and inventory definitions.");
        var lift = _report.Traffic;
        yield return new("Elevator wait","lift",Peach,Score(lift.AverageWait," s"),PeriodLabel,
            !lift.Available ? "No history" : lift.Samples == 0 ? "No boardings" : $"{lift.Samples:N0} boarded",
            "Traffic","Mean completed wait, from joining a queue to boarding. " + lift.Coverage, lift.Series);
        var c = _report.Conditions;
        yield return new("Satisfaction","smile",Aqua,Score(c.Satisfaction," /100"), "Current · rooms",
            c.Rooms.Length == 0 ? "No rooms" : $"{c.Rooms.Length:N0} scored", "Satisfaction",
            "Mean score of room experiences. The sparkline shows observed scores during the selected period.", c.SatisfactionTrend);
        var load = TowerReport.Load(c.Served,c.Demand);
        yield return new("Utility coverage", "bolt",Gold,Score(load,"%"),
            $"Current · {c.Served} / {c.Demand}",
            c.Demand > c.Served ? $"{c.Demand - c.Served} unserved" : c.Demand == 0 ? "No demand" : "All supplied",
            "Utilities","Supplied rooms / rooms requiring service.");
        yield return new("Noise index","noise",Lilac,Score(c.Noise," /24"),"Current · exposure",
            c.Noise == null ? "No sensitive rooms" : $"{c.Rooms.Count(r => r.Noise.HasValue)} sensitive rooms","Utilities",
            "Mean disturbance in homes, condos and hotel rooms. Higher means noisier.");
    }

    private static string ShortCash(long amount)
    {
        decimal value = Math.Abs(amount / 100m);
        return (amount < 0 ? "−$" : "$") + (value switch
        {
            >= 1000000000 => (value / 1000000000).ToString("0.##", CultureInfo.InvariantCulture) + "B",
            >= 1000000 => (value / 1000000).ToString("0.##", CultureInfo.InvariantCulture) + "M",
            >= 10000 => (value / 1000).ToString("0.##", CultureInfo.InvariantCulture) + "k",
            _ => value.ToString(value % 1 == 0 ? "N0" : "N2", CultureInfo.InvariantCulture)
        });
    }

    // Built-in buttons handle gamepad / keyboard activation and pointer capture for the full row.
    private static void ButtonContent(Button button, Control content, int x, int y)
    {
        static void Ignore(Control child)
        {
            child.MouseFilter = MouseFilterEnum.Ignore;
            foreach (var node in child.GetChildren().OfType<Control>()) Ignore(node);
        }
        Ignore(content);
        button.AddChild(content);
        content.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        content.OffsetLeft = x; content.OffsetTop = y; content.OffsetRight = -x; content.OffsetBottom = -y;
    }

    private void AnalyticsOverview()
    {
        if (_editCards)
        {
            var choices = new GridContainer { Columns = CompactReport ? 2 : 3 };
            choices.AddThemeConstantOverride("h_separation",5);
            foreach (var card in OverviewCards())
            {
                var visible = !_hiddenCards.Contains(card.Icon);
                var toggle = AnalyticsAction("choose-" + card.Icon, (visible ? "− " : "+ ") + card.Title,
                    () =>
                    {
                        if (visible) _hiddenCards.Add(card.Icon); else _hiddenCards.Remove(card.Icon);
                        RenderAnalytics(0);
                    }, visible ? "Hide this card" : "Show this card",visible);
                toggle.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                choices.AddChild(toggle);
            }
            _analyticsBody.AddChild(Text("Choose visible cards for this play session",15,Accent));
            _analyticsBody.AddChild(choices);
        }
        var grid = new GridContainer { Columns = CompactReport ? 1 : 3 };
        grid.AddThemeConstantOverride("h_separation",7); grid.AddThemeConstantOverride("v_separation",7);
        foreach (var card in OverviewCards().Where(c => !_hiddenCards.Contains(c.Icon)))
        {
            var tone = new Color(card.Color);
            var button = AnalyticsAction("metric-" + card.Icon, "", () => SwitchAnalytics(card.Destination), card.Hint);
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            button.CustomMinimumSize = new(0, ScaledTextSize(CompactReport ? 92 : 106));
            var style = Box("0f233a","254562",2);
            style.BgColor = style.BgColor.Lerp(tone,.035f);
            style.BorderColor = style.BorderColor.Lerp(tone,.23f);
            button.AddThemeStyleboxOverride("normal",style);
            var stack = Column(0);
            var name = Row(7); name.AddChild(Glyph(card.Icon,ScaledTextSize(19),card.Color));
            name.AddChild(Text(card.Title,15,tone)); stack.AddChild(name);
            var value = Row(3);
            value.AddChild(Heading(card.Value,30));
            if (card.Points != null && card.Points.Count(p => p.Value.HasValue) >= 2)
                value.AddChild(new AnalyticsChart().Configure(card.Points,"",card.Color,_interfaceTextSize,true));
            stack.AddChild(value);
            BoxContainer caption = CompactReport ? Row(12) : Column(0);
            caption.AddChild(Text(card.When,14,Ink));
            var noteColor = Muted;
            if (card.Icon == "dollar" && _report.Finance.PreviousProfitMinor is long prior)
                noteColor = _report.Finance.OperatingProfitMinor.CompareTo(prior) switch
                    { 1 => new Color(Green), -1 => new Color("ffac98"), _ => Muted };
            if (card.Icon == "bolt" && _report.Conditions.Demand > _report.Conditions.Served)
                noteColor = IssueColor(2);
            caption.AddChild(Text(card.Note,14,noteColor));
            stack.AddChild(caption);
            ButtonContent(button,stack,10,7);
            grid.AddChild(button);
        }
        if (grid.GetChildCount() != 0) _analyticsBody.AddChild(grid); else grid.Free();
        FloorTable();
        AnalyticsAlertsList();
    }

    private FloorPerformance[] SortedFloors()
    {
        var floors = _report.Floors.Where(r => _floorSeverity switch
        { 1 => r.Severity > 0, 2 => r.Severity == 2, 3 => r.Severity == 0, _ => true });
        return (_floorOrder switch
        {
            1 => floors.OrderByDescending(r => r.Severity),
            2 => floors.OrderBy(r => r.Inventory?.Percent ?? double.MaxValue),
            3 => floors.OrderByDescending(r => r.AverageWait),
            4 => floors.OrderBy(r => r.Satisfaction ?? double.MaxValue),
            _ => floors.OrderByDescending(r => r.Floor)
        }).ThenByDescending(r => r.Floor).ToArray();
    }

    private void FloorTable()
    {
        RequestFloorReport();
        var floors = SortedFloors();
        int limit = _allFloors ? floors.Length : Math.Min(floors.Length, _analyticsExpanded ? 7 : 4);
        var head = Row();
        head.AddChild(Heading("Floor performance",24)); head.AddChild(Space());
        head.AddChild(Text($"Showing {limit} of {floors.Length}",14,Muted));
        if (_allFloors || floors.Length > limit)
            head.AddChild(AnalyticsAction("all-floors",_allFloors ? "Show fewer" : "All floors",
                () => { _allFloors = !_allFloors; RenderAnalytics(); }));
        _analyticsBody.AddChild(head);
        var filters = Row(5);
        filters.AddChild(AnalyticsPicker("sort",["Highest floor","Severity first","Lowest occupancy","Longest wait","Lowest score"],_floorOrder,
            i => { _floorOrder = i; RenderAnalytics(); }, "Sort floors · basements follow ground level"));
        filters.AddChild(AnalyticsPicker("severity",["Any status","With issues","Critical","Clear"],_floorSeverity,
            i => { _floorSeverity = i; RenderAnalytics(); },"Filter by most severe open issue"));
        filters.AddChild(Text("View · " + (Overlay == "None" ? "All" : Overlay),14,Accent));
        _analyticsBody.AddChild(filters);
        var table = Column(2);
        table.AddChild(FloorCells(null));
        foreach (var floor in floors.Take(limit))
        {
            var open = _expandedFloor == floor.Floor;
            var button = AnalyticsAction("row-" + floor.Floor, "", () =>
            {
                _expandedFloor = open ? null : floor.Floor;
                RenderAnalytics();
            }, "Floor " + FloorName(floor.Floor) + " · " + floor.Reason + ". Select to inspect rooms.",open);
            button.CustomMinimumSize = new(0,ScaledTextSize(CompactReport ? 57 : 31));
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            ButtonContent(button,FloorCells(floor),6,1);
            table.AddChild(button);
            if (open) ExpandedFloor(table,floor);
        }
        if (floors.Length == 0) table.AddChild(Text("No constructed floors match these filters.",15, Muted));
        _analyticsBody.AddChild(table);
        AddFloorSummary(_analyticsBody,"floor-totals");
        RefreshFloorLabels();
        _analyticsBody.AddChild(Wrap("Wait and gross revenue use the selected period. Places count people using room capacity. Occupancy in the table tracks eligible units. A dash means no sample or no comparable inventory.",14,Muted));
    }

    private Control FloorCells(FloorPerformance? row)
    {
        bool header = row == null;
        var cells = Row(5);
        var measures = CompactReport ? Row(5) : cells;
        void Cell(string title, string? content, float width, Color color, double? fraction = null, bool numeric = false)
        {
            var stack = Column(1);
            stack.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            stack.SizeFlagsStretchRatio = width;
            stack.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var label = Text(header ? title : content ?? "—",14,header ? Muted : color);
            label.HorizontalAlignment = numeric ? HorizontalAlignment.Center : HorizontalAlignment.Left;
            label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            stack.AddChild(label);
            if (fraction.HasValue)
            {
                var bar = new ProgressBar { ShowPercentage = false, Value = fraction.Value, CustomMinimumSize = new(0,3) };
                bar.AddThemeStyleboxOverride("background",new StyleBoxFlat { BgColor = new("254462") });
                bar.AddThemeStyleboxOverride("fill",new StyleBoxFlat { BgColor = color });
                stack.AddChild(bar);
            }
            (numeric ? measures : cells).AddChild(stack);
        }
        Cell("Floor",row == null ? null : (_expandedFloor == row.Floor ? "− " : "+ ") + FloorName(row.Floor),55,Accent);
        Cell("Use",UseName(row?.Model),85,Ink);
        Cell("Occupancy",Score(row?.Inventory?.Percent,"%"),104,new(Blue),row?.Inventory?.Percent,true);
        Cell("Avg wait",Score(row?.AverageWait," s"),84,new(Peach),null,true);
        Cell("Satisfaction",Score(row?.Satisfaction," /100"),108,new(Aqua),row?.Satisfaction,true);
        Cell("Status",row == null ? null : row.Severity == 0 ? "No issues" : row.Severity == 2 ? "! Critical" : "! Warning",
            145,IssueColor(row?.Severity ?? 0));
        Control content = cells;
        if (CompactReport)
        {
            var stacked = Column(1);
            stacked.AddChild(cells);
            stacked.AddChild(measures);
            content = stacked;
        }
        if (header) return Surface(content,"112942",5,3);
        return content;
    }

    private void ExpandedFloor(VBoxContainer table, FloorPerformance floor)
    {
        var body = Column(4);
        var line = Row();
        line.AddChild(Heading("Floor " + FloorName(floor.Floor),22));
        line.AddChild(Text($"{floor.Waiting} waiting now",14,Muted)); line.AddChild(Space());
        line.AddChild(AnalyticsAction("scope-floor","Filter", () => FilterAnalytics(_scope with { Floor = floor.Floor })));
        line.AddChild(AnalyticsAction("locate-floor","Locate", () => FocusLevel(floor.Floor)));
        body.AddChild(line);
        AddFloorSummary(body,"floor-summary");
        body.AddChild(Wrap(floor.Reason + " · " + (floor.Inventory is { Total: > 0 } inventory
            ? $"{inventory.Occupied} of {inventory.Total} eligible units"
            : floor.Model == "Mixed" ? "Mixed inventory. Filter by category for unit counts." : "No eligible units."),15,IssueColor(floor.Severity)));
        foreach (var group in floor.Rooms.GroupBy(r => r.Model))
        {
            body.AddChild(Text($"{UseName(group.Key)} · {group.Count()} rooms",14,Accent));
            foreach (var room in group)
                AddRoomLine(body,room.RoomId,$"Score {room.Satisfaction}/100  ·  {(room.Supplied ? "Supplied" : "No utilities")}", "level");
        }
        table.AddChild(Surface(body,"0f2136",10,7));
    }

    private void FocusLevel(int floor)
    {
        var mask = World.FloorMask(floor);
        if (mask.IsZero) return;
        int x = World.Rooms.FirstOrDefault(r => r.Floor == floor)?.X ?? ConstructionWorld.FirstBay(mask);
        if (NarrowReports) CloseAnalytics();
        float center = NarrowReports ? Canvas.Size.X * .5f
            : (_analyticsSidebar.Position.X + _analyticsSidebar.Size.X + _analyticsPanel.Position.X) * UiScale / 2;
        Canvas.Pan(new Vector2(center,Canvas.Size.Y * .5f) - Canvas.CellCenter(x,floor));
    }

    private AnalyticsAlert[] VisibleIssues() => _report.Conditions.Alerts.Where(a =>
        (_alertSeverity == 0 || a.Severity == (_alertSeverity == 1 ? "Critical" : "Warning")) &&
        (_alertTopic == 0 || a.Tab == AnalyticsTabs[_alertTopic])).ToArray();

    private void AnalyticsAlertsList()
    {
        var issues = VisibleIssues();
        var header = Row();
        header.AddChild(Glyph(issues.Length > 0 ? "bell-active" : "bell", 20, issues.Length > 0 ? "ffad90" : Blue));
        header.AddChild(Heading("Alerts & insights",23));
        header.AddChild(Text(issues.Length + " active",15,issues.Length > 0 ? new Color("ffad90") : Muted));
        header.AddChild(Space());
        var controls = CompactReport ? Row(8) : header;
        controls.AddChild(AnalyticsPicker("alert-severity",["All levels","Critical","Warning"],_alertSeverity,
            i => { _alertSeverity = i; RenderAnalytics(anchor:"alerts"); }, "Filter active issues by severity"));
        controls.AddChild(AnalyticsPicker("alert-topic",["All topics","Traffic","Satisfaction","Utilities"],_alertTopic,
            i => { _alertTopic = i; RenderAnalytics(anchor:"alerts"); }, "Filter active issues by topic"));
        _analyticsControls["alerts"] = header;
        _analyticsBody.AddChild(header);
        if (CompactReport) _analyticsBody.AddChild(controls);
        if (Session.NextRoomRenewal() is { } next)
        {
            var renewal = AnalyticsAction("renewal", OfferNotice(next), () => OpenPricing(next.RoomId));
            renewal.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _analyticsBody.AddChild(renewal);
        }
        if (issues.Length == 0) _analyticsBody.AddChild(Text("No active issues in this selection.",15,Muted));
        foreach (var issue in issues) AlertLine(issue,false);
    }

    private void AlertLine(AnalyticsAlert issue, bool detail)
    {
        var body = Column(4);
        var color = IssueColor(issue.Severity == "Critical" ? 2 : 1);
        string entity = issue.RoomId is long id ? FinanceRoomName(id, currentTenant: false)
            : $"Bank {issue.BankId} · floor {FloorName(issue.Floor ?? 0)}";
        body.AddChild(Wrap($"!  {issue.Severity}  ·  {issue.Condition}  ·  {entity}",15,color));
        body.AddChild(Wrap(issue.Evidence,15,Ink));
        var actions = Row();
        actions.AddChild(Text("Active since " + ClockAt(issue.FirstTick),14,Muted)); actions.AddChild(Space());
        if (!detail) actions.AddChild(AnalyticsAction("investigate-" + issue.Id,"Investigate",() => SwitchAnalytics(issue.Tab,issue)));
        if (issue.RoomId is long room) RoomActions(actions,room,"alert-" + issue.Id);
        else if (issue.BankId is int bank) BankActions(actions,bank,"alert-" + issue.Id);
        body.AddChild(actions);
        _analyticsBody.AddChild(Surface(body,"102139",9,6));
    }

    private void AddRoomLine(VBoxContainer parent,long room,string note,string key)
    {
        var line = Row();
        var label = Wrap(FinanceRoomName(room) + "\n" + note,14);
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        line.AddChild(label);
        RoomActions(line,room,key + "-" + room);
        parent.AddChild(line);
    }

    private void RoomActions(HBoxContainer actions, long id, string key)
    {
        actions.AddChild(AnalyticsAction("inspect-" + key,"Inspect",() =>
        {
            if (!World.Rooms.Any(r => r.Id == id)) return;
            CloseAnalytics(); ClearEntitySelection(); SelectedId = id; SetTool("select");
            if (Managing) ManageWorldRoom(id);
            Refresh();
        }));
        actions.AddChild(AnalyticsAction("locate-" + key,"Locate",() =>
        {
            if (!World.Rooms.Any(r => r.Id == id)) return;
            CloseAnalytics(); LocateRoom(id);
        }));
    }

    private void BankActions(HBoxContainer actions, int id, string key)
    {
        void Open(bool locate)
        {
            if (!Session.Transport.Banks.Any(b => b.Definition.Id == id)) return;
            CloseAnalytics(); SelectBank(id);
            if (locate) Canvas.FocusBank(id,SelectedCarId ?? 1);
        }
        actions.AddChild(AnalyticsAction("inspect-" + key,"Inspect",() => Open(false)));
        actions.AddChild(AnalyticsAction("locate-" + key,"Locate",() => Open(true)));
    }
}
