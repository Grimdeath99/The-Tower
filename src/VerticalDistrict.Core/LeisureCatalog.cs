using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Core;

/// <summary>One ticketed venue and its default operating day. Only the base level has a public door.</summary>
public sealed record LeisureVenue(string Id, string Name, string Group, int Rank, int Width, int Height,
    int Capacity, int Staff, int OpenHour, int CloseHour, [property: JsonRequired] bool Scheduled,
    int MinimumGuests, int VisitMinutes, int ResetMinutes, long PriceMinor, long CostMinor,
    long UpkeepMinor, [property: JsonRequired] int Noise, string Description)
{
    // Keep imported identifiers separate from the tower's saved room IDs. The single-level
    // Screening Room already owns "cinema" and has different hours, prices and film controls.
    [JsonIgnore] public string PackId => Id == "multiplex-cinema" ? "cinema" : Id.Replace('-', '_');
}

/// <summary>The shipped resource is also the source for tools, tests and headless simulation.</summary>
public static class LeisureCatalog
{
    internal const int LegacyCinemaCapacity = 10;
    internal static int MaximumCapacity(string id) => id == "multiplex-cinema" ? 230 : 200;

    // Both earlier footprints used the original ten-seat schedule. This exact text and
    // capacity participate in their catalogue and operating rule fingerprints.
    internal static LeisureVenue EarlierCinema(LeisureVenue venue, bool expanded)
        => venue with
        {
            Width = expanded ? venue.Width : ConstructionWorld.LegacyCinemaWidth,
            Height = expanded ? venue.Height : ConstructionWorld.LegacyCinemaHeight,
            Capacity = LegacyCinemaCapacity,
            Description = "Ten seats fill when the feature starts. Plan for a crowd when the film ends."
        };

    public const int BayPixels = 40, FloorPixels = 48;
    public static IReadOnlyList<string> Groups { get; } =
        Array.AsReadOnly<string>(["Fitness", "Games", "Shows", "Attractions"]);
    public static IReadOnlyList<LeisureVenue> Venues { get; } = Load();
    private static readonly Dictionary<string, LeisureVenue> ById = Venues.ToDictionary(v => v.Id, StringComparer.Ordinal);
    private static readonly Dictionary<string, string> Aliases = Venues.ToDictionary(v => v.PackId, v => v.Id, StringComparer.Ordinal);

    public static LeisureVenue? Find(string id) => ById.GetValueOrDefault(id);
    public static bool IsVenue(string id) => ById.ContainsKey(id);
    public static string? ResolvePackId(string id) => Aliases.GetValueOrDefault(id) ?? Find(id)?.Id;

    private static IReadOnlyList<LeisureVenue> Load()
    {
        // Embed the JSON once so the Windows export and the simulator read the same bytes,
        // with no dependency on Godot, the working directory or a second registration pass.
        using var stream = typeof(LeisureCatalog).Assembly.GetManifestResourceStream("vd_leisure/catalogue.json")
            ?? throw new ContentValidationException("Missing Leisure catalogue.");
        var rows = JsonSerializer.Deserialize<LeisureVenue[]>(stream, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        }) ?? throw new ContentValidationException("Missing Leisure definitions.");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var v in rows)
        {
            if (v == null || string.IsNullOrEmpty(v.Id) || !Regex.IsMatch(v.Id, "^[a-z][a-z0-9-]*$")
                || !ids.Add(v.Id) || string.IsNullOrWhiteSpace(v.Name) || string.IsNullOrWhiteSpace(v.Description)
                || !Groups.Contains(v.Group) || v.Rank is < 1 or > 7 || v.Width is < 1 or > ConstructionWorld.MaximumSiteWidth
                || v.Height is < 1 or > 3 || v.Noise is < 0 or > 100)
                throw new ContentValidationException($"Invalid or duplicate Leisure venue '{v?.Id}'.");
            if (v.Capacity < 1 || v.Capacity > MaximumCapacity(v.Id) || v.Staff is < 1 or > 20 || v.MinimumGuests < 1 || v.MinimumGuests > v.Capacity
                || !v.Scheduled && v.MinimumGuests != 1 || v.VisitMinutes is < 1 or > 1440 || v.ResetMinutes is < 1 or > 60
                || v.OpenHour is < 0 or > 23 || v.CloseHour is < 1 or > 24
                || v.VisitMinutes + (v.Scheduled ? 15 : 0) > (v.CloseHour - v.OpenHour) * 60
                || v.PriceMinor <= 0 || v.CostMinor <= 0 || v.UpkeepMinor <= 0)
                throw new ContentValidationException($"{v.Id}: invalid capacity, hours, session policy or price.");
        }
        if (Groups.Any(group => !rows.Any(v => v.Group == group)))
            throw new ContentValidationException("Every Leisure section needs a venue.");
        return Array.AsReadOnly(rows);
    }

    internal static FacilityDefinition Facility(LeisureVenue v)
    {
        var tint = v.Group switch
        {
            "Fitness" => "#58D7B5", "Games" => "#64BFFF", "Shows" => "#E78FAE", _ => "#F2BB64"
        };
        return new(v.Id, v.Name, "Leisure", v.Width, v.Height, v.CostMinor, v.Rank, tint, v.Description,
            new("Leisure", "Prototype", v.UpkeepMinor, v.Capacity, v.Staff,
                Array.AsReadOnly<string>(["Power", "Water"]), $"{v.OpenHour:00}:00-{v.CloseHour:00}:00",
                "Two-way route from a ground lobby to the base entrance", v.Noise,
                v.Scheduled ? "Charge per guest when the session starts." : "Charge once at the start of the visit."),
            new("Vertical District Leisure", "Leisure catalogue", "Original pixel interiors"), Leisure: v);
    }

    internal static BusinessRule Rule(LeisureVenue v) =>
        new(v.Id, "Leisure", v.Capacity, v.PriceMinor, v.UpkeepMinor, 6000, v.Staff, v.OpenHour, v.CloseHour,
            v.VisitMinutes * 60, (v.VisitMinutes + v.ResetMinutes) * 60, 1, v.ResetMinutes * 60);
}
