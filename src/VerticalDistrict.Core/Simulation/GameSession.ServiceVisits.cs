using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    private void EndServiceVisit(ServiceVisit t, string? denied = null)
    {
        if (!_serviceVisits.ContainsKey(t.PersonId)) return;
        var p = _people[t.PersonId];
        if (t.Cancelled && denied != null) return;
        if (denied != null && t.PickupAt != null && !t.Cancelled)
        {
            Notice($"Daycare interrupted. Guardian #{p.Id} has been called for pickup. No fee due.", "Warning");
            ServiceRefusal(t.RoomId, denied);
            _serviceVisits[p.Id] = t = t with { Cancelled = true, PickupAt = Tick };
            if (!t.Collecting) CollectDependent(t);
            return;
        }
        _serviceVisits.Remove(t.PersonId);
        StoreParcels(t.RoomId);
        if (denied != null && !t.Cancelled) ServiceRefusal(t.RoomId, denied);
        if (OutingFor(p.Id) is { } outing) ReturnFromOuting(p, outing);
        else BeginLeave(p);
    }

    private void CollectDependent(ServiceVisit t)
    {
        var p = _people[t.PersonId];
        var home = Room(AssignmentRoom(p))!;
        var target = Room(t.RoomId)!;
        if (Transport.PrepareDiversion(p.Id, target.Floor, target.X) is not { } redirect)
        {
            if (!t.Cancelled) EndServiceVisit(t, RouteLost);
            else _serviceVisits[p.Id] = t with { PickupAt = Tick + 60 };
            return;
        }
        var resume = OutingFor(p.Id)?.ResumeUntil ?? p.ActionAt;
        redirect();
        _serviceVisits[p.Id] = t with { Collecting = true };
        _outings[p.Id] = new(p.Id, home.Id, target.Id, "Service", resume, false, null, Tick);
        _people[p.Id] = p with { Activity = PersonActivity.Arriving, RoomId = target.Id, ActionAt = 0 };
    }

    private void UpdateGuardian(ServiceVisit t, PersonState p, JourneyView journey)
    {
        if (journey.State is JourneyState.Abandoned or JourneyState.Unreachable)
        {
            if (!t.Cancelled) EndServiceVisit(t, RouteLost);
            else if (Tick >= t.PickupAt) CollectDependent(t);
            return;
        }
        if (t.Collecting)
        {
            if (journey.State != JourneyState.Arrived || !t.Cancelled && Tick < t.EndsAt) return;
            CompletedTrips++;
            if (t.Cancelled) EndServiceVisit(t);
            else FinishVisit(t);
            return;
        }
        if (OutingFor(p.Id) is { Returning: true } outing && journey.State == JourneyState.Arrived)
        {
            CompletedTrips++;
            Activity = Activity with { Reached = Activity.Reached + 1 };
            _outings.Remove(p.Id);
            _people[p.Id] = p with { Activity = PersonActivity.Visiting, ActionAt = outing.ResumeUntil };
        }
        if (Tick >= t.PickupAt) CollectDependent(t);
    }

    private void FinishVisit(ServiceVisit t)
    {
        var p = _people[t.PersonId];
        var home = OutingFor(p.Id) is { } o ? Room(o.OriginRoomId) : Entrance;
        if (home == null || TripTime(Room(t.RoomId)!, home) == null)
        {
            EndServiceVisit(t, RouteLost);
            return;
        }
        // No financial entry for a complimentary request. A booked fee belongs to this
        // request even if the manager changes the price while the person is in line.
        if (t.PriceMinor > 0 && !PayFromWallet(p.Id, new(t.RoomId, t.PriceMinor, "Sales.Services",
            $"Service #{t.Id}, customer #{p.Id}: {t.Kind} completed.")))
        {
            EndServiceVisit(t, "Could not settle the agreed fee.");
            return;
        }
        if (t.Kind == "parcel-lockers") _collectedToday.Add(t.PersonId);
        if (t.Kind == "bank-branch") TransferSavings(t.PersonId);
        ServiceResult(t.RoomId, t.StartedAt!.Value - t.ArrivedAt!.Value, t.ArrivedAt.Value - t.RequestedAt,
            t.Kind is "post-office" or "laundromat" or "daycare");
        CountService();
        RecordManagementOutcome(t.RoomId, true);
        _people[p.Id] = p with { Satisfaction = Math.Min(100, p.Satisfaction + (t.Kind == "first-aid-room" ? 6 : 3)) };
        var op = _operations[t.RoomId];
        SetOp(op with { Cleanliness = Math.Max(0, op.Cleanliness - 1) });
        EndServiceVisit(t);
    }

    private void AdmitServiceQueue(long roomId)
    {
        var f = _facilities[roomId];
        var d = ServiceCatalog.Find(f.DefinitionId)!;
        var tickets = _serviceVisits.Values.Where(v => v.RoomId == roomId).ToArray();
        var used = tickets.Where(v => v.Slot.HasValue).Select(v => v.Slot!.Value).ToHashSet();
        int cap = ServiceCapacity(d, _operations[roomId].Staff);
        int waiting = 0;
        var dest = Room(roomId)!;
        foreach (var t in tickets.Where(t => t.ArrivedAt != null && t.Slot == null).OrderBy(t => t.ArrivedAt).ThenBy(t => t.Id))
        {
            var p = _people[t.PersonId];
            var home = OutingFor(p.Id) is { } o ? Room(o.OriginRoomId) : Entrance;
            if (home == null || TripTime(dest, home) is not int back) { EndServiceVisit(t, RouteLost); continue; }
            long start = LessonStart(d, Tick + ClockOriginSeconds) - ClockOriginSeconds;
            long end = start + 60 * d.VisitMinutes;
            if (end > LastFinish(f) || end + back > t.ReturnBy) { EndServiceVisit(t, TooLate); continue; }
            if (used.Count >= cap || start > Tick || d.Id == "parcel-lockers" && t.Locker == null)
            {
                if (++waiting > d.QueueLimit) EndServiceVisit(t, QueueFull);
                continue;
            }
            int slot = t.Locker ?? Enumerable.Range(0, d.Capacity).First(n => !used.Contains(n));
            var active = t with { StartedAt = Tick, Slot = slot, EndsAt = end };
            if (d.Id == "daycare")
            {
                if (OutingFor(p.Id) is not { } outing || TripTime(home, dest) is not int pickup ||
                    back + pickup >= end - Tick || Transport.PrepareDiversion(p.Id, home.Floor, home.X) is not { } route)
                { EndServiceVisit(t, RouteLost); continue; }
                active = active with { PickupAt = end - Math.Max(1, pickup) };
                _careToday.Add(p.Id);
                ReturnFromOuting(p, outing, route);
            }
            else _people[p.Id] = p with { Activity = PersonActivity.Visiting, ActionAt = end };
            _serviceVisits[t.PersonId] = active;
            used.Add(slot);
        }
    }

    private void UpdateServiceVisits()
    {
        if (_serviceVisits.Count == 0) return;
        var changed = new SortedSet<long>();
        foreach (var t in _serviceVisits.Values.ToArray())
        {
            var p = _people[t.PersonId];
            var route = Transport.JourneyFor(p.Id)!;
            var f = _facilities[t.RoomId];
            bool ending = t.EndsAt <= Tick;
            bool arrived = route.State == JourneyState.Arrived;
            bool invalid = !t.Cancelled && (BusinessActorMustLeave(p) || OwnershipActorMustLeave(p) ||
                OutingFor(p.Id) is { } o && (!_operations[o.OriginRoomId].Open || Tick >= o.ResumeUntil) ||
                (Tick % 60 == 0 || ending || arrived && !t.ArrivedAt.HasValue) &&
                (OperatingWarning(t.RoomId) is var problem && problem != "Operating" &&
                    !(ending && problem == "Outside opening hours" && (Tick + ClockOriginSeconds) % 86400 == f.CloseHour % 24 * 3600)));
            if (invalid)
            {
                EndServiceVisit(t, IsAccessible(t.RoomId) ? "Visit interrupted. Restore staffing or hours." : RouteLost);
                changed.Add(t.RoomId);
                continue;
            }
            if (t.PickupAt != null)
            {
                UpdateGuardian(t, p, route);
                if (!_serviceVisits.ContainsKey(p.Id)) changed.Add(t.RoomId);
                continue;
            }
            if (route.State is JourneyState.Abandoned or JourneyState.Unreachable)
            { EndServiceVisit(t, RouteLost); changed.Add(t.RoomId); continue; }
            if (ending)
            {
                FinishVisit(t);
                changed.Add(t.RoomId);
                continue;
            }
            if (t.ArrivedAt == null && arrived)
            {
                CompletedTrips++;
                Activity = Activity with { Reached = Activity.Reached + 1 };
                RecordTravelExperience(p with { CreatedAt = t.RequestedAt });
                _serviceVisits[p.Id] = t with { ArrivedAt = Tick };
                changed.Add(t.RoomId);
            }
            else if (t.Slot == null && Tick % 60 == 0)
            {
                if (Tick >= t.ReturnBy || Tick > LastFinish(f)) EndServiceVisit(t, TooLate);
                changed.Add(t.RoomId);
            }
        }
        foreach (long id in changed) AdmitServiceQueue(id);
    }
}
