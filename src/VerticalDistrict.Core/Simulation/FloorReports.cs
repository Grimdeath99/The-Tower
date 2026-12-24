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
    private Task<FloorReport>? _job;
    private long _generation;
    private bool _closed;
    public bool Pending => _job != null;

    public bool Submit(ImmutableArray<FloorSample> samples, long tick, long generation, TowerWorkerPool pool)
    {
        if (_closed || Pending) return false;
        _generation = generation;
        // A report is an independent leaf. It must never hold a worker waiting for partitions.
        _job = pool.Submit(() => Aggregate(samples, tick, generation));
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

    private static FloorReport Aggregate(ImmutableArray<FloorSample> samples, long tick, long generation)
    {
        var levels = new Dictionary<int, RoomCounters>(samples.Length);
        RoomCounters totals = default;
        foreach (var sample in samples)
        {
            RoomCounters subtotal = default;
            foreach (var room in sample.Rooms)
            {
                room.Validate();
                subtotal += room;
            }
            levels[sample.Level] = levels.GetValueOrDefault(sample.Level) + subtotal;
            totals += subtotal;
        }
        return new(tick, generation, levels.OrderByDescending(pair => pair.Key)
            .Select(pair => new FloorSummary(pair.Key, pair.Value)).ToImmutableArray(), totals);
    }
}
