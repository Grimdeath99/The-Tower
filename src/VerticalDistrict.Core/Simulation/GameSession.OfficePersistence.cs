namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    private OfficeState[]? CaptureOffices() => _offices.Count == 0 ? null : _offices.Values.Select(s => s.Copy()).ToArray();

    private void RestoreOffices(OfficeState[]? saved)
    {
        var rooms = World.Rooms.Where(r => OfficeCatalog.IsRoom(r.DefinitionId)).ToDictionary(r => r.Id);
        Require((saved?.Length ?? 0) == rooms.Count, "Missing office clocks.");
        var names = new HashSet<string>();
        foreach (var s in saved ?? [])
        {
            Require(s != null && rooms.ContainsKey(s.RoomId) && !_offices.ContainsKey(s.RoomId)
                && s.BuiltAt >= 0 && s.BuiltAt <= Tick && s.SearchSeconds >= 0 && s.SearchSeconds <= s.VacantSeconds
                && s.VacantSeconds <= Tick - s.BuiltAt && s.RentFraction is >= 0 and < 86400, "Invalid office clocks.");
            var room = rooms[s.RoomId];
            var d = OfficeCatalog.Find(room.DefinitionId)!;
            var op = _operations[s.RoomId];
            Require(OfficeTier(d, op.PriceMinor) != 0 && op.Staff == 0 && s.Arrivals is { Length: 24 }
                && s.Arrivals.All(a => a is >= 0 and <= 100000) && s.Levels?.Length == d.Height
                && s.Levels.All(l => l != null && l.Trips >= 0 && l.Late >= 0 && l.Late <= l.Trips
                    && l.Missed >= 0 && l.WaitSeconds >= 0) && s.Levels.Sum(l => (long)l.Trips) == s.Arrivals.Sum()
                && s.Commuters >= 0 && s.Commuters <= s.Arrivals.Sum(),
                "Invalid office price, traffic or staffing.");
            var t = TenantFor(s.RoomId);
            if (t == null)
                Require(s.TenantId == 0 && s.Company == "" && s.RenewalTick == 0 && s.AccountedAt == 0,
                    "Vacant office retained a contract.");
            else
                Require(t.Id == s.TenantId && t.Status is TenancyStatus.Active or TenancyStatus.Departing
                    && !string.IsNullOrWhiteSpace(s.Company) && s.Company.Length <= 120 && names.Add(s.Company)
                    && s.SearchSeconds == 0 && s.AccountedAt >= s.BuiltAt && s.AccountedAt <= Tick
                    && s.RenewalTick >= s.AccountedAt && s.RenewalTick <= Tick + d.TermDays * 86400L
                    && (s.RenewalTick + ClockOriginSeconds) / 86400 + 1 == t.RenewalDay
                    && (t.Status == TenancyStatus.Departing || s.RenewalTick > Tick),
                    "The employer, contract and renewal clocks disagree.");
            _offices.Add(s.RoomId, s.Copy() with { Design = d });
            foreach (var tenant in _tenants.Values.Where(t => t.RoomId == room.Id))
            {
                Require(tenant.MemberIds.Length == d.Capacity && OfficeTier(d, tenant.AgreedRentMinor) != 0
                    && tenant.MemberIds.Select((member, slot) => member == tenant.MemberIds[0] + slot).All(b => b),
                    "Invalid assignment or signed office price.");
                foreach (long id in tenant.MemberIds)
                    if (_people.TryGetValue(id, out var p) && p.RoomId == room.Id
                        && p.Activity is PersonActivity.Arriving or PersonActivity.Visiting)
                    {
                        var trip = Transport.JourneyFor(id)!;
                        Require(trip.DestinationFloor == WorkerOrigin(room, id).Floor && trip.DestinationX == room.X,
                            "Worker destination disagrees with the assigned office level.");
                    }
            }
        }
    }
}
