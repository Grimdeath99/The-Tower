using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Core;

/// <summary>Capacity counts active places or work slots. Queued requests have a separate limit.</summary>
public sealed record ServiceDefinition(string Id, string Name, string Group, int Rank, int Width, int Height,
    int Capacity, [property: JsonRequired] int Staff, [property: JsonRequired] int OpenHour, int CloseHour,
    int VisitMinutes, int QueueLimit, [property: JsonRequired] long FeeMinor, long CostMinor, long UpkeepMinor,
    [property: JsonRequired] int Noise, string Description)
{
    [JsonIgnore] public bool IsOperations => Group == "Operations";
    [JsonIgnore] public bool IsLegacy => Id is "service-room" or "security-room";
    [JsonIgnore] public int InitialStaff => Id == "security-room" ? 1 : Staff;
    [JsonIgnore] public long PriceMinor => FeeMinor;
    [JsonIgnore] public string PackId => Id switch
    {
        "security-room" => "security_office",
        "service-room" => "janitor_station",
        _ => Id.Replace('-', '_')
    };
}

public static class ServiceCatalog
{
    public const int BayPixels = 40, FloorPixels = 48;
    public static IReadOnlyList<string> Groups { get; } =
        Array.AsReadOnly<string>(["Healthcare", "Education", "Convenience", "Operations"]);
    public static IReadOnlyList<ServiceDefinition> Rooms { get; } = Load();
    private static readonly Dictionary<string, ServiceDefinition> ById = Rooms.ToDictionary(d => d.Id, StringComparer.Ordinal);
    private static readonly Dictionary<string, string> Aliases = Rooms.ToDictionary(d => d.PackId, d => d.Id, StringComparer.Ordinal);

    // Hotel operations reuse the dispatch system without adding a second build card to Services.
    private static class HotelDepots
    {
        internal static readonly Dictionary<string, ServiceDefinition> Profiles = HotelCatalog.All
            .Where(d => d.Id is "hotel-housekeeping" or "hotel-laundry" or "hotel-pantry")
            .ToDictionary(d => d.Id, d => new ServiceDefinition(d.Id, d.Name, "Operations", d.Rank, d.Width, d.Height,
                d.Id == "hotel-housekeeping" ? 3 : 1, d.Staff, 0, 24,
                d.Id == "hotel-housekeeping" ? 25 : d.Id == "hotel-laundry" ? 5 : 1,
                40, 0, d.CostMinor, d.UpkeepMinor, 0, d.Coverage));
    }
    public static ServiceDefinition? Find(string id) => ById.GetValueOrDefault(id) ??
        (id is "hotel-housekeeping" or "hotel-laundry" or "hotel-pantry" ? HotelDepots.Profiles.GetValueOrDefault(id) : null);
    public static bool IsRoom(string id) => ById.ContainsKey(id);
    public static string? ResolvePackId(string id) => IsRoom(id) ? id : Aliases.GetValueOrDefault(id.Replace('-', '_'));

    private static IReadOnlyList<ServiceDefinition> Load()
    {
        using var stream = typeof(ServiceCatalog).Assembly.GetManifestResourceStream("vd_services/catalogue.json")
            ?? throw new ContentValidationException("Missing Services catalogue.");
        var rows = JsonSerializer.Deserialize<ServiceDefinition[]>(stream, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        }) ?? throw new ContentValidationException("Missing Services definitions.");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var d in rows)
        {
            if (d == null || string.IsNullOrEmpty(d.Id) || !Regex.IsMatch(d.Id, "^[a-z][a-z0-9-]*$")
                || !ids.Add(d.Id) || string.IsNullOrWhiteSpace(d.Name) || string.IsNullOrWhiteSpace(d.Description)
                || !Groups.Contains(d.Group) || d.Rank is < 1 or > 7 || d.Width is < 1 or > ConstructionWorld.MaximumSiteWidth
                || d.Height is < 1 or > 3 || d.Noise is < 0 or > 100)
                throw new ContentValidationException($"Invalid or duplicate Services facility '{d?.Id}'.");
            if (d.Capacity is < 1 or > 200 || d.Staff is < 0 or > 20 || (d.Staff == 0) != (d.Id == "parcel-lockers")
                || d.QueueLimit is < 1 or > 200 || d.VisitMinutes is < 1 or > 1440
                || d.OpenHour is < 0 or > 23 || d.CloseHour is < 1 or > 24 || d.VisitMinutes > (d.CloseHour - d.OpenHour) * 60
                || d.FeeMinor < 0 || d.CostMinor <= 0 || d.UpkeepMinor <= 0
                || d.IsOperations && (d.FeeMinor != 0 || d.Staff != d.Capacity + (d.Id == "tower-service-center" ? 1 : 0)))
                throw new ContentValidationException($"{d.Id}: invalid service hours, staffing, line limit, capacity or fee.");
        }
        return Array.AsReadOnly(rows);
    }

    internal static FacilityDefinition Facility(ServiceDefinition d)
    {
        var tint = d.Group switch
        {
            "Healthcare" => "#60DED0", "Education" => "#B197FF", "Convenience" => "#7AC7F6", _ => "#EDB96D"
        };
        return new(d.Id, d.Name, "Services", d.Width, d.Height, d.CostMinor, d.Rank, tint, d.Description,
            new(d.IsOperations ? "Operations" : "PublicService", "Prototype", d.UpkeepMinor, d.Capacity, d.Staff,
                Array.AsReadOnly<string>(["Power", "Water"]), $"{d.OpenHour:00}:00-{d.CloseHour:00}:00",
                "Two-way route from a ground lobby to the base entrance", d.Noise,
                d.IsOperations ? "Internal work has no visitor fee." : "Charge once when paid service finishes."),
            new("Vertical District Services", "Services catalogue", "Original pixel interiors"), Service: d);
    }

    internal static BusinessRule Rule(ServiceDefinition d) =>
        new(d.Id, d.IsOperations ? "Operations" : "PublicService", d.Capacity, d.FeeMinor, d.UpkeepMinor, 6000,
            d.Staff, d.OpenHour, d.CloseHour, d.VisitMinutes * 60, 600, 1, d.VisitMinutes * 60);
}
