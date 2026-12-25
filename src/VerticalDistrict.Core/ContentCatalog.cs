using System.Collections.ObjectModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace VerticalDistrict.Core;

/// <summary>Immutable facility definitions; runtime balance is loaded separately by SimulationRules.</summary>
public sealed record FacilityDefinition(
    string Id, string Name, string Category, int Width, int Height,
    long CostMinor, int MinimumRank, string ColorHex, string Description,
    PlannedOperations Operations, ContentProvenance Provenance,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ShopProfile? Shop = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DiningProfile? Dining = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ResidentialProfile? Residential = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] LeisureVenue? Leisure = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ServiceDefinition? Service = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] OfficeDefinition? Office = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] UtilityDefinition? Utility = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] LocalRoom? Local = null)
{
    internal bool RequiresConnectedSite(bool legacySubway = false) =>
        Office != null || Leisure != null || Service is { IsLegacy: false } || Id == "subway" && !legacySubway ||
        DecorCatalog.IsSmallRoom(Id) || Local != null;

    internal bool RequiresReturnRoute(RoomInstance room) => Residential != null || RequiresConnectedSite(room.LegacySubway);
}

/// <summary>One furnishing per bay. Level zero contains the only public entrance.</summary>
public sealed record ResidentialProfile(string[] LevelsBottomFirst, string[] Preferences)
{
    private readonly string[] _levels = LevelsBottomFirst?.ToArray() ?? [];
    private readonly string[] _preferences = Preferences?.ToArray() ?? [];
    public string[] LevelsBottomFirst => (string[])_levels.Clone();
    public string[] Preferences => (string[])_preferences.Clone();
    [JsonIgnore] public int Bays => _levels.FirstOrDefault()?.Length ?? 0;
    public string Level(int floor) => _levels[floor];
    public bool Prefers(string feature) => _preferences.Contains(feature, StringComparer.Ordinal);

    internal void Validate(string id, int width, int height, int capacity)
    {
        if (height is not (1 or 2) || _levels.Length != height
            || _levels.Any(row => row == null || row.Length != width || row.Any(c => !"KXHDLTSBORYPMAWUIFG".Contains(c))))
            throw new ContentValidationException($"{id}: invalid residential furnishings or footprint.");
        if (_levels.Any(row => row.Count(c => c == 'U') != height - 1 || row.IndexOf('U') != _levels[0].IndexOf('U')))
            throw new ContentValidationException($"{id}: provide exactly one aligned private stair for a duplex.");
        if (_levels.Sum(row => row.Sum(c => c switch { 'D' or 'B' => 2, 'S' or 'X' => 1, _ => 0 })) != capacity)
            throw new ContentValidationException($"{id}: sleeping places must match resident capacity.");
        if (_preferences.Any(string.IsNullOrWhiteSpace) || _preferences.Distinct().Count() != _preferences.Length)
            throw new ContentValidationException($"{id}: residential preferences must be unique, nonempty names.");
    }
}

/// <summary>One kitchen and its ordered menu. Seat holds never borrow pickup capacity.</summary>
public sealed record DiningProfile(
    string Group, string Mode, [property: JsonRequired] int Seats, int PrepPerHour,
    [property: JsonRequired] int CycleMinutes, string Need, string[] Products, string[] Tags)
{
    private readonly string[] _products = Products?.ToArray() ?? [];
    private readonly string[] _tags = Tags?.ToArray() ?? [];
    public string[] Products => (string[])_products.Clone();
    public string[] Tags => (string[])_tags.Clone();
    public bool HasTag(string tag) => _tags.Contains(tag, StringComparer.OrdinalIgnoreCase);
}

/// <summary>Shared merchandise preferences and service policy. Room edits never change these defaults.</summary>
public sealed record ShopProfile(
    string Group, string Need, string Basket, string[] Tags, string LocalizationKey, string Icon,
    [property: JsonRequired] int BrowseSeconds, int CooldownHours, int AppealPercent, int GoodsPercent)
{
    private readonly string[] _tags = Tags?.ToArray() ?? [];
    public string[] Tags => (string[])_tags.Clone();
    public bool HasTag(string tag) => _tags.Contains(tag, StringComparer.OrdinalIgnoreCase);
}

