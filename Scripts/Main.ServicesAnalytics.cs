using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private sealed record ServiceRow(RoomInstance Room, ServiceDefinition Definition, ServiceReport Report)
    {
        public string Address => $"{Definition.Name} #{Room.Id}  ·  {FloorName(Room.Floor)}";
    }

    private ServiceRow[] CurrentServices() => World.Rooms
        .Where(room => ServiceCatalog.IsRoom(room.DefinitionId))
        .Select(room => new ServiceRow(room, ServiceCatalog.Find(room.DefinitionId)!, Session.ServiceFor(room.Id)!))
        .OrderByDescending(x => x.Report.Waiting).ThenByDescending(x => x.Report.Refused)
        .ThenByDescending(x => x.Report.Active).ThenBy(x => x.Room.Id).ToArray();

    private void ServiceOverview(VBoxContainer body)
    {
        var rooms = CurrentServices();
        if (rooms.Length == 0) return;
        var title = Row();
        title.AddChild(Heading("Services", 24));
        title.AddChild(Space());
        title.AddChild(ManageButton("service-report", "Service report", OpenServicesReport));
        body.AddChild(title);
        RoomNote(body, "Select a service room to change hours, fees or staffing. To request a crew, open the target room’s Service tab.");
        foreach (var row in rooms.Take(4))
        {
            var r = row.Report;
            var button = ManageButton("service-room-" + row.Room.Id, row.Address, () => OpenServiceControls(row.Room.Id));
            button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            button.Alignment = HorizontalAlignment.Left;
            var marker = ServiceMark(row.Definition);
            button.Icon = HudIcon(marker.Icon, 20, marker.Ink);
            body.AddChild(button);
            body.AddChild(Wrap($"{WithCapacity(r.Active, r.Capacity)} active  ·  {r.Waiting} waiting  ·  {r.AvailableStaff} staff available\n" +
                $"Oldest {ServiceOldest(r)}  ·  Next finish {ServiceDue(r)}", 15, Muted));
        }
        if (rooms.Length > 4) RoomNote(body, $"Showing the four busiest queues. See all {rooms.Length} rooms in Service report.");
        PropertyLine(body);
    }

    private void OpenServicesReport()
    {
        _scope = new();
        _investigating = null;
        _returnScope = null;
        _analyticsFinanceRoom = null;
        _analyticsTab = "Services";
        _transactionPage = _roomPage = 0;
        OpenAnalytics();
    }

    private void ServicesDetails()
    {
        var rooms = CurrentServices();
        var orders = Session.ServiceTasks.Where(j => j.FinishedTick == null).OrderBy(j => j.CreatedTick).ToArray();
        var today = Row();
        today.AddChild(Glyph("clinic", 24, Green));
        today.AddChild(Heading("Services  ·  Today", 25));
        today.AddChild(Space());
        today.AddChild(AnalyticsAction("service-build", "Build services", () =>
        {
            CloseAnalytics();
            ShowBuildCategory("Services");
        }));
        _analyticsBody.AddChild(today);
        int completed = rooms.Sum(x => x.Report.Completed);
        int visits = rooms.Where(x => !x.Definition.IsOperations).Sum(x => x.Report.Completed);
        string Average(Func<ServiceReport,int> measure) => completed == 0 ? "—" :
            ServiceAge(rooms.Sum(x => (long)x.Report.Completed * measure(x.Report)) / completed);
        Stats(("Completed visits", visits.ToString("N0")), ("Completed jobs", (completed - visits).ToString("N0")),
            ("Average wait", Average(r => r.AverageWaitSeconds)), ("Average travel", Average(r => r.AverageTravelSeconds)),
            ("Refused requests", rooms.Sum(x => x.Report.Refused).ToString("N0")), ("Unresolved jobs now", orders.Length.ToString("N0")));
        int full = rooms.Sum(x => x.Report.Full), lost = rooms.Sum(x => x.Report.NoRoute);
        int other = rooms.Sum(x => x.Report.Refused) - full - lost;
        Breakdown("Refusals", $"{full} full  ·  {lost} no route  ·  {other} other", Gold);

        var ids = rooms.Select(x => x.Room.Id).ToHashSet();
        var entries = Session.FinanceTransactions(Session.Day).Where(e => e.EntityId is long id && ids.Contains(id)).ToArray();
        long income = entries.Where(e => e.Category == "Sales.Services").Sum(e => e.AmountMinor);
        long cost = -entries.Where(e => FinanceClassification.Classify(e.Category, e.AmountMinor) == FinancialFlowKind.OperatingExpense)
            .Sum(e => e.AmountMinor);
        string margin = income > 0 ? $"{(income-cost) * 100.0 / income:N1}%" : "—";
        Breakdown("Gross fees", FinanceMoney(income), Green);
        Breakdown("Posted expenses", FinanceMoney(cost));
        Breakdown("Operating profit  ·  Margin", $"{FinanceMoney(income-cost)}  ·  {margin}", income < cost ? Gold : Green);
        Note("Today’s totals cover current rooms. Wait and travel averages include completed requests. Expenses count when posted.");

        if (rooms.Length > 0)
        {
            var floors = rooms.GroupBy(x => x.Room.Floor).Select(g => new
            {
                Floor = g.Key, Completed = g.Sum(x => x.Report.Completed), Queue = g.Sum(x => x.Report.Waiting)
            }).Where(x => x.Completed + x.Queue > 0).OrderByDescending(x => x.Completed).ThenByDescending(x => x.Queue).Take(4).ToArray();
            _analyticsBody.AddChild(Heading("Busiest service floors", 22));
            if (floors.Length == 0) Note("No queues or completions yet today.");
            foreach (var f in floors)
                Breakdown("Floor " + FloorName(f.Floor), $"{f.Completed} completed  ·  {f.Queue} waiting now");
        }
        else Note("Build a public service or a crew depot. Visitors and crews need a connected route from the lobby.");

        if (orders.Length > 0)
        {
            _analyticsBody.AddChild(Heading("Dispatch  ·  Live", 22));
            foreach (var group in orders.GroupBy(t => t.Kind))
            {
                var job = group.FirstOrDefault(t => t.Status == ServiceTaskStatus.Blocked) ?? group.First();
                var targets = group.Select(g => g.RoomId).ToHashSet();
                var floors = World.Rooms.Where(x => targets.Contains(x.Id)).Select(x => x.Floor).Distinct().Order().ToArray();
                if (floors.Length == 0) continue;
                string area = floors.Length == 1 ? $"Floor {FloorName(floors[0])}" : $"Floors {FloorName(floors[0])}–{FloorName(floors[^1])}";
                var text = Column(3);
                text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                text.AddChild(Wrap($"{group.Count()} open  ·  {GameSession.DirectoryWork(job.Kind)}  ·  {area}", 16, Accent));
                text.AddChild(Wrap($"Oldest {ServiceAge(Session.Tick - group.First().CreatedTick)}  ·  {FinanceRoomName(job.RoomId)}", 14, Ink));
                text.AddChild(Wrap(job.Reason, 14, Muted));
                if (job.DepotRoomId is long depot) text.AddChild(Wrap("Crew  ·  " + FinanceRoomName(depot), 14, Muted));
                var issue = Row(6);
                issue.AddChild(text);
                var actions = Column(4);
                actions.AddChild(AnalyticsAction("service-job-" + job.Id, "View job", () =>
                {
                    CloseAnalytics();
                    if (!Managing) ShowSidebarHome(true);
                    ManageWorldRoom(job.RoomId);
                    ManageTask(job.Id);
                }));
                if (job.Status == ServiceTaskStatus.Blocked)
                {
                    bool disconnected = job.Reason.Contains("duty route", StringComparison.OrdinalIgnoreCase);
                    actions.AddChild(AnalyticsAction("service-fix-" + job.Id, disconnected ? "Transport" : "Find crews", () =>
                    {
                        CloseAnalytics();
                        LocateRoom(job.RoomId);
                        ShowBuildCategory(disconnected ? "Transport" : "Operations");
                    }));
                }
                issue.AddChild(actions);
                _analyticsBody.AddChild(Surface(issue, "10263f", 10, 7));
            }
        }

        if (rooms.Length == 0) return;
        int skip = Pages("Service rooms", rooms.Length, false);
        foreach (var row in rooms.Skip(skip).Take(10))
        {
            long id = row.Room.Id;
            var r = row.Report;
            var content = Column(4);
            var head = Row(6);
            var mark = ServiceMark(row.Definition);
            head.AddChild(Glyph(mark.Icon, 20, mark.Ink));
            var title = Wrap(row.Address, 16, Ink);
            title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            head.AddChild(title);
            head.AddChild(AnalyticsAction("service-room-" + id, "Manage", () => OpenServiceControls(id)));
            head.AddChild(AnalyticsAction("service-focus-" + id, "Locate", () => { CloseAnalytics(); LocateRoom(id); }));
            content.AddChild(head);
            content.AddChild(Wrap($"{r.Completed} completed  ·  {r.Refused} refused  ·  {r.Waiting} waiting  ·  {r.Active} active", 15, Muted));
            content.AddChild(Wrap(ServiceStatus(r), 14, ServiceWarning(r) ? new Color(Gold) : Accent));
            if (r.Full > 0 || r.Waiting >= row.Definition.QueueLimit)
            {
                string suggestion = r.Staff < row.Definition.Staff ? "Assign staff or add another room." : "Add another room nearby.";
                content.AddChild(Wrap($"Queue full  ·  {r.Full} refused today. {suggestion}", 15, new Color(Gold)));
                content.AddChild(AnalyticsAction("service-capacity-" + id, "Find in Build", () =>
                { CloseAnalytics(); FocusBuildEntry("Services", row.Definition.Id); }));
            }
            if (r.NoRoute > 0)
            {
                content.AddChild(Wrap($"{r.NoRoute} refused without a route. Check the lobby, floor stops and lift permissions.", 15, new Color(Gold)));
                content.AddChild(AnalyticsAction("service-access-" + id, "Inspect transport", () =>
                { CloseAnalytics(); LocateRoom(id); ShowBuildCategory("Transport"); }));
            }
            _analyticsBody.AddChild(Surface(content, "10263f", 10, 7));
        }
    }
}
