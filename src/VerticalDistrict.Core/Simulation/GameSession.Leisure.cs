using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

// The session key is the room and scheduled tick. A null start is an independent station.
// A ledger sequence, including for a complimentary ticket, is the admission receipt.
public sealed record LeisureVisit(long PersonId, long RoomId, int Slot, long ReservedAt, long? StartTick,
    long Deadline, long ReturnBy, long PriceMinor, long? ArrivedAt = null, long? Receipt = null, long? EndsAt = null);

public sealed record LeisureOperation(long RoomId, string VenueId, string Owner, long[] ResetUntil, long OpensAt,
    int ScheduleOffsetMinutes = 0, long? LastSessionTick = null, int Admissions = 0, int Denied = 0,
    string LastReason = "", int LastExitSize = 0, long? LastExitTick = null);

public sealed record LeisureReport(string State, string Status, string Reason, int Capacity, int Reserved,
    int Cleaning, int Available, int Staff, long? NextStartTick, int Admissions, int Denied,
    int LastExitSize, long? LastExitTick, long RevenueMinor, long CostsMinor, int ScheduleOffsetMinutes,
    int[] OccupiedSlots, long[] OccupantIds, int[] WaitingSlots)
{
    public int Occupied => OccupiedSlots.Length;
    public int Waiting => WaitingSlots.Length;
    public long ProfitMinor => RevenueMinor - CostsMinor;
}

public sealed partial class GameSession
{
    private readonly SortedDictionary<long, LeisureOperation> _leisure = new();
    private readonly SortedDictionary<long, LeisureVisit> _visits = new();
    public IReadOnlyList<LeisureVisit> LeisureVisits => _visits.Values.ToArray();
    public long? LastLeisureStart(long roomId) => _leisure.GetValueOrDefault(roomId)?.LastSessionTick;
    public int? LeisureSlotFor(long personId) =>
        _visits.TryGetValue(personId, out var v) && v.Receipt.HasValue ? v.Slot : null;

    // The full-size Cinema takes six game minutes. Earlier auditoriums retain
    // the same 18-second installation as other venues.
    private int VenueFittingSeconds(RoomInstance room) =>
        room.DefinitionId == "multiplex-cinema" && World.RoomWidth(room) > ConstructionWorld.LegacyCinemaWidth
            ? 6 * 60 : 18;

    private void AddVenue(RoomInstance room, LeisureVenue venue) =>
        _leisure.Add(room.Id, new(room.Id, venue.Id, "Player", new long[venue.Capacity], Tick + VenueFittingSeconds(room)));

    public bool FittingVenue(long id) => _leisure.TryGetValue(id, out var op) && Tick < op.OpensAt;

    // The saved opening deadline governs both admission and the cutaway.
    public double? VenueFittingProgress(RoomInstance room)
    {
        if (!_leisure.TryGetValue(room.Id, out var op) || Tick >= op.OpensAt) return null;
        int duration = VenueFittingSeconds(room);
        return (duration - (op.OpensAt - Tick)) / (double)duration;
    }

    private long Midnight(long tick) => (tick + ClockOriginSeconds) / 86400 * 86400 - ClockOriginSeconds;

    // Absolute game seconds. Last start must leave room for the visit, not the subsequent reset.
    private long NextSession(LeisureVenue v, LeisureOperation op, long from)
    {
        long day = Midnight(from);
        int period = 60 * (v.VisitMinutes + v.ResetMinutes);
        long first = day + 3600 * v.OpenHour + 60 * (15 + op.ScheduleOffsetMinutes);
        long candidate = first + Math.Max(0, (from - first + period - 1) / period) * period;
        return candidate + 60 * v.VisitMinutes <= day + 3600 * v.CloseHour ? candidate : first + 86400;
    }

    private string? VenueBlock(long id)
    {
        var issue = OperatingWarning(id);
        if (issue != "Operating") return issue;
        var room = Room(id)!;
        return Entrance is { } door && Transport.CanReach(room.Floor, room.X, door.Floor, door.X)
            ? null : "No return route to the lobby";
    }

