using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private string DetailClock(long tick)
    {
        long seconds = tick + Session.ClockOriginSeconds;
        return $"{DistrictDate(seconds / 86400 + 1)}  {seconds / 3600 % 24:00}:{seconds / 60 % 60:00}";
    }

    private static void RoomNote(VBoxContainer body, string message) => body.AddChild(Wrap(message, 15, Muted));

    private LedgerEntry[] DetailPostings(long id) => Session.FinanceTransactions(Session.Billing.LastSettledDay + 1)
        .Where(e => e.EntityId == id && IsRoomTransaction(e)).ToArray();

    private Button PricingAction(string key, string caption, long roomId)
    {
        var button = ManageButton(key, caption, () => OpenPricing(roomId));
        button.Icon = HudIcon("cash", 18, Blue);
        return button;
    }

    private void RoomAgreement(VBoxContainer body, RoomInstance room, RoomOperation op, TenantContract? tenant)
    {
        bool office = Session.Rules.For(room.DefinitionId)!.Model == "Office";
        body.AddChild(PricingAction(office ? "office-offers" : "home-offers",
            tenant == null ? "Set asking rent" : "Renewal offers", room.Id));
        if (tenant == null)
        {
            body.AddChild(Heading("Future applicants", 22));
            RoomFact(body, "Daily asking rent", FinanceMoney(op.PriceMinor));
            long next = Session.RoomPriceDue(room.Id);
            RoomFact(body, "Next application", next < 0 || next == long.MaxValue ? "On hold" : DetailClock(next));
            RoomFact(body, "Initial term", $"{LocalRoomCatalog.Find(room.DefinitionId)?.Demand ?? _rules.Management.LeaseDays} days");
            RoomFact(body, "Demand score", $"{Session.DemandFor(room.Id).Score} / 100");
            RoomNote(body, Session.DemandExplanation(room.Id));
            RoomNote(body, "Applications depend on affordability, demand, access and room readiness.");
            return;
        }
        body.AddChild(Heading($"Lease #{tenant.Id}  ·  {tenant.Status}", 23));
        RoomFact(body, "First term began", DistrictDate(tenant.StartDay));
        RoomFact(body, "Agreed daily rent", FinanceMoney(tenant.AgreedRentMinor));
        if (tenant.Status != TenancyStatus.Departing)
        {
            long review = Session.RoomPriceDue(room.Id);
            long time = review - Session.Tick;
            RoomFact(body, "Next review", DetailClock(review));
            RoomFact(body, "Until review", time <= 0 ? "Due now" : $"{time / 86400}d {time / 3600 % 24}h {time / 60 % 60}m");
            RoomFact(body, "Daily renewal offer", FinanceMoney(op.PriceMinor));
            RoomNote(body, "A new asking rent takes effect only if the tenant accepts it at renewal.");
        }
        if (tenant.DepartureReason.Length > 0) body.AddChild(Wrap(tenant.DepartureReason, 15, IssueColor(1)));
        PropertyLine(body);
        body.AddChild(Heading("Rent payments", 22));
        RoomFact(body, "Last paid day", tenant.LastPaidDay == 0 ? "No payment yet" : DistrictDate(tenant.LastPaidDay));
        long outstanding = Session.PendingBills.SelectMany(b => b.Obligations)
            .Where(o => o.RoomId == room.Id && o.TenantId == tenant.Id && o.Category == "Lease.Home")
            .Sum(o => o.AmountMinor);
        long posted = DetailPostings(room.Id).Where(e => e.Category is "Lease.Home" or "Lease.Office").Sum(e => e.AmountMinor);
        RoomFact(body, $"Room rent collected · {DistrictDate(Session.Billing.LastSettledDay + 1)}", FinanceMoney(posted));
        RoomFact(body, "Unsettled lease invoices", FinanceMoney(outstanding));
        if (Session.PendingBillingPeriods > 0) RoomNote(body, "The open billing period spans unsettled days.");
        RoomNote(body, office
            ? "One rent payment per office per eligible day, after first occupancy. Collection starts at 09:00. The simulation tracks landlord receipts only."
            : "Rent is charged once per eligible household at midnight, after first occupancy.");
        RoomMembers(body, tenant.MemberIds, office ? "Assigned workers" : "Household members");
    }

    private void RoomMembers(VBoxContainer body, long[] members, string title)
    {
        PropertyLine(body);
        body.AddChild(Heading($"{title}  ·  {members.Length}", 22));
        var people = Session.People.ToDictionary(p => p.Id);
        foreach (long member in members)
        {
            string phase = people.TryGetValue(member, out var person) ? PersonPhase(person) : "Outside the district";
            RoomFact(body, $"Person #{member}", phase, "people");
        }
    }

    private void RoomDeed(VBoxContainer body, long id, RoomOperation op)
    {
        body.AddChild(Heading("Condominium ownership", 23));
        bool listed = Session.RoomEdits(id).Contains(RoomEdit.Price);
        body.AddChild(PricingAction("condo-price", listed ? "Set sale price" : "View sale record", id));
        if (Session.OwnershipFor(id) is { } deed)
        {
            RoomFact(body, "Agreement", $"#{deed.Id}");
            RoomFact(body, deed.Status == CondoOwnershipStatus.PendingSale ? "Buyer" :
                deed.Status == CondoOwnershipStatus.Evacuating ? "Former owner" : "Owner", $"#{deed.OwnerId}");
            RoomFact(body, "Agreed amount", FinanceMoney(deed.AgreedPriceMinor));
            if (deed.PurchasedAtTick is long purchased) RoomFact(body, "Purchased", DetailClock(purchased));
            if (deed.SaleLedgerSequence is long sale) RoomFact(body, "Sale transaction", $"#{sale}");
            if (deed.BuybackLedgerSequence is long buyback) RoomFact(body, "Buyback transaction", $"#{buyback}");
            if (deed.Status == CondoOwnershipStatus.PendingSale)
            {
                RoomFact(body, "Offer expires", DetailClock(deed.OfferExpiresAtTick));
                if (listed) RoomFact(body, "Next listing", FinanceMoney(op.PriceMinor));
                RoomNote(body, "Payment is due on first arrival.");
            }
            if (deed.EndReason.Length > 0) RoomNote(body, deed.EndReason);
            RoomMembers(body, deed.ResidentIds, "Residents");
        }
        else
        {
            RoomFact(body, "Asking sale price", FinanceMoney(op.PriceMinor));
            RoomNote(body, Session.DemandExplanation(id));
        }
        RoomNote(body, "Condominiums carry no recurring owner charges. A buyback refunds the recorded price and waits for residents to leave.");
    }

    private void RoomBooking(VBoxContainer body, long id, RoomOperation op)
    {
        body.AddChild(Heading("Hotel operation", 23));
        HotelActions(body,id);
        string wait = Session.HotelWaitReason(id);
        if (wait.Length > 0) RoomNote(body,wait);
        body.AddChild(PricingAction("hotel-rate", "Set nightly rate", id));
        RoomFact(body, "Current room", Session.HotelStateFor(id).ToString());
        RoomFact(body, "New nightly rate", FinanceMoney(op.PriceMinor));
        if (LocalRoomCatalog.Find(World.Rooms.First(r => r.Id == id).DefinitionId) != null)
            RoomNote(body, "Check-in starts at 15:00. Guests pay at midnight and check out at 11:00.");
        RoomFact(body, "Cleanliness", $"{op.Cleanliness}%");
        if (Session.HotelBookingFor(id) is { } stay)
        {
            PropertyLine(body);
            body.AddChild(Heading($"Booking #{stay.Id}", 22));
            HotelGuestActions(body,stay);
            RoomFact(body, "Nights booked", stay.Nights.ToString());
            RoomFact(body, "Agreed nightly rate", FinanceMoney(stay.AgreedNightlyPriceMinor));
            RoomFact(body, "Payment received", FinanceMoney(stay.ChargedMinor));
            if (stay.Status == HotelBookingStatus.Reserved) RoomFact(body, "Check-in deadline", DetailClock(stay.CheckInDeadline));
            else
            {
                RoomFact(body, "Checked in", DetailClock(stay.CheckedInAt));
                RoomFact(body, "Check-out due", DetailClock(stay.CheckoutAt));
            }
        }
        else RoomNote(body, "No party currently assigned.");
        foreach (var future in Session.HotelBookings.Where(b => b.RoomId == id && b.Status == HotelBookingStatus.Scheduled).OrderBy(StayStart))
        {
            PropertyLine(body);
            RoomNote(body,$"Reservation #{future.Id}  ·  {ExactMoney(future.AgreedNightlyPriceMinor)}/night");
            HotelGuestActions(body,future);
        }
        PropertyLine(body);
        body.AddChild(Heading("Hotel inventory  ·  whole tower", 22));
        var inventory = World.Rooms.Where(r => _rules.For(r.DefinitionId)?.Model == "Hotel")
            .Select(r => Session.HotelStateFor(r.Id)).ToLookup(state => state);
        foreach (var state in Enum.GetValues<HotelReadiness>())
            RoomFact(body, state == HotelReadiness.Available ? "Ready for check-in" : state.ToString(), inventory[state].Count().ToString("N0"));
    }

    private void RoomOrders(VBoxContainer body, RoomInstance room, BusinessRule rule, RoomOperation op)
    {
        long id = room.Id;
        if (Catalog.Get(room.DefinitionId).Dining != null)
        {
            DiningOrders(body, room, rule, op);
            return;
        }
        if (Session.ProductForRoom(id) is not { } item || Session.RetailPerformanceFor(id) is not { } sales) return;
        var title = Heading(item.Name, 23);
        title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        body.AddChild(title);
        if (Catalog.Get(room.DefinitionId).Shop is { } shop)
        {
            string need = item.Id == "shop-gifts" ? "Gifts" : shop.Need.Capitalize();
            RoomNote(body, $"Player-operated  ·  {need}  ·  {shop.Basket} basket");
            RoomFact(body, "Trading today", Session.TradingHours(id));
            var extension = ManageButton("extend-shop", "", () => ExtendTrading(id));
            UpdateShopExtension(extension, id, rule);
            body.AddChild(extension);
            RoomFact(body, "Browsing time", $"{shop.BrowseSeconds:N0} s");
            RoomFact(body, "Goods cost", $"{shop.GoodsPercent}% of suggested price");
        }
        RoomFact(body, "New order price", FinanceMoney(op.PriceMinor));
        RoomFact(body, "Suggested price", FinanceMoney(Session.ProductSuggestedPrice(id)));
        RoomFact(body, "Service time", $"{Session.ProductServiceSeconds(id):N0} s");
        RoomFact(body, "Incoming customers", sales.Traveling.ToString("N0"));
        if (item.Model == "Shop") RoomFact(body, "Browsing now", sales.Browsing.ToString("N0"));
        RoomFact(body, "Waiting outside", Session.PresentationFor(id).OutsideQueue.ToString("N0"));
        RoomFact(body, "Service slots used", WithCapacity(sales.Serving, sales.ServiceSlots));
        if (item.Model == "Food") RoomFact(body, "Restroom service", Session.HasRestroomService(id) ? "Covered" : "Unavailable");
        PropertyLine(body);
        body.AddChild(Heading($"Retained orders  ·  {sales.RetainedOrders:N0}", 22));
        RoomFact(body, "Arrivals", sales.Visits.ToString("N0"));
        RoomFact(body, "Completed purchases", sales.Completed.ToString("N0"));
        RoomFact(body, "Abandoned", sales.Abandoned.ToString("N0"));
        var orders = item.Model == "Food" ? Session.FoodOrders : Session.RetailOrders;
        foreach (var order in orders.Where(o => o.RoomId == id).TakeLast(5).Reverse())
        {
            var name = _rules.ProductFor(order.ProductId)?.Name ?? order.ProductId;
            body.AddChild(Wrap($"#{order.Id}  ·  {name}  ·  {order.Status}  ·  {FinanceMoney(order.AgreedPriceMinor)} agreed", 14, Muted));
        }
        RoomNote(body, "Accepted orders keep their price. Only completed service posts sales and supplies in Finances.");
    }

    private void RoomCrew(VBoxContainer body, long id)
    {
        if (Session.StaffSummaries.FirstOrDefault(s => s.DepotRoomId == id) is not { } team) return;
        body.AddChild(Heading("Service crew", 23));
        RoomFact(body, "Hired", team.Hired.ToString());
        RoomFact(body, "Available", team.Available.ToString());
        RoomFact(body, "Traveling", team.Traveling.ToString());
        RoomFact(body, "Working on site", team.Working.ToString());
        if (team.ElevatorCrew > 0) RoomFact(body, "On elevator duty", team.ElevatorCrew.ToString());
        RoomFact(body, "Returning or blocked", team.ReturningOrBlocked.ToString());
        RoomFact(body, "Staff route", team.Accessible ? "Connected" : "Blocked");
        var jobs = Session.ServiceTasks.Where(t => t.DepotRoomId == id && t.Status is not
            (ServiceTaskStatus.Completed or ServiceTaskStatus.Cancelled)).ToArray();
        body.AddChild(Heading($"Assigned jobs  ·  {jobs.Length}", 22));
        foreach (var job in jobs)
        {
            var button = ManageButton("detail-crew-" + job.Id, $"Job #{job.Id}  ·  {job.Status}  ·  Room #{job.RoomId}", () => ManageTask(job.Id));
            button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            body.AddChild(button);
        }
        RoomNote(body, "A dispatched worker must return before their next job.");
    }

    private void RoomOperations(VBoxContainer body, RoomInstance room, BusinessRule rule, RoomOperation op)
    {
        long id = room.Id;
        body.AddChild(Heading("Operating details", 23));
        RoomFact(body, "Hours", RoomHours(rule));
        RoomFact(body, "Minimum staff", rule.Staff.ToString());
        RoomFact(body, "Assigned staff", op.Staff.ToString());
        switch (rule.Model)
        {
            case "Utility":
                int provided = Session.IsAccessible(id) && op.Open && op.Staff > 0 ? rule.Capacity : 0;
                RoomFact(body, "Current supply here", $"{provided} slots");
                RoomFact(body, "Shared tower supply", $"{Session.UtilityCapacity} slots");
                RoomFact(body, "Room demand", $"{World.Rooms.Count} slots");
                break;
            case "Security":
                RoomFact(body, "Coverage here", Session.IsAccessible(id) && op.Open && op.Staff > 0 ? $"{rule.Capacity} people" : "Inactive");
                RoomFact(body, "Peak tower population", $"{Session.PeakPopulation:N0}");
                break;
            case "Parking":
                RoomFact(body, "Vehicles parked", $"{WithCapacity(Session.PresentationFor(id).Workload, rule.Capacity)} spaces");
                RoomFact(body, "Fee for new visits", FinanceMoney(op.PriceMinor));
                RoomNote(body, "Each driver pays the accepted fee on departure.");
                break;
            case "Cinema":
                RoomFact(body, "Program", ScreeningTitles[op.Film]);
                RoomNote(body, "Screenings start on even hours when the room is available.");
                break;
            case "Event":
                RoomFact(body, "Prepared event", op.EventPrepared ? DetailClock(op.NextEventTick) : "None");
                break;
            case "Advertising":
                RoomFact(body, "Daily contract rate", FinanceMoney(op.PriceMinor));
                RoomNote(body, "Contracts pay at midnight when the sign is operating and peak attendance has reached four.");
                break;
            case "Terminal":
                if (room.DefinitionId == "subway")
                {
                    RoomFact(body, "Station", SubwayStation, "subway");
                    RoomFact(body, "Line", SubwayLine, "subway");
                    RoomFact(body, "Size", SubwaySize(room));
                    RoomFact(body, "Station capacity", SubwayCapacity(rule), "people");
                    RoomFact(body, "At station", SubwayLoad(room.Id), "people");
                    RoomFact(body, "Train service", Session.OperatingWarning(room.Id) == "Operating" ? SubwayFlow(rule) : "Closed");
                    if (op.LastSubwayArrivals is int arrivals)
                        RoomFact(body, "Last train", FormattableString.Invariant($"{arrivals:N0} visitors  ·  {DetailClock(op.LastArrivalTick)}"));
                    RoomNote(body, SubwayEntrance(room));
                    RoomNote(body, SubwayTimetable(rule));
                }
                else RoomFact(body, "Tower arrivals", $"{Math.Min(4,rule.Capacity)} visitors");
                RoomFact(body, "Arrival interval", $"{rule.ArrivalIntervalSeconds:N0} s");
                break;
        }
        if (rule.Model is "Event" or "Cinema" or "Parking" || room.DefinitionId == "public-restroom")
            RoomFact(body, "Reserved including occupants", $"{Session.ReservedCapacity(id)} / {Session.FacilityCapacity(id)} places");
        RoomNote(body, Session.DemandExplanation(id));
    }

    private void RoomPayments(VBoxContainer body, long id, BusinessRule rule, RoomOperation op)
    {
        if (Session.ServiceFor(id) is { } service)
            body.AddChild(Surface(Wrap(ServiceTotals(service).TrimEnd(), 15, Ink), "10243a", 9, 6));
        if (Session.LeisureFor(id) is { } now)
            body.AddChild(Surface(Wrap(LeisureTotals(now).TrimEnd(), 15, Ink), "10243a", 9, 6));
        var entries = DetailPostings(id);
        var obligations = Session.PendingBills.SelectMany(b => b.Obligations).Where(o => o.RoomId == id).ToArray();
        body.AddChild(Heading($"Open billing day  ·  {DistrictDate(Session.Billing.LastSettledDay + 1)}", 23));
        long Amount(FinancialFlowKind kind) => entries.Where(e => FinanceClassification.Classify(e.Category,e.AmountMinor) == kind)
            .Sum(e => e.AmountMinor);
        long revenue = Amount(FinancialFlowKind.OperatingRevenue);
        long expenses = -Amount(FinancialFlowKind.OperatingExpense);
        bool retail = rule.Model is "Shop" or "Food";
        RoomFact(body, retail ? "Completed sales" : rule.Model == "Home" ? "Rent received" : "Operating income",
            FinanceMoney(revenue), "cash");
        if (retail)
        {
            RoomFact(body, "Receipts", entries.Count(e => e.Category is "Sales.Shop" or "Sales.Food").ToString("N0"));
            long supplies = -entries.Where(e => e.Category is "Operations.Goods" or "Operations.Ingredients").Sum(e => e.AmountMinor);
            RoomFact(body, "Supplies", FinanceMoney(supplies));
            RoomFact(body, "Other operating costs", FinanceMoney(expenses - supplies));
        }
        RoomFact(body, "Operating expenses", FinanceMoney(expenses), "dollar");
        RoomFact(body, "Operating result", FinanceMoney(revenue - expenses), "chart");
        RoomFact(body, rule.Model == "Condo" ? "Sale proceeds" : "Capital receipts", FinanceMoney(Amount(FinancialFlowKind.CapitalReceipt)));
        RoomFact(body, "Capital spending", FinanceMoney(-Amount(FinancialFlowKind.CapitalSpending)));
        if (Session.PendingBillingPeriods > 0) RoomNote(body, "Billing is awaiting settlement. This open period can span multiple days.");
        PropertyLine(body);
        body.AddChild(Heading("Outstanding invoices", 22));
        RoomFact(body, "Due to the tower", FinanceMoney(obligations.Where(o => o.AmountMinor > 0).Sum(o => o.AmountMinor)));
        RoomFact(body, "Due from the tower", FinanceMoney(-obligations.Where(o => o.AmountMinor < 0).Sum(o => o.AmountMinor)));
        PropertyLine(body);
        body.AddChild(Heading("Current daily estimates", 22));
        RoomFact(body, "Facility upkeep", FinanceMoney(rule.UpkeepMinor));
        RoomFact(body, "Wages", FinanceMoney(rule.StaffSalaryMinor * op.Staff));
        body.AddChild(ManageButton("detail-ledger", "View room transactions", () => OpenFinances(id)));
    }

    private void RoomService(VBoxContainer body, DirectoryRow row, RoomOperation op, ServiceTask[] tasks)
    {
        long id = row.RoomId;
        RequestServiceActions(body, id);
        body.AddChild(Heading("Room health", 23));
        RoomFact(body, "Condition", $"{op.Condition}%", "wrench", op.Condition);
        RoomFact(body, "Cleanliness", $"{op.Cleanliness}%", "plant", op.Cleanliness);
        UtilityConsumerCard(body, id);
        RoomFact(body, "Public route", Session.IsAccessible(id) ? "Connected" : "Blocked", "layers");
        var duty = Session.DiagnoseServiceAccess(id, Session.RoomCareFor(id)?.Kind == ServiceTaskKind.Maintenance
            ? TransportActivity.MaintenanceDuty : TransportActivity.HousekeepingDuty);
        RoomFact(body, "Upkeep route", duty.Status == RouteStatus.Reachable ? "Connected" : "Blocked", "service");
        if (duty.Status != RouteStatus.Reachable) RoomNote(body, duty.Reason);
        foreach (var task in tasks)
        {
            var crew = task.WorkerPersonId is long person ? $"Worker #{person}" : "Awaiting worker";
            RoomFact(body, $"{GameSession.DirectoryWork(task.Kind)} #{task.Id}", crew);
            RoomNote(body, task.Reason);
            if (task.Kind is ServiceTaskKind.Cleaning or ServiceTaskKind.CleaningAndMaintenance)
                RoomFact(body, "Cleaning cost on completion", FinanceMoney(_rules.Management.CleaningCostMinor));
            if (task.Kind is ServiceTaskKind.Maintenance or ServiceTaskKind.CleaningAndMaintenance)
                RoomFact(body, "Repair cost on completion", FinanceMoney(_rules.RepairCostMinor));
        }
        if (tasks.Length == 0) RoomNote(body, "No open service job for this room.");
        PropertyLine(body);
        var assessment = Session.DemandFor(id);
        body.AddChild(Heading("Room satisfaction", 22));
        RoomFact(body, "Current score", $"{row.Satisfaction} / 100", "smile", row.Satisfaction);
        foreach (var factor in assessment.Factors.OrderBy(f => f.Score)) RoomFact(body, factor.Name, $"{factor.Score} / 100");
        if (GameSession.CanInsulateModel(row.Model))
        {
            RoomFact(body, "Insulation", op.Insulated ? "Installed" : "None");
            RoomFact(body, "Noise index", $"{assessment.Neighborhood.Noise.Points} / 24");
        }
        foreach (var cause in assessment.Reasons) RoomNote(body, cause);
        if (row.Severity == 0 && assessment.Reasons.Count == 0) RoomNote(body, "No active problems recorded.");
    }
}
