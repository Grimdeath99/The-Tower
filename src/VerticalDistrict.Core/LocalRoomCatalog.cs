using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Core;

/// <summary>One design has a permanent identity and origin, even when built in a different city.</summary>
public sealed record LocalRoom(
    string Id, string Name, string OriginId, string Origin, string Country, string Role, string Collection,
    bool Worldwide, string Description, int Rank, int Width, int Capacity, long CostMinor, long UpkeepMinor,
    long PriceMinor, string Hours, string Peak, int PeakPercent, int Demand)
{
    [JsonIgnore] public bool IsNew => Collection == "New";
    public int RequiredRank(string locationId) =>
        Country == LocalRoomCatalog.CountryFor(locationId) ? Rank : LocalRoomCatalog.ImportRank;

    public bool CanBuild(string locationId, int rank) =>
        Country == LocalRoomCatalog.CountryFor(locationId) ? rank >= Rank :
        Worldwide && rank >= LocalRoomCatalog.ImportRank && LocalRoomCatalog.CountryFor(locationId).Length > 0;

    [JsonIgnore] public int OpenMinute { get; } = MinuteOfDay(Hours, false);
    [JsonIgnore] public int CloseMinute { get; } = MinuteOfDay(Hours, true);
    [JsonIgnore] public int PeakStart { get; } = MinuteOfDay(Peak, false);
    [JsonIgnore] public int PeakEnd { get; } = MinuteOfDay(Peak, true);
    [JsonIgnore] public bool HasVisitors => PeakStart >= 0;

    private static int MinuteOfDay(string range, bool end)
    {
        if (range == "24 h") return end ? 1440 : 0;
        if (range == "—") return -1;
        if (range is not { Length: 11 } || range[5] != '–' ||
            !TimeOnly.TryParseExact(range.AsSpan(end ? 6 : 0, 5), "HH:mm", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var time))
            throw new ContentValidationException($"Invalid local room schedule '{range}'.");
        return time.Hour * 60 + time.Minute;
    }

    private static int Elapsed(int start, int minute) => (minute + 1440 - start) % 1440;
    private int Duration => CloseMinute == 1440 ? 1440 : Elapsed(OpenMinute, CloseMinute);
    public bool IsOpen(int minute) => Elapsed(OpenMinute, minute) < Duration;

    // Each trading day gets exactly Demand requests. Carry the fractional peak
    // share across openings so that, for example, 60% of 48 averages 28.8.
    public int ScheduledVisits(int minute, long roomId, long openingDay = 1)
    {
        if (!HasVisitors || !IsOpen(minute)) return 0;
        int offset = Elapsed(OpenMinute, minute);
        int peakStart = Elapsed(OpenMinute, PeakStart);
        int peakLength = Elapsed(PeakStart, PeakEnd);
        int inPeak = Elapsed(PeakStart, minute);
        bool busy = inPeak < peakLength;
        int hundredths = Demand * PeakPercent;
        int priorDays = (int)((openingDay % 100 + 99) % 100);
        int carry = (priorDays * hundredths + 50) % 100;
        int atPeak = (hundredths + carry) / 100;
        int count = busy ? atPeak : Demand - atPeak;
        int length = busy ? peakLength : Duration - peakLength;
        // Outside the peak, distribute visitors along the remaining open
        // minutes, skipping the busy interval. A 24-hour venue can peak across midnight.
        int slot = busy ? inPeak : Duration == 1440 ? Elapsed(PeakEnd, minute)
            : offset < peakStart ? offset : offset - peakLength;
        int phase = (int)(roomId % length * 113 % length);
        return ((slot + 1) * count + phase) / length - (slot * count + phase) / length;
    }

    internal void Validate()
    {
        if (string.IsNullOrWhiteSpace(Name) || !Id.StartsWith($"local-{OriginId}-", StringComparison.Ordinal)
            || Width is < 4 or > 8 || Rank is < 1 or > 7 || Capacity is < 1 or > 200 || CostMinor <= 0
            || Collection is not ("Original" or "Second" or "New") || string.IsNullOrWhiteSpace(Description)
            || UpkeepMinor <= 0 || PriceMinor < 0 || (PriceMinor == 0) != (Role is "Service" or "Decor room")
            || Demand is < 1 or > 1440 || Duration == 0
            || HasVisitors != (Role is not ("Office" or "Hotel" or "Residential"))
            || !HasVisitors && (Demand > 30 || PeakPercent != 0)
            || HasVisitors && PeakPercent is < 1 or > 99
            || HasVisitors && (Peak == "24 h" || PeakStart == PeakEnd ||
                Duration != 1440 && Elapsed(OpenMinute, PeakStart) + Elapsed(PeakStart, PeakEnd) > Duration))
            throw new ContentValidationException($"Invalid local room or schedule for {Name}.");
    }

    private (string Category, string Model, string Color, int Staff, int Minutes) Profile => Role switch
    {
        "Office" => ("Workplaces", "Office", "#5A88B3", 0, 540),
        "Shop" => ("Shopping", "Shop", "#DC985A", 1, 15),
        "Café" => ("Food", "Food", "#BB775A", 1, 15),
        "Restaurant" => ("Food", "Food", "#CF7550", 2, 30),
        "Leisure" => ("Entertainment", "LocalLeisure", "#9569AA", 1, 45),
        "Service" => ("Services", "Public", "#539998", 1, 10),
        "Hotel" => ("Hospitality", "Hotel", "#8975AB", 0, 1440),
        "Residential" => ("Homes", "Home", "#659979", 0, 780),
        "Decor room" => ("Decor", "Public", "#71A66B", 0, 15),
        _ => throw new ContentValidationException($"Unknown local room type '{Role}'.")
    };

    internal BusinessRule Rule()
    {
        var p = Profile;
        // Generic reporting uses enclosing hours. The simulation uses IsOpen at minute precision.
        int opens = Role == "Hotel" ? 15 : OpenMinute / 60;
        int closes = CloseMinute <= OpenMinute ? 24 : (CloseMinute + 59) / 60;
        return new(Id, p.Model, Capacity, PriceMinor, UpkeepMinor, p.Staff == 0 ? 0 : 4500, p.Staff,
            opens, closes, p.Minutes * 60, Role == "Hotel" ? 1800 : 86400, HasVisitors ? 1 : Demand,
            Role == "Restaurant" ? 180 : 90);
    }

    internal FacilityDefinition Facility()
    {
        var p = Profile;
        var business = Rule();
        bool cafe = Role == "Café";
        string notes = Role switch
        {
            "Hotel" => $"{Demand} nights · check-in 15:00 · checkout 11:00",
            "Office" or "Residential" => $"{Demand}-day lease",
            _ => $"{Demand} visits per day · peak {Peak}"
        };
        var operations = new PlannedOperations(p.Model, "Prototype", business.UpkeepMinor, Capacity, p.Staff,
            Array.AsReadOnly(new[] { "Power", "Water" }), Hours, "Two-way public route",
            Role == "Leisure" ? 45 : HasVisitors ? 25 : 10, notes);
        ShopProfile? shop = Role == "Shop" ? new("Gifts & Lifestyle", "Gifts",
            PriceMinor >= 2500 ? "Premium" : "Standard", ["Tourist", "Resident"], Id, "gifts", 60, 12, 90, 40) : null;
        DiningProfile? dining = p.Model == "Food" ? new(cafe ? "Cafés & Coffee Shops" : "Restaurants",
            cafe ? "Mixed" : "Table", cafe ? Capacity - 2 : Capacity, cafe ? 40 : 30, cafe ? 15 : 30,
            cafe ? "Drink" : "Meal", [Id + "-1", Id + "-2"], ["Worker", "Tourist"]) : null;
        ResidentialProfile? home = null;
        if (Role == "Residential")
        {
            string beds = Capacity switch { 1 => "S", 2 => "D", 3 => "SD", 4 => "DD", 5 => "SDD",
                _ => throw new ContentValidationException($"Invalid household capacity for {Id}.") };
            home = new(["KL".PadRight(Width - beds.Length, 'P') + beds], ["quiet", "access"]);
            home.Validate(Id, Width, 1, Capacity);
        }
        return new(Id, Name, p.Category, Width, 1, CostMinor, Rank, p.Color,
            $"{Role} from {Origin}, {Country}. {notes}.", operations,
            new("Vertical District country room guide", "Local operating costs are adjustable", "Original pixel art"),
            shop, dining, home, Local: this);
    }

    internal IEnumerable<ProductRule> Products()
    {
        const string source = "Vertical District country room guide";
        if (Role == "Shop") yield return new(Id, "Shop", Name, "Gifts & Lifestyle", 100, 100, 100, 100, source);
        if (Role is "Café" or "Restaurant")
        {
            yield return new(Id + "-1", "Food", Name + " · signature", Role, 100, 100, 100, 100, source, Id);
            yield return new(Id + "-2", "Food", Name + " · set", Role, 140, 125, 90, 120, source, Id);
        }
    }
}

