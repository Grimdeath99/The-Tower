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
        Check(!BlocksWorldInput && _backgroundSave == null && !IsPlanning, "Expected unobstructed gameplay.");
        var original = Preferences;
        var (session, runner, selection) = (Session, _runner, SelectedId);
        var liveLane = _simulation;
        var testClock = new FixedStepRunner(_rules);
        using var testLane = new SimulationLane(testClock, _workers);
        var (saves, notice, hud) = (_saves, _lastNoticeTick, _hudTime);
        var (status, visible, seconds) = (_status.Text, _statusPanel.Visible, _statusSeconds);
        void Apply(PlayerPrefs draft)
        {
            var tick = Session.Tick;
            int speed = _runner.Speed;
            Check(_display.ApplyTiming(draft, out var error), error);
            Check(_preferences.TryCommit(draft, out error), error);
            Check(Engine.MaxFps == (draft.FrameLimit == 30 ? 30 : 60) && Session.Tick == tick && _runner.Speed == speed,
                "Applying preferences missed the cap or changed the clock.");
        }
        try
        {
            var folder = Path.Combine(_saveDirectory, "schedule-" + Guid.NewGuid().ToString("N"));
            var library = new SaveLibrary(folder, _saveDirectory, Catalog, _rules, _locations);
            _saves = new SaveSession(library, () => (Session, _runner.Speed), pool: _workers);
            _simulation = testLane;
            _runner = testClock;
            SelectedId = null;

            // Replay one real second at 4x through the production frame callback.
            // Unlimited uses an arbitrary cadence independent of any display refresh rate.
            var start = MorningDistrictScenario.Create(Catalog, _rules, _locations).Serialize();
            var reference = GameSession.Deserialize(Catalog, _rules, _locations, start);
            reference.Advance(4 * _rules.GameSecondsPerRealSecond);
            string expected = reference.Serialize();
            foreach (int cap in new[] { 30, 60, 120, 144, 0 })
            {
                Session = GameSession.Deserialize(Catalog, _rules, _locations, start);
                _simulation.ReplaceWorld();
                _runner.SetSpeed(4);
                Apply(original with { FrameLimit = cap, AutosaveEnabled = false });
                int frames = cap == 0 ? 97 : cap;
                long end = Session.Tick + 4 * _rules.GameSecondsPerRealSecond;
                for (int i = 0; i < frames; i++) _Process(1d / frames);
                // Input is fixed, but no real frame time passes in this synchronous
                // test. Compare against the serial run at the same committed tick.
                ulong deadline = Time.GetTicksMsec() + 5000;
                while (_simulation.Pending)
                {
                    if (Time.GetTicksMsec() > deadline) throw new TimeoutException("Settings simulation stalled");
                    _Process(0);
                    Thread.Yield();
                }
                var outcome = Session.Serialize();
                Check(_simulation.Failure == null, "Worker failed during timing replay");
                Check(Session.Tick == end && outcome == expected, $"Rendering limit {cap} changed the simulated district.");
            }

            // Cross schedule boundaries using a cheap empty site and real save files.
            Session = new GameSession(Catalog, _rules, _locations);
            _simulation.ReplaceWorld();
            _runner.SetSpeed(1);
            var manual = _saves.Write(SaveKind.Manual, "Original").GetAwaiter().GetResult();
            var manualPath = Path.Combine(folder, manual.Id + ".vdsave");
            var manualBytes = File.ReadAllBytes(manualPath);
            SaveEntry[] Autos() => library.Discover().Entries.Where(e => e.Kind == SaveKind.Auto).ToArray();
            void Drain()
            {
                _backgroundSave?.GetAwaiter().GetResult();
                PollBackgroundSave();
            }
            _Process(600);
            Check(_backgroundSave == null && Autos().Length == 0, "Disabled autosave wrote a file.");
            Apply(original with { AutosaveEnabled = true, AutosaveMinutes = 2, AutosaveSlots = 3 });
            _runner.SetSpeed(4);
            _Process(119);
            _runner.SetSpeed(0);
            _Process(600);
            _runner.SetSpeed(1);
            _menu.PopupCentered();
            _Process(600);
            _menu.Hide();
            Check(_backgroundSave == null && Autos().Length == 0, "Paused or accelerated clock advanced autosaves.");
            _Process(1);
            var firstTick = Session.Tick;
            Drain();
            var first = Autos().Single();
            Check(library.Load(first).Game.Tick == firstTick && !first.HasBackup,
                "The first real-time boundary did not capture the completed frame.");
            Apply(Preferences with { AutosaveMinutes = 1, AutosaveSlots = 1 });
            _Process(59);
            Check(_backgroundSave == null && Autos().Single() == first, "Changed settings saved early.");
            _Process(1);
            Drain();
            var second = Autos().Single();
            Check(second.Id == first.Id && second.HasBackup && library.Load(second, true).Game.Tick == firstTick
                && library.Load(second).Game.Tick == Session.Tick, "One-slot rotation did not retain the prior generation.");
            Apply(Preferences with { AutosaveEnabled = false });
            _Process(600);
            Apply(Preferences with { AutosaveEnabled = true });
            _Process(0);
            Check(_backgroundSave == null && Autos().Single() == second, "Disabled time replayed on resume.");
            Check(File.ReadAllBytes(manualPath).SequenceEqual(manualBytes) && !File.Exists(manualPath + ".prev"),
                "Rotation changed a manual save.");
        }
        finally
        {
            _backgroundSave = null;
            (Session, _runner, SelectedId) = (session, runner, selection);
            _simulation = liveLane;
            if (_saves != saves) _saves.Shutdown();
            _saves = saves;
            Apply(original);
            (_lastNoticeTick, _hudTime) = (notice, hud);
            (_status.Text, _statusPanel.Visible, _statusSeconds) = (status, visible, seconds);
        }
        GD.Print("SETTINGS_SCHEDULE_PASS: equivalent gameplay at every cap, autosave pause, reschedule, disable, retention and manual saves.");
    }
}
