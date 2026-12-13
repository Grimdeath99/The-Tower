using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed record PopulationSnapshot(WalletSnapshot Wallets, Outing[] Outings, ActivityCounters Counters);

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
        foreach (var o in saved.Outings)
        {
            Require(o != null && _people.ContainsKey(o.PersonId) && Room(o.OriginRoomId) != null &&
                o.StartedAt >= 0 && o.StartedAt <= Tick && o.ResumeUntil > o.StartedAt && o.ResumeUntil <= Tick + 31 * 86400L && o.Purpose is "Restroom" or "Shop" or "Food"
                && _outings.TryAdd(o.PersonId, o), "Invalid or duplicate outing.");
            var p = _people[o.PersonId];
            var dest = Room(p.RoomId)!;
            var route = Transport.JourneyFor(p.Id)!;
            Require(!p.IsDisplaced && p.Role is "Worker" or "Resident" or "Owner" or "Guest" or "Driver"
                && o.DestinationRoomId == dest.Id && route.DestinationX == dest.X && route.DestinationFloor == dest.Floor
                && (p.Activity is PersonActivity.Arriving or PersonActivity.Stranded
                    || p.Activity is PersonActivity.WaitingForService or PersonActivity.BeingServed or PersonActivity.Visiting
                        && route.State == JourneyState.Arrived), "An outing lost its actor, room or journey.");
            Require(o.Returning ? o.OriginRoomId == dest.Id && o.OrderId == null
                    && p.Activity is PersonActivity.Arriving or PersonActivity.Stranded
                : o.OriginRoomId != dest.Id && (o.Purpose == "Restroom" ? dest.DefinitionId == "public-restroom" && o.OrderId == null
                    : Rules.For(dest.DefinitionId)!.Model == o.Purpose && (o.OrderId.HasValue ||
                        p.Activity == PersonActivity.Stranded || route.State == JourneyState.Riding)),
                "Invalid outing purpose or return assignment.");
        }
    }

    private void ValidateOutings()
    {
        foreach (var o in _outings.Values)
        {
            var p = _people[o.PersonId];
            Require(p.Role switch
            {
                "Driver" => Room(o.OriginRoomId)?.DefinitionId == "parking",
                "Guest" => BookingForPerson(p.Id) is { Status: HotelBookingStatus.CheckedIn } b && b.RoomId == o.OriginRoomId,
                "Owner" => OwnershipForResident(p.Id) is { } owner && owner.RoomId == o.OriginRoomId && owner.PurchasedAtTick.HasValue,
                _ => TenantForPerson(p.Id) is { } tenant && tenant.RoomId == o.OriginRoomId && tenant.Status != TenancyStatus.Ended
            }, "The person on a break has no valid assignment.");
            Require(FoodForPerson(p.Id)?.Id == o.OrderId && (!o.OrderId.HasValue || FoodForPerson(p.Id)!.MemberVisit),
                "The outing and order do not agree.");
        }
    }
}
