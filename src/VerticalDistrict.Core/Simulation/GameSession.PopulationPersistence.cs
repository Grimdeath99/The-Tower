using System.Text.Json.Serialization;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed record PopulationSnapshot(WalletSnapshot Wallets, Outing[] Outings, ActivityCounters Counters)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DecorAttendance[]? DecorVisits { get; init; }
}

public sealed partial class GameSession
{
    // Attach excursion identity before checking the lease, booking and service indexes.
    private void RestoreOutings(PopulationSnapshot? saved)
    {
        if (saved == null) return;
        Require(saved.Wallets?.Tuning != null && saved.Wallets.Tuning.IsValid()
            && saved.Outings != null && saved.Counters != null, "Missing population, spending or schedule data.");
        _savedTuning = saved.Wallets.Tuning;
        var a = saved.Counters;
        Require(new[] { a.Admitted, a.Reached, a.Candidates, a.Payments, a.Blocked, a.Served, a.Departures }
            .All(value => value is >= 0 and < long.MaxValue / 2)
            && a.LastBlock is { Length: <= 500 } && a.Payments <= World.Ledger.Count, "Invalid activity totals.");
        Activity = a;
        foreach (var total in saved.DecorVisits ?? [])
        {
            Require(total != null && total.Visits > 0 && total.Visits <= CompletedTrips &&
                (total.IsPiece ? PieceFor(total.Id) is { } piece && DecorCatalog.Get(piece.DefinitionId).Seats > 0
                    : Room(total.Id) is { } room && DecorCatalog.IsRoom(room.DefinitionId) && !FittingDecor(room.Id)) &&
                _decorVisits.TryAdd((total.Id, total.IsPiece), total.Visits), "Invalid decor visit total.");
        }
        var held = new HashSet<DecorMarker>();
        foreach (var o in saved.Outings)
        {
            Require(o != null && _people.ContainsKey(o.PersonId) && Room(o.OriginRoomId) != null &&
                o.StartedAt >= 0 && o.StartedAt <= Tick && o.ResumeUntil > o.StartedAt && o.ResumeUntil <= Tick + 31 * 86400L && o.Purpose is "Restroom" or "Shop" or "Food" or "Decor" or "Leisure" or "Service" or "HotelService"
                && _outings.TryAdd(o.PersonId, o), "Invalid or duplicate outing.");
            var p = _people[o.PersonId];
            var dest = Room(p.RoomId)!;
            var route = Transport.JourneyFor(p.Id)!;
            bool decor = o.Purpose == "Decor" && !o.Returning;
            Require(decor || o.Decor == null, "A marker was reserved outside a decor outing.");
            Require(!p.IsDisplaced && p.Role is "Worker" or "Resident" or "Owner" or "Guest" or "Driver"
                && o.DestinationRoomId == dest.Id && (decor || route.DestinationX == dest.X) && (route.DestinationFloor == dest.Floor || o.Returning && OfficeCatalog.IsRoom(dest.DefinitionId))
                && (p.Activity is PersonActivity.Arriving or PersonActivity.Stranded
                    || p.Activity is PersonActivity.WaitingForService or PersonActivity.BeingServed or PersonActivity.Visiting
                        && route.State == JourneyState.Arrived), "An outing lost its actor, room or journey.");
            if (o.Purpose == "HotelService" && !o.Returning)
            {
                Require(o.OriginRoomId != dest.Id && o.OrderId == null && HotelCatalog.Find(dest.DefinitionId)?.IsService == true
                    && p.Role == "Guest", "Invalid hotel service visit.");
                continue;
            }
            if (o.Purpose == "Service" && !o.Returning)
            {
                Require(o.OriginRoomId != dest.Id && o.OrderId == null && ServiceCatalog.Find(dest.DefinitionId) is { IsOperations: false }
                    && p.Role != "Driver", "Invalid service outing.");
                continue;
            }
            if (o.Purpose == "Leisure" && !o.Returning)
            {
                Require(o.OriginRoomId != dest.Id && o.OrderId == null && LeisureCatalog.IsVenue(dest.DefinitionId)
                    && p.Role != "Driver", "Invalid leisure outing.");
                continue;
            }
            if (decor)
            {
                ValidateDecorVisit(o, p, dest, route, held);
                continue;
            }
            Require(o.Returning ? o.OriginRoomId == dest.Id && o.OrderId == null
                    && p.Activity is PersonActivity.Arriving or PersonActivity.Stranded
                : o.OriginRoomId != dest.Id && (o.Purpose == "Restroom" ? dest.DefinitionId == "public-restroom" && o.OrderId == null
                    : Rules.For(dest.DefinitionId)!.Model == o.Purpose && (o.OrderId.HasValue ||
                        p.Activity == PersonActivity.Stranded || route.State == JourneyState.Riding)),
                "Invalid outing purpose or return assignment.");
        }
    }

