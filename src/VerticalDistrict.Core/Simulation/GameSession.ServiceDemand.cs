using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    private const string QueueFull = "Line full. Add places or another facility.";
    private const string RouteLost = "No round trip. Restore a route to the entrance and back.";
    private const string TooLate = "Too little time to finish. Extend the shift.";
    private static bool HandlesVisit(string definition, string kind) => definition == "medical-center"
        ? kind is "first-aid-room" or "family-clinic" : definition == kind;

    private static long LessonStart(ServiceDefinition d, long arrival)
        => d.Group == "Education" && d.Id != "daycare" ? (arrival + 1799) / 1800 * 1800 : arrival;

    // Project the waiting line onto the next available station. Actual admission is
    // always in arrival order, including a walk-in that overtakes someone in a lift.
    private long ProjectStart(long id, ServiceDefinition d, int capacity, long arrival)
    {
        long[] free = Enumerable.Repeat(Tick, capacity).ToArray();
        var visits = _serviceVisits.Values.Where(v => v.RoomId == id)
            .OrderBy(v => v.EndsAt == null).ThenBy(v => v.ArrivedAt ?? long.MaxValue).ThenBy(v => v.Id);
        foreach (var t in visits)
        {
            int i = Array.IndexOf(free, free.Min());
            free[i] = t.EndsAt ?? LessonStart(d, free[i] + ClockOriginSeconds) - ClockOriginSeconds + 60 * d.VisitMinutes;
        }
        return LessonStart(d, Math.Max(arrival, free.Min()) + ClockOriginSeconds) - ClockOriginSeconds;
    }

    // Each delivery uses its request ID and a unique physical locker. Extra
    // parcels stay with the carrier until a slot is released.
    private void StoreParcels(long id)
    {
        if (!_facilities.TryGetValue(id, out var facility) || facility.DefinitionId != "parcel-lockers") return;
        var deliveries = _serviceVisits.Values.Where(v => v.RoomId == id).ToArray();
        var taken = deliveries.Where(v => v.Locker != null).Select(v => v.Locker!.Value).ToHashSet();
        var capacity = ServiceCatalog.Find(facility.DefinitionId)!.Capacity;
        foreach (var t in deliveries.Where(v => !v.Locker.HasValue).OrderBy(v => v.Id))
        {
            if (taken.Count == capacity) break;
            int locker = Enumerable.Range(0, capacity).First(i => !taken.Contains(i));
            taken.Add(locker);
            _serviceVisits[t.PersonId] = t with { Locker = locker };
        }
    }

    private ServiceVisit? ChooseService(string kind, RoomInstance from, RoomInstance home, long personId, long returnBy, long? requestedRoom = null)
    {
        if (_nextVisit == long.MaxValue) return null;
        ServiceVisit? best = null;
        long score = long.MaxValue;
        (long Id, string Reason)? refused = null;
        foreach (var f in _facilities.Values)
        {
            if (requestedRoom.HasValue ? f.RoomId != requestedRoom.Value :
                _people.ContainsKey(personId) ? !AutoVisits(f.RoomId) : !ExternalDemand(f.RoomId)) continue;
            if (!HandlesVisit(f.DefinitionId, kind) || f.Paused || !OnShift(f)) continue;
            var d = ServiceCatalog.Find(f.DefinitionId)!;
            var op = _operations[f.RoomId];
            if (d.IsOperations || !op.Open) continue;
            var room = Room(f.RoomId)!;
            int capacity = ServiceCapacity(d, op.Staff);
            var issue = OperatingWarning(f.RoomId);
            long fee = kind == "first-aid-room" || d.FeeMinor == 0 ? 0 : op.PriceMinor;
            long funds = _wallets.TryGetValue(personId, out var wallet) ? wallet.BalanceMinor - CommittedFunds(personId) : Funds("Customer");
            string? why = null;
            if (TripTime(from, room) is not int there || TripTime(room, home) is not int back ||
                kind == "daycare" && TripTime(home, room) == null) why = RouteLost;
            else if (issue != "Operating") why = issue;
            else if (fee > funds) why = "Above the remaining budget. Reduce the fee.";
            else if (_serviceVisits.Values.Count(v => v.RoomId == f.RoomId) >= capacity + d.QueueLimit) why = QueueFull;
            else
            {
                long arrival = Tick + Math.Max(1, there);
                long start = ProjectStart(f.RoomId, d, capacity, arrival);
                long finish = start + 60 * d.VisitMinutes;
                if (finish > LastFinish(f) || finish + back > returnBy ||
                    kind == "daycare" && there + back >= 60 * d.VisitMinutes) why = TooLate;
                else if (start - Tick + back + fee / 5 < score)
                {
                    score = start - Tick + back + fee / 5;
                    best = new(_nextVisit, personId, room.Id, kind, Tick, returnBy, fee);
                }
            }
            if (why != null) refused ??= (f.RoomId, why);
        }
        if (best == null && refused is { } r) ServiceRefusal(r.Id, r.Reason);
        return best;
    }

    // One visitor decision per opportunity, independent of how many copies were built.
    // The host creates the wallet, customer identity and authoritative public journey.
    internal bool ServiceArrival(string kind, RoomInstance? terminal = null, long? requestedRoom = null)
    {
        if (Entrance is not { } door || kind == "daycare") return false;
        long id = _nextPersonId;
        if (ChooseService(kind, terminal ?? door, door, id, Tick + 3 * 3600, requestedRoom) is not { } visit) return false;
        if (terminal == null) CountCandidate();
        if (Spawn(Room(visit.RoomId)!, terminal == null ? "Customer" : "Tourist", 0, terminal?.Floor, terminal?.X) != id)
            return false;
        _serviceVisits.Add(id, visit);
        StoreParcels(visit.RoomId);
        _nextVisit++;
        return true;
    }

    private string? ServiceNeed(long id, string role)
    {
        var weekday = (Day - 1) % 7 < 5;
        if (weekday && Hour is 7 or 8 && role is "Worker" or "Owner" or "Resident" &&
            _facilities.Values.Any(f => f.DefinitionId == "daycare") && Preference(id, Day, "care") < 45)
            return "daycare";
        var options = _facilities.Values.Where(f => OnShift(f) && !f.Paused && _operations[f.RoomId].Open)
            .Select(f => f.DefinitionId).Distinct().Where(key => !ServiceCatalog.Find(key)!.IsOperations && key switch
            {
                "daycare" => false,
                "laundromat" => role is "Owner" or "Resident" or "Guest",
                "parcel-lockers" => role is "Owner" or "Resident" or "Worker" && Hour >= 17,
                "tutoring-room" or "art-school" => !weekday || Hour >= 15,
                "language-school" or "continuing-education" => weekday || Hour < 14,
                "bank-branch" or "civic-center" => weekday,
                _ => true
            }).ToArray();
        if (options.Length == 0) return null;
        string pick = options[Preference(id, Tick / 60, "service") % options.Length];
        return pick == "medical-center" ? Preference(id, Tick / 60, "medical") < 25 ? "first-aid-room" : "family-clinic" : pick;
    }

    private bool ServiceCustomer(RoomInstance? terminal = null)
    {
        if (_publicSites == 0 || Entrance == null) return false;
        if (terminal == null && Tick % CustomerArrivalInterval("PublicService") != 0) return false;
        if (ServiceNeed(_nextPersonId, "Customer") is not { } kind) return false;
        if (Preference(_nextPersonId, Tick / 60, "walk-in") >= (terminal == null ? 68 : 25)) return false;
        return ServiceArrival(kind, terminal);
    }

    private void ScheduleServices()
    {
        if (_publicSites == 0) return;
        foreach (var p in _people.Values.ToArray())
        {
            if (!AutoVisits(p.RoomId) || p.Role is not ("Guest" or "Owner" or "Resident" or "Worker") ||
                p.Activity != PersonActivity.Visiting || HotelTrayFor(p.Id) != null || _serviceVisits.ContainsKey(p.Id) || _outings.ContainsKey(p.Id)
                || p.ActionAt <= Tick + 300 || BusinessActorMustLeave(p) || OwnershipActorMustLeave(p)) continue;
            bool morning = Hour == 8 && Minute == p.Id % 15;
            if (!morning && (Minute != p.Id % 60 || ScheduledNeed(p.Role) != null ||
                Preference(p.Id, Day * 24 + Hour, "errand") > 32)) continue;
            if (ServiceNeed(p.Id, p.Role) is not { } kind) continue;
            if (kind == "daycare" && (!morning || _careToday.Contains(p.Id))) continue;
            if (kind == "parcel-lockers" && _collectedToday.Contains(p.Id)) continue;
            long until = kind == "daycare" ? p.ActionAt : Math.Min(p.ActionAt, Tick + (p.Role == "Worker" ? 3600 : 7200));
            var home = WorkerOrigin(Room(p.RoomId)!, p.Id);
            if (ChooseService(kind, home, home, p.Id, until) is not { } t) continue;
            var dest = Room(t.RoomId)!;
            if (Transport.PrepareDiversion(p.Id, dest.Floor, dest.X) is not { } redirect) continue;
            redirect();
            _serviceVisits.Add(p.Id, t);
            StoreParcels(t.RoomId);
            _nextVisit++;
            _outings.Add(p.Id, new(p.Id, home.Id, t.RoomId, "Service", p.ActionAt, false, null, Tick));
            _people[p.Id] = p with { Activity = PersonActivity.Arriving, RoomId = t.RoomId, ActionAt = 0 };
            CountCandidate();
        }
    }

    private int _publicSites;
    private readonly SortedSet<long> _careToday = [], _collectedToday = [];
}
