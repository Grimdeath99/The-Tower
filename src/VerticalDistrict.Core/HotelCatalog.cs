using System.Text.Json;
using System.Text.Json.Serialization;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Core;

/// <summary>Design bays are furnishing guides. Width is the legal placement width in tower bays.</summary>
public sealed record HotelDesign(string Id, string Name, int Rank, int Width, string[] LevelsBottomFirst, string Group,
    string Beds, int Guests, int Build, int Upkeep, int Night, int CleanMinutes, int Staff, int Capacity, string Coverage,
    int Nights, string Description)
{
    private readonly string[] _levels = (string[])LevelsBottomFirst.Clone();
    public string[] LevelsBottomFirst => (string[])_levels.Clone();
    public int Height => _levels.Length;
    public bool IsService => Group == "Hotel Services";
    public bool IsSuite => Group == "Suites";
    public bool StepFree => Id == "hotel-step-free-double";
    public int BedCount => _levels.Sum(row => row.Sum(c => c switch { 'S' or 'D' or 'X' => 1, 'B' => 2, _ => 0 }));
    public string Model => !IsService ? "Hotel" : Id == "hotel-housekeeping" ? "Service" : "HotelService";
    // Existing Twin inventory retains the starting prices of the original three-bay product.
    private long Money(long basis, int percentage) => (basis * (Id == HotelRoomTypes.Twin ? 100 : percentage) + 50) / 100;
    public long CostMinor => Money(2_000_000,Build);
    public long UpkeepMinor => Money(3_500,Upkeep);
    public long PriceMinor => Money(20_000,Night);
    private int Open => !IsService ? 14 : Id == "hotel-breakfast" ? 6 : 0;
    private int Close => !IsService ? 23 : Id == "hotel-breakfast" ? 11 : 24;
    internal FacilityDefinition Facility => new(Id,Name,"Hospitality",Width,Height,CostMinor,Rank,
        IsService ? "#75BDC2" : IsSuite ? "#E3B76C" : "#839ABB", Description,
        new(Model,"Active",UpkeepMinor,Capacity,Staff,Array.AsReadOnly(new[] { "Power","Water" }),
            $"{Open:00}:00-{Close:00}:00", StepFree ? "Level path or accessible lift" : "Lobby access and a return route",
            Id == "hotel-laundry" ? 35 : 10,IsService ? Coverage : "Whole room per night"),
        new("Vertical District","Standard Double indices","Hotel pixel art"));
    internal BusinessRule Rule => new(Id,Model,Capacity,PriceMinor,UpkeepMinor,IsService ? 1_200 : 0,Staff,Open,Close,
        IsService ? 1800 : 86400,3600,Nights,180);

    internal void Validate()
    {
        if (Width < 1 || Rank is < 1 or > 7 || Height is < 1 or > 2 || Capacity < 1 ||
            _levels.Any(row => row.Length != _levels[0].Length || row.Any(c => !"SDXBHVLOAQYTKRPGIU-CJNZWE".Contains(c))) ||
            _levels.Any(row => row.Count(c => c == 'U') != Height-1 || row.IndexOf('U') != _levels[0].IndexOf('U')) ||
            _levels.Sum(row => row.Sum(c => c switch { 'S' => 1, 'B' or 'D' or 'X' => 2, _ => 0 })) != Guests ||
            (IsService ? Guests != 0 || Staff < 1 || PriceMinor != 0 : Guests != Capacity || CleanMinutes <= 0))
            throw new ContentValidationException($"Invalid hotel design {Id}.");
    }
}

public static class HotelCatalog
{
    public const string Sky = "hotel-seven-star-sky-suite";
    public static IReadOnlyList<HotelDesign> All { get; }
    private static readonly Dictionary<string, HotelDesign> ById;
    static HotelCatalog()
    {
        using var file = typeof(HotelCatalog).Assembly.GetManifestResourceStream("vd_hotel/catalogue.json")
            ?? throw new ContentValidationException("Missing hotel designs.");
        var designs = JsonSerializer.Deserialize<HotelDesign[]>(file, new JsonSerializerOptions
            { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow })!;
        foreach (var design in designs) design.Validate();
        All = Array.AsReadOnly(designs);
        ById = designs.ToDictionary(d => d.Id, StringComparer.Ordinal);
    }
    public static HotelDesign? Find(string? id) => id == null ? null : ById.GetValueOrDefault(id);
}
