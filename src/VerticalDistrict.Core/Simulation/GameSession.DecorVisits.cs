using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

/// <summary>Seat indices come first, followed by standing positions. A piece has its own indices within the host.</summary>
public sealed record DecorMarker(long RoomId, long? PieceId, int Index, bool Seated);
public sealed record DecorUse(int Occupied, int Reserved, int Seated, int AvailableSeats, long Visits, bool Open);
public sealed record DecorAttendance(long Id, bool IsPiece, long Visits);

public sealed partial class GameSession
{
    // The existing purchase ledger is the sole source of construction dates.
    // Index them once so drawing a group of rooms never scans the transaction log.
    public const int DecorFittingSeconds = 120;
    private readonly Dictionary<long, long> _decorBuiltAt = new();

    public bool FittingDecor(long roomId) =>
        _decorBuiltAt.TryGetValue(roomId, out long built) && Tick - built < DecorFittingSeconds;

    public double? DecorFittingProgress(RoomInstance room) =>
        FittingDecor(room.Id) ? (Tick - _decorBuiltAt[room.Id]) / (double)DecorFittingSeconds : null;

    // A standalone structure uses command ordinals. When imported, the
    // simulation starts at tick zero and the old ordinal is never a deadline.
    private void TrackDecorConstruction(LedgerEntry purchase) =>
        _decorBuiltAt[purchase.EntityId!.Value] = World.UsesSimulationTimestamp(purchase) ? purchase.TimestampTicks : 0;

    // The outing owns the reservation, so displacing a worker or ending a trip cannot
    // leave a second record behind. Only lifetime counts survive a completed trip.
    private readonly SortedDictionary<(long Id, bool IsPiece), long> _decorVisits = new();
    private const int SeatBreakSeconds = 180;

    public DecorMarker? DecorMarkerFor(long personId) =>
        _people.GetValueOrDefault(personId)?.Activity == PersonActivity.Visiting
            ? OutingFor(personId)?.Decor : null;

    public DecorUse DecorUseFor(long roomId, long? pieceId = null)
    {
        var host = Room(roomId);
        var piece = pieceId.HasValue ? PieceFor(pieceId.Value) : null;
        if (host == null || (pieceId.HasValue && piece?.HostId != roomId))
            return new(0, 0, 0, 0, 0, false);
        bool open = DecorHostReady(host);
        int seats = piece != null ? DecorCatalog.Get(piece.DefinitionId).Seats :
            DecorCatalog.IsRoom(host.DefinitionId) ? DecorCatalog.Get(host.DefinitionId).Seats : 0;
        int occupied = 0, reserved = 0, seated = 0, heldSeats = 0;
        foreach (var o in _outings.Values)
        {
            if (o.Decor is not { } marker || marker.RoomId != roomId || marker.PieceId != pieceId) continue;
            if (marker.Seated) heldSeats++;
            if (_people[o.PersonId].Activity != PersonActivity.Visiting) { reserved++; continue; }
            occupied++;
            if (marker.Seated) seated++;
        }
        return new(occupied, reserved, seated, open ? Math.Max(0, seats - heldSeats) : 0,
            _decorVisits.GetValueOrDefault((pieceId ?? roomId, pieceId.HasValue)), open);
    }

    private bool DecorHostReady(RoomInstance host) =>
        _operations.TryGetValue(host.Id, out var op) && !op.Dirty &&
        Ready(host, op, Rules.For(host.DefinitionId)!) && Entrance is { } door &&
        Transport.CanReach(host.Floor, host.X, door.Floor, door.X);

    private readonly record struct BreakPlace(RoomInstance Host, DecorDesign Design, long? PieceId, int X, int Duration);

    private IEnumerable<BreakPlace> OpenBreakPlaces()
    {
        foreach (var host in World.Rooms)
        {
            if (DecorCatalog.IsRoom(host.DefinitionId))
            {
                if (DecorHostReady(host))
                    yield return new(host, DecorCatalog.Get(host.DefinitionId), null, host.X,
                        Rules.For(host.DefinitionId)!.VisitSeconds);
            }
            else if (_piecesByHost.ContainsKey(host.Id) && DecorHostReady(host))
            {
                foreach (var piece in PiecesFor(host.Id))
                {
                    var design = DecorCatalog.Get(piece.DefinitionId);
                    if (design.Seats > 0)
                        yield return new(host, design, piece.Id, piece.X, SeatBreakSeconds);
                }
            }
        }
    }

