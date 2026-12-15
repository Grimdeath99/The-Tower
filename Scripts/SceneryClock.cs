using Godot;
using System.Text.Json;

namespace VerticalDistrict.Game;

internal sealed record SceneryProfile(string Id, int Seed, string Sky, string Horizon, string Dawn,
    string Dusk, string Violet, string Sea, float Sunrise, float Sunset, float Water, bool Palms,
    float Clouds, float Traffic, float Lights, float Trees, bool Birds, bool Heat, float Wind,
    string[] Weather, int WeatherHours, float Transition, float[] DepthX, float[] DepthY,
    int FramingHeight, int Fleet, bool KeepLeft, float Crossing, int[]? Bridge = null, int Headroom = 0)
{
    internal Color Zenith { get; } = new(Sky);
    internal Color Distance { get; } = new(Horizon);
    internal Color SunriseTint { get; } = new(Dawn);
    internal Color SunsetTint { get; } = new(Dusk);
    internal Color VioletTint { get; } = new(Violet);
    internal Color SeaTint { get; } = new(Sea);

    // Times around sunrise and sunset are relative to the location's artistic schedule.
    internal float TimeOf(DaylightKey key) => key.Name switch
    {
        "predawn" or "sunrise" or "morning" => Sunrise + key.Hour,
        "afternoon" or "sunset" or "twilight" or "night" => Sunset + key.Hour,
        _ => key.Hour
    };
}

internal readonly record struct DaylightKey(string Name, float Hour, float Day, float Glow, float Cloud,
    float Haze, float Windows, float Street, float Signs, float Reflection, float Sun, float Moon, float Stars);

internal readonly record struct SceneryFrame(Color Top, Color Horizon, Color Clouds, Color Water,
    Vector4 Light, Vector4 Celestial, Vector4 Atmosphere, Vector4 Climate, Vector4 Drift, Vector4 Phase);

internal sealed record SceneryCatalog(int Version, DaylightKey[] Phases, SceneryProfile[] Profiles)
{
    private static readonly string[] Order =
        ["midnight","predawn","sunrise","morning","midday","afternoon","sunset","twilight","night"];

