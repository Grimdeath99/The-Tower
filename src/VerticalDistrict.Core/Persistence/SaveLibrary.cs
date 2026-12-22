using System.Text;
using System.Text.Json;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Core.Persistence;

/// <summary>One library per game's UI. Only detached snapshots and reconstructed
/// sessions cross the boundary to its file worker.</summary>
public sealed class SaveLibrary(string directory, string legacyDirectory, ContentCatalog catalog,
    SimulationRules rules, LocationCatalog locations)
{
    private const string Extension = ".vdsave";
    private readonly string _directory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
    private readonly PortableSave _codec = new(catalog, rules, locations);
    // A title screen can be recreated while its previous worker is finishing a request.
    // Serialize discovery, read-modify-write rotations and imports across such instances.
    private static readonly object Gate = new();
    private readonly Dictionary<string, SaveEntry> _validated = new();
    private static readonly string[] LegacyNames = ["district.json", "recovered.json",
        "district.autosave-1.json", "district.autosave-2.json", "district.autosave-3.json"];

    public static bool ValidName(string? name) => PortableSave.ValidName(name?.Trim());

    private static string NewId() => Guid.NewGuid().ToString("N");
    private static string StableId(string key) => PortableSave.Hash(Encoding.UTF8.GetBytes(key))[..32].ToLowerInvariant();
    private string Slot(string id)
    {
        if (!PortableSave.ValidId(id)) throw new SaveValidationException("Invalid save ID.");
        return Path.Combine(_directory, id + Extension);
    }

    public SaveListing Discover(CancellationToken cancellation = default)
    {
        lock (Gate)
        {
            cancellation.ThrowIfCancellationRequested();
            string? warning = null;
            var entries = new List<SaveEntry>();
            try
            {
                Directory.CreateDirectory(_directory);
                foreach (var name in LegacyNames.SelectMany(n => new[] { n, n + ".bak" }))
                {
                    cancellation.ThrowIfCancellationRequested();
                    var path = Path.Combine(legacyDirectory, name);
                    if (!File.Exists(path)) continue;
                    try { Migrate(path, name); }
                    catch (Exception ex) when (Expected(ex))
                    { warning ??= $"Could not import {name}. {Explain(ex)}"; }
                }

                var ids = new HashSet<string>();
                foreach (var path in Directory.EnumerateFiles(_directory, "*" + Extension + "*"))
                {
                    var file = Path.GetFileName(path);
                    if (file.EndsWith(".prev", StringComparison.Ordinal)) file = file[..^5];
                    if (!file.EndsWith(Extension, StringComparison.Ordinal)) continue;
                    var id = file[..^Extension.Length];
                    if (!PortableSave.ValidId(id) || !ids.Add(id)) continue;
                    cancellation.ThrowIfCancellationRequested();
                    entries.Add(Inspect(id));
                }
            }
            catch (Exception ex) when (Expected(ex)) { warning ??= Explain(ex); }
            var ordered = entries.OrderByDescending(e => e.SavedUtc).ThenBy(e => e.Id, StringComparer.Ordinal).ToArray();
            return new(ordered, ordered.FirstOrDefault(e => e.Usable), warning);
        }
    }

    private void Migrate(string path, string name)
    {
        var bytes = SaveFiles.Read(path);
        // A receipt in the new library prevents deleted imports from reappearing.
        // Publish the slot first so an interruption can never suppress an import.
        var id = StableId($"legacy/{name}/{PortableSave.Hash(bytes)}");
        var receipt = Path.Combine(_directory, id + ".imported");
        if (File.Exists(receipt)) return;
        if (!File.Exists(Slot(id)) && !File.Exists(Slot(id) + ".prev"))
        {
            var game = _codec.ReadLegacy(bytes);
            Write(game.CaptureSnapshot(), NewId(), 0, "Legacy · " + name, SaveKind.Manual, id,
                savedUtc: File.GetLastWriteTimeUtc(path));
        }
        SaveFiles.Publish(receipt, Encoding.UTF8.GetBytes(name), null);
    }

    private SaveEntry Inspect(string id)
    {
        var path = Slot(id);
        var hasBackup = File.Exists(path + ".prev");
        string? revision = null, previousRevision = null;
        if (hasBackup)
        {
            try { previousRevision = SaveFiles.Revision(path + ".prev"); }
            catch (Exception ex) when (Expected(ex)) { /* Recovery reports the precise read error. */ }
        }
        try
        {
            // Hash the actual bytes, so same-length damage with an unchanged timestamp
            // is detected without replaying every validated tower on each search.
            if (!_validated.TryGetValue(id, out var entry) || entry.Revision != SaveFiles.Revision(path))
                _validated[id] = entry = _codec.Decode(SaveFiles.Read(path, out revision), id).Entry;
            return entry with { HasBackup = hasBackup, BackupRevision = previousRevision };
        }
        catch (Exception ex) when (Expected(ex))
        {
            SaveEntry? description = null;
            if (previousRevision != null)
            {
                try { description = _codec.Decode(SaveFiles.Read(path + ".prev", out previousRevision), id).Entry; }
                catch (Exception error) when (Expected(error)) { /* Neither generation can supply a name. */ }
            }
            description ??= new(id, "Unavailable save", SaveKind.Manual, "", "", "", "", default, hasBackup);
            return description with
            {
                Error = Explain(ex), Revision = revision, HasPrimary = ex is not FileNotFoundException,
                HasBackup = hasBackup, BackupRevision = previousRevision
            };
        }
    }

    private (SaveEntry Entry, LoadedSave Session, byte[] Bytes) ReadSelection(SaveEntry entry, bool previous = false)
    {
        if (previous && !entry.HasBackup) throw new SaveValidationException("No previous generation is available.");
        if (!previous && !entry.Usable) throw new SaveValidationException(entry.Error!);
        var bytes = SaveFiles.Read(Slot(entry.Id) + (previous ? ".prev" : ""));
        var decoded = _codec.Decode(bytes, entry.Id);
        if (decoded.Entry.Revision != (previous ? entry.BackupRevision : entry.Revision))
            throw new SaveValidationException("This save changed. Select it again from Load game.");
        return (decoded.Entry, decoded.Session with { Recovered = previous }, bytes);
    }

    public LoadedSave Load(SaveEntry entry, bool previous = false)
    {
        lock (Gate) return ReadSelection(entry, previous).Session;
    }

    public SaveEntry NewManual(SessionSnapshot snapshot, string towerId, int speed, string name)
    {
        lock (Gate) return Write(snapshot, towerId, speed, name.Trim(), SaveKind.Manual, NewId());
    }

    public SaveEntry Rename(SaveEntry entry, string name)
    {
        lock (Gate)
        {
            var current = ReadSelection(entry);
            var path = Slot(entry.Id);
            name = name.Trim();
            var bytes = PortableSave.Rename(current.Bytes, name);
            SaveFiles.RequireBackup(path, entry);
            SaveFiles.Publish(path, bytes, current.Entry.Revision, rotateBackup: false);
            var renamed = current.Entry with { Name = name, Revision = PortableSave.Hash(bytes) };
            _validated[entry.Id] = renamed;
            return renamed with { HasBackup = entry.HasBackup, BackupRevision = entry.BackupRevision };
        }
    }

    public void Delete(SaveEntry entry)
    {
        lock (Gate)
        {
            SaveFiles.Delete(Slot(entry.Id), entry);
            _validated.Remove(entry.Id);
        }
    }

    public SaveEntry Overwrite(SaveEntry entry, SessionSnapshot snapshot, string towerId, int speed)
    {
        lock (Gate)
        {
            var current = ReadSelection(entry).Entry;
            if (current.Kind != SaveKind.Manual)
                throw new SaveValidationException("Only a manual save can be overwritten.");
            SaveFiles.RequireBackup(Slot(entry.Id), entry);
            return Write(snapshot, towerId, speed, current.Name, SaveKind.Manual, current.Id, current.Revision);
        }
    }

    public SaveEntry Quick(SessionSnapshot snapshot, string towerId, int speed) =>
        Rotate(snapshot, towerId, speed, SaveKind.Quick, 1);

    public SaveEntry Auto(SessionSnapshot snapshot, string towerId, int speed, int copies = 3) =>
        Rotate(snapshot, towerId, speed, SaveKind.Auto, copies);

    private SaveEntry Rotate(SessionSnapshot snapshot, string towerId, int speed, SaveKind kind, int copies)
    {
        if (copies is < 1 or > 100) throw new ArgumentOutOfRangeException(nameof(copies));
        lock (Gate)
        {
            // Derive the ring from persisted generations. Loading an earlier checkpoint
            // cannot rewind a counter and accidentally overwrite the newest autosave.
            SaveEntry? oldest = null;
            for (var index = 1; index <= copies; index++)
            {
                var id = StableId($"{kind}/{towerId}/{index}");
                var name = kind == SaveKind.Quick ? "Quick save" : $"Autosave {index}";
                var path = Slot(id);
                if (!File.Exists(path) && !File.Exists(path + ".prev"))
                    return Write(snapshot, towerId, speed, name, kind, id);
                var candidate = Inspect(id);
                if (candidate.Kind != kind || candidate.TowerId != towerId) continue;
                // A missing primary can be recreated beside a validated orphaned backup.
                // Publish without replacement, leaving the recovery source untouched.
                if (!candidate.Usable)
                {
                    if (candidate.HasBackup && !File.Exists(path))
                        return Write(snapshot, towerId, speed, candidate.Name, kind, id) with
                            { HasBackup = true, BackupRevision = candidate.BackupRevision };
                    continue;
                }
                if (oldest == null || candidate.SavedUtc < oldest.SavedUtc) oldest = candidate;
            }
            if (oldest == null)
                throw new SaveValidationException("No usable automatic slot. Check Load game for damage or create a new manual save.");
            return Write(snapshot, towerId, speed, oldest.Name, kind, oldest.Id, oldest.Revision);
        }
    }

    private SaveEntry Write(SessionSnapshot snapshot, string towerId, int speed, string name, SaveKind kind,
        string id, string? revision = null, DateTime? savedUtc = null)
    {
        var (entry, bytes) = _codec.Encode(snapshot, id, name, kind, towerId, speed, savedUtc ?? DateTime.UtcNow);
        Directory.CreateDirectory(_directory);
        SaveFiles.Publish(Slot(id), bytes, revision);
        _validated[id] = entry;
        return entry with { HasBackup = revision != null, BackupRevision = revision };
    }

    public SaveEntry Import(string path)
    {
        lock (Gate)
        {
            CheckExtension(path);
            var imported = _codec.Decode(SaveFiles.Read(path)).Session;
            // Imported copies are independent towers, even when re-importing our own export.
            return Write(imported.Game.CaptureSnapshot(), NewId(), imported.Speed, imported.Name, SaveKind.Manual, NewId());
        }
    }

    public void Export(SaveEntry entry, string path)
    {
        lock (Gate)
        {
            var target = Path.GetFullPath(path);
            CheckExtension(target);
            if (string.Equals(Path.GetDirectoryName(target), _directory, StringComparison.OrdinalIgnoreCase))
                throw new SaveValidationException("Choose a destination outside the live save folder.");
            if (File.Exists(target) || Directory.Exists(target))
                throw new SaveValidationException("That file already exists. Choose a different path.");
            SaveFiles.Publish(target, ReadSelection(entry).Bytes, null);
        }
    }

    private static void CheckExtension(string path)
    {
        if (!string.Equals(Path.GetExtension(path), Extension, StringComparison.OrdinalIgnoreCase))
            throw new SaveValidationException("Choose a portable .vdsave file.");
    }

    private static bool Expected(Exception ex) => ex is IOException or UnauthorizedAccessException or ArgumentException
        or JsonException or KeyNotFoundException or InvalidOperationException or FormatException or ArithmeticException
        or NullReferenceException or IndexOutOfRangeException or NotSupportedException;

    public static string Explain(Exception error) => error.GetBaseException() switch
    {
        FileNotFoundException => "The save file is missing.",
        DirectoryNotFoundException => "The save folder is unavailable. Check the drive and path.",
        UnauthorizedAccessException => "Permission denied. Check access to the save folder and file.",
        OutOfMemoryException => "Not enough memory to process this save. Close other apps and try again.",
        IOException => "File operation failed. Check free disk space, folder access and whether the file is in use.",
        KeyNotFoundException => "The save refers to missing game content.",
        SaveValidationException e when !e.Message.Contains("JSON") && e.Message.Length <= 180 => e.Message,
        _ => "The save is damaged, incomplete or contains invalid game data."
    };
}
