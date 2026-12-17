using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using System.Globalization;

namespace VerticalDistrict.Game;

public partial class Main
{
    private void AnalyticsDetails()
    {
        if (_investigating != null)
        {
            var issue = _report.Conditions.Alerts.FirstOrDefault(x => x.Id == _investigating);
            if (issue != null) AlertLine(issue,true);
            else Note("This alert has cleared. Return to Overview for active issues.");
        }
        var view = Row();
        view.AddChild(Glyph("layers",19,Blue));
        view.AddChild(Text("Tower view · " + (Overlay == "None" ? "All" : Overlay),15,Accent));
        view.AddChild(Space());
        if (_analyticsTab != "Finance")
            view.AddChild(AnalyticsAction("show","Show on tower",() => { SelectView(_analyticsTab); RenderAnalytics(); },
                "Show current " + _analyticsTab.ToLowerInvariant() + " across all floors",Overlay == _analyticsTab));
        if (Overlay != "None") view.AddChild(AnalyticsAction("clear-view","Clear view",() => { SelectView("None"); RenderAnalytics(); }));
        _analyticsBody.AddChild(view);
        switch (_analyticsTab)
        {
            case "Finance": FinanceDetails(); break;
            case "Traffic": TrafficDetails(); break;
            case "Satisfaction": SatisfactionDetails(); break;
            case "Utilities": UtilityDetails(); break;
        }
    }

    private void Note(string line) => _analyticsBody.AddChild(Wrap(line,15,Muted));

    private void Graph(string name, string unit, string color, IReadOnlyList<AnalyticsPoint> points, string coverage)
    {
        var stack = Column(4);
        stack.AddChild(Heading(name,24));
        stack.AddChild(Wrap($"{ScopeName}   ·   {PeriodLabel}   ·   {(_scope.Days <= 1 ? "Hourly" : "Daily")}",15,new(color)));
        var chart = new AnalyticsChart().Configure(points,unit,color,_interfaceTextSize);
        _analyticsControls["chart"] = chart;
        stack.AddChild(chart);
        string missing = points.Count > 0 && points.Any(p => !p.Value.HasValue) ? "   ·   Gaps have no observations" : "";
        stack.AddChild(Wrap(coverage + missing,14,Muted));
        _analyticsBody.AddChild(Surface(stack,"0d2238",12,8));
    }

    private void Stats(params (string Name,string Value)[] items)
    {
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation",6); grid.AddThemeConstantOverride("v_separation",6);
        foreach (var item in items)
        {
            var stack = Column(0);
            stack.AddChild(Text(item.Name,15,Muted));
            stack.AddChild(Heading(item.Value,25));
            var cell = Surface(stack,"10263f",10,6);
            cell.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            grid.AddChild(cell);
        }
        _analyticsBody.AddChild(grid);
    }

    private void Breakdown(string label,string value,string color = Blue)
    {
        var line = Row(9);
        var name = Wrap(label,15);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        line.AddChild(name);
        line.AddChild(Text(value,15,new(color)));
        _analyticsBody.AddChild(line);
    }

    private int Pages(string label,int count,bool transactions)
    {
        const int size = 10;
        int pages = Math.Max(1,(count + size - 1) / size);
        int page = Math.Min(transactions ? _transactionPage : _roomPage, pages - 1);
        string key = transactions ? "transactions" : "rooms";
        var line = Row(); _analyticsControls[key] = line;
        line.AddChild(Heading(label + $"  ·  {count:N0}",23)); line.AddChild(Space());
        if (pages > 1)
        {
            void Go(int index)
            {
                if (transactions) _transactionPage = index; else _roomPage = index;
                RenderAnalytics(anchor:key);
            }
            var back = AnalyticsAction("prior-" + key,"Previous",() => Go(page - 1)); back.Disabled = page == 0;
            var next = AnalyticsAction("next-" + key,"Next",() => Go(page + 1)); next.Disabled = page == pages - 1;
            line.AddChild(back); line.AddChild(Text($"{page+1} / {pages}",14,Muted)); line.AddChild(next);
        }
        _analyticsBody.AddChild(line);
        return page * size;
    }

