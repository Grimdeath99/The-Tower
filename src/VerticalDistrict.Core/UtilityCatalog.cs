using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Core;

/// <summary>Equipment throughput is expressed in the units on the card.
/// The room itself has no visitor capacity or sale price.</summary>
public sealed record UtilityDefinition(string Id, string Name, string Group, int Rank, int Width,
    long CostMinor, long UpkeepMinor, [property: JsonRequired] int Staff, [property: JsonRequired] int Draw,
    string Noise, string Role, string Capacity, string Connections, int Limit, int Storage, double Factor,
    [property: JsonRequired] bool Roof, [property: JsonRequired] bool Starter, string Sprite)
{
    [JsonIgnore] public int Height => 1;
    [JsonIgnore] public string PackId => Id.Replace('-', '_');
    [JsonIgnore] public int NoiseLevel => Noise switch { "Quiet" => 5, "Moderate" => 25, _ => 75 };
}

public static class UtilityCatalog
{
    public const int BayPixels = 40, FloorPixels = 48;
    public static IReadOnlyList<string> Groups { get; } =
        Array.AsReadOnly<string>(["Power", "Water", "Climate", "Telecom", "Waste", "Maintenance"]);
    public static IReadOnlyList<UtilityDefinition> All { get; } = Load();
    private static readonly Dictionary<string, UtilityDefinition> ById = All.ToDictionary(d => d.Id, StringComparer.Ordinal);
    public static UtilityDefinition? Find(string id) => ById.GetValueOrDefault(id.Replace('_', '-'));
    public static bool IsRoom(string id) => ById.ContainsKey(id);
    public static string? ResolvePackId(string id) => Find(id)?.Id;

    private sealed record Pack([property: JsonPropertyName("existing_rooms")] UtilityDefinition[] Existing,
        UtilityDefinition[] Rooms);

    private static IReadOnlyList<UtilityDefinition> Load()
    {
        using var file = typeof(UtilityCatalog).Assembly.GetManifestResourceStream("vd_utilities/catalogue.json")
            ?? throw new ContentValidationException("Missing Utilities catalogue.");
        var pack = JsonSerializer.Deserialize<Pack>(file, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        });
        if (pack is not { Existing.Length: 6, Rooms.Length: 24 } || pack.Existing.Any(d => d is not { Starter: true })
            || pack.Rooms.Any(d => d is not { Starter: false }))
            throw new ContentValidationException("Utilities require six starter rooms and 24 additions.");
        var all = pack.Existing.Concat(pack.Rooms).ToArray();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var d in all)
        {
            if (string.IsNullOrEmpty(d.Id) || !Regex.IsMatch(d.Id, "^[a-z][a-z0-9-]*$") || !ids.Add(d.Id)
                || !Groups.Contains(d.Group) || string.IsNullOrWhiteSpace(d.Name) || string.IsNullOrWhiteSpace(d.Role)
                || string.IsNullOrWhiteSpace(d.Capacity) || string.IsNullOrWhiteSpace(d.Connections)
                || d.Sprite != $"res://vd_utilities/sprites/{d.Id}.png")
                throw new ContentValidationException($"Invalid or duplicate Utilities definition '{d.Id}'.");
            if (d.Width is < 2 or > 6 || d.Rank is < 1 or > 7 || d.Starter && (d.Rank != 1 || d.Width != 4)
                || d.CostMinor <= 0 || d.UpkeepMinor <= 0 || d.Staff is < 0 or > 20 || d.Draw < 0
                || d.Limit <= 0 || d.Storage < 0 || d.Factor is < 0 or > 1 || d.Noise is not ("Quiet" or "Moderate" or "High"))
                throw new ContentValidationException($"{d.Id}: invalid equipment dimensions, price, crew or capacity.");
        }
        if (Groups.Any(group => pack.Existing.Count(d => d.Group == group) != 1 || pack.Rooms.Count(d => d.Group == group) != 4))
            throw new ContentValidationException("Each utility system needs one starter and four upgrades.");
        return Array.AsReadOnly(all);
    }

    internal static FacilityDefinition Facility(UtilityDefinition d)
    {
        string tint = d.Group switch
        {
            "Power" => "#F2C866", "Water" => "#65BCF8", "Climate" => "#63D9CD",
            "Telecom" => "#BFACFA", "Waste" => "#99CB75", _ => "#EDB96D"
        };
        return new(d.Id, d.Name, "Utilities", d.Width, d.Height, d.CostMinor, d.Rank, tint, d.Role,
            new("Utility", "Prototype", d.UpkeepMinor, 0, d.Staff, Array.AsReadOnly<string>(d.Draw > 0 ? ["Power"] : []),
                "0:00-24:00", d.Connections, d.NoiseLevel, "Equipment upkeep excludes wages, energy, fuel and supplies."),
            new("Vertical District Utilities", "Utilities catalogue", "Original pixel interiors"), Utility: d);
    }

    internal static BusinessRule Rule(UtilityDefinition d) =>
        new(d.Id, "Utility", 0, 0, d.UpkeepMinor, 5500, d.Staff, 0, 24, 60, 600, 1, 240);
}
