using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed record LeisureSnapshot(LeisureOperation[] Rooms, LeisureVisit[] Visits);

public sealed partial class GameSession
{
    private LeisureSnapshot? CaptureLeisure() => _leisure.Count == 0 ? null : new(
        _leisure.Values.Select(op => op with { ResetUntil = [.. op.ResetUntil] }).ToArray(),
        _visits.Values.ToArray());

    // Attach places before checking guest ownership, capacity and the wallet holds.
    private void RestoreLeisure(LeisureSnapshot? snapshot, SimulationRules savedRules)
    {
        int count = World.Rooms.Count(r => LeisureCatalog.IsVenue(r.DefinitionId));
        if (snapshot == null) { Require(count == 0, "Missing leisure records."); return; }
        Require(snapshot is { Rooms: not null, Visits: not null } && snapshot.Rooms.Length == count,
            "Incomplete leisure records.");
        // Validate the historical seat limits before extending any shared reset clock.
        int? oldSeats = savedRules.Businesses.FirstOrDefault(b => b.Id == "multiplex-cinema")?.Capacity;
        int SavedCapacity(LeisureVenue v) => v.Id == "multiplex-cinema" ? oldSeats ?? 0 : v.Capacity;
        foreach (var op in snapshot.Rooms)
        {
            var room = op == null ? null : Room(op.RoomId);
            Require(op != null && op.VenueId != null && room != null && room.DefinitionId == op.VenueId &&
                LeisureCatalog.IsVenue(op.VenueId) && op.Owner == "Player" && _leisure.TryAdd(op.RoomId, op),
                "Unknown or duplicate leisure venue.");
            var v = World.Catalog.Get(op.VenueId).Leisure!;
            Require(op.OpensAt >= 0 && op.OpensAt <= Tick + VenueFittingSeconds(room) && op.ScheduleOffsetMinutes is >= 0 and <= 30 && (v.Scheduled || op.ScheduleOffsetMinutes == 0) &&
                op.ResetUntil != null && op.ResetUntil.Length == SavedCapacity(v) &&
                op.ResetUntil.All(until => until >= 0 && until <= Tick + 60 * v.ResetMinutes) &&
                (!v.Scheduled || op.ResetUntil.Distinct().Count() == 1) &&
                (op.LastSessionTick == null || v.Scheduled && op.LastSessionTick >= 0 && op.LastSessionTick <= Tick) &&
                op.Admissions >= 0 && op.Denied >= 0 && op.LastReason is { Length: <= 256 } &&
                op.LastExitSize >= 0 && op.LastExitSize <= SavedCapacity(v) && (op.LastExitSize == 0
                    ? op.LastExitTick == null : op.LastExitTick >= 0 && op.LastExitTick <= Tick),
                "Invalid session or cleaning clock.");
            if (op.ResetUntil.Length != v.Capacity)
            {
                Require(v.Id == "multiplex-cinema" && op.ResetUntil.Length == LeisureCatalog.LegacyCinemaCapacity &&
                    v.Capacity > op.ResetUntil.Length, "Invalid Cinema seating upgrade.");
                _leisure[op.RoomId] = op with { ResetUntil = Enumerable.Repeat(op.ResetUntil[0], v.Capacity).ToArray() };
            }
            var tickets = World.Ledger.Where(e => e.EntityId == op.RoomId && e.Category == "Sales.Leisure").ToArray();
            Require(tickets.Length == op.Admissions && tickets.Sum(e => e.AmountMinor) == _operations[op.RoomId].GrossRevenueMinor,
                "Admission totals disagree with the ledger.");
        }
        var held = new HashSet<(long, long?, int)>();
        foreach (var t in snapshot.Visits)
        {
            Require(t != null && _leisure.ContainsKey(t.RoomId) && _people.ContainsKey(t.PersonId) &&
                _visits.TryAdd(t.PersonId, t) && held.Add((t.RoomId, t.StartTick, t.Slot)),
                "Missing person, repeated visit or duplicate place.");
            var p = _people[t.PersonId];
            var op = _leisure[t.RoomId];
            var v = World.Catalog.Get(op.VenueId).Leisure!;
            var room = Room(t.RoomId)!;
            var trip = Transport.JourneyFor(t.PersonId)!;
            var outing = OutingFor(t.PersonId);
            Require(!p.IsDisplaced && p.RoomId == room.Id && _operations[room.Id].Open &&
                (outing == null ? p.Role is "Customer" or "Tourist" :
                    outing is { Purpose: "Leisure", Returning: false } && t.ReturnBy <= outing.ResumeUntil) &&
                trip.DestinationFloor == room.Floor && trip.DestinationX == room.X &&
                t.Slot >= 0 && t.Slot < SavedCapacity(v) && t.PriceMinor is >= 0 and <= 100_000_000 &&
                t.ReservedAt >= op.OpensAt && t.ReservedAt >= p.CreatedAt && t.ReservedAt <= Tick && t.ReturnBy > Tick &&
                t.ReturnBy <= Tick + 31 * 86400L && t.Deadline >= t.ReservedAt &&
                (t.ArrivedAt == null || trip.State == JourneyState.Arrived && t.ArrivedAt >= t.ReservedAt &&
                    t.ArrivedAt <= Tick && t.ArrivedAt <= t.Deadline),
                "Invalid ticket holder, travel or time.");
            long opening = Midnight(t.ReservedAt) + 3600 * v.OpenHour;
            long last = Midnight(t.ReservedAt) + 3600 * v.CloseHour - 60 * v.VisitMinutes;
            Require(t.ReservedAt >= opening && t.Deadline <= last && (v.Scheduled ?
                t.StartTick == NextSession(v, op, t.ReservedAt + 1) && t.StartTick == t.Deadline &&
                t.StartTick <= t.ReservedAt + 1800 && !(t.ArrivedAt >= t.StartTick) :
                t.StartTick == null && t.Deadline == Math.Min(last, t.ReservedAt + 600)),
                "Booking falls outside the operating schedule.");
            if (t.Receipt == null)
                Require(p.Activity == PersonActivity.Arriving && t.EndsAt == null && t.Deadline > Tick &&
                    (v.Scheduled || t.ArrivedAt == null) && op.ResetUntil[t.Slot] <= (t.StartTick ?? Tick),
                    "A pending reservation is already in service or expired.");
            else
            {
                long? admitted = t.StartTick ?? t.ArrivedAt;
                Require(t.ArrivedAt != null && admitted <= Tick && t.Receipt > 0 && t.Receipt <= World.Ledger.Count &&
                    (!v.Scheduled || op.LastSessionTick == admitted) && op.ResetUntil[t.Slot] <= admitted &&
                    p.Activity == PersonActivity.Visiting && p.ActionAt == t.EndsAt && t.EndsAt > Tick &&
                    t.EndsAt == admitted + 60 * v.VisitMinutes && t.EndsAt <= t.ReturnBy,
                    "Invalid paid visit duration or session.");
            }
        }
        foreach (var p in _people.Values.Where(p => _leisure.ContainsKey(p.RoomId) && p.Role != "Staff"))
            Require(_visits.ContainsKey(p.Id) || p.Activity is PersonActivity.Leaving or PersonActivity.Stranded ||
                p.Activity == PersonActivity.Arriving && Transport.JourneyFor(p.Id)?.State == JourneyState.Riding,
                "Unassigned leisure guest.");
    }

    private void ValidateTickets()
    {
        foreach (var t in _visits.Values)
        {
            var wallet = _wallets[t.PersonId];
            Require(wallet.AdmissionQuoteMinor == null, "Duplicate admission hold.");
            if (t.Receipt is not long seq) continue;
            var sale = World.Ledger[(int)seq - 1];
            Require(sale.EntityId == t.RoomId && sale.Category == "Sales.Leisure" && sale.AmountMinor == t.PriceMinor &&
                sale.TimestampTicks == (t.StartTick ?? t.ArrivedAt) && wallet.Receipts.Contains(seq) &&
                sale.Description.StartsWith($"Ticket #{t.PersonId}: ", StringComparison.Ordinal) &&
                sale.Description.EndsWith($", reserved at {t.ReservedAt}, place {t.Slot + 1}.", StringComparison.Ordinal),
                "Ticket and personal receipt do not reconcile.");
        }
    }
}