    private void FinanceDetails()
    {
        if (_analyticsFinanceRoom != null)
            _analyticsBody.AddChild(AnalyticsAction("clear-room", "Room #" + _analyticsFinanceRoom + "  ·  Show all postings on this floor", () =>
            {
                _analyticsFinanceRoom = null; _transactionPage = 0; RenderAnalytics(0);
            }, "Room detail applies to Finance. Other tabs show the selected floor."));
        var f = _report.Finance;
        Graph("Operating result  ·  $","$",Green,f.Trend,f.Coverage);
        if (!f.Available) { Note("Recorded totals unavailable for this period. " + f.Coverage); return; }
        Stats(("Operating income",FinanceMoney(f.OperatingRevenueMinor)),("Operating expenses",FinanceMoney(f.OperatingExpensesMinor)),
            ("Operating result",FinanceMoney(f.OperatingProfitMinor)),("Net cash movement",FinanceMoney(f.NetCashFlowMinor)));
        if (_scope.Model == "Shop" || _analyticsFinanceRoom is long shopId && Session.ProductForRoom(shopId)?.Model == "Shop")
        {
            // Ledger counts cover the selected period, including orders older
            // than retained checkout history. Live occupancy has no such archive.
            int receipts = f.Transactions.Count(t => t.Entry.Category == "Sales.Shop");
            long supplies = -f.Transactions.Where(t => t.Entry.Category == "Operations.Goods").Sum(t => t.Entry.AmountMinor);
            Breakdown($"Completed shop purchases  ·  {PeriodLabel}", receipts.ToString("N0"));
            Breakdown("Goods included in expenses", FinanceMoney(supplies));
            if (_scope.Days == 0)
            {
                var ids = World.Rooms.Where(r => (_analyticsFinanceRoom == null || _analyticsFinanceRoom == r.Id) &&
                    (_scope.Floor == null || _scope.Floor == r.Floor) && Catalog.Get(r.DefinitionId).Shop != null)
                    .Select(r => r.Id).ToHashSet();
                var counts = Session.RetailOrders.Where(o => ids.Contains(o.RoomId)).ToLookup(o => o.Status);
                Note($"Now  ·  {counts[FoodOrderStatus.Traveling].Count()} arriving  ·  {counts[FoodOrderStatus.Browsing].Count()} browsing  ·  "
                    + $"{counts[FoodOrderStatus.Queued].Count()} queued  ·  {counts[FoodOrderStatus.Serving].Count()} being served");
            }
        }
        if (f.OpeningCashMinor is long opening && f.ClosingCashMinor is long closing)
        {
            Breakdown("Opening cash",FinanceMoney(opening));
            Breakdown("All signed transactions",FinanceMoney(f.NetCashFlowMinor));
            Breakdown("Closing cash",FinanceMoney(closing),Green);
        }
        else Note("Cash is shared. Clear both filters to reconcile opening and closing balances.");
        if (f.PreviousProfitMinor is long prior)
            Breakdown(_scope.Days == 0 ? "Yesterday at this time" : "Prior period result",FinanceMoney(prior));
        else Note("No comparable earlier period.");
        foreach (var group in f.Breakdown.GroupBy(x => x.Kind))
        {
            _analyticsBody.AddChild(Heading(FlowName(group.Key),23));
            foreach (var category in group)
                Breakdown($"{FinanceCategoryName(category.Category)}  ·  {category.TransactionCount:N0} entries",
                    FinanceMoney(category.AmountMinor),category.AmountMinor < 0 ? Peach : Green);
        }
        _analyticsBody.AddChild(AnalyticsAction("ledger","Open finances and bills",() => OpenFinances()));
        int skip = Pages("Transactions",f.Transactions.Count,true);
        foreach (var row in f.Transactions.Skip(skip).Take(10))
        {
            var stack = Column(3);
            var pair = Row();
            pair.AddChild(Text(row.TimeLabel,14,Muted)); pair.AddChild(Space());
            pair.AddChild(Text(FinanceMoney(row.Entry.AmountMinor),16,Ink));
            stack.AddChild(pair);
            stack.AddChild(Wrap($"{FinanceCategoryName(row.Entry.Category)}  ·  {row.Label}",15,Accent));
            stack.AddChild(Wrap(Session.CompanyDescription(row.Entry, includeName: false),14,Muted));
            if (row.RoomId.HasValue)
            {
                var actions = Row(); actions.AddChild(Space());
                if (row.CanLocate) RoomActions(actions,row.RoomId.Value,"entry-" + row.Entry.Sequence);
                else actions.AddChild(Text("Historical room · location unavailable",14,Muted));
                stack.AddChild(actions);
            }
            _analyticsBody.AddChild(Surface(stack,"102139",10,8));
        }
    }

