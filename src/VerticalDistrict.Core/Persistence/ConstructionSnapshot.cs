using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace VerticalDistrict.Core.Persistence;

/// <summary>Floors indexes occupied structural levels. The purchase and demolition ledger replays
/// their exact coverage. Schema 5 adds Sky Lobby and Skybridge edits, work, access and traffic.
/// Schema 4 adds lobby volumes and extensions, schema 3 adds partial slabs,
/// and schema 1 and 2 purchases cover the original 32 bays. A lobby void is never a structural level.
/// Draft gestures, route caches and visual edges are never serialized here.</summary>
public sealed record ConstructionSnapshot(
    [property: JsonRequired] int SchemaVersion,
    [property: JsonRequired] string ContentFingerprint,
    [property: JsonRequired] long StartingCashMinor,
    [property: JsonRequired] long CashMinor,
    [property: JsonRequired] int Rank,
    [property: JsonRequired] long NextRoomId,
    [property: JsonRequired] long CommandSequence,
    [property: JsonRequired] int TopologyVersion,
    [property: JsonRequired] int[] Floors,
    [property: JsonRequired] RoomInstance[] Rooms,
    [property: JsonRequired] LedgerEntry[] Ledger,
    [property: JsonRequired] ConstructionClockSnapshot? Clock = null)
{
    // Unversioned here so earlier snapshots can inherit today's site without
    // rewriting the original save or any historical ledger entry.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? SiteWidth { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SkyStructure[]? SkyStructures { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int SkyAccessVersion { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int InheritedLevels { get; init; }
}

/// <summary>Keep decimal JSON integers exact across the old 32-bit and wider ledgers.</summary>
internal sealed class BayMaskConverter : JsonConverter<BigInteger?>
{
    public override BigInteger? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.Number ||
            (reader.HasValueSequence ? reader.ValueSequence.Length : reader.ValueSpan.Length) > ConstructionWorld.MaximumSiteWidth / 3 + 1)
            throw new JsonException("Invalid construction coverage.");
        if (reader.TryGetUInt64(out var small)) return small;
        using var token = JsonDocument.ParseValue(ref reader);
        if (!BigInteger.TryParse(token.RootElement.GetRawText(), NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            || value.GetBitLength() > ConstructionWorld.MaximumSiteWidth)
            throw new JsonException("Construction coverage exceeds the permitted range.");
        return value;
    }

    public override void Write(Utf8JsonWriter writer, BigInteger? value, JsonSerializerOptions options)
    {
        if (value is { } mask) writer.WriteRawValue(mask.ToString(CultureInfo.InvariantCulture));
        else writer.WriteNullValue();
    }
}

public sealed record ConstructionClockSnapshot(
    [property: JsonRequired] long CurrentTick,
    [property: JsonRequired] long FirstSimulationSequence);

public sealed class SaveValidationException(string message) : ArgumentException(message);

internal enum CatalogueRevision { BeforePublicRestroom, BeforeShops, BeforeDining, BeforeResidential, BeforeDecor, BeforeLeisure, BeforeServices, BeforeSubway, BeforeOffices, BeforeHotelTypes, BeforeHotelExpansion, BeforeCinemaExpansion, BeforeCinemaSeating, BeforeSmallDecorRooms, BeforeStationCapacity, BeforeUtilities, BeforeConvenienceStore, BeforeElectronicsStore, BeforePrestige, BeforeLocalRooms, BeforeWorldwide, BeforeVideoGameStore, BeforeSportingGoods, BeforeComputerStore, BeforeFashionStores, Current }

