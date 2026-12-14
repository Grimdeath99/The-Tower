using Godot;
using System.IO;

namespace VerticalDistrict.Game;

internal static class SettingsStorageTests
{
    internal static void Verify(string directory)
    {
        static void Check(bool condition, string detail)
        {
            if (!condition) throw new InvalidOperationException("Settings storage. " + detail);
        }
        directory = Path.Combine(directory, "preferences-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "settings.cfg");
        var defaults = new PlayerPrefs();
        Check(defaults is { BackgroundQuality: 2, AmbientAnimation: true, BackgroundParallax: true, DecorativeWeather: true },
            "Expected high quality and all background effects on first launch.");
        var missing = DistrictSettings.Load(path);
        Check(missing.Current == defaults && !File.Exists(path) && missing.LoadWarning == "", "First run wrote a file or lost defaults.");

        // Legacy hours = 0 meant off, and both kinds of sound shared a single gain.
        const string old = "[save]\nhours=0\n[audio]\nmaster=0.8\nmusic=0.0\nvolume=0.25\n[ui]\ntext_size=17\n[extension]\nother=9\n";
        File.WriteAllText(path, old);
        var migrated = DistrictSettings.Load(path);
        Check(migrated.Current == defaults with { AutosaveEnabled = false, MasterVolume = .8, MusicVolume = 0,
            Volume = .25, InterfaceVolume = .25, TextSize = 17 } && File.ReadAllText(path) == old,
            "Legacy settings should migrate in memory until Apply.");
        int notifications = 0;
        migrated.Changed += _ => notifications++;
        var next = migrated.Current with
        {
            MusicVolume = .8, InterfaceVolume = 0, MasterVolume = .1, Volume = .95, VSync = false, FrameLimit = 144,
            BackgroundQuality = 0, AmbientAnimation = false, BackgroundParallax = false, DecorativeWeather = false,
            TextSize = 20, HighContrast = true, ReducedMotion = true, TooltipDelay = 1.4,
            PanSpeed = 780, DragSensitivity = .5, ZoomSensitivity = 2.5, EdgeSpeed = 760, EdgeScroll = true,
            AutosaveEnabled = true, AutosaveHours = 9, AutosaveSlots = 2,
            Bindings = DistrictInput.Normalize("pause=Y,None;menu=I,None")
        };
        Check(!string.IsNullOrEmpty(next.Bindings), "Binding fixture has no overrides.");
        Check(migrated.TryCommit(next, out var error), "Apply failed. " + error);
        string first = File.ReadAllText(path);
        Check(notifications == 1 && first.Contains("other=9") && File.ReadAllText(path + ".bak") == old,
            "First commit lost the previous version, unrelated entries or its notification.");
        var reopened = DistrictSettings.Load(path);
        Check(reopened.LoadWarning == "" && reopened.Current == next, "Restart did not restore the accepted preferences.");
        Check(!migrated.TryCommit(next with { TooltipDelay = double.NaN }, out error) && !string.IsNullOrWhiteSpace(error) &&
            !migrated.TryCommit(next with { FrameLimit = -7 }, out _) &&
            !migrated.TryCommit(next with { BackgroundQuality = -1 }, out _) &&
            !migrated.TryCommit(next with { BackgroundQuality = 3 }, out _) &&
            !migrated.TryCommit(next with { Bindings = "obsolete_action=C,None" }, out _) &&
            !migrated.TryCommit(next with { MasterVolume = 1.1 }, out _) &&
            migrated.Current == next && notifications == 1 && File.ReadAllText(path) == first, "Invalid draft reached persistence.");
        Check(reopened.TryCommit(next with { AutosaveSlots = 1 }, out error) && File.ReadAllText(path + ".bak") == first,
            "Second commit failed to rotate a valid backup. " + error);

        File.WriteAllText(path, "[display\nfps=900");
        var recovered = DistrictSettings.Load(path);
        Check(recovered.Current == next && recovered.LoadWarning.Length > 0, "Corrupt primary did not recover from backup.");
        Check(recovered.TryCommit(defaults, out error) && File.ReadAllText(path + ".bak") == first &&
            File.ReadAllText(path).Contains("other=9"),
            "Replacing the corrupt file destroyed the valid backup. " + error);
        var damaged = Path.Combine(directory, "damaged.cfg");
        File.WriteAllText(damaged, "[invalid\nbad value");
        Check(DistrictSettings.Load(damaged).Current == defaults && DistrictSettings.Load(damaged).LoadWarning.Length > 0,
            "Malformed input without a backup.");
        File.WriteAllText(damaged, "[display]\nfullscreen=true\nmonitor=\"unknown\"\n[ui]\ntext_size=16");
        Check(DistrictSettings.Load(damaged).Current == defaults with { TextSize = 16 },
            "A malformed display must start in a safe window and retain unrelated preferences.");
        File.WriteAllText(damaged, "[display]\nfullscreen=true\nmonitor=99999\nwidth=1\nheight=1\nfps=7\n" +
            "[audio]\nmaster=0.2\nmusic=\"broken\"\nvolume=5\n[save]\nhours=999\n[controls]\nbindings=\"old_label=C,None\"");
        var repaired = DistrictSettings.Load(damaged);
        Check(repaired.Current == defaults with { MasterVolume = .2 } && repaired.LoadWarning.Length > 0,
            "Unusable monitor, frame cap, typed fields, old action or invalid ranges were not recovered independently.");
        File.WriteAllText(damaged, "[meta]\nschema=2\n[background]\nquality=9\nambient_animation=false\nweather=1\n[ui]\nreduced_motion=true\n");
        var partial = DistrictSettings.Load(damaged);
        Check(partial.Current == defaults with { AmbientAnimation = false, ReducedMotion = true } && partial.LoadWarning.Length > 0,
            "Invalid background values should recover independently of motion preferences.");
        var target = Path.Combine(directory, "blocked.cfg");
        Directory.CreateDirectory(target);
        var unwritable = DistrictSettings.Load(target);
        Check(!unwritable.TryCommit(next, out error) && !string.IsNullOrWhiteSpace(error) && unwritable.Current == defaults
            && !Directory.EnumerateFiles(directory, "*.tmp").Any(), "Failed write advanced committed state or leaked a temporary file.");
        GD.Print("SETTINGS_STORAGE_PASS: defaults, migration, atomic replacement, restart, backup recovery, invalid monitor, outdated binding and write failure.");
    }
}
