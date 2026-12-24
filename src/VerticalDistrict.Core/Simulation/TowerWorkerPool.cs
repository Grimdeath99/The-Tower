namespace VerticalDistrict.Core.Simulation;

public readonly record struct WorkerMetrics(int Applied, int Target, int Running, int Queued, int Capacity);

/// <summary>One FIFO shared by the world, reports and file operations. A resize takes
/// effect between groups of jobs. The running coordinator counts against that width
/// until every one of its children has completed.</summary>
public sealed class TowerWorkerPool : IDisposable
{
    private abstract class Job(bool coordinator)
    {
        public bool Coordinator { get; } = coordinator;
        public abstract void Run();
        public abstract void Publish();
    }

    private sealed class Job<T>(Func<T> work, bool coordinator = false) : Job(coordinator)
    {
        private readonly TaskCompletionSource<T> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private T? _result;
        private Exception? _error;
        public Task<T> Task => _completion.Task;

        public override void Run()
        {
            try { _result = work(); }
            catch (Exception ex) { _error = ex; }
        }

        public override void Publish()
        {
            if (_error == null) _completion.SetResult(_result!);
            else _completion.SetException(_error);
        }
    }

    private readonly object _gate = new();
    private readonly Queue<Job> _queue = new();
    private readonly List<Thread> _threads = new(12);
    private int _capacity, _applied, _target, _running;
    private bool _coordinator;
    private bool _closing;

    public TowerWorkerPool(int width, int capacity = 12)
    {
        _capacity = OperatingSystem.IsBrowser() ? 0 : Math.Clamp(capacity, 0, 12);
        RequestWidth(width);
    }

    public int Applied { get { lock (_gate) return _applied; } }
    public int Target { get { lock (_gate) return _target; } }
    public int Capacity { get { lock (_gate) return _capacity; } }
    public WorkerMetrics Metrics
    {
        get { lock (_gate) return new(_applied, _target, _running, _queue.Count, _capacity); }
    }

    public void RequestWidth(int width)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_closing, this);
            _target = Math.Clamp(width, 0, _capacity);
            if (_running == 0 && _queue.Count == 0) ApplyWidth();
        }
    }

    private void ApplyWidth()
    {
        while (_threads.Count < _target)
        {
            try
            {
                var thread = new Thread(Consume)
                {
                    Name = $"Vertical District worker {_threads.Count + 1}",
                    IsBackground = true
                };
                thread.Start();
                _threads.Add(thread);
            }
            catch (Exception ex) when (ex is NotSupportedException or ThreadStateException
                or OutOfMemoryException or System.Security.SecurityException)
            {
                _capacity = _target = _threads.Count;
            }
        }
        _applied = _target;
    }

    public Task Submit(Action work) => Submit(() => { work(); return true; });

    /// <summary>Submit independent leaf work from the owner. Width zero runs it inline.</summary>
    public Task<T> Submit<T>(Func<T> work)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_closing, this);
            if (_applied > 0) return Enqueue(new Job<T>(work));
        }
        try { return Task.FromResult(work()); }
        catch (Exception ex) { return Task.FromException<T>(ex); }
    }

    // Stop supplying batches while draining for a resize. The owner retains all owed time.
    internal Task? TryCoordinate(Action work) => TryCoordinate(() => { work(); return true; });

    internal Task<T>? TryCoordinate<T>(Func<T> work)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_closing, this);
            if (_coordinator || _applied == 0 || _applied != _target) return null;
            _coordinator = true;
            return Enqueue(new Job<T>(() => TowerWorkers.Coordinate(this, work), coordinator: true));
        }
    }

    // Even shutdown must let a previously accepted batch finish all its partitions.
    internal Task Child(Action work)
    {
        lock (_gate)
        {
            if (!_coordinator || _applied < 2) throw new InvalidOperationException("No parallel batch.");
            return Enqueue(new Job<bool>(() => { work(); return true; }));
        }
    }

    private Task<T> Enqueue<T>(Job<T> job)
    {
        _queue.Enqueue(job);
        Monitor.Pulse(_gate);
        return job.Task;
    }

    private void Consume()
    {
        try { Thread.CurrentThread.Priority = ThreadPriority.BelowNormal; }
        catch (Exception ex) when (ex is ThreadStateException or NotSupportedException or System.Security.SecurityException) { }
        while (true)
        {
            Job job;
            lock (_gate)
            {
                while (_queue.Count == 0 || _running >= _applied)
                {
                    if (_closing && _running == 0) return;
                    Monitor.Wait(_gate);
                }
                job = _queue.Dequeue();
                _running++;
            }
            job.Run();
            lock (_gate)
            {
                _running--;
                if (job.Coordinator) _coordinator = false;
                if (_running == 0 && _queue.Count == 0)
                {
                    if (!_closing && _applied != _target) ApplyWidth();
                    if (_closing) Monitor.PulseAll(_gate);
                }
                job.Publish();
            }
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_closing) return;
            _closing = true;
            Monitor.PulseAll(_gate);
        }
        foreach (var thread in _threads) thread.Join();
    }
}