public static class ContentFingerprint
{
    // The full old definitions remain part of the pre-career catalogue hash.
    internal static readonly RankDefinition[] PreviousRanks =
    [
        new(1, "Local Foundation", 20, "Original draft name; Phase 1 capacity from master prompt. Mixed promotion thresholds are provisional in simulation.rules.json."),
        new(2, "Growing Address", 40, "Original provisional tuning and draft name. Mixed promotion thresholds are provisional in simulation.rules.json."),
        new(3, "City Landmark", 80, "Original provisional tuning and draft name. Mixed promotion thresholds are provisional in simulation.rules.json."),
        new(4, "Metropolitan Anchor", 150, "Original provisional tuning and draft name. Mixed promotion thresholds are provisional in simulation.rules.json."),
        new(5, "Skyline Destination", 250, "Original draft name; full height unlock confirmed by master prompt. Mixed promotion thresholds are provisional in simulation.rules.json."),
        new(6, "Global Icon", 250, "Draft name from master prompt; worldwide recognition theme. Mixed promotion thresholds are provisional in simulation.rules.json."),
        new(7, "Seven-Star Destination", 250, "Draft name from master prompt; seven-star hotel experience theme. Mixed promotion thresholds are provisional in simulation.rules.json.")
    ];

    internal const int PreviousStationCapacity = 20;
    internal const int PreviousShopCapacity = 6;
    internal const int PreviousElectronicsCapacity = 10;
    internal const int PreviousVideoGamesCapacity = 8;
    internal const int PreviousSportingGoodsCapacity = 9;
    internal const int PreviousComputerStoreCapacity = 8;
    internal static int? PreviousFashionCapacity(string id) => id switch
    {
        "clothing-store" or "childrens-clothing" => 8,
        "shoe-store" => 7,
        "bags-luggage" => 6,
        _ => null
    };

    internal static bool Includes(CatalogueRevision revision, FacilityDefinition definition) =>
        (revision > CatalogueRevision.BeforeWorldwide || definition.Local is not { IsNew: true })
            && (revision > CatalogueRevision.BeforeLocalRooms || definition.Local == null)
            && (revision > CatalogueRevision.BeforeUtilities || definition.Utility == null)
            && (revision > CatalogueRevision.BeforeSmallDecorRooms || !DecorCatalog.IsSmallRoom(definition.Id))
            && (revision >= CatalogueRevision.BeforeCinemaExpansion || HotelCatalog.Find(definition.Id) == null ||
            revision == CatalogueRevision.BeforeHotelExpansion && HotelRoomTypes.IsStandard(definition.Id))
            && (revision >= CatalogueRevision.BeforeHotelTypes || definition.Office == null)
            && (revision >= CatalogueRevision.BeforeSubway || definition.Service is not { IsLegacy: false })
            && (revision >= CatalogueRevision.BeforeServices || definition.Leisure == null)
            && (revision >= CatalogueRevision.BeforeLeisure || !DecorCatalog.IsRoom(definition.Id))
            && (revision >= CatalogueRevision.BeforeDecor || definition.Residential == null || definition.Id is "studio" or "condo")
            && (revision >= CatalogueRevision.BeforeResidential || definition.Dining == null)
            && (revision >= CatalogueRevision.BeforeDining || definition.Shop == null || definition.Id == "shop")
            && (revision != CatalogueRevision.BeforePublicRestroom || definition.Id != "public-restroom");

