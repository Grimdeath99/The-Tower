using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Persistence.Tests;

internal sealed class SaveLibraryCases(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
{
    public (string Name, Action Test)[] Cases() =>
    [
        ("Named portable saves survive a restart and identical Unicode display names", () => Run(History)),
        ("Quick saves and rotating autosaves are isolated by tower across restarts", () => Run(Rotation)),
        ("Replacement validates both sides and rejects stale selections and interrupted writes", () => Run(Replacement)),
        ("Rename preserves world, preview, timestamp, backup and rotating file identity", () => Run(Rename)),
        ("Delete verifies both generations including corrupt and orphaned files", () => Run(Delete)),
        ("Damaged and missing primaries expose read-only recovery, never implicit fallback", () => Run(Recovery)),
        ("Export never replaces a path and import forks into a new manual save", () => Run(Exchange)),
        ("Portable saves larger than 64 MiB round-trip with the complete ledger", () => Run(LargeSave)),
        ("Import rejects corruption, missing content, unsupported versions and invalid worlds", () => Run(InvalidImport)),
        ("Historical JSON migrates once without touching original generations", () => Run(Migration)),
        ("Unavailable save storage reports failure without modifying unrelated files", () => Run(Unavailable))
    ];

    private static void Check(bool success, string message)
    {
        if (!success) throw new InvalidOperationException(message);
    }

    private static void Reject(Action operation, string? detail = null)
    {
        try { operation(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SaveValidationException or JsonException)
        {
            string error = SaveLibrary.Explain(ex);
            Check(error.Length > 0 && (detail == null || error.Contains(detail, StringComparison.OrdinalIgnoreCase)), error);
            return;
        }
        throw new InvalidOperationException("Accepted invalid save operation.");
    }

    private SaveLibrary Open(string root) => new(Path.Combine(root, "vd_saves"), root, catalog, rules, locations);
    private static string PathFor(string root, SaveEntry save) => Path.Combine(root, "vd_saves", save.Id + ".vdsave");
    private static string Id() => Guid.NewGuid().ToString("N");
    private void Run(Action<string, SaveLibrary, GameSession, string> test)
    {
        var root = Directory.CreateTempSubdirectory("vd-library-");
        try
        {
            var game = new GameSession(catalog, rules, locations);
            game.SetTowerName("東京");
            test(root.FullName, Open(root.FullName), game, Id());
        }
        finally { root.Delete(recursive: true); }
    }

    private void History(string root, SaveLibrary library, GameSession game, string tower)
    {
        const string name = "../明日🌃/Renée";
        Check(library.Discover().Continue == null, "Continue with no saves.");
        var opening = game.Serialize();
        var first = library.NewManual(game.CaptureSnapshot(), tower, 2, name);
        game.Advance(300);
        var second = library.NewManual(game.CaptureSnapshot(), tower, 4, name);
        Check(first.Id != second.Id && first.Name == name && second.Name == name && first.Tower == "東京" &&
            first.TowerId == tower && second.TowerId == tower && first.Location == "Tokyo" &&
            first.SavedUtc.Kind == DateTimeKind.Utc && File.Exists(PathFor(root, first)), "Metadata or slot collision.");
        var restarted = Open(root);
        var listing = restarted.Discover();
        Check(listing.Entries.Count == 2 && listing.Continue?.Id == second.Id && listing.Warning == null, "Newest save missing.");
        Check(restarted.Load(listing.Entries[0]) is { Speed: 4 } late && late.Game.Serialize() == game.Serialize() &&
            restarted.Load(listing.Entries[1]) is { Speed: 2 } early && early.Game.Serialize() == opening,
            "The two generations did not restore independently.");
        Check(SaveLibrary.ValidName(string.Concat(Enumerable.Repeat("🌃", 64))) &&
            SaveLibrary.ValidName(string.Concat(Enumerable.Repeat("e\u0301", 64))), "Unicode character counting.");
        foreach (var invalid in new[] { " ", "\u200B", "x\ny", new string('a', 65) })
            Reject(() => library.NewManual(game.CaptureSnapshot(), tower, 1, invalid), "name");
        Check(library.Discover().Entries.Count == 2, "Invalid names created files.");
    }

    private void Rotation(string root, SaveLibrary library, GameSession game, string tower)
    {
        var other = new GameSession(catalog, rules, locations, "osaka");
        var otherId = Id();
        var manual = library.NewManual(game.CaptureSnapshot(), tower, 1, "Manual");
        var osaka = library.Auto(other.CaptureSnapshot(), otherId, 0);
        var original = File.ReadAllBytes(PathFor(root, osaka));
        var quick = library.Quick(game.CaptureSnapshot(), tower, 2);
        var otherQuick = library.Quick(other.CaptureSnapshot(), otherId, 4);
        game.Advance(1);
        var next = Open(root).Quick(game.CaptureSnapshot(), tower, 1);
        Check(next.Id == quick.Id && next.HasBackup && otherQuick.Id != next.Id &&
            library.Load(next, true).Game.Tick == 0, "Quick save generation.");
        File.Delete(PathFor(root, next));
        var recreated = library.Quick(game.CaptureSnapshot(), tower, 2);
        Check(recreated.Id == next.Id && recreated.HasBackup && library.Load(recreated, true).Game.Tick == 0,
            "Recreating a missing primary lost its prior quick save.");
        for (int tick = 2; tick <= 7; tick++)
        {
            game.Step();
            var save = Open(root).Auto(game.CaptureSnapshot(), tower, 1);
            Check(save.HasBackup == (tick > 4), "Resumed ring.");
            Reject(() => library.Overwrite(save, game.CaptureSnapshot(), tower, 1), "manual");
        }
        var autos = library.Discover().Entries.Where(e => e.Kind == SaveKind.Auto && e.TowerId == tower).ToArray();
        Check(autos.Select(e => library.Load(e).Game.Tick).SequenceEqual(new long[] { 7, 6, 5 }) &&
            original.SequenceEqual(File.ReadAllBytes(PathFor(root, osaka))) && library.Load(manual).Game.Tick == 0,
            "Wrong slot overwritten.");
        var single = library.Auto(game.CaptureSnapshot(), tower, 1, 1);
        Check(single.Id == library.Auto(game.CaptureSnapshot(), tower, 1, 1).Id, "Single-copy rotation.");
    }

    private void Replacement(string root, SaveLibrary library, GameSession game, string tower)
    {
        var first = library.NewManual(game.CaptureSnapshot(), tower, 0, "Morning");
        game.Advance(5);
        var second = library.Overwrite(first, game.CaptureSnapshot(), tower, 1);
        Reject(() => library.Overwrite(first, game.CaptureSnapshot(), tower, 1), "changed");
        Reject(() => library.Load(first), "changed");
        var path = PathFor(root, second);
        var original = File.ReadAllBytes(path);
        var previous = File.ReadAllBytes(path + ".prev");
        Reject(() => library.Overwrite(second, game.CaptureSnapshot() with { Tick = -1 }, tower, 1));
        using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
            Reject(() => library.Overwrite(second, game.CaptureSnapshot(), tower, 1));
        if (OperatingSystem.IsWindows())
        {
            // Reads and staging succeed, but a reader denying FileShare.Delete blocks
            // the actual replacement. Neither generation can be discarded on failure.
            using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                Reject(() => library.Overwrite(second, game.CaptureSnapshot(), tower, 1));
            Check(!Directory.EnumerateFiles(Path.GetDirectoryName(path)!, "*.tmp").Any(), "Leaked staging file.");
        }
        File.WriteAllText(path + ".tmp", "interrupted");
        Check(Open(root).Discover().Entries.Count == 1 && original.SequenceEqual(File.ReadAllBytes(path)) &&
            previous.SequenceEqual(File.ReadAllBytes(path + ".prev")), "Failed replacement modified a generation.");
        game.Step();
        library.Overwrite(second, game.CaptureSnapshot(), tower, 1);
        Reject(() => library.Load(second, true), "changed");
        Check(original.SequenceEqual(File.ReadAllBytes(path + ".prev")), "Wrong generation backed up.");
    }

    private void Rename(string root, SaveLibrary library, GameSession game, string tower)
    {
        var old = library.NewManual(game.CaptureSnapshot(), tower, 1, "Morning");
        Check(game.BuildLobby(0, 0, 8, 1).Success, "Missing lobby.");
        var selected = library.Overwrite(old, game.CaptureSnapshot(), tower, 4);
        var path = PathFor(root, selected);
        var priorBackup = File.ReadAllBytes(path + ".prev");
        var newest = library.NewManual(game.CaptureSnapshot(), tower, 1, "Newest");
        Reject(() => library.Rename(selected, " "), "name");
        var renamed = library.Rename(selected, "Night / 東京");
        Check(renamed.Name == "Night / 東京" && renamed.Id == selected.Id && renamed.SavedUtc == selected.SavedUtc &&
            renamed.Preview?.Equals(selected.Preview) == true && renamed.Preview.Parts.Any(p => p.Type == TowerPreview.Kind.Lobby)
            && renamed.HasBackup && priorBackup.SequenceEqual(File.ReadAllBytes(path + ".prev")), "Rename lost metadata.");
        var restarted = Open(root);
        var listing = restarted.Discover();
        Check(listing.Continue == newest && listing.Entries.Contains(renamed) &&
            restarted.Load(renamed) is { Speed: 4 } loaded && loaded.Game.Serialize() == game.Serialize() &&
            restarted.Load(renamed, true).Name == old.Name, "Rename changed the session, backup or Continue.");
        Reject(() => library.Rename(selected, "Stale"), "changed");
        Reject(() => library.Delete(selected), "changed");
        foreach (bool quick in new[] { false, true })
        {
            SaveEntry Save() => quick ? library.Quick(game.CaptureSnapshot(), tower, 1)
                : library.Auto(game.CaptureSnapshot(), tower, 1, 1);
            var automatic = library.Rename(Save(), "Custom automatic");
            Check(!automatic.HasBackup && Save().Name == automatic.Name, "Automatic name lost after rotation.");
        }
    }

    private void Delete(string root, SaveLibrary library, GameSession game, string tower)
    {
        var selected = library.NewManual(game.CaptureSnapshot(), tower, 1, "Keep");
        var quick = library.Quick(game.CaptureSnapshot(), tower, 1);
        var auto = library.Auto(game.CaptureSnapshot(), tower, 1);
        library.Delete(quick);
        library.Delete(auto);
        Check(library.Discover().Entries.Single() == selected, "Wrong automatic file deleted.");

        var current = library.Overwrite(selected, game.CaptureSnapshot(), tower, 1);
        var path = PathFor(root, current);
        var primary = File.ReadAllBytes(path);
        var backup = File.ReadAllBytes(path + ".prev");
        if (OperatingSystem.IsWindows())
        {
            using (File.Open(path + ".prev", FileMode.Open, FileAccess.Read, FileShare.Read))
                Reject(() => library.Delete(current));
            Check(primary.SequenceEqual(File.ReadAllBytes(path)) && backup.SequenceEqual(File.ReadAllBytes(path + ".prev")),
                "A locked backup lost the primary.");
        }
        File.WriteAllText(path + ".prev", "broken");
        Reject(() => library.Delete(current), "changed");
        Reject(() => library.Rename(current, "Changed backup"), "changed");
        Reject(() => library.Overwrite(current, game.CaptureSnapshot(), tower, 1), "changed");
        File.WriteAllText(path, "broken");
        var damaged = library.Discover().Entries.Single();
        File.WriteAllText(path, "edited");
        Reject(() => library.Delete(damaged), "changed");
        library.Delete(library.Discover().Entries.Single());
        Check(!File.Exists(path) && !File.Exists(path + ".prev"), "Damaged files were left behind.");

        File.WriteAllBytes(path + ".prev", backup);
        var orphan = library.Discover().Entries.Single();
        Check(!orphan.Usable && orphan.Preview != null, "Missing backup preview.");
        File.WriteAllBytes(path, primary);
        Reject(() => library.Delete(orphan), "changed");
        library.Delete(library.Discover().Entries.Single());
        File.WriteAllBytes(path + ".prev", backup);
        library.Delete(library.Discover().Entries.Single());
        Check(Open(root).Discover().Entries.Count == 0, "Deleted file reappeared.");
    }

    private void Recovery(string root, SaveLibrary library, GameSession game, string tower)
    {
        var first = library.NewManual(game.CaptureSnapshot(), tower, 1, "Original");
        game.Step();
        var latest = library.Overwrite(first, game.CaptureSnapshot(), tower, 1);
        var path = PathFor(root, latest);
        var backup = File.ReadAllBytes(path + ".prev");
        var damaged = File.ReadAllBytes(path);
        damaged[damaged.Length / 2] ^= 1;
        File.WriteAllBytes(path, damaged);
        Check(library.Discover().Continue == null, "Cached generation used despite damage.");
        Reject(() => library.Load(latest));
        File.WriteAllText(path, "{");
        foreach (bool missing in new[] { false, true })
        {
            if (missing) File.Delete(path);
            var listing = Open(root).Discover();
            var selected = listing.Entries.Single();
            Check(listing.Continue == null && !selected.Usable && selected.HasBackup && selected.Name == "Original",
                "Primary/backup not distinguished.");
            Reject(() => library.Load(selected));
            Reject(() => library.Overwrite(selected, game.CaptureSnapshot(), tower, 0));
            var recovered = library.Load(selected, true);
            Check(recovered.Recovered && recovered.Game.Tick == 0 && backup.SequenceEqual(File.ReadAllBytes(path + ".prev"))
                && (missing ? !File.Exists(path) : File.ReadAllText(path) == "{"), "Recovery modified a file.");
            recovered.Game.Step();
            Check(recovered.Game.Serialize() == game.Serialize(), "Recovered world cannot continue.");
        }
    }

    private void Exchange(string root, SaveLibrary library, GameSession game, string tower)
    {
        var quick = library.Quick(game.CaptureSnapshot(), tower, 4);
        var path = Path.Combine(root, "Copy.vdsave");
        library.Export(quick, path);
        Reject(() => library.Export(quick, path), "already exists");
        Reject(() => library.Export(quick, Path.Combine(root, "vd_saves", Id() + ".vdsave")), "outside");
        var imported = library.Import(path);
        Check(imported.Kind == SaveKind.Manual && imported.TowerId != tower && imported.Id != quick.Id &&
            library.Load(imported) is { Speed: 4 } loaded && loaded.Game.Serialize() == game.Serialize() &&
            File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(PathFor(root, quick))), "Independent imported copy.");
    }

    private void LargeSave(string root, SaveLibrary library, GameSession game, string tower)
    {
        // Fill the actual checksummed world, without appending padding to the file.
        const int entries = 1024;
        var memo = new string('A', 64 * 1024);
        long balance = game.World.CashMinor;
        for (int i = 0; i < entries; ++i)
            Check(game.World.ApplyOperatingTransaction(1, game.Tick, "Test.Archive", null, memo).Success,
                "Could not create large ledger.");

        var slot = library.NewManual(game.CaptureSnapshot(), tower, 2, "Long history");
        long size = new FileInfo(PathFor(root, slot)).Length;
        Check(size > 64L * 1024 * 1024, "Fixture did not cross the old size limit.");
        var restarted = Open(root);
        var restored = restarted.Load(restarted.Discover().Entries.Single());
        Check(restored.TowerId == tower && restored.Speed == 2 && restored.Game.World.CashMinor == balance + entries
            && restored.Game.World.Ledger.SequenceEqual(game.World.Ledger), "Large checkpoint was truncated or altered.");
        var copy = Path.Combine(root, "Export.vdsave");
        restarted.Export(slot, copy);
        var imported = restarted.Import(copy);
        Check(imported.Id != slot.Id && imported.TowerId != tower && new FileInfo(copy).Length == size &&
            restarted.Load(imported).Game.World.Ledger.SequenceEqual(game.World.Ledger),
            "Large portable copy was truncated or did not receive an independent slot.");
        Console.WriteLine($"Large checkpoint round-trip: {size} bytes, {entries} ledger entries.");
    }

    private void InvalidImport(string root, SaveLibrary library, GameSession game, string tower)
    {
        var save = library.NewManual(game.CaptureSnapshot(), tower, 1, "Manual");
        var path = Path.Combine(root, "Invalid.vdsave");
        var original = File.ReadAllText(PathFor(root, save));
        void Forge(Action<JsonNode> edit, string? detail)
        {
            // These have valid checksums, so the session validator has to reject them.
            var payload = JsonNode.Parse(original)!["payload"]!;
            edit(payload);
            var json = payload.ToJsonString();
            string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
            File.WriteAllText(path, "{\"sha256\":\"" + hash + "\",\"payload\":" + json + "}");
            Reject(() => library.Import(path), detail);
        }
        File.WriteAllText(path, original.Replace("Manual", "Broken"));
        Reject(() => library.Import(path), "checksum");
        File.WriteAllText(path, game.Serialize());
        Reject(() => library.Import(path));
        Forge(p => p["header"]!["content"] = "missing", "content");
        Forge(p => p["header"]!["version"] = 2, "version");
        Forge(p => { p["header"]!["schema"] = 123; p["world"]!["schemaVersion"] = 123; }, "version");
        Forge(p => p["world"]!["world"]!["cashMinor"] = 123, null);
        Forge(p => p["world"]!["tick"] = -1, "clock");
        Forge(p => p["header"]!["id"] = "../invalid", "header");
        Check(library.Discover().Entries.Count == 1 && File.ReadAllText(PathFor(root, save)) == original,
            "Rejected imports changed a slot.");
    }

    private void Migration(string root, SaveLibrary library, GameSession game, string tower)
    {
        var source = Path.Combine(root, "district.json");
        var old = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "schema3-office-night.json"));
        File.WriteAllBytes(source, old);
        var expected = GameSession.Deserialize(catalog, rules, locations, File.ReadAllText(source));
        var first = library.Discover();
        Check(first.Warning == null && first.Continue is { Kind: SaveKind.Manual } slot &&
            library.Load(slot).Game.Serialize() == expected.Serialize(), first.Warning ?? "Historical migration.");
        Check(Open(root).Discover().Entries.Count == 1 && old.SequenceEqual(File.ReadAllBytes(source)), "Duplicate or rewritten source.");
        File.WriteAllText(source + ".bak", game.Serialize());
        File.WriteAllText(Path.Combine(root, "recovered.json"), "{\"tick\":1}");
        var second = Open(root).Discover();
        Check(second.Entries.Count == 2 && second.Warning?.Contains("recovered.json") == true &&
            File.ReadAllText(source + ".bak") == game.Serialize(), "Missing recovery file or unrecognized JSON accepted.");
        library.Delete(first.Continue!);
        Check(Open(root).Discover().Entries.Single().Id != first.Continue!.Id && old.SequenceEqual(File.ReadAllBytes(source)),
            "Deleted legacy save reappeared or modified the source.");
    }

    private void Unavailable(string root, SaveLibrary library, GameSession game, string tower)
    {
        var conflict = Path.Combine(root, "vd_saves");
        File.WriteAllText(conflict, "preserve");
        Check(library.Discover().Warning != null, "Folder failure was hidden.");
        Reject(() => library.NewManual(game.CaptureSnapshot(), tower, 0, "Test"), "disk");
        Check(File.ReadAllText(conflict) == "preserve", "Storage error damaged a file.");
    }
}
