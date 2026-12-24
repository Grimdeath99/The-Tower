using Godot;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public sealed partial class DistrictSettings
{
    private const int Schema = 3;
    private const int MaxBytes = 256 * 1024;
    private string? _acceptedText;

    // Preferences contain only primitive scalar values. Guard damaged files before invoking
    // ConfigFile.Parse, which otherwise reports a parser error through the engine logger.
    private static readonly Regex ScalarLine = new(
        """^\s*(?:\[[\w.-]+\]|[\w.-]+\s*=\s*(?:true|false|-?[0-9]+(?:\.[0-9]+)?(?:[eE][+-]?[0-9]+)?|"(?:[^"\\]|\\.)*"))?\s*(?:;.*)?$""",
        RegexOptions.NonBacktracking | RegexOptions.CultureInvariant);

    private void Restore()
    {
        if (TryRead(_path!, out var prefs, out var text, out var issue))
        {
            Current = prefs;
            _acceptedText = text;
            LoadWarning = issue;
            return;
        }
        var backup = _path + ".bak";
        if (TryRead(backup, out prefs, out text, out _))
        {
            Current = prefs;
            _acceptedText = text;
            LoadWarning = "Recovered preferences from the last backup.";
        }
        else if (issue.Length > 0 || File.Exists(backup))
            LoadWarning = "Could not read settings. Using defaults. " + issue;
    }

    private static bool TryRead(string path, out PlayerPrefs prefs, out string? text, out string issue)
    {
        prefs = new();
        text = null;
        issue = "";
        try
        {
            if (!File.Exists(path)) return false;
            if (new FileInfo(path).Length > MaxBytes) { issue = "Settings file is too large."; return false; }
            var raw = File.ReadAllText(path, new UTF8Encoding(false, true));
            using var cfg = new ConfigFile();
            if (raw.Split('\n').Any(line => !ScalarLine.IsMatch(line)) ||
                cfg.Parse(raw) != Error.Ok || cfg.GetSections().Length == 0)
            {
                issue = "Settings file is malformed.";
                return false;
            }

            var badType = false;
            T Read<T>(string section, string key, T fallback)
            {
                if (!cfg.HasSectionKey(section, key)) return fallback;
                using var value = cfg.GetValue(section, key);
                if (typeof(T) == typeof(bool) && value.VariantType == Variant.Type.Bool)
                    return (T)(object)value.AsBool();
                if (typeof(T) == typeof(double) && value.VariantType is Variant.Type.Float or Variant.Type.Int)
                    return (T)(object)value.AsDouble();
                if (typeof(T) == typeof(int) && value.VariantType == Variant.Type.Int &&
                    value.AsInt64() is >= int.MinValue and <= int.MaxValue) return (T)(object)value.AsInt32();
                if (typeof(T) == typeof(string) && value.VariantType == Variant.Type.String)
                    return (T)(object)value.AsString();
                badType = true;
                return fallback;
            }

            var version = Read("meta", "schema", 1);
            if (badType || version is < 1 or > Schema)
            {
                issue = "Unknown settings version.";
                return false;
            }

            var d = new PlayerPrefs();
            // Badly typed screen geometry should start windowed on the current display.
            int monitor = Read("display", "monitor", d.Monitor);
            int width = Read("display", "width", d.WindowWidth);
            int height = Read("display", "height", d.WindowHeight);
            bool fullscreen = Read("display", "fullscreen", d.Fullscreen);
            bool resetWindow = badType;
            // The unversioned menu shared a single level for UI and game cues.
            // A saved interval of zero was the original way to switch autosaves off.
            var effects = Read("audio", "volume", d.Volume);
            // Before v3 a game hour took one minute at normal speed. Retain
            // custom intervals at that speed and upgrade the old 3-hour default.
            var hours = version < 3 ? Read("save", "hours", 3) : 3;
            var legacyOff = version == 1 && hours == 0;
            var minutes = version == 3 ? Read("save", "minutes", d.AutosaveMinutes)
                : hours is >= 1 and <= 12 and not 3 ? hours : d.AutosaveMinutes;
            prefs = Normalize(d with
            {
                MasterVolume = Read("audio", "master", d.MasterVolume),
                MusicVolume = Read("audio", "music", d.MusicVolume),
                Volume = effects,
                InterfaceVolume = Read("audio", "interface", version == 1 ? effects : d.InterfaceVolume),
                Monitor = resetWindow ? d.Monitor : monitor,
                Fullscreen = !resetWindow && fullscreen,
                WindowWidth = resetWindow ? d.WindowWidth : width,
                WindowHeight = resetWindow ? d.WindowHeight : height,
                VSync = Read("display", "vsync", d.VSync),
                FrameLimit = Read("display", "fps", d.FrameLimit),
                Cpu = new CpuSettings(
                    (CpuProfile)Read("cpu", "profile", (int)d.Cpu.Profile),
                    (CpuScaling)Read("cpu", "scaling", (int)d.Cpu.Scaling),
                    Read("cpu", "reserve", d.Cpu.Reserve),
                    Read("cpu", "max_workers", d.Cpu.MaxWorkers),
                    (CpuBackground)Read("cpu", "background", (int)d.Cpu.Background)),
                BackgroundQuality = Read("background", "quality", d.BackgroundQuality),
                AmbientAnimation = Read("background", "ambient_animation", d.AmbientAnimation),
                BackgroundParallax = Read("background", "parallax", d.BackgroundParallax),
                DecorativeWeather = Read("background", "weather", d.DecorativeWeather),
                TextSize = Read("ui", "text_size", d.TextSize),
                HighContrast = Read("ui", "high_contrast", d.HighContrast),
                ReducedMotion = Read("ui", "reduced_motion", d.ReducedMotion),
                TooltipDelay = Read("ui", "tooltip_delay", d.TooltipDelay),
                PanSpeed = Read("camera", "pan_speed", d.PanSpeed),
                EdgeScroll = Read("camera", "edge_scroll", d.EdgeScroll),
                EdgeSpeed = Read("camera", "edge_speed", d.EdgeSpeed),
                DragSensitivity = Read("camera", "drag_sensitivity", d.DragSensitivity),
                ZoomSensitivity = Read("camera", "zoom_sensitivity", d.ZoomSensitivity),
                Bindings = Read("controls", "bindings", d.Bindings),
                AutosaveEnabled = Read("save", "enabled", !legacyOff),
                AutosaveMinutes = minutes,
                AutosaveSlots = Read("save", "slots", d.AutosaveSlots)
            }, out var invalid);
            if (badType || invalid.Length != 0)
                issue = ("Recovered settings. Unsupported values were reset. " + invalid).TrimEnd();
            text = raw;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            issue = ex.Message;
            return false;
        }
    }

    private string Encode(PlayerPrefs p)
    {
        using var cfg = new ConfigFile();
        // Keep unknown scalar entries when migrating a valid earlier file.
        if (_acceptedText != null) cfg.Parse(_acceptedText);
        cfg.SetValue("meta", "schema", Schema);
        cfg.SetValue("audio", "master", p.MasterVolume);
        cfg.SetValue("audio", "music", p.MusicVolume);
        cfg.SetValue("audio", "volume", p.Volume);
        cfg.SetValue("audio", "interface", p.InterfaceVolume);
        cfg.SetValue("display", "monitor", p.Monitor);
        cfg.SetValue("display", "fullscreen", p.Fullscreen);
        cfg.SetValue("display", "width", p.WindowWidth);
        cfg.SetValue("display", "height", p.WindowHeight);
        cfg.SetValue("display", "vsync", p.VSync);
        cfg.SetValue("display", "fps", p.FrameLimit);
        cfg.SetValue("cpu", "profile", (int)p.Cpu.Profile);
        cfg.SetValue("cpu", "scaling", (int)p.Cpu.Scaling);
        cfg.SetValue("cpu", "reserve", p.Cpu.Reserve);
        cfg.SetValue("cpu", "max_workers", p.Cpu.MaxWorkers);
        cfg.SetValue("cpu", "background", (int)p.Cpu.Background);
        cfg.SetValue("background", "quality", p.BackgroundQuality);
        cfg.SetValue("background", "ambient_animation", p.AmbientAnimation);
        cfg.SetValue("background", "parallax", p.BackgroundParallax);
        cfg.SetValue("background", "weather", p.DecorativeWeather);
        cfg.SetValue("ui", "text_size", p.TextSize);
        cfg.SetValue("ui", "high_contrast", p.HighContrast);
        cfg.SetValue("ui", "reduced_motion", p.ReducedMotion);
        cfg.SetValue("ui", "tooltip_delay", p.TooltipDelay);
        cfg.SetValue("camera", "pan_speed", p.PanSpeed);
        cfg.SetValue("camera", "edge_scroll", p.EdgeScroll);
        cfg.SetValue("camera", "edge_speed", p.EdgeSpeed);
        cfg.SetValue("camera", "drag_sensitivity", p.DragSensitivity);
        cfg.SetValue("camera", "zoom_sensitivity", p.ZoomSensitivity);
        cfg.SetValue("controls", "bindings", p.Bindings);
        cfg.SetValue("save", "enabled", p.AutosaveEnabled);
        if (cfg.HasSectionKey("save", "hours")) cfg.EraseSectionKey("save", "hours");
        cfg.SetValue("save", "minutes", p.AutosaveMinutes);
        cfg.SetValue("save", "slots", p.AutosaveSlots);
        return cfg.EncodeToText();
    }

    private bool TryPersist(string path, PlayerPrefs draft, out string error)
    {
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        error = "";
        try
        {
            string encoded = Encode(draft);
            var bytes = Encoding.UTF8.GetBytes(encoded);
            if (bytes.Length > MaxBytes) { error = "Settings file exceeds the safe size limit."; return false; }
            using (var stream = new FileStream(temporary, FileMode.CreateNew, System.IO.FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }
            if (File.Exists(path))
            {
                // A failed load must never let a damaged primary replace the good backup.
                var oldIsValid = _acceptedText != null && new FileInfo(path).Length <= MaxBytes &&
                    File.ReadAllText(path) == _acceptedText && LoadWarning.Length == 0;
                File.Replace(temporary, path, path + (oldIsValid ? ".bak" : ".invalid"), ignoreMetadataErrors: true);
            }
            else File.Move(temporary, path);
            _acceptedText = encoded;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            error = "Could not write settings. " + ex.Message;
            return false;
        }
        finally
        {
            try { if (File.Exists(temporary)) File.Delete(temporary); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { GD.PushWarning("Could not clear the temporary preferences file. " + ex.Message); }
        }
    }
}
