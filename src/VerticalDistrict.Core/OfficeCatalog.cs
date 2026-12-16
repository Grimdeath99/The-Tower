using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Core;

/// <summary>Prices cover the entire suite. Capacity counts employees across all levels.</summary>
public sealed record OfficeDefinition(string Id, string PackId, string Name, string Group,
    int Rank, int Width, int Height, int Capacity, long CostMinor, long PriceMinor, long UpkeepMinor,
    int TermDays, int SearchHours, int OpenHour, int CloseHour, int WorkDays, string Description)
{
    [JsonIgnore]
    public string Hours => $"{OpenHour:00}:00–{CloseHour:00}:00 " +
        (WorkDays switch { 5 => "M–F", 6 => "M–Sa", _ => "Daily" });

    // Day 1 is Monday. The same schedule applies at every tower location.
    public bool WorksOn(int day) => WorksOn((long)day);
    public bool WorksOn(long day) => day >= 1 && (day - 1) % 7 < WorkDays;
}

public static class OfficeCatalog
{
    public const int BayPixels = 40, FloorPixels = 48;
    public static IReadOnlyList<string> Groups { get; } =
        Array.AsReadOnly<string>(["Large", "Duplex", "Corporate", "Headquarters"]);
    public static IReadOnlyList<OfficeDefinition> Rooms { get; } = Load();
    private static readonly Dictionary<string, OfficeDefinition> ById = Rooms.ToDictionary(d => d.Id, StringComparer.Ordinal);
    private static readonly Dictionary<string, string> Aliases = Rooms.ToDictionary(d => d.PackId, d => d.Id, StringComparer.Ordinal);

    public static OfficeDefinition? Find(string id) => ById.GetValueOrDefault(id);
    public static bool IsRoom(string id) => ById.ContainsKey(id);
    public static string? ResolvePackId(string id) => IsRoom(id) ? id : Aliases.GetValueOrDefault(id.Replace('-', '_'));

    private static IReadOnlyList<OfficeDefinition> Load()
    {
        using var stream = typeof(OfficeCatalog).Assembly.GetManifestResourceStream("vd_offices/catalogue.json")
            ?? throw new ContentValidationException("Missing office catalogue.");
        var rows = JsonSerializer.Deserialize<OfficeDefinition[]>(stream, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        }) ?? throw new ContentValidationException("Missing office definitions.");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var d in rows)
        {
            if (d == null || string.IsNullOrEmpty(d.PackId) || !Regex.IsMatch(d.PackId, "^[a-z][a-z0-9_]*$")
                || d.Id != "office-" + d.PackId.Replace('_', '-') || !ids.Add(d.Id)
                || string.IsNullOrWhiteSpace(d.Name) || string.IsNullOrWhiteSpace(d.Description))
                throw new ContentValidationException($"Invalid or duplicate office '{d?.Id}'.");
            if (d.Rank is < 1 or > 7 || d.Width is < 1 or > ConstructionWorld.MaximumSiteWidth
                || d.Height is < 1 or > 5 || d.Group != Groups[Math.Min(3, d.Height - 1)]
                || d.Capacity is < 1 or > 200 || d.CostMinor <= 0 || d.PriceMinor <= 0 || d.UpkeepMinor <= 0)
                throw new ContentValidationException($"{d.Id}: invalid group, dimensions, rank, capacity or cost.");
            if (d.TermDays is < 1 or > 365 || d.SearchHours is < 1 or > 8760
                || d.WorkDays is < 5 or > 7 || d.OpenHour is < 0 or > 23 || d.CloseHour > 24 || d.OpenHour >= d.CloseHour)
                throw new ContentValidationException($"{d.Id}: invalid lease, search time or working hours.");
        }
        return Array.AsReadOnly(rows);
    }

    internal static FacilityDefinition Facility(OfficeDefinition d)
    {
        var tint = d.Group switch
        {
            "Large" => "#70CADB", "Duplex" => "#819BEE", "Corporate" => "#A189E9", _ => "#E9B76A"
        };
        return new(d.Id, d.Name, "Workplaces", d.Width, d.Height, d.CostMinor, d.Rank, tint, d.Description,
            new("Office", "Prototype", d.UpkeepMinor, d.Capacity, 0,
                Array.AsReadOnly<string>(["Power", "Water"]), d.Hours,
                "Two-way public route from the ground lobby to every office floor", 10,
                "Daily rent for the entire suite. Signed terms stay fixed until renewal."),
            new("Vertical District Offices", "Office catalogue", "Original pixel interiors"), Office: d);
    }

    internal static BusinessRule Rule(OfficeDefinition d) =>
        new(d.Id, "Office", d.Capacity, d.PriceMinor, d.UpkeepMinor, 0, 0,
            d.OpenHour, d.CloseHour, (d.CloseHour - d.OpenHour) * 3600, 86400, 1, 180);
}
