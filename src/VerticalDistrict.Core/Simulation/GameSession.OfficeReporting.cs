namespace VerticalDistrict.Core.Simulation;

public sealed record OfficeLevelReport(int Floor, int Capacity, int Inside, int Trips, int Late, int Missed,
    int WaitSeconds, bool Reachable, string Reason);
public sealed record OfficeReport(long RoomId, string Company, string Status, string AttendanceNote, int Capacity,
    int Inside, int OnSite, int Satisfaction, int OpenOrders, int TermDays, int AskingPercent, int VacancyMinutes,
    long SignedMinor, long AskingMinor, long RenewalTick, long SearchRemainingSeconds, long RentMinor, long UpkeepMinor,
    int[] HourlyArrivals, OfficeLevelReport[] Levels);
public sealed record OfficeAnalytics(int Suites, int Leased, int LeasedArea, int TotalArea, int OnSite, int Capacity,
    long VacancyMinutes, long RentMinor, long UpkeepMinor, long NetMinor, int[] HourlyArrivals,
    OfficeLevelReport[] Levels, OfficeReport[] Rooms);

public sealed partial class GameSession
{
    public OfficeReport? OfficeFor(long roomId) => _offices.TryGetValue(roomId, out var s)
        ? OfficeReportFor(s, World.Ledger.Where(e => e.EntityId == roomId && e.Category == "Operations.FacilityUpkeep")
            .Sum(e => -e.AmountMinor)) : null;

    private OfficeReport OfficeReportFor(OfficeState s, long upkeep)
    {
        var room = Room(s.RoomId)!;
        var d = s.Design;
        var op = _operations[room.Id];
        var tenant = _tenants.GetValueOrDefault(s.TenantId);
        var tier = OfficeTier(d, op.PriceMinor);
        var markers = OfficeLayout.For(d).Markers;
        var desks = new int[d.Height];
        int onSite = 0, onBreak = 0, inTransit = 0;
        if (tenant != null)
            for (int i = 0; i < tenant.MemberIds.Length; i++)
            {
                if (!_people.TryGetValue(tenant.MemberIds[i], out var worker)) continue;
                onSite++;
                if (_outings.ContainsKey(worker.Id)) onBreak++;
                else if (worker.Activity == PersonActivity.Visiting && worker.RoomId == s.RoomId)
                    desks[markers[i].FloorOffset]++;
                else inTransit++;
            }
        var levels = new OfficeLevelReport[d.Height];
        var entrance = Entrance;
        for (int i = 0; i < d.Height; i++)
        {
            var c = s.Levels[i];
            int floor = room.Floor + i;
            bool reachable = BlockedOfficeFloor(entrance, room.X, floor, 1) == null;
            levels[i] = new(floor, markers.Count(m => m.FloorOffset == i), desks[i], c.Trips, c.Late,
                c.Missed, c.WaitSeconds, reachable, !reachable ? OfficeAccessWarning(floor, room.X) :
                c.Missed > 0 ? "Missed trips · check access and lift queues" :
                c.Late > 0 ? "Commutes over five minutes" : c.WaitSeconds > 0 ? "Lift queue" : "");
        }
        int inside = desks.Sum();
        bool signed = tenant?.Status == TenancyStatus.Active;
        var warning = OperatingWarning(room.Id);
        string status = OfficeFitting(room.Id) ? "Construction" : tenant == null ? "Vacant" : !signed ? "Moving out" :
            warning != "Operating" ? "Closed" : inside == 0 ? "Quiet" : inside * 4 >= d.Capacity * 3 ? "Busy" : "Occupied";
        string note = status switch
        {
            "Construction" => "Fitting out all levels",
            "Moving out" => "Waiting for the last employee to leave",
            "Vacant" when !op.Open => "Listing paused by manager",
            "Vacant" when !Ready(room, op, Rules.For(d.Id)!, false) => warning,
            "Vacant" when s.SearchSeconds >= SearchTime(d, tier) => "Waiting for market demand",
            "Vacant" => "Seeking an employer",
            "Closed" when !d.WorksOn(Day) && op.Open => "Weekend · outside working week",
            "Closed" => warning,
            _ when onBreak > 0 => Hour is 11 or 12 or 13 ? $"{onBreak} away for lunch" : $"{onBreak} on a break",
            _ when inTransit > 0 => $"{inTransit} travelling",
            _ when levels.Any(l => l.Missed > 0) => "Missed trips · check floor access",
            _ when inside == 0 => $"Next shift starts at {d.OpenHour:00}:00",
            _ => $"{inside} at work"
        };
        return new(room.Id, OfficeCompany(room.Id), status, note, d.Capacity, inside, onSite, DemandFor(room.Id).Satisfaction,
            _serviceTasks.Values.Count(t => t.RoomId == room.Id && !ServiceTaskIsTerminal(t)), d.TermDays, tier,
            (int)Math.Min(int.MaxValue, s.VacantSeconds / 60), signed ? tenant!.AgreedRentMinor : 0, op.PriceMinor,
            signed ? s.RenewalTick : 0, tenant == null ? Math.Max(0, SearchTime(d, tier) - s.SearchSeconds) : 0,
            op.GrossRevenueMinor, upkeep, [.. s.Arrivals], levels);
    }

    public OfficeAnalytics OfficeSummary()
    {
        var expenses = World.Ledger.Where(e => e.Category == "Operations.FacilityUpkeep" && e.EntityId.HasValue)
            .GroupBy(e => e.EntityId!.Value).ToDictionary(g => g.Key, g => g.Sum(e => -e.AmountMinor));
        var rooms = _offices.Values.Select(s => OfficeReportFor(s, expenses.GetValueOrDefault(s.RoomId))).ToArray();
        int Area(OfficeReport r) => World.RoomWidth(Room(r.RoomId)!) * r.Levels.Length;
        var leased = rooms.Where(r => r.SignedMinor > 0).ToArray();
        long rent = rooms.Sum(r => r.RentMinor), upkeep = rooms.Sum(r => r.UpkeepMinor);
        var levels = rooms.SelectMany(r => r.Levels).GroupBy(l => l.Floor).OrderBy(g => g.Key)
            .Select(g => new OfficeLevelReport(g.Key, g.Sum(l => l.Capacity), g.Sum(l => l.Inside), g.Sum(l => l.Trips),
                g.Sum(l => l.Late), g.Sum(l => l.Missed), g.Sum(l => l.WaitSeconds), g.All(l => l.Reachable),
                g.OrderBy(l => l.Reachable).ThenByDescending(l => l.Missed).ThenByDescending(l => l.Late)
                    .ThenByDescending(l => l.WaitSeconds).First().Reason)).ToArray();
        return new(rooms.Length, leased.Length, leased.Sum(Area), rooms.Sum(Area), rooms.Sum(r => r.OnSite),
            rooms.Sum(r => r.Capacity), rooms.Sum(r => (long)r.VacancyMinutes), rent, upkeep, rent - upkeep,
            Enumerable.Range(0, 24).Select(h => rooms.Sum(r => r.HourlyArrivals[h])).ToArray(), levels, rooms);
    }
}
