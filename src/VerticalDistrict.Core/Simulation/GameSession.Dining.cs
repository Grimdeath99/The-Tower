namespace VerticalDistrict.Core.Simulation;

// Attached to the existing, quoted FoodOrder. Completed on that record means paid.
// A seat can still be in use after payment or after a guest starts walking home.
public sealed record DiningOrder(string Channel, string Stage, int Seat, bool AtTable,
    long PrepAt = 0, long ReadyAt = 0, long ServedAt = 0, long ReleaseAt = 0, long ClearAt = 0);
public sealed record DiningNeeds(long Day, bool Meal, bool Drink, bool Snack);
public sealed record DiningStatus(int Preparing, int Waiting, int Seated, int Held, int Clearing, int Ready, string Constraint);
public sealed record DiningTotals(long RoomId, long Day, int Completed = 0, int Pickup = 0, int DineIn = 0,
    int Abandoned = 0, long WaitSeconds = 0);
public sealed record DiningReport(int Completed, int Diners, int Pickup, int DineIn, int Abandoned,
    int? AverageWaitSeconds, int? SeatUsePercent, long GrossMinor, long ContributionMinor);

public sealed partial class GameSession
{
    // Only paid handoffs and occupied/clearing places need ticking after settlement.
    private readonly SortedSet<long> _diningTimers = [];
    private readonly SortedDictionary<long, DiningTotals> _diningToday = new();

    public DiningOrder? DiningOrderFor(long personId) => FoodForPerson(personId)?.Dining;
    private DiningProfile? DiningProfileFor(long roomId) =>
        Room(roomId) is { } room ? World.Catalog.Get(room.DefinitionId).Dining : null;

    private IEnumerable<FoodOrder> LiveDining(long roomId) =>
        _activeFoodOrders.Concat(_diningTimers).Select(id => _foodOrders[id])
            .Where(o => o.RoomId == roomId && o.Dining != null);

    public IEnumerable<DiningOrder> DiningOrdersFor(long roomId) => LiveDining(roomId).Select(o => o.Dining!);

    private int FreeSeat(long roomId, DiningProfile profile)
    {
        if (profile.Seats == 0) return -1;
        var taken = LiveDining(roomId).Select(o => o.Dining!.Seat).ToHashSet();
        return Enumerable.Range(0, profile.Seats).FirstOrDefault(i => !taken.Contains(i), -1);
    }

    private DiningTotals Totals(long id) => _diningToday.TryGetValue(id, out var totals) && totals.Day == Day
        ? totals : new(id, Day);

    public DiningStatus DiningFor(long roomId)
    {
        var orders = LiveDining(roomId).Select(o => o.Dining!).ToArray();
        int seated = orders.Count(d => d.AtTable && d.Stage is "Queue" or "Preparing" or "Ready" || d.Stage == "Eating");
        int clearing = orders.Count(d => d.Stage == "Clearing");
        int held = orders.Count(d => d.Seat >= 0) - seated - clearing;
        int waiting = orders.Count(d => d.Stage == "Queue");
        int preparing = orders.Count(d => d.Stage == "Preparing");
        var issue = OperatingWarning(roomId);
        if (DiningProfileFor(roomId) is { } profile && issue == "Operating")
        {
            if (_operations[roomId].KitchenNext > Tick * profile.PrepPerHour) issue = "Kitchen at capacity";
            else if (profile.Seats > 0 && seated + held + clearing == profile.Seats)
                issue = profile.Mode == "Mixed" ? "No clean tables · pickup open" : "No clean tables";
            else if (waiting > 0 && profile.Mode == "Table") issue = "Waiting for a server";
        }
        return new(preparing, waiting, seated, held, clearing, orders.Count(d => d.Stage == "Ready"), issue);
    }

    public DiningReport DiningReport(long? roomId = null)
    {
        var rooms = World.Rooms.Where(r => World.Catalog.Get(r.DefinitionId).Dining != null
            && (!roomId.HasValue || r.Id == roomId)).ToArray();
        var rows = _diningToday.Values.Where(t => t.Day == Day && (!roomId.HasValue || roomId == t.RoomId)).ToArray();
        var ids = rows.Select(t => t.RoomId).Concat(rooms.Select(r => r.Id)).ToHashSet();
        int seats = rooms.Sum(r => World.Catalog.Get(r.DefinitionId).Dining!.Seats);
        int seated = rooms.Sum(r => DiningFor(r.Id).Seated);
        int pickup = rows.Sum(t => t.Pickup), dineIn = rows.Sum(t => t.DineIn), served = pickup + dineIn;
        long gross = 0, contribution = 0;
        var start = (Day - 1) * 86400 - ClockOriginSeconds;
        foreach (var e in World.Ledger)
        {
            if (e.TimestampTicks < start || e.EntityId is not long id || !ids.Contains(id)) continue;
            if (e.Category == "Sales.Food") gross += e.AmountMinor;
            if (FinanceClassification.Classify(e.Category, e.AmountMinor) is FinancialFlowKind.OperatingRevenue or FinancialFlowKind.OperatingExpense)
                contribution += e.AmountMinor;
        }
        return new(rows.Sum(t => t.Completed), served, pickup, dineIn, rows.Sum(t => t.Abandoned),
            served == 0 ? null : (int)(rows.Sum(t => t.WaitSeconds) / served),
            seats == 0 ? null : seated * 100 / seats, gross, contribution);
    }

