using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using System.Globalization;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private void ManageTask(long taskId)
    {
        if (_manageSub == "") _manageReturnScroll = _manageDetailScroll.ScrollVertical;
        _viewTask = taskId; _manageSub = "Task";
        RefreshManage(); RestoreManageDetail(0);
    }

    private void ManageIssues(long roomId)
    {
        if (_manageRoom != roomId) return;
        _manageReturnScroll = _manageDetailScroll.ScrollVertical;
        _manageSub = "Issues";
        RefreshManage(); RestoreManageDetail(0);
    }

    private void RenderServiceJob()
    {
        var job = Session.ServiceTasks.FirstOrDefault(t => t.Id == _viewTask);
        if (job == null || job.RoomId != _manageRoom && job.DepotRoomId != _manageRoom)
        {
            RoomNote(_manageBody,"The selected job is no longer in recent service history.");
            return;
        }
        var body = _manageBody;
        string kind = GameSession.DirectoryWork(job.Kind);
        body.AddChild(Heading($"{kind}  ·  Job #{job.Id}",26));
        body.AddChild(Wrap(FinanceRoomName(job.RoomId),16,Accent));
        string state = job.Status == ServiceTaskStatus.InProgress ? "Working" : job.Status.ToString();
        var target = _directoryReport.Rows.FirstOrDefault(row => row.Task?.Id == job.Id)
            ?? Session.ManagedRoom(job.RoomId,DirectoryTenantName);
        if (job.FinishedTick == null && target?.Severity is > 0)
            RoomFact(body,"Room priority",target.Severity == 2 ? "Urgent" : "Needs attention");
        body.AddChild(Wrap($"{state}  ·  {job.Reason}",16,job.Status == ServiceTaskStatus.Blocked ? IssueColor(2) : Ink));
        var buttons = Row();
        void Link(string key, string name, Action action)
        {
            var b = ManageButton("job-" + key,name,action);
            b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            buttons.AddChild(b);
        }
        Link("locate","Locate",() => LocateManagedRoom(job.RoomId));
        Link("inspect","Inspect room",() => ShowManageInspector(job.RoomId));
        Link("report","View reports",() => ShowRoomReport(job.RoomId));
        body.AddChild(buttons);
        PropertyLine(body);
        RoomFact(body,"Created",DetailClock(job.CreatedTick));
        RoomFact(body,"Last change",DetailClock(job.UpdatedTick));
        if (job.WorkDueTick is long due && job.Status == ServiceTaskStatus.InProgress)
            RoomFact(body,"Work due",DetailClock(due));
        if (job.FinishedTick is long end) RoomFact(body,"Finished",DetailClock(end));
        if (job.WorkerPersonId is long person)
        {
            var worker = Session.InspectPerson(person);
            RoomFact(body,"Worker",$"#{person} · " + (worker == null ? "Off duty" : worker.Person.Activity.ToString()),"people");
            if (worker != null) body.AddChild(ManageButton("job-worker","Inspect assigned worker",() =>
            {
                if (Session.InspectPerson(person) == null) { RefreshManage(); return; }
                SelectPerson(person);
            }));
        }
        else RoomFact(body,"Worker","Unassigned","people");
        if (job.DepotRoomId is long depot)
            RoomFact(body,"Dispatch",FinanceRoomName(depot));
        if (Session.OperationFor(job.RoomId) is { } op)
        {
            RoomFact(body,"Condition",$"{op.Condition}%","wrench",op.Condition);
            RoomFact(body,"Cleanliness",$"{op.Cleanliness}%","plant",op.Cleanliness);
        }
        if (job.FinishedTick == null && job.Kind is ServiceTaskKind.Cleaning or ServiceTaskKind.Maintenance or ServiceTaskKind.CleaningAndMaintenance)
        {
            body.AddChild(Heading("Materials at completion",22));
            if (job.Kind != ServiceTaskKind.Maintenance) RoomFact(body,"Cleaning",FinanceMoney(_rules.Management.CleaningCostMinor));
            if (job.Kind != ServiceTaskKind.Cleaning) RoomFact(body,"Repair",FinanceMoney(_rules.RepairCostMinor));
            RoomNote(body,"The crew must reach the room and finish work before payment. Closing this panel keeps the job in the dispatch queue.");
        }
        body.AddChild(ManageButton("job-services","Staff and service dispatch",OpenServiceRoster));
        body.AddChild(ManageButton("job-ledger","View room transactions",() => OpenFinances(job.RoomId)));
    }

    private void RenderManageIssues(DirectoryRow row)
    {
        var body = _manageBody;
        body.AddChild(Heading("Room #" + row.RoomId,25));
        body.AddChild(Wrap(FinanceRoomName(row.RoomId),16,Accent));
        foreach (var task in Session.OpenServiceTasksFor(row.RoomId))
        {
            body.AddChild(Wrap(task.Reason,15,IssueColor(row.Severity)));
            string key = task == row.Task ? "issue-job" : $"issue-job-{task.Id}";
            body.AddChild(ManageButton(key,$"View {GameSession.DirectoryWork(task.Kind)} #{task.Id}",() => ManageTask(task.Id)));
        }
        var alerts = Session.AnalyticsAlerts.Where(a => a.RoomId == row.RoomId).ToArray();
        foreach (var a in alerts)
        {
            PropertyLine(body);
            body.AddChild(Wrap($"{a.Severity}  ·  {a.Condition}",16,IssueColor(a.Severity == "Critical" ? 2 : 1)));
            RoomNote(body,a.Evidence + "  ·  " + DetailClock(a.FirstTick));
        }
        if (row.Severity > 0 && alerts.Length == 0) body.AddChild(Wrap(row.Issue,15,IssueColor(row.Severity)));
        var complaints = Session.ActiveComplaints.Where(c => c.RoomId == row.RoomId).ToArray();
        body.AddChild(Heading($"Open complaints  ·  {complaints.Length}",23));
        foreach (var c in complaints) RoomNote(body,$"#{c.Id}  ·  {DetailClock(c.CreatedTick)}\n{c.Message}");
        if (row.Severity == 0 && row.Task == null && complaints.Length == 0) RoomNote(body,"The reported issue has cleared.");
        body.AddChild(ManageButton("issue-locate","Locate room",() => LocateManagedRoom(row.RoomId)));
        body.AddChild(ManageButton("issue-inspect","Inspect room",() => ShowManageInspector(row.RoomId)));
    }

    private void OpenServiceRoster()
    {
        _managementView.Select(0); OpenManagementLoop();
    }

    private void ManageSummary()
    {
        var body = _manageBody;
        if (_managePage == "Health")
        {
            var health = Session.ConditionAnalytics(new());
            body.AddChild(Heading("Whole tower  ·  health",25));
            RoomFact(body,"Open jobs",$"{health.Backlog:N0}","wrench");
            RoomFact(body,"Blocked",$"{health.Blocked:N0}");
            RoomFact(body,"Rooms supplied",$"{health.Served:N0} / {health.Demand:N0}","bolt");
            RoomFact(body,"Utility charges today",ExactMoney(Session.UtilityExpenseTodayMinor),"dollar");
            body.AddChild(ManageButton("health-utilities", "Utility networks", () => OpenUtilityReport()));
            RoomNote(body,"Choose a room or job to investigate. The most urgent issues appear first by default.");
            foreach (var bank in Session.Transport.Banks.Where(b => b.AvailableCarCount == 0))
            {
                int id = bank.Definition.Id;
                body.AddChild(ManageButton("offline-" + id,$"Bank {id} offline · Configure bank",() => OpenLiftManagement(id, configureBank: true)));
            }
            body.AddChild(ManageButton("health-reports","View all active tower alerts",OpenAlerts));
        }
        else if (_managePage == "Operations")
        {
            ServiceOverview(body);
            var staff = Session.StaffSummaries;
            body.AddChild(Heading("Service crews  ·  whole tower",25));
            RoomFact(body,"Hired at depots",$"{staff.Sum(x => x.Hired):N0}","people");
            RoomFact(body,"Available",$"{staff.Sum(x => x.Available):N0}");
            RoomFact(body,"Dispatched",$"{staff.Sum(x => x.Dispatched):N0}");
            RoomFact(body,"Working",$"{staff.Sum(x => x.Working):N0}");
            RoomFact(body,"On elevator duty",$"{staff.Sum(x => x.ElevatorCrew):N0}");
            RoomFact(body,"Returning or blocked",$"{staff.Sum(x => x.ReturningOrBlocked):N0}");
            RoomFact(body,"Daily crew wages",FinanceMoney(staff.Sum(x => x.DailyWagesMinor)));
            RoomNote(body,"Select a workplace to change paid staffing. Depot workers receive jobs automatically. Tenant employees belong to their company.");
            body.AddChild(ManageButton("roster","Staff and services",OpenServiceRoster));
            body.AddChild(ManageButton("staff-people","People and journeys",OpenPeople));
            body.AddChild(ManageButton("staff-jobs","View active jobs",() => { VisitManagePage("Health"); ChangeDirectory("Tasks"); }));
        }
        else
        {
            body.AddChild(Heading("Select a room or tenant",26));
            RoomNote(body,"Select a row or click a room in the cutaway. Use Locate to center the view.");
            RoomNote(body,"Rooms includes vacant spaces and owners. Tenants lists each household or company contract once. Select Vacant to prepare an asking rent.");
            body.AddChild(ManageButton("people","People and journeys",OpenPeople));
            body.AddChild(ManageButton("leases","Demand and satisfaction",() => { _managementView.Select(1); OpenManagementLoop(); }));
        }
    }

    private void ManageFinances()
    {
        var body = _manageBody;
        var current = Session.CurrentFinances;
        body.AddChild(Heading("Open billing day  ·  " + DistrictDate(current.Day!.Value),25));
        RoomFact(body,"Operating income",FinanceMoney(current.OperatingRevenueMinor),"dollar");
        RoomFact(body,"Operating expenses",FinanceMoney(current.OperatingExpensesMinor));
        RoomFact(body,"Operating result",FinanceMoney(current.OperatingProfitMinor));
        RoomFact(body,"Available cash",FinanceMoney(World.CashMinor),"cash");
        PropertyLine(body);
        var due = Session.PendingBills;
        var bills = due.SelectMany(batch => batch.Obligations).ToArray();
        body.AddChild(Heading($"Outstanding  ·  {due.Count} billing periods",22));
        RoomFact(body,"Due to the tower",FinanceMoney(bills.Where(b => b.AmountMinor > 0).Sum(b => b.AmountMinor)));
        RoomFact(body,"Due from the tower",FinanceMoney(-bills.Where(b => b.AmountMinor < 0).Sum(b => b.AmountMinor)));
        if (due.Count == 0)
        {
            body.AddChild(Heading("Next settlement",22));
            RoomFact(body,"Scheduled",DetailClock(Session.Billing.NextDueTick));
            var estimates = Session.UpcomingBills;
            foreach (var group in estimates.GroupBy(b => b.Category))
                RoomFact(body,FinanceCategoryName(group.Key),FinanceMoney(-group.Sum(b => b.AmountMinor)));
            RoomNote(body,"Estimated wages and upkeep use current staffing. They post at settlement.");
        }
        else RoomNote(body,"Settlement is pending. The open billing period may cover more than one day.");
        body.AddChild(ManageButton("finance-review","Transactions and upcoming bills",() => OpenFinances()));
        body.AddChild(ManageButton("finance-report","Daily reports",OpenReports));
        body.AddChild(ManageButton("finance-analytics","Finance in Analytics",() =>
        {
            _analyticsTab = "Finance"; _scope = new(); _transactionPage = 0;
            _returnScope = null; _investigating = null; _analyticsFinanceRoom = null; OpenAnalytics();
        }));
    }

    private void ManageTransport()
    {
        var body = _manageBody;
        var banks = Session.Transport.Banks;
        body.AddChild(Heading("Elevators", 26));
        body.AddChild(ManageButton("tower-activity", $"Tower Activity  ·  {BoundKey("tower_activity")}", OpenTowerActivity));
        body.AddChild(ManageButton("lift-management", $"Elevator Management  ·  {BoundKey("lift_management")}",
            () => OpenLiftManagement()));
        RoomNote(body, "Use Cars for individual routes and schedules. Choose Configure bank for shared stops, access and maintenance.");
        if (banks.Count == 0)
            RoomNote(body, $"Build your first elevator under Build → Transport or press {BoundKey("elevators")} for bank options.");
        var occupants = Session.Transport.ManagedCars.ToLookup(c => (c.BankId, c.ShaftId));
        foreach (var b in banks)
        foreach (var shaft in Session.Transport.PhysicalShafts(b.Definition))
        {
            var d = b.Definition;
            var cars = occupants[(d.Id, shaft.Id)];
            var card = Column(6);
            card.AddChild(Wrap(FleetBankName(d, shaft), 17, Ink));
            RoomNote(card, cars.Any()
                ? $"{cars.Count(c => !c.IsOutOfService)} / {cars.Count()} available  ·  {cars.Sum(c => c.AssignedCount)} assigned"
                : "Empty shaft  ·  Ready for a car");
            int handle = cars.MinBy(c => c.Slot)?.CarId ?? shaft.Id;
            card.AddChild(ManageButton($"manage-lift-{d.Id}-{shaft.Id}", $"Manage shaft {shaft.Id}", () => OpenLiftManagement(d.Id, handle)));
            body.AddChild(Surface(card, "10263b", 10, 8));
        }
    }

    private void ManagePolicies()
    {
        var body = _manageBody;
        body.AddChild(Heading("Elevator access",26));
        RoomNote(body,"Access applies to every car and stop in the bank. The route planner checks each travel purpose. A change can affect service crews and passenger routes.");
        var ruleset = Session.Transport.Ruleset;
        foreach (var b in Session.Transport.Banks)
        {
            var bank = b.Definition;
            var family = bank.ServiceOnly ? TransportFamily.ServiceElevator : TransportFamily.PublicElevator;
            var uses = Enum.GetValues<TransportActivity>().Where(a => ruleset.Allows(a,family)).Select(TransportRuleset.ActivityName);
            var card = Column(5);
            card.AddChild(Heading($"Bank {bank.Id}  ·  {(bank.ServiceOnly ? "Duty access" : "Public access")}",23));
            RoomNote(card,$"{FloorName(bank.MinFloor)} to {FloorName(bank.MaxFloor)}  ·  {b.AvailableCarCount} / {b.CarCount} cars available");
            card.AddChild(Wrap("Permitted travel  ·  " + string.Join(", ",uses),15,Ink));
            card.AddChild(ManageButton("bank-policy-" + bank.Id,"Review or change bank access",() => OpenLiftManagement(bank.Id, configureBank: true)));
            body.AddChild(Surface(card,"10263b",10,8));
        }
        if (!Session.Transport.Banks.Any()) RoomNote(body,"No elevator banks are installed. Access can be configured after a bank is built.");
        RoomNote(body,"The tower has no global staffing, pricing or automation policies. Manage each business through its room.");
    }

    private void ManageDistrict()
    {
        var body = _manageBody;
        void Link(string key,string title,Action action) => body.AddChild(ManageButton("district-" + key,title,action));
        body.AddChild(Heading("Tower management",25));
        Link("people","People and journeys",OpenPeople);
        Link("transport","Transport",() => _transportPanel.OpenFor(Session));
        Link("prestige","Rankings",() => OpenPrestige());
        Link("management","District management",OpenManagementLoop);
        Link("guide","Facility guide",() => OpenCatalogueEntry(ActiveDefinition));
        Link("reports","Daily reports",OpenReports);
        Link("plan","Blueprint",OpenSidebarBlueprint);
        PropertyLine(body);
        Link("save","Save game",OpenSaveGame);
        Link("load","Load game",OpenLoadGame);
        Link("new","New district",OpenNewGame);
        Link("civic","Play Civic Center tutorial",RequestCivicCenter);
        Link("pause","Pause menu",OpenPauseMenu);
        Link("title","Return to title",PromptForTitle);
    }
}
