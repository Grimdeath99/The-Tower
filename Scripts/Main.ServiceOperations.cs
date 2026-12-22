using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private static string ServiceAge(long seconds) =>
        seconds < 60 ? $"{seconds}s" : seconds < 3600 ? $"{seconds/60}m {seconds%60:00}s" : $"{seconds/3600}h {seconds/60%60:00}m";

    private string ServiceOldest(ServiceReport r) => r.OldestTick is long tick
        ? ServiceAge(Session.Tick - tick) : "None";

    private string ServiceDue(ServiceReport r) => r.NextCompletionTick is long due
        ? LeisureTime(due) : r.Active + r.Waiting + r.EnRoute > 0 ? "Pending" : "—";

    private static string ServiceStatus(ServiceReport r) =>
        r.Status == r.Reason || r.Reason == "Operating" ? r.Status : $"{r.Status}  ·  {r.Reason}";

    private static bool ServiceWarning(ServiceReport r) => r.State == "closed" || r.Paused ||
        r.Reason != r.Status && r.Reason is not ("Operating" or "Ready for visitors" or "Ready for work orders");

    private static string ServiceTotals(ServiceReport r) =>
        $"LIFETIME  ·  Owner-operated\nGross fees     {FinanceMoney(r.RevenueMinor)}\n" +
        $"Operating costs     {FinanceMoney(r.CostsMinor)}\nOperating profit     {FinanceMoney(r.ProfitMinor)}\n\n";

    private string ServiceLine(ServiceVisit t)
    {
        string state = t.Cancelled ? "Cancelled" : t.Collecting ? "Pickup" : t.Slot is int slot ? $"Place {slot+1}" :
            t.ArrivedAt != null ? "In line" : "On the way";
        string time = t.PickupAt is long pickup ? "Pickup " + LeisureTime(pickup) :
            t.EndsAt is long due ? "Due " + LeisureTime(due) : "Requested " + LeisureTime(t.RequestedAt);
        string fee = t.PriceMinor == 0 ? "Free" : ExactMoney(t.PriceMinor);
        return $"#{t.PersonId}  ·  {t.Kind.Replace('-', ' ').Capitalize()}  ·  {state}\n{time}  ·  {fee}";
    }

    private IEnumerable<ServiceTask> DispatchJobs(long id) => Session.ServiceTasks.Where(j =>
        j.DepotRoomId == id && j.FinishedTick == null).OrderBy(j => j.CreatedTick).ThenBy(j => j.Id);

    private IEnumerable<ServiceVisit> ServiceLineup(long id) => Session.ServiceVisits.Where(t => t.RoomId == id)
        .OrderBy(t => t.Slot == null).ThenBy(t => t.ArrivedAt ?? long.MaxValue).ThenBy(t => t.Id);

    private string ServiceActivity(long id, ServiceDefinition v, ServiceReport r)
    {
        var lines = new List<string>
        {
            ServiceStatus(r),
            $"Active {WithCapacity(r.Active, r.Capacity)}  ·  Queue {WithCapacity(r.Waiting, v.QueueLimit)}\n" +
            $"En route {r.EnRoute}  ·  Next finish {ServiceDue(r)}\nToday  ·  {r.Completed} completed  ·  {r.Refused} refused"
        };
        if (v.IsOperations) lines.AddRange(DispatchJobs(id).Select(ServiceTaskLine));
        else lines.AddRange(ServiceLineup(id).Select(ServiceLine));
        return string.Join("\n\n", lines);
    }

    private void ServiceMetrics(ServiceDefinition v, ServiceReport r, RoomOperation op)
    {
        int pct = r.Active * 100 / r.Capacity;
        SetPropertyMetric(0, v.IsOperations ? "Active jobs" : "In service", WithCapacity(r.Active, r.Capacity), pct, $"{pct}%");
        SetPropertyMetric(1, v.IsOperations ? "Fixed upkeep" : v.Id == "medical-center" ? "Clinic fee" : "Visit fee",
            v.IsOperations ? ExactMoney(v.UpkeepMinor) + " / day" : op.PriceMinor == 0 ? "Free" : ExactMoney(op.PriceMinor));
        SetPropertyMetric(2, "Waiting", WithCapacity(r.Waiting, v.QueueLimit), r.Waiting * 100 / v.QueueLimit);
        SetPropertyMetric(3, "Staff on duty", v.Staff == 0 ? "Self-service" : WithCapacity(r.Staff, v.Staff));
        bool warning = r.State is "closed" or "construction" || r.Paused;
        SetPropertyMetric(4, "Status", r.State == "closed" ? "Closed" : r.State == "construction" ? "Building" : r.Status,
            color: warning ? new Color(Gold) : PropertyGreen);
        _propertyMetrics[2].Icon.Texture = HudIcon("people", 24, "aed2fa");
        _propertyMetrics[3].Icon.Texture = HudIcon("service", 24, "aed2fa");
        _propertyMetrics[4].Icon.Texture = HudIcon("status", 24, warning ? Gold : Green);
        DistrictHints.Set(_propertyMetrics[4].Value, ServiceStatus(r));
        _propertySignals.Text = $"{r.Available} available  ·  {r.EnRoute} en route  ·  Due {ServiceDue(r)}\n" +
            $"Today  ·  {r.Completed} completed  ·  {r.Refused} refused" +
            (r.Reason == "Operating" || r.Reason == r.Status && r.State != "closed" ? "" : "\n" + r.Reason) +
            (v.Id == "medical-center" ? "\nFirst aid is always free." : "");
        _propertySignals.Visible = true;
    }

    private void OpenServiceControls(long id)
    {
        if (Session.ServiceFor(id) == null) return;
        if (AnalyticsOpen) CloseAnalytics();
        if (!Managing) ShowSidebarHome(true);
        if (_managePage != "Operations" || _manageMode != "Operations") VisitManagePage("Operations");
        _roomDetailSelection = id;
        _roomDetailTab = ServiceCatalog.Find(Session.PresentationFor(id).Room.DefinitionId)!.IsOperations ? "Crew" : "Visits";
        ManageWorldRoom(id);
        _manageDetailScroll.ScrollVertical = 0;
    }

    private void ServiceFacts(VBoxContainer card, ServiceDefinition d, ServiceReport r, RoomOperation op)
    {
        var mark = ServiceMark(d);
        card.AddChild(Wrap(ServiceStatus(r), 16, ServiceWarning(r) ? new Color(Gold) : new Color(mark.Ink)));
        RoomFact(card, d.IsOperations ? "Active jobs" : "In service", WithCapacity(r.Active, r.Capacity),
            mark.Icon, r.Active * 100 / r.Capacity);
        RoomFact(card, "Waiting", WithCapacity(r.Waiting, d.QueueLimit), "people", r.Waiting * 100 / d.QueueLimit);
        RoomFact(card, "Available now", $"{r.Available} slots  ·  {r.EnRoute} en route", "status");
        RoomFact(card, "Staff", d.Staff == 0 ? "Self-service" : $"{r.AvailableStaff} available  ·  {r.Staff} on duty", "service");
        RoomFact(card, d.IsOperations ? "Oldest job" : "Oldest request", ServiceOldest(r), "layers");
        RoomFact(card, "Next completion", ServiceDue(r), "sun");
        if (r.Supply != "Items") RoomFact(card, r.Supply, r.Stock.ToString("N0"), "parcel");
        if (!d.IsOperations) RoomFact(card, "Fee", ServiceFee(d, op.PriceMinor), "dollar");
    }

    private void ServiceControls(VBoxContainer body, RoomInstance room, RoomOperation op)
    {
        long id = room.Id;
        if (ServiceCatalog.Find(room.DefinitionId) is not { } d || Session.ServiceFor(id) is not { } r) return;
        var card = Column(2);
        ServiceFacts(card, d, r, op);
        body.AddChild(Surface(card, "102b40", 11, 8));

        var hours = Column(5);
        var head = Row(5);
        head.AddChild(Heading("Daily hours", 21));
        head.AddChild(Space());
        head.AddChild(Text(ServiceHours(r.OpenHour, r.CloseHour), 16, Accent));
        hours.AddChild(head);
        var times = Row(5);
        void Change(string key, string label, int start, int end)
        {
            var b = ManageButton("service-" + key, label, () =>
            {
                if (Session.ServiceFor(id) is not { } current || current.OpenHour != r.OpenHour || current.CloseHour != r.CloseHour)
                { RefreshManage(); return; }
                ApplyOperation(EditSession().SetServiceHours(id, start, end));
                RefreshManage();
            }, $"Set daily hours to {start:00}:00–{end:00}:00.");
            b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            b.Disabled = start < 0 || end > 24 || (end - start) * 60 < d.VisitMinutes;
            times.AddChild(b);
        }
        Change("open-earlier", "Open −1h", r.OpenHour - 1, r.CloseHour);
        Change("open-later", "Open +1h", r.OpenHour + 1, r.CloseHour);
        Change("close-earlier", "Close −1h", r.OpenHour, r.CloseHour - 1);
        Change("close-later", "Close +1h", r.OpenHour, r.CloseHour + 1);
        hours.AddChild(times);
        var intake = Row(6);
        var pause = ManageButton("service-pause", r.Paused ? "Resume requests" : "Pause requests", () =>
        {
            ApplyOperation(EditSession().PauseService(id, !r.Paused));
            RefreshManage();
        }, "Pause new requests while existing work finishes.", r.Paused);
        pause.Icon = HudIcon(r.Paused ? "play" : "pause", 16, r.Paused ? Green : Blue);
        pause.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        intake.AddChild(pause);
        var report = ManageButton("service-report", "Service report", OpenServicesReport);
        report.Icon = HudIcon("chart", 17, Blue);
        report.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        intake.AddChild(report);
        hours.AddChild(intake);
        RoomNote(hours, $"Allow {d.VisitMinutes} min per request. Changing hours takes effect now. Closing interrupts unfinished work.");
        body.AddChild(Surface(hours, "10243a", 11, 8));
        AddManageActions(body, id);
        if (d.IsOperations)
        {
            body.AddChild(Heading("Dispatch", 22));
            var jobs = DispatchJobs(id).ToArray();
            if (jobs.Length == 0) RoomNote(body, "No outstanding jobs assigned. Workers must return before their next job.");
            foreach (var job in jobs)
            {
                var link = ManageButton("detail-crew-" + job.Id,
                    $"{GameSession.DirectoryWork(job.Kind)} #{job.Id}  ·  {FinanceRoomName(job.RoomId)}  ·  {job.Status}", () => ManageTask(job.Id));
                link.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                body.AddChild(link);
                RoomNote(body, job.Reason + (job.WorkDueTick is long due ? $"  ·  Due {LeisureTime(due)}" : ""));
            }
        }
        else
        {
            body.AddChild(Heading("Visit queue", 22));
            if (r.Active + r.Waiting + r.EnRoute == 0) RoomNote(body, "No current bookings or arrivals.");
            foreach (var t in ServiceLineup(id)) body.AddChild(Wrap(ServiceLine(t), 15, Ink));
        }
        PropertyLine(body);
        body.AddChild(Wrap($"Today  ·  {r.Completed} completed  ·  {r.Refused} refused\n" +
            $"{r.Full} full  ·  {r.NoRoute} without a route", 15, Accent));
        body.AddChild(Wrap(ServiceTotals(r).TrimEnd(), 15, Ink));
    }

    private void RequestServiceActions(VBoxContainer body, long roomId)
    {
        var line = Row(5);
        foreach (var kind in new[] { ServiceTaskKind.Assistance, ServiceTaskKind.Linen, ServiceTaskKind.Recycling })
        {
            var request = ManageButton("request-" + kind, kind.ToString(), () =>
            {
                ApplyOperation(EditSession().RequestServiceJob(roomId, kind));
                RefreshManage();
            }, $"Request {kind.ToString().ToLowerInvariant()} for this room.");
            request.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            line.AddChild(request);
        }
        body.AddChild(Heading("Request a crew", 21));
        body.AddChild(line);
        if (Session.StockFor(roomId) is { } s)
            RoomNote(body, $"Linen  ·  {s.DirtyLinen} dirty  ·  {s.CleanLinen} clean\n" +
                $"Recycling  ·  {s.SortedLoads} sorted  ·  {s.RecycledLoads} processed\nAssistance  ·  {s.Assistance} completed");
    }
}
