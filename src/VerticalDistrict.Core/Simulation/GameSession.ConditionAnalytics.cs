using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed record ConditionReport(ConditionRoom[] Rooms, double? Satisfaction, double? Noise, int Demand,
    int Supply, int Served, int Backlog, int Blocked, ComplaintState[] Complaints, AnalyticsPoint[] SatisfactionTrend,
    AnalyticsPoint[] UtilityTrend, AnalyticsAlert[] Alerts, long SinceTick);
public sealed record ConditionRoom(long RoomId, int Floor, string Model, int Satisfaction, int? Noise,
    long? NoiseSourceId, bool Supplied, ServiceTask? Task);
public sealed record AnalyticsAlert(string Id, string Severity, string Tab, string Condition, string Evidence,
    long FirstTick, int? Floor, string? Model, long? RoomId, int? BankId);

public sealed record ConditionArchive(long SinceTick, ConditionBucket[] Hours, ConditionBucket[] Days, AlertClock[] Clocks);
public sealed record ConditionBucket(long Index, ConditionTotals[] Groups);
public sealed record ConditionTotals(int Floor, string Model, int Count, int ScoreSum, int Supplied);
public sealed record AlertClock(string Id, long FirstTick);

public sealed partial class GameSession
{
    // One slot per commissioned room. Allocation follows increasing room ID in HasUtilities.
    private const int MunicipalUtilityCapacity = 16;
    public int UtilityCapacity => MunicipalUtilityCapacity + World.Rooms.Where(r => r.DefinitionId == "utility-room" && IsAccessible(r.Id)
        && _operations.TryGetValue(r.Id, out var op) && op.Open && op.Staff > 0).Sum(r => Rules.For(r.DefinitionId)!.Capacity);
    // An hourly bucket describes a single boundary observation. Daily sums fold
    // observed rooms, never averages of varying floor populations. Yesterday stays
    // available by hour. Older days need only one set of totals per floor/model.
    private readonly SortedDictionary<long, ConditionTotals[]> _conditionHours = new();
    private readonly SortedDictionary<long, ConditionTotals[]> _conditionDays = new();
    private readonly Dictionary<string, long> _conditionClocks = new(StringComparer.Ordinal);
    private long _conditionSince;
    private long ConditionHour => (Day - 1) * 24 + Hour;

    private static ConditionTotals[] CombineConditionTotals(IEnumerable<ConditionTotals> samples)
        => samples.GroupBy(s => (s.Floor, s.Model)).OrderBy(g => g.Key.Floor)
            .ThenBy(g => g.Key.Model, StringComparer.Ordinal)
            .Select(g => new ConditionTotals(g.Key.Floor, g.Key.Model, g.Sum(s => s.Count),
                g.Sum(s => s.ScoreSum), g.Sum(s => s.Supplied))).ToArray();

    private void TrackConditions()
    {
        TrackAlertClocks();
        if ((Tick + ClockOriginSeconds) % 3600 != 0) return;
        long hour = ConditionHour;
        if (Hour == 0)
        {
            _conditionDays[Day - 1] = CombineConditionTotals(_conditionHours
                .Where(h => h.Key >= hour - 24 && h.Key < hour).SelectMany(h => h.Value));
            foreach (var key in _conditionHours.Keys.TakeWhile(h => h < hour - 24).ToArray())
                _conditionHours.Remove(key);
            foreach (var key in _conditionDays.Keys.TakeWhile(day => day < Day - 30).ToArray())
                _conditionDays.Remove(key);
        }
        int capacity = UtilityCapacity;
        _conditionHours[hour] = CombineConditionTotals(World.Rooms.OrderBy(r => r.Id)
            .Select((room, slot) => new ConditionTotals(room.Floor, Rules.For(room.DefinitionId)!.Model,
                1, _experiences[room.Id].Satisfaction, (Metered ? HasUtilities(room.Id) : slot < capacity) ? 1 : 0)));
    }

