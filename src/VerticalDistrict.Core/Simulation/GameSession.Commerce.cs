namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    private readonly SortedDictionary<long, FoodOrder> _foodOrders = new();
    private readonly SortedDictionary<long, HotelBooking> _hotelBookings = new();
    private readonly Dictionary<long, long> _foodByPerson = new();
    private readonly Dictionary<long, long> _bookingByPerson = new();
    private readonly SortedSet<long> _activeFoodOrders = new();
    private readonly SortedSet<long> _activeHotelBookings = new();
    private long _nextFoodOrderId = 1, _nextBookingId = 1;
    public IReadOnlyList<FoodOrder> FoodOrders => _foodOrders.Values.Where(order => OrderModel(order) == "Food").ToArray();
    public IReadOnlyList<HotelBooking> HotelBookings => _hotelBookings.Values.ToArray();
    public int FoodQueueCount(long roomId) => _foodOrders.Values.Count(o => o.RoomId == roomId && o.Status == FoodOrderStatus.Queued);
    public HotelBooking? HotelBookingFor(long roomId) => _hotelBookings.Values.LastOrDefault(b => b.RoomId == roomId
        && b.Status is HotelBookingStatus.Reserved or HotelBookingStatus.CheckedIn);
    private FoodOrder? FoodForPerson(long personId) => _foodByPerson.TryGetValue(personId, out var id) ? _foodOrders.GetValueOrDefault(id) : null;
    private HotelBooking? BookingForPerson(long personId) => _bookingByPerson.TryGetValue(personId, out var id) ? _hotelBookings.GetValueOrDefault(id) : null;
    public HotelReadiness HotelStateFor(long roomId)
    {
        var room = Room(roomId); var op = OperationFor(roomId);
        if (room == null || Rules.For(room.DefinitionId)?.Model != "Hotel" || op == null || !op.Open
            || op.Condition < 30 || !IsAccessible(roomId) || !HasUtilities(roomId)
            || HotelCatalog.Find(room.DefinitionId)?.StepFree == true && !HotelPath(room,true)) return HotelReadiness.Unavailable;
        var booking = HotelBookingFor(roomId);
        bool guest = booking == null &&
            _people.Values.Any(p => p.RoomId == roomId && p.Role == "Guest" && p.Activity != PersonActivity.Leaving);
        return HotelReadinessFor(op, booking, guest, booking == null && !guest ? HotelClaimedWork(roomId) : null);
    }

    private HotelReadiness HotelReadinessFor(RoomOperation op, HotelBooking? booking, bool guest, ServiceTask? work)
    {
        if (booking != null)
            return booking.Status == HotelBookingStatus.Reserved ? HotelReadiness.Reserved : HotelReadiness.Occupied;
        if (guest) return HotelReadiness.Occupied;
        if (work != null) return work.Kind == ServiceTaskKind.Maintenance ? HotelReadiness.Maintenance : HotelReadiness.Cleaning;
        if (op.Dirty || op.Cleanliness < 35 || StockFor(op.RoomId)?.DirtyLinen > 0) return HotelReadiness.Dirty;
        return HotelReadiness.Available;
    }
    private ServiceTask? HotelClaimedWork(long roomId) => RoomCareFor(roomId) is { Status: ServiceTaskStatus.Assigned or ServiceTaskStatus.Traveling or ServiceTaskStatus.InProgress } work ? work : null;
    private void CreateFoodOrder(RoomInstance room, long personId, RoomInstance origin, long available)
    {
        var id = _nextFoodOrderId; _nextFoodOrderId = checked(id + 1);
        var order = new FoodOrder(id, room.Id, personId, Tick, _operations[room.Id].PriceMinor,
            FoodOrderStatus.Traveling, 0, 0, 0, Tick + Rules.Management.FoodPatienceSeconds, 0,
            ProductForRoom(room.Id)!.Id, ProductServiceSeconds(room.Id)) { MemberVisit = _outings.ContainsKey(personId) };
        if (World.Catalog.Get(room.DefinitionId).Dining is { } venue)
        {
            // Reserve exactly once, before a second visitor can choose this seat.
            var plan = PlanDining(room, personId, _people[personId].Role, origin, available)
                ?? throw new InvalidOperationException("Dining choice must be validated before dispatch.");
            order = order with { Dining = new(plan.Channel, "Traveling", plan.Seat, venue.Mode == "Table") };
        }
        _foodOrders.Add(order.Id, order); _foodByPerson.Add(personId, order.Id); _activeFoodOrders.Add(order.Id);
    }
    private void CreateHotelBooking(RoomInstance room, long personId)
    {
        var id = _nextBookingId; _nextBookingId = checked(id + 1);
        var booking = new HotelBooking(id, room.Id, personId, Tick, _operations[room.Id].PriceMinor,
            Rules.For(room.DefinitionId)!.StayDays, Tick + Rules.Management.HotelArrivalTimeoutSeconds,
            0, 0, HotelBookingStatus.Reserved, 0, 0, "");
        _hotelBookings.Add(booking.Id, booking); _bookingByPerson.Add(personId, booking.Id); _activeHotelBookings.Add(booking.Id);
        ExpectHotelArrival(booking);
        ReadyForArrival(booking);
        SetOp(_operations[room.Id] with { ReservationPersonId = personId });
    }
    private void QueueFoodOrder(PersonState person)
    {
        if (FoodForPerson(person.Id) is not { Status: FoodOrderStatus.Traveling } order) { BeginLeave(person); return; }
        int browse = World.Catalog.Get(Room(order.RoomId)!.DefinitionId).Shop?.BrowseSeconds ?? 0;
        if (browse > 0)
        {
            long until = checked(Tick + browse);
            _foodOrders[order.Id] = order with { Status = FoodOrderStatus.Browsing, BrowseUntil = until };
            _people[person.Id] = person with { Activity = PersonActivity.Visiting, ActionAt = until,
                Satisfaction = DemandFor(person.RoomId).Satisfaction };
            return;
        }
        JoinCheckout(person, order);
    }

    private void JoinCheckout(PersonState person, FoodOrder order)
    {
        _foodOrders[order.Id] = order with { Status = FoodOrderStatus.Queued,
            Dining = order.Dining is { } meal ? meal with { Stage = "Queue" } : null, QueuedAt = Tick, PatienceUntil = Tick + Rules.Management.FoodPatienceSeconds };
        _people[person.Id] = person with { Activity = PersonActivity.WaitingForService, ActionAt = Tick + Rules.Management.FoodPatienceSeconds,
            Satisfaction = DemandFor(person.RoomId).Satisfaction };
    }
    private bool CheckInHotel(PersonState person)
    {
        if (BookingForPerson(person.Id) is not { Status: HotelBookingStatus.Reserved } booking) return false;
        if (Tick > booking.CheckInDeadline || _operations[person.RoomId].Dirty || HotelClaimedWork(person.RoomId) != null)
        { CancelBooking(booking, "The assigned room was not ready before the check-in deadline."); return false; }
        bool nightly = IsLocalHotel(booking);
        if (nightly && (Day != FirstNight(booking) || Hour < 15))
        { CancelBooking(booking, "The local check-in window has closed."); return false; }
        var charge = nightly ? 0 : checked(booking.AgreedNightlyPriceMinor * booking.Nights);
        if (!nightly && !PayFromWallet(person.Id, new(person.RoomId, charge, "Sales.Hotel", $"Booking #{booking.Id}, guest #{person.Id}: {booking.Nights} nights at the agreed rate, paid on room arrival.")))
        { CancelBooking(booking, "The check-in charge could not be completed."); return false; }
        var checkout = HotelClock(FirstNight(booking) + booking.Nights,11);
        _hotelBookings[booking.Id] = booking with { Status = HotelBookingStatus.CheckedIn, CheckedInAt = Tick, CheckoutAt = checkout, ChargedMinor = charge,
            Plan = booking.Plan is { } plan ? ReleaseDesk(plan) with { WaitSeconds = Tick - plan.WaitSince } : null };
        _activeHotelBookings.Remove(booking.Id);
        int satisfaction = DemandFor(person.RoomId).Satisfaction;
        foreach (long member in booking.Members)
        {
            _people[member] = _people[member] with { Activity = PersonActivity.Visiting, ActionAt = checkout, Satisfaction = satisfaction };
            _prestigeHotel.GuestScores[member] = satisfaction;
            RecordPrestigeRating(_people[member]);
        }
        CountService();
        RecordManagementOutcome(person.RoomId, true);
        return true;
    }
    private void CancelBooking(HotelBooking booking, string reason)
    {
        if (booking.Status is not (HotelBookingStatus.Reserved or HotelBookingStatus.Scheduled)) return;
        _prestigeHotel.VipBookings.Remove(booking.Id);
        _hotelBookings[booking.Id] = booking with { Status = HotelBookingStatus.Cancelled, FinishedAt = Tick, EndReason = reason,
            Plan = booking.Plan is { } plan ? ReleaseDesk(plan) : null };
        _activeHotelBookings.Remove(booking.Id);
        if (_operations.TryGetValue(booking.RoomId, out var op) && op.ReservationPersonId == booking.PersonId)
            SetOp(op with { ReservationPersonId = null });
        RecordManagementOutcome(booking.RoomId, false);
    }
    private void CheckOutHotel(PersonState person)
    {
        if (BookingForPerson(person.Id) is not { Status: HotelBookingStatus.CheckedIn } booking) return;
        CheckOutHotel(booking);
    }

    private void CheckOutHotel(HotelBooking booking)
    {
        RecordHotelDeparture(booking);
        // A demolition can already have redirected the guest. The inventory belongs to the booking.
        _hotelBookings[booking.Id] = booking with { Status = HotelBookingStatus.CheckedOut, FinishedAt = Tick,
            EndReason = IsLocalHotel(booking) ? "Checked out. Only occupied nights were billed." : Tick >= booking.CheckoutAt ? "Scheduled check-out; prepaid charge retained." : "Stay ended early; prepaid charge retained." };
        if (_operations.TryGetValue(booking.RoomId, out var op))
            SetOp(op with { Dirty = true, Cleanliness = Math.Min(op.Cleanliness, 20), ReservationPersonId = null });
        if (Room(booking.RoomId) != null) HotelLinenFor(booking);
    }
    private void AbandonFoodOrder(FoodOrder order)
    {
        if (order.Status is FoodOrderStatus.Completed or FoodOrderStatus.Abandoned)
        {
            CancelDining(order);
            return;
        }
        _foodOrders[order.Id] = order with { Status = FoodOrderStatus.Abandoned, FinishedAt = Tick };
        _activeFoodOrders.Remove(order.Id);
        CancelDining(order);
        RecordManagementOutcome(order.RoomId, false);
    }
    private void UpdateCommerce()
    {
        AdvanceDining();
        AdvanceHotelArrivals();
        foreach (var roomGroup in _activeFoodOrders.Select(id => _foodOrders[id])
            .GroupBy(o => o.RoomId).ToArray())
        {
            var room = Room(roomGroup.Key); var op = OperationFor(roomGroup.Key); var rule = room == null ? null : Rules.For(room.DefinitionId);
            var ready = room != null && op != null && rule != null && Ready(room, op, rule);
            var serving = 0;
            foreach (var order in roomGroup.OrderBy(o => o.Id))
            {
                if (op == null || !op.Open || rule == null || CounterStock(order.RoomId) == 0 || !DuringHours(op, rule)
                    || (Tick >= order.PatienceUntil && order.Status is FoodOrderStatus.Traveling or FoodOrderStatus.Queued)
                    || (order.MemberVisit && OutingFor(order.PersonId) is { } outing &&
                        (Tick >= outing.ResumeUntil || !_operations[outing.OriginRoomId].Open ||
                         TenantForPerson(order.PersonId)?.Status is TenancyStatus.Departing or TenancyStatus.Ended)))
                { AbandonFoodOrder(order); continue; }
                if (order.Status == FoodOrderStatus.Browsing)
                {
                    if (Tick < order.BrowseUntil) continue;
                    if (!ready || !WantsCheckout(order, rule)) AbandonFoodOrder(order);
                    else JoinCheckout(_people[order.PersonId], order);
                    continue;
                }
                if (order.Status != FoodOrderStatus.Serving) continue;
                if (order.Dining is { } meal)
                {
                    if (!ready)
                    {
                        if (Tick >= order.PatienceUntil) AbandonFoodOrder(order);
                        else
                        {
                            long resume = order.CompletesAt + 1;
                            _foodOrders[order.Id] = order with { CompletesAt = resume, Dining = meal with { ReadyAt = resume } };
                            _people[order.PersonId] = _people[order.PersonId] with { ActionAt = resume };
                        }
                    }
                    else if (Tick >= order.CompletesAt) FinishPreparation(order, rule);
                    continue;
                }
                if (op.Staff < rule.Staff || serving++ >= op.Staff)
                {
                    // A dismissed service slot cannot keep working. Its unpurchased order rejoins
                    // the queue with its existing patience and quote; a future slot starts fresh work.
                    _foodOrders[order.Id] = order with { Status = FoodOrderStatus.Queued, ServiceStartedAt = 0, CompletesAt = 0 };
                    if (_people.TryGetValue(order.PersonId, out var queued)) _people[queued.Id] = queued with { Activity = PersonActivity.WaitingForService, ActionAt = order.PatienceUntil };
                    continue;
                }
                if (!ready)
                {
                    if (Tick >= order.PatienceUntil) AbandonFoodOrder(order);
                    else
                    {
                        _foodOrders[order.Id] = order with { CompletesAt = order.CompletesAt + 1 };
                        if (_people.TryGetValue(order.PersonId, out var waiting)) _people[waiting.Id] = waiting with { ActionAt = order.CompletesAt + 1 };
                    }
                    continue;
                }
                if (Tick < order.CompletesAt) continue;
                if (rule.Model == "Shop" && !ShoppingFundsAvailable(order.PersonId, order.ProductId, order.AgreedPriceMinor))
                { AbandonFoodOrder(order); continue; }
                if (!PayOrder(order, rule)) continue;
                if (rule.Model == "Food") FulfilNeed(order, "Meal");
                _foodOrders[order.Id] = order with { Status = FoodOrderStatus.Completed, FinishedAt = Tick };
                _activeFoodOrders.Remove(order.Id);
                if (_people.TryGetValue(order.PersonId, out var customer))
                    _people[customer.Id] = customer with { Activity = PersonActivity.Visiting, ActionAt = rule.Model == "Shop" ? Tick : Tick + rule.VisitSeconds,
                        Satisfaction = DemandFor(order.RoomId).Satisfaction };
                CountService();
                RecordManagementOutcome(order.RoomId, true);
            }
            if (!ready) continue;
            if (World.Catalog.Get(room!.DefinitionId).Dining is { } profile)
            {
                StartKitchen(room.Id, profile);
                continue;
            }
            var slots = op!.Staff - roomGroup.Count(o => _foodOrders[o.Id].Status == FoodOrderStatus.Serving);
            foreach (var order in roomGroup.Select(o => _foodOrders[o.Id]).Where(o => o.Status == FoodOrderStatus.Queued)
                .OrderBy(o => o.QueuedAt).ThenBy(o => o.Id).Take(Math.Max(0, slots)).ToArray())
            {
                _foodOrders[order.Id] = order with { Status = FoodOrderStatus.Serving, ServiceStartedAt = Tick, CompletesAt = checked(Tick + order.AgreedServiceSeconds) };
                var person = _people[order.PersonId];
                _people[person.Id] = person with { Activity = PersonActivity.BeingServed, ActionAt = checked(Tick + order.AgreedServiceSeconds) };
            }
        }
        if (Tick % 60 == 0) TrimBusinessHistory();
    }
    private bool BusinessActorMustLeave(PersonState person)
        => TenantForPerson(person.Id)?.Status is TenancyStatus.Departing or TenancyStatus.Ended
            || FoodForPerson(person.Id)?.Status == FoodOrderStatus.Abandoned
            || BookingForPerson(person.Id)?.Status is HotelBookingStatus.Cancelled or HotelBookingStatus.CheckedOut;
    private void OnBusinessActorRemoved(PersonState person, bool abandoned)
    {
        if (FoodForPerson(person.Id) is { } order) AbandonFoodOrder(order);
        if (BookingForPerson(person.Id) is { } booking) CancelBooking(booking, abandoned ? "The guest abandoned travel before check-in." : "The guest left before check-in.");
        if (TenantForPerson(person.Id) is { } tenant) FinishTenantDeparture(tenant.Id);
        TrimBusinessHistory();
    }
    private void CloseBusiness(long roomId)
    {
        if (!_offices.ContainsKey(roomId) && TenantFor(roomId) is { } tenant) RequestTenantDeparture(tenant, "The manager closed this facility.");
        foreach (var order in _foodOrders.Values.Where(o => o.RoomId == roomId).ToArray()) AbandonFoodOrder(order);
        foreach (var hold in _hotelBookings.Values.Where(b => b.RoomId == roomId && b.Status == HotelBookingStatus.Scheduled).ToArray())
            if (!MoveHotelBooking(hold.Id,0).Success) CancelBooking(hold,"Room closed before arrival. No payment taken.");
        if (HotelBookingFor(roomId) is { Status: HotelBookingStatus.Reserved } booking) CancelBooking(booking, "The manager closed the room before check-in. No charge was taken.");
    }
    private bool HasDemolitionObligations(long roomId)
        => TenantFor(roomId) != null || HotelBookingFor(roomId) != null
            || _hotelBookings.Values.Any(b => b.RoomId == roomId && b.Status == HotelBookingStatus.Scheduled)
            || OperationFor(roomId)?.EventPrepared == true
            || _activeFoodOrders.Any(id => _foodOrders[id].RoomId == roomId)
            || _serviceTasks.Values.Any(task => ServiceTaskIsClaimed(task)
                && (task.RoomId == roomId || task.DepotRoomId == roomId));

    private string DescribeDemolitionObligations(long roomId)
    {
        var consequences = new List<string>();
        if (TenantFor(roomId) is { } tenant)
            consequences.Add($"End lease #{tenant.Id} and release {tenant.MemberIds.Length} assignments.");
        if (HotelBookingFor(roomId) is { } stay)
        {
            if (stay.Status == HotelBookingStatus.Reserved)
                consequences.Add($"Cancel booking #{stay.Id} at no charge.");
            else
                consequences.Add(IsLocalHotel(stay) ? $"End stay #{stay.Id}. No further nights will be charged." : FormattableString.Invariant($"End stay #{stay.Id}. Keep the prepaid ${stay.ChargedMinor / 100m:N2}."));
        }
        int holds = _hotelBookings.Values.Count(b => b.RoomId == roomId && b.Status == HotelBookingStatus.Scheduled);
        if (holds > 0) consequences.Add($"Move {holds} future reservations where possible. Unmatched holds are cancelled without charge.");
        int orders = _activeFoodOrders.Count(id => _foodOrders[id].RoomId == roomId);
        if (orders > 0) consequences.Add(orders == 1 ? "Cancel 1 unpaid order." : $"Cancel {orders} unpaid orders.");
        if (OperationFor(roomId)?.EventPrepared == true)
            consequences.Add("Cancel the scheduled event. Preparation costs stay paid.");
        else if (Room(roomId) is { } room && Rules.For(room.DefinitionId)?.Model is "Cinema" or "Event" or "Leisure" or "LocalLeisure"
            && ReservedCapacity(roomId) > 0)
            consequences.Add("End the show. Keep completed admissions only.");
        if (ServiceTaskForRoom(roomId) != null) consequences.Add("Cancel service here at no charge.");
        int jobs = _serviceTasks.Values.Count(task => task.DepotRoomId == roomId
            && task.RoomId != roomId && ServiceTaskIsClaimed(task));
        if (jobs > 0) consequences.Add(jobs == 1 ? "Requeue 1 depot job." : $"Requeue {jobs} depot jobs.");
        return string.Join(" ", consequences);
    }

    // Called only after displacement is accepted. Finish each agreement under its normal
    // policy before detaching its live indexes. Ledger receipts and daily reports survive.
    private void ResolveDemolitionObligations(long roomId)
    {
        CloseBusiness(roomId);
        if (HotelBookingFor(roomId) is { Status: HotelBookingStatus.CheckedIn } stay)
            CheckOutHotel(stay);
        CancelRoomServiceTasks(roomId);
        RemoveBusinessRoom(roomId);
        RemoveOwnershipRoom(roomId);
    }
    private void RemoveBusinessRoom(long roomId)
    {
        foreach (var b in _hotelBookings.Values.Where(b => b.LuggageRoomId == roomId || b.DeskRoomId == roomId).ToArray())
        {
            if (b.DeskRoomId == roomId) ReleaseKeyDesk(b);
            else _hotelBookings[b.Id] = b with { Plan = b.Plan! with { LuggageRoomId = null } };
        }
        _companyByRoom.Remove(roomId);
        _offices.Remove(roomId);
        _selectedProducts.Remove(roomId);
        foreach (var tenant in _tenants.Values.Where(t => t.RoomId == roomId).ToArray())
        { _tenants.Remove(tenant.Id); foreach (var id in tenant.MemberIds) { ClearRoleLink(id); _tenantMembers.Remove(id); if (!_people.ContainsKey(id)) CloseWallet(id); } }
        foreach (var order in _foodOrders.Values.Where(o => o.RoomId == roomId).ToArray()) { ForgetOrder(order); _activeFoodOrders.Remove(order.Id); }
        foreach (var booking in _hotelBookings.Values.Where(b => b.RoomId == roomId).ToArray()) { _hotelBookings.Remove(booking.Id); foreach (long member in booking.Members) _bookingByPerson.Remove(member); _activeHotelBookings.Remove(booking.Id); }
    }
    private void ForgetOrder(FoodOrder order)
    {
        _diningTimers.Remove(order.Id);
        _foodOrders.Remove(order.Id);
        if (_foodByPerson.GetValueOrDefault(order.PersonId) == order.Id) _foodByPerson.Remove(order.PersonId);
    }
    private void TrimBusinessHistory()
    {
        foreach (var order in _foodOrders.Values.Where(o => o.Status is FoodOrderStatus.Completed or FoodOrderStatus.Abandoned)
            .Where(o => !_diningTimers.Contains(o.Id) && (!_people.ContainsKey(o.PersonId) || _foodByPerson.GetValueOrDefault(o.PersonId) != o.Id)).OrderByDescending(o => o.Id).Skip(Rules.Management.BusinessHistoryLimit).ToArray())
        { ForgetOrder(order); }
        foreach (var booking in _hotelBookings.Values.Where(b => b.Status is HotelBookingStatus.CheckedOut or HotelBookingStatus.Cancelled)
            .Where(b => !b.Members.Any(_people.ContainsKey)).OrderByDescending(b => b.Id).Skip(Rules.Management.BusinessHistoryLimit).ToArray())
        { _hotelBookings.Remove(booking.Id); foreach (long member in booking.Members) _bookingByPerson.Remove(member); }
        foreach (var tenant in _tenants.Values.Where(t => t.Status == TenancyStatus.Ended
            && !_pendingBilling.Any(batch => batch.Obligations.Any(o => o.TenantId == t.Id))).OrderByDescending(t => t.Id).Skip(Rules.Management.BusinessHistoryLimit).ToArray())
        { _tenants.Remove(tenant.Id); foreach (var id in tenant.MemberIds) _tenantMembers.Remove(id); }
    }
}
