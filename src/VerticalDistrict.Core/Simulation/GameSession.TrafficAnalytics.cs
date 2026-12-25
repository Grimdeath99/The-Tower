using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed record TrafficFloor(int Floor, long Samples, double? AverageWait, int Waiting, long? LongestWait);
public sealed record TrafficBank(int BankId, int X, int Floor, int Waiting, long? LongestWait,
    int Riders, int Seats, bool Overloaded, bool Unavailable)
{
    public double? Utilization => Seats > 0 ? (double)Riders / Seats : null;
}

public sealed record TrafficReport(long Trips, long Abandoned, long Samples, long WaitSeconds,
    double? AverageWait, int? P95, int Waiting, long? LongestWait, AnalyticsPoint[] Series,
    TrafficBank[] Banks, TrafficFloor[] Floors, string Coverage, bool Available);

public sealed record TrafficArchive(long FromTick, TrafficBucket[] Buckets);
public sealed record TrafficBucket(long Hour, int Floor, string Model, long Trips, long Abandoned, WaitBin[] Waits);
public sealed record WaitBin(int Seconds, long Count);

public sealed partial class GameSession
{
    // One sparse histogram for each hour, boarding floor and visit type. Occurrences
    // are pooled before the mean or nearest-rank p95 is calculated, never after.
    private sealed class TrafficTally
    {
        public readonly Dictionary<int, long> Waits = new();
        public long Trips, Abandoned, Samples, Seconds;
        public double? Mean => Samples == 0 ? null : (double)Seconds / Samples;
        public void AddWait(int wait, long count)
        {
            Waits[wait] = Waits.GetValueOrDefault(wait) + count;
            Seconds += wait * count;
            Samples += count;
        }
        public void Merge(TrafficTally other, bool includeHistogram = false)
        {
            Trips += other.Trips;
            Abandoned += other.Abandoned;
            Samples += other.Samples;
            Seconds += other.Seconds;
            if (includeHistogram)
                foreach (var (seconds, count) in other.Waits) Waits[seconds] = Waits.GetValueOrDefault(seconds) + count;
        }
        public int? Percentile95()
        {
            if (Samples < 20) return null;
            long rank = Samples - Samples / 20;
            foreach (var (seconds, count) in Waits.OrderBy(bin => bin.Key))
                if ((rank -= count) <= 0) return seconds;
            return null;
        }
    }

    private const int TrafficCellLimit = 131072; // Rows plus occupied histogram bins.
    private readonly SortedDictionary<long, Dictionary<(int Floor, string Model), TrafficTally>> _traffic = new();
    private int _trafficCells;
    private long _trafficFromTick;
    private int _trafficWorldVersion = -1;
    private readonly Dictionary<long, string> _trafficRoomModels = [];
    private long OldestTrafficHour => Math.Max(0, Day - 31) * 24;
    private long TrafficHour => (Tick + ClockOriginSeconds) / 3600;

    private void AttachTraffic()
    {
        Transport.TrafficObserved += RecordTraffic;
        Transport.JourneyStarted = StartPrestigeTrip;
        Transport.JourneyFinished = FinishPrestigeTrip;
        Transport.JourneyStarted += StartShowcaseTrip;
        Transport.JourneyFinished += FinishShowcaseTrip;
        Transport.JourneyFinished += RecordActivityTrip;
        Transport.TrafficObserved += RecordActivityBoarding;
        Transport.CheckPermit = ConstructionIssue;
    }

    private string TrafficModel(long personId)
    {
        if (!_people.TryGetValue(personId, out var person)) return "Other";
        if (_trafficWorldVersion != World.TopologyVersion)
        {
            _trafficRoomModels.Clear();
            foreach (var room in World.Rooms) _trafficRoomModels[room.Id] = Rules.For(room.DefinitionId)?.Model ?? "Other";
            _trafficWorldVersion = World.TopologyVersion;
        }
        return _trafficRoomModels.GetValueOrDefault(person.ServiceTargetId ?? person.RoomId, "Other");
    }

