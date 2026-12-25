using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed record BusinessRule(
    [property: JsonRequired] string Id, [property: JsonRequired] string Model,
    [property: JsonRequired] int Capacity, [property: JsonRequired] long PriceMinor,
    [property: JsonRequired] long UpkeepMinor, [property: JsonRequired] long StaffSalaryMinor,
    [property: JsonRequired] int Staff, [property: JsonRequired] int OpenHour,
    [property: JsonRequired] int CloseHour, [property: JsonRequired] int VisitSeconds,
    [property: JsonRequired] int ArrivalIntervalSeconds, [property: JsonRequired] int StayDays,
    [property: JsonRequired] int ServiceSeconds);
// The optional legacy fields are serialized only to verify historical saves.
public sealed record PromotionRule(int Rank, int Population,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] long DailyProfitMinor,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] int Diversity,
    int Satisfaction,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] int Cleanliness,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? HotelRooms,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] int SuccessfulTrips)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int Days { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int ServicePercent { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int MeanWaitMinutes { get; init; }
}

/// <summary>Original provisional tuning, never claims reference-game or real-world values.</summary>
public sealed class SimulationRules
{
    public required string Provenance { get; init; }
    public required int GameSecondsPerRealSecond { get; init; }
    public required int MaxStepsPerFrame { get; init; }
    public required long ElevatorCostMinor { get; init; }
    public required long StairCostMinor { get; init; }
    public required long EscalatorCostMinor { get; init; }
    public required long EventPreparationCostMinor { get; init; }
    public required long RepairCostMinor { get; init; }
    private BusinessRule[] _businesses = [];
    public required BusinessRule[] Businesses { get => _businesses; init => _businesses = value; }
    public required PromotionRule[] Promotions { get; init; }
    public ManagementRules Management { get; init; } = new();
    // Keep prior rules fingerprints stable. New sessions persist this tuning with their wallets.
    [JsonIgnore] public WalletTuning Wallets { get; private set; } = new();
    [JsonRequired] public TransportRuleset Transport { get; init; } = new();
    private ProductRule[] _products = ProductRule.OriginalDefaults();
    [JsonRequired] public ProductRule[] Products { get => _products; init => _products = value; }
    public static SimulationRules Load(string json, ContentCatalog catalog)
    {
        SimulationRules rules;
        try
        {
            rules = JsonSerializer.Deserialize<SimulationRules>(json, JsonOptions)
                ?? throw new ContentValidationException("Missing simulation rules.");
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.TryGetProperty("wallets", out var wallets))
                rules.Wallets = wallets.Deserialize<WalletTuning>(JsonOptions)
                    ?? throw new ContentValidationException("Missing wallet settings.");
            if (!rules.Wallets.IsValid()) throw new ContentValidationException("Invalid wallet, material cost or routine settings.");
        }
        catch (JsonException error)
        {
            throw new ContentValidationException($"Invalid simulation rules JSON: {error.Message}");
        }
        if (string.IsNullOrWhiteSpace(rules.Provenance) || rules.GameSecondsPerRealSecond is < 1 or > 600
            || rules.MaxStepsPerFrame is < 1 or > 3600 || rules.ElevatorCostMinor < 0 || rules.StairCostMinor < 0 || rules.EscalatorCostMinor < 0 || rules.EventPreparationCostMinor < 0 || rules.RepairCostMinor < 0
            || rules.Businesses == null || rules.Promotions == null || rules.Promotions.Length != 6)
            throw new ContentValidationException("Invalid simulation timing, costs, or progression rules.");
        // Add the compiled public-space rules only for catalogues containing that collection.
        // Serialized rules already contain the expanded rows.
        var known = rules.Businesses.Select(b => b?.Id).ToHashSet(StringComparer.Ordinal);
        rules._businesses = [.. rules.Businesses, .. DecorCatalog.Rooms
            .Where(d => catalog.TryGet(d.Id, out _) && !known.Contains(d.Id)).Select(DecorCatalog.Rule)];
        if (catalog.TryGet(LeisureCatalog.Venues[0].Id, out _) &&
            !rules.Businesses.Any(b => b?.Model == "Leisure"))
            rules._businesses = [.. rules.Businesses, .. LeisureCatalog.Venues.Select(v => LeisureCatalog.Rule(catalog.Get(v.Id).Leisure!))];
        if (catalog.Definitions.Any(d => d.Service is { IsLegacy: false }) &&
            !rules.Businesses.Any(b => b?.Model is "PublicService" or "Operations"))
            rules._businesses = [.. rules.Businesses, .. ServiceCatalog.Rooms.Where(d => !d.IsLegacy).Select(ServiceCatalog.Rule)];
        if (catalog.Definitions.Any(d => d.Office != null) &&
            !rules.Businesses.Any(b => b?.Id != null && OfficeCatalog.IsRoom(b.Id)))
            rules._businesses = [.. rules.Businesses, .. OfficeCatalog.Rooms.Select(OfficeCatalog.Rule)];
        if (catalog.TryGet(HotelCatalog.Sky, out _) && !rules.Businesses.Any(b => b?.Id == HotelCatalog.Sky))
            rules._businesses = [.. rules.Businesses, .. HotelCatalog.All.Select(d => d.Rule)];
        else if (catalog.TryGet(HotelRoomTypes.Double, out _) && !rules.Businesses.Any(b => b?.Id != null && HotelRoomTypes.IsStandard(b.Id)))
        {
            var hotel = rules.Businesses.FirstOrDefault(b => b?.Id == "hotel-room")
                ?? throw new ContentValidationException("Missing hotel room pricing.");
            rules._businesses = [.. rules.Businesses, hotel with { Id = HotelRoomTypes.Double, PriceMinor = 20_000 },
                hotel with { Id = HotelRoomTypes.Twin, PriceMinor = 20_000 }];
        }
        rules._businesses = [.. rules.Businesses, .. UtilityCatalog.All
            .Where(d => catalog.TryGet(d.Id, out var facility) && facility!.Utility != null && !known.Contains(d.Id))
            .Select(UtilityCatalog.Rule)];
        var locals = catalog.Definitions.Select(d => d.Local).OfType<LocalRoom>().ToArray();
        if (locals.Length != 0)
        {
            rules._businesses = [.. rules.Businesses, .. locals.Where(d => !known.Contains(d.Id)).Select(d => d.Rule())];
            if (rules.Products is not { Length: > 0 }) throw new ContentValidationException("Missing products.");
            var products = rules.Products.Select(p => p?.Id).ToHashSet(StringComparer.Ordinal);
            rules._products = [.. rules.Products, .. locals.SelectMany(d => d.Products()).Where(p => !products.Contains(p.Id))];
        }
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var b in rules.Businesses)
        {
            if (b == null || string.IsNullOrWhiteSpace(b.Id))
                throw new ContentValidationException("A business rule is null or has no facility ID.");
            if (!ids.Add(b.Id)) throw new ContentValidationException($"{b.Id}: duplicate business rule.");
            if (!catalog.TryGet(b.Id, out var facility))
                throw new ContentValidationException($"{b.Id}: business rule references an unknown facility.");
            if (!ContentCatalog.IsSupportedOperatingModel(b.Model))
                throw new ContentValidationException($"{b.Id}: unsupported operating model '{b.Model}'.");
            if (b.Model != facility!.Operations.Model)
                throw new ContentValidationException($"{b.Id}: runtime model '{b.Model}' contradicts catalogue model '{facility.Operations.Model}'.");
            int limit = b.Id == "subway" ? 1_300 : LeisureCatalog.MaximumCapacity(b.Id);
            if (b.Capacity < 0 || b.Capacity > limit)
                throw new ContentValidationException($"{b.Id}: capacity must be between 0 and {limit}.");
            if (ContentCatalog.RequiresOccupantCapacity(b.Model) && b.Capacity == 0)
                throw new ContentValidationException($"{b.Id}: operating model '{b.Model}' requires positive capacity.");
            if (b.Id == "subway" && b.Capacity != facility.Operations.Capacity)
                throw new ContentValidationException("Subway station capacity must agree with the construction catalogue.");
            if (facility.Residential != null && b.Capacity != facility.Operations.Capacity)
                throw new ContentValidationException($"{b.Id}: residential capacity must agree with the sleeping plan.");
            if (DecorCatalog.IsSmallRoom(b.Id) && b != DecorCatalog.Rule(DecorCatalog.Get(b.Id)))
                throw new ContentValidationException($"{b.Id}: conflicting public room capacity, price or hours.");
            if (facility.Local is { } local && b != local.Rule())
                throw new ContentValidationException($"{b.Id}: conflicting local room rules.");
            if (facility.Office is { } office && b != OfficeCatalog.Rule(office))
                throw new ContentValidationException($"{b.Id}: conflicting office capacity, hours or lease pricing.");
            if (facility.Utility is { } plant && b != UtilityCatalog.Rule(plant))
                throw new ContentValidationException($"{b.Id}: conflicting utility upkeep, operating hours or staffing.");
            if (facility.Leisure is { } venue && b != LeisureCatalog.Rule(venue))
                throw new ContentValidationException($"{b.Id}: conflicting Leisure admission or staffing rules.");
            if (facility.Service is { IsLegacy: false } service && b != ServiceCatalog.Rule(service))
                throw new ContentValidationException($"{b.Id}: conflicting Services prices or operating rules.");
            if (b.PriceMinor is < 0 or > 100_000_000 || b.UpkeepMinor is < 0 or > 100_000_000
                || b.StaffSalaryMinor is < 0 or > 100_000_000)
                throw new ContentValidationException($"{b.Id}: price, daily upkeep and per-staff daily salary must be between 0 and 100000000 minor units.");
            if (b.Staff is < 0 or > 20)
                throw new ContentValidationException($"{b.Id}: staff allocation must be between 0 and 20.");
            if (b.OpenHour is < 0 or > 23 || b.CloseHour is < 1 or > 24 || b.CloseHour <= b.OpenHour)
                throw new ContentValidationException($"{b.Id}: opening hours must define a positive same-day interval within 00:00-24:00.");
            if (b.VisitSeconds is < 1 or > 604800 || b.ArrivalIntervalSeconds is < 30 or > 86400
                || b.StayDays is < 1 or > 30 || b.ServiceSeconds < 1 || b.ServiceSeconds > 3600 && b.Model != "PublicService")
                throw new ContentValidationException($"{b.Id}: visit (1-604800s), arrivals (30-86400s), stay (1-30 days) or service (1-3600s) duration is out of range.");
        }
        foreach (var facility in catalog.Definitions)
            if (!ids.Contains(facility.Id))
                throw new ContentValidationException($"{facility.Id}: missing runtime business rule for catalogue facility.");
        for (var i = 0; i < rules.Promotions.Length; i++)
        {
            var p = rules.Promotions[i];
            if (p == null || p.Rank != i + 2 || p.Population <= 0 || p.Days is < 1 or > 14
                || p.Satisfaction is < 1 or > 100 || p.ServicePercent is < 1 or > 100 || p.MeanWaitMinutes is < 0 or > 60)
                throw new ContentValidationException("Invalid seven-rank promotion rule.");
        }
        if (rules.Management == null) throw new ContentValidationException("Missing management rules.");
        rules.Management.Validate();
        if (rules.Transport == null) throw new ContentValidationException("Missing transport profile.");
        rules.Transport.Validate();
        rules.ValidateProducts(catalog);
        rules._businessIndex = rules.Businesses.ToDictionary(b => b.Id, StringComparer.Ordinal);
        rules._productIndex = rules.Products.ToDictionary(p => p.Id, StringComparer.Ordinal);
        rules._menus = rules.Businesses.Where(b => b.Model is "Food" or "Shop")
            .ToDictionary(b => b.Id, b => rules.MenuFor(b), StringComparer.Ordinal);
        return rules;
    }
    // Loaded rules are immutable. Index hot room and order lookups once. C# fixtures
    // and historical fingerprint projections also work without prebuilt indexes.
    private Dictionary<string, BusinessRule>? _businessIndex;
    private Dictionary<string, ProductRule>? _productIndex;
    private Dictionary<string, IReadOnlyList<ProductRule>>? _menus;
    public BusinessRule? For(string id) => _businessIndex == null ? Businesses.FirstOrDefault(x => x.Id == id)
        : id == null ? null : _businessIndex.GetValueOrDefault(id);
    public ProductRule? ProductFor(string id) => _productIndex == null ? Products.FirstOrDefault(product => product.Id == id)
        : id == null ? null : _productIndex.GetValueOrDefault(id);
    public IReadOnlyList<ProductRule> ProductsFor(string model)
        => Array.AsReadOnly(Products.Where(product => product.Model == model).ToArray());
    public IReadOnlyList<ProductRule> ProductsForFacility(string facilityId) =>
        _menus == null ? MenuFor(For(facilityId)) :
        _menus.TryGetValue(facilityId, out var menu) ? menu : Array.Empty<ProductRule>();

    // Unscoped food offerings belong to the legacy Corner Cafe. Specialist menus
    // have stable venue-local IDs and the same default after JSON reordering.
    private IReadOnlyList<ProductRule> MenuFor(BusinessRule? business) => business switch
    {
        { Model: "Food" } => FoodMenu(business.Id),
        { Model: "Shop", Id: "shop" } => Array.AsReadOnly(Products.Where(p =>
            p.Model == "Shop" && p.Id is ProductRule.DefaultShopId or "shop-gifts").ToArray()),
        { Model: "Shop" } when ProductFor(business.Id) is { Model: "Shop" } product
            => Array.AsReadOnly(new[] { product }),
        _ => Array.Empty<ProductRule>()
    };

    private IReadOnlyList<ProductRule> FoodMenu(string id)
    {
        var owned = Products.Where(p => p.Model == "Food" && p.FacilityId == id)
            .OrderBy(p => p.Id, StringComparer.Ordinal).ToArray();
        return Array.AsReadOnly(owned.Length > 0 ? owned :
            Products.Where(p => p.Model == "Food" && p.FacilityId == null).ToArray());
    }

    public ProductRule? DefaultProductForFacility(string facilityId) => For(facilityId) switch
    {
        { Model: "Food" } => ProductsForFacility(facilityId).FirstOrDefault() is { FacilityId: not null } product
            ? product : DefaultProductFor("Food"),
        { Model: "Shop", Id: "shop" } => DefaultProductFor("Shop"),
        { Model: "Shop" } => ProductFor(facilityId),
        _ => null
    };
    public ProductRule DefaultProductFor(string model)
    {
        var id = model switch
        {
            "Food" => ProductRule.DefaultFoodId,
            "Shop" => ProductRule.DefaultShopId,
            _ => throw new KeyNotFoundException($"Operating model '{model}' has no product catalogue.")
        };
        return ProductFor(id) is { } product && product.Model == model ? product
            : throw new ContentValidationException($"{id}: missing or mismatched default product for model '{model}'.");
    }

    private void ValidateProducts(ContentCatalog catalog)
    {
        if (Products is not { Length: > 0 }) throw new ContentValidationException("Products must be an explicit nonempty list.");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var product in Products)
        {
            if (product == null) throw new ContentValidationException("A product definition is null.");
            if (product.Id == null || !Regex.IsMatch(product.Id, "^[a-z][a-z0-9-]*$"))
                throw new ContentValidationException($"Product '{product.Id}': IDs must use lowercase letters, digits and hyphens.");
            if (!ids.Add(product.Id)) throw new ContentValidationException($"{product.Id}: duplicate product ID.");
            if (product.Model is not ("Food" or "Shop"))
                throw new ContentValidationException($"{product.Id}: unsupported product model '{product.Model}'; expected Food or Shop.");
            if (!Businesses.Any(business => business.Model == product.Model))
                throw new ContentValidationException($"{product.Id}: product model '{product.Model}' has no matching facility business rule.");
            if (product.FacilityId != null && (product.Model != "Food" || !catalog.TryGet(product.FacilityId, out var owner)
                    || owner?.Dining is not { } dining || !dining.Products.Contains(product.Id)))
                throw new ContentValidationException($"{product.Id}: no matching dining menu for '{product.FacilityId}'.");
            if (product.FacilityId == null && product.Model == "Food" && For("cafe")?.Model != "Food")
                throw new ContentValidationException($"{product.Id}: no matching facility for the Corner Cafe menu.");
            if (string.IsNullOrWhiteSpace(product.Name) || string.IsNullOrWhiteSpace(product.Category)
                || string.IsNullOrWhiteSpace(product.Provenance))
                throw new ContentValidationException($"{product.Id}: product name, category and provenance are required.");
            if (product.PricePercent is < 1 or > 500)
                throw new ContentValidationException($"{product.Id}: pricePercent must be between 1 and 500.");
            if (product.ServicePercent is < 1 or > 500)
                throw new ContentValidationException($"{product.Id}: servicePercent must be between 1 and 500.");
            if (product.DemandPercent is < 1 or > 200)
                throw new ContentValidationException($"{product.Id}: demandPercent must be between 1 and 200.");
            if (product.LunchDemandPercent is < 1 or > 200)
                throw new ContentValidationException($"{product.Id}: lunchDemandPercent must be between 1 and 200.");
        }
        _ = DefaultProductFor("Food");
        _ = DefaultProductFor("Shop");
        foreach (var venue in catalog.Definitions.Where(d => d.Dining != null))
        {
            var profile = venue.Dining!;
            var business = For(venue.Id)!;
            if (business.Staff == 0 || business.Staff != venue.Operations.StaffRequired ||
                business.Capacity != venue.Operations.Capacity || business.UpkeepMinor != venue.Operations.DailyUpkeepMinor ||
                venue.Local == null && business.OpenHour + ":00-" + business.CloseHour + ":00" != venue.Operations.OpeningHours)
                throw new ContentValidationException($"{venue.Id}: conflicting dining staffing, capacity, upkeep or hours.");
            if (profile.Mode == "Table" && profile.CycleMinutes * 60 < business.ServiceSeconds)
                throw new ContentValidationException($"{venue.Id}: a table cycle must include preparation time.");
            if (!MenuFor(business).Select(p => p.Id).SequenceEqual(profile.Products))
                throw new ContentValidationException($"{venue.Id}: missing or mismatched dining menu products.");
        }
        foreach (var b in Businesses.Where(b => b.Model == "Shop" && b.Id != "shop"))
            if (ProductFor(b.Id) is not { Model: "Shop" })
                throw new ContentValidationException($"{b.Id}: missing matching retail assortment.");
        foreach (var p in Products.Where(p => p.Model == "Shop" && p.Id is not (ProductRule.DefaultShopId or "shop-gifts")))
            if (For(p.Id) is not { Model: "Shop" } || p.Id == "shop")
                throw new ContentValidationException($"{p.Id}: no matching specialist shop.");
    }
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter() }
    };
}