public sealed record PlannedOperations(
    string Model, string Status, long DailyUpkeepMinor, int Capacity, int StaffRequired,
    IReadOnlyList<string> Utilities, string OpeningHours, string AccessRule,
    int Noise, string PricingNotes);

public sealed record ContentProvenance(string Source, string TuningStatus, string VisualStatus);
public sealed record RankDefinition(int Rank, string Name, int AboveGroundFloorCap, string Provenance);
/// <summary>Variants share the lobby facility's operating rule, rank and street access on G.</summary>
public sealed record LobbyVariant(string Id, string Name, int Height, long CostPerBayMinor, string VisualId);

public sealed record SkyRates(long LobbyBayMinor = 150_000, long BridgeBayMinor = 300_000,
    long ConnectionMinor = 400_000, int RefundPercent = 50, int LobbyWorkTicks = 60, int BridgeWorkTicks = 45);

public sealed class ContentValidationException(string message) : ArgumentException(message);

public sealed class ContentCatalog
{
    private readonly IReadOnlyDictionary<string, FacilityDefinition> _byId;
    public int SchemaVersion { get; }
    public string CurrencyCode { get; }
    public int MinorUnitsPerMajor { get; }
    public long FloorConstructionCostMinor { get; }
    public SkyRates SkyRates { get; }
    public IReadOnlyList<FacilityDefinition> Definitions { get; }
    public IReadOnlyList<RankDefinition> Ranks { get; }
    public IReadOnlyList<LobbyVariant> LobbyVariants { get; }

    private ContentCatalog(CatalogData data, FacilityDefinition[] facilities, RankDefinition[] ranks, LobbyVariant[] variants)
    {
        SchemaVersion = data.SchemaVersion;
        CurrencyCode = data.CurrencyCode!;
        MinorUnitsPerMajor = data.MinorUnitsPerMajor;
        FloorConstructionCostMinor = data.FloorConstructionCostMinor;
        SkyRates = data.SkyRates ?? new();
        Definitions = Array.AsReadOnly(facilities);
        Ranks = Array.AsReadOnly(ranks);
        LobbyVariants = Array.AsReadOnly(variants);
        _byId = new ReadOnlyDictionary<string, FacilityDefinition>(facilities.ToDictionary(x => x.Id, StringComparer.Ordinal));
    }

    public FacilityDefinition Get(string id) => _byId.TryGetValue(id, out var definition)
        ? definition : throw new KeyNotFoundException($"Unknown facility '{id}'.");

    public bool TryGet(string id, out FacilityDefinition? definition) => _byId.TryGetValue(id, out definition);

    public LobbyVariant GetLobby(int height) => height is >= 1 and <= 3
        ? LobbyVariants[height - 1] : throw new ArgumentOutOfRangeException(nameof(height), "Choose a 1, 2 or 3 floor lobby.");

    public RankDefinition GetRank(int rank) => rank is >= 1 and <= 7
        ? Ranks[rank - 1] : throw new ArgumentOutOfRangeException(nameof(rank), "Rank must be between 1 and 7.");

    internal static bool IsSupportedOperatingModel(string? model) => model is
        "Office" or "Home" or "Hotel" or "Food" or "Shop" or "Cinema" or "Event" or "Leisure" or "LocalLeisure" or "Condo"
        or "HotelService" or "Advertising" or "Parking" or "Service" or "Utility" or "Security" or "Public" or "Terminal"
        or "PublicService" or "Operations";

    internal static bool RequiresOccupantCapacity(string? model) => model is
        "Office" or "Home" or "Hotel" or "Food" or "Shop" or "Cinema" or "Event" or "Leisure" or "LocalLeisure" or "Condo" or "Parking" or "Terminal"
        or "PublicService" or "Operations";

    public static ContentCatalog Load(string json)
    {
        CatalogData data;
        try
        {
            data = JsonSerializer.Deserialize<CatalogData>(json, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
            }) ?? throw new ContentValidationException("The content catalog is empty.");
        }
        catch (JsonException error)
        {
            throw new ContentValidationException($"Invalid content JSON: {error.Message}");
        }