    public LeisureReport? LeisureFor(long roomId)
    {
        if (!_leisure.TryGetValue(roomId, out var op)) return null;
        var v = World.Catalog.Get(op.VenueId).Leisure!;
        var room = _operations[roomId];
        var visits = _visits.Values.Where(t => t.RoomId == roomId).OrderBy(t => t.Slot).ToArray();
        var paid = visits.Where(t => t.Receipt.HasValue).ToArray();
        var pending = visits.Where(t => t.Receipt == null).ToArray();
        var issue = VenueBlock(roomId);
        long? next = v.Scheduled ? NextSession(v, op, Tick + 1) : null;
        int cleaning = op.ResetUntil.Count(end => end > Tick);
        bool inWindow = next == null ? Tick + 60 * v.VisitMinutes <= Midnight(Tick) + 3600 * v.CloseHour
            : next - Tick <= 1800;
        int available = issue != null || !inWindow ? 0 : v.Capacity - pending.Length -
            (v.Scheduled ? 0 : paid.Length + cleaning);
        string state = FittingVenue(roomId) ? "construction" : issue != null ? "closed" : paid.Length == 0 ? "quiet" :
            3 * paid.Length >= 2 * v.Capacity ? "busy" : "some";
        string status = issue ?? (paid.Length > 0 ? (v.Scheduled ? "In session" : "Open") :
            cleaning > 0 ? "Resetting" : pending.Length > 0 ? "Taking arrivals" :
            inWindow ? "Open" : v.Scheduled ? "Between sessions" : "Last entry passed");
        string reason = issue ?? (room.PriceMinor > Funds("Customer") ? "Above the street visitor budget" :
            !inWindow && v.Scheduled && paid.Length == 0 ? "Booking opens 30 min before the next start" :
            op.LastReason.Length > 0 ? op.LastReason : paid.Length + pending.Length == 0 ?
                "No interested guests yet" : "Guests use the base entrance");
        return new(state, status, reason, v.Capacity, pending.Length, cleaning, Math.Max(0, available),
            room.Staff, next, op.Admissions, op.Denied, op.LastExitSize, op.LastExitTick,
            room.GrossRevenueMinor, room.CostsMinor, op.ScheduleOffsetMinutes,
            paid.Select(t => t.Slot).ToArray(), paid.Select(t => t.PersonId).ToArray(),
            pending.Where(t => t.ArrivedAt != null).Select(t => t.Slot).ToArray());
    }

    public CommandResult SetLeisureOffset(long roomId, int minutes)
    {
        if (!_leisure.TryGetValue(roomId, out var op) || !World.Catalog.Get(op.VenueId).Leisure!.Scheduled)
            return new(false, "Only scheduled venues have a start time.");
        if (minutes is < 0 or > 30) return new(false, "Choose an extra delay of 0 to 30 minutes.");
        if (_visits.Values.Any(t => t.RoomId == roomId) || op.ResetUntil.Any(end => end > Tick))
            return new(false, "Wait until bookings, visits and cleaning have finished.");
        _leisure[roomId] = op with { ScheduleOffsetMinutes = minutes };
        return new(true, $"First start {15 + minutes} minutes after opening. Only future sessions can sell tickets.");
    }

    private void DenyLeisure(long id, string reason)
    {
        var op = _leisure[id];
        _leisure[id] = op with { Denied = op.Denied + 1, LastReason = reason };
        NoteBlock(id, reason);
    }

    // Every departure runs through the normal route planner. Leave a moving lift in charge
    // of its rider until it can hand the person back at a safe landing.
    private void ReleasePlace(long personId)
    {
        if (!_visits.Remove(personId, out var t) || t.Receipt == null || !_leisure.TryGetValue(t.RoomId, out var op)) return;
        var v = World.Catalog.Get(op.VenueId).Leisure!;
        long until = Tick + 60 * v.ResetMinutes;
        // One person can leave early if their home closes. The remaining audience
        // still owns its places until the end of the show.
        if (!v.Scheduled) op.ResetUntil[t.Slot] = until;
        else if (!_visits.Values.Any(other => other.RoomId == t.RoomId && other.Receipt.HasValue))
            Array.Fill(op.ResetUntil, until);
        _leisure[t.RoomId] = op with { LastExitTick = Tick, LastExitSize = op.LastExitTick == Tick ? op.LastExitSize + 1 : 1 };
    }