    // Each interested tenant gets one decision minute during a quiet part of a shift.
    // Meals, errands and other reservations take precedence. No new arrivals or RNG draws.
    private void ScheduleDecorBreaks()
    {
        if (Hour is not (8 or 11 or 13 or 17 or 18 or 21) || Minute is < 10 or > 21) return;
        BreakPlace[]? destinations = null;
        HashSet<DecorMarker>? held = null;
        foreach (var p in _people.Values.ToArray())
        {
            if (!AutoVisits(p.RoomId) || p.Role is not ("Worker" or "Resident" or "Guest" or "Owner") ||
                Minute != 10 + p.Id % 12 || p.Activity != PersonActivity.Visiting ||
                (_outings.ContainsKey(p.Id) || _serviceVisits.ContainsKey(p.Id)) || ScheduledNeed(p.Role) != null || BreakNeed(p.Role) != null ||
                p.ActionAt <= Tick + SeatBreakSeconds || BusinessActorMustLeave(p) || OwnershipActorMustLeave(p)) continue;
            destinations ??= OpenBreakPlaces().Where(place => AutoVisits(place.Host.Id)).ToArray();
            if (destinations.Length == 0) return;
            held ??= _outings.Values.Select(o => o.Decor).OfType<DecorMarker>().ToHashSet();
            var origin = WorkerOrigin(Room(p.RoomId)!, p.Id);
            bool needsSeat = Preference(p.Id, Day * 24 + Hour, "rest") < 50;
            long budget = Math.Min(BreakBudget(p), 20 * 60);
            DecorMarker? best = null;
            int bestScore = int.MinValue;
            Action? route = null;
            foreach (var place in destinations)
            {
                var room = place.Host;
                var design = place.Design;
                if (needsSeat && design.Seats == 0) continue;
                // Viewers favor standing markers so a remaining chair can serve a tired visitor.
                int first = needsSeat ? 0 : design.Seats;
                int count = needsSeat ? design.Seats : design.Capacity;
                for (int i = 0; i < count; i++)
                {
                    int slot = (first + i) % design.Capacity;
                    var marker = new DecorMarker(room.Id, place.PieceId, slot, slot < design.Seats);
                    if (held.Contains(marker)) continue;
                    int x = Approach(place.X, place.PieceId, slot, design.Width);
                    if (Transport.PublicTripSeconds(origin.Floor, origin.X, room.Floor, x) is not int outward ||
                        Transport.PublicTripSeconds(room.Floor, x, origin.Floor, origin.X) is not int back ||
                        (long)outward + back + place.Duration > budget) break;
                    int score = Preference(p.Id, Day, design.Id) - outward - back;
                    if (score <= bestScore) break;
                    if (Transport.PrepareDiversion(p.Id, room.Floor, x) is not { } redirect) break;
                    best = marker;
                    bestScore = score;
                    route = redirect;
                    break;
                }
            }
            if (best == null || route == null) continue;
            route();
            held.Add(best);
            _outings.Add(p.Id, new Outing(p.Id, origin.Id, best.RoomId, "Decor", p.ActionAt, false, null, Tick)
                { Decor = best });
            _people[p.Id] = p with { RoomId = best.RoomId, Activity = PersonActivity.Arriving, ActionAt = 0 };
        }
    }

    // A built-in room has one base entrance. Furniture is reached from the walking lane at its own bay.
    private static int Approach(int x, long? pieceId, int slot, int width) =>
        pieceId.HasValue ? x + Math.Min(slot, width - 1) : x;

    private void ResolveDecorBreak(PersonState person, Outing outing, JourneyView journey)
    {
        if (outing.Decor is not { } marker || !_operations[person.RoomId].Open ||
            (Tick % 60 == 0 && !DecorHostReady(Room(person.RoomId)!)))
        {
            ReturnFromOuting(person, outing);
            return;
        }
        if (person.Activity == PersonActivity.Visiting)
        {
            if (Tick < person.ActionAt) return;
            // Reward a completed break only, using the existing bounded activity score.
            RecordManagementOutcome(outing.OriginRoomId, true);
            person = person with { Satisfaction = Math.Min(100, person.Satisfaction + 3) };
            _people[person.Id] = person;
            ReturnFromOuting(person, outing);
            return;
        }
        if (journey.State != JourneyState.Arrived) return;
        var host = Room(person.RoomId)!;
        var origin = WorkerOrigin(Room(outing.OriginRoomId)!, person.Id);
        int duration = marker.PieceId.HasValue ? SeatBreakSeconds : Rules.For(host.DefinitionId)!.VisitSeconds;
        long due = Math.Min(outing.ResumeUntil, outing.StartedAt + 20 * 60);
        if (!DecorHostReady(host) ||
            Transport.PublicTripSeconds(host.Floor, journey.DestinationX, origin.Floor, origin.X) is not int back ||
            Tick + duration + back > due)
        {
            ReturnFromOuting(person, outing);
            return;
        }
        CompletedTrips++;
        Activity = Activity with { Reached = Activity.Reached + 1 };
        RecordTravelExperience(person with { CreatedAt = outing.StartedAt });
        var key = (marker.PieceId ?? host.Id, marker.PieceId.HasValue);
        _decorVisits[key] = _decorVisits.GetValueOrDefault(key) + 1;
        var op = _operations[host.Id];
        SetOp(op with { Cleanliness = Math.Max(0, op.Cleanliness - 1), LastArrivalTick = Tick });
        _people[person.Id] = person with { Activity = PersonActivity.Visiting, ActionAt = Tick + duration };
    }

    private void CancelDecorBreaks(long roomId)
    {
        foreach (var o in _outings.Values.Where(o => o.Decor?.RoomId == roomId).ToArray())
            ReturnFromOuting(_people[o.PersonId], o);
    }

    private void CancelPieceVisits(long pieceId, bool removed = false)
    {
        foreach (var o in _outings.Values.Where(o => o.Decor?.PieceId == pieceId).ToArray())
            ReturnFromOuting(_people[o.PersonId], o);
        _presentations?.Invalidate();
        if (removed) _decorVisits.Remove((pieceId, true));
    }

    private void ForgetDecorVisits(long roomId)
    {
        _decorBuiltAt.Remove(roomId);
        _decorVisits.Remove((roomId, false));
        foreach (var piece in PiecesFor(roomId)) _decorVisits.Remove((piece.Id, true));
    }
}