    private void RecordTraffic(TrafficEvent kind, long personId, int floor, int wait)
    {
        long hour = TrafficHour;
        if (!_traffic.TryGetValue(hour, out var rows)) _traffic.Add(hour, rows = []);
        var key = (floor, TrafficModel(personId));
        if (!rows.TryGetValue(key, out var tally))
        {
            rows.Add(key, tally = new());
            _trafficCells++;
        }
        switch (kind)
        {
            case TrafficEvent.Boarded:
                if (!tally.Waits.ContainsKey(wait)) _trafficCells++;
                tally.AddWait(wait, 1);
                break;
            case TrafficEvent.CompletedRide: tally.Trips++; break;
            case TrafficEvent.Abandoned: tally.Abandoned++; break;
        }
        // Under unusual pressure discard complete hours, and expose the reduced
        // coverage. A read or save never changes which observations are retained.
        while (_traffic.Count != 0 && (_traffic.First().Key < OldestTrafficHour || _trafficCells > TrafficCellLimit))
        {
            var (expired, discarded) = _traffic.First();
            _trafficCells -= discarded.Values.Sum(v => 1 + v.Waits.Count);
            _traffic.Remove(expired);
            _trafficFromTick = Math.Max(_trafficFromTick, Math.Min(Tick, (expired + 1) * 3600 - ClockOriginSeconds));
        }
    }

    private TrafficArchive CaptureTraffic() => new(Math.Max(_trafficFromTick, OldestTrafficHour * 3600 - ClockOriginSeconds),
        _traffic.Where(pair => pair.Key >= OldestTrafficHour)
            .SelectMany(pair => pair.Value.OrderBy(row => row.Key.Floor).ThenBy(row => row.Key.Model, StringComparer.Ordinal)
                .Select(row => new TrafficBucket(pair.Key, row.Key.Floor, row.Key.Model, row.Value.Trips, row.Value.Abandoned,
                    row.Value.Waits.OrderBy(bin => bin.Key).Select(bin => new WaitBin(bin.Key, bin.Value)).ToArray())))
            .ToArray());

    private void RestoreTraffic(TrafficArchive? saved)
    {
        AttachTraffic();
        _trafficFromTick = saved?.FromTick ?? Tick;
        if (saved == null) return;
        Require(saved.FromTick >= 0 && saved.FromTick <= Tick && saved.Buckets is { Length: <= TrafficCellLimit },
            "Invalid traffic history extent.");
        var startHour = (saved.FromTick + ClockOriginSeconds) / 3600;
        var models = Rules.Businesses.Select(rule => rule.Model).Append("Other").ToHashSet(StringComparer.Ordinal);
        // Even the maximum supported population cannot complete more than one
        // boarding per logical second per person. Reject overflow before pooling.
        const long hourlyCeiling = 3600L * 100000;
        foreach (var bucket in saved.Buckets)
        {
            Require(bucket != null && bucket.Hour >= Math.Max(startHour, OldestTrafficHour) && bucket.Hour <= TrafficHour
                && bucket.Floor is >= ConstructionWorld.MinFloor and <= ConstructionWorld.MaxFloor
                && models.Contains(bucket.Model) && bucket.Waits != null
                && bucket.Trips is >= 0 and <= hourlyCeiling && bucket.Abandoned is >= 0 and <= hourlyCeiling
                && (bucket.Waits.Length > 0 || bucket.Trips > 0 || bucket.Abandoned > 0)
                && bucket.Waits.Length < TrafficCellLimit - _trafficCells, "Invalid traffic history bucket.");
            _trafficCells += 1 + bucket.Waits.Length;
            if (!_traffic.TryGetValue(bucket.Hour, out var rows)) _traffic.Add(bucket.Hour, rows = []);
            var tally = new TrafficTally { Trips = bucket.Trips, Abandoned = bucket.Abandoned };
            Require(rows.TryAdd((bucket.Floor, bucket.Model), tally), "Duplicate traffic history bucket.");
            foreach (var bin in bucket.Waits)
            {
                Require(bin != null && bin.Seconds is >= 0 and <= 86400 && bin.Count > 0
                    && bin.Count <= hourlyCeiling - tally.Samples && !tally.Waits.ContainsKey(bin.Seconds),
                    "Invalid or duplicate elevator wait observation.");
                tally.AddWait(bin.Seconds, bin.Count);
            }
        }
    }

