using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private HBoxContainer _leisureActions = null!;

    private string LeisureTime(long tick)
    {
        long seconds = tick + Session.ClockOriginSeconds;
        string time = $"{seconds / 3600 % 24:00}:{seconds / 60 % 60:00}";
        long day = (Session.Tick + Session.ClockOriginSeconds) / 86400;
        return seconds / 86400 == day ? time : seconds / 86400 == day + 1 ? $"Tomorrow {time}" : ClockAt(tick);
    }

    private string LeisurePulse(LeisureReport report)
    {
        string entry = report.NextStartTick is long tick ? $"Next start  {LeisureTime(tick)}" : "Walk-in";
        return $"{entry}  ·  {report.Available} bookable  ·  {report.Cleaning} cleaning\n" +
            $"Reservations  {report.Reserved}  ·  At the door  {report.Waiting}\n" +
            $"Admissions  {report.Admissions}  ·  Denied  {report.Denied}" +
            (report.Reason == report.Status ? "" : "\n" + report.Reason);
    }

    private static string LeisureTotals(LeisureReport r) =>
        $"LIFETIME  ·  Owner-operated\nAdmissions     {r.Admissions:N0}     ·     Denied     {r.Denied:N0}\n" +
        $"Ticket revenue     {FinanceMoney(r.RevenueMinor)}\nOperating costs     {FinanceMoney(r.CostsMinor)}\n" +
        $"Operating profit     {FinanceMoney(r.ProfitMinor)}\n\n";

    private string LeisureVisitLine(LeisureVisit t)
    {
        string place = $"Place {t.Slot + 1}  ·  {FinanceMoney(t.PriceMinor)}";
        if (t.Receipt is long receipt && t.EndsAt is long end)
            return $"{place} paid  ·  Receipt #{receipt}\nLeaves at {LeisureTime(end)}";
        string pending = t.ArrivedAt == null ? "On the way" : "At the door";
        return $"{place} held  ·  {pending}" + (t.StartTick is long start ? $" for {LeisureTime(start)}" : "");
    }

    private string LeisureGuestList(long id, LeisureReport report)
    {
        var lines = new List<string>
        {
            $"{WithCapacity(report.Occupied, report.Capacity)} admitted  ·  {report.Staff} staff",
            LeisurePulse(report)
        };
        foreach (var t in Session.LeisureVisits.Where(t => t.RoomId == id)
                     .OrderByDescending(t => t.Receipt.HasValue).ThenBy(t => t.Slot))
            lines.Add($"Guest #{t.PersonId}  ·  {LeisureVisitLine(t)}");
        return string.Join("\n\n", lines);
    }

    private void BuildLeisureActions(VBoxContainer body)
    {
        _leisureActions = Row(6);
        _leisureActions.Visible = false;
        var preview = PropertyButton("Preview activity", "film", () =>
        {
            if (_propertyView?.Room is { } room) OpenLeisurePreview(Catalog.Get(room.DefinitionId));
        });
        var traffic = PropertyButton("Floor traffic", "chart", () =>
        {
            if (_propertyView?.Room is { } room) OpenLeisureTraffic(room);
        });
        foreach (var button in new[] { preview, traffic })
        {
            button.FocusMode = FocusModeEnum.All;
            button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _leisureActions.AddChild(button);
        }
        body.AddChild(_leisureActions);
    }

    private void LeisureMetrics(LeisureReport r, BusinessRule rule, RoomOperation op)
    {
        int pct = r.Occupied * 100 / r.Capacity;
        SetPropertyMetric(0, "Admitted", WithCapacity(r.Occupied, r.Capacity), pct, $"{pct}%");
        SetPropertyMetric(1, "Ticket price", FinanceMoney(op.PriceMinor));
        SetPropertyMetric(2, "Staff on duty", WithCapacity(r.Staff, rule.Staff));
        SetPropertyMetric(3, "Condition", $"{op.Condition}%", op.Condition);
        bool warning = r.State == "closed";
        SetPropertyMetric(4, "Status", warning ? "Closed" : r.Status, color: warning ? new Color(Gold) : PropertyGreen);
        _propertyMetrics[2].Icon.Texture = HudIcon("service", 24, "aed2fa");
        _propertyMetrics[4].Icon.Texture = HudIcon("status", 24, warning ? Gold : Green);
        DistrictHints.Set(_propertyMetrics[4].Value, r.Status + "\n" + r.Reason);
        _propertySignals.Text = (warning ? r.Status + "\n" : "") + LeisurePulse(r);
        _propertySignals.Visible = true;
    }

    private void LeisureTickets(VBoxContainer body, RoomInstance room, BusinessRule rule, RoomOperation op)
    {
        long id = room.Id;
        if (Session.LeisureFor(id) is not { } now || Catalog.Get(room.DefinitionId).Leisure is not { } v) return;
        var counter = Column(4);
        counter.AddChild(Wrap($"{LeisureEntry(v)}  ·  {RoomHours(rule)}", 15, Accent));
        var status = Heading(now.Status, 24);
        status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        counter.AddChild(status);
        bool hasFilms = room is { DefinitionId: "multiplex-cinema", LegacyCinema: false };
        if (hasFilms && now.Occupied > 0)
            RoomFact(counter, "Now showing", CinemaFilms.Titles[CinemaFilms.Current(Session, id)], "film");
        if (now.Reason != now.Status) counter.AddChild(Wrap(now.Reason, 15, Muted));
        RoomFact(counter, "Admitted guests", WithCapacity(now.Occupied, now.Capacity), "people", now.Occupied * 100 / now.Capacity);
        RoomFact(counter, "Pending reservations", $"{now.Reserved}  ·  {now.Waiting} here", "status");
        RoomFact(counter, v.Scheduled ? "Open for next start" : "Available now", now.Available.ToString(), "film");
        RoomFact(counter, "Places being cleaned", now.Cleaning.ToString(), "wrench");
        RoomFact(counter, "Staff on duty", WithCapacity(now.Staff, v.Staff), "service");
        RoomFact(counter, "Ticket price", FinanceMoney(op.PriceMinor), "dollar");
        body.AddChild(Surface(counter, "102b40", 11, 8));

        if (v.Scheduled && now.NextStartTick is long tick)
        {
            var next = Column(5);
            next.AddChild(Heading($"Next start  ·  {LeisureTime(tick)}", 23));
            if (hasFilms) RoomFact(next, "Next film", CinemaFilms.Titles[CinemaFilms.At(Session, id, tick)], "film");
            RoomFact(next, "Daily first start", FirstStart(v, now.ScheduleOffsetMinutes));
            RoomFact(next, "Activity / reset", $"{v.VisitMinutes} min / {v.ResetMinutes} min");
            RoomNote(next, $"Bookings open up to 30 minutes ahead. At least {v.MinimumGuests} " +
                (v.MinimumGuests == 1 ? "guest must" : "guests must") + " be present when the session starts.");
            bool locked = now.Reserved + now.Occupied + now.Cleaning != 0;
            var shifts = Row(6);
            foreach (var (key, label, step) in new[] { ("minus", "− 5 min", -5), ("plus", "+ 5 min", 5) })
            {
                var shift = ManageButton("leisure-" + key, label, () =>
                {
                    if (Session.LeisureFor(id) is not { } live) return;
                    var result = EditSession().SetLeisureOffset(id, Math.Clamp(live.ScheduleOffsetMinutes + step, 0, 30));
                    ApplyOperation(result);
                    RefreshManage();
                }, "Shift all start times to spread out groups leaving the floor.");
                shift.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                shift.Disabled = locked || (step < 0 ? now.ScheduleOffsetMinutes <= 0 : now.ScheduleOffsetMinutes >= 30);
                shifts.AddChild(shift);
            }
            next.AddChild(shifts);
            RoomNote(next, locked ? "Wait until reservations, visits and resets have finished to change the schedule."
                : "Stagger exits by starting 15 to 45 minutes after opening.");
            body.AddChild(Surface(next, "10243a", 11, 8));
        }
        else RoomNote(body, $"Each {v.VisitMinutes}-minute visit has a separate {v.ResetMinutes}-minute reset.");

        var traffic = ManageButton("leisure-traffic", "Floor traffic", () => OpenLeisureTraffic(room));
        traffic.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        body.AddChild(traffic);
        body.AddChild(Heading("Venue controls", 22));
        AddManageActions(body, id);
        PropertyLine(body);
        body.AddChild(Wrap(LeisureTotals(now).TrimEnd(), 15, Ink));
        RoomNote(body, "Ticket payments post on admission. Open the Finances tab to see posted costs and upcoming daily expenses.");
        if (now.Reserved + now.Occupied > 0)
        {
            body.AddChild(Heading("Places in use", 22));
            foreach (var t in Session.LeisureVisits.Where(t => t.RoomId == id).OrderBy(t => t.Slot))
                body.AddChild(Wrap($"Guest #{t.PersonId}  ·  {LeisureVisitLine(t)}", 14, Muted));
        }
    }

    private void OpenLeisureTraffic(RoomInstance room)
    {
        _scope = new(Floor: room.Floor);
        _returnScope = null;
        _analyticsFinanceRoom = null;
        _investigating = null;
        _analyticsTab = "Traffic";
        _transactionPage = _roomPage = 0;
        SelectView("Traffic");
        OpenAnalytics();
    }

    private void LeisureTraffic()
    {
        if (_scope.Model is not (null or "Leisure")) return;
        var venues = World.Rooms.Where(r => (_scope.Floor == null || _scope.Floor == r.Floor) &&
            Catalog.Get(r.DefinitionId).Leisure?.Scheduled == true).ToArray();
        if (venues.Length == 0) return;
        var pendingExits = Session.LeisureVisits.Where(t => t.Receipt.HasValue && t.EndsAt.HasValue).ToLookup(t => t.RoomId);
        var events = new List<(long Tick, string Text)>();
        foreach (var room in venues)
        {
            if (Session.LeisureFor(room.Id) is not { } now) continue;
            string address = $"{FloorName(room.Floor)}  ·  {Catalog.Get(room.DefinitionId).Name} #{room.Id}";
            if (now.LastExitTick is long end && now.LastExitSize > 0)
                events.Add((end, $"{address}\n{now.LastExitSize} left at {LeisureTime(end)}"));
            if (now.Occupied > 0 && pendingExits[room.Id].FirstOrDefault()?.EndsAt is long next)
                events.Add((next, $"{address}\n{now.Occupied} due to leave at {LeisureTime(next)}"));
        }
        var exits = Column(5);
        exits.AddChild(Heading("Group exits  ·  Live", 22));
        foreach (var e in events.OrderBy(t => Math.Abs(t.Tick - Session.Tick)).Take(4))
            exits.AddChild(Wrap(e.Text, 15, e.Tick > Session.Tick ? Accent : Ink));
        if (events.Count == 0) RoomNote(exits, "No group has left or started a session yet.");
        RoomNote(exits, "Compare group departures with hall queues below. Guests walk to their next stop and share the lifts.");
        _analyticsBody.AddChild(Surface(exits, "10253a", 10, 7));
    }
}
