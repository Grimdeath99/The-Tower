using System.Collections.Immutable;

namespace VerticalDistrict.Core.Simulation;

/// <summary>Room observations and their additive totals. Derive ratios only after reducing the counters.</summary>
public readonly record struct RoomCounters(long Present, long Capacity, long Waiting, long Watts,
    long SatisfactionSum, long Ratings, long RevenueCents)
{
    public double? OccupancyPercent => Capacity == 0 ? null : Present * 100d / Capacity;
    public double? SatisfactionPercent => Ratings == 0 ? null : (double)SatisfactionSum / Ratings;

    internal void Validate()
    {
        if (Present < 0 || Capacity < 0 || Waiting < 0 || Watts < 0 || SatisfactionSum < 0 ||
            Ratings < 0 || RevenueCents < 0 || SatisfactionSum > 100m * Ratings)
            throw new InvalidDataException("Invalid room counters in floor report.");
    }

    public static RoomCounters operator +(RoomCounters x, RoomCounters y)
    {
        checked
        {
            return new(x.Present + y.Present, x.Capacity + y.Capacity, x.Waiting + y.Waiting, x.Watts + y.Watts,
                x.SatisfactionSum + y.SatisfactionSum, x.Ratings + y.Ratings, x.RevenueCents + y.RevenueCents);
        }
    }
}

public readonly record struct FloorSample(int Level, ImmutableArray<RoomCounters> Rooms);
public readonly record struct FloorSummary(int Level, RoomCounters Totals);
public sealed record FloorReport(long Tick, long Generation, ImmutableArray<FloorSummary> Floors, RoomCounters Totals);

/// <summary>One producer and consumer on the owner thread. Workers receive only detached values.</summary>
public sealed class FloorReports : IDisposable
{
    public const int ParallelThreshold = 2048;
    private Task<FloorReport>? _job;
    private long _generation;
    private bool _closed;
    public bool Pending => _job != null;

    public bool Submit(ImmutableArray<FloorSample> samples, long tick, long generation, int workers)
    {
        if (_closed || Pending) return false;
        if (workers is < 0 or > 4) throw new ArgumentOutOfRangeException(nameof(workers));
        _generation = generation;
        if (workers > 0 && !OperatingSystem.IsBrowser())
        {
            try
            {
                _job = Task.Run(() => Aggregate(samples, tick, generation, workers));
                return true;
            }
            catch (Exception ex) when (ex is TaskSchedulerException or PlatformNotSupportedException)
            {
                // A host without a working pool can still provide the same report synchronously.
            }
        }
        try { _job = Task.FromResult(Aggregate(samples, tick, generation, 0)); }
        catch (Exception ex) { _job = Task.FromException<FloorReport>(ex); }
        return true;
    }

    public FloorReport? Take(long generation)
    {
        if (_job is not { IsCompleted: true } job) return null;
        _job = null;
        if (generation == _generation) return job.GetAwaiter().GetResult();
        _ = job.Exception; // Observe any failure belonging to the discarded tower.
        return null;
    }

    public void Dispose()
    {
        _closed = true;
        var job = _job;
        _job = null;
        job?.GetAwaiter().GetResult();
    }

    private static FloorReport Aggregate(ImmutableArray<FloorSample> samples, long tick, long generation, int workers)
    {
        var slots = new RoomCounters[samples.Length];
        void Reduce(int first, int end)
        {
            for (int i = first; i < end; i++)
            {
                RoomCounters subtotal = default;
                foreach (var room in samples[i].Rooms)
                {
                    room.Validate();
                    subtotal += room;
                }
                slots[i] = subtotal;
            }
        }

        // Each pool participant owns a contiguous range. Small reports need only the submitting worker.
        int ranges = Math.Min(workers, samples.Length);
        if (ranges < 2 || samples.Sum(f => f.Rooms.Length) < ParallelThreshold) Reduce(0, samples.Length);
        else
            Parallel.For(0, ranges, new ParallelOptions { MaxDegreeOfParallelism = ranges }, i =>
                Reduce(i * samples.Length / ranges, (i + 1) * samples.Length / ranges));

        // Merge in input order even if wings on the same level ran on different workers.
        var levels = new Dictionary<int, RoomCounters>(samples.Length);
        RoomCounters totals = default;
        for (int i = 0; i < samples.Length; i++)
        {
            int level = samples[i].Level;
            levels[level] = levels.GetValueOrDefault(level) + slots[i];
            totals += slots[i];
        }
        return new(tick, generation, levels.OrderByDescending(pair => pair.Key)
            .Select(pair => new FloorSummary(pair.Key, pair.Value)).ToImmutableArray(), totals);
    }
}
