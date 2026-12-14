using Godot;
using System.Diagnostics;
using System.Text.Json;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    // Opt-in desktop measurement. Frame durations use wall time, never the fixed gameplay delta.
    private async Task MeasureSceneryPerformance()
    {
        const int warmup = 60, frames = 240;
        var target = new Vector2I(1920,1080);
        if (DisplayServer.GetName() == "headless")
            throw new InvalidOperationException("Run the scenery benchmark with a desktop renderer.");
        if (Session.LocationId != "tokyo" || Session.SiteId != "central" ||
            EnvironmentPreferences is not { BackgroundQuality: 2, AmbientAnimation: true,
                BackgroundParallax: true, DecorativeWeather: true, ReducedMotion: false })
            throw new InvalidOperationException("Expected the Tokyo Central scenario and default High settings.");

        var window = GetWindow();
        var previousSize = window.Size;
        var sync = DisplayServer.WindowGetVsyncMode();
        var limit = Engine.MaxFps;
        var initial = Session;
        var runner = _runner;
        bool processing = IsProcessing();
        var results = new List<(string Mode, double[] Samples, long Private, long Resident, long Video)>();
        static double Rounded(double value) => Math.Round(value,3);
        static double P95(double[] sorted) => sorted[(int)Math.Ceiling(sorted.Length * .95) - 1];
        using var process = Process.GetCurrentProcess();
        try
        {
            // Disable automatic advancement and call the real gameplay loop exactly once per rendered frame.
            SetProcess(false);
            Engine.MaxFps = 0;
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            window.Size = target;
            for (int i = 0; i < 8; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            using var surface = GetViewport().GetTexture().GetImage();
            if (window.Size != target || surface.GetWidth() != target.X || surface.GetHeight() != target.Y)
                throw new InvalidOperationException($"Expected 1920x1080. Window {window.Size}, surface {surface.GetSize()}.");
            Session = GameSession.Deserialize(Catalog,_rules,_locations,initial.Serialize());
            Session.Advance(620);
            if (Session.PhysicalPopulation == 0) throw new InvalidOperationException("Empty benchmark district.");
            var snapshot = Session.Serialize();
            long start = Session.Tick;
            GD.Print("SCENERY_PERF_SETUP " + JsonSerializer.Serialize(new
            {
                width = target.X, height = target.Y, renderer = RenderingServer.GetCurrentRenderingMethod(),
                gpu = RenderingServer.GetVideoAdapterName(), vsync = DisplayServer.WindowGetVsyncMode().ToString(),
                fpsLimit = Engine.MaxFps, location = Session.LocationId, site = Session.SiteId,
                rooms = World.Rooms.Count, people = Session.PhysicalPopulation, startTick = start,
                speed = 1, ticksPerFrame = 1, warmup, frames
            }));

            string? expected = null;
            // Reverse the order for the second pass to reduce bias from warm caches and clock changes.
            foreach (string mode in new[] { "flat","off","high","high","off","flat" })
            {
                Canvas.SceneryHidden = mode == "flat";
                Canvas.SceneryEffectsDisabled = mode != "high";
                Session = GameSession.Deserialize(Catalog,_rules,_locations,snapshot);
                _runner = new FixedStepRunner(_rules);
                ResetSessionView();
                SelectOpeningOffice();
                _runner.SetSpeed(1);
                _hudTime = 0;
                Refresh();
                var elapsed = new double[frames];
                GC.Collect();
                long previous = 0;
                var drawn = Engine.GetFramesDrawn();
                for (int i = -warmup; i < frames; i++)
                {
                    if (i == 0) drawn = Engine.GetFramesDrawn();
                    _Process(1d / _rules.GameSecondsPerRealSecond);
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    long now = Stopwatch.GetTimestamp();
                    if (i >= 0) elapsed[i] = Stopwatch.GetElapsedTime(previous,now).TotalMilliseconds;
                    previous = now;
                }
                if (Engine.GetFramesDrawn() - drawn != frames || window.Size != target ||
                    Session.Tick != start + warmup + frames || _runner.Speed != 1)
                    throw new InvalidOperationException($"Interrupted {mode} pass. Check frame delivery, resolution and speed.");
                process.Refresh();
                long video = (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed);
                results.Add((mode,elapsed,process.PrivateMemorySize64,process.WorkingSet64,video));
                string final = Session.Serialize();
                expected ??= final;
                if (expected != final) throw new InvalidOperationException($"Scenery changed gameplay in the {mode} pass.");
            }

            // Pool frame samples per mode. Memory is the mean of end-of-pass snapshots, not a peak.
            foreach (var group in results.GroupBy(r => r.Mode))
            {
                var samples = group.SelectMany(r => r.Samples).Order().ToArray();
                double mean = samples.Average();
                GD.Print("SCENERY_PERF " + JsonSerializer.Serialize(new
                {
                    mode = group.Key, passes = group.Count(), samples = samples.Length,
                    meanMs = Rounded(mean), p95Ms = Rounded(P95(samples)), fps = Rounded(1000d / mean),
                    overBudget = samples.Count(t => t > 1000d / 60),
                    privateMiB = Rounded(group.Average(r => r.Private) / 1048576d),
                    workingSetMiB = Rounded(group.Average(r => r.Resident) / 1048576d),
                    videoMiB = group.All(r => r.Video > 0) ? Rounded(group.Average(r => r.Video) / 1048576d) : (double?)null
                }));
            }
            GD.Print($"SCENERY_PERFORMANCE_PASS: {results.Count} identical serialized outcomes at tick {Session.Tick}.");
        }
        finally
        {
            Canvas.SceneryHidden = Canvas.SceneryEffectsDisabled = false;
            Session = initial;
            _runner = runner;
            SetProcess(processing);
            Engine.MaxFps = limit;
            DisplayServer.WindowSetVsyncMode(sync);
            window.Size = previousSize;
        }
    }
}