public static class LocalRoomCatalog
{
    public const int ImportRank = 6;
    public static IReadOnlyList<LocalRoom> All { get; } = Load();
    private static readonly Dictionary<string, LocalRoom> ById = All.ToDictionary(d => d.Id, StringComparer.Ordinal);
    private static readonly Dictionary<string, string> Countries = All.GroupBy(d => d.OriginId)
        .ToDictionary(g => g.Key, g => g.Select(r => r.Country).Distinct().Single(), StringComparer.Ordinal);

    public static LocalRoom? Find(string id) => ById.GetValueOrDefault(id);
    public static string CountryFor(string locationId) => Countries.GetValueOrDefault(locationId, "");
    public static IEnumerable<LocalRoom> ForLocation(string locationId)
    {
        string country = CountryFor(locationId);
        return All.Where(d => d.Country == country).OrderByDescending(d => d.OriginId == locationId);
    }

    public static IEnumerable<LocalRoom> ImportsFor(string locationId)
    {
        string country = CountryFor(locationId);
        return country.Length == 0 ? [] : All.Where(r => r.Worldwide && r.Country != country)
            .OrderBy(r => r.Country, StringComparer.Ordinal).ThenBy(r => r.Origin, StringComparer.Ordinal);
    }

    private static IReadOnlyList<LocalRoom> Load()
    {
        using var stream = typeof(LocalRoomCatalog).Assembly.GetManifestResourceStream("VerticalDistrict.LocalRooms.json")
            ?? throw new ContentValidationException("Missing local room data.");
        var rooms = JsonSerializer.Deserialize<LocalRoom[]>(stream, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        }) ?? throw new ContentValidationException("Empty local room data.");
        foreach (var room in rooms) room.Validate();
        return Array.AsReadOnly(rooms);
    }
}