    private void ValidateDecorVisit(Outing outing, PersonState person, RoomInstance dest, JourneyView route,
        HashSet<DecorMarker> held)
    {
        Require(outing.OrderId == null && outing.OriginRoomId != dest.Id && person.Role != "Driver" &&
            person.Activity is PersonActivity.Arriving or PersonActivity.Visiting or PersonActivity.Stranded &&
            (DecorCatalog.IsRoom(dest.DefinitionId) || dest.DefinitionId is "lobby" or "atrium"),
            "Invalid decor break destination.");
        if (outing.Decor is not { } marker)
        {
            // A removed seat may leave an interrupted journey waiting for a route home.
            Require((person.Activity == PersonActivity.Stranded || route.State == JourneyState.Riding)
                && route.DestinationX >= dest.X && route.DestinationX < dest.X + World.RoomWidth(dest),
                "A decor visitor lost their reservation.");
            return;
        }
        Require(marker.RoomId == dest.Id && held.Add(marker) && person.Activity != PersonActivity.Stranded &&
            (!_decorBuiltAt.TryGetValue(dest.Id, out long built) ||
                outing.StartedAt - built >= DecorFittingSeconds && _operations[dest.Id].Open),
            "Invalid or duplicated decor reservation.");
        string id = dest.DefinitionId;
        int x = dest.X;
        if (marker.PieceId is long pieceId)
        {
            var piece = PieceFor(pieceId);
            Require(piece != null && piece.HostId == dest.Id, "The reserved seat lost its host.");
            id = piece.DefinitionId;
            x = piece.X;
        }
        else Require(DecorCatalog.IsRoom(id), "Missing seat assignment in a furnished hall.");
        var design = DecorCatalog.Get(id);
        Require(marker.Index >= 0 && marker.Index < design.Capacity && marker.Seated == (marker.Index < design.Seats) &&
            route.DestinationX == Approach(x, marker.PieceId, marker.Index, design.Width), "Invalid decor marker or approach.");
        if (person.Activity == PersonActivity.Visiting)
            Require(person.ActionAt > Tick && person.ActionAt <= outing.ResumeUntil &&
                _decorVisits.ContainsKey((marker.PieceId ?? dest.Id, marker.PieceId.HasValue)),
                "Invalid decor arrival or departure time.");
    }

    private void ValidateOutings()
    {
        foreach (var o in _outings.Values)
        {
            var p = _people[o.PersonId];
            Require(p.Role switch
            {
                "Driver" => Room(o.OriginRoomId)?.DefinitionId == "parking",
                "Guest" => BookingForPerson(p.Id) is { } b && b.RoomId == o.OriginRoomId &&
                    (b.Status == HotelBookingStatus.CheckedIn || b.Status == HotelBookingStatus.CheckedOut && o.ResumeUntil <= Tick),
                "Owner" => OwnershipForResident(p.Id) is { } owner && owner.RoomId == o.OriginRoomId && owner.PurchasedAtTick.HasValue,
                _ => TenantForPerson(p.Id) is { } tenant && tenant.RoomId == o.OriginRoomId && tenant.Status != TenancyStatus.Ended
            }, "The person on a break has no valid assignment.");
            Require(FoodForPerson(p.Id)?.Id == o.OrderId && (!o.OrderId.HasValue || FoodForPerson(p.Id)!.MemberVisit),
                "The outing and order do not agree.");
        }
    }
}
