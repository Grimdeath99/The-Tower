using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    private bool RedirectGuests(HotelBooking booking, RoomInstance target)
    {
        if (booking.Members.Any(id => !_people.ContainsKey(id))) return false;
        var routes = booking.Members.Select(id => Transport.PrepareDiversion(id,target.Floor,target.X,
            stepFree:booking.StepFree)).ToArray();
        if (routes.Any(route => route == null)) return false;
        foreach (var route in routes) route!();
        return true;
    }

    private long? LuggageFor(HotelBooking booking, RoomInstance room)
    {
        if (Entrance is not { } entry) return null;
        return World.Rooms.Where(r => r.DefinitionId == "hotel-luggage" && DeskStaffed(r) &&
            HotelRoute(entry,r,booking.StepFree) && HotelRoute(r,room,booking.StepFree) &&
            _hotelBookings.Values.Count(b => b.Id != booking.Id && b.LuggageRoomId == r.Id) < 24)
            .OrderByDescending(r => r.Id == booking.LuggageRoomId).ThenBy(r => r.Id).Select(r => (long?)r.Id).FirstOrDefault();
    }

    private void AdmitScheduled(HotelBooking b)
    {
        if (b.ArrivalDay != Day || Hour < 11 || !AutoVisits(b.RoomId) || Room(b.RoomId) is not { } room ||
            Entrance is not { } lobby || _people.Count + b.PartySize > TrafficSlotLimit ||
            b.Members.Any(id => Transport.JourneyFor(id) != null)) return;
        var plan = b.Plan!;
        int opens = Rules.For(room.DefinitionId)!.OpenHour;
        string obstacle = StayObstacle(room,plan,b.Nights,b.Id,true);
        if (Hour < opens || obstacle.Length > 0)
        {
            if (obstacle.Length > 0 && Hour >= opens)
            {
                var other = FindHotelOffer(plan,b.Nights,0,true,b.Id,out _,b.AgreedNightlyPriceMinor,b.RoomId);
                if (other != null && MoveHotelBooking(b.Id,other.Id).Success)
                { AdmitScheduled(_hotelBookings[b.Id]); return; }
            }
            _hotelBookings[b.Id] = b with { Plan = plan with
            {
                LuggageRoomId = LuggageFor(b,room), WaitSince = plan.WaitSince == 0 ? Tick : plan.WaitSince
            }};
            return;
        }
        var desk = HotelDesk(room,b.StepFree,false);
        ReadyForArrival(b);
        var target = desk ?? room;
        var routed = new List<long>();
        foreach (var guest in b.Members)
        {
            var journey = Transport.RequestJourney(guest,lobby.Floor,lobby.X,target.Floor,target.X,
                patienceTicks:600,stepFree:b.StepFree);
            if (!journey.Success)
            {
                foreach (long person in routed.Append(guest))
                { Transport.CancelJourney(person); Transport.ForgetJourney(person); }
                return;
            }
            routed.Add(guest);
        }
        // Guests pool only the money necessary to fund their shared booking.
        // Transfer funds before issuing the wallets so the stay has one receipt.
        long allowance = Funds("Guest");
        long leadFunds = Math.Max(allowance,checked(b.AgreedNightlyPriceMinor * b.Nights));
        long contributed = leadFunds - allowance;
        int remaining = b.PartySize;
        foreach (var guest in b.Members)
        {
            CountCandidate();
            _trafficExits[guest] = lobby.Id;
            _people.Add(guest,new(guest,b.RoomId,"Guest",PersonActivity.Arriving,86400L * b.Nights,Tick,Reputation));
            long funds = leadFunds;
            if (guest != b.PersonId)
            {
                long part = contributed / remaining;
                funds = allowance - part;
                contributed -= part;
            }
            remaining--;
            _wallets.Add(guest,new(guest,Day,funds,funds,null,[]));
            Activity = Activity with { Admitted = Activity.Admitted + 1 };
            _todayArrivals++;
        }
        SetOp(_operations[b.RoomId] with { ReservationPersonId = b.PersonId, LastArrivalTick = Tick });
        _hotelBookings[b.Id] = b with { Status = HotelBookingStatus.Reserved,
            Plan = plan with { DeskRoomId = desk?.Id, LuggageRoomId = null, SelfReadyAt = desk == null ? Tick + 600 : 0,
                WaitSince = plan.WaitSince == 0 ? Tick : plan.WaitSince } };
    }

    private static HotelStayPlan ReleaseDesk(HotelStayPlan plan) => plan with
        { DeskRoomId = null, DeskArrivedAt = 0, DeskDueAt = 0, LuggageRoomId = null, SelfReadyAt = 0 };

    private bool QueueKeyReturn(PersonState person)
    {
        if (person.Role != "Guest" || BookingForPerson(person.Id) is not
            { Status: HotelBookingStatus.CheckedIn, Plan: not null } b || Tick < b.CheckoutAt ||
            Room(b.RoomId) is not { } room || HotelDesk(room,b.StepFree,true) is not { } desk ||
            b.Members.Any(id => _people.GetValueOrDefault(id)?.Activity != PersonActivity.Visiting || OutingFor(id) != null)
            || !RedirectGuests(b,desk)) return false;
        CheckOutHotel(b);
        _hotelBookings[b.Id] = _hotelBookings[b.Id] with { Plan = b.Plan with { DeskRoomId = desk.Id } };
        _activeHotelBookings.Add(b.Id);
        foreach (long id in b.Members) _people[id] = _people[id] with { Activity = PersonActivity.Leaving, ActionAt = Tick };
        return true;
    }

    private void ReleaseKeyDesk(HotelBooking b)
    {
        bool departing = b.Status == HotelBookingStatus.CheckedOut;
        var target = departing ? TrafficExitFor(b.PersonId) : Room(b.RoomId);
        if (target != null && RedirectGuests(b,target))
            _hotelBookings[b.Id] = b with { Plan = ReleaseDesk(b.Plan!) };
        else if (!departing) { CancelBooking(b,"No onward route from reception."); return; }
        else
        {
            _hotelBookings[b.Id] = b with { Plan = ReleaseDesk(b.Plan!) };
            foreach (long id in b.Members)
                if (_people.TryGetValue(id,out var p)) _people[id] = p with { Activity = PersonActivity.Stranded, ActionAt = Tick + 120 };
        }
        if (departing) _activeHotelBookings.Remove(b.Id);
    }

    private void ProcessKeyDesk(HotelBooking b)
    {
        if (Room(b.DeskRoomId!.Value) is not { } desk || !DeskStaffed(desk)) { ReleaseKeyDesk(b); return; }
        var plan = b.Plan!;
        if (plan.DeskArrivedAt == 0)
        {
            if (b.Members.Any(id => TripFailed(Transport.JourneyFor(id))))
            { ReleaseKeyDesk(b); return; }
            if (!b.Members.All(id => Transport.JourneyFor(id)?.State == JourneyState.Arrived)) return;
            CompletedTrips += b.PartySize;
            plan = plan with { DeskArrivedAt = Tick };
            _hotelBookings[b.Id] = b with { Plan = plan };
        }
        var queue = _activeHotelBookings.Select(id => _hotelBookings[id])
            .Where(other => other.DeskRoomId == desk.Id && other.DeskArrivedAt > 0)
            .OrderBy(other => other.DeskArrivedAt).ThenBy(other => other.Id)
            .Take(Math.Min(2,_operations[desk.Id].Staff));
        if (!queue.Any(other => other.Id == b.Id))
        {
            if (plan.DeskDueAt > 0) _hotelBookings[b.Id] = b with { Plan = plan with { DeskDueAt = plan.DeskDueAt + 1 } };
            return;
        }
        if (plan.DeskDueAt == 0)
        {
            // The additional clerk prechecks documents for both staffed desks.
            int seconds = World.Rank >= 6 && _operations[desk.Id].Staff >= 3 ? 200 : 300;
            _hotelBookings[b.Id] = b with { Plan = plan with { DeskDueAt = Tick + seconds } };
        }
        else if (Tick >= plan.DeskDueAt)
        {
            CountService();
            ReleaseKeyDesk(b);
        }
    }

    private void AdvanceHotelArrivals()
    {
        foreach (long id in _activeHotelBookings.ToArray())
        {
            var b = _hotelBookings[id];
            if (b.Status == HotelBookingStatus.CheckedOut) { ProcessKeyDesk(b); continue; }
            if (Tick >= b.CheckInDeadline || !_operations.TryGetValue(b.RoomId,out var op) ||
                b.Status == HotelBookingStatus.Reserved && (!op.Open || op.Condition < 30 || op.Dirty))
            { CancelBooking(b,"Arrival deadline passed or the room became unavailable. No charge was taken."); continue; }
            if (b.Status == HotelBookingStatus.Scheduled)
            {
                if (Tick % 60 == 0) AdmitScheduled(b);
                continue;
            }
            if (b.Plan == null) continue;
            if (b.DeskRoomId.HasValue) { ProcessKeyDesk(b); continue; }
            if (b.Members.Any(person => TripFailed(Transport.JourneyFor(person))))
            {
                if (!MoveHotelBooking(b.Id,0).Success) CancelBooking(b,b.StepFree ? "No step-free route" : "No arrival route");
                continue;
            }
            if (b.Plan.SelfReadyAt > Tick || !b.Members.All(person => Transport.JourneyFor(person)?.State == JourneyState.Arrived)) continue;
            var room = Room(b.RoomId)!;
            var obstacle = StayObstacle(room,b.Plan,b.Nights,b.Id,true);
            if (obstacle.Length > 0)
            {
                if (!MoveHotelBooking(b.Id,0).Success) CancelBooking(b,obstacle);
                continue;
            }
            // Basic hotels issue a mobile key ten minutes after lobby arrival.
            // A staffed desk verifies the party in five minutes per clerk.
            if (CheckInHotel(_people[b.PersonId]))
            {
                CompletedTrips += b.PartySize;
                Activity = Activity with { Reached = Activity.Reached + b.PartySize };
                foreach (var member in b.Members) RecordTravelExperience(_people[member]);
            }
        }
    }

    private bool TryHotelMeal(PersonState person, RoomInstance target)
    {
        if (!AutoVisits(target.Id) || BookingForPerson(person.Id) is not { Status: HotelBookingStatus.CheckedIn } b || OutingFor(person.Id) != null ||
            HotelTrayFor(person.Id) != null ||
            Room(b.RoomId) is not { } origin || person.RoomId != origin.Id || person.Activity != PersonActivity.Visiting ||
            Rules.For(target.DefinitionId) is not { Model: "Food" } rule || !Ready(target,_operations[target.Id],rule) ||
            ReservedCapacity(target.Id) >= rule.Capacity || !CanAffordVisit(person.Id,target) || _nextFoodOrderId == long.MaxValue ||
            b.CheckoutAt <= Tick + rule.VisitSeconds + ProductServiceSeconds(target.Id) ||
            FoodFit(target,person.Id,person.Role,origin,BreakBudget(person),"Meal") <= 0 ||
            !HotelRoute(target,origin,b.StepFree) ||
            Transport.PrepareDiversion(person.Id,target.Floor,target.X,stepFree:b.StepFree) is not { } route) return false;
        route();
        _outings.Add(person.Id,new(person.Id,origin.Id,target.Id,"Food",b.CheckoutAt,false,_nextFoodOrderId,Tick));
        _people[person.Id] = person with { RoomId = target.Id, Activity = PersonActivity.Arriving, ActionAt = 0 };
        CreateFoodOrder(target,person.Id,origin,BreakBudget(person));
        return true;
    }
}