    internal static SceneryCatalog Load()
    {
        var file = Godot.FileAccess.GetFileAsString("res://Data/backgrounds.json");
        var data = JsonSerializer.Deserialize<SceneryCatalog>(file, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (data == null || data.Version != 1 || !data.Phases.Select(k => k.Name).SequenceEqual(Order) ||
            data.Profiles.Select(p => p.Id).Distinct().Count() != data.Profiles.Length)
            throw new InvalidDataException("Invalid background catalogue or clock keys.");
        foreach (var p in data.Profiles)
        {
            float last = -1;
            foreach (var key in data.Phases)
            {
                float hour = p.TimeOf(key);
                if (hour <= last || hour < 0 || hour >= 24 || key.Name == "midnight" && hour != 0)
                    throw new InvalidDataException("Unordered daylight schedule for " + p.Id);
                last = hour;
            }
            if (p.Weather.Length == 0 || p.WeatherHours is < 1 or > 24 || p.Transition is <= 0 or > 1 ||
                p.Headroom is < 0 or > 48 || p.FramingHeight is < 1 or > 454 || p.Fleet is < 0 or > 16 || p.Crossing is < 0 or > 1 || p.Crossing > 0 && p.Water < 24 ||
                p.Bridge is { Length: not 3 } || p.DepthX.Length != 4 || p.DepthY.Length != 4 || p.Wind is <= 0 or > 100 || p.Trees <= 0 || p.Water is < 0 or > 120 ||
                p.Weather.Any(name => !Weather.ContainsKey(name)))
                throw new InvalidDataException("Invalid scenery parameters for " + p.Id);
        }
        return data;
    }

    // Coverage, overcast, light rain, ground mist. These values never feed back into gameplay.
    private static readonly Dictionary<string,Vector4> Weather = new()
    {
        ["Clear"] = new(.35f,0,0,0), ["Partly"] = new(.82f,.06f,0,.03f),
        ["Overcast"] = new(1,.75f,0,.24f), ["Rain"] = new(1,.8f,1,.27f),
        ["Haze"] = new(.6f,.23f,0,.82f)
    };

    internal static int Seed(SceneryProfile profile,string site)
    {
        int seed = profile.Seed;
        foreach (char c in site) seed = (seed * 31 + c) % 65521;
        return seed;
    }

    private static Vector4 Forecast(SceneryProfile p, int seed, long cell)
    {
        // A counter hash avoids storing or advancing any RNG, even after skipped days.
        uint x = unchecked((uint)(cell + seed * 101L));
        x ^= x >> 16; x = unchecked(x * 0x7feb352du);
        x ^= x >> 15; x = unchecked(x * 0x846ca68bu);
        x ^= x >> 16;
        return Weather[p.Weather[x % p.Weather.Length]];
    }

    internal static Vector4 Conditions(SceneryProfile p,int seed,long seconds)
    {
        int span = p.WeatherHours * 3600;
        long cell = seconds / span;
        float blend = Mathf.SmoothStep(1-p.Transition,1,(seconds % span)/(float)span);
        return Forecast(p,seed,cell).Lerp(Forecast(p,seed,cell+1),blend);
    }

    private static float Cycle(long tick,int seconds) => (tick % seconds)/(float)seconds;

    internal SceneryFrame Sample(SceneryProfile p,int seed,long seconds,bool motion,bool weather)
    {
        float hour = seconds % 86400 / 3600f;
        int i = 0;
        while (i+1 < Phases.Length && p.TimeOf(Phases[i+1]) <= hour) i++;
        var a = Phases[i];
        var b = Phases[(i+1)%Phases.Length];
        float f = Mathf.SmoothStep(p.TimeOf(a),i+1==Phases.Length ? 24 : p.TimeOf(b),hour);
        float Mix(float from,float to) => Mathf.Lerp(from,to,f);
        float day = Mix(a.Day,b.Day), glow = Mix(a.Glow,b.Glow);
        var climate = weather ? Conditions(p,seed,seconds) : new Vector4(.62f,0,0,0);
        float grey = climate.Y;
        var warm = p.SunriseTint.Lerp(p.SunsetTint,Mathf.SmoothStep(10,15,hour));
        var top = new Color("091432").Lerp(p.Zenith,day).Lerp(p.VioletTint,glow*.42f);
        var lower = new Color("35446a").Lerp(p.Distance,day).Lerp(warm,glow);
        var skyGrey = new Color("29324e").Lerp(new Color("91aaba"),day);
        top = top.Lerp(skyGrey,grey*.88f);
        lower = lower.Lerp(skyGrey.Lightened(.18f),grey*.7f);
        var cloud = new Color("47527e").Lerp(Colors.White,Mix(a.Cloud,b.Cloud))
            .Lerp(warm.Lightened(.24f),glow*.77f).Lerp(skyGrey.Lightened(.12f),grey*.76f);
        var sea = new Color("102541").Lerp(p.SeaTint,day).Lerp(warm,glow*.22f).Lerp(skyGrey,grey*.4f);
        float sunArc = Mathf.Clamp((hour-p.Sunrise)/(p.Sunset-p.Sunrise),0,1);
        float moonArc = Mathf.Clamp((hour+(hour < 12 ? 24 : 0)-p.Sunset)/(24+p.Sunrise-p.Sunset),0,1);
        // Reduce each independent period before converting to float. Never reset motion at midnight.
        long t = motion ? seconds : 0;
        return new(top,lower,cloud,sea,
            new(Mix(a.Windows,b.Windows),Mix(a.Street,b.Street),Mix(a.Signs,b.Signs),Mix(a.Reflection,b.Reflection)),
            new(Mix(a.Sun,b.Sun),Mix(a.Moon,b.Moon),sunArc,moonArc),
            new(day,glow,Mix(a.Haze,b.Haze),Mix(a.Stars,b.Stars)),climate,
            new(Cycle(t,(int)(284000/p.Wind))*1536, Cycle(t,(int)(118000/p.Wind))*1536,
                Cycle(t,6400)*1536,Cycle(t,5100)*1536),
            new(Cycle(t,511)*Mathf.Tau,Cycle(t,1129)*Mathf.Tau,Cycle(t,263)*Mathf.Tau,Cycle(t,13640)));
    }
}
