using System.Diagnostics;

namespace VerticalDistrict.Core.Simulation;

/// <summary>
/// The scene owns the published game and the clock. One coordinator at a time
/// owns a private continuation. An edit takes effect at the published boundary
/// and invalidates speculative steps, which remain in the clock's budget.
/// </summary>
public sealed class SimulationLane : IDisposable
{
    public readonly record struct Boundary(long Generation, long Tick, long Sequence);
    private sealed record Batch(Boundary Start, int Count, int Speed, GameSession State, long Submitted);
    private sealed record Completion(GameSession View, double Milliseconds, double Elapsed);

    private readonly FixedStepRunner _clock;
    private Batch? _batch;
    private Task<Completion>? _job;
    private bool _stopped;
    private volatile int _workerId;
    private GameSession? _next;
    private long _sequence;
    private double _elapsed, _submissionMs;

    public TowerWorkerPool Pool { get; }
    public bool Threaded => Pool.Applied > 0 && Failure == null && !_stopped;
    // Include debt deferred by a resize. A transition that drains this lane by
    // calling Advance(..., 0) must finish that debt even after width reaches zero.
    public bool Pending => _job != null || (Failure == null && !_stopped && _clock.Due > 0);
    public int PendingSteps => _batch?.Count ?? 0;
    public long Generation { get; private set; }
    public Boundary LastCommand { get; private set; }
    public long CompletedBatches { get; private set; }
    public long DiscardedBatches { get; private set; }
    public int LastBatchSteps { get; private set; }
    public int LastBatchSpeed { get; private set; }
    public double LastJobMilliseconds { get; private set; }
    public double LastSubmissionMilliseconds { get; private set; }
    public double LastElapsedMilliseconds { get; private set; }
    public int WorkerId => _workerId;
    public string? Failure { get; private set; }

    internal Action? BeforeBatch { get; init; } // deterministic barrier for race tests

    public SimulationLane(FixedStepRunner clock, TowerWorkerPool pool)
    {
        _clock = clock;
        Pool = pool;
    }

    /// <summary>Only after a successful load or new game. An old calculation can finish safely.</summary>
    public void ReplaceWorld()
    {
        ObjectDisposedException.ThrowIf(_stopped, this);
        Generation++;
        _next = null;
        _elapsed = 0;
        _clock.Reset();
    }

    /// <summary>Call once for each edit on the owning thread, before the next Advance.</summary>
    public GameSession Command(GameSession committed)
    {
        ObjectDisposedException.ThrowIf(_stopped, this);
        LastCommand = new(Generation, committed.Tick, ++_sequence);
        _next = null;
        return committed;
    }

    public GameSession Advance(GameSession committed, double delta)
    {
        ObjectDisposedException.ThrowIf(_stopped, this);
        _clock.Accrue(delta);
        if (_clock.Speed == 0) return committed;
        _elapsed += delta;

        // A resize can reach zero before the owner sees the completed worker result.
        // Settle it exactly once before using the serial path or issuing another batch.
        if (_job is { } job)
        {
            if (!job.IsCompleted) return committed;
            var batch = _batch!;
            _batch = null;
            _job = null;
            if (batch.Start != new Boundary(Generation, committed.Tick, _sequence))
            {
                _ = job.Exception;
                DiscardedBatches++;
            }
            else if (!job.IsCompletedSuccessfully)
            {
                Failure = job.Exception?.GetBaseException().Message ?? "Simulation cancelled.";
                return committed;
            }
            else
            {
                var result = job.Result;
                committed = result.View;
                _next = batch.State;
                RecordBatch(batch.Count, batch.Speed, result.Milliseconds, _submissionMs, result.Elapsed);
                if (!Threaded)
                {
                    _next = null;
                    return committed;
                }
            }
        }

        int due = _clock.Due;
        if (due == 0) return committed;
        long start = Stopwatch.GetTimestamp();
        if (!Threaded)
        {
            _next = null;
            _workerId = 0;
            for (int i = 0; i < due; ++i) committed.Step();
            _ = committed.RoomActivity();
            double elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            RecordBatch(due, _clock.Speed, elapsed, 0, elapsed);
            return committed;
        }

        // Bound latency even after a hitch. During removal publish every step so
        // access changes and final crossings are observable at their exact tick.
        if (Pool.Target != Pool.Applied) return committed;
        int limit = committed.World.SkyStructures.Any(s => s.PendingRemoval) ? 1 : 32;
        var state = _next ?? committed.ForkForSimulation();
        var request = new Batch(new(Generation, committed.Tick, _sequence), Math.Min(limit, due), _clock.Speed, state, start);
        _job = Pool.TryCoordinate(() => Run(request));
        if (_job != null)
        {
            _next = null;
            _batch = request;
            _submissionMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        }
        return committed;
    }

    private Completion Run(Batch batch)
    {
        _workerId = Environment.CurrentManagedThreadId;
        long start = Stopwatch.GetTimestamp();
        BeforeBatch?.Invoke();
        for (int i = 0; i < batch.Count; ++i) batch.State.Step();
        // Keep caches on the private continuation. The scene receives a detached view.
        var view = batch.State.ForkForSimulation();
        // Freeze arrivals after settlement. No scene objects cross the worker
        // boundary and the next continuation reuses the traced floor layout.
        _ = view.RoomActivity();
        batch.State.InheritPresentation(view);
        long end = Stopwatch.GetTimestamp();
        return new(view, Stopwatch.GetElapsedTime(start, end).TotalMilliseconds,
            Stopwatch.GetElapsedTime(batch.Submitted, end).TotalMilliseconds);
    }

    private void RecordBatch(int steps, int speed, double jobMs, double submissionMs, double elapsedMs)
    {
        _clock.Commit(steps, _elapsed);
        _elapsed = 0;
        CompletedBatches++;
        LastBatchSteps = steps;
        LastBatchSpeed = speed;
        LastJobMilliseconds = jobMs;
        LastSubmissionMilliseconds = submissionMs;
        LastElapsedMilliseconds = elapsedMs;
    }

    public void Dispose()
    {
        if (_stopped) return;
        _stopped = true;
        try { _job?.GetAwaiter().GetResult(); }
        catch (Exception ex) { Failure = ex.Message; }
        _job = null;
        _batch = null;
        _next = null;
    }
}
