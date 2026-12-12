using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Core.Persistence;

public sealed record DistrictSave(string Path, string? TowerName, string Location, string Clock,
    int Rank, DateTime SavedAt, string? Error)
{
    public string FileName => System.IO.Path.GetFileName(Path);
    public bool Usable => Error == null;
}

public sealed record SaveDiscovery(IReadOnlyList<DistrictSave> Entries, DistrictSave? Continue, string? Warning);

/// <summary>Read-only discovery. Only explicitly committed saves and loads change the preferred slot.</summary>
public sealed class DistrictSaves(string directory, ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
{
    private const string LastPlayed = "last-played.txt";
    private static readonly string[] Slots = ["district.json", "recovered.json",
        "district.autosave-1.json", "district.autosave-2.json", "district.autosave-3.json"];
    private static readonly string[] Names = Slots.Concat(Slots.Select(name => name + ".bak")).ToArray();

    // The marker is advisory and never supplies a path. A failure to update it must not
    // turn a completed game save into a failed save, or prevent recovery from a backup.
    public static bool Remember(string path)
    {
        var name = Path.GetFileName(path);
        if (!Names.Contains(name) || !File.Exists(path)) return false;
        var marker = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, LastPlayed);
        var temporary = marker + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            try
            {
                File.WriteAllText(temporary, name);
                File.Move(temporary, marker, overwrite: true);
                return true;
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    public SaveDiscovery Discover(CancellationToken cancellation = default)
    {
        cancellation.ThrowIfCancellationRequested();
        string? preferred = null, warning = null;
        var marker = new FileInfo(Path.Combine(directory, LastPlayed));
        try
        {
            if (marker.Exists && marker.Length <= 128) preferred = File.ReadAllText(marker.FullName).Trim();
            if (marker.Exists && !Names.Contains(preferred)) warning = "The last-played slot could not be identified.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        { warning = "The last-played slot could not be read."; }

        var entries = new List<DistrictSave>();
        foreach (var name in Names)
        {
            cancellation.ThrowIfCancellationRequested();
            var path = Path.Combine(directory, name);
            DateTime savedAt = default;
            try
            {
                var file = new FileInfo(path);
                if (!file.Exists) continue;
                savedAt = file.LastWriteTime;
                // Discard the candidate. A later selection must read and validate the file again.
                var game = Load(path);
                entries.Add(Describe(path, game, savedAt));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SaveValidationException)
            {
                entries.Add(new(path, null, "", "", 0, savedAt, Explain(ex)));
            }
        }

        var ordered = entries.OrderByDescending(s => s.SavedAt.ToUniversalTime()).ToArray();
        var last = ordered.FirstOrDefault(s => s.FileName == preferred);
        if (preferred != null && warning == null && last?.Usable != true)
            warning = last == null ? "The last-played save is missing." : $"Last-played save unavailable. {last.Error}";
        var resume = last?.Usable == true ? last : ordered.FirstOrDefault(s => s.Usable);
        return new(ordered, resume, warning);
    }

    private DistrictSave Describe(string path, GameSession game, DateTime savedAt) =>
        new(path, game.TowerName, locations.Get(game.LocationId).Name, game.ClockText, game.World.Rank, savedAt, null);

    public GameSession Load(DistrictSave selected)
    {
        var game = Load(selected.Path);
        if (selected != Describe(selected.Path, game, File.GetLastWriteTime(selected.Path)))
            throw new SaveValidationException("This save changed. Choose it again from Load Game.");
        return game;
    }

    public GameSession Load(string path)
    {
        var json = SaveFileStore.Load(path);
        try { return GameSession.Deserialize(catalog, rules, locations, json); }
        catch (SaveValidationException) { throw; }
        catch (KeyNotFoundException) { throw new SaveValidationException("This save refers to unknown game content."); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FormatException
            or IndexOutOfRangeException or NullReferenceException or ArithmeticException)
        {
            // Malformed legacy fields can fail before the migrated snapshot reaches validation.
            throw new SaveValidationException("This save contains invalid game data.");
        }
    }

    public static string Explain(Exception error) => error switch
    {
        FileNotFoundException or DirectoryNotFoundException => "The save file is missing.",
        UnauthorizedAccessException => "Permission denied. Check access to the saves folder.",
        IOException => "The save file could not be read. It may be in use.",
        SaveValidationException e when e.Message.Contains("JSON") => "The save file is damaged or incomplete.",
        SaveValidationException e when e.Message.Length <= 104 => e.Message,
        _ => "This save contains invalid game data."
    };
}
