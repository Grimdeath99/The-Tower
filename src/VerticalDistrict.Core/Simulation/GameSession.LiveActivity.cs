using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed record PeriodActivity(long Trips = 0, long Boardings = 0, long WaitSeconds = 0,
    int PeakQueue = 0, long Transfers = 0)
{
    public double? MeanWait => Boardings == 0 ? null : (double)WaitSeconds / Boardings;
}

public sealed record ActivityDay(long Day, long FromTick, long StartingProfitMinor, long SalesMinor, long Sales,
    PeriodActivity[] Periods);

public sealed record LiveRoom(string Name, int Floor, int Bay, RoomActivityView Activity, bool AutoVisits);

public sealed record TowerActivityReport(long Tick, long Day, string Time, StandbyPeriod Period,
    int People, int Registered, int Present, int StaffInside, int OccupiedRooms, int TotalRooms,
    int BusyRooms, long SalesMinor, long Sales, long NetMinor, PeriodActivity[] Periods, TravelActivity Travel, LiveRoom[] Rooms);

public sealed partial class GameSession
{
    // One observer of committed transport and ledger events. Counts never depend
    // on whether a view is open or on the number of frames in a batch.
    private ActivityDay? _liveDay = NewActivityDay(1, 0, 0);
    private static ActivityDay NewActivityDay(long day, long tick, long opening) =>
        new(day, tick, opening, 0, 0, [new(), new(), new(), new()]);

    private void BeginActivityTick()
    {
        if (_liveDay?.Day == Day) return;
        // A pre-activity save begins observing on its next simulation tick.
        bool midnight = (Tick + ClockOriginSeconds) % 86400 == 0;
        _liveDay = NewActivityDay(Day, Tick, midnight ? 0 : TodayProfitMinor);
    }

    private void RecordActivityTrip(long person, int wait, int rides, bool arrived)
    {
        if (!arrived || _liveDay == null) return;
        ref var row = ref _liveDay.Periods[(int)Transport.ActiveStandbyPeriod];
        row = row with { Trips = row.Trips + 1 };
    }

    private void RecordActivityBoarding(TrafficEvent kind, long person, int floor, int wait)
    {
        if (kind != TrafficEvent.Boarded || _liveDay == null) return;
        ref var row = ref _liveDay.Periods[(int)Transport.ActiveStandbyPeriod];
        // A redirected passenger can carry completed rides from an earlier request.
        int baseline = _prestige.Active.TryGetValue(person, out var trip) ? trip.InitialRides : 0;
        row = row with { Boardings = row.Boardings + 1, WaitSeconds = row.WaitSeconds + wait,
            Transfers = row.Transfers + (Transport.IsTransferBoarding(person, baseline) ? 1 : 0) };
    }

    private void RecordQueuePeak(int count)
    {
        if (count == 0 || _liveDay == null) return;
        ref var row = ref _liveDay.Periods[(int)Transport.ActiveStandbyPeriod];
        if (count > row.PeakQueue) row = row with { PeakQueue = count };
    }

    private void RecordActivityPosting(string category, long amount)
    {
        if (_liveDay is not { } day || amount <= 0 || category is not ("Sales.Shop" or "Sales.Food")) return;
        _liveDay = day with { Sales = day.Sales + 1, SalesMinor = day.SalesMinor + amount };
    }

    private ActivityDay? CaptureLiveActivity() => _liveDay is { } day ? day with { Periods = [.. day.Periods] } : null;

    private void RestoreLiveActivity(ActivityDay? state)
    {
        if (state != null)
        {
            Require(state.Day == Day && state.FromTick >= 0 && state.FromTick <= Tick &&
                (state.FromTick + ClockOriginSeconds) / 86400 + 1 == Day &&
                state.SalesMinor >= state.Sales && state.Sales is >= 0 and <= 100_000L * 86400 &&
                (state.Sales == 0) == (state.SalesMinor == 0) &&
                state.StartingProfitMinor >= -_todayExpenses && state.StartingProfitMinor <= _todayRevenue &&
                state.Periods is { Length: 4 } && state.Periods.All(p => p is
                    { Trips: >= 0 and <= 100_000L * 86400, Boardings: >= 0 and <= 100_000L * 86400,
                      Transfers: >= 0, PeakQueue: >= 0 and <= 100_000, WaitSeconds: >= 0 }
                    && p.Transfers <= p.Boardings && (decimal)p.WaitSeconds <= (decimal)p.Boardings * Tick),
                "Invalid daily tower activity.");
        }
        _liveDay = state;
    }

    public TowerActivityReport TowerActivity(bool includeRooms = false)
    {
        var rooms = RoomActivity();
        int present = 0, staff = 0, occupied = 0, busy = 0;
        foreach (var room in rooms.Values)
        {
            present += room.Present;
            staff += room.StaffInside;
            if (room.Present > 0) occupied++;
            if (room.State == "busy") busy++;
        }
        var list = includeRooms ? World.Rooms.Where(r => rooms.ContainsKey(r.Id)).OrderBy(r => r.Floor).ThenBy(r => r.X)
            .Select(r => new LiveRoom(World.Catalog.Get(r.DefinitionId).Name, r.Floor, r.X + 1, rooms[r.Id], AutoVisits(r.Id))).ToArray()
            : Array.Empty<LiveRoom>();
        var day = CaptureLiveActivity() ?? NewActivityDay(Day, Tick, TodayProfitMinor);
        return new(Tick, Day, Transport.StandbyTime, Transport.ActiveStandbyPeriod, PhysicalPopulation,
            RegisteredPopulation, present, staff, occupied, rooms.Count, busy, day.SalesMinor, day.Sales,
            TodayProfitMinor - day.StartingProfitMinor, day.Periods, Transport.ReadTravelActivity(), list);
    }
}
