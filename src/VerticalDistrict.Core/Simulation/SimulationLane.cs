using System.Diagnostics;

namespace VerticalDistrict.Core.Simulation;

/// <summary>
/// The scene owns the published game and the clock. A single worker owns a private
/// continuation. An edit takes effect immediately at the last published boundary
/// and invalidates any speculative steps, which remain in the clock's budget.
/// </summary>
public sealed class SimulationLane : IDisposable
{
    public readonly record struct Boundary(long Generation, long Tick, long Sequence);
    private sealed record Batch(Boundary Start, int Count, GameSession State);
    private sealed record Completion(Batch Job, GameSession? View, double Milliseconds, Exception? Failure);

    private readonly FixedStepRunner _clock;
    private readonly AutoResetEvent? _ready;
    private readonly Thread? _worker;
    private Batch? _job;
    private volatile Completion? _completed;
    private volatile bool _stopped;
    private GameSession? _next;
    private long _sequence;
    private double _elapsed;

    public bool Threaded => _worker != null && Failure == null && !_stopped;
    public bool Pending => _job != null;
    public long Generation { get; private set; }
    public Boundary LastCommand { get; private set; }
    public long CompletedBatches { get; private set; }
    public long DiscardedBatches { get; private set; }
    public double LastJobMilliseconds { get; private set; }
    public int WorkerId => _worker?.ManagedThreadId ?? 0;
    public WorkerBudget Budget { get; }
    public string? Failure { get; private set; }

    internal Action? BeforeBatch { get; init; } // deterministic barrier for race tests

    public SimulationLane(FixedStepRunner clock, bool useThreads)
        : this(clock, useThreads ? WorkerBudget.ForProcessors(Environment.ProcessorCount) : default) { }

    public SimulationLane(FixedStepRunner clock, WorkerBudget budget)
    {
        _clock = clock;
        if (budget.Simulation < 1 || OperatingSystem.IsBrowser()) return;
        Budget = budget;
        try
        {
            _ready = new(false);
            _worker = new Thread(Run) { Name = "Vertical District simulation", IsBackground = true };
            _worker.Start();
        }
        catch (Exception ex) when (ex is NotSupportedException or ThreadStateException or OutOfMemoryException or System.Security.SecurityException)
        {
            _worker = null;
            _ready?.Dispose();
            _ready = null;
            Failure = ex.Message;
        }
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
        if (!Threaded)
        {
            long start = Stopwatch.GetTimestamp();
            if (_clock.Advance(delta, committed.Step) > 0)
            {
                CompletedBatches++;
                LastJobMilliseconds = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            }
            return committed;
        }
        _clock.Accrue(delta);
        if (_clock.Speed == 0) return committed;
        _elapsed += delta;
        if (_completed is { } result)
        {
            _completed = null;
            _job = null;
            if (result.Job.Start != new Boundary(Generation, committed.Tick, _sequence))
                DiscardedBatches++;
            else if (result.Failure != null)
            {
                // A failed private computation never publishes a partially advanced world.
                Failure = result.Failure.Message;
                return committed;
            }
            else
            {
                _clock.Commit(result.Job.Count, _elapsed);
                _elapsed = 0;
                CompletedBatches++;
                LastJobMilliseconds = result.Milliseconds;
                result.View!.InheritPresentation(committed);
                committed = result.View;
                _next = result.Job.State;
            }
        }

        // Bound latency even after a hitch. During removal publish every step so
        // access changes and final crossings are observable at their exact tick.
        if (_job == null && _clock.Due > 0)
        {
            int limit = committed.World.SkyStructures.Any(s => s.PendingRemoval) ? 1 : 32;
            var state = _next ?? committed.ForkForSimulation();
            _next = null;
            _job = new(new(Generation, committed.Tick, _sequence), Math.Min(limit, _clock.Due), state);
            _ready!.Set();
        }
        return committed;
    }

    private void Run()
    {
        TowerWorkers.SetBudget(Budget.Simulation);
        if (OperatingSystem.IsWindows())
        {
            try { Thread.CurrentThread.Priority = ThreadPriority.BelowNormal; }
            catch (Exception ex) when (ex is ThreadStateException or System.Security.SecurityException) { }
        }
        while (true)
        {
            _ready!.WaitOne();
            if (_stopped) return;
            var batch = _job!;
            long start = Stopwatch.GetTimestamp();
            try
            {
                BeforeBatch?.Invoke();
                for (int i = 0; i < batch.Count; ++i) batch.State.Step();
                // Make the next view here, never by traversing the tower on the
                // rendering thread each frame. Retain warm caches in the worker.
                var view = batch.State.ForkForSimulation();
                _completed = new(batch, view, Stopwatch.GetElapsedTime(start).TotalMilliseconds, null);
            }
            catch (Exception ex)
            {
                _completed = new(batch, null, Stopwatch.GetElapsedTime(start).TotalMilliseconds, ex);
            }
        }
    }

    public void Dispose()
    {
        if (_stopped) return;
        _stopped = true;
        _ready?.Set();
        _worker?.Join();
        _ready?.Dispose();
        _job = null;
        _completed = null;
        _next = null;
    }
}