        Require(data.SchemaVersion == 1, "Unsupported catalog schema version; expected 1.");
        Require(data.CurrencyCode is not null && Regex.IsMatch(data.CurrencyCode, "^[A-Z]{3}$"), "Currency code must contain three uppercase letters.");
        Require(data.MinorUnitsPerMajor == 100, "This construction catalog uses 100 minor units per currency unit.");
        Require(data.FloorConstructionCostMinor is > 0 and <= long.MaxValue / (ConstructionWorld.MaximumSiteWidth / ConstructionWorld.LegacyWidth),
            "Floor construction cost must be positive and fit the accounting range.");
        if (data.SkyRates is { } rates)
        {
            Require(rates.LobbyBayMinor is > 0 and <= long.MaxValue / (3 * ConstructionWorld.MaximumSiteWidth)
                    && rates.BridgeBayMinor > 0 && rates.ConnectionMinor >= 0
                    && rates.BridgeBayMinor <= (long.MaxValue - rates.ConnectionMinor) / ConstructionWorld.MaximumSiteWidth,
                "Sky construction rates must fit the largest legal footprint.");
            Require(rates.RefundPercent is >= 0 and <= 100 && rates.LobbyWorkTicks >= 0 && rates.BridgeWorkTicks >= 0,
                "Use 0–100 percent salvage and nonnegative Sky Lobby and Skybridge construction times.");
        }
        Require(data.Ranks is { Length: 7 }, "Exactly seven rank definitions are required.");
        var ranks = data.Ranks!.Select(r => r ?? throw new ContentValidationException("A rank definition is null."))
            .OrderBy(r => r.Rank).ToArray();
        for (var i = 0; i < ranks.Length; i++)
        {
            var rank = ranks[i];
            Require(rank.Rank == i + 1, "Rank IDs must be unique and cover 1 through 7.");
            Require(!string.IsNullOrWhiteSpace(rank.Name) && !string.IsNullOrWhiteSpace(rank.Provenance), "Ranks require a name and provenance.");
            Require(rank.AboveGroundFloorCap is >= 1 and <= 250, "Rank floor caps must be between 1 and 250, including ground.");
            Require(i == 0 || rank.AboveGroundFloorCap >= ranks[i - 1].AboveGroundFloorCap, "Rank floor caps must not decrease.");
            Require(rank.Rank < 5 || rank.AboveGroundFloorCap == 250, "Rank 5 and later must unlock all 250 above-ground floors.");
        }