    // One kitchen for both channels. A tick of fractional remainder survives a start.
    // Time spent idle never turns into a burst of banked reservations.
    private void StartKitchen(long roomId, DiningProfile profile)
    {
        var op = _operations[roomId];
        long now = Tick * profile.PrepPerHour;
        if (op.KitchenNext > now) return;
        var first = LiveDining(roomId).Where(o => o.Status == FoodOrderStatus.Queued)
            .OrderBy(o => o.QueuedAt).ThenBy(o => o.Id).FirstOrDefault();
        if (first == null || profile.Mode == "Table" && Tick < first.QueuedAt + 30) return;
        long anchor = op.KitchenNext > now - profile.PrepPerHour ? op.KitchenNext : now;
        SetOp(op with { KitchenNext = checked(anchor + 3600) });
        long ready = Tick + first.AgreedServiceSeconds;
        _foodOrders[first.Id] = first with { Status = FoodOrderStatus.Serving,
            ServiceStartedAt = Tick, CompletesAt = ready,
            Dining = first.Dining! with { Stage = "Preparing", PrepAt = Tick, ReadyAt = ready } };
        _people[first.PersonId] = _people[first.PersonId] with { Activity = PersonActivity.BeingServed, ActionAt = ready };
    }

    private void FinishPreparation(FoodOrder order, BusinessRule rule)
    {
        if (!PayOrder(order, rule)) return;
        _activeFoodOrders.Remove(order.Id);
        var d = order.Dining!;
        var ready = order with { Status = FoodOrderStatus.Completed, FinishedAt = Tick,
            Dining = d with { Stage = "Ready", ReadyAt = Tick } };
        _foodOrders[order.Id] = ready;
        _diningTimers.Add(order.Id);
        var totals = Totals(order.RoomId);
        _diningToday[order.RoomId] = totals with { Completed = totals.Completed + 1 };
        _people[order.PersonId] = _people[order.PersonId] with { Activity = PersonActivity.Visiting,
            ActionAt = Tick + HandoffSeconds(d.AtTable), Satisfaction = DemandFor(order.RoomId).Satisfaction };
    }

    private static int HandoffSeconds(bool table) => table ? 30 : 10;
    private const int ClearSeconds = 60;

    private FoodOrder CollectMeal(FoodOrder order)
    {
        var d = order.Dining!;
        // During demolition the shell has already gone. The frozen product still
        // identifies the original kitchen and its fulfilment policy.
        var profile = World.Catalog.Get(Rules.ProductFor(order.ProductId)!.FacilityId!).Dining!;
        bool pickup = d.Channel == "Pickup";
        long cycle = profile.CycleMinutes * 60L;
        long finish = pickup ? Tick : Math.Max(Tick + 30, (d.AtTable ? order.QueuedAt : Tick) + cycle - ClearSeconds);
        var served = order with { Dining = d with { ServedAt = Tick, Stage = pickup ? "Done" : "Eating",
            ReleaseAt = finish, ClearAt = pickup ? 0 : finish + ClearSeconds } };
        _foodOrders[order.Id] = served;
        if (pickup) _diningTimers.Remove(order.Id);
        var totals = Totals(order.RoomId);
        _diningToday[order.RoomId] = totals with { WaitSeconds = totals.WaitSeconds + Tick - order.QueuedAt,
            Pickup = totals.Pickup + (pickup ? 1 : 0), DineIn = totals.DineIn + (pickup ? 0 : 1) };
        FulfilNeed(order, profile.Need);
        _people[order.PersonId] = _people[order.PersonId] with { ActionAt = finish };
        CountService();
        RecordManagementOutcome(order.RoomId, true);
        return served;
    }

    private void StartClearing(FoodOrder order)
    {
        _foodOrders[order.Id] = order with { Dining = order.Dining! with
            { Stage = "Clearing", ReleaseAt = Tick, ClearAt = Tick + ClearSeconds } };
        _diningTimers.Add(order.Id);
    }

    private void AdvanceDining()
    {
        if (_diningTimers.Count == 0) return;
        foreach (var id in _diningTimers.ToArray())
        {
            var order = _foodOrders[id];
            var d = order.Dining!;
            if (d.Stage == "Ready" && Tick >= d.ReadyAt + HandoffSeconds(d.AtTable)) CollectMeal(order);
            else if (d.Stage == "Eating" && Tick >= d.ReleaseAt) StartClearing(order);
            else if (d.Stage == "Clearing" && Tick >= d.ClearAt)
            {
                _diningTimers.Remove(id);
                _foodOrders[id] = order with { Dining = d with { Stage = order.Status == FoodOrderStatus.Abandoned ? "Cancelled" : "Done" } };
            }
        }
    }

    private void CancelDining(FoodOrder order)
    {
        if (order.Dining == null) return;
        // Already paid: complete the promised handoff before a forced departure.
        if (order.Dining.Stage == "Ready") order = CollectMeal(order);
        if (order.Dining!.Stage == "Eating") StartClearing(order);
        if (order.Status is FoodOrderStatus.Completed or FoodOrderStatus.Abandoned) return;
        var totals = Totals(order.RoomId);
        _diningToday[order.RoomId] = totals with { Abandoned = totals.Abandoned + 1 };
        var cancelled = _foodOrders[order.Id] with { Dining = order.Dining with { Stage = "Cancelled" } };
        if (order.Dining.AtTable && order.QueuedAt > 0) StartClearing(cancelled);
        else _foodOrders[order.Id] = cancelled;
    }
}
