using System.Text.Json;

namespace VerticalDistrict.Core.Simulation;

// Sample the same location, site and forecast cells as SceneryCatalog,
// independently of whether the player has disabled the weather animation.
public static class UtilityWeather
{
    private sealed record Profile(string Id, int Seed, float Sunrise, float Sunset, string[] Weather,
        int WeatherHours, float Transition);

    private static readonly Dictionary<string, Profile> Profiles = Load();

    private static Dictionary<string, Profile> Load()
    {
        using var stream = typeof(UtilityWeather).Assembly.GetManifestResourceStream("VerticalDistrict.Backgrounds.json")
            ?? throw new InvalidDataException("Missing background profiles.");
        using var document = JsonDocument.Parse(stream);
        var profiles = document.RootElement.GetProperty("profiles").Deserialize<Profile[]>(
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        return profiles!.ToDictionary(p => p.Id, StringComparer.Ordinal);
    }

    private static (float Grey, float Rain) Conditions(Profile p, int seed, long cell)
    {
        uint x = unchecked((uint)(cell + seed * 101L));
        x ^= x >> 16; x = unchecked(x * 0x7feb352du);
        x ^= x >> 15; x = unchecked(x * 0x846ca68bu);
        x ^= x >> 16;
        return p.Weather[x % p.Weather.Length] switch
        {
            "Partly" => (.06f, 0), "Overcast" => (.75f, 0), "Rain" => (.8f, 1),
            "Haze" => (.23f, 0), _ => (0, 0)
        };
    }

    public static (double Sun, double Rain) Sample(string locationId, string siteId, long seconds)
    {
        string key = locationId == "civic-center" ? "beijing" : locationId;
        if (!Profiles.TryGetValue(key, out var profile)) profile = Profiles["tokyo"];
        int seed = profile.Seed;
        foreach (char c in siteId) seed = (seed * 31 + c) % 65521;
        int span = profile.WeatherHours * 3600;
        var a = Conditions(profile, seed, seconds / span);
        var b = Conditions(profile, seed, seconds / span + 1);
        float start = 1 - profile.Transition;
        float t = Math.Clamp(((seconds % span) / (float)span - start) / (1 - start), 0, 1);
        float f = t * t * (3 - 2 * t);
        float grey = a.Grey + (b.Grey - a.Grey) * f;
        float rain = a.Rain + (b.Rain - a.Rain) * f;
        double hour = seconds % 86400 / 3600d;
        double arc = (hour - profile.Sunrise) / (profile.Sunset - profile.Sunrise);
        double irradiance = arc is <= 0 or >= 1 ? 0 : Math.Sin(arc * Math.PI) * (1 - grey);
        return (irradiance, rain);
    }
}
