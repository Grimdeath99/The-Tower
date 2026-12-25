using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    // Scheduled holds are calendar entries only. They never claim an operation,
    // a bed, a passenger, a wallet or a cleaning slot before physical arrival.
    private long FirstNight(HotelBooking b) => b.Plan?.ArrivalDay ?? (b.ReservedAt + ClockOriginSeconds) / 86400 + 1;
    private static bool HoldsNights(HotelBooking b) =>
        b.Status is HotelBookingStatus.Scheduled or HotelBookingStatus.Reserved or HotelBookingStatus.CheckedIn;
    private bool NightsFree(long roomId, long first, int nights, long except = 0) =>
        !_hotelBookings.Values.Any(b => b.RoomId == roomId && b.Id != except && HoldsNights(b)
            && first < FirstNight(b) + b.Nights && FirstNight(b) < first + nights);

    private long HotelClock(long day, int hour) => checked((day - 1) * 86400 + hour * 3600 - ClockOriginSeconds);
    private long PartyBudget(int guests) => Math.Min(WalletTuning.MaxBudgetMinor, Funds("Guest") * guests);
    private bool HotelRoute(RoomInstance a, RoomInstance b, bool stepFree) => stepFree
        ? Transport.CanTravelStepFree(a.Floor,a.X,b.Floor,b.X)
        : Transport.CanReach(a.Floor,a.X,b.Floor,b.X);
    private bool HotelPath(RoomInstance room, bool stepFree) => Entrance is { } lobby &&
        HotelRoute(lobby,room,stepFree) && HotelRoute(room,lobby,stepFree);
    private bool DeskStaffed(RoomInstance desk) => _operations[desk.Id] is { Staff: > 0, Open: true, Dirty: false,
        Cleanliness: >= 35, Condition: >= 30 } && HasUtilities(desk.Id) && IsAccessible(desk.Id);
    private RoomInstance? HotelDesk(RoomInstance room, bool stepFree, bool goingOut)
    {
        if (Entrance is not { } entry) return null;
        return World.Rooms.Where(d => d.DefinitionId == "hotel-reception" && DeskStaffed(d)
                && HotelRoute(goingOut ? room : entry, d, stepFree) && HotelRoute(d, goingOut ? entry : room, stepFree))
            .OrderBy(d => _hotelBookings.Values.Count(b => b.DeskRoomId == d.Id) / (double)_operations[d.Id].Staff)
            .ThenBy(d => Math.Abs(d.Floor - room.Floor)).ThenBy(d => d.Id).FirstOrDefault();
    }

    private string StayObstacle(RoomInstance room, HotelStayPlan plan, int nights, long skip, bool now)
    {
        var rule = Rules.For(room.DefinitionId);
        if (rule?.Model != "Hotel" || !_operations.TryGetValue(room.Id, out var op)) return "Not a guest room";
        var design = HotelCatalog.Find(room.DefinitionId);
        if (rule.Capacity < plan.PartySize) return "Party exceeds room capacity";
        if (now && LocalRoomCatalog.Find(room.DefinitionId) != null && Hour < 15) return "Check-in starts at 15:00";
        if (plan.SeparateBeds && (design?.BedCount ?? 1) < plan.PartySize) return "Not enough separate beds";
        if (plan.StepFree && design?.StepFree != true) return "No adapted room";
        if (!NightsFree(room.Id, plan.ArrivalDay,nights,skip)) return "Conflicting nights";
        if (!op.Open || op.Condition < 30 || !HasUtilities(room.Id)) return "Room out of service";
        bool accessible = plan.StepFree || design?.StepFree == true;
        if (!HotelPath(room,accessible)) return accessible ? "No step-free route" : "No arrival route";
        if (plan.Club && !HotelBenefitReachable(room.Id,"hotel-lounge")) return "Club lounge unavailable";
        if (plan.Breakfast && !HotelBenefitReachable(room.Id,"hotel-breakfast")) return "Breakfast unavailable";
        if (now && (op.Dirty || op.Cleanliness < 35 || StockFor(room.Id)?.DirtyLinen > 0 || HotelClaimedWork(room.Id) != null ||
            HotelBookingFor(room.Id) is { } live && live.Id != skip)) return "No clean rooms";
        return "";
    }

    private RoomInstance? FindHotelOffer(HotelStayPlan plan, int nights, long requested, bool ready, long skip,
        out string reason, long? frozen = null, long excludedRoom = 0, bool market = false)
    {
        reason = "No suitable guest room";
        var candidates = new List<RoomInstance>();
        long budget = PartyBudget(plan.PartySize);
        foreach (var room in World.Rooms)
        {
            if (room.Id == excludedRoom || requested != 0 && room.Id != requested ||
                Rules.For(room.DefinitionId)?.Model != "Hotel") continue;
            if (market && (!AutoVisits(room.Id) || HotelCatalog.Find(room.DefinitionId) is not { } product || product.Nights != nights ||
                product.StepFree != plan.StepFree || Tick - _operations[room.Id].LastArrivalTick < Rules.For(room.DefinitionId)!.ArrivalIntervalSeconds ||
                ReservedCapacity(room.Id) != 0)) continue;
            var problem = StayObstacle(room,plan,nights,skip,ready);
            if (problem.Length > 0) { reason = problem; continue; }
            var op = _operations[room.Id];
            long rate = frozen ?? op.PriceMinor;
            if (rate > budget / nights) { reason = "Above the party budget"; continue; }
            candidates.Add(room);
        }
        if (candidates.Count <= 1) return candidates.FirstOrDefault();
        var scores = new decimal[candidates.Count];
        EvaluateDemand(candidates.Count, (reader, i) =>
        {
            var room = candidates[i];
            var op = reader._operations[room.Id];
            long rate = frozen ?? op.PriceMinor;
            var demand = reader.AssessDemand(room.Id, rate);
            long travel = reader._experiences.GetValueOrDefault(room.Id)?.LastTravelSeconds ?? 0;
            // Keep the advertised full stay within budget. Travel history and
            // actual surrounding noise distinguish otherwise comparable rooms.
            decimal score = demand.Score + (op.Condition + op.Cleanliness) / 10m
                - 40m * rate * nights / Math.Max(1,budget) - Math.Min(30,travel / 30)
                - Math.Max(0,reader.Rules.For(room.DefinitionId)!.Capacity - plan.PartySize) * 2
                - demand.Neighborhood.Noise.Points;
            if (reader.HotelDesk(room,plan.StepFree,false) != null) score += 4;
            scores[i] = score;
        });
        int best = 0;
        for (int i = 1; i < candidates.Count; i++)
        {
            if (scores[i] > scores[best] || scores[i] == scores[best] && candidates[i].Id < candidates[best].Id)
                best = i;
        }
        return candidates[best];
    }

    public CommandResult ReserveHotel(long roomId, long arrivalDay, int nights, int partySize = 1,
        bool separateBeds = false, bool stepFree = false, bool club = false, bool breakfast = false)
    {
        if (arrivalDay < Day || arrivalDay > Day + 365 || nights is < 1 or > 30 || partySize is < 1 or > 6 ||
            arrivalDay == Day && Hour >= 23) return new(false,"Select 1–30 nights within the next year, for 1–6 guests.");
        if (_nextPersonId > long.MaxValue - partySize || _nextBookingId == long.MaxValue)
            return new(false,"No booking identities available.");
        var plan = new HotelStayPlan(arrivalDay,partySize,separateBeds,stepFree,club,breakfast);
        var room = FindHotelOffer(plan,nights,roomId,false,0,out string reason);
        if (room == null) return new(false,reason);
        if (HotelCatalog.Find(room.DefinitionId)?.StepFree == true) plan = plan with { StepFree = true };
        var booking = HoldHotel(room,plan,nights);
        return new(true,$"Reserved room #{room.Id} for {partySize} guests, D{arrivalDay}–D{arrivalDay + nights}.",EntityId:booking.Id);
    }

    private HotelBooking HoldHotel(RoomInstance room, HotelStayPlan plan, int nights)
    {
        long id = _nextBookingId++;
        long first = _nextPersonId;
        _nextPersonId += plan.PartySize;
        long deadline = Math.Max(Tick,HotelClock(plan.ArrivalDay,Rules.For(room.DefinitionId)!.OpenHour)) +
            Rules.Management.HotelArrivalTimeoutSeconds;
        var booking = new HotelBooking(id,room.Id,first,Tick,_operations[room.Id].PriceMinor,nights,deadline,0,0,
            HotelBookingStatus.Scheduled,0,0,"") { Plan = plan };
        _hotelBookings.Add(id,booking);
        ExpectHotelArrival(booking);
        foreach (long person in booking.Members) _bookingByPerson.Add(person,id);
        _activeHotelBookings.Add(id);
        if (Day == plan.ArrivalDay) AdmitScheduled(booking);
        return _hotelBookings[id];
    }

    public CommandResult CancelHotelBooking(long bookingId)
    {
        if (_hotelBookings.GetValueOrDefault(bookingId) is not { Status: HotelBookingStatus.Scheduled or HotelBookingStatus.Reserved } b)
            return new(false,"Only uncharged reservations can be cancelled.");
        CancelBooking(b,"Booking cancelled before arrival. No payment taken.");
        return new(true,"The reserved nights have been released.",EntityId:b.Id);
    }

    public CommandResult MoveHotelBooking(long bookingId, long newRoomId)
    {
        if (_hotelBookings.GetValueOrDefault(bookingId) is not { Status: HotelBookingStatus.Scheduled or HotelBookingStatus.Reserved } b)
            return new(false,"Only an upcoming booking can be moved.");
        var plan = b.Plan ?? new(FirstNight(b),1,false,false,false,false);
        bool enRoute = b.Status == HotelBookingStatus.Reserved;
        var target = FindHotelOffer(plan,b.Nights,newRoomId,enRoute,b.Id,out string reason,b.AgreedNightlyPriceMinor,b.RoomId);
        if (target == null) return new(false,reason);
        if (enRoute)
        {
            if (b.DeskRoomId.HasValue)
            {
                if (Room(b.DeskRoomId.Value) is not { } desk || !HotelRoute(desk,target,b.StepFree)) return new(false,"No route from reception.");
            }
            else if (!RedirectGuests(b,target)) return new(false,"Guest transfer cannot be routed.");
            foreach (long person in b.Members)
                _people[person] = _people[person] with { RoomId = target.Id };
            SetOp(_operations[b.RoomId] with { ReservationPersonId = null });
            SetOp(_operations[target.Id] with { ReservationPersonId = b.PersonId });
        }
        _hotelBookings[b.Id] = b with { RoomId = target.Id, Plan = plan with { OriginalRoomId = plan.OriginalRoomId ?? b.RoomId } };
        return new(true,$"Room #{target.Id} assigned. Booking #{b.Id} keeps the agreed rate.",EntityId:b.Id);
    }

    private void OfferHotelStay(RoomInstance room, BusinessRule rule, RoomOperation op)
    {
        if (HotelStateFor(room.Id) != HotelReadiness.Available || ReservedCapacity(room.Id) != 0 ||
            Tick - op.LastArrivalTick < rule.ArrivalIntervalSeconds || !NightsFree(room.Id,Day,rule.StayDays)) return;
        // The same local demand draw drives the nightly forecast and the actual
        // request. Only an eligible offer can create a party and reserve nights.
        if (RandomValue() % 100 >= BookingChance(room,rule,op.PriceMinor))
        { SetOp(op with { LastArrivalTick = Tick }); return; }
        var design = World.Catalog.TryGet(HotelCatalog.Sky,out _) ? HotelCatalog.Find(room.DefinitionId) : null;
        bool local = LocalRoomCatalog.Find(room.DefinitionId) != null;
        if (!local && design == null && !World.Rooms.Any(r => r.DefinitionId == "hotel-reception"))
        {
            Spawn(room,"Guest",rule.StayDays * 86400);
            return;
        }
        int size = design?.Guests ?? (local ? rule.Capacity : 1);
        if (size > 1 && (Day + room.Id) % 4 == 0 && op.PriceMinor <= PartyBudget(size - 1) / rule.StayDays) size--;
        bool separate = size > 1 && design?.BedCount >= size;
        bool club = room.DefinitionId == "hotel-executive-club-room" && HotelBenefitReachable(room.Id,"hotel-lounge");
        bool breakfast = HotelBenefitReachable(room.Id,"hotel-breakfast");
        var plan = new HotelStayPlan(Day,size,separate,design?.StepFree == true,club,breakfast);
        if (StayObstacle(room,plan,rule.StayDays,0,true).Length != 0 || op.PriceMinor > PartyBudget(size) / rule.StayDays ||
            _nextBookingId == long.MaxValue || _nextPersonId > long.MaxValue - size)
        { SetOp(op with { LastArrivalTick = Tick }); return; }
        // Eligible requests compete for other open offers. Protect longer-stay
        // products and accessible rooms from unrelated room preferences.
        var chosen = design == null ? room : FindHotelOffer(plan,rule.StayDays,0,true,0,out _,market:true);
        if (chosen != null) HoldHotel(chosen,plan,rule.StayDays);
        if (chosen?.Id != room.Id) SetOp(op with { LastArrivalTick = Tick });
    }

    public string HotelWaitReason(long roomId)
    {
        if (Room(roomId) is not { } room || Rules.For(room.DefinitionId)?.Model != "Hotel") return "";
        if (HotelBookingFor(roomId) is { } active && active.DeskRoomId.HasValue) return active.DeskStatus;
        if (HotelBookingFor(roomId)?.Plan?.SelfReadyAt > Tick) return "Self check-in in progress";
        if (HotelCatalog.Find(room.DefinitionId)?.StepFree == true && !HotelPath(room,true)) return "No step-free route";
        if (HotelStateFor(roomId) is HotelReadiness.Dirty or HotelReadiness.Cleaning) return "No clean rooms";
        if (_hotelBookings.Values.FirstOrDefault(b => b.RoomId == roomId && b.Status == HotelBookingStatus.Scheduled &&
            b.ArrivalDay == Day && b.Plan?.WaitSince > 0) is { } pending)
        {
            var issue = StayObstacle(room,pending.Plan!,pending.Nights,pending.Id,true);
            if (issue.Length > 0) return issue;
            if (!pending.LuggageRoomId.HasValue && World.Rooms.Any(r => r.DefinitionId == "hotel-luggage")) return "Luggage storage full or unavailable";
            return "Waiting for check-in";
        }
        return HotelStateFor(roomId) == HotelReadiness.Unavailable ? OperatingWarning(roomId) : "";
    }
    private void ValidateHotelStay(HotelBooking b)
    {
        if (b.Plan is not { } p)
        {
            Require(b.Status != HotelBookingStatus.Scheduled && (!HoldsNights(b) || NightsFree(b.RoomId, FirstNight(b), b.Nights)), "Legacy booking lacks a valid time slot.");
            return;
        }
        var room = Room(b.RoomId)!;
        var design = HotelCatalog.Find(room.DefinitionId);
        Require(p.PartySize is >= 1 and <= 6 && p.PartySize <= Rules.For(room.DefinitionId)!.Capacity &&
            (!p.SeparateBeds || (design?.BedCount ?? 1) >= p.PartySize) && (!p.StepFree || design?.StepFree == true) &&
            b.PersonId <= _nextPersonId - p.PartySize && p.ArrivalDay >= (b.ReservedAt + ClockOriginSeconds) / 86400 + 1 &&
            p.ArrivalDay <= Day + 365 && (b.Status != HotelBookingStatus.Scheduled || p.ArrivalDay >= Day) &&
            (b.Status is HotelBookingStatus.Scheduled or HotelBookingStatus.Cancelled || p.ArrivalDay <= Day) &&
            (!HoldsNights(b) || NightsFree(b.RoomId,p.ArrivalDay,b.Nights)) &&
            b.AgreedNightlyPriceMinor <= PartyBudget(p.PartySize) / b.Nights,
            "The hotel calendar overlaps another stay or violates party requirements.");
        Require(p.WaitSince >= 0 && p.WaitSince <= Tick && p.WaitSeconds >= 0 && p.WaitSeconds <= Tick &&
            (p.SelfReadyAt == 0 || p.SelfReadyAt > 0 && p.SelfReadyAt <= Tick + 600 && p.DeskRoomId == null &&
                b.Status == HotelBookingStatus.Reserved) &&
            (p.LuggageRoomId is not long luggage || b.Status == HotelBookingStatus.Scheduled &&
                Room(luggage)?.DefinitionId == "hotel-luggage" && _hotelBookings.Values.Count(v => v.LuggageRoomId == luggage) < 24) &&
            (p.DeskRoomId is not long desk ? p.DeskArrivedAt == 0 && p.DeskDueAt == 0 :
                Room(desk)?.DefinitionId == "hotel-reception" && b.Status is HotelBookingStatus.Reserved or HotelBookingStatus.CheckedOut &&
                p.DeskArrivedAt >= 0 && p.DeskArrivedAt <= Tick &&
                (p.DeskDueAt == 0 || p.DeskArrivedAt > 0 && p.DeskDueAt >= Tick && p.DeskDueAt <= Tick + 300)),
            "Invalid luggage hold or desk action.");
        if (b.Status is HotelBookingStatus.CheckedIn or HotelBookingStatus.CheckedOut)
            Require(b.CheckoutAt == HotelClock(b.DepartureDay,11) && b.CheckedInAt >= HotelClock(p.ArrivalDay, IsLocalHotel(b) ? 15 : 14) &&
                b.CheckedInAt <= b.CheckInDeadline && p.WaitSeconds == b.CheckedInAt - p.WaitSince,
                "The booked nights, wait and checkout do not reconcile.");
        foreach (long person in b.Members)
        {
            bool live = b.Status is HotelBookingStatus.CheckedIn or HotelBookingStatus.Reserved || b.DeskRoomId.HasValue;
            Require(!_bookingByPerson.ContainsKey(person) && !_tenantMembers.ContainsKey(person) &&
                FoodForPerson(person) is null or { MemberVisit: true } &&
                (_people.TryGetValue(person,out var visitor) ?
                    visitor.Role == "Guest" && AssignmentRoom(visitor) == b.RoomId && b.Status != HotelBookingStatus.Scheduled :
                    !live), "A party member is missing or belongs to another assignment.");
        }
    }

}
