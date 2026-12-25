using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    // PublicTripSeconds includes expected car waits, doors, walking and transfers.
    // Allow extra time for the observed queue on the departure floor in either direction.
    private int? TripTime(RoomInstance from, RoomInstance to)
    {
        int? basic = Transport.PublicTripSeconds(from.Floor, from.X, to.Floor, to.X);
        if (!basic.HasValue || from.Floor == to.Floor) return basic;
        int delay = Transport.HallWaits().Where(w => w.Floor == from.Floor)
            .Select(w => (int)Math.Clamp(Tick - w.WaitSinceTick, 0, 600)).DefaultIfEmpty().Max();
        return basic + delay;
    }

    private LeisureVisit? PlanVisit(long person, RoomInstance origin, RoomInstance home,
        RoomInstance room, long returnBy, out string reason)
    {
        var op = _leisure[room.Id];
        var v = World.Catalog.Get(op.VenueId).Leisure!;
        long? start = v.Scheduled ? NextSession(v, op, Tick + 1) : null;
        long last = Midnight(Tick) + v.CloseHour * 3600 - 60 * v.VisitMinutes;
        reason = "Outside the booking window";
        if (Tick > last || start > Tick + 1800 || Hour < v.OpenHour) return null;
        if (VenueBlock(room.Id) is { } issue) { reason = issue; return null; }
        reason = "Ticket exceeds remaining budget";
        if (!CanAffordVisit(person, room)) return null;
        reason = "No round trip to the entrance";
        if (TripTime(origin, room) is not int outward || TripTime(room, home) is not int back) return null;
        long arrival = Tick + Math.Max(1, outward);
        reason = "Too little time to reach the start";
        if (start <= arrival || arrival > last) return null;
        reason = "Not enough time for a return trip";
        if ((start ?? arrival) + v.VisitMinutes * 60 + back > returnBy) return null;
        // A scheduled place may be held for the following session while the current
        // audience is still seated. Never allocate it twice for the same start.
        Span<bool> held = stackalloc bool[v.Capacity];
        held.Clear();
        foreach (var t in _visits.Values)
            if (t.RoomId == room.Id && t.StartTick == start) held[t.Slot] = true;
        for (int i = 0; i < v.Capacity; i++)
        {
            if (op.ResetUntil[i] > (start ?? Tick) || held[i]) continue;
            return new(person, room.Id, i, Tick, start, start ?? Math.Min(last, Tick + 600),
                returnBy, _operations[room.Id].PriceMinor);
        }
        reason = "All places reserved or being cleaned";
        return null;
    }

    private LeisureVisit? SelectVenue(long id, RoomInstance origin, RoomInstance home, long returnBy,
        long? skip = null)
    {
        int best = int.MinValue;
        LeisureVisit? result = null;
        (long Room, string Reason)? failed = null;
        foreach (var op in _leisure.Values)
        {
            if (op.RoomId == skip || (id == _nextPersonId ? !ExternalDemand(op.RoomId) : !AutoVisits(op.RoomId))) continue;
            var room = Room(op.RoomId)!;
            var v = World.Catalog.Get(op.VenueId).Leisure!;
            if (!_operations[room.Id].Open || Hour < v.OpenHour || Hour >= v.CloseHour) continue;
            var plan = PlanVisit(id, origin, home, room, returnBy, out var reason);
            if (plan == null)
            {
                if (reason != "Outside the booking window") failed ??= (room.Id, reason);
                continue;
            }
            var demand = DemandFor(room.Id);
            int interest = Preference(id, Tick / 60, v.Group);
            int appeal = demand.Score;
            if (v.Id == "observation-deck") appeal += Math.Clamp(room.Floor - 5, -12, 18);
            if (v.Id == "cardio-club" && Hour is 7 or 8 or 12) appeal += 12;
            int quietPenalty = v.Id == "yoga-studio" ? demand.Neighborhood.Noise.Points * 2 : 0;
            if (interest >= Math.Clamp(appeal - quietPenalty, 0, 98))
            {
                failed ??= (room.Id, quietPenalty > 0 ? "Too noisy for a quiet class" :
                    _operations[room.Id].PriceMinor > v.PriceMinor ? "High admission price" : "Low interest in this activity");
                continue;
            }
            int score = appeal - quietPenalty - interest / 2 + Preference(id, Day, v.Id) / 3 -
                Math.Abs(origin.Floor - room.Floor) / 2;
            if (score > best) { result = plan; best = score; }
        }
        if (result == null && failed is { } f) DenyLeisure(f.Room, f.Reason);
        return result;
    }

    // One shared stream of real tower customers. A second venue competes for the
    // same request. The usual Spawn boundary owns the person, wallet and journey.
    private bool LeisureCustomer(RoomInstance? terminal = null)
    {
        if (_leisure.Count == 0 || Entrance is not { } door) return false;
        long id = _nextPersonId;
        if (SelectVenue(id, terminal ?? door, door, Tick + 3 * 3600) is not { } plan) return false;
        var target = Room(plan.RoomId)!;
        if (terminal == null) CountCandidate();
        if (Spawn(target, terminal == null ? "Customer" : "Tourist", 0, terminal?.Floor, terminal?.X) != id)
            return false;
        _visits.Add(id, plan);
        return true;
    }

    // Large public showings attract advance ticket buyers as well as the shared
    // stream of passers-by. Spread requests over the selling window. Every booking
    // still needs a place, an affordable quote, a route and enough time to return.
    private void CinemaArrivals()
    {
        if (_leisure.Count == 0 || Entrance is not { } door) return;
        foreach (var op in _leisure.Values)
        {
            if (op.VenueId != "multiplex-cinema" || !ExternalDemand(op.RoomId)) continue;
            var v = World.Catalog.Get(op.VenueId).Leisure!;
            if (v.Capacity <= LeisureCatalog.LegacyCinemaCapacity || Hour < v.OpenHour ||
                NextSession(v, op, Tick + 1) > Tick + 1800 || VenueBlock(op.RoomId) != null) continue;
            var room = Room(op.RoomId)!;
            int appeal = Math.Clamp(DemandFor(room.Id).Score, 0, 98);
            // At full interest, about twenty minutes of demand sells the additional seats.
            int requests = (v.Capacity - LeisureCatalog.LegacyCinemaCapacity + 19) / 20;
            for (int request = 0; request < requests; request++)
            {
                long id = _nextPersonId;
                if (Preference(id, Tick + request, v.Id) >= appeal) continue;
                if (PlanVisit(id, door, door, room, Tick + 3 * 3600, out _) is not { } ticket) break;
                CountCandidate();
                if (Spawn(room, "Customer", 0) != id) break;
                _visits.Add(id, ticket);
            }
        }
    }

    private void ScheduleLeisureBreaks()
    {
        if (_leisure.Count == 0) return;
        foreach (var p in _people.Values.ToArray())
        {
            if (!AutoVisits(p.RoomId) || p.Role is not ("Guest" or "Owner" or "Resident" or "Worker") ||
                p.Activity != PersonActivity.Visiting || (_outings.ContainsKey(p.Id) || _serviceVisits.ContainsKey(p.Id)) ||
                p.ActionAt <= Tick + 600 || Minute != p.Id % 60 ||
                ScheduledNeed(p.Role) != null || BusinessActorMustLeave(p) || OwnershipActorMustLeave(p)) continue;
            if (Preference(p.Id, Day * 24 + Hour, "outing") > 45) continue;
            var home = WorkerOrigin(Room(p.RoomId)!, p.Id);
            if (SelectVenue(p.Id, home, home, Tick + BreakBudget(p)) is not { } t) continue;
            if (!RedirectVisit(p, t)) continue;
            _outings.Add(p.Id, new(p.Id, home.Id, t.RoomId, "Leisure", p.ActionAt, false, null, Tick));
        }
    }

    // A shopper can spend remaining funds after completing checkout. Keep the sale
    // and stable ID, detach only the completed order's live customer association.
    private bool ContinueShoppingTrip(PersonState p)
    {
        if (_leisure.Count == 0 || !AutoVisits(p.RoomId) || p.Role is not ("Customer" or "Tourist") ||
            FoodForPerson(p.Id) is not { Status: FoodOrderStatus.Completed, MemberVisit: false } order ||
            OrderModel(order) != "Shop" || Entrance is not { } door ||
            Preference(p.Id, Day, "leisure") >= 45) return false;
        var plan = SelectVenue(p.Id, Room(p.RoomId)!, door, p.CreatedAt + 3 * 3600);
        if (plan == null || !RedirectVisit(p, plan)) return false;
        _foodByPerson.Remove(p.Id);
        return true;
    }

    private bool RedirectVisit(PersonState p, LeisureVisit t)
    {
        var dest = Room(t.RoomId)!;
        if (Transport.PrepareDiversion(p.Id, dest.Floor, dest.X) is not { } redirect) return false;
        redirect();
        _visits.Add(p.Id, t);
        _people[p.Id] = p with { Activity = PersonActivity.Arriving, RoomId = t.RoomId, ActionAt = 0 };
        return true;
    }

    private bool TryAlternateVenue(PersonState p, LeisureVisit previous)
    {
        if (previous.ArrivedAt == null || _leisure.Count < 2 || ProgramFor(p.Id) != null) return false;
        var outing = OutingFor(p.Id);
        var home = outing != null ? WorkerOrigin(Room(outing.OriginRoomId)!, p.Id) : Entrance;
        if (home == null || SelectVenue(p.Id, Room(previous.RoomId)!, home, previous.ReturnBy, previous.RoomId)
            is not { } t || !RedirectVisit(p, t)) return false;
        if (outing != null) _outings[p.Id] = outing with { DestinationRoomId = t.RoomId };
        return true;
    }

    private void UpdateLeisure()
    {
        if (_leisure.Count == 0) return;
        foreach (var t in _visits.Values.ToArray())
        {
            var p = _people[t.PersonId];
            var journey = Transport.JourneyFor(p.Id)!;
            if (t.EndsAt <= Tick)
            {
                if (t.PriceMinor > 0 && _leisure[t.RoomId].VenueId == "observation-deck")
                    LandmarkCompletion(t.RoomId, Math.Max(0, Midnight(Tick)));
                RecordManagementOutcome(t.RoomId, true);
                EndLeisure(t);
                continue;
            }
            if (TripFailed(journey) ||
                BusinessActorMustLeave(p) || OwnershipActorMustLeave(p) ||
                OutingFor(p.Id) is { } o && (!_operations[o.OriginRoomId].Open || Tick >= o.ResumeUntil))
            {
                EndLeisure(t, "Journey interrupted");
                continue;
            }
            if (t.Receipt != null) continue;
            if (Tick > t.Deadline) { EndLeisure(t, "Missed the admission cutoff"); continue; }
            if (t.ArrivedAt != null || journey.State != JourneyState.Arrived || t.StartTick <= Tick) continue;
            if (VenueBlock(t.RoomId) is { } problem) { EndLeisure(t, problem); continue; }
            CompletedTrips++;
            Activity = Activity with { Reached = Activity.Reached + 1 };
            RecordTravelExperience(p with { CreatedAt = t.ReservedAt });
            var arrived = t with { ArrivedAt = Tick };
            _visits[p.Id] = arrived;
            if (t.StartTick == null) AdmitGroup(t.RoomId, World.Catalog.Get(_leisure[t.RoomId].VenueId).Leisure!, [arrived]);
        }
        if (Tick % 60 != 0) return;
        foreach (long id in _leisure.Keys.ToArray())
        {
            var op = _leisure[id];
            var v = World.Catalog.Get(op.VenueId).Leisure!;
            if (_visits.Values.Any(t => t.RoomId == id) && VenueBlock(id) != null)
            {
                CancelLeisure(id);
                continue;
            }
            if (!v.Scheduled || NextSession(v, op, Tick) != Tick || op.LastSessionTick == Tick) continue;
            _leisure[id] = op with { LastSessionTick = Tick };
            var group = _visits.Values.Where(t => t.RoomId == id && t.StartTick == Tick && t.Receipt == null).ToArray();
            if (group.Length > 0) AdmitGroup(id, v, group);
        }
    }
}