    private void EndLeisure(LeisureVisit t, string? denied = null, bool offerAnother = false)
    {
        var p = _people[t.PersonId];
        ReleasePlace(p.Id);
        if (denied != null && t.Receipt == null) DenyLeisure(t.RoomId, denied);
        if (offerAnother && TryAlternateVenue(p, t)) return;
        if (_outings.TryGetValue(p.Id, out var outing)) ReturnFromOuting(p, outing);
        else BeginLeave(p);
    }

    private void CancelLeisure(long id)
    {
        if (!_leisure.ContainsKey(id)) return;
        foreach (var t in _visits.Values.Where(t => t.RoomId == id).ToArray())
            EndLeisure(t, "Booking cancelled before admission");
    }

    private bool CanAdmit(LeisureVisit t, LeisureVenue v)
    {
        var p = _people[t.PersonId];
        long end = Tick + 60 * v.VisitMinutes;
        if (t.Receipt != null || t.ArrivedAt == null || end > Midnight(Tick) + v.CloseHour * 3600 ||
            _leisure[t.RoomId].ResetUntil[t.Slot] > Tick ||
            !_wallets.TryGetValue(p.Id, out var wallet) || wallet.BalanceMinor < t.PriceMinor ||
            Transport.JourneyFor(p.Id)?.State != JourneyState.Arrived) return false;
        var home = OutingFor(p.Id) is { } o ? Room(o.OriginRoomId) : Entrance;
        return home != null && TripTime(Room(t.RoomId)!, home) is int back && end + back <= t.ReturnBy;
    }

    private void AdmitGroup(long roomId, LeisureVenue venue, LeisureVisit[] group)
    {
        // Preflight the complete session before paying anyone. A failed minimum or an
        // overflowing ledger leaves all wallets unchanged, including zero-price tickets.
        var admitted = group.Where(t => CanAdmit(t, venue)).OrderBy(t => t.Slot).ToArray();
        if (admitted.Length < venue.MinimumGuests)
        {
            foreach (var t in group)
                EndLeisure(t, t.ArrivedAt == null ? "Missed the admission cutoff" :
                    venue.MinimumGuests > 1 ? "Too few eligible players at the start" : "Payment or return journey unavailable", true);
            return;
        }
        long sequence = World.Ledger.Count + 1L;
        var sale = admitted.Select((t, i) => new FinancialPosting(roomId, t.PriceMinor, "Sales.Leisure",
            $"Ticket #{t.PersonId}: {venue.Name}, reserved at {t.ReservedAt}, place {(venue.Scheduled ? i : t.Slot) + 1}.")).ToArray();
        if (!PostBatch(sale))
        {
            foreach (var t in group) EndLeisure(t, "Ticket payment failed");
            return;
        }
        long end = Tick + 60 * venue.VisitMinutes;
        for (int i = 0; i < admitted.Length; i++)
        {
            var t = admitted[i];
            DebitWallet(t.PersonId, sequence + i, t.PriceMinor);
            // Close gaps left by no-shows on a shared court. Independent stations never move.
            _visits[t.PersonId] = t with { Receipt = sequence + i, EndsAt = end, Slot = venue.Scheduled ? i : t.Slot };
            var guest = _people[t.PersonId];
            _people[t.PersonId] = guest with { Activity = PersonActivity.Visiting, ActionAt = end,
                Satisfaction = ProgramFor(t.PersonId) != null ? _experiences[roomId].Satisfaction : guest.Satisfaction };
            CountService();
        }
        var state = _leisure[roomId];
        _leisure[roomId] = state with { Admissions = state.Admissions + admitted.Length, LastReason = "" };
        var op = _operations[roomId];
        // Scale auditorium wear by occupied seats. A sellout still costs ten points,
        // so an otherwise clean theatre can finish a full screening before cleaning.
        int wear = venue.Id == "multiplex-cinema"
            ? (admitted.Length * LeisureCatalog.LegacyCinemaCapacity + venue.Capacity - 1) / venue.Capacity
            : admitted.Length;
        SetOp(op with { Cleanliness = Math.Max(0, op.Cleanliness - wear), LastArrivalTick = Tick });
        foreach (var t in group.Except(admitted)) EndLeisure(t, t.ArrivedAt == null ?
            "Missed the admission cutoff" : "Payment or return journey unavailable", true);
    }
}
