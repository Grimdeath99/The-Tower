using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    private void UpdateBusinesses()
    {
        SkipReservedPassengerIds();
        UpdateOwnerships();
        UpdateTenancies();
        ScheduleOfficeWorkers();
        if (!DailyTrafficEnabled) return;
        UpdateCustomerDemand();
        if (_visitorWindows.Count > 0) ScheduleVisitorWindows();
        foreach (var room in World.Rooms.OrderBy(r => r.Id))
        {
            var rule = Rules.For(room.DefinitionId);
            if (rule == null || !_operations.TryGetValue(room.Id, out var op)) continue;
            if (!AutoVisits(room.Id) || !Ready(room, op, rule)) continue;
            if (LocalRoomCatalog.Find(room.DefinitionId) is { HasVisitors: true } local)
            {
                if (ExternalDemand(room.Id) && Entrance is { } lobby)
                {
                    int minute = Hour * 60 + Minute;
                    long openingDay = minute < local.OpenMinute ? Day - 1 : Day;
                    int requests = local.ScheduledVisits(minute, room.Id, openingDay);
                    for (int i = 0; i < requests; i++)
                        if (!ScheduleLocalVisit(room, rule, lobby)) break;
                }
                continue;
            }
            var count = ReservedCapacity(room.Id);
            switch (rule.Model)
            {
                case "Hotel":
                    OfferHotelStay(room,rule,op);
                    break;
                case "Parking":
                    if (count < rule.Capacity && Tick - op.LastArrivalTick >= rule.ArrivalIntervalSeconds)
                    {
                        if (RandomValue() % 100 < DemandFor(room.Id).Score)
                            Spawn(room, "Driver", rule.VisitSeconds);
                        else SetOp(op with { LastArrivalTick = Tick });
                    }
                    break;
                case "Cinema":
                    // Original screenings every two hours. Capacity is reserved during physical arrival.
                    if (Hour % 2 == 0 && Minute == 0 && Tick - op.LastArrivalTick >= 3600 && count == 0)
                        for (var i = 0; i < rule.Capacity; i++) Spawn(room, "Audience", rule.VisitSeconds);
                    break;
                case "Event":
                    if (op.EventPrepared && Tick >= op.NextEventTick && count == 0)
                    {
                        SetOp(op with { EventPrepared = false, LastArrivalTick = Tick });
                        for (var i = 0; i < rule.Capacity; i++) Spawn(room, "Attendee", rule.VisitSeconds);
                        Notice($"The event in room {room.Id} is admitting attendees.");
                    }
                    break;
                case "Terminal":
                    if (Tick - op.LastArrivalTick >= rule.ArrivalIntervalSeconds)
                        ReceiveTerminalVisitors(room, rule, op);
                    break;
            }
        }
    }

    private bool ScheduleLocalVisit(RoomInstance room, BusinessRule rule, RoomInstance lobby)
    {
        // Each walk-in has a fresh visitor identity. Only entering the destination
        // charges a ticket, so neither the clock rolling over nor a reload can sell it twice.
        if (rule.Model == "LocalLeisure") return Spawn(room, "Audience", rule.VisitSeconds).HasValue;
        CountCandidate();
        if (rule.Model == "Food" && FoodFit(room, _nextPersonId, "Customer", lobby, 3 * 3600, null) <= 0)
            return false;
        return Spawn(room, "Customer", rule.VisitSeconds).HasValue;
    }

    private void ReceiveTerminalVisitors(RoomInstance terminal, BusinessRule rule, RoomOperation op)
    {
        if (terminal.DefinitionId == "subway")
        {
            int arrivals = ReceiveTrain(terminal, rule);
            SetOp(op with { LastArrivalTick = Tick, LastSubwayArrivals = arrivals });
            return;
        }
        int requests = Math.Min(4, rule.Capacity);
        // Discover storefronts once per arrival. Each visitor still checks current
        // reservations, route, wallet and demand after the previous admission.
        var stores = World.Rooms.Where(r => Rules.For(r.DefinitionId)?.Model is "Food" or "Shop").ToArray();
        for (int i = 0; i < requests; i++)
        {
            if (ServiceCustomer(terminal) || LeisureCustomer(terminal)) continue;
            if (stores.Length > 0 && ChooseCustomerDestination(stores, terminal) is { } target)
                Spawn(target, "Tourist", 1200, terminal.Floor, terminal.X);
        }
        SetOp(op with { LastArrivalTick = Tick });
    }

    private long? Spawn(RoomInstance room, string role, long duration, int? sourceFloor = null, int? sourceX = null, long? memberId = null)
    {
        if (!AutoVisits(room.Id) || CounterStock(room.Id) == 0 || _people.Count >= TrafficSlotLimit) return null;
        var rule = Rules.For(room.DefinitionId)!; var op = _operations[room.Id]; var entrance = Entrance;
        if (role != "Customer") CountCandidate();
        if (entrance == null || rule.Model is not ("Leisure" or "PublicService") && ReservedCapacity(room.Id) >= rule.Capacity || !Ready(room, op, rule)) return null;
        if ((!memberId.HasValue && _nextPersonId == long.MaxValue) || (rule.Model is "Food" or "Shop" && _nextFoodOrderId == long.MaxValue)
            || (rule.Model == "Hotel" && _nextBookingId == long.MaxValue)) return null;
        // Reservation, person creation, and route ownership happen only after a valid route is accepted.
        var id = memberId ?? _nextPersonId;
        // A host-owned journey takes priority even if it uses an existing lease member's ID.
        if (_people.ContainsKey(id) || Transport.JourneyFor(id) != null || LinkedRoleBusy(id) || !CanAffordVisit(id, room)) return null;
        var result = Transport.RequestJourney(id, sourceFloor ?? entrance.Floor, sourceX ?? entrance.X, WorkerOrigin(room, id).Floor, room.X, false, 600);
        if (!result.Success) { NoteBlock(room.Id, result.Message); Transport.CancelJourney(id); Transport.ForgetJourney(id); return null; }
        if (!memberId.HasValue) _nextPersonId = checked(id + 1);
        _people.Add(id, new PersonState(id, room.Id, role, PersonActivity.Arriving, duration, Tick, Reputation));
        _trafficExits[id] = entrance.Id;
        OpenWallet(id, room);
        Activity = Activity with { Admitted = Activity.Admitted + 1 };
        _todayArrivals++;
        SetOp(op with { LastArrivalTick = Tick, ReservationPersonId = role == "Guest" ? id : op.ReservationPersonId });
        if (rule.Model is "Food" or "Shop") CreateFoodOrder(room, id,
            sourceFloor.HasValue ? entrance with { X = sourceX!.Value, Floor = sourceFloor.Value } : entrance, 3 * 3600);
        if (rule.Model == "Hotel" && role == "Guest") CreateHotelBooking(room, id);
        return id;
    }
    private void ResolvePeople()
    {
        var journeys = Transport.Journeys.ToDictionary(j => j.PersonId);
        foreach (var person in _people.Values.ToArray())
        {
            if (person.Role == "Worker" && _offices.Count > 0 && journeys[person.Id].State == JourneyState.Waiting
                && OfficeTrip(person.Id) is { } queued) queued.WaitSeconds++;
            if (person.IsDisplaced)
            {
                ResolveDisplacement(person, journeys[person.Id]);
                continue;
            }
            if (person.Role == "Staff" || _visits.ContainsKey(person.Id) || _serviceVisits.ContainsKey(person.Id)) continue;
            if (_outings.TryGetValue(person.Id, out var outing))
            {
                ResolveOuting(person, outing, journeys[person.Id]);
                continue;
            }
            if (person.Role == "Guest" && BookingForPerson(person.Id) is { } stay &&
                (stay.Status == HotelBookingStatus.Reserved && stay.Plan != null || stay.DeskRoomId.HasValue)) continue;
            if (person.Activity == PersonActivity.Arriving && (_leisure.ContainsKey(person.RoomId) || _facilities.ContainsKey(person.RoomId)))
            {
                // A cancelled hold may leave a rider finishing the current leg.
                BeginLeave(person);
                continue;
            }
            if (person.Activity == PersonActivity.Stranded && Tick < person.ActionAt) continue;
            if (person.Activity != PersonActivity.Leaving && (BusinessActorMustLeave(person) || OwnershipActorMustLeave(person))) { BeginLeave(person); continue; }
            if (person.Activity is PersonActivity.WaitingForService or PersonActivity.BeingServed) continue;
            if (person.Activity is PersonActivity.Visiting or PersonActivity.Working)
            {
                if (person.Activity == PersonActivity.Visiting && Tick >= person.ActionAt && ContinueShoppingTrip(person)) continue;
                if (person.Activity == PersonActivity.Visiting && (Tick >= person.ActionAt || !_operations.TryGetValue(person.RoomId, out var roomOp) || !roomOp.Open)) BeginLeave(person);
                continue;
            }
            if (person.Activity == PersonActivity.Stranded)
            {
                if (Tick >= person.ActionAt)
                {
                    // Retry from the last safe physical floor. No off-screen teleport or revenue is allowed.
                    BeginLeave(person);
                }
                continue;
            }
            if (!journeys.TryGetValue(person.Id, out var journey)) continue;
            if (TripFailed(journey))
            {
                if (person.Activity == PersonActivity.Arriving && OfficeTrip(person.Id) is { } failed) failed.Missed++;
                NoteBlock(person.RoomId, journey.State.ToString());
                if (person.Activity == PersonActivity.Arriving && TrafficExitFor(person.Id) is { } door &&
                    journey.Floor == door.Floor && IsRoomDoor(door, (int)journey.X))
                { RemovePerson(person, true); continue; }
                _people[person.Id] = person with { Activity = PersonActivity.Stranded, ActionAt = Tick + 120 };
                continue;
            }
            if (journey.State != JourneyState.Arrived) continue;
            CompletedTrips++;
            if (person.Activity == PersonActivity.Leaving) { RemovePerson(person, false); continue; }
            if (person.Activity == PersonActivity.Returning) { _trafficExits.Remove(person.Id); Transport.CancelJourney(person.Id); Transport.ForgetJourney(person.Id); _people.Remove(person.Id); continue; }
            Activity = Activity with { Reached = Activity.Reached + 1 };
            EnterRoom(person);
        }
    }
    private void EnterRoom(PersonState person)
    {
        var room = Room(person.RoomId);
        if (room == null || !_operations.TryGetValue(room.Id, out var op)) { BeginLeave(person); return; }
        var rule = Rules.For(room.DefinitionId)!;
        RecordTravelExperience(person);
        if (!Ready(room, op, rule, LocalRoomCatalog.Find(rule.Id) is { HasVisitors: true }) || Occupancy(room.Id) >= rule.Capacity || rule.Model == "Hotel" && op.Dirty)
        { BeginLeave(person); return; }
        // Arriving workers store their remaining shift length at creation. Preserve that save
        // format while anchoring departure to the original clock, rather than arrival time.
        long? officeDeparture = rule.Model == "Office" ? checked(person.CreatedAt + person.ActionAt) : null;
        if (officeDeparture <= Tick) { BeginLeave(person); return; }
        RecordTenantArrival(person);
        RecordOfficeEntry(person, false);
        if (IsCivicCenter && rule.Model == "Office" && person.Role == "Worker" && room.Floor > 0)
            RecordCivicArrival(person);
        if (rule.Model is "Food" or "Shop") { SetOp(op with { Cleanliness = Math.Max(0, op.Cleanliness - 2) }); QueueFoodOrder(person); return; }
        if (rule.Model == "Hotel") { if (!CheckInHotel(person)) BeginLeave(person); return; }
        if (rule.Model == "Condo") { if (!EnterOwnedResidence(person)) BeginLeave(person); return; }
        var duration = person.ActionAt;
        if (rule.Model == "Home" && !_legacyTiming)
        {
            duration -= Tick - person.CreatedAt;
            if (duration <= 0) { BeginLeave(person); return; }
        }
        if (rule.Model == "LocalLeisure" && !PayAdmission(person, room.Id, "Sales.Leisure",
            $"Audience #{person.Id}: {World.Catalog.Get(rule.Id).Name} admission.")) { BeginLeave(person); return; }
        if (rule.Model is "Cinema" or "Event" && !PayAdmission(person, room.Id, "Sales." + rule.Model, $"{person.Role} #{person.Id}: {rule.Model} admission/check-in.")) { BeginLeave(person); return; }
        op = _operations[room.Id];
        if (rule.Model is "Cinema" or "Event" or "LocalLeisure") CountService();
        if (rule.Model == "Cinema") duration = Math.Max(1800, rule.VisitSeconds - op.Film * 1800);
        // Shared floors absorb wear in proportion to occupied area. A full shift
        // never exhausts an entire HQ before the last employee arrives.
        int wear = _offices.ContainsKey(room.Id) ? (OfficeMemberIndex(person.Id) % ((rule.Capacity + 11) / 12) == 0 ? 1 : 0) : 1;
        SetOp(op with { Cleanliness = Math.Max(0, op.Cleanliness - wear) });
        _people[person.Id] = person with { Activity = PersonActivity.Visiting, ActionAt = officeDeparture ?? Tick + Math.Max(60, duration), Satisfaction = DemandFor(room.Id).Satisfaction };
    }
    private void BeginLeave(PersonState person)
    {
        PrestigeDeparture(person);
        if (person.Activity is PersonActivity.Visiting or PersonActivity.BeingServed) RecordPrestigeRating(person);
        var journey = Transport.JourneyFor(person.Id);
        if (journey?.State == JourneyState.Riding || QueueKeyReturn(person)) return;
        if (FoodForPerson(person.Id) is { } order) AbandonFoodOrder(order);
        if (BookingForPerson(person.Id) is { Status: HotelBookingStatus.Reserved } reservation) CancelBooking(reservation, "The guest left before check-in. No charge was taken.");
        var entrance = TrafficExitFor(person.Id);
        // A cancelled visit may be partway up a stair or between two bays.
        // Preserve the occupied leg and calculate the onward path from its safe end.
        var redirect = entrance == null ? null : Transport.PrepareDiversion(person.Id, entrance.Floor, entrance.X, stepFree: person.Role == "Guest" && BookingForPerson(person.Id)?.StepFree == true);
        if (redirect == null)
        {
            if (person.Activity != PersonActivity.Stranded)
            {
                // A failed departure from an arrived visit has no Transport request.
                // Do not count the two-minute retries or an already failed inbound trip.
                if (journey?.State == JourneyState.Arrived) RecordUnservedDeparture(person);
                NoteBlock(person.RoomId, "No route back to the lobby.");
            }
            _people[person.Id] = person with { Activity = PersonActivity.Stranded, ActionAt = Tick + 120 };
            return;
        }
        redirect();
        if (_operations.TryGetValue(person.RoomId, out var op))
        {
            if (person.Role == "Guest") CheckOutHotel(person);
            if (person.Role == "Driver" && person.Activity == PersonActivity.Visiting)
                PayAdmission(person, person.RoomId, "Parking.Departure", $"Parking stay completed by vehicle #{person.Id}.");
        }
        _people[person.Id] = person with { Activity = PersonActivity.Leaving, ActionAt = Tick };
    }
    private void RemovePerson(PersonState person, bool abandoned)
    {
        Transport.CancelJourney(person.Id);
        Transport.ForgetJourney(person.Id);
        _people.Remove(person.Id);
        _trafficExits.Remove(person.Id);
        CloseWallet(person.Id);
        Activity = Activity with { Departures = Activity.Departures + 1 };
        _todayDepartures++;
        if (abandoned) _todayAbandoned++;
        OnBusinessActorRemoved(person, abandoned);
        OnOwnershipActorRemoved(person);
        if (_operations.TryGetValue(person.RoomId, out var op))
        {
            if (op.ReservationPersonId == person.Id) SetOp(op with { ReservationPersonId = null });
        }
    }
    private void CloseDay()
    {
        var captureDay = _billing.LastSettledDay + _pendingBilling.Count + 1;
        var captureTick = checked(FirstBillingTick + (captureDay - 1) * 86400);
        if (Tick >= captureTick) _pendingBilling.Add(CaptureBillingBatch(captureDay, captureTick));
        while (_pendingBilling.Count > 0)
        {
            if (!SettleBillingBatch(_pendingBilling[0])) return;
            _pendingBilling.RemoveAt(0);
        }
    }
    private bool SettleBillingBatch(PendingBillingBatch batch)
    {
        var closedDay = batch.Day;
        var postings = batch.Obligations.Select(o => new FinancialPosting(o.RoomId, o.AmountMinor, o.Category, o.Description)).ToArray();
        if (!PostBatch(postings)) return false;
        foreach (var obligation in batch.Obligations.Where(o => o.Category == "Lease.Home"))
        {
            var id = obligation.RoomId!.Value;
            RecordHomeRentPaid(obligation, closedDay);
            SetOp(_operations[id] with { LastRentDay = Math.Max(_operations[id].LastRentDay, closedDay + 1) });
        }
        _reports.Add(new DailyReport(closedDay, _todayRevenue, _todayExpenses, _todayArrivals, _todayDepartures, _todayAbandoned, Reputation));
        if (_reports.Count > 90) _reports.RemoveAt(0);
        Notice($"Day {closedDay} closed. Operating result {(_todayRevenue - _todayExpenses) / 100m:N0}; satisfaction {Reputation}%.", "Report");
        RecordFinancialClose(closedDay);
        SettlePrestige(checked((int)closedDay));
        _todayRevenue = _todayExpenses = 0; _todayArrivals = _todayDepartures = _todayAbandoned = 0;
        if (Insolvent) Notice("Cash is below the recovery threshold. Pause spending, close unprofitable businesses, or salvage unused rooms. Continued play remains available.", "Warning");
        return true;
    }
}