    private (AnalyticsPoint[] Satisfaction, AnalyticsPoint[] Coverage) ConditionSeries(AnalyticsScope scope)
    {
        bool hourly = scope.Days is 0 or 1;
        int length = hourly ? 24 : scope.Days;
        var scores = new AnalyticsPoint[length];
        var coverage = new AnalyticsPoint[length];
        var source = hourly ? _conditionHours : _conditionDays;
        long start = hourly ? (scope.FirstDay(Day) - 1) * 24 : scope.FirstDay(Day);
        for (int i = 0; i < length; i++)
        {
            string label = start + i < (hourly ? 0 : 1) ? "Before opening"
                : hourly ? $"D{scope.FirstDay(Day)} {i:00}:00" : $"Day {start + i}";
            long observations = 0, sum = 0, supplied = 0;
            if (source.TryGetValue(start + i, out var groups))
                foreach (var group in groups)
                {
                    if (!scope.Includes(group.Floor, group.Model)) continue;
                    observations += group.Count;
                    sum += group.ScoreSum;
                    supplied += group.Supplied;
                }
            scores[i] = new(label, observations == 0 ? null : (double)sum / observations);
            coverage[i] = new(label, observations == 0 ? null : 100d * supplied / observations);
        }
        return (scores, coverage);
    }

    public ConditionReport ConditionAnalytics(AnalyticsScope scope)
    {
        if (scope.Days is not (0 or 1 or 7 or 30)) throw new ArgumentOutOfRangeException(nameof(scope));
        int capacity = UtilityCapacity;
        var entries = new List<ConditionRoom>();
        var jobs = _serviceTasks.Values.Where(t => !ServiceTaskIsTerminal(t)).ToLookup(t => t.RoomId);
        int backlog = 0, blockedCount = 0;
        int slot = 0;
        foreach (var room in World.Rooms.OrderBy(r => r.Id))
        {
            bool supplied = Metered ? HasUtilities(room.Id) : slot++ < capacity;
            var model = Rules.For(room.DefinitionId)!.Model;
            if (!scope.Includes(room.Floor, model) || !_experiences.TryGetValue(room.Id, out var score)) continue;
            // Exposure applies only to homes, condos and hotels. In these rooms
            // zero really is a measured absence of a local disturbance.
            NearbyInfluence? noise = CanInsulateModel(model) ? AssessNeighborhood(room, model).Noise : null;
            var active = jobs[room.Id];
            backlog += active.Count();
            blockedCount += active.Count(t => t.Status == ServiceTaskStatus.Blocked);
            var representative = active.FirstOrDefault(t => t.Status == ServiceTaskStatus.Blocked) ?? active.FirstOrDefault();
            entries.Add(new(room.Id, room.Floor, model, score.Satisfaction, noise?.Points,
                noise is { Points: > 0 } source ? source.RoomId : null, supplied, representative));
        }
        var (scores, coverage) = ConditionSeries(scope);
        var (alerts, complaints) = ConditionIssues(scope, entries.ToDictionary(item => item.RoomId));
        return new(entries.ToArray(), entries.Average(r => (double?)r.Satisfaction), entries.Average(r => (double?)r.Noise),
            entries.Count, capacity, entries.Count(r => r.Supplied), backlog, blockedCount, complaints,
            scores, coverage, alerts, _conditionSince);
    }

    // A complaint already has a durable ID and recorded creation time. Separate
    // clocks are needed only for signals without a timestamp in the simulation.
    private void TrackAlertClocks()
    {
        var current = new HashSet<string>(StringComparer.Ordinal);
        void Observe(string key)
        {
            current.Add(key);
            _conditionClocks.TryAdd(key, Tick);
        }
        foreach (var experience in _experiences.Values)
        {
            if (experience.Satisfaction >= 40) continue;
            var key = $"score:{experience.RoomId}";
            if (experience.Satisfaction < 35 || _conditionClocks.ContainsKey(key)) Observe(key);
        }
        foreach (var bank in Transport.LiveBankLoads(null))
            if (bank.Seats == 0) Observe($"bank:{bank.Id}");
        foreach (var queue in QueuesOverLimit())
            Observe($"queue:{queue.BankId}:{queue.Floor}");
        foreach (var key in _conditionClocks.Keys.Where(k => !current.Contains(k)).ToArray())
            _conditionClocks.Remove(key);
    }