    // Both the construction replay and the rule hash must use the exact same historical
    // catalogue. An earlier save must not contain rooms introduced in a later revision.
    internal static CatalogueRevision RevisionOf(ContentCatalog catalog, ConstructionSnapshot snapshot)
    {
        if (snapshot.SchemaVersion == 5)
        {
            if (snapshot.ContentFingerprint == ForSkyCatalog(catalog)) return CatalogueRevision.Current;
            if (snapshot.ContentFingerprint == ForSkyCatalog(catalog, beforeFashionStores: true)) return CatalogueRevision.BeforeFashionStores;
            if (snapshot.ContentFingerprint == ForSkyCatalog(catalog, beforeComputerStore: true)) return CatalogueRevision.BeforeComputerStore;
            if (snapshot.ContentFingerprint == ForSkyCatalog(catalog, beforeSportingGoods: true)) return CatalogueRevision.BeforeSportingGoods;
            if (snapshot.ContentFingerprint == ForSkyCatalog(catalog, beforeVideoGameStore: true)) return CatalogueRevision.BeforeVideoGameStore;
            if (snapshot.ContentFingerprint == ForSkyCatalog(catalog, beforeWorldwide: true)) return CatalogueRevision.BeforeWorldwide;
            if (snapshot.ContentFingerprint == ForSkyCatalog(catalog, beforeLocalRooms: true)) return CatalogueRevision.BeforeLocalRooms;
            if (snapshot.ContentFingerprint == ForSkyCatalog(catalog, beforePrestige: true)) return CatalogueRevision.BeforePrestige;
            if (snapshot.ContentFingerprint == ForSkyCatalog(catalog, beforeElectronicsStore: true)) return CatalogueRevision.BeforeElectronicsStore;
            if (snapshot.ContentFingerprint == ForSkyCatalog(catalog, beforeConvenienceStore: true)) return CatalogueRevision.BeforeConvenienceStore;
            if (snapshot.ContentFingerprint == ForSkyCatalog(catalog, beforeUtilities: true)) return CatalogueRevision.BeforeUtilities;
            throw new SaveValidationException("Saved construction catalogue or Sky Lobby and Skybridge rates have changed.");
        }
        bool lobby = snapshot.SchemaVersion == 4;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog) : ForCatalog(catalog)))
            return CatalogueRevision.Current;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog, beforeFashionStores: true)
            : ForCatalog(catalog, beforeFashionStores: true))) return CatalogueRevision.BeforeFashionStores;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog, beforeComputerStore: true)
            : ForCatalog(catalog, beforeComputerStore: true))) return CatalogueRevision.BeforeComputerStore;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog, beforeSportingGoods: true)
            : ForCatalog(catalog, beforeSportingGoods: true))) return CatalogueRevision.BeforeSportingGoods;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog, beforeVideoGameStore: true)
            : ForCatalog(catalog, beforeVideoGameStore: true))) return CatalogueRevision.BeforeVideoGameStore;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog, beforeWorldwide: true)
            : ForCatalog(catalog, beforeWorldwide: true))) return CatalogueRevision.BeforeWorldwide;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog, beforeLocalRooms: true)
            : ForCatalog(catalog, beforeLocalRooms: true))) return CatalogueRevision.BeforeLocalRooms;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog, beforePrestige: true)
            : ForCatalog(catalog, beforePrestige: true))) return CatalogueRevision.BeforePrestige;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog, beforeElectronicsStore: true)
            : ForCatalog(catalog, beforeElectronicsStore: true))) return CatalogueRevision.BeforeElectronicsStore;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog, beforeConvenienceStore: true)
            : ForCatalog(catalog, beforeConvenienceStore: true))) return CatalogueRevision.BeforeConvenienceStore;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog, beforeUtilities: true)
            : ForCatalog(catalog, beforeUtilities: true))) return CatalogueRevision.BeforeUtilities;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog, beforeStationCapacity: true)
            : ForCatalog(catalog, beforeStationCapacity: true))) return CatalogueRevision.BeforeStationCapacity;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog, beforeSmallDecorRooms: true)
            : ForCatalog(catalog, beforeSmallDecorRooms: true))) return CatalogueRevision.BeforeSmallDecorRooms;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog, beforeCinemaSeating: true)
            : ForCatalog(catalog, beforeCinemaSeating: true))) return CatalogueRevision.BeforeCinemaSeating;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog, beforeCinemaExpansion: true)
            : ForCatalog(catalog, beforeCinemaExpansion: true))) return CatalogueRevision.BeforeCinemaExpansion;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog, beforeHotelExpansion: true)
            : ForCatalog(catalog, beforeHotelExpansion: true))) return CatalogueRevision.BeforeHotelExpansion;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog, beforeHotelTypes: true)
            : ForCatalog(catalog, beforeHotelTypes: true))) return CatalogueRevision.BeforeHotelTypes;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog, beforeOffices: true)
            : ForCatalog(catalog, beforeOffices: true))) return CatalogueRevision.BeforeOffices;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog, beforeSubway: true)
            : ForCatalog(catalog, beforeSubway: true))) return CatalogueRevision.BeforeSubway;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog, beforeServices: true)
            : ForCatalog(catalog, beforeServices: true))) return CatalogueRevision.BeforeServices;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog, beforeLeisure: true)
            : ForCatalog(catalog, beforeLeisure: true))) return CatalogueRevision.BeforeLeisure;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog, beforeDecor: true)
            : ForCatalog(catalog, beforeDecor: true))) return CatalogueRevision.BeforeDecor;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog, beforeResidential: true)
            : ForCatalog(catalog, beforeResidential: true))) return CatalogueRevision.BeforeResidential;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog, beforeDining: true)
            : ForCatalog(catalog, beforeDining: true))) return CatalogueRevision.BeforeDining;
        if (snapshot.ContentFingerprint == (lobby ? ForLobbyCatalog(catalog, beforeShopExpansion: true)
            : ForCatalog(catalog, beforeShopExpansion: true))) return CatalogueRevision.BeforeShops;
        if (!lobby && snapshot.ContentFingerprint == ForCatalog(catalog, beforePublicRestroom: true))
            return CatalogueRevision.BeforePublicRestroom;
        throw new SaveValidationException("Save content or lobby variants do not match the installed catalogue.");
    }

    // The country release used a single flag for the second collection and
    // calculated upkeep from construction cost. Recreate only its hash input.
    private sealed class CountryRoomWriter : JsonConverter<LocalRoom>
    {
        public override LocalRoom Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
            throw new NotSupportedException();

        public override void Write(Utf8JsonWriter writer, LocalRoom r, JsonSerializerOptions options) =>
            JsonSerializer.Serialize(writer, new
            {
                r.Id, r.Name, r.OriginId, r.Origin, r.Country, r.Role, IsNew = r.Collection == "Second",
                r.Rank, r.Width, r.Capacity, r.CostMinor, r.PriceMinor, r.Hours, r.Peak, r.Demand
            });
    }

    private static readonly JsonSerializerOptions CountryFormat = new() { Converters = { new CountryRoomWriter() } };

    // Only the fields changed by the expansion differ in historical hashes.
    private static FacilityDefinition PreviousShop(FacilityDefinition shop) => shop with
    {
        Name = "Corner Shop",
        Width = ConstructionWorld.LegacyShopWidth,
        Description = "Original Corner Shop. Uses the Shop operating model; inspect for staffing, condition, access, and prices.",
        Operations = shop.Operations with { Capacity = PreviousShopCapacity },
        Provenance = shop.Provenance with { VisualStatus = "Original temporary code-drawn art; production art pending" }
    };

    public static string ForSkyCatalog(ContentCatalog catalog, bool beforeUtilities = false, bool beforeConvenienceStore = false, bool beforeElectronicsStore = false, bool beforePrestige = false, bool beforeLocalRooms = false, bool beforeWorldwide = false, bool beforeVideoGameStore = false, bool beforeSportingGoods = false, bool beforeComputerStore = false, bool beforeFashionStores = false) => Convert.ToHexString(SHA256.HashData(
        JsonSerializer.SerializeToUtf8Bytes(new { BaseHash = ForLobbyCatalog(catalog, beforeUtilities: beforeUtilities, beforeConvenienceStore: beforeConvenienceStore, beforeElectronicsStore: beforeElectronicsStore, beforePrestige: beforePrestige, beforeLocalRooms: beforeLocalRooms, beforeWorldwide: beforeWorldwide, beforeVideoGameStore: beforeVideoGameStore, beforeSportingGoods: beforeSportingGoods, beforeComputerStore: beforeComputerStore, beforeFashionStores: beforeFashionStores), catalog.SkyRates })));

    /// <summary>Project only the additive definitions and metadata absent from a historical save.</summary>
    public static string ForCatalog(ContentCatalog catalog, bool beforePublicRestroom = false, bool beforeShopExpansion = false, bool beforeDining = false, bool beforeResidential = false, bool beforeDecor = false, bool beforeLeisure = false, bool beforeServices = false, bool beforeSubway = false, bool beforeOffices = false, bool beforeHotelTypes = false, bool beforeHotelExpansion = false, bool beforeCinemaExpansion = false, bool beforeCinemaSeating = false, bool beforeSmallDecorRooms = false, bool beforeStationCapacity = false, bool beforeUtilities = false, bool beforeConvenienceStore = false, bool beforeElectronicsStore = false, bool beforePrestige = false, bool beforeLocalRooms = false, bool beforeWorldwide = false, bool beforeVideoGameStore = false, bool beforeSportingGoods = false, bool beforeComputerStore = false, bool beforeFashionStores = false)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        var revision = beforePublicRestroom ? CatalogueRevision.BeforePublicRestroom
            : beforeShopExpansion ? CatalogueRevision.BeforeShops : beforeDining ? CatalogueRevision.BeforeDining
            : beforeResidential ? CatalogueRevision.BeforeResidential
            : beforeDecor ? CatalogueRevision.BeforeDecor : beforeLeisure ? CatalogueRevision.BeforeLeisure
            : beforeServices ? CatalogueRevision.BeforeServices : beforeSubway ? CatalogueRevision.BeforeSubway
            : beforeOffices ? CatalogueRevision.BeforeOffices : beforeHotelTypes ? CatalogueRevision.BeforeHotelTypes
            : beforeHotelExpansion ? CatalogueRevision.BeforeHotelExpansion
            : beforeCinemaExpansion ? CatalogueRevision.BeforeCinemaExpansion
            : beforeCinemaSeating ? CatalogueRevision.BeforeCinemaSeating
            : beforeSmallDecorRooms ? CatalogueRevision.BeforeSmallDecorRooms
            : beforeStationCapacity ? CatalogueRevision.BeforeStationCapacity
            : beforeUtilities ? CatalogueRevision.BeforeUtilities
            : beforeConvenienceStore ? CatalogueRevision.BeforeConvenienceStore
            : beforeElectronicsStore ? CatalogueRevision.BeforeElectronicsStore
            : beforePrestige ? CatalogueRevision.BeforePrestige
            : beforeLocalRooms ? CatalogueRevision.BeforeLocalRooms
            : beforeWorldwide ? CatalogueRevision.BeforeWorldwide
            : beforeVideoGameStore ? CatalogueRevision.BeforeVideoGameStore
            : beforeSportingGoods ? CatalogueRevision.BeforeSportingGoods
            : beforeComputerStore ? CatalogueRevision.BeforeComputerStore
            : beforeFashionStores ? CatalogueRevision.BeforeFashionStores : CatalogueRevision.Current;
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new
        {
            catalog.SchemaVersion,
            catalog.CurrencyCode,
            catalog.MinorUnitsPerMajor,
            catalog.FloorConstructionCostMinor,
            Ranks = (revision <= CatalogueRevision.BeforePrestige ? PreviousRanks : catalog.Ranks).OrderBy(rank => rank.Rank),
            Facilities = catalog.Definitions.Where(d => Includes(revision, d))
                .Select(d => revision == CatalogueRevision.BeforeWorldwide && d.Local != null
                    ? d with { Operations = d.Operations with { DailyUpkeepMinor = d.CostMinor / 200 } } : d)
                .Select(d => revision <= CatalogueRevision.BeforeFashionStores && PreviousFashionCapacity(d.Id) is int capacity ? d with
                {
                    Width = ConstructionWorld.LegacyFashionStoreWidth,
                    Operations = d.Operations with { Capacity = capacity },
                    Provenance = d.Provenance with { VisualStatus = "Original modular pixel art." }
                } : d)
                .Select(d => revision <= CatalogueRevision.BeforeComputerStore && d.Id == "computer-store" ? d with
                {
                    Width = ConstructionWorld.LegacyComputerStoreWidth,
                    Operations = d.Operations with { Capacity = PreviousComputerStoreCapacity },
                    Provenance = d.Provenance with { VisualStatus = "Original modular pixel art." }
                } : d)
                .Select(d => revision <= CatalogueRevision.BeforeSportingGoods && d.Id == "sporting-goods" ? d with
                {
                    Width = ConstructionWorld.LegacySportingGoodsWidth,
                    Operations = d.Operations with { Capacity = PreviousSportingGoodsCapacity },
                    Provenance = d.Provenance with { VisualStatus = "Original modular pixel art." }
                } : d)
                .Select(d => revision <= CatalogueRevision.BeforeVideoGameStore && d.Id == "video-games" ? d with
                {
                    Width = ConstructionWorld.LegacyVideoGamesWidth,
                    Operations = d.Operations with { Capacity = PreviousVideoGamesCapacity },
                    Provenance = d.Provenance with { VisualStatus = "Original modular pixel art." }
                } : d)
                .Select(d => revision <= CatalogueRevision.BeforeElectronicsStore && d.Id == "electronics" ? d with
                {
                    Width = ConstructionWorld.LegacyElectronicsWidth,
                    Operations = d.Operations with { Capacity = PreviousElectronicsCapacity },
                    Provenance = d.Provenance with { VisualStatus = "Original modular pixel art." }
                } : d)
                .Select(d => revision <= CatalogueRevision.BeforeConvenienceStore && d.Id == "shop" ? PreviousShop(d) : d)
                // Both the facility and its nested Leisure record contribute to historical hashes.
                .Select(d => revision <= CatalogueRevision.BeforeCinemaSeating && d.Id == "multiplex-cinema"
                    ? LeisureCatalog.Facility(LeisureCatalog.EarlierCinema(d.Leisure!, revision == CatalogueRevision.BeforeCinemaSeating)) : d)
                .Select(d => revision == CatalogueRevision.BeforeHotelExpansion && HotelRoomTypes.IsStandard(d.Id)
                    ? HotelRoomTypes.StandardRooms(catalog.Get("hotel-room")).Single(old => old.Id == d.Id) : d)
                .Select(d => revision <= CatalogueRevision.BeforeStationCapacity && d.Id == "subway"
                    ? d with { Operations = d.Operations with { Capacity = PreviousStationCapacity } } : d)
                .Select(d => revision >= CatalogueRevision.BeforeOffices || d.Id != "subway" ? d
                    : d with { Width = ConstructionWorld.LegacySubwayWidth, Height = 1 })
                // Service Room and Security Office predate the optional operations profiles.
                .Select(d => revision >= CatalogueRevision.BeforeSubway || d.Service == null ? d : d with { Service = null })
                .Select(d => revision >= CatalogueRevision.BeforeDining || d.Shop == null ? d : d with { Shop = null })
                .Select(d => revision >= CatalogueRevision.BeforeDecor || d.Residential == null ? d : d with
                {
                    Residential = null,
                    Name = d.Id == "studio" && d.Name == "One-Bedroom Apartment" ? "Studio Apartment" : d.Name,
                    Description = d.Description switch
                    {
                        "A sliding panel separates the bedroom from the dining table. One household leases this four-bay apartment." when d.Id == "studio" =>
                            "Original Studio Apartment. Uses the Home operating model; inspect for staffing, condition, access, and prices.",
                        "A five-bay owner’s apartment with entry storage, a full kitchen and a lounge beside the bedroom." when d.Id == "condo" =>
                            "Original Condominium. Uses the Condo operating model; inspect for staffing, condition, access, and prices.",
                        _ => d.Description
                    }
                })
                .OrderBy(definition => definition.Id, StringComparer.Ordinal)
        }, revision == CatalogueRevision.BeforeWorldwide ? CountryFormat : null);
        return Convert.ToHexString(SHA256.HashData(bytes));
    }

    public static string ForLobbyCatalog(ContentCatalog catalog, bool beforeShopExpansion = false, bool beforeDining = false, bool beforeResidential = false, bool beforeDecor = false, bool beforeLeisure = false, bool beforeServices = false, bool beforeSubway = false, bool beforeOffices = false, bool beforeHotelTypes = false, bool beforeHotelExpansion = false, bool beforeCinemaExpansion = false, bool beforeCinemaSeating = false, bool beforeSmallDecorRooms = false, bool beforeStationCapacity = false, bool beforeUtilities = false, bool beforeConvenienceStore = false, bool beforeElectronicsStore = false, bool beforePrestige = false, bool beforeLocalRooms = false, bool beforeWorldwide = false, bool beforeVideoGameStore = false, bool beforeSportingGoods = false, bool beforeComputerStore = false, bool beforeFashionStores = false)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new
        {
            FacilitiesHash = ForCatalog(catalog, beforeShopExpansion: beforeShopExpansion, beforeDining: beforeDining, beforeResidential: beforeResidential, beforeDecor: beforeDecor, beforeLeisure: beforeLeisure, beforeServices: beforeServices, beforeSubway: beforeSubway, beforeOffices: beforeOffices, beforeHotelTypes: beforeHotelTypes, beforeHotelExpansion: beforeHotelExpansion, beforeCinemaExpansion: beforeCinemaExpansion, beforeCinemaSeating: beforeCinemaSeating, beforeSmallDecorRooms: beforeSmallDecorRooms, beforeStationCapacity: beforeStationCapacity, beforeUtilities: beforeUtilities, beforeConvenienceStore: beforeConvenienceStore, beforeElectronicsStore: beforeElectronicsStore, beforePrestige: beforePrestige, beforeLocalRooms: beforeLocalRooms, beforeWorldwide: beforeWorldwide, beforeVideoGameStore: beforeVideoGameStore, beforeSportingGoods: beforeSportingGoods, beforeComputerStore: beforeComputerStore, beforeFashionStores: beforeFashionStores),
            Variants = catalog.LobbyVariants.OrderBy(v => v.Id, StringComparer.Ordinal)
        });
        return Convert.ToHexString(SHA256.HashData(bytes));
    }
}

