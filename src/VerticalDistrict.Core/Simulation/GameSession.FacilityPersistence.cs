using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed record FacilitySnapshot(long NextVisit, ServiceFacility[] Rooms, ServiceVisit[] Visits,
    ServiceStock[] Inventory, long[] Pickups, long[] Guardians);

public sealed partial class GameSession
{
    private void RemoveService(long roomId)
    {
        _supplies.Remove(roomId);
        if (!_facilities.Remove(roomId, out var f)) return;
        if (!ServiceCatalog.Find(f.DefinitionId)!.IsOperations) _publicSites--;
        foreach (var t in _serviceVisits.Values.Where(v => v.RoomId == roomId).ToArray())
        {
            if (t.Kind == "daycare") Notice($"Daycare removed. Guardian #{t.PersonId} notified. No fee taken.", "Warning");
            _serviceVisits.Remove(t.PersonId);
        }
    }

    private FacilitySnapshot? CaptureFacilities() =>
        _facilities.Count == 0 && _supplies.Count == 0 && _nextVisit == 1 ? null :
        new(_nextVisit, _facilities.Values.ToArray(), _serviceVisits.Values.ToArray(),
            _supplies.Values.ToArray(), _collectedToday.ToArray(), _careToday.ToArray());

    private void RestoreFacilities(FacilitySnapshot? snapshot)
    {
        var sites = World.Rooms.Where(r => ServiceCatalog.Find(r.DefinitionId) != null).ToArray();
        if (snapshot == null)
        {
            Require(sites.All(r => ServiceCatalog.Find(r.DefinitionId)!.IsLegacy) && !World.Ledger.Any(e => e.Category == "Sales.Services"), "Missing service facilities.");
            foreach (var room in sites) AddService(room, ServiceCatalog.Find(room.DefinitionId)!);
            return;
        }
        Require(snapshot is { NextVisit: > 0, Rooms: not null, Visits: not null, Inventory: not null,
            Pickups: not null, Guardians: not null } && snapshot.Rooms.Length == sites.Length, "Incomplete services snapshot.");
        _nextVisit = snapshot.NextVisit;
        foreach (var f in snapshot.Rooms)
        {
            Require(f != null && f.DefinitionId != null && ServiceCatalog.Find(f.DefinitionId) != null &&
                Room(f.RoomId)?.DefinitionId == f.DefinitionId && _facilities.TryAdd(f.RoomId, f),
                "Unknown or duplicate service facility.");
            var d = ServiceCatalog.Find(f.DefinitionId)!;
            if (!d.IsOperations) _publicSites++;
            Require(f.ReadyAt >= 0 && f.ReadyAt <= Tick + 18 && f.OpenHour >= 0 && f.CloseHour <= 24 &&
                (f.CloseHour - f.OpenHour) * 60 >= d.VisitMinutes && f.LastIssue is { Length: <= 500 } &&
                f.WaitSeconds >= 0 && f.TravelSeconds >= 0 && f.Full >= 0 && f.NoRoute >= 0 && f.Completed >= 0 &&
                f.Refused >= (long)f.NoRoute + f.Full && f.Stock >= 0, "Invalid shift or services report.");
        }
        foreach (var s in snapshot.Inventory)
            Require(s != null && _operations.ContainsKey(s.RoomId) && s.SortedLoads >= 0 && s.RecycledLoads >= 0 &&
                s.CleanLinen >= 0 && s.DirtyLinen >= 0 && s.Assistance >= 0 && _supplies.TryAdd(s.RoomId, s),
                "Missing, duplicate or invalid material stock.");
        foreach (long id in snapshot.Pickups) Require(id > 0 && id < _nextPersonId && _collectedToday.Add(id), "Invalid parcel pickup.");
        foreach (long id in snapshot.Guardians) Require(id > 0 && id < _nextPersonId && _careToday.Add(id), "Invalid household handoff.");
        var ids = new HashSet<long>();
        foreach (var entry in World.Ledger.Where(e => e.Category == "Sales.Services"))
        {
            const string prefix = "Service #";
            int comma = entry.Description.IndexOf(',');
            Require(entry.Description.StartsWith(prefix, StringComparison.Ordinal) && comma > prefix.Length &&
                long.TryParse(entry.Description.AsSpan(prefix.Length, comma - prefix.Length), out long paid) &&
                paid > 0 && paid < _nextVisit && ids.Add(paid) && entry.AmountMinor > 0, "Invalid or duplicate service receipt.");
        }
        var seats = new HashSet<(long, int)>();
        var lockers = new HashSet<(long, int)>();
        foreach (var t in snapshot.Visits)
        {
            Require(t != null && t.Id > 0 && t.Id < _nextVisit && ids.Add(t.Id) && _people.ContainsKey(t.PersonId)
                && !_visits.ContainsKey(t.PersonId) && _serviceVisits.TryAdd(t.PersonId, t) &&
                _facilities.ContainsKey(t.RoomId) && t.Kind != null, "Duplicate or missing service claim.");
            var d = ServiceCatalog.Find(_facilities[t.RoomId].DefinitionId)!;
            var p = _people[t.PersonId];
            var trip = Transport.JourneyFor(p.Id)!;
            var outing = OutingFor(p.Id);
            Require(!d.IsOperations && HandlesVisit(d.Id, t.Kind) && t.RequestedAt >= 0 && t.RequestedAt <= Tick &&
                t.ReturnBy > t.RequestedAt && t.ReturnBy <= Tick + 31 * 86400L &&
                t.PriceMinor is >= 0 and <= 100_000_000 && (d.FeeMinor != 0 && t.Kind != "first-aid-room" || t.PriceMinor == 0) &&
                !p.IsDisplaced && p.Role != "Staff" && (outing == null ? p.Role is "Customer" or "Tourist" ||
                    t.PickupAt.HasValue && !t.Collecting : outing.Purpose == "Service"), "Invalid service terms or actor.");
            Require(trip.DestinationFloor == Room(p.RoomId)!.Floor && trip.DestinationX == Room(p.RoomId)!.X &&
                (t.ArrivedAt == null || t.ArrivedAt >= t.RequestedAt && t.ArrivedAt <= Tick), "Invalid visit destination or arrival.");
            Require(t.Locker is int locker ? d.Id == "parcel-lockers" && locker >= 0 && locker < d.Capacity
                    && lockers.Add((t.RoomId, locker)) && (t.Slot == null || t.Slot == locker)
                    : d.Id != "parcel-lockers" || t.Slot == null, "Duplicate or missing package.");
            if (t.Slot is int slot)
            {
                Require(slot >= 0 && slot < d.Capacity && seats.Add((t.RoomId, slot)) && t.StartedAt >= t.ArrivedAt &&
                    t.StartedAt <= Tick && t.EndsAt == t.StartedAt + 60 * d.VisitMinutes && t.EndsAt <= t.ReturnBy,
                    "Invalid station or appointment duration.");
                if (d.Id == "daycare")
                    Require(t.PickupAt >= t.StartedAt && p.Role is "Resident" or "Owner" or "Worker" &&
                        (t.Collecting ? p.RoomId == t.RoomId : p.RoomId != t.RoomId), "Invalid daycare pickup.");
                else Require(p.Activity == PersonActivity.Visiting && p.RoomId == t.RoomId && p.ActionAt == t.EndsAt &&
                    t.EndsAt > Tick && trip.State == JourneyState.Arrived && t.PickupAt == null, "Invalid active service.");
            }
            else Require(t.StartedAt == null && t.EndsAt == null && t.PickupAt == null && p.RoomId == t.RoomId &&
                p.Activity == PersonActivity.Arriving && (t.ArrivedAt == null || trip.State == JourneyState.Arrived),
                "Invalid pending visit.");
            Require(t.PickupAt.HasValue || !t.Collecting && !t.Cancelled, "Unexpected pickup instruction.");
        }
        foreach (var group in _serviceVisits.Values.GroupBy(v => v.RoomId))
        {
            var d = ServiceCatalog.Find(_facilities[group.Key].DefinitionId)!;
            Require((d.Id != "parcel-lockers" || group.Count(v => v.Locker != null) == Math.Min(group.Count(), d.Capacity)) &&
                group.Count() <= d.Capacity + d.QueueLimit &&
                group.Count(v => v.ArrivedAt.HasValue && !v.Slot.HasValue) <= d.QueueLimit, "Service line overflow.");
        }
        foreach (var p in _people.Values.Where(p => p.Role != "Staff" && _facilities.ContainsKey(p.RoomId)))
            Require(_serviceVisits.ContainsKey(p.Id) || p.Activity is PersonActivity.Leaving or PersonActivity.Stranded ||
                p.Activity == PersonActivity.Arriving && Transport.JourneyFor(p.Id)?.State == JourneyState.Riding,
                "Visitor without a service claim.");
    }

    private void ValidateWorkStock()
    {
        foreach (var task in _serviceTasks.Values.Where(j => !ServiceTaskIsTerminal(j) && !IsUpkeep(j.Kind) && j.Kind != ServiceTaskKind.HotelDelivery))
        {
            var s = StockFor(task.RoomId);
            Require(s != null && (task.Kind != ServiceTaskKind.Linen || s.DirtyLinen > 0) &&
                (task.Kind != ServiceTaskKind.Recycling || s.SortedLoads > 0), "Work order missing its source batch.");
        }
        foreach (var group in _serviceTasks.Values.Where(t => t.DepotRoomId.HasValue && t.Status is ServiceTaskStatus.Pending or ServiceTaskStatus.Blocked)
            .GroupBy(t => t.DepotRoomId!.Value))
            Require(group.Count() <= ServiceCatalog.Find(Room(group.Key)!.DefinitionId)!.QueueLimit, "Operations line overflow.");
    }
}