/// <summary>Frame time only budgets authoritative ticks. Excess work remains queued, never skipped.</summary>
public sealed class FixedStepRunner(SimulationRules rules)
{
    private double _pending;
    public int Speed { get; private set; } = 1;
    public double BacklogSeconds => _pending;
    public double EffectiveSpeed { get; private set; }
    public void SetSpeed(int speed)
    {
        if (speed is not (0 or 1 or 2 or 4)) throw new ArgumentOutOfRangeException(nameof(speed));
        Speed = speed;
    }
    internal void Accrue(double realSeconds)
    {
        if (!double.IsFinite(realSeconds) || realSeconds < 0) throw new ArgumentOutOfRangeException(nameof(realSeconds));
        _pending += realSeconds * rules.GameSecondsPerRealSecond * Speed;
    }

    internal int Due => Speed == 0 ? 0 : (int)Math.Min(Math.Floor(_pending + 1e-9), rules.MaxStepsPerFrame);

    // Work in flight is still owed until its result is published.
    internal void Commit(int count, double realSeconds)
    {
        _pending = Math.Max(0, _pending - count);
        EffectiveSpeed = realSeconds > 0 ? count / (realSeconds * rules.GameSecondsPerRealSecond) : 0;
    }

    public int Advance(double realSeconds, Action tick)
    {
        Accrue(realSeconds);
        var count = Due;
        for (var i = 0; i < count; i++) tick();
        Commit(count, realSeconds);
        return count;
    }
    public void Reset() { _pending = 0; EffectiveSpeed = 0; }
}
