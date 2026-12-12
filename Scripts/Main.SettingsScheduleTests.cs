using Godot;
using System.IO;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    // Called synchronously by --settings-smoke once the pause window has closed.
    private void VerifySettingsSchedule()
    {
        static void Check(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException("Settings timing. " + detail);
        }
        Check(OS.GetCmdlineUserArgs().Contains("--settings-smoke") && _saveDirectory == SettingsTestDirectory,
            "Expected the isolated settings directory.");
        Check(!BlocksWorldInput && !_saving && !IsPlanning, "Expected unobstructed gameplay.");
        var original = Preferences;
        var (session, runner, selection) = (Session, _runner, SelectedId);
        var (directory, storage, manual) = (_saveDirectory, _storage, _manualFileName);
        var (bucket, notice, hud) = (_lastAutosaveBucket, _lastNoticeTick, _hudTime);
        var (status, visible, seconds) = (_status.Text, _statusPanel.Visible, _statusSeconds);
        void Apply(PlayerPrefs draft)
        {
            var tick = Session.Tick;
            int speed = _runner.Speed;
            Check(_display.ApplyTiming(draft, out var error), error);
            Check(_preferences.TryCommit(draft, out error), error);
            Check(Engine.MaxFps == draft.FrameLimit && Session.Tick == tick && _runner.Speed == speed,
                "Applying preferences missed the cap or changed the clock.");
        }
        try
        {
            _saveDirectory = Path.Combine(directory, "schedule-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_saveDirectory);
            _storage = new DistrictSaves(_saveDirectory, Catalog, _rules, _locations);
            _manualFileName = "district.json";
            SelectedId = null;

            // Replay one real second at 4x through the production frame callback.
            // Unlimited uses an arbitrary cadence independent of any display refresh rate.
            var start = MorningDistrictScenario.Create(Catalog, _rules, _locations).Serialize();
            string? expected = null;
            foreach (int cap in new[] { 30, 60, 120, 144, 0 })
            {
                Session = GameSession.Deserialize(Catalog, _rules, _locations, start);
                _runner = new FixedStepRunner(_rules);
                _runner.SetSpeed(4);
                Apply(original with { FrameLimit = cap, AutosaveEnabled = false });
                int frames = cap == 0 ? 97 : cap;
                long end = Session.Tick + 4 * _rules.GameSecondsPerRealSecond;
                for (int i = 0; i < frames; i++) _Process(1d / frames);
                var outcome = Session.Serialize();
                expected ??= outcome;
                Check(Session.Tick == end && outcome == expected, $"Rendering limit {cap} changed the simulated district.");
            }

            // Cross schedule boundaries using a cheap empty site and real save files.
            Session = new GameSession(Catalog, _rules, _locations);
            _runner = new FixedStepRunner(_rules);
            string manualPath = Path.Combine(_saveDirectory, _manualFileName);
            string first = Path.Combine(_saveDirectory, "district.autosave-1.json");
            string second = Path.Combine(_saveDirectory, "district.autosave-2.json");
            int Autosaves() => Directory.GetFiles(_saveDirectory, "district.autosave-*.json").Length;
            SaveManual();
            var manualBytes = File.ReadAllBytes(manualPath);
            const int hour = 3600;
            Session.Advance(2 * hour - 1);
            Check(!SaveIfDue() && Autosaves() == 0, "Disabled autosave wrote a file.");
            Apply(original with { AutosaveEnabled = true, AutosaveHours = 2, AutosaveSlots = 3 });
            Check(!SaveIfDue() && Autosaves() == 0, "Apply saved before the next two-hour boundary.");
            Session.Step();
            _runner.SetSpeed(0);
            Check(!SaveIfDue(), "Paused clock wrote an autosave.");
            _runner.SetSpeed(1);
            _saving = true;
            Check(!SaveIfDue(), "A second autosave started while busy.");
            _saving = false;
            Check(SaveIfDue() && !SaveIfDue() && Autosaves() == 1 && !File.Exists(second + ".bak")
                && _storage.Load(second).Tick == 2 * hour, "Expected exactly one save on resume.");
            var historical = File.ReadAllBytes(second);

            // Shortening the interval must not replay old deadlines or purge prior slots.
            Apply(Preferences with { AutosaveHours = 1, AutosaveSlots = 1 });
            Check(!SaveIfDue() && Autosaves() == 1 && File.ReadAllBytes(second).SequenceEqual(historical),
                "Reducing retention or the interval changed historical saves.");
            Session.Advance(hour - 1);
            Check(!SaveIfDue(), "The new schedule fired early.");
            _Process(1d / _rules.GameSecondsPerRealSecond);
            _Process(0);
            Check(_storage.Load(first).Tick == 3 * hour && !File.Exists(first + ".bak"), "Missing or duplicate hourly save.");
            Apply(Preferences with { AutosaveEnabled = false });
            Session.Advance(hour);
            Check(!SaveIfDue() && !File.Exists(first + ".bak"), "Disabling autosaves did not stop rotation.");
            Apply(Preferences with { AutosaveEnabled = true });
            Check(!SaveIfDue(), "Re-enabling autosave replayed the disabled interval.");
            Session.Advance(hour);
            Check(SaveIfDue() && !SaveIfDue() && Autosaves() == 2 && _storage.Load(first).Tick == 5 * hour
                && _storage.Load(first + ".bak").Tick == 3 * hour, "One-slot rotation lost a boundary or saved twice.");
            Check(File.ReadAllBytes(manualPath).SequenceEqual(manualBytes) && !File.Exists(manualPath + ".bak")
                && File.ReadAllBytes(second).SequenceEqual(historical), "Rotation altered the manual or retired slot.");
        }
        finally
        {
            _saving = false;
            (Session, _runner, SelectedId) = (session, runner, selection);
            (_saveDirectory, _storage, _manualFileName) = (directory, storage, manual);
            Apply(original);
            (_lastAutosaveBucket, _lastNoticeTick, _hudTime) = (bucket, notice, hud);
            (_status.Text, _statusPanel.Visible, _statusSeconds) = (status, visible, seconds);
        }
        GD.Print("SETTINGS_SCHEDULE_PASS: equivalent gameplay at every cap, autosave pause, reschedule, disable, retention and manual saves.");
    }
}