        Require(data.Facilities is { Length: > 0 }, "At least one facility definition is required.");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var facilities = new List<FacilityDefinition>();
        foreach (var entry in data.Facilities!)
        {
            Require(entry is not null, "A facility definition is null.");
            var facility = entry!;
            Require(facility.Id is not null && Regex.IsMatch(facility.Id, "^[a-z][a-z0-9-]*$"), "Facility IDs must use lowercase letters, digits, and hyphens.");
            Require(ids.Add(facility.Id!), $"Duplicate facility ID '{facility.Id}'.");
            var label = facility.Id!;
            Require(!string.IsNullOrWhiteSpace(facility.Name) && !string.IsNullOrWhiteSpace(facility.Category)
                && !string.IsNullOrWhiteSpace(facility.Description), $"{label}: name, category, and description are required.");
            Require(facility.Width is >= 1 and <= ConstructionWorld.MaximumSiteWidth, $"{label}: width must fit the building.");
            Require(facility.Height is >= 1 and <= 260, $"{label}: height is outside the supported floor range.");
            Require(facility.CostMinor >= 0, $"{label}: construction cost cannot be negative.");
            Require(facility.MinimumRank is >= 1 and <= 7, $"{label}: minimum rank must be between 1 and 7.");
            Require(facility.ColorHex is not null && Regex.IsMatch(facility.ColorHex, "^#[0-9a-fA-F]{6}$"), $"{label}: color must be #RRGGBB.");
            Require(facility.Provenance is not null && !string.IsNullOrWhiteSpace(facility.Provenance.Source)
                && !string.IsNullOrWhiteSpace(facility.Provenance.TuningStatus)
                && !string.IsNullOrWhiteSpace(facility.Provenance.VisualStatus), $"{label}: source, tuning, and visual provenance are required.");
            Require(facility.Operations is not null, $"{label}: planned operations metadata is required.");
            var operation = facility.Operations!;
            Require(operation.Status is "Planned" or "Prototype", $"{label}: operations must declare Planned or Prototype status.");
            Require(!string.IsNullOrWhiteSpace(operation.Model) && !string.IsNullOrWhiteSpace(operation.OpeningHours)
                && !string.IsNullOrWhiteSpace(operation.AccessRule) && !string.IsNullOrWhiteSpace(operation.PricingNotes),
                $"{label}: operating model, opening hours, access rule, and pricing notes are required.");
            Require(IsSupportedOperatingModel(operation.Model), $"{label}: unsupported operating model '{operation.Model}'. Add its runtime implementation before registering content.");
            Require(!OfficeCatalog.IsRoom(label), $"{label}: register large offices through the bundled catalogue only.");
            Require(operation.Model is not ("Leisure" or "LocalLeisure") && !LeisureCatalog.IsVenue(label),
                $"{label}: register Leisure venues through the bundled catalogue only.");
            Require(operation.Model is not ("PublicService" or "Operations") && ServiceCatalog.Find(label) is not { IsLegacy: false },
                $"{label}: register Services facilities through the bundled catalogue only.");
            Require(operation.DailyUpkeepMinor >= 0 && operation.Capacity >= 0 && operation.StaffRequired >= 0
                && operation.Noise is >= 0 and <= 100, $"{label}: invalid planned operating ranges.");
            Require(!RequiresOccupantCapacity(operation.Model) || operation.Capacity > 0,
                $"{label}: operating model '{operation.Model}' requires positive capacity.");
            Require(operation.Utilities is not null && operation.Utilities.All(x => !string.IsNullOrWhiteSpace(x)), $"{label}: utilities must be a list of nonempty names.");
            Require(operation.Utilities!.Distinct(StringComparer.OrdinalIgnoreCase).Count() == operation.Utilities!.Length,
                $"{label}: utility references must be unique.");
            Require((operation.Model is "Home" or "Condo") == (facility.Residential != null)
                && (facility.Residential == null || facility.Category == "Homes"),
                $"{label}: only homes require residential profiles.");
            facility.Residential?.Validate(label, facility.Width, facility.Height, operation.Capacity);
            Require(operation.Model != "Shop" || label == "shop" || facility.Shop != null,
                $"{label}: specialist shops require a retail profile.");
            if (facility.Dining is { } meal)
            {
                Require(operation.Model == "Food" && facility.Category == "Food" && facility.Height == 1,
                    $"{label}: dining profiles require a single-floor food facility.");
                Require(meal.Group is "Restaurants" or "Cafés & Coffee Shops" && meal.Need is "Meal" or "Drink" or "Snack",
                    $"{label}: unsupported dining group or customer need.");
                Require(meal.Mode is "Pickup" or "Counter" or "Mixed" or "Table" && meal.PrepPerHour is >= 1 and <= 3600,
                    $"{label}: invalid service mode or preparation rate.");
                Require(meal.Mode == "Pickup" ? meal.Seats == 0 && meal.CycleMinutes == 0
                    : meal.Seats > 0 && meal.Seats <= operation.Capacity && meal.CycleMinutes is >= 1 and <= 240,
                    $"{label}: seat count or cycle conflicts with the service mode.");
                Require(meal.Mode != "Mixed" || operation.Capacity > meal.Seats,
                    $"{label}: mixed service needs room for pickup when all seats are full.");
                var menu = meal.Products;
                Require(menu.Length == 2 && menu[0] != menu[1] && !menu.Any(string.IsNullOrWhiteSpace),
                    $"{label}: select two distinct menu products.");
                var tags = meal.Tags;
                Require(tags.Length > 0 && !tags.Any(string.IsNullOrWhiteSpace)
                    && tags.Distinct(StringComparer.OrdinalIgnoreCase).Count() == tags.Length,
                    $"{label}: dining needs unique, nonempty preference tags.");
            }
            if (facility.Shop is { } shop)
            {
                Require(operation.Model == "Shop" && facility.Category == "Shopping" && facility.Height == 1,
                    $"{label}: retail profiles require a single-floor shopping facility.");
                Require(shop.Group is "Everyday" or "Fashion & Accessories" or "Personal Care & Home"
                    or "Books, Creativity & Toys" or "Technology & Specialist" or "Gifts & Lifestyle" or "Premium & Luxury",
                    $"{label}: unsupported shop group.");
                Require(shop.Basket is "Value" or "Standard" or "Premium" or "Luxury",
                    $"{label}: unsupported basket tier.");
                var tags = shop.Tags;
                Require(!string.IsNullOrWhiteSpace(shop.Need) && tags.Length > 0 && !tags.Any(string.IsNullOrWhiteSpace)
                    && tags.Distinct(StringComparer.OrdinalIgnoreCase).Count() == tags.Length,
                    $"{label}: shops need a merchandise family and unique preference tags.");
                Require(!string.IsNullOrWhiteSpace(shop.LocalizationKey) && !string.IsNullOrWhiteSpace(shop.Icon),
                    $"{label}: shop name key and icon are required.");
                Require(shop.BrowseSeconds is >= 0 and <= 3600 && shop.CooldownHours is >= 1 and <= 720
                    && shop.AppealPercent is >= 1 and <= 100 && shop.GoodsPercent is >= 1 and <= 100,
                    $"{label}: shop browsing, cooldown, appeal or supply cost is outside supported ranges.");
            }
            var planned = new PlannedOperations(operation.Model!, operation.Status!, operation.DailyUpkeepMinor,
                operation.Capacity, operation.StaffRequired, Array.AsReadOnly(operation.Utilities!.ToArray()),
                operation.OpeningHours!, operation.AccessRule!, operation.Noise, operation.PricingNotes!);
            facilities.Add(new FacilityDefinition(label, facility.Name!, facility.Category!, facility.Width, facility.Height,
                facility.CostMinor, facility.MinimumRank, facility.ColorHex!, facility.Description!, planned, facility.Provenance!,
                facility.Shop, facility.Dining, facility.Residential));
        }
        if (data.IncludeDecorRooms)
        {
            foreach (var room in DecorCatalog.Rooms)
            {
                if (!data.IncludeSmallDecorRooms && DecorCatalog.IsSmallRoom(room.Id)) continue;
                if (ids.Add(room.Id))
                {
                    facilities.Add(DecorCatalog.Facility(room));
                    continue;
                }
                // A populated registry can already carry this design. Preserve its
                // metadata, but never silently mix two footprints or price lists.
                var existing = facilities.Single(d => d.Id == room.Id);
                Require(existing.Category == "Decor" && existing.Operations.Model == "Public" &&
                    existing.Width == room.Width && existing.Height == room.Height && existing.MinimumRank == room.Rank &&
                    existing.CostMinor == room.CostMinor && existing.Operations.DailyUpkeepMinor == room.UpkeepMinor &&
                    existing.Operations.Capacity == room.Capacity, $"{room.Id}: conflicting Decor room definition.");
            }
        }
        if (data.IncludeLeisure)
        {
            foreach (var venue in LeisureCatalog.Venues)
            {
                Require(ids.Add(venue.Id), $"Duplicate facility ID '{venue.Id}'.");
                bool earlier = venue.Id == "multiplex-cinema" && (!data.IncludeExpandedCinema || !data.IncludeCinemaSeating);
                facilities.Add(LeisureCatalog.Facility(earlier
                    ? LeisureCatalog.EarlierCinema(venue, data.IncludeExpandedCinema) : venue));
            }
        }
        if (data.IncludeServices)
        {
            foreach (var service in ServiceCatalog.Rooms)
            {
                if (service.IsLegacy)
                {
                    // Existing ledger descriptions, construction prices, security coverage,
                    // service speeds and payroll still come from the original definition.
                    int index = facilities.FindIndex(f => f.Id == service.Id);
                    Require(index >= 0, $"Missing original facility for {service.Name}.");
                    var original = facilities[index];
                    Require(original.Width == service.Width && original.Height == service.Height
                        && original.MinimumRank == service.Rank && original.CostMinor == service.CostMinor
                        && original.Operations.DailyUpkeepMinor == service.UpkeepMinor,
                        $"{service.Id}: service profile conflicts with the original footprint or balance.");
                    facilities[index] = original with { Service = service };
                    continue;
                }
                Require(ids.Add(service.Id), $"Duplicate facility ID '{service.Id}'.");
                facilities.Add(ServiceCatalog.Facility(service));
            }
        }
        if (data.IncludeOffices)
        {
            foreach (var office in OfficeCatalog.Rooms)
            {
                Require(ids.Add(office.Id), $"Duplicate office ID '{office.Id}'.");
                facilities.Add(OfficeCatalog.Facility(office));
            }
        }
        if (data.IncludeHotelTypes)
        {
            var original = facilities.FirstOrDefault(d => d.Id == "hotel-room" && d.Operations.Model == "Hotel")
                ?? throw new ContentValidationException("A Hotel Room is required for the standard hotel types.");
            var rooms = data.IncludeHotelExpansion ? HotelCatalog.All.Select(d => d.Facility) : HotelRoomTypes.StandardRooms(original);
            foreach (var hotel in rooms)
            {
                Require(ids.Add(hotel.Id), $"Duplicate hotel ID: {hotel.Id}.");
                facilities.Add(hotel);
            }
        }
        if (data.IncludeUtilities)
        {
            foreach (var utility in UtilityCatalog.All)
            {
                if (ids.Add(utility.Id)) facilities.Add(UtilityCatalog.Facility(utility));
                else
                {
                    int index = facilities.FindIndex(f => f.Id == utility.Id);
                    var original = facilities[index];
                    Require(original.Operations.Model == "Utility" && original.Width == utility.Width && original.Height == 1
                        && original.MinimumRank == utility.Rank && original.CostMinor == utility.CostMinor
                        && original.Operations.DailyUpkeepMinor == utility.UpkeepMinor && original.Operations.StaffRequired == utility.Staff,
                        $"{utility.Id}: conflicting utility footprint or balance.");
                    facilities[index] = original with { Utility = utility };
                }
            }
        }
        if (data.IncludeLocalRooms)
        {
            foreach (var room in LocalRoomCatalog.All)
            {
                Require(ids.Add(room.Id), $"Duplicate local room ID '{room.Id}'.");
                facilities.Add(room.Facility());
            }
        }
        Require(ids.Contains("lobby"), "A shared lobby facility is required.");
        Require(data.LobbyVariants is { Length: 3 }, "Define all three lobby heights.");
        var variants = data.LobbyVariants!.Select(v => v ?? throw new ContentValidationException("A lobby variant is null."))
            .OrderBy(v => v.Height).ToArray();
        for (int i = 0; i < variants.Length; i++)
        {
            var variant = variants[i];
            Require(variant.Height == i + 1, "Lobby heights must cover 1, 2 and 3 exactly once.");
            Require(variant.Id is not null && Regex.IsMatch(variant.Id, "^[a-z][a-z0-9-]*$") && ids.Add(variant.Id),
                "Each lobby variant needs a unique content ID.");
            Require(!string.IsNullOrWhiteSpace(variant.Name) && !string.IsNullOrWhiteSpace(variant.VisualId),
                "Each lobby variant needs a name and a visual resource.");
            Require(variant.CostPerBayMinor is > 0 and <= long.MaxValue / ConstructionWorld.MaximumSiteWidth,
                "A lobby must have a positive per-bay price that fits a full-width purchase.");
        }
        return new ContentCatalog(data, facilities.ToArray(), ranks, variants);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new ContentValidationException(message);
    }

    private sealed record CatalogData(int SchemaVersion, string? CurrencyCode, int MinorUnitsPerMajor,
        long FloorConstructionCostMinor, RankDefinition?[]? Ranks, FacilityData?[]? Facilities, LobbyVariant?[]? LobbyVariants,
        bool IncludeDecorRooms = false, bool IncludeLeisure = false, bool IncludeServices = false, bool IncludeOffices = false,
        bool IncludeHotelTypes = false, bool IncludeHotelExpansion = false, bool IncludeExpandedCinema = false,
        bool IncludeCinemaSeating = false, bool IncludeSmallDecorRooms = false, SkyRates? SkyRates = null,
        bool IncludeUtilities = false, bool IncludeLocalRooms = false);
    private sealed record FacilityData(string? Id, string? Name, string? Category, int Width, int Height,
        [property: JsonRequired] long CostMinor, int MinimumRank, string? ColorHex, string? Description,
        OperationsData? Operations, ContentProvenance? Provenance, ShopProfile? Shop, DiningProfile? Dining, ResidentialProfile? Residential);
    private sealed record OperationsData(string? Model, string? Status,
        [property: JsonRequired] long DailyUpkeepMinor, [property: JsonRequired] int Capacity,
        [property: JsonRequired] int StaffRequired, string[]? Utilities, string? OpeningHours, string? AccessRule,
        [property: JsonRequired] int Noise, string? PricingNotes);
}