    private void TrafficDetails()
    {
        var t = _report.Traffic;
        Graph("Average completed wait  ·  seconds"," s",Peach,t.Series,t.Coverage);
        Stats(("Completed rides",t.Available ? $"{t.Trips:N0}" : "Unavailable"),
            ("Abandoned trips",t.Available ? $"{t.Abandoned:N0}" : "Unavailable"),
            ("Average completed wait",t.AverageWait == null ? "No samples" : Score(t.AverageWait," s")),
            ("95th percentile",t.P95.HasValue ? $"{t.P95:N0} s" : "Needs 20 waits"),
            ("Waiting now",$"{t.Waiting:N0} people"),("Longest current wait",t.LongestWait.HasValue ? $"{t.LongestWait:N0} s" : "No queue"));
        Note($"{t.Samples:N0} boardings observed. Wait ends at boarding. Each elevator leg ends at its arrival. Abandonments include timed-out and cancelled journeys.");
        Note("Filters use the boarding floor and journey purpose. Tower view shows all live hall queues.");
        LeisureTraffic();
        _analyticsBody.AddChild(Heading("Elevator banks  ·  current",23));
        if (t.Banks.Length == 0) Note("No banks serve this scope.");
        foreach (var bank in t.Banks)
        {
            var stack = Column(5);
            var line = Row();
            line.AddChild(Text($"Bank {bank.BankId}  ·  bay {bank.X+1}",16,Ink));
            line.AddChild(Space());
            BankActions(line,bank.BankId,"bank-" + bank.BankId);
            stack.AddChild(line);
            string state = bank.Unavailable ? "Offline" : bank.Overloaded ? "Overloaded" : "In service";
            stack.AddChild(Wrap($"{state}  ·  {bank.Waiting:N0} waiting" + (bank.LongestWait.HasValue ? $"  ·  longest {bank.LongestWait:N0} s" : ""),
                15,IssueColor(bank.Unavailable ? 2 : bank.Overloaded ? 1 : 0)));
            stack.AddChild(Text($"Shared seats  ·  {bank.Riders} / {bank.Seats}   {Score(bank.Utilization * 100,"%")}",15,Muted));
            _analyticsBody.AddChild(Surface(stack,"10253a",10,7));
        }
        Note("Overload means a selected stop has more people waiting than active seats in the bank. Seat use includes all riders.");
    }