    private IEnumerable<(int BankId, int Floor, int Count, long Wait)> QueuesOverLimit()
    {
        foreach (var queue in Transport.HallWaits().GroupBy(j => (j.BankId, j.Floor)))
        {
            long oldest = Tick - queue.Min(j => j.WaitSinceTick);
            int limit = Rules.Management.TravelComfortSeconds;
            if (oldest >= limit || oldest >= 2 * limit / 3 && _conditionClocks.ContainsKey($"queue:{queue.Key.BankId}:{queue.Key.Floor}"))
                yield return (queue.Key.BankId, queue.Key.Floor, queue.Count(), oldest);
        }
    }

    public IReadOnlyList<AnalyticsAlert> AnalyticsAlerts => ConditionIssues(new()).Alerts;

    private (AnalyticsAlert[] Alerts, ComplaintState[] Complaints) ConditionIssues(AnalyticsScope scope,
        IReadOnlyDictionary<long, ConditionRoom>? observations = null)
    {
        var issues = new List<AnalyticsAlert>();
        var complaints = new List<ComplaintState>();
        var rooms = World.Rooms.Where(r => observations == null || observations.ContainsKey(r.Id)).ToDictionary(r => r.Id);
        HashSet<long>? suppliedIds = null;
        var blocked = _serviceTasks.Values.Where(t => t.Status == ServiceTaskStatus.Blocked
            && Tick - t.UpdatedTick >= Rules.Management.ServiceRetrySeconds).ToArray();
        var careBlocked = blocked.Where(t => IsUpkeep(t.Kind)).Select(t => t.RoomId).ToHashSet();
        void RoomIssue(RoomInstance room, string id, string severity, string tab, string title, string evidence, long since)
            => issues.Add(new(id, severity, tab, title,
                OfficeCompany(room.Id) is { Length: > 0 } employer ? $"{employer} · {evidence}" : evidence, since, room.Floor,
                Rules.For(room.DefinitionId)!.Model, room.Id, null));

        foreach (var task in blocked)
            if (rooms.TryGetValue(task.RoomId, out var room))
            {
                var op = _operations[room.Id];
                RoomIssue(room, $"job:{task.Id}", op.Dirty || op.Condition < 30 || op.Cleanliness < 35 ? "Critical" : "Warning",
                    "Utilities", "Service work blocked", task.Reason, task.UpdatedTick);
            }

        foreach (var complaint in _complaints)
        {
            if (complaint.ResolvedTick.HasValue || !rooms.TryGetValue(complaint.RoomId, out var room)) continue;
            var op = _operations[room.Id];
            var rule = Rules.For(room.DefinitionId)!;
            var score = _experiences[room.Id];
            var observed = observations?.GetValueOrDefault(room.Id);
            // Paused management commands can fix a cause before the next
            // complaint review. Keep the saved complaint registry untouched.
            if (complaint.Code == "Closed" && op.Open || complaint.Code == "Staff" && op.Staff >= rule.Staff) continue;
            if (complaint.Code == "Utilities")
            {
                bool supplied = Metered ? HasUtilities(room.Id) : observed?.Supplied ?? (suppliedIds ??= World.Rooms.OrderBy(r => r.Id)
                    .Take(UtilityCapacity).Select(r => r.Id).ToHashSet()).Contains(room.Id);
                if (supplied) continue;
            }
            int noise = 0;
            if (complaint.Code == "NeighborhoodNoise")
            {
                noise = observed?.Noise ?? AssessNeighborhood(room, rule.Model).Noise.Points;
                if (noise < 8) continue;
            }
            complaints.Add(complaint);
            if (careBlocked.Contains(room.Id) && complaint.Code is "Cleaning" or "ServiceRoute" or "Condition") continue;
            // Discrete failures are actionable immediately. Other complaints
            // have to survive two minutes before appearing in the HUD.
            bool urgent = complaint.Code is "Access" or "Utilities" or "ServiceRoute";
            if (!urgent && Tick - complaint.CreatedTick < 120) continue;
            var (tab, title, evidence) = complaint.Code switch
            {
                "Closed" => ("Satisfaction", "Room closed", "Closed by the manager."),
                "Access" => ("Traffic", "No public route", complaint.Message),
                "Staff" => ("Satisfaction", "Below minimum staff", $"{op.Staff} assigned · {rule.Staff} required"),
                "Utilities" => ("Utilities", "Utility shortage", Metered ? UtilityInfo(room.Id)?.Status ?? "Disconnected" : $"No free utility slot for room #{room.Id}."),
                "Cleaning" => ("Utilities", "Cleaning overdue", $"Cleanliness {op.Cleanliness}/100"),
                "Condition" => ("Utilities", "Maintenance needed", $"Condition {op.Condition}/100"),
                "ServiceRoute" => ("Utilities", "No service route", complaint.Message),
                "Price" when CommittedRate(op, rule.Model) is long rate =>
                    ("Satisfaction", rule.Model is "Office" or "Home" ? "High agreed rent" : "High agreed price",
                        $"Agreed ${(rate / 100m).ToString("N2", System.Globalization.CultureInfo.InvariantCulture)} · above reference price"),
                "Price" => ("Satisfaction", "High asking price", $"Asking ${(op.PriceMinor / 100m).ToString("N2", System.Globalization.CultureInfo.InvariantCulture)} · above reference price"),
                "Travel" => ("Traffic", "Long journeys or waits", $"Last journey {score.LastTravelSeconds:N0} s · check current queues"),
                "Security" => ("Utilities", "Security shortfall", $"Coverage below peak of {PeakPopulation:N0} people"),
                "NeighborhoodNoise" => ("Satisfaction", "Noise exposure", $"Noise index {noise} · complaint threshold 8"),
                "Completion" => ("Satisfaction", "Failed visits", $"Activity score {score.CompletionScore}/100"),
                _ => ("Satisfaction", "Room complaint", complaint.Message)
            };
            RoomIssue(room, $"complaint:{complaint.Id}", urgent ? "Critical" : "Warning", tab, title, evidence, complaint.CreatedTick);
        }
        if (_conditionClocks.Count > 0)
        {
            foreach (var score in _experiences.Values)
            {
                if (score.Satisfaction >= 40 || !rooms.TryGetValue(score.RoomId, out var room)) continue;
                var key = $"score:{room.Id}";
                if (_conditionClocks.TryGetValue(key, out long first))
                    RoomIssue(room, key, "Critical", "Satisfaction", "Low satisfaction",
                        $"Room score {score.Satisfaction}/100 · recovery at 40", first);
            }
        }
        // Equipment is shared by all categories. A stopped bank is one issue,
        // visible on any of its served floors. A queue belongs to one stop.
        if (scope.Model == null && _conditionClocks.Count > 0)
        {
            foreach (var bank in Transport.LiveBankLoads(scope.Floor))
            {
                if (bank.Seats != 0) continue;
                var key = $"bank:{bank.Id}";
                if (_conditionClocks.TryGetValue(key, out long first))
                    issues.Add(new(key, "Critical", "Traffic", "Elevator bank offline",
                        $"Bank {bank.Id} · no cars available", first, bank.Floor, null, null, bank.Id));
            }
            foreach (var queue in QueuesOverLimit())
            {
                if (scope.Floor.HasValue && scope.Floor != queue.Floor) continue;
                var key = $"queue:{queue.BankId}:{queue.Floor}";
                if (_conditionClocks.TryGetValue(key, out long first))
                    issues.Add(new(key, "Warning", "Traffic", "Long elevator wait",
                        $"{queue.Count} waiting · longest {queue.Wait:N0} s", first, queue.Floor, null, null, queue.BankId));
            }
        }
        return (issues.OrderBy(x => x.Severity == "Critical" ? 0 : 1)
            .ThenBy(x => x.FirstTick).ThenBy(x => x.Id, StringComparer.Ordinal).ToArray(), complaints.ToArray());
    }

