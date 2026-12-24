using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

/// <summary>One queue per game. Only the owner thread reads the live simulation.
/// A scan or load requested immediately after F5 must see that write finish first.</summary>
internal sealed class SaveSession(SaveLibrary library, Func<(GameSession Game, int Speed)> current, TowerWorkerPool pool)
{
    private readonly Queue<Action> _files = new();
    private bool _draining;
    private Task _tail = Task.CompletedTask;
    private Task<SaveEntry>? _writing;
    private bool _closed;
    private double _elapsed;
    private int _interval;
    private int _copies;
    // The writer publishes a new bounded array only after a successful save. Rendering can
    // read the previous one without taking a lock or waiting for the writer.
    private volatile (TowerPreview Preview, byte[] Png)[] _recent = [];

    internal byte[]? Thumbnail(TowerPreview preview)
    {
        foreach (var item in _recent)
            if (item.Preview.Equals(preview)) return item.Png;
        return null;
    }

    internal string TowerId { get; private set; } = Guid.NewGuid().ToString("N");

    internal void BeginTower(string? id = null)
    {
        TowerId = id ?? Guid.NewGuid().ToString("N");
        _elapsed = 0;
    }

    internal void Configure(int minutes, int copies)
    {
        if (_interval != minutes * 60) _elapsed = 0;
        _interval = minutes * 60;
        _copies = copies;
    }

    // Called only for active play, with real elapsed time, independently of simulation speed.
    internal Task<SaveEntry>? Advance(double seconds)
    {
        if (_interval == 0) return null;
        _elapsed += seconds;
        if (_elapsed < _interval || !_tail.IsCompleted) return null;
        _elapsed %= _interval;
        return Write(SaveKind.Auto);
    }

    private Task<T> Queue<T>(Func<SaveLibrary, T> work)
    {
        ObjectDisposedException.ThrowIf(_closed, this);
        var result = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        _tail = result.Task;
        lock (_files)
        {
            _files.Enqueue(() =>
            {
                try { result.SetResult(work(library)); }
                catch (Exception ex) { result.SetException(ex); }
            });
            if (_draining) return result.Task;
            _draining = true;
        }
        _ = pool.Submit(Drain);
        return result.Task;
    }

    // At most one pool slot per save directory. A follow-up scan cannot race the
    // previous write, and no worker has to block waiting for the writer.
    private void Drain()
    {
        while (true)
        {
            Action next;
            lock (_files)
            {
                if (_files.Count == 0)
                {
                    _draining = false;
                    return;
                }
                next = _files.Dequeue();
            }
            next();
        }
    }

    // Nothing in the queue awaits a Godot callback. The next scene cannot open
    // the same directory until the last accepted operation has finished.
    internal void Shutdown()
    {
        _closed = true;
        try { _tail.GetAwaiter().GetResult(); }
        catch (OperationCanceledException) { }
        catch (Exception ex) { Godot.GD.PushWarning("Save operation failed. " + SaveLibrary.Explain(ex)); }
        _recent = [];
    }

    internal Task<SaveListing> Discover(CancellationToken token = default) => Queue(lib => lib.Discover(token));
    internal Task<LoadedSave> Load(SaveEntry entry, bool previous = false) => Queue(lib => lib.Load(entry, previous));
    internal Task<SaveEntry> Import(string path) => Queue(lib => lib.Import(path));
    internal Task<SaveEntry> Rename(SaveEntry entry, string name) => Queue(lib => lib.Rename(entry, name));
    internal Task<string> Delete(SaveEntry entry) => Queue(lib =>
    {
        lib.Delete(entry);
        return entry.Name;
    });
    internal Task<string> Export(SaveEntry entry, string path) => Queue(lib =>
    {
        lib.Export(entry, path);
        return path;
    });

    internal Task<SaveEntry> Write(SaveKind kind, string name = "", SaveEntry? overwrite = null)
    {
        if (_writing is { IsCompleted: false })
            return Task.FromException<SaveEntry>(new InvalidOperationException("A save is still in progress."));
        var (game, speed) = current();
        var checkpoint = game.CaptureSnapshot();
        var pixels = TowerThumbnail.Capture(TowerPreview.Capture(game));
        var id = TowerId;
        var copies = _copies;
        return _writing = Queue(lib =>
        {
            var png = ThumbnailPng.Encode(pixels);
            var entry = kind switch
            {
                SaveKind.Quick => lib.Quick(checkpoint, id, speed),
                SaveKind.Auto => lib.Auto(checkpoint, id, speed, copies),
                _ when overwrite != null => lib.Overwrite(overwrite, checkpoint, id, speed),
                _ => lib.NewManual(checkpoint, id, speed, name)
            };
            if (entry.Preview is { } preview)
                _recent = [(preview, png), .. _recent.Where(p => !p.Preview.Equals(preview)).Take(11)];
            return entry;
        });
    }
}