    private void SatisfactionDetails()
    {
        var c = _report.Conditions;
        Graph("Room satisfaction  ·  score out of 100"," /100",Aqua,c.SatisfactionTrend,"Sampling since " + ClockAt(c.SinceTick));
        Stats(("Current room mean",Score(c.Satisfaction," /100")),("Open complaints",$"{c.Complaints.Length:N0}"),
            ("Inside now · tower",$"{_report.Inside:N0}"),("Registered · tower",$"{_report.Registered:N0}"));
        Note("One score per commissioned room. Tower view shows current scores from low (red) to high (green). The HUD shows the latest tower reputation divided by 20.");
        foreach (var group in c.Rooms.GroupBy(r => r.Model).OrderBy(g => g.Average(r => r.Satisfaction)))
            Breakdown($"{UseName(group.Key)} · {group.Count()} rooms",Score(group.Average(r => r.Satisfaction)," /100"),Aqua);
        var days = Session.Reports.Where(d => d.Day >= _scope.FirstDay(Session.Day) && d.Day <= _scope.LastDay(Session.Day)).ToArray();
        if (_scope.Days == 0 || days.Length > 0)
        {
            var departures = _scope.Days == 0 ? Session.TodayDepartures : days.Sum(d => d.Departures);
            var abandoned = _scope.Days == 0 ? Session.TodayAbandoned : days.Sum(d => d.Abandoned);
            Note($"Whole tower · {(_scope.Days == 0 ? PeriodLabel : $"{days.Length} recorded days")} · {departures:N0} departures including {abandoned:N0} abandoned visits.");
        }
        _analyticsBody.AddChild(Heading("Occupancy  ·  current",23));
        if (_report.Inventory.Length == 0) Note("This category has no lease or residential inventory.");
        foreach (var item in _report.Inventory)
            Breakdown(RatioName(item.Model) + (item.Model == "Hotel" ? $"  ·  {item.Ready} ready" : ""),
                $"{item.Occupied} / {item.Total}    {Score(item.Percent,"%")}");
        Note("Leased plus ready units form rental inventory. Hotels include occupied, reserved and ready rooms. Owned, pending and available condos form sale inventory.");
        if (c.Complaints.Length > 0)
        {
            _analyticsBody.AddChild(Heading("Complaint categories",22));
            foreach (var group in c.Complaints.GroupBy(a => a.Code).OrderByDescending(g => g.Count()))
                Breakdown(group.First().Message,$"{group.Count():N0}",Peach);
        }
        var rooms = c.Rooms.OrderBy(r => r.Satisfaction).ThenBy(r => r.RoomId).ToArray();
        int skip = Pages("Rooms by score",rooms.Length,false);
        foreach (var room in rooms.Skip(skip).Take(10))
        {
            var factors = Session.DemandFor(room.RoomId).Factors.OrderBy(f => f.Score).Take(2);
            var note = $"{room.Satisfaction}/100  ·  Lowest inputs  " + string.Join("  ·  ",factors.Select(f => $"{f.Name} {f.Score}"));
            var complaints = c.Complaints.Where(x => x.RoomId == room.RoomId).Select(x => x.Message);
            AddRoomLine(_analyticsBody,room.RoomId,string.Join("\n",complaints.Prepend(note)),"score");
        }
    }

    private void UtilityDetails()
    {
        var c = _report.Conditions;
        Graph("Service coverage  ·  % of rooms supplied","%",Gold,c.UtilityTrend,"Sampling since " + ClockAt(c.SinceTick));
        bool whole = _scope.Model == null && _scope.Floor == null;
        Stats(("Current demand",$"{c.Demand:N0} slots"),("Shared supply · tower",$"{c.Supply:N0} slots"),
            (whole ? "Tower load now" : "Coverage now",whole ? Score(TowerReport.Load(c.Demand,c.Supply),"%") : Score(TowerReport.Load(c.Served,c.Demand),"%")),
            ("Unserved now",$"{c.Demand - c.Served:N0} rooms"),("Open service jobs",$"{c.Backlog} total · {c.Blocked} blocked"),
            ("Noise index now",c.Noise.HasValue ? Score(c.Noise," /24") : "No sensitive rooms"));
        Note("One slot per room. Tower view marks service ON or OFF. Separate power and water meters are unavailable.");
        Note("Noise measures local disturbance in rental homes, condos and hotels. Higher scores mean greater exposure.");
        var rooms = c.Rooms.OrderBy(r => r.Supplied).ThenByDescending(r => r.Task != null)
            .ThenByDescending(r => r.Noise).ThenBy(r => r.RoomId).ToArray();
        int skip = Pages("Room services",rooms.Length,false);
        foreach (var room in rooms.Skip(skip).Take(10))
        {
            var detail = room.Supplied ? "Supplied" : "Unserved";
            if (room.Noise.HasValue) detail += $"   ·   Noise {room.Noise}/24";
            if (room.Task is { } task) detail += $"\n{task.Kind} · {task.Status}   {task.Reason}";
            AddRoomLine(_analyticsBody,room.RoomId,detail,"utility");
            if (room.NoiseSourceId is long source)
                _analyticsBody.AddChild(AnalyticsAction("source-" + room.RoomId, "Locate noise source  ·  #" + source,
                    () => { CloseAnalytics(); LocateRoom(source); }));
        }
    }
}