public static class ConstructionSaveCodec
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        WriteIndented = true
    };

    public static string Serialize(ConstructionWorld world)
    {
        ArgumentNullException.ThrowIfNull(world);
        return JsonSerializer.Serialize(world.CaptureSnapshot(), Options);
    }

    public static ConstructionWorld Deserialize(ContentCatalog catalog, string json, int siteWidth = ConstructionWorld.Width)
    {
        try
        {
            StrictJson.Validate(json);
            if (JsonNode.Parse(json) is JsonObject root && UpgradeLegacySnapshot(root)) json = root.ToJsonString();
            var snapshot = JsonSerializer.Deserialize<ConstructionSnapshot>(json, Options)
                ?? throw new SaveValidationException("The save is empty.");
            return ConstructionWorld.FromSnapshot(catalog, snapshot, siteWidth);
        }
        catch (JsonException error)
        {
            throw new SaveValidationException($"Invalid save JSON: {error.Message}");
        }
    }

    /// <summary>Version 1 stored structural command ordinals. Preserve them exactly and record no adopted clock.</summary>
    internal static bool UpgradeLegacySnapshot(JsonObject snapshot)
    {
        if (snapshot["schemaVersion"] is not JsonValue value || !value.TryGetValue<int>(out var version) || version != 1)
            return false;
        if (snapshot.ContainsKey("clock")) throw new SaveValidationException("Construction schema 1 cannot contain clock metadata.");
        snapshot["schemaVersion"] = 2;
        snapshot["clock"] = null;
        return true;
    }
}

internal static class StrictJson
{
    internal static void Validate(string json)
    {
        using var document = JsonDocument.Parse(json);
        RequireUniqueNames(document.RootElement);
    }

    internal static void RequireUniqueNames(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
            {
                if (!names.Add(property.Name)) throw new JsonException($"Duplicate property '{property.Name}'.");
                RequireUniqueNames(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var child in element.EnumerateArray()) RequireUniqueNames(child);
        }
    }
}
