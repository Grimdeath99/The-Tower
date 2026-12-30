using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed record SessionSnapshot(int SchemaVersion, string RulesFingerprint, string GeographyFingerprint,
    ConstructionSnapshot World, TransportSnapshot Transport, string LocationId, string SiteId, bool Sandbox,
    long Tick, long NextPersonId, uint RandomState, int Reputation, int CompletedTrips, int PeakPopulation,
    long TodayRevenue, long TodayExpenses, int TodayArrivals, int TodayDepartures, int TodayAbandoned,
    RoomOperation[] Operations, PersonState[] People, DailyReport[] Reports, GameNotice[] Notices, FinanceSnapshot Finance,
    ManagementSnapshot Management)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DailyTrafficSave? DailyTraffic { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ActivityDay? LiveActivity { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CivicCommutes? CivicCommutes { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PrestigeSave? Prestige { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? TowerName { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool HasStarterDeck { get; init; }
    public PopulationSnapshot? Population { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public LeisureSnapshot? Leisure { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public FacilitySnapshot? Facilities { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public OfficeState[]? Offices { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CompanyDirectorySnapshot? Companies { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public HotelServicesSnapshot? HotelServices { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public HotelNight[]? HotelNights { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public UtilitySnapshot? Utilities { get; init; }
    public AnalyticsArchive? Analytics { get; init; }
}

public sealed partial class GameSession
{
    private static readonly JsonSerializerOptions SaveOptions = CreateSaveOptions();
    private static JsonSerializerOptions CreateSaveOptions()
    {
        var resolver = new DefaultJsonTypeInfoResolver();
        resolver.Modifiers.Add(type =>
        {
            if (type.Kind != JsonTypeInfoKind.Object) return;
            foreach (var p in type.Properties)
                if (p.Set != null) p.IsRequired = !(type.Type == typeof(SessionSnapshot) && p.Name is "dailyTraffic" or "liveActivity" or "prestige" or "civicCommutes" or "towerName" or "hasStarterDeck" or "population" or "analytics" or "leisure" or "facilities" or "offices" or "companies" or "hotelServices" or "hotelNights" or "utilities")
                    && !(type.Type == typeof(PendingBillingBatch) && p.Name == "countryRates")
                    && !(type.Type == typeof(ServiceTask) && p.Name is "kitUsed" or "pausedWorkSeconds")
                    && !(type.Type == typeof(HotelBooking) && p.Name == "plan")
                    && !(type.Type == typeof(JourneySnapshot) && p.Name is "stepFree" or "rejoiningQueue" or "heldAtVersion" or "resumedAtTick")
                    && !(type.Type == typeof(StairDefinition) && p.Name is "legacyNarrow" or "powerLost")
                    && !(type.Type == typeof(CarSnapshot) && p.Name is "powerLost" or "stops" or "standbyFloor" or "standbySchedule" or "stopSchedule" or "plannedStops" or "serviceSchedule" or "pendingStops" or "changing" or "positioning" or "returning" or "shaftId" or "slot")
                    && !(type.Type == typeof(BankDefinition) && p.Name == "legacyCarCents")
                    && !(type.Type == typeof(ConstructionSnapshot) && p.Name is "siteWidth" or "skyStructures" or "skyAccessVersion" or "inheritedLevels")
                    && !(type.Type == typeof(RoomOperation) && p.Name is "insulated" or "overtimeDay" or "kitchenNext" or "lastSubwayArrivals")
                    // Existing saves have no demolition departures. Missing means unassigned to this flow.
                    && !(type.Type == typeof(FoodOrder) && p.Name is "memberVisit" or "browseUntil" or "dining")
                    && !(type.Type == typeof(PersonalWallet) && p.Name is "dining" or "savingsMinor")
                    && !(type.Type == typeof(TenantContract) && p.Name is "rentBudgetMinor" or "companyId")
                    && !(type.Type == typeof(OfficeState) && p.Name == "company")
                    && !(type.Type == typeof(CompanyRecord) && p.Name == "conflictingLegacyName")
                    && !(type.Type == typeof(GameNotice) && p.Name == "companyId")
                    && !(type.Type == typeof(CondoOwnership) && p.Name == "purchaseBudgetMinor")
                    && !(type.Type == typeof(BusinessSnapshot) && p.Name == "dining")
                    && !(type.Type == typeof(PersonState) && p.Name == "displacedFromRoomId")
                    && !(type.Type == typeof(Outing) && p.Name == "decor")
                    && !(type.Type == typeof(PopulationSnapshot) && p.Name == "decorVisits")
                    && !(type.Type == typeof(LedgerEntry) && p.Name is "decor" or "addedFloorMask" or "addedLobbyMask"
                        or "previousLobbyMask" or "lobbyHeight" or "lobbyVariantId" or "expandedSubway" or "expandedCinema" or "expandedShop"
                        or "expandedElectronics" or "expandedVideoGames" or "expandedSportingGoods" or "expandedComputerStore"
                        or "expandedFashionStore" or "companyId" or "sky")
                    && !(type.Type == typeof(RoomInstance) && p.Name is "lobbyWidth" or "lobbyHeight" or "legacySubway" or "legacyCinema"
                        or "legacyShop" or "legacyElectronics" or "legacyVideoGames" or "legacySportingGoods" or "legacyComputerStore"
                        or "legacyClothingStore" or "legacyShoeStore" or "legacyChildrensClothing" or "legacyBagsLuggage")
                    && !(type.Type == typeof(LiftMaintenance) && p.Name is "wearUnits" or "windowUsed" or "windowStart")
                    && !(type.Type == typeof(BankSnapshot) && p.Name is "liftMaintenance" or "emptyLanes");
        });
        return new JsonSerializerOptions(SimulationRules.JsonOptions) { TypeInfoResolver = resolver };
    }
    private static string Fingerprint<T>(T value) => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value, SimulationRules.JsonOptions)));

    // Older towers could use adjacent installations. Keep their session's original
    // spacing for both future edits and resaves, without mutating the new-game profile.
    private static SimulationRules BeforeTransitSpacing(SimulationRules current)
    {
        var previous = JsonSerializer.SerializeToNode(current, SimulationRules.JsonOptions)!.AsObject();
        foreach (var placement in previous["transport"]!["placement"]!.AsArray())
            placement!.AsObject().Remove("minimumTransitGapBays");
        return previous.Deserialize<SimulationRules>(SimulationRules.JsonOptions)!;
    }

    public SessionSnapshot CaptureSnapshot() => new(10, Fingerprint(Rules), Fingerprint(Locations.Locations),
        World.CaptureSnapshot(), Transport.CaptureSnapshot(), LocationId, SiteId, Sandbox,
        Tick, _nextPersonId, _randomState, Reputation, CompletedTrips, PeakPopulation,
        _todayRevenue, _todayExpenses, _todayArrivals, _todayDepartures, _todayAbandoned,
        _operations.Values.ToArray(), _people.Values.ToArray(), _reports.ToArray(), _notices.ToArray(),
        new FinanceSnapshot(_billing, _currentPeriodFirstSequence, _financialPeriods.ToArray(), _legacyFinanceThroughSequence,
            _pendingBilling.Select(b => b with { Obligations = b.Obligations.ToArray() }).ToArray()), CaptureManagementSnapshot())
        { Prestige = new(2, _prestige.Copy(), _prestigeEvents.Copy(), _prestigeHotel.Copy()),
            DailyTraffic = CaptureDailyTraffic(), LiveActivity = CaptureLiveActivity(), HasStarterDeck = HasStarterDeck,
            CivicCommutes = CivicCommuteHistory, TowerName = TowerName, Leisure = CaptureLeisure(), Facilities = CaptureFacilities(), Offices = CaptureOffices(), HotelServices = CaptureHotelServices(),
            HotelNights = _hotelNights.Count > 0 ? _hotelNights.ToArray() : null,
            Companies = CaptureCompanies(), Utilities = CaptureUtilities(),
            Population = new(CaptureWallets(), _outings.Values.ToArray(), Activity)
            {
                DecorVisits = _decorVisits.Count == 0 ? null : _decorVisits.Select(item =>
                    new DecorAttendance(item.Key.Id, item.Key.IsPiece, item.Value)).ToArray()
            },
            Analytics = new(1, CaptureTraffic(), CaptureConditions()) };
    public string Serialize() => JsonSerializer.Serialize(CaptureSnapshot(), SaveOptions);
    // The main game already writes integer cents. Only convert a tier-only
    // operation when there is no exact amount. Ambiguous or unknown tiers fail
    // validation instead of silently overriding a custom offer.
    private static bool UpgradeRoomAsks(JsonObject root, JsonObject world, SimulationRules rules)
    {
        if (root["operations"] is not JsonArray operations || world["rooms"] is not JsonArray rooms) return false;
        bool changed = false;
        foreach (var op in operations.OfType<JsonObject>())
        {
            if (op["askingPercent"] == null || op.ContainsKey("priceMinor")) continue;
            if (op["askingPercent"] is not JsonValue ask || !ask.TryGetValue<int>(out int tier) || tier is not (80 or 100 or 120) ||
                op["roomId"] is not JsonValue key || !key.TryGetValue<long>(out long id))
                throw new SaveValidationException("Invalid legacy room price tier or room ID.");
            var room = rooms.OfType<JsonObject>().FirstOrDefault(r => r["id"] is JsonValue field &&
                field.TryGetValue<long>(out long placed) && placed == id);
            if (room?["definitionId"] is not JsonValue definition || !definition.TryGetValue<string>(out string? type) ||
                type == null || rules.For(type) is not { } rule || PriceCategory(rule.Model) == null)
                throw new SaveValidationException("Invalid legacy room price target.");
            op["priceMinor"] = OfficePreset(rule.PriceMinor, tier);
            op.Remove("askingPercent");
            changed = true;
        }
        return changed;
    }

    public static GameSession Deserialize(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations, string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return FromSaveElement(catalog, rules, locations, document.RootElement);
        }
        catch (JsonException ex) { throw new SaveValidationException("Invalid session JSON: " + ex.Message); }
    }

    // Portable saves already have a parsed world. Keep validation identical to
    // standalone sessions without producing another full UTF-16 copy of the JSON.
    internal static GameSession FromSaveElement(ContentCatalog catalog, SimulationRules rules,
        LocationCatalog locations, JsonElement source)
    {
        try
        {
            StrictJson.RequireUniqueNames(source);
            Require(source.ValueKind == JsonValueKind.Object, "Invalid session JSON document.");
            // Tested migration of an earlier standalone construction schema into the live-session format.
            if (source.TryGetProperty("contentFingerprint", out _) && !source.TryGetProperty("world", out _))
            {
                var migrated = new GameSession(catalog, rules, locations);
                var legacyWorld = ConstructionSaveCodec.Deserialize(catalog, source.GetRawText(), migrated.World.SiteWidth);
                Require(legacyWorld.Rooms.All(r => catalog.Get(r.DefinitionId).Local is not { } design ||
                    design.CanBuild(migrated.LocationId, legacyWorld.Rank)), "Invalid local room geography.");
                migrated.World = legacyWorld;
                Require(legacyWorld.SimulationClockTicks is null, "A standalone import cannot contain an active session clock.");
                legacyWorld.SetSimulationClock(migrated.Tick);
                migrated.Transport = new TransportSystem(legacyWorld, rules.Transport, migrated.ClockOriginSeconds);
                migrated.AttachTraffic();
                migrated.SynchronizeConstruction();
                migrated.Notice("Imported construction save. Historical construction times remain command ordinals; simulation starts at Day 1, 07:55.", "Migration");
                return migrated;
            }
            Require(source.TryGetProperty("schemaVersion", out var schema)
                && schema.ValueKind == JsonValueKind.Number && schema.TryGetInt32(out var version)
                && version is >= 2 and <= 10, "Unsupported session save version.");
            var legacyClock = false;
            var legacyFinance = false;
            var legacyManagement = false;
            var legacyOwnership = false;
            var legacyRetail = false;
            var legacyTransport = false;
            var legacyAccess = false;
            var legacyPlacement = false;
            JsonObject? upgraded = null;
            if (JsonObject.Create(source) is { } root && root["world"] is JsonObject worldJson)
            {
                if (root["schemaVersion"]?.GetValue<int>() is >= 2 and <= 8)
                    Require(worldJson["schemaVersion"]?.GetValue<int>() is 1 or 2,
                        "A legacy session cannot contain newer floor-span history.");
                legacyClock = ConstructionSaveCodec.UpgradeLegacySnapshot(worldJson);
                if (root["schemaVersion"]?.GetValue<int>() == 2)
                {
                    Require(!root.ContainsKey("finance"), "A legacy session cannot contain newer financial metadata.");
                    legacyFinance = true;
                    root["schemaVersion"] = 3;
                    root["finance"] = JsonSerializer.SerializeToNode(new FinanceSnapshot(new BillingSchedule(0, 0, 86400 - LegacyClockOrigin), 1, [], 0, []), SaveOptions);
                }
                if (root["schemaVersion"]?.GetValue<int>() == 3)
                {
                    Require(!root.ContainsKey("management"), "A legacy session cannot contain newer management state.");
                    legacyManagement = true;
                    root["schemaVersion"] = 4;
                    root["management"] = JsonSerializer.SerializeToNode(EmptyManagementSnapshot(), SaveOptions);
                    if (root["finance"] is JsonObject finance && finance["pendingBatches"] is JsonArray batches)
                        foreach (var batch in batches.OfType<JsonObject>())
                            if (batch["obligations"] is JsonArray obligations)
                                foreach (var obligation in obligations.OfType<JsonObject>())
                                    if (!obligation.ContainsKey("tenantId")) obligation["tenantId"] = null;
                }
                if (root["schemaVersion"]?.GetValue<int>() == 4)
                {
                    Require(root["management"] is JsonObject, "Missing authoritative management state.");
                    var management = root["management"]!.AsObject();
                    Require(legacyManagement || !management.ContainsKey("ownership"), "A legacy session cannot contain newer ownership state.");
                    legacyOwnership = true;
                    root["schemaVersion"] = 5;
                    management["ownership"] = JsonSerializer.SerializeToNode(new OwnershipSnapshot(1, 0, []), SaveOptions);
                }
                if (root["schemaVersion"]?.GetValue<int>() == 5)
                {
                    Require(root["management"] is JsonObject, "Missing authoritative management state.");
                    var management = root["management"]!.AsObject();
                    Require(legacyManagement || !management.ContainsKey("retail"), "A legacy session cannot contain newer retail state.");
                    legacyRetail = true;
                    root["schemaVersion"] = 6;
                    management["retail"] = JsonSerializer.SerializeToNode(EmptyRetailSnapshot(), SaveOptions);
                    if (management["businesses"] is JsonObject businesses && businesses["foodOrders"] is JsonArray orders)
                        foreach (var order in orders.OfType<JsonObject>())
                        {
                            Require(!order.ContainsKey("productId") && !order.ContainsKey("agreedServiceSeconds"), "A legacy purchase cannot contain newer product terms.");
                            order["productId"] = ""; order["agreedServiceSeconds"] = 0;
                        }
                }
                if (root["schemaVersion"]?.GetValue<int>() == 6)
                {
                    Require(root["transport"] is JsonObject, "Missing authoritative transport state.");
                    UpgradeLegacyTransportJson(root["transport"]!.AsObject());
                    legacyTransport = true;
                    root["schemaVersion"] = 7;
                }
                if (root["schemaVersion"]?.GetValue<int>() == 7)
                {
                    UpgradeLegacyActivityJson(root, rules.Transport, legacyManagement);
                    legacyAccess = true;
                    root["schemaVersion"] = 8;
                }
                if (root["schemaVersion"]?.GetValue<int>() == 8)
                {
                    UpgradeLegacyPlacementJson(root);
                    legacyPlacement = true;
                    root["schemaVersion"] = 9;
                }
                if (UpgradeRoomAsks(root, worldJson, rules) || legacyClock || legacyFinance || legacyManagement || legacyOwnership || legacyRetail || legacyTransport || legacyAccess || legacyPlacement) upgraded = root;
            }
            var save = (upgraded == null ? source.Deserialize<SessionSnapshot>(SaveOptions) : upgraded.Deserialize<SessionSnapshot>(SaveOptions))
                ?? throw new SaveValidationException("Empty session save.");
            Require(!source.TryGetProperty("companies", out _) || save.Companies != null, "Missing company directory.");
            Require(save.SchemaVersion is 9 or 10 && (save.SchemaVersion == 9 || save.Population != null), "Unsupported session save version.");
            Require(save.TowerName == null || ValidTowerName(save.TowerName), "Invalid tower name.");
            Require(save.World != null, "Missing construction snapshot.");
            var revision = ContentFingerprint.RevisionOf(catalog, save.World!);
            var fingerprintRules = RulesForSavedCatalogue(catalog, revision, rules, save.Prestige == null);
            // Before schema 9 both connections were one bay. Later profiles widened
            // stairs and escalators separately, including in resaved no-gap towers.
            bool narrowStairs = legacyPlacement;
            bool narrowEscalators = legacyPlacement;
            bool addedReturns = legacyPlacement;
            bool MatchesPlacement(SimulationRules profile)
            {
                if (save.RulesFingerprint == Fingerprint(profile)) return true;
                var previous = JsonSerializer.SerializeToNode(profile, SimulationRules.JsonOptions)!;
                var transport = previous["transport"]!.AsObject();
                var placements = transport["placement"]!.AsArray();
                JsonNode Placement(TransportFamily family) =>
                    placements.Single(p => p!["family"]!.GetValue<string>() == family.ToString())!;
                var stair = Placement(TransportFamily.Stair);
                var escalator = Placement(TransportFamily.Escalator);
                int stairWidth = stair["widthBays"]!.GetValue<int>();
                int escalatorWidth = escalator["widthBays"]!.GetValue<int>();
                // The old single-lane profile normally omitted false from its
                // fingerprint. Accept explicit false too, checking all other fields.
                foreach (var (oldStairs, oldEscalators) in new[] { (false, false), (false, true), (true, true), (true, false) })
                {
                    if (oldStairs && stairWidth != 3 || oldEscalators && escalatorWidth != 3) continue;
                    stair["widthBays"] = oldStairs ? 1 : stairWidth;
                    escalator["widthBays"] = oldEscalators ? 1 : escalatorWidth;
                    transport["escalatorIncludesReturnLane"] = true;
                    if (!(oldStairs || oldEscalators) || save.RulesFingerprint != Fingerprint(previous))
                    {
                        transport.Remove("escalatorIncludesReturnLane");
                        if (save.RulesFingerprint != Fingerprint(previous))
                        {
                            transport["escalatorIncludesReturnLane"] = false;
                            if (save.RulesFingerprint != Fingerprint(previous)) continue;
                        }
                        addedReturns = true;
                    }
                    narrowStairs = oldStairs;
                    narrowEscalators = oldEscalators;
                    return true;
                }
                return false;
            }
            bool originalSpacing = legacyPlacement || !MatchesPlacement(fingerprintRules);
            if (originalSpacing) rules = BeforeTransitSpacing(rules);
            Require((legacyRetail
                    ? save.RulesFingerprint == LegacyRulesFingerprint(fingerprintRules, false)
                        || legacyManagement && save.RulesFingerprint == LegacyRulesFingerprint(fingerprintRules, true)
                    : legacyAccess ? save.RulesFingerprint == LegacyTransportRulesFingerprint(fingerprintRules)
                    : legacyPlacement ? save.RulesFingerprint == LegacyPlacementRulesFingerprint(fingerprintRules)
                    : !originalSpacing || MatchesPlacement(BeforeTransitSpacing(fingerprintRules)))
                && save.GeographyFingerprint == Fingerprint(locations.Locations), "This save uses different balance or geography definitions.");
            Require(save.World != null && save.Transport != null && save.Operations != null && save.People != null && save.Reports != null && save.Notices != null, "Missing session state.");
            Require(save.Tick is >= 0 and <= 315360000 && save.NextPersonId > 0 && save.RandomState != 0, "Invalid clock, ID, or random state.");
            Require(save.Reputation is >= 0 and <= 100 && save.CompletedTrips >= 0 && save.PeakPopulation >= 0 && save.TodayRevenue >= 0 && save.TodayExpenses >= 0
                && save.TodayArrivals >= 0 && save.TodayDepartures >= 0 && save.TodayAbandoned >= 0, "Invalid session counters.");
            var site = locations.Get(save.LocationId).GetSite(save.SiteId);
            var world = ConstructionWorld.FromSnapshot(catalog, save.World!, site.BuildableBays);
            Require(!save.HasStarterDeck || world.SiteWidth >= LocalTowerScenario.DeckWidth, "Starter deck exceeds the site.");
            Require(legacyClock || world.SimulationClockTicks == save.Tick, "Construction and session clocks disagree.");
            if (legacyClock) world.SetSimulationClock(save.Tick);
            Require(save.Transport!.SchemaVersion is 4 or 5 or 6 or 7, "Current sessions require the current transport schema.");
            TransportSystem transport;
            try { transport = TransportSystem.RestoreSnapshot(world, save.Transport, rules.Transport, narrowStairs, narrowEscalators, addedReturns,
                ClockOriginFor(save.LocationId)); }
            catch (ArgumentException ex) { throw new SaveValidationException(ex.Message); }
            Require(save.Transport!.CurrentTick == save.Tick, "Transport and world clocks disagree.");
            var session = new GameSession(catalog, rules, locations, save.LocationId, save.SiteId, save.Sandbox)
            {
                World = world, Transport = transport, Tick = save.Tick, _nextPersonId = save.NextPersonId, TowerName = save.TowerName,
                HasStarterDeck = save.HasStarterDeck,
                _randomState = save.RandomState, Reputation = save.Reputation, CompletedTrips = save.CompletedTrips,
                PeakPopulation = save.PeakPopulation, _todayRevenue = save.TodayRevenue, _todayExpenses = save.TodayExpenses,
                _todayArrivals = save.TodayArrivals, _todayDepartures = save.TodayDepartures, _todayAbandoned = save.TodayAbandoned
            };
            session._notices.Clear();
            foreach (var op in save.Operations!)
            {
                Require(op != null && world.Rooms.Any(r => r.Id == op.RoomId) && !session._operations.ContainsKey(op.RoomId), "Unknown or duplicate room operation.");
                Require(session.ValidAskingPrice(op!.RoomId, op.PriceMinor) && op.Staff is >= 0 and <= 20 && op.Condition is >= 0 and <= 100 && op.Cleanliness is >= 0 and <= 100
                    && op.LastRentDay >= -1 && op.LastArrivalTick <= save.Tick && op.LastArrivalTick >= -86400 && op.CondoSaleMinor >= 0 && op.GrossRevenueMinor >= 0 && op.CostsMinor >= 0
                    && op.Film is >= 0 and <= 2 && op.NextEventTick >= 0, "Invalid operating state.");
                Require(!op.CondoSold || rules.For(session.Room(op.RoomId)!.DefinitionId)?.Model == "Condo", "Ownership on a non-condominium.");
                if (op.LastSubwayArrivals is int arrivals)
                {
                    Require(session.Room(op.RoomId)!.DefinitionId == "subway" && op.LastArrivalTick >= 0 &&
                        arrivals >= 0 && arrivals <= rules.For("subway")!.Capacity,
                        "Invalid subway arrival count.");
                }
                session.ValidateOvertime(op);
                session._operations.Add(op.RoomId, op);
            }
            Require(session._operations.Count == world.Rooms.Count, "The save does not contain exactly one operation per room.");
            session.RestoreUtilities(save.Utilities);
            foreach (var person in save.People!)
            {
                Require(person != null && person.Id > 0 && person.Id < save.NextPersonId && !session._people.ContainsKey(person.Id), "Invalid or duplicate person ID.");
                Require(session._operations.ContainsKey(person!.RoomId) && Enum.IsDefined(person.Activity) && person.CreatedAt >= 0 && person.CreatedAt <= save.Tick && person.ActionAt >= 0
                    && person.Satisfaction is >= 0 and <= 100, "Invalid person location or schedule.");
                Require(new[] { "Worker", "Resident", "Owner", "Guest", "Customer", "Driver", "Audience", "Attendee", "Tourist", "Staff" }.Contains(person.Role), "Unknown person role.");
                Require(person.ServiceTargetId == null || person.Role == "Staff" && session._operations.ContainsKey(person.ServiceTargetId.Value), "Invalid service assignment.");
                Require(transport.JourneyFor(person.Id) != null, "A person has no recoverable journey state.");
                if (person.IsDisplaced) session.ValidateDisplacement(person);
                session._people.Add(person.Id, person);
            }
            session.RestoreDecorConstruction();
            session.RestoreDecorPieces();
            session.RestoreOutings(save.Population);
            session.RestoreLeisure(save.Leisure, fingerprintRules);
            session.RestoreFacilities(save.Facilities);
            session.ValidateTrafficOwners(save.DailyTraffic);
            session.RestoreDailyTraffic(save.DailyTraffic);
            session.RestoreLiveActivity(save.LiveActivity);
            foreach (var room in world.Rooms)
            {
                var op = session._operations[room.Id]; var rule = rules.For(room.DefinitionId);
                Require(rule != null && session.ReservedCapacity(room.Id) <= session.FacilityCapacity(room.Id), "Room reservations exceed capacity.");
                Require(op.ReservationPersonId == null || session._people.TryGetValue(op.ReservationPersonId.Value, out var guest) && session.AssignmentRoom(guest) == room.Id && guest.Role == "Guest", "Invalid hotel reservation.");
                if (catalog.Get(room.DefinitionId).Local is { } local)
                    Require(local.CanBuild(save.LocationId, world.Rank), "Invalid local room geography.");
                if (room.DefinitionId == "dock") Require(locations.ValidateDock(save.LocationId, save.SiteId, world.Rank).Success && room.Floor == 0, "Invalid dock geography.");
                // The new rank-four permit applies when buying a station. Previously built concourses
                // remain on their original sites, including after a second save and reload.
                if (room.DefinitionId == "subway") Require(locations.ValidateSubway(save.LocationId, save.SiteId, world.Rank, relaxRankGate: room.LegacySubway).Success
                    && room.Floor + world.RoomHeight(room) <= 0, "Invalid subway geography.");
                var placement = transport.ValidateRoomFootprint(room.X, room.Floor, world.RoomWidth(room), world.RoomHeight(room));
                Require(placement.Success, placement.Message);
            }
            Require(save.Reports!.Length <= 90 && save.Notices!.Length <= 60, "Report history exceeds limits.");
            foreach (var report in save.Reports!)
            {
                Require(report != null && report.Day >= 1 && report.Day < session.Day && report.RevenueMinor >= 0 && report.ExpensesMinor >= 0
                    && report.Arrivals >= 0 && report.Departures >= 0 && report.Abandoned >= 0 && report.Satisfaction is >= 0 and <= 100, "Invalid daily report.");
                session._reports.Add(report!);
            }
            Require(session._reports.Select(r => r.Day).SequenceEqual(session._reports.Select(r => r.Day).Distinct().Order()), "Daily reports must be unique and ordered.");
            foreach (var notice in save.Notices!)
            {
                Require(notice != null && notice.Tick >= 0 && notice.Tick <= save.Tick && !string.IsNullOrWhiteSpace(notice.Text) && !string.IsNullOrWhiteSpace(notice.Kind), "Invalid notification.");
                session._notices.Add(notice!);
            }
            session.RestoreFinances(save.Finance, legacyFinance, revision == CatalogueRevision.BeforeWorldwide);
            session.RestoreCompanyDirectory(save.Companies);
            session.RestoreManagementSnapshot(save.Management, legacyManagement, legacyOwnership, legacyRetail);
            session.ValidateWorkStock();
            session.RestoreWallets(save.Population?.Wallets);
            session.RestoreShoppingHistory();
            session.ConnectCompanies(save);
            session.RestoreOffices(save.Offices);
            session.RestoreTrafficLinks(save.DailyTraffic);
            session.RestoreHotelServices(save.HotelServices);
            session.RestoreHotelNights(save.HotelNights);
            session.ValidateOutings();
            session.ValidateTickets();
            if (save.CivicCommutes is { } history)
            {
                bool Valid(CommuteSample? sample) => sample != null && sample.Day >= 1 && sample.Day <= session.Day
                    && sample.Arrivals > 0 && sample.Arrivals <= session.CompletedTrips
                    && sample.TotalSeconds >= 0 && sample.TotalSeconds <= sample.Arrivals * 86400L;
                Require(session.IsCivicCenter && Valid(history.First) && Valid(history.Latest)
                    && history.First.Day <= history.Latest.Day
                    && (history.First.Day != history.Latest.Day || history.First == history.Latest), "Invalid Civic Center commute history.");
                session.CivicCommuteHistory = history;
            }
            Require(save.Analytics == null || save.Analytics is { Version: 1, Traffic: not null, Conditions: not null },
                "Unsupported or incomplete analytics archive.");
            session.RestoreTraffic(save.Analytics?.Traffic);
            session.RestoreConditions(save.Analytics?.Conditions);
            session.RestorePrestige(save.Prestige, source.TryGetProperty("prestige", out _));
            return session;
        }
        catch (JsonException ex) { throw new SaveValidationException("Invalid session JSON: " + ex.Message); }
        catch (OverflowException) { throw new SaveValidationException("Saved financial totals exceed the supported monetary range."); }
    }
    private static void Require([System.Diagnostics.CodeAnalysis.DoesNotReturnIf(false)] bool value, string error)
    { if (!value) throw new SaveValidationException(error); }
}
