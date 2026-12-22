using Godot;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private AcceptDialog _managementDialog = null!;
    private OptionButton _managementView = null!, _staffDepot = null!;
    private HBoxContainer _staffActions = null!;
    private RichTextLabel _managementText = null!, _facilityLiveText = null!;
    private Label _managementClock = null!;
    private VBoxContainer _activityView = null!;
    private readonly List<Label> _activityTotals = new();
    private Label _activityNow = null!, _activityIssue = null!, _activityRooms = null!;
    private readonly List<long> _staffDepotIds = new();
    private long? _facilityRoomId;

    private void BuildManagementLoopDialog()
    {
        _managementDialog = Dialog("Tower management", new Vector2I(940, 730), out var body);
        _managementClock = Wrap("", 15, Accent); body.AddChild(_managementClock);
        _managementView = new OptionButton();
        foreach (var name in new[] { "Staff and services", "Demand and satisfaction", "Progression", "Activity diagnostics" }) _managementView.AddItem(name);
        _managementView.ItemSelected += _ => RefreshManagementLoop(); body.AddChild(_managementView);
        _staffActions = new HBoxContainer();
        _staffDepot = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _staffActions.AddChild(_staffDepot);
        _staffActions.AddChild(Button("Hire +1", () => AdjustServiceStaff(1)));
        _staffActions.AddChild(Button("Dismiss −1", () => AdjustServiceStaff(-1)));
        body.AddChild(_staffActions);
        _managementText = new RichTextLabel { FitContent = true, BbcodeEnabled = false, SelectionEnabled = true,
            CustomMinimumSize = new Vector2(0, 470), MouseFilter = MouseFilterEnum.Stop };
        body.AddChild(_managementText);
        BuildActivityView(body);
        body.AddChild(Button("Daily reports and notices", () => { _managementDialog.Hide(); OpenReports(); }));
    }

    private void BuildActivityView(VBoxContainer body)
    {
        _activityView = Column(10);
        _activityView.Visible = false;
        body.AddChild(_activityView);
        _activityView.AddChild(Text("RECORDED ACTIVITY", 15, Accent));
        var grid = new GridContainer { Columns = 4 };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        _activityView.AddChild(grid);
        foreach (var (title, icon, tint) in new[] {
            ("Demand candidates", "people", "99c9f8"), ("Admitted arrivals", "people", "99c9f8"),
            ("Destinations reached", "office", "99c9f8"), ("Departures", "people", "99c9f8"),
            ("Services completed", "service", "7cefa7"), ("Payments recorded", "dollar", "7cefa7"),
            ("Trips completed", "lift", "72d9ed"), ("Blocked journeys", "bell", "ffbc88") })
        {
            var column = Column(4);
            var number = Row(9);
            number.AddChild(Glyph(icon, 22, tint));
            var total = Heading("0", 28);
            _activityTotals.Add(total);
            number.AddChild(total);
            column.AddChild(number);
            column.AddChild(Wrap(title, 14, Muted));
            var tile = Surface(column, "12253b", 12, 9);
            tile.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            grid.AddChild(tile);
        }
        _activityView.AddChild(Wrap("One person can make several trips. A visit can end without a payment. Counts follow the simulation clock, even off screen.", 14, Muted));
        _activityView.AddChild(Text("LIVE ACTIVITY", 15, Accent));
        _activityNow = Wrap("", 15, Ink);
        _activityView.AddChild(_activityNow);
        _activityIssue = Wrap("", 14, new Color("ffcb9c"));
        _activityView.AddChild(_activityIssue);
        _activityView.AddChild(Text("FACILITY CHECK", 15, Accent));
        _activityRooms = Wrap("", 15, Ink);
        _activityView.AddChild(_activityRooms);
        var links = Row(10);
        links.AddChild(Button("Inspect people", () => { _managementDialog.Hide(); OpenPeople(); }));
        links.AddChild(Button("View ledger", () => { _managementDialog.Hide(); OpenFinances(); }));
        _activityView.AddChild(links);
    }

    private void RefreshActivityView()
    {
        var totals = Session.Activity;
        long[] values = [totals.Candidates, totals.Admitted, totals.Reached, totals.Departures,
            totals.Served, totals.Payments, Session.CompletedTrips, totals.Blocked];
        for (int i = 0; i < values.Length; i++) _activityTotals[i].Text = values[i].ToString("N0");
        var traffic = Session.Transport.Metrics;
        var people = Session.People;
        _activityNow.Text = $"{traffic.Waiting} waiting for lifts  ·  {traffic.Riding} onboard  ·  " +
            $"{people.Count(p => p.Activity == PersonActivity.WaitingForService)} in line  ·  " +
            $"{people.Count(p => p.Activity == PersonActivity.BeingServed)} being served  ·  " +
            $"{people.Count(p => p.Activity == PersonActivity.Working)} on service jobs";
        _activityIssue.Visible = !string.IsNullOrWhiteSpace(totals.LastBlock);
        _activityIssue.Text = "Last blocked journey  ·  " + totals.LastBlock;
        var rooms = World.Rooms.Where(r => _rules.For(r.DefinitionId)?.Model is
            "Shop" or "Food" or "Home" or "Office" or "Condo" or "Hotel" or "Cinema" or "Event" or "Leisure" or "Parking").ToArray();
        if (rooms.Length == 0)
        {
            _activityRooms.Text = "Build a ground lobby and an accessible business or residence to attract people.";
            return;
        }
        var states = rooms.Select(r =>
        {
            string status = Session.OperatingWarning(r.Id);
            bool open = status == "Operating";
            if (open && _rules.For(r.DefinitionId)?.Model is ("Shop" or "Food" or "Hotel" or "Cinema" or "Event" or "Leisure" or "Parking")
                && !Session.AffordableForVisitor(r.Id)) status = "Above the visitor budget";
            return (r.Id, Status: status, Open: open);
        }).ToArray();
        var operating = states.Count(r => r.Open);
        var lines = new List<string> { $"{operating} of {rooms.Length} businesses and residences operating now" };
        foreach (var group in states.GroupBy(s => s.Status).OrderBy(g => g.Key == "Operating").ThenByDescending(g => g.Count()))
        {
            long id = group.First().Id;
            string reason = Session.DemandExplanation(id);
            lines.Add($"{group.Count()} × {group.Key}  ·  {FinanceRoomName(id)}" + (reason == group.Key ? "" : "  ·  " + reason));
        }
        _activityRooms.Text = string.Join("\n", lines);
    }

    private void OpenManagementLoop()
    {
        _managementDialog.PopupCentered(); RefreshManagementLoop();
    }

    private void AdjustServiceStaff(int change)
    {
        if (_staffDepot.Selected < 0 || _staffDepot.Selected >= _staffDepotIds.Count) return;
        var id = _staffDepotIds[_staffDepot.Selected];
        if (Session.OperationFor(id) is { } op) ApplyOperation(EditSession().SetStaff(id, op.Staff + change));
    }

    private void RefreshManagementLoop()
    {
        RefreshFacilityLiveState();
        if (_managementDialog == null || !_managementDialog.Visible) return;
        _managementClock.Text = Session.ClockText + $"  ·  {Session.PhysicalPopulation} inside  ·  {Session.RegisteredPopulation} registered  ·  {Session.ActiveComplaints.Count} warnings";
        _staffActions.Visible = _managementView.Selected == 0;
        _activityView.Visible = _managementView.Selected == 3;
        _managementText.Visible = !_activityView.Visible;
        if (_activityView.Visible) { RefreshActivityView(); return; }
        var lines = new List<string>();
        if (_managementView.Selected == 0)
        {
            var crews = Session.StaffSummaries;
            var depotIds = crews.Select(team => team.DepotRoomId).ToArray();
            if (!_staffDepotIds.SequenceEqual(depotIds))
            {
                var selected = _staffDepot.Selected >= 0 && _staffDepot.Selected < _staffDepotIds.Count ? _staffDepotIds[_staffDepot.Selected] : 0;
                _staffDepot.Clear(); _staffDepotIds.Clear();
                foreach (var id in depotIds) { _staffDepotIds.Add(id); _staffDepot.AddItem(FinanceRoomName(id)); }
                if (_staffDepotIds.Count > 0) _staffDepot.Select(Math.Max(0, _staffDepotIds.IndexOf(selected)));
            }
            lines.Add("SERVICE STAFF\nHire at a depot. Dispatched workers must return before dismissal. Wages are billed daily, including while closed.");
            foreach (var depot in crews)
                lines.Add($"{FinanceRoomName(depot.DepotRoomId)}\nHired {depot.Hired} · available {depot.Available} · traveling {depot.Traveling} · working {depot.Working} · returning/blocked {depot.ReturningOrBlocked}\nDaily wages {FinanceMoney(depot.DailyWagesMinor)} · {(depot.Open ? "open" : "closed")} · {(depot.Accessible ? "staff commute connected" : "no staff commute route")}");
            if (depotIds.Length == 0) lines.Add("No crew depot. Build and connect one in Build → Utilities → Operations.");
            var active = Session.ServiceTasks.Where(t => t.Status is not (ServiceTaskStatus.Completed or ServiceTaskStatus.Cancelled)).ToArray();
            lines.Add($"TASK QUEUE · {active.Length} unresolved");
            foreach (var task in active.OrderBy(t => t.Id)) lines.Add(ServiceTaskLine(task));
            if (active.Length == 0) lines.Add("No pending work.");
            lines.Add("RECENT FINISHED WORK");
            lines.AddRange(Session.ServiceTasks.Where(t => t.Status is ServiceTaskStatus.Completed or ServiceTaskStatus.Cancelled).TakeLast(10).Reverse().Select(ServiceTaskLine));
        }
        else if (_managementView.Selected == 1)
        {
            lines.Add($"Satisfaction {Session.Satisfaction}% · changes by at most {_rules.Management.SatisfactionStepPerHour} points per room per game hour.\nDemand reflects price, access, service and nearby facilities. Select a room to inspect each influence.");
            foreach (var model in new[] { "Office", "Home", "Condo", "Food", "Shop", "Hotel" })
            {
                var rooms = World.Rooms.Where(r => _rules.For(r.DefinitionId)?.Model == model).ToArray();
                if (rooms.Length == 0) continue;
                var demand = (int)rooms.Average(r => Session.DemandFor(r.Id).Score);
                var capacity = rooms.Sum(r => _rules.For(r.DefinitionId)!.Capacity);
                var contracted = rooms.Sum(r => Session.ContractedOccupancy(r.Id));
                lines.Add($"{model}: {rooms.Length} rooms · demand {demand}% · physical capacity {capacity}" +
                    (model is "Office" or "Home" ? $" · contracted {contracted} · vacant capacity {capacity - contracted}" : ""));
                foreach (var room in rooms)
                {
                    var assessment = Session.DemandFor(room.Id);
                    var best = assessment.Factors.MaxBy(f => f.Score)!; var worst = assessment.Factors.MinBy(f => f.Score)!;
                    lines.Add($"  {FinanceRoomName(room.Id)} · demand {assessment.Score}% · satisfaction {assessment.Satisfaction}%\n  Strongest: {best.Name} {best.Score}% · weakest: {worst.Name} {worst.Score}%" +
                        (assessment.Neighborhood == default ? "" : "\n  " + NeighborhoodDescription(assessment.Neighborhood)) +
                        (assessment.Reasons.Count > 0 ? "\n  " + string.Join(" ", assessment.Reasons) : "\n  No active operating problems."));
                }
            }
            lines.Add("HOURLY TREND\n" + string.Join(" · ", Session.SatisfactionHistory.TakeLast(12).Select(s => $"{s.Tick / 3600}h: {s.Score}%")));
            lines.Add("ACTIVE COMPLAINTS / OPERATING WARNINGS");
            lines.AddRange(Session.ActiveComplaints.Select(c => $"#{c.Id} · {FinanceRoomName(c.RoomId)}: {c.Message}"));
            if (Session.ActiveComplaints.Count == 0) lines.Add("No active complaints.");
        }
        else
        {
            lines.Add($"RANK {World.Rank} / 7 · {Catalog.GetRank(World.Rank).Name}\nUnlocked height: {Catalog.GetRank(World.Rank).AboveGroundFloorCap} above-ground floors plus ten basements.");
            lines.Add("Original provisional objectives. A transition is awarded once after its real operating requirements are met. Terminals are optional.");
            if (World.Rank < 7)
            {
                var p = _rules.Promotions.Single(p => p.Rank == World.Rank + 1);
                var diversity = World.Rooms.Where(r => Session.OperationFor(r.Id)?.Open == true && Session.IsAccessible(r.Id)).Select(r => _rules.For(r.DefinitionId)?.Model).Distinct().Count();
                var hotels = World.Rooms.Count(r => _rules.For(r.DefinitionId)?.Model == "Hotel" && Session.IsAccessible(r.Id) && Session.OperationFor(r.Id)!.Condition >= 80);
                lines.Add($"NEXT · {Catalog.GetRank(p.Rank).Name}\nPeak occupants (excluding service staff) {Session.PeakPopulation} / {p.Population}\nLast closed operating profit {FinanceMoney(Session.Reports.LastOrDefault()?.ProfitMinor ?? 0)} / {FinanceMoney(p.DailyProfitMinor)}\nAccessible open facility types {diversity} / {p.Diversity}\nSatisfaction {Session.Satisfaction}% / {p.Satisfaction}%\nCleanliness {Session.Cleanliness}% / {p.Cleanliness}%\nQuality hotel rooms {hotels} / {p.HotelRooms}\nCompleted physical journeys {Session.CompletedTrips} / {p.SuccessfulTrips}");
                var unmet = Session.UnmetRankRequirements();
                lines.Add(unmet.Count == 0 ? "Requirements met. Award occurs at the next hourly progression review." : "STILL NEEDED\n" + string.Join("\n", unmet));
            }
            else lines.Add(Session.Sandbox ? "Sandbox starts with all ranks unlocked; this does not represent earned objectives."
                : "Current provisional objectives achieved. Continue operating your district.");
            lines.Add("RECENT AWARDS\n" + string.Join("\n", Session.Notices.Where(n => n.Kind == "Promotion").Select(n => n.Text)));
        }
        _managementText.Text = string.Join("\n\n", lines);
    }

    private string ServiceTaskLine(ServiceTask task) => $"Task #{task.Id} · {GameSession.DirectoryWork(task.Kind)} · {task.Status}\n{FinanceRoomName(task.RoomId)} · worker {(task.WorkerPersonId?.ToString() ?? "unassigned")}" +
        (task.WorkDueTick is { } due && task.Status == ServiceTaskStatus.InProgress ? $" · {Math.Max(0, due - Session.Tick)}s work remaining" : "") + $"\n{task.Reason}";

    private void RefreshFacilityLiveState()
    {
        if (_facility == null || !_facility.Visible || _facilityLiveText == null || _facilityRoomId is not { } id || Session.OperationFor(id) is not { } op) return;
        _facilityOpen?.SetPressedNoSignal(op.Open);
        var room = World.Rooms.Single(r => r.Id == id); var rule = _rules.For(room.DefinitionId)!;
        if (_shopExtension != null && rule.Model == "Shop") UpdateShopExtension(_shopExtension, id, rule);
        var assessment = Session.DemandFor(id);
        var dutyAccess = Session.DiagnoseServiceAccess(id);
        var assignment = rule.Model == "Condo" ? $"assigned residents {Session.CondoResidentCapacity(id)} · "
            : rule.Model is "Office" or "Home" ? $"contracted members {Session.ContractedOccupancy(id)} · " : "";
        var price = rule.Model switch
        {
            "Hotel" => $"Nightly rate for new bookings {FinanceMoney(op.PriceMinor)}",
            "Office" or "Home" => $"Daily asking rent {FinanceMoney(op.PriceMinor)}",
            "Condo" when Session.OwnershipFor(id)?.Status is CondoOwnershipStatus.Owned or CondoOwnershipStatus.Evacuating => "Off market",
            "Condo" => $"Listing price {FinanceMoney(op.PriceMinor)}",
            _ => $"Asking price {FinanceMoney(op.PriceMinor)}"
        };
        var lines = new List<string> { RoomNow(Session.PresentationFor(id)),
            $"{assignment}Places reserved including occupants {Session.ReservedCapacity(id)}",
            $"Cleanliness {op.Cleanliness}% · condition {op.Condition}% · demand {assessment.Score}% · satisfaction {assessment.Satisfaction}%",
            $"Public access: {(Session.IsAccessible(id) ? "connected" : "unreachable")} · duty access from staffed depot: {(dutyAccess.Status == RouteStatus.Reachable ? "connected" : "unreachable")}\n{price} · hired staff {op.Staff} · daily wages {FinanceMoney(op.Staff * rule.StaffSalaryMinor)}" };
        if (Session.LeisureFor(id) is { } leisure)
        {
            lines[1] = $"{leisure.Status}  ·  {WithCapacity(leisure.Occupied, leisure.Capacity)} admitted\n" + LeisurePulse(leisure);
            lines.Add(LeisureTotals(leisure).TrimEnd());
        }
        if (!Session.IsAccessible(id)) lines.Add("Public route: " + Session.DiagnoseRoomAccess(id).Reason);
        if (dutyAccess.Status != RouteStatus.Reachable) lines.Add("Duty route: " + dutyAccess.Reason);
        if (rule.Model != "Leisure") lines.Add(RoomDemandNote(id));
        lines.AddRange(Session.OpenServiceTasksFor(id).Select(ServiceTaskLine));
        if (rule.Model is not ("Shop" or "Food" or "Leisure"))
            lines.Add($"Cash received {FinanceMoney(op.GrossRevenueMinor)}  ·  cash paid {FinanceMoney(op.CostsMinor)}");
        if (Session.TenantFor(id) is { } tenant)
            lines.Add((tenant.Kind == "Office" ? Session.CompanyName(tenant.CompanyId) + "  ·  " : "") +
                $"Tenant #{tenant.Id} · {tenant.Status} · {tenant.MemberIds.Length} members\nAgreed daily rent {FinanceMoney(tenant.AgreedRentMinor)} · renewal Day {tenant.RenewalDay}\nLast physical occupancy Day {tenant.LastOccupiedDay} · last paid Day {tenant.LastPaidDay}" + (tenant.DepartureReason.Length > 0 ? "\n" + tenant.DepartureReason : ""));
        if (rule.Model == "Condo") AppendOwnershipInspection(id, lines);
        if (rule.Model == "Hotel")
        {
            lines.Add("Hotel inventory: " + Session.HotelStateFor(id));
            if (Session.HotelBookingFor(id) is { } booking)
                lines.Add($"Booking #{booking.Id} · {booking.Status} · guest #{booking.PersonId}\n{booking.Nights} nights at {FinanceMoney(booking.AgreedNightlyPriceMinor)} · charged {FinanceMoney(booking.ChargedMinor)}");
        }
        if (rule.Model is "Food" or "Shop") AppendRetailInspection(id, lines);
        if (rule.Model is "Office" or "Home" or "Condo" or "Hotel")
            lines.Add("NEIGHBORHOOD\n" + NeighborhoodDescription(assessment.Neighborhood)
                + (op.Insulated ? "\nAcoustic insulation fitted · incoming noise halved." : ""));
        lines.Add("SATISFACTION FACTORS\n" + string.Join(" · ", assessment.Factors.Select(f => $"{f.Name} {f.Score}%")));
        lines.Add("CURRENT CAUSES\n" + (assessment.Reasons.Count == 0 ? "No operating problems." : string.Join("\n", assessment.Reasons)));
        lines.Add("RECENT ROOM TRANSACTIONS\n" + string.Join("\n", Session.FinanceTransactions().Where(t => IsRoomTransaction(t) && t.EntityId == id).TakeLast(5).Reverse().Select(t => $"#{t.Sequence} · {FinanceMoney(t.AmountMinor)} · {Session.CompanyDescription(t)}")));
        _facilityLiveText.Text = string.Join("\n\n", lines);
    }

    private string NeighborhoodDescription(NeighborhoodImpact impact)
    {
        var effects = new List<string>();
        if (impact.Amenity.Points > 0) effects.Add($"Convenience +{impact.Amenity.Points} · {FinanceRoomName(impact.Amenity.RoomId)}");
        if (impact.Noise.Points > 0) effects.Add($"Noise −{impact.Noise.Points} · {FinanceRoomName(impact.Noise.RoomId)}");
        return effects.Count > 0 ? string.Join("\n", effects) : "No nearby facility is affecting this room.";
    }

    private async System.Threading.Tasks.Task VerifyManagementLoopInspection()
    {
        Session = OperatingExampleScenario.Create(Catalog, _rules, _locations, floorCount: 20);
        Session.Advance(40000);
        Refresh();
        var before = Session.Serialize(); _runner.SetSpeed(0);
        _managementView.Select(0);
        OpenManagementLoop();
        if (!BlocksWorldInput || !_managementText.Text.Contains("TASK QUEUE")) throw new Exception("Service panel did not expose tasks or isolate input.");
        var depot = _staffDepotIds[_staffDepot.Selected];
        var hired = Session.OperationFor(depot)!.Staff;
        _staffActions.GetChildren().OfType<Button>().Single(b => b.Text == "Hire +1").EmitSignal(BaseButton.SignalName.Pressed);
        if (Session.OperationFor(depot)!.Staff != hired + 1) throw new Exception("Service panel hiring did not execute its gameplay command.");
        _staffActions.GetChildren().OfType<Button>().Single(b => b.Text == "Dismiss −1").EmitSignal(BaseButton.SignalName.Pressed);
        if (Session.OperationFor(depot)!.Staff != hired) throw new Exception("Service panel dismissal did not execute its gameplay command.");
        await CaptureManagementView("management-services");
        _managementView.Select(1); RefreshManagementLoop();
        if (!_managementText.Text.Contains("HOURLY TREND")) throw new Exception("Demand panel is missing actual trend state.");
        await CaptureManagementView("management-demand");
        _managementView.Select(2); RefreshManagementLoop();
        if (!_managementText.Text.Contains("RANK")) throw new Exception("Progression panel did not expose the objective.");
        await CaptureManagementView("management-progression");
        _managementView.Select(3); RefreshManagementLoop();
        if (!_activityView.IsVisibleInTree() || _activityTotals[1].Text != Session.Activity.Admitted.ToString("N0")
            || _activityTotals[5].Text != Session.Activity.Payments.ToString("N0") || _activityRooms.Text.Length == 0)
            throw new Exception("Activity diagnostics did not reflect the live session.");
        await CaptureManagementView("management-activity");
        _managementView.Select(0); RefreshManagementLoop();
        _managementDialog.Hide();
        SelectedId = World.Rooms.First(r => r.DefinitionId == "office").Id;
        OpenSelectedFacility(); RefreshFacilityLiveState();
        if (!BlocksWorldInput || !_facilityLiveText.Text.Contains("contracted members")) throw new Exception("Facility panel is missing contract state.");
        await CaptureManagementView("management-room");
        _facility.Hide();
        if (Session.Serialize() != before) throw new Exception("Management inspection mutated authoritative state.");
    }

    private async System.Threading.Tasks.Task CaptureManagementView(string name)
    {
        if (!OS.GetCmdlineUserArgs().Contains("--management-captures")) return;
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var result = GetViewport().GetTexture().GetImage().SavePng("res://artifacts/" + name + ".png");
        if (result != Error.Ok) throw new Exception("Could not capture " + name + ": " + result);
    }
}