    private ConditionArchive CaptureConditions() => new(_conditionSince,
        _conditionHours.Select(h => new ConditionBucket(h.Key, h.Value.ToArray())).ToArray(),
        _conditionDays.Select(d => new ConditionBucket(d.Key, d.Value.ToArray())).ToArray(),
        _conditionClocks.OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => new AlertClock(pair.Key, pair.Value)).ToArray());

    private void RestoreConditions(ConditionArchive? saved)
    {
        _conditionSince = Tick;
        if (saved == null) return;
        Require(saved.SinceTick >= 0 && saved.SinceTick <= Tick && saved.Hours != null
            && saved.Days != null && saved.Clocks != null, "Invalid condition history.");
        _conditionSince = saved.SinceTick;
        long startHour = (_conditionSince + ClockOriginSeconds) / 3600;
        RestoreBuckets(saved.Hours, _conditionHours, Math.Max(startHour + 1, (Day - 2) * 24), ConditionHour, 1);
        RestoreBuckets(saved.Days, _conditionDays, Math.Max(startHour / 24 + 1, Day - 30), Day - 1, 24);
        foreach (var clock in saved.Clocks)
        {
            Require(clock != null && clock.FirstTick > saved.SinceTick && clock.FirstTick <= Tick
                && clock.FirstTick % 60 == 0 && clock.Id is { Length: > 0 and <= 48 }, "Invalid alert timestamp.");
            bool valid = clock.Id.Split(':') switch
            {
                ["score", var room] => long.TryParse(room, out long roomId) && roomId > 0,
                ["bank", var bank] => int.TryParse(bank, out int bankId) && bankId > 0,
                ["queue", var id, var floor] => int.TryParse(id, out int bankId) && bankId > 0 &&
                    int.TryParse(floor, out int level) && level is >= ConstructionWorld.MinFloor and <= ConstructionWorld.MaxFloor,
                _ => false
            };
            Require(valid && _conditionClocks.TryAdd(clock.Id, clock.FirstTick), "Invalid or duplicate alert.");
        }

        void RestoreBuckets(ConditionBucket[] buckets, SortedDictionary<long, ConditionTotals[]> target, long first, long last, int hours)
        {
            Require(buckets.Length == last - first + 1, "Invalid condition history window.");
            foreach (var bucket in buckets)
            {
                Require(bucket != null && bucket.Index == first++ && bucket.Groups != null, "Invalid condition bucket.");
                var seen = new HashSet<(int Floor, string Model)>();
                foreach (var sample in bucket.Groups)
                    Require(sample != null && sample.Floor is >= ConstructionWorld.MinFloor and <= ConstructionWorld.MaxFloor
                        && ContentCatalog.IsSupportedOperatingModel(sample.Model) && seen.Add((sample.Floor, sample.Model))
                        && sample.Count > 0 && sample.Count <= World.SiteWidth * hours
                        && sample.ScoreSum >= 0 && sample.ScoreSum <= sample.Count * 100
                        && sample.Supplied >= 0 && sample.Supplied <= sample.Count, "Invalid condition observation.");
                target.Add(bucket.Index, bucket.Groups.ToArray());
            }
        }
    }
}
