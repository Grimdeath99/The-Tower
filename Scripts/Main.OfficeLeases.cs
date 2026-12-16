using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private static readonly int[] OfficeOffers = [80, 100, 120];
    private HBoxContainer _officeAsks = null!;
    private readonly Dictionary<int, Button> _officeAskButtons = new();

    private string OfficeReview(OfficeReport r, TenantContract? tenant)
    {
        if (tenant?.Status == TenancyStatus.Departing) return "Leaving  ·  " + tenant.DepartureReason;
        if (tenant != null) return "Renewal  ·  " + DetailClock(r.RenewalTick);
        if (r.Status == "Construction") return "Fit-out in progress.";
        return r.SearchRemainingSeconds > 0 ? $"Search remaining  ·  {ServiceAge(r.SearchRemainingSeconds)}"
            : "Awaiting a qualified tenant";
    }

    private static string OfficeLevelText(OfficeLevelReport level) =>
        $"{FloorName(level.Floor)}   ·   {WithCapacity(level.Inside, level.Capacity)} here   ·   " +
        (level.Reachable ? $"{level.Trips} trips   ·   {ServiceAge(level.WaitSeconds)} waiting" : level.Reason);

    private void UpdateOfficeRow(Button control, VBoxContainer suite, DirectoryRow row, OfficeReport r)
    {
        var tenant = Session.TenantFor(row.RoomId);
        long seconds = r.RenewalTick + Session.ClockOriginSeconds;
        string end = tenant?.Status == TenancyStatus.Departing ? "Leaving" : tenant == null ? r.Status :
            $"Due D{seconds / 86400 + 1} {seconds / 3600 % 24:00}:{seconds / 60 % 60:00}";
        string rent = tenant == null ? "No rent" : "Rent " + ExactMoney(r.SignedMinor);
        string price = $"{rent}   ·   Ask {ExactMoney(r.AskingMinor)}   ·   {end}";
        string workers = $"{r.Inside}/{r.Capacity} in   ·   {r.Satisfaction}% satisfied   ·   {r.OpenOrders} open {(r.OpenOrders == 1 ? "order" : "orders")}";
        suite.GetChild<Label>(1).Text = price;
        suite.GetChild<Label>(2).Text = workers;
        control.AccessibilityName = $"{row.Name}  ·  {row.Address}  ·  {price}  ·  {workers}";
        DistrictHints.Set(control, $"{row.Facility} #{row.RoomId}  ·  {row.Name}\n{price}\n{workers}\n{r.AttendanceNote}" +
            (row.Issue.Length == 0 ? "" : "\n" + row.Issue));
    }

    private void OpenOfficeControls(long id)
    {
        if (Session.OfficeFor(id) == null) return;
        if (AnalyticsOpen) CloseAnalytics();
        if (!Managing) ShowSidebarHome(true);
        if (_managePage != "Directory") VisitManagePage("Directory");
        if (_manageMode != "Tenants") ChangeDirectory("Tenants");
        _roomDetailSelection = id;
        _roomDetailTab = "Lease";
        ManageWorldRoom(id);
        _manageDetailScroll.ScrollVertical = 0;
    }

    private void OfficeAsk(long roomId, int percent)
    {
        if (SelectedId != roomId || Session.OfficeFor(roomId) == null) return;
        ApplyOperation(Session.SetOfficeAsk(roomId, percent));
        if (Managing) RefreshManage();
    }

    private void BuildOfficeActions(VBoxContainer body)
    {
        _officeAsks = Row(5);
        _officeAsks.Visible = false;
        foreach (int percent in OfficeOffers)
        {
            var button = SidebarTab(percent + "%", () =>
            {
                if (_propertyView?.Room is { } room) OfficeAsk(room.Id, percent);
            });
            button.Name = "OfficeAsk" + percent;
            button.CustomMinimumSize = new(0, 35);
            _officeAskButtons[percent] = button;
            _officeAsks.AddChild(button);
        }
        body.AddChild(_officeAsks);
    }

    private void OfficeMetrics(OfficeReport r, OfficeDefinition design, TenantContract? tenant)
    {
        int pct = r.Inside * 100 / r.Capacity;
        SetPropertyMetric(0, "In suite", WithCapacity(r.Inside, r.Capacity), pct, $"{pct}%");
        SetPropertyMetric(1, "Signed rent", tenant == null ? "—" : ExactMoney(r.SignedMinor), note: "/ day");
        SetPropertyMetric(2, "Satisfaction", $"{r.Satisfaction}%", r.Satisfaction);
        SetPropertyMetric(3, "Work orders", r.OpenOrders + " open");
        bool warning = r.Levels.Any(l => !l.Reachable) || tenant == null || tenant.Status != TenancyStatus.Active;
        SetPropertyMetric(4, "Status", r.Status, note: $"{r.OnSite} on site", color: warning ? new Color(Gold) : PropertyGreen);
        _propertyMetrics[2].Icon.Texture = HudIcon("smile", 24);
        _propertyMetrics[3].Icon.Texture = HudIcon("wrench", 24);
        _propertyMetrics[4].Icon.Texture = HudIcon("status", 24, warning ? Gold : Green);
        DistrictHints.Set(_propertyMetrics[4].Value, r.AttendanceNote + "\n" + string.Join("\n", r.Levels.Select(OfficeLevelText)));
        _propertySignals.Visible = true;
        _propertySignals.Text = $"{r.AttendanceNote}\n{OfficeReview(r, tenant)}\n" +
            $"Next lease  ·  {ExactMoney(r.AskingMinor)} / day  ·  {r.AskingPercent}% of base";
        foreach (var (percent, button) in _officeAskButtons)
        {
            HighlightSidebarTab(button, percent == r.AskingPercent);
            DistrictHints.Set(button, OfficeAskLabel(design, percent));
        }
    }

    private static string OfficeAskLabel(OfficeDefinition design, int percent) =>
        $"{ExactMoney(GameSession.OfficeAskingMinor(design, percent))} per day on the next contract or renewal. " +
        (percent == 80 ? "Shorter search." : percent == 120 ? "Longer search and more risk at renewal." : "Base asking rent.");

    private void OfficeOverview(VBoxContainer body, RoomInstance room, OfficeDefinition d, OfficeReport r,
        TenantContract? tenant, RoomOperation op)
    {
        var portrait = new Control { CustomMinimumSize = new(0, Math.Clamp(500f * 48 * d.Height / (40 * d.Width), 60, 145)),
            MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.Nearest, ClipContents = true };
        var snapshot = Session.PresentationFor(room.Id);
        portrait.Draw += () => Canvas.DrawRoomPortrait(portrait, snapshot);
        body.AddChild(portrait);
        var facts = Column(3);
        RoomFact(facts, "In suite", WithCapacity(r.Inside, r.Capacity), "people", r.Inside * 100 / r.Capacity);
        RoomFact(facts, "On site", $"{r.OnSite}  ·  {tenant?.MemberIds.Length ?? 0} assigned", "office");
        RoomFact(facts, "Signed rent", tenant == null ? "No tenant" : ExactMoney(r.SignedMinor) + " / day", "dollar");
        RoomFact(facts, "Next lease", ExactMoney(r.AskingMinor) + " / day", "dollar");
        RoomFact(facts, "Satisfaction", $"{r.Satisfaction}%", "smile", r.Satisfaction);
        RoomFact(facts, "Condition", $"{op.Condition}%", "wrench", op.Condition);
        RoomNote(facts, $"{OfficeReview(r, tenant)}  ·  {r.OpenOrders} open work {(r.OpenOrders == 1 ? "order" : "orders")}");
        body.AddChild(Surface(facts, "0e2238", 11, 8));
        var lease = ManageButton("office-lease", "Lease and asking rent", () => OpenOfficeControls(room.Id));
        lease.Icon = HudIcon("edit", 17, Blue);
        body.AddChild(lease);
        OfficeTraffic(body, room, r);
        AddManageActions(body, room.Id);
    }

    private void OfficeLease(VBoxContainer body, RoomInstance room, OfficeDefinition d, OfficeReport r, TenantContract? tenant)
    {
        var summary = Column(4);
        var title = Row();
        title.AddChild(Heading(tenant == null ? "Listing" : $"Lease #{tenant.Id}", 24));
        title.AddChild(Space());
        title.AddChild(Text($"{r.TermDays} days  ·  {r.Capacity} positions", 15, Accent));
        summary.AddChild(title);
        RoomFact(summary, "Signed rent", tenant == null ? "No income" : ExactMoney(r.SignedMinor) + " / day", "dollar");
        RoomFact(summary, "Upkeep", ExactMoney(d.UpkeepMinor) + " / day", "wrench");
        summary.AddChild(Wrap(OfficeReview(r, tenant), 15, Ink));
        if (tenant != null)
            RoomNote(summary, $"{tenant.MemberIds.Length} assigned  ·  {r.OnSite} on site  ·  {r.Inside} in suite");
        body.AddChild(Surface(summary, "0e2238", 11, 8));
        body.AddChild(Heading("Asking rent  ·  per day", 23));
        var asks = Row(5);
        foreach (var percent in OfficeOffers)
        {
            var amount = GameSession.OfficeAskingMinor(d, percent);
            var button = ManageButton("office-ask-" + percent, $"{percent}%\n{ExactMoney(amount)}",
                () => OfficeAsk(room.Id, percent), OfficeAskLabel(d, percent), r.AskingPercent == percent);
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            asks.AddChild(button);
        }
        body.AddChild(asks);
        RoomNote(body, tenant == null ? "Lower rent shortens the search. Changing the offer keeps the time already listed."
            : "Signed rent stays fixed through closed hours. The new rate applies only at renewal or on the next lease.");
        var actions = Row(6);
        void Link(string key, string caption, string icon, Action click, string hint)
        {
            var button = ManageButton("office-" + key, caption, click, hint);
            button.Icon = HudIcon(icon, 17, Blue);
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            actions.AddChild(button);
        }
        if (tenant != null)
            Link("move", "Move tenant", "office", () => ConfirmOfficeChange(room, d, r, true),
                "Move everyone to the same design outside shift hours while the team is off site.");
        Link("renovate", "Renovate", "wrench", () => ConfirmOfficeChange(room, d, r, false),
            "Restore condition and cleanliness for the entire suite.");
        Link("report", "Report", "chart", OpenOfficesReport, "Compare all expanded offices.");
        body.AddChild(actions);
        AddManageActions(body, room.Id);
        PropertyLine(body);
        body.AddChild(Heading("Suite history", 22));
        RoomFact(body, "Rent collected", FinanceMoney(r.RentMinor), "dollar");
        RoomFact(body, "Upkeep paid", FinanceMoney(r.UpkeepMinor), "wrench");
        RoomFact(body, "Net income", FinanceMoney(r.RentMinor - r.UpkeepMinor), "chart");
        RoomFact(body, "Vacant days", $"{r.VacancyMinutes / 1440d:N2}", "sun");
        OfficeTraffic(body, room, r);
    }

    private void OfficeTraffic(VBoxContainer body, RoomInstance room, OfficeReport r)
    {
        body.AddChild(Heading("Employee trips  ·  Today", 22));
        foreach (var level in r.Levels.OrderByDescending(x => x.Floor))
        {
            var line = Row(5);
            var note = Wrap(OfficeLevelText(level) + $"\n{level.Late} late  ·  {level.Missed} missed", 14,
                level.Reachable ? Ink : new Color(Gold));
            note.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            line.AddChild(note);
            line.AddChild(ManageButton("office-access-" + level.Floor, "Transport", () => InspectOfficeFloor(room.Id, level.Floor)));
            body.AddChild(line);
        }
    }

    private void InspectOfficeFloor(long id, int floor)
    {
        var room = World.Rooms.FirstOrDefault(r => r.Id == id);
        if (room == null || Session.OfficeFor(id)?.Levels.Any(l => l.Floor == floor) != true) return;
        if (AnalyticsOpen) CloseAnalytics();
        ShowBuildCategory("Transport");
        ClearEntitySelection();
        SelectedId = id;
        SetTool("select");
        Canvas.FrameOffice(room, floor);
        SelectView("Traffic");
        Refresh();
        SetStatus($"Floor {FloorName(floor)}  ·  Check lift stops, permissions and the return route to G.");
    }

    private void ConfirmOfficeChange(RoomInstance room, OfficeDefinition design, OfficeReport report, bool move)
    {
        var game = Session;
        var contract = game.TenantFor(room.Id);
        if (SelectedId != room.Id || move && contract == null || game.OfficeFor(room.Id) == null)
        { RefreshManage(); return; }
        string title = move ? "Move tenant" : "Renovate suite";
        var dialog = new ConfirmationDialog
        {
            Name = move ? "OfficeMove" : "OfficeRenovation", Title = title, Exclusive = true,
            DialogHideOnOk = false, Size = new(562, 365), MinSize = new(465, 300), OkButtonText = title
        };
        var submit = dialog.GetOkButton();
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
        var body = Column(10);
        body.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var heading = Heading($"{design.Name} #{room.Id}  ·  {OfficeSpan(room.Floor, design.Height)}", 25);
        heading.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        body.AddChild(heading);
        body.AddChild(Wrap(contract == null ? "This suite has no tenant." :
            $"{report.Company}  ·  Lease #{contract.Id}  ·  {ExactMoney(report.SignedMinor)} / day\n" +
            $"{contract.MemberIds.Length} assigned  ·  {report.OnSite} on site", 16, Ink));
        body.AddChild(Wrap(move
            ? "Move the entire team to a vacant suite of the same design and relist this space. The lease, rent and worker assignments stay together. Move outside shifts with everyone off site."
            : "Restore condition and cleanliness on every floor. The lease and worker assignments stay in place. Wait until everyone is off site and outstanding work finishes.", 15, Muted));
        var choice = new OptionButton { Name = "Destination", FitToLongestItem = false, ClipText = true };
        var destinations = move ? World.Rooms.Where(r => r.Id != room.Id && r.DefinitionId == room.DefinitionId &&
            game.TenantFor(r.Id) == null && !game.OfficeFitting(r.Id)).OrderBy(r => r.Floor).ThenBy(r => r.X).ToArray() : [];
        foreach (var target in destinations)
            choice.AddItem($"{OfficeSpan(target.Floor, design.Height)}  ·  Bays {target.X+1}–{target.X+design.Width}  ·  #{target.Id}");
        choice.Visible = destinations.Length > 0;
        body.AddChild(choice);
        var terms = Wrap("", 16, Accent);
        var reason = Wrap("", 15, Muted);
        body.AddChild(terms);
        body.AddChild(reason);
        scroll.AddChild(body);
        dialog.AddChild(scroll);
        _managementWindows.Add(dialog);
        AddChild(dialog);
        dialog.VisibilityChanged += () => { if (!dialog.Visible) dialog.QueueFree(); };
        dialog.TreeExited += () => _managementWindows.Remove(dialog);
        long cost = 0;
        void Preview()
        {
            submit.Disabled = true;
            if (move && choice.Selected < 0)
            {
                reason.Text = $"No vacant {design.Name} is ready. Build a matching office before moving this tenant.";
                return;
            }
            var quote = move ? game.QuoteOfficeMove(room.Id, destinations[choice.Selected].Id) : game.QuoteOfficeRenovation(room.Id);
            cost = quote.CostMinor;
            terms.Text = !quote.Success ? "" : move ? "No moving fee. Accrued rent settles at transfer." :
                $"Cost {ExactMoney(cost)}  ·  Cash after {FinanceMoney(game.World.CashMinor-cost)}";
            reason.Text = quote.Message;
            submit.Disabled = !quote.Success;
        }
        choice.ItemSelected += _ => Preview();
        dialog.Confirmed += () =>
        {
            if (submit.Disabled || move && choice.Selected < 0) return;
            submit.Disabled = true;
            var destination = move ? destinations[choice.Selected].Id : room.Id;
            var quote = move ? game.QuoteOfficeMove(room.Id, destination) : game.QuoteOfficeRenovation(room.Id);
            if (Session != game || SelectedId != room.Id || game.TenantFor(room.Id)?.Id != contract?.Id ||
                !quote.Success || quote.CostMinor != cost)
            {
                reason.Text = "The suite or its terms changed. Close this window and review the current offer.";
                return;
            }
            var result = move ? game.MoveOffice(room.Id, destination) : game.RenovateOffice(room.Id);
            if (!result.Success) { reason.Text = result.Message; return; }
            dialog.Hide();
            ApplyOperation(result);
            RefreshManage();
            OpenOfficeControls(destination);
        };
        Preview();
        dialog.PopupCentered();
        dialog.GetCancelButton().GrabFocus();
    }
}