    /// <summary>
    /// Boarding finishes a wait. Unloading at the planned stop finishes one
    /// passenger ride, attributed to the leg's origin. Transfers have two legs.
    /// The hall queue is live; lift load uses all occupants sharing the active seats.
    /// </summary>
    public TrafficReport TrafficAnalytics(AnalyticsScope scope)
    {
        if (scope.Days is not (0 or 1 or 7 or 30)) throw new ArgumentOutOfRangeException(nameof(scope));
        var firstDay = scope.FirstDay(Day);
        var lastDay = scope.LastDay(Day);
        var firstHour = (firstDay - 1) * 24;
        var lastHour = Math.Min(TrafficHour, lastDay * 24 - 1);
        long observedFrom = Math.Max(firstHour * 3600, ClockOriginSeconds + _trafficFromTick);
        bool available = observedFrom < (lastHour + 1) * 3600;
        var coverage = !available ? "No recorded history"
            : $"From day {1 + observedFrom / 86400}, {observedFrom / 3600 % 24:00}:{observedFrom / 60 % 60:00}";
        var total = new TrafficTally();
        var floors = new Dictionary<int, TrafficTally>();
        bool hourly = scope.Days <= 1;
        var series = new TrafficTally[hourly ? (int)(lastHour - firstHour + 1) : scope.Days];
        foreach (var (hour, rows) in _traffic)
        {
            if (hour < firstHour || hour > lastHour) continue;
            foreach (var (key, tally) in rows)
            {
                if (scope.Model != null && scope.Model != key.Model) continue;
                if (!floors.TryGetValue(key.Floor, out var floor)) floors.Add(key.Floor, floor = new());
                floor.Merge(tally);
                if (scope.Floor != null && scope.Floor != key.Floor) continue;
                total.Merge(tally, includeHistogram: true);
                int index = (int)((hour - firstHour) / (hourly ? 1 : 24));
                (series[index] ??= new()).Merge(tally);
            }
        }

        var points = series.Select((bucket, i) => new AnalyticsPoint(
            hourly ? $"{i:00}:00" : firstDay + i > 0 ? $"Day {firstDay + i}" : "Before opening", bucket?.Mean)).ToArray();
        var waiting = Transport.HallWaits().Where(j => scope.Model == null || scope.Model == TrafficModel(j.PersonId)).ToArray();
        long? Longest(IEnumerable<HallWait> queue) => queue.Select(j => (long?)(Tick - j.WaitSinceTick)).Max();
        var byFloor = waiting.ToLookup(j => j.Floor);
        var floorRows = World.Floors.Union(floors.Keys).OrderDescending().Select(f =>
        {
            var row = floors.GetValueOrDefault(f);
            return new TrafficFloor(f, row?.Samples ?? 0, row?.Mean, byFloor[f].Count(), Longest(byFloor[f]));
        }).ToArray();
        var queue = waiting.Where(j => scope.Floor == null || j.Floor == scope.Floor).ToArray();
        var byBank = queue.ToLookup(j => j.BankId);
        var banks = Transport.LiveBankLoads(scope.Floor).Select(bank =>
        {
            var calls = byBank[bank.Id];
            bool overloaded = calls.GroupBy(j => j.Floor).Any(g => g.Count() > bank.Seats);
            return new TrafficBank(bank.Id, bank.X, bank.Floor, calls.Count(), Longest(calls),
                bank.Riders, bank.Seats, overloaded, bank.Seats == 0);
        }).ToArray();
        return new(total.Trips, total.Abandoned, total.Samples, total.Seconds, total.Mean,
            total.Percentile95(), queue.Length, Longest(queue), points, banks, floorRows, coverage, available);
    }
}
