using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

/// <summary>One queue per game. Only the owner thread reads the live simulation.
/// A scan or load requested immediately after F5 must see that write finish first.</summary>
internal sealed class SaveSession(SaveLibrary library, Func<(GameSession Game, int Speed)> current)
{
    private Task _tail = Task.CompletedTask;
    private double _elapsed;
    private int _interval;
    private int _copies;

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
        var task = _tail.ContinueWith(_ => work(library), CancellationToken.None,
            TaskContinuationOptions.None, TaskScheduler.Default);
        _tail = task;
        return task;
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
        var (game, speed) = current();
        var checkpoint = game.CaptureSnapshot();
        var id = TowerId;
        var copies = _copies;
        return Queue(lib => kind switch
        {
            SaveKind.Quick => lib.Quick(checkpoint, id, speed),
            SaveKind.Auto => lib.Auto(checkpoint, id, speed, copies),
            _ when overwrite != null => lib.Overwrite(overwrite, checkpoint, id, speed),
            _ => lib.NewManual(checkpoint, id, speed, name)
        });
    }
}
