using Godot;
using System.IO;

namespace VerticalDistrict.Game;

/// <summary>Requested percentages are profile data. Fitted dimensions belong only to the current viewport.</summary>
internal readonly record struct InterfaceChoice(int Menu, int Text)
{
    internal static readonly int[] Steps = [75, 90, 100, 110, 125, 150, 175, 200, 225, 250];
    internal static InterfaceChoice Default => new(0, 100);
    internal int Requested(Vector2 size) => Menu != 0 ? Menu : 25 * Math.Clamp(
        (int)Math.Round(4d * Math.Min(size.X / 1920d, size.Y / 1080d), MidpointRounding.AwayFromZero), 4, 10);
    internal float Fit(Vector2 size)
    {
        float extra = (Text - 100) / 100f;
        return Math.Min(Requested(size) / 100f, Math.Min(size.X / (720 + 320 * extra), size.Y / (480 + 160 * extra)));
    }
    internal InterfaceChoice Step(Vector2 size, int direction)
    {
        int i = Array.IndexOf(Steps, Requested(size));
        return this with { Menu = Steps[Math.Clamp(i + direction, 0, Steps.Length - 1)] };
    }

    internal static InterfaceChoice Read(string? path)
    {
        if (path == null || !Godot.FileAccess.FileExists(path)) return Default;
        using var config = new ConfigFile();
        if (config.Load(path) != Error.Ok) return Default;
        var menu = config.GetValue("interface", "menu", 0);
        var text = config.GetValue("interface", "text", 100);
        int m = menu.VariantType == Variant.Type.Int && menu.AsInt64() is >= 0 and <= 250 ? menu.AsInt32() : 0;
        int t = text.VariantType == Variant.Type.Int && text.AsInt64() is >= 100 and <= 150 ? text.AsInt32() : 100;
        return new(Steps.Contains(m) ? m : 0, t % 10 == 0 ? t : 100);
    }

    internal bool TrySave(string? path)
    {
        if (path == null) return true; // Isolated, in-memory scene fixtures.
        string target = ProjectSettings.GlobalizePath(path);
        string temporary = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
        using var config = new ConfigFile();
        config.SetValue("interface", "menu", Menu);
        config.SetValue("interface", "text", Text);
        try
        {
            if (config.Save(temporary) != Error.Ok || Read(temporary) != this) return false;
            File.Move(temporary, target, true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return false;
        }
        finally
        {
            try { File.Delete(temporary); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }
}
