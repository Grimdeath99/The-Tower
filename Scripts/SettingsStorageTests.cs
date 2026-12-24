using Godot;
using System.IO;
using VerticalDistrict.Core.Simulation;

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
        Check(defaults.Cpu == new CpuSettings(CpuProfile.Balanced, CpuScaling.Automatic, -1, -1, CpuBackground.QuarterSpeed)
            && DistrictInput.Get("", "performance", 0) == Key.F8, "Default CPU preferences and shortcut.");
        Check(defaults is { AutosaveEnabled: true, AutosaveMinutes: 5, AutosaveSlots: 3 }, "Default save schedule.");
        Check(defaults is { BackgroundQuality: 2, AmbientAnimation: true, BackgroundParallax: true, DecorativeWeather: true },
            "Expected high quality and all background effects on first launch.");
        var missing = DistrictSettings.Load(path);
        Check(missing.Current == defaults && !File.Exists(path) && missing.LoadWarning == "", "First run wrote a file or lost defaults.");

        var prior = Path.Combine(directory, "v2.cfg");
        File.WriteAllText(prior, "[meta]\nschema=2\n[save]\nhours=3\n");
        Check(DistrictSettings.Load(prior).Current == defaults, "Earlier default interval did not upgrade.");
        File.WriteAllText(prior, "[meta]\nschema=2\n[save]\nhours=9\nenabled=false\nslots=2\n[controls]\nbindings=\"save=F7,None;load=F8,None\"");
        var custom = DistrictSettings.Load(prior);
        Check(DistrictInput.Get("", "prestige", 0) == Key.F7 &&
            DistrictInput.Get(custom.Current.Bindings, "prestige", 0) is not (Key.F7 or Key.None),
            "An existing F7 shortcut should take priority over Tower prestige.");
        Check(custom.Current.Cpu == defaults.Cpu && DistrictInput.Get(custom.Current.Bindings, "performance", 0)
            is not (Key.F8 or Key.None), "An existing F8 shortcut should take priority over new defaults.");
        Check(custom.Current is { AutosaveEnabled: false, AutosaveMinutes: 9, AutosaveSlots: 2 } &&
            DistrictInput.Get(custom.Current.Bindings, "save", 0) == Key.F7 && DistrictInput.Get(custom.Current.Bindings, "load", 0) == Key.F8,
            "Lost custom interval, disabled state, copies or explicit shortcuts on upgrade.");
        File.WriteAllText(prior, "[meta]\nschema=3\n[cpu]\nprofile=0\nmax_workers=0\n");
        var oldCpu = DistrictSettings.Load(prior);
        Check(oldCpu.Current.Cpu == defaults.Cpu with { Profile = CpuProfile.Light, MaxWorkers = 0 }
            && oldCpu.LoadWarning.Length == 0, "A missing scaling choice should keep Automatic.");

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
            AutosaveEnabled = true, AutosaveMinutes = 9, AutosaveSlots = 8,
            Cpu = new CpuSettings(CpuProfile.Performance, CpuScaling.Fixed, 1, 4, CpuBackground.Continue),
            Bindings = DistrictInput.Normalize("pause=Y,None;menu=I,None;save=CmdOrCtrl+K,None")
        };
        Check(!string.IsNullOrEmpty(next.Bindings), "Binding fixture has no overrides.");
        Check(migrated.TryCommit(next, out var error), "Apply failed. " + error);
        string first = File.ReadAllText(path);
        Check(notifications == 1 && first.Contains("other=9") && first.Contains("minutes=9") && !first.Contains("hours=")
            && File.ReadAllText(path + ".bak") == old,
            "First commit lost the previous version, unrelated entries or its notification.");
        var reopened = DistrictSettings.Load(path);
        Check(reopened.LoadWarning == "" && reopened.Current == next, "Restart did not restore the accepted preferences.");
        Check(!migrated.TryCommit(next with { TooltipDelay = double.NaN }, out error) && !string.IsNullOrWhiteSpace(error) &&
            !migrated.TryCommit(next with { FrameLimit = -7 }, out _) &&
            !migrated.TryCommit(next with { Cpu = next.Cpu with { MaxWorkers = 13 } }, out _) &&
            !migrated.TryCommit(next with { Cpu = next.Cpu with { Reserve = DistrictProcessors.Available + 1 } }, out _) &&
            !migrated.TryCommit(next with { Cpu = next.Cpu with { Scaling = (CpuScaling)9 } }, out _) &&
            !migrated.TryCommit(next with { AutosaveMinutes = 61 }, out _) &&
            !migrated.TryCommit(next with { AutosaveSlots = 0 }, out _) &&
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
        File.WriteAllText(damaged, "[cpu]\nprofile=-20\nscaling=\"unknown\"\nreserve=-9\nmax_workers=0\nbackground=1\n");
        var badCpu = DistrictSettings.Load(damaged);
        Check(badCpu.Current.Cpu == defaults.Cpu with { MaxWorkers = 0, Background = CpuBackground.Pause }
            && badCpu.LoadWarning.Length > 0, "Repair invalid CPU fields without discarding the serial cap or pause.");
        Directory.CreateDirectory(target);
        var unwritable = DistrictSettings.Load(target);
        Check(!unwritable.TryCommit(next, out error) && !string.IsNullOrWhiteSpace(error) && unwritable.Current == defaults
            && !Directory.EnumerateFiles(directory, "*.tmp").Any(), "Failed write advanced committed state or leaked a temporary file.");
        GD.Print("SETTINGS_STORAGE_PASS: defaults, migration, atomic replacement, restart, backup recovery, invalid monitor, outdated binding and write failure.");
    }
}
