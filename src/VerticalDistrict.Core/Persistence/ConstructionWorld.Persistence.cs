using System.Numerics;
using VerticalDistrict.Core.Persistence;

namespace VerticalDistrict.Core;

public sealed partial class ConstructionWorld
{
    public ConstructionSnapshot CaptureSnapshot()
    {
        var skyHistory = _ledger.Any(e => e.Sky != null);
        var lobbyHistory = _ledger.Any(e => e.AddedLobbyMask.HasValue);
        var schema = skyHistory ? 5 : lobbyHistory ? 4 : _ledger.Any(e => e.AddedFloorMask.HasValue) ? 3 : 2;
        var fingerprint = skyHistory ? ContentFingerprint.ForSkyCatalog(Catalog)
            : lobbyHistory ? ContentFingerprint.ForLobbyCatalog(Catalog) : ContentFingerprint.ForCatalog(Catalog);
        return new(schema, fingerprint, StartingCashMinor, CashMinor, Rank, _nextRoomId, _commandSequence,
            TopologyVersion, _floorMasks.Keys.ToArray(), _rooms.ToArray(), _ledger.ToArray(), _clock)
        {
            InheritedLevels = InheritedLevels, SiteWidth = SiteWidth, SkyStructures = skyHistory ? _sky.ToArray() : null, SkyAccessVersion = _skyAccessVersion
        };
    }

    /// <summary>Validates a detached candidate completely before returning a replacement world.</summary>
    public static ConstructionWorld FromSnapshot(ContentCatalog catalog, ConstructionSnapshot snapshot, int siteWidth = Width)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(snapshot);
        RequireSave(snapshot.SchemaVersion is >= 1 and <= 5, "Unsupported construction save schema; supported versions are 1 through 5.");
        RequireSave(snapshot.SchemaVersion != 1 || snapshot.Clock is null, "Construction schema 1 cannot contain clock metadata.");
        var revision = ContentFingerprint.RevisionOf(catalog, snapshot);
        RequireSave(snapshot.StartingCashMinor >= 0, "Starting cash cannot be negative.");
        RequireSave(snapshot.Rank is >= 1 and <= 7, "Save rank is outside 1 through 7.");
        RequireSave(snapshot.NextRoomId > 0 && snapshot.CommandSequence >= 0 && snapshot.TopologyVersion >= 0,
            "Save IDs, command sequence, or topology version are invalid.");
        RequireSave(snapshot.Clock is null || (snapshot.Clock.CurrentTick >= 0 && snapshot.Clock.FirstSimulationSequence > 0
            && snapshot.Clock.FirstSimulationSequence - 1 <= snapshot.CommandSequence), "Save simulation clock or adoption sequence is invalid.");
        RequireSave(snapshot.Floors is not null && snapshot.Rooms is not null && snapshot.Ledger is not null,
            "Save floors, rooms, and ledger are required.");
        var floors = snapshot.Floors!.ToArray();
        var rooms = snapshot.Rooms!.ToArray();
        var ledger = snapshot.Ledger!.ToArray();
        if (revision < CatalogueRevision.BeforeOffices)
        {
            // Migrate on the detached copy only. Neither historical ledger amounts nor
            // unrelated entities need to move to make room for the larger station.
            for (int i = 0; i < rooms.Length; i++)
                if (rooms[i] is { DefinitionId: "subway" } compact)
                    rooms[i] = compact with { LegacySubway = true };
        }
        if (revision <= CatalogueRevision.BeforeCinemaExpansion)
        {
            // Never take a neighbouring bay or add a new floor when loading an existing show.
            for (int i = 0; i < rooms.Length; i++)
                if (rooms[i] is { DefinitionId: "multiplex-cinema" } cinema)
                    rooms[i] = cinema with { LegacyCinema = true };
        }
        if (revision <= CatalogueRevision.BeforeFashionStores)
        {
            // Existing shops can share a wall with a neighbour or end at the parcel edge.
            for (int i = 0; i < rooms.Length; i++)
            {
                if (rooms[i] is { DefinitionId: "clothing-store" } clothing)
                    rooms[i] = clothing with { LegacyClothingStore = true };
                else if (rooms[i] is { DefinitionId: "shoe-store" } shoes)
                    rooms[i] = shoes with { LegacyShoeStore = true };
                else if (rooms[i] is { DefinitionId: "childrens-clothing" } kids)
                    rooms[i] = kids with { LegacyChildrensClothing = true };
                else if (rooms[i] is { DefinitionId: "bags-luggage" } bags)
                    rooms[i] = bags with { LegacyBagsLuggage = true };
                else if (revision <= CatalogueRevision.BeforeComputerStore && rooms[i] is { DefinitionId: "computer-store" } computer)
                    rooms[i] = computer with { LegacyComputerStore = true };
                else if (revision <= CatalogueRevision.BeforeSportingGoods && rooms[i] is { DefinitionId: "sporting-goods" } sportingGoods)
                    rooms[i] = sportingGoods with { LegacySportingGoods = true };
                else if (revision <= CatalogueRevision.BeforeVideoGameStore && rooms[i] is { DefinitionId: "video-games" } games)
                    rooms[i] = games with { LegacyVideoGames = true };
                else if (revision <= CatalogueRevision.BeforeElectronicsStore && rooms[i] is { DefinitionId: "electronics" } electronics)
                    rooms[i] = electronics with { LegacyElectronics = true };
                else if (revision <= CatalogueRevision.BeforeConvenienceStore && rooms[i] is { DefinitionId: "shop" } shop)
                    rooms[i] = shop with { LegacyShop = true };
            }
        }
        RequireSave((snapshot.SchemaVersion == 5) == ledger.Any(e => e?.Sky != null)
            && (snapshot.SchemaVersion == 5) == (snapshot.SkyStructures != null)
            && (snapshot.SchemaVersion == 5 ? snapshot.SkyAccessVersion >= 0 : snapshot.SkyAccessVersion == 0),
            "Sky structures and construction history disagree.");
        RequireSave(snapshot.SchemaVersion == 5 ||
            (snapshot.SchemaVersion == 4) == ledger.Any(e => e?.Category is "Construction.Lobby" or "Construction.LobbyExtension")
            && (snapshot.SchemaVersion == 4 || (snapshot.SchemaVersion == 3) == ledger.Any(e => e?.AddedFloorMask != null)),
            "The construction schema and floor or lobby history disagree.");
        RequireSave(floors.Length is >= 1 and <= MaxFloor - MinFloor + 1, "Save has an invalid number of floors.");
        int former = ContentFingerprint.PreviousRanks[snapshot.Rank - 1].AboveGroundFloorCap;
        int inherited = snapshot.InheritedLevels;
        if (revision <= CatalogueRevision.BeforePrestige && ledger.Any(e => e?.Floor >= catalog.GetRank(snapshot.Rank).AboveGroundFloorCap))
            inherited = former;
        RequireSave(inherited >= 0 && inherited <= former, "Invalid inherited building height.");
        var cap = Math.Max(inherited, catalog.GetRank(snapshot.Rank).AboveGroundFloorCap);
        RequireSave(floors.Contains(0) && floors.SequenceEqual(floors.Distinct().OrderBy(x => x)),
            "Save floors must be unique, sorted, and include ground.");
        // A ceiling can support a slab over open rows. Replay validates support by bay and in purchase order.
        foreach (var floor in floors)
            RequireSave(floor >= MinFloor && floor <= MaxFloor && floor < cap, "Save floor exceeds world or rank limits.");
        RequireSave(snapshot.SiteWidth is null or >= LegacyWidth and <= MaximumSiteWidth, "Invalid saved site width.");
        // These are absolute bay counts. Loading can grant land but never add a paid floor or move an entity.
        var candidate = new ConstructionWorld(catalog, snapshot.StartingCashMinor, snapshot.Rank,
            Math.Max(siteWidth, snapshot.SiteWidth ?? LegacyWidth));
        var occupied = new HashSet<(int X, int Floor)>();
        var liveRooms = new Dictionary<long, RoomInstance>();
        long previousRoomId = 0;
        foreach (var room in rooms)
        {
            RequireSave(room is not null, "Save contains a null room.");
            RequireSave(room!.Id > previousRoomId && room.Id < snapshot.NextRoomId,
                "Save room IDs must be positive, unique, ordered, and below the next ID.");
            previousRoomId = room.Id;
            RequireSave(!string.IsNullOrWhiteSpace(room.DefinitionId) && catalog.TryGet(room.DefinitionId, out _),
                "Save contains an unknown room definition.");
            var definition = catalog.Get(room.DefinitionId);
            RequireSave(ContentFingerprint.Includes(revision, definition), "This room did not exist in the saved catalogue.");
            RequireSave(!room.LegacySubway || room.DefinitionId == "subway", "Only subway stations can use the legacy footprint.");
            RequireSave(!room.LegacyCinema || room.DefinitionId == "multiplex-cinema", "Only Cinema can use the compact auditorium.");
            RequireSave(!room.LegacyShop || room.DefinitionId == "shop", "Only a Convenience Store can keep a compact shop footprint.");
            RequireSave(!room.LegacyElectronics || room.DefinitionId == "electronics", "Only an Electronics Store can keep a compact showroom.");
            RequireSave(!room.LegacyVideoGames || room.DefinitionId == "video-games", "Only a Video Game Store can keep a compact games shop.");
            RequireSave(!room.LegacySportingGoods || room.DefinitionId == "sporting-goods", "Only a Sporting Goods Store can use a compact sports shop.");
            RequireSave(!room.LegacyComputerStore || room.DefinitionId == "computer-store", "Only a Computer Store can use the compact computer showroom.");
            RequireSave(!room.LegacyClothingStore || room.DefinitionId == "clothing-store", "Invalid compact Clothing Store.");
            RequireSave(!room.LegacyShoeStore || room.DefinitionId == "shoe-store", "Invalid compact Shoe Store.");
            RequireSave(!room.LegacyChildrensClothing || room.DefinitionId == "childrens-clothing", "Invalid compact Children's Clothing Store.");
            RequireSave(!room.LegacyBagsLuggage || room.DefinitionId == "bags-luggage", "Invalid compact Bags & Luggage Shop.");
            RequireSave(definition.MinimumRank <= snapshot.Rank, "Save contains a rank-locked room.");
            // Legacy lobbies really were fixed catalogue rooms, including upper transfer rooms.
            // Only a new purchase or an explicit extension introduces variable dimensions on G.
            if (room.LobbyWidth.HasValue || room.LobbyHeight.HasValue)
                RequireSave(snapshot.SchemaVersion >= 4 && room.DefinitionId == "lobby" && room.Floor == 0
                    && room.LobbyWidth >= 1 && room.LobbyWidth <= candidate.SiteWidth && room.LobbyHeight is >= 1 and <= 3,
                    "Save contains invalid lobby dimensions or base.");
            int width = candidate.RoomWidth(room), height = candidate.RoomHeight(room);
            RequireSave(room.X >= 0 && (long)room.X + width <= candidate.SiteWidth, "Save room exceeds building width.");
            RequireSave(room.Floor >= MinFloor && (long)room.Floor + height - 1 <= MaxFloor
                && (long)room.Floor + height - 1 < cap, "Save room exceeds world or rank floor limits.");
            for (var floor = room.Floor; floor < room.Floor + height; floor++)
            {
                if (floor == room.Floor || !room.LobbyHeight.HasValue)
                    RequireSave(floors.Contains(floor), "Save room lacks support for its full footprint.");
                for (var x = room.X; x < room.X + width; x++)
                    RequireSave(occupied.Add((x, floor)), "Save room footprints overlap.");
            }
            liveRooms.Add(room.Id, room);
        }
        candidate.InheritedLevels = inherited;
        candidate.AuthoringLayout = true;
        candidate.ReplaySavedLedger(snapshot, ledger, floors, liveRooms, revision);
        candidate.AuthoringLayout = false;
        if (snapshot.SkyStructures != null) candidate.RestoreSkyState(snapshot.SkyStructures, snapshot.SkyAccessVersion);
        RequireSave(candidate._rooms.SequenceEqual(rooms), "Save room dimensions or locations differ from their construction history.");
        candidate.CashMinor = snapshot.CashMinor;
        candidate._nextRoomId = snapshot.NextRoomId;
        candidate._commandSequence = snapshot.CommandSequence;
        candidate.TopologyVersion = snapshot.TopologyVersion;
        candidate._clock = snapshot.Clock;
        return candidate;
    }

    private void ReplaySavedLedger(ConstructionSnapshot snapshot, LedgerEntry[] ledger, int[] floors,
        Dictionary<long, RoomInstance> liveRooms, CatalogueRevision revision)
    {
        var coverage = _floorMasks;
        var catalog = Catalog;
        RequireSave(snapshot.CommandSequence == ledger.LongLength, "Save command sequence does not match its ledger.");
        var balance = snapshot.StartingCashMinor;
        long sequence = 0;
        var topology = 0;
        long previousSimulationStamp = 0;
        var historicRooms = new Dictionary<long, (LedgerEntry Purchase, int Height)>();
        // A fixed lobby's historical X is recoverable even after it was widened to the left
        // or later removed. Validate the first previous mask against the original catalogue size.
        var priorSpans = ledger.Where(e => e?.Category == "Construction.LobbyExtension" && e.EntityId.HasValue)
            .GroupBy(e => e.EntityId!.Value).ToDictionary(g => g.Key, g => g.First().PreviousLobbyMask);
        foreach (var transaction in ledger)
        {
            RequireSave(transaction is not null, "Save contains a null ledger entry.");
            var entry = transaction!;
            RequireSave(entry.Sequence == ++sequence && entry.TimestampTicks >= 0,
                "Save ledger sequences must be consecutive and times cannot be negative.");
            RequireSave(!string.IsNullOrWhiteSpace(entry.Category) && !string.IsNullOrWhiteSpace(entry.Description)
                && entry.EntityId is not <= 0, "Save ledger metadata is invalid.");
            RequireSave(!entry.ExpandedSubway || revision >= CatalogueRevision.BeforeOffices && entry.Category == "Construction.Room"
                && entry.AmountMinor == -catalog.Get("subway").CostMinor, "Invalid subway station purchase marker.");
            RequireSave(!entry.ExpandedCinema || revision > CatalogueRevision.BeforeCinemaExpansion && !entry.ExpandedSubway
                && entry.Category == "Construction.Room" && catalog.TryGet("multiplex-cinema", out var cinema)
                && cinema!.Width > LegacyCinemaWidth && entry.AmountMinor == -cinema.CostMinor, "Invalid Cinema purchase marker.");
            RequireSave(!entry.ExpandedShop || revision > CatalogueRevision.BeforeConvenienceStore
                && !entry.ExpandedSubway && !entry.ExpandedCinema && entry.Category == "Construction.Room"
                && catalog.TryGet("shop", out var shop) && shop!.Width > LegacyShopWidth
                && entry.AmountMinor == -shop.CostMinor, "Invalid Convenience Store purchase marker.");
            RequireSave(!entry.ExpandedElectronics || revision > CatalogueRevision.BeforeElectronicsStore
                && !entry.ExpandedSubway && !entry.ExpandedCinema && !entry.ExpandedShop && entry.Category == "Construction.Room"
                && catalog.TryGet("electronics", out var electronics) && electronics!.Width > LegacyElectronicsWidth
                && entry.AmountMinor == -electronics.CostMinor, "Invalid Electronics Store purchase marker.");
            RequireSave(!entry.ExpandedVideoGames || revision > CatalogueRevision.BeforeVideoGameStore
                && !entry.ExpandedSubway && !entry.ExpandedCinema && !entry.ExpandedShop && !entry.ExpandedElectronics
                && entry.Category == "Construction.Room" && catalog.TryGet("video-games", out var games)
                && games!.Width > LegacyVideoGamesWidth && entry.AmountMinor == -games.CostMinor, "Invalid Video Game Store purchase marker.");
            RequireSave(!entry.ExpandedSportingGoods || revision > CatalogueRevision.BeforeSportingGoods
                && !entry.ExpandedSubway && !entry.ExpandedCinema && !entry.ExpandedShop && !entry.ExpandedElectronics && !entry.ExpandedVideoGames
                && entry.Category == "Construction.Room" && catalog.TryGet("sporting-goods", out var sportingGoods)
                && sportingGoods!.Width > LegacySportingGoodsWidth && entry.AmountMinor == -sportingGoods.CostMinor, "Invalid Sporting Goods Store purchase marker.");
            RequireSave(!entry.ExpandedComputerStore || revision > CatalogueRevision.BeforeComputerStore
                && !entry.ExpandedSubway && !entry.ExpandedCinema && !entry.ExpandedShop && !entry.ExpandedElectronics
                && !entry.ExpandedVideoGames && !entry.ExpandedSportingGoods && entry.Category == "Construction.Room"
                && catalog.TryGet("computer-store", out var computer) && computer!.Width > LegacyComputerStoreWidth
                && entry.AmountMinor == -computer.CostMinor, "Invalid Computer Store purchase marker.");
            if (entry.ExpandedFashionStore is { } fashionId)
                RequireSave(revision > CatalogueRevision.BeforeFashionStores && IsExpandedFashionStore(fashionId)
                    && !entry.ExpandedSubway && !entry.ExpandedCinema && !entry.ExpandedShop && !entry.ExpandedElectronics
                    && !entry.ExpandedVideoGames && !entry.ExpandedSportingGoods && !entry.ExpandedComputerStore
                    && entry.Category == "Construction.Room" && catalog.TryGet(fashionId, out var fashion)
                    && fashion!.Width > LegacyFashionStoreWidth && entry.AmountMinor == -fashion.CostMinor,
                    "Invalid fashion store purchase marker.");
            RequireSave(entry.AddedFloorMask == null || entry.Category == "Construction.Floor"
                && entry.AddedFloorMask > 0 && entry.AddedFloorMask <= SiteMask && entry.AddedFloorMask != LegacySlab,
                "Only partial floor purchases carry a nonempty mask of added bays.");
            RequireSave(entry.Category is "Construction.Lobby" or "Construction.LobbyExtension"
                || entry.AddedLobbyMask == null && entry.PreviousLobbyMask == null && entry.LobbyHeight == null && entry.LobbyVariantId == null,
                "Only lobby purchases carry lobby geometry and a variant.");
            RequireSave((entry.Category is "Construction.SkyLobby" or "Construction.Skybridge" or "Construction.SkyResize"
                or "Demolition.Sky" or "Construction.SkyUndo") == (entry.Sky != null), "Invalid Sky Lobby or Skybridge ledger data.");
            CashMinor = balance;
            try { balance = checked(balance + entry.AmountMinor); }
            catch (OverflowException) { throw new SaveValidationException("Save ledger balance overflows."); }
            RequireSave(entry.BalanceAfterMinor == balance, "Save ledger balance does not reconcile.");
            var structural = IsStructuralCategory(entry.Category);
            var adoptedClock = snapshot.Clock is not null && entry.Sequence >= snapshot.Clock.FirstSimulationSequence;
            if (adoptedClock)
            {
                RequireSave(entry.TimestampTicks >= previousSimulationStamp && entry.TimestampTicks <= snapshot.Clock!.CurrentTick,
                    "Save ledger timestamps are outside the adopted simulation clock or move backwards.");
                previousSimulationStamp = entry.TimestampTicks;
            }
            if (!structural)
            {
                RequireSave(entry.Floor is null, "Operating entries cannot carry structural floor changes.");
                _ledger.Add(entry);
                continue;
            }
            topology++;
            RequireSave(adoptedClock || entry.TimestampTicks == entry.Sequence,
                "Legacy construction timestamps must preserve command sequence time.");
            RequireSave(entry.Floor is >= MinFloor and <= MaxFloor && entry.Floor < HeightLimit,
                "Save structural ledger has an invalid floor.");
            var floor = entry.Floor!.Value;
            switch (entry.Category)
            {
                case "Construction.SkyLobby":
                case "Construction.Skybridge":
                case "Construction.SkyResize":
                case "Demolition.Sky":
                case "Construction.SkyUndo":
                    ReplaySky(entry);
                    break;
                case "Construction.Floor":
                    var added = entry.AddedFloorMask ?? LegacySlab;
                    var before = coverage.GetValueOrDefault(floor);
                    var support = coverage.GetValueOrDefault(floor > 0 ? floor - 1 : floor + 1) | LobbySupportMask(floor);
                    RequireSave(entry.EntityId is null && floor != 0 && added != 0 && (before & added) == 0
                        && (support & added) == added && ((LobbyVoidMask(floor) | SkyMask(floor)) & added) == 0,
                        "Save floor purchase is empty, redundant, unsupported or inside an open lobby.");
                    // A single drag may cross existing coverage. It cannot leave an unpurchased
                    // hole between the first and last new bays unless that hole was built earlier.
                    var span = SpanMask(FirstBay(added), EndBay(added));
                    RequireSave((span & ~before) == added, "Save floor purchase does not describe a continuous selection.");
                    var price = FloorSpanCost(catalog.FloorConstructionCostMinor, before, added);
                    RequireSave(entry.AmountMinor == -price && (price == 0 || balance >= 0),
                        "Save floor purchase does not match the cost of the new coverage.");
                    coverage[floor] = before | added;
                    break;
                case "Demolition.Floor":
                    RequireSave(entry.EntityId is null && floor != 0 && coverage.ContainsKey(floor)
                        && (SkyMask(floor) & coverage[floor]) == 0
                        && !coverage.Keys.Any(other => floor > 0 ? other > floor : other < floor)
                        && !historicRooms.Values.Any(room => floor >= room.Purchase.Floor && floor < room.Purchase.Floor + room.Height)
                        && entry.AmountMinor == 0,
                        "Save floor demolition ledger is inconsistent.");
                    coverage.Remove(floor);
                    break;
                case "Construction.Lobby":
                case "Construction.LobbyExtension":
                    ReplayLobby(entry);
                    if (entry.Category == "Construction.Lobby")
                        historicRooms.Add(entry.EntityId!.Value, (entry, 1)); // Only G is walkable.
                    break;
                case "Construction.Room":
                    RequireSave(entry.EntityId == _nextRoomId && coverage.ContainsKey(floor) && entry.AmountMinor <= 0
                        && (entry.AmountMinor == 0 || balance >= 0), "Save room construction ledger is inconsistent.");
                    int height;
                    liveRooms.TryGetValue(_nextRoomId, out var savedRoom);
                    if (priorSpans.TryGetValue(_nextRoomId, out var prior))
                    {
                        var legacy = catalog.Get("lobby");
                        RequireSave(floor == 0 && prior > 0 && prior <= SiteMask && IsContinuous(prior.Value)
                            && BayCount(prior.Value) == legacy.Width, "Invalid prior fixed lobby footprint.");
                        savedRoom = new RoomInstance(_nextRoomId, "lobby", FirstBay(prior!.Value), floor);
                    }
                    if (savedRoom != null)
                    {
                        var definition = catalog.Get(savedRoom.DefinitionId);
                        RequireSave(entry.ExpandedSubway == (savedRoom.DefinitionId == "subway" && !savedRoom.LegacySubway),
                            "Station footprint differs from its purchase.");
                        RequireSave(entry.ExpandedCinema == (savedRoom.DefinitionId == "multiplex-cinema" && !savedRoom.LegacyCinema
                            && definition.Width > LegacyCinemaWidth), "Cinema footprint differs from its purchase.");
                        RequireSave(entry.ExpandedShop == (savedRoom.DefinitionId == "shop" && !savedRoom.LegacyShop
                            && definition.Width > LegacyShopWidth), "Convenience Store footprint differs from its purchase.");
                        RequireSave(entry.ExpandedElectronics == (savedRoom.DefinitionId == "electronics" && !savedRoom.LegacyElectronics
                            && definition.Width > LegacyElectronicsWidth), "Electronics Store footprint differs from its purchase.");
                        RequireSave(entry.ExpandedVideoGames == (savedRoom.DefinitionId == "video-games" && !savedRoom.LegacyVideoGames
                            && definition.Width > LegacyVideoGamesWidth), "Video Game Store footprint differs from its purchase.");
                        RequireSave(entry.ExpandedSportingGoods == (savedRoom.DefinitionId == "sporting-goods" && !savedRoom.LegacySportingGoods
                            && definition.Width > LegacySportingGoodsWidth), "Sporting Goods Store footprint differs from its purchase.");
                        RequireSave(entry.ExpandedComputerStore == (savedRoom.DefinitionId == "computer-store" && !savedRoom.LegacyComputerStore
                            && definition.Width > LegacyComputerStoreWidth), "Computer Store footprint differs from its purchase.");
                        bool expandedFashion = IsExpandedFashionStore(savedRoom.DefinitionId) && RoomWidth(savedRoom) > LegacyFashionStoreWidth;
                        RequireSave(entry.ExpandedFashionStore == (expandedFashion ? savedRoom.DefinitionId : null),
                            "Fashion store footprint differs from its purchase.");
                        height = RoomHeight(savedRoom);
                        var footprint = definition with { Width = RoomWidth(savedRoom), Height = height };
                        var placement = ValidateRoom(footprint, savedRoom.X, floor);
                        RequireSave(savedRoom.LobbyHeight == null && floor == savedRoom.Floor && placement.Success
                            && entry.AmountMinor == -placement.CostMinor, "Save room differs from its original supported purchase.");
                        _rooms.Add(savedRoom);
                    }
                    else
                    {
                        // Demolished rooms lack their original coordinates and type. Nevertheless, a
                        // room of the recorded price must actually fit the coverage available then.
                        height = catalog.Definitions.Where(d => ContentFingerprint.Includes(revision, d)
                            && d.MinimumRank <= snapshot.Rank && entry.AmountMinor == -d.CostMinor
                            && (!entry.ExpandedSubway || d.Id == "subway")
                            && (!entry.ExpandedCinema || d.Id == "multiplex-cinema")
                            && (!entry.ExpandedShop || d.Id == "shop")
                            && (!entry.ExpandedElectronics || d.Id == "electronics")
                            && (!entry.ExpandedVideoGames || d.Id == "video-games")
                            && (!entry.ExpandedSportingGoods || d.Id == "sporting-goods")
                            && (!entry.ExpandedComputerStore || d.Id == "computer-store")
                            && (entry.ExpandedFashionStore == null || d.Id == entry.ExpandedFashionStore))
                            .Select(d => d.Id == "subway" && !entry.ExpandedSubway ? d with { Width = LegacySubwayWidth, Height = 1 } : d)
                            .Select(d => d.Id == "multiplex-cinema" && !entry.ExpandedCinema
                                ? d with { Width = LegacyCinemaWidth, Height = LegacyCinemaHeight } : d)
                            .Select(d => d.Id == "shop" && !entry.ExpandedShop ? d with { Width = LegacyShopWidth } : d)
                            .Select(d => d.Id == "electronics" && !entry.ExpandedElectronics ? d with { Width = LegacyElectronicsWidth } : d)
                            .Select(d => d.Id == "video-games" && !entry.ExpandedVideoGames ? d with { Width = LegacyVideoGamesWidth } : d)
                            .Select(d => d.Id == "sporting-goods" && !entry.ExpandedSportingGoods ? d with { Width = LegacySportingGoodsWidth } : d)
                            .Select(d => d.Id == "computer-store" && !entry.ExpandedComputerStore ? d with { Width = LegacyComputerStoreWidth } : d)
                            .Select(d => IsExpandedFashionStore(d.Id) && entry.ExpandedFashionStore == null
                                ? d with { Width = LegacyFashionStoreWidth } : d)
                            .Where(d => (d.Id != "subway" || floor + d.Height <= 0) && RoomCouldFit(coverage, d, floor))
                            .Select(d => d.Height).DefaultIfEmpty().Min();
                        RequireSave(height > 0, "Save historical room purchase lacks space for any room of the recorded price.");
                    }
                    RequireSave(_nextRoomId < long.MaxValue, "Save room IDs exceed their supported range.");
                    historicRooms.Add(_nextRoomId++, (entry, height));
                    break;
                case "Demolition.Room":
                    RequireSave(entry.EntityId is not null && historicRooms.TryGetValue(entry.EntityId.Value, out _),
                        "Save demolition references an absent room.");
                    var original = historicRooms[entry.EntityId!.Value].Purchase;
                    var removed = _rooms.Find(r => r.Id == entry.EntityId);
                    if (removed != null)
                    {
                        var demolition = ValidateDemolishRoom(removed.Id);
                        RequireSave(demolition.Success && entry.AmountMinor == -demolition.CostMinor,
                            "Save demolition removes required support or has the wrong salvage.");
                        _rooms.Remove(removed);
                    }
                    RequireSave(original.Floor == entry.Floor && (removed != null || entry.AmountMinor == -(original.AmountMinor / 2)),
                        "Save room salvage does not match its construction price.");
                    historicRooms.Remove(entry.EntityId.Value);
                    break;
                default:
                    throw new SaveValidationException("Save ledger uses an unknown construction category.");
            }
            _ledger.Add(entry);
        }
        RequireSave(balance == snapshot.CashMinor, "Save cash does not match its ledger.");
        RequireSave((long)topology + snapshot.SkyAccessVersion == snapshot.TopologyVersion, "Save topology does not match its structural changes.");
        RequireSave(_nextRoomId == snapshot.NextRoomId, "Save next room ID does not match its construction history.");
        RequireSave(coverage.Keys.SequenceEqual(floors), "Save floors do not match their construction history.");
        RequireSave(historicRooms.Keys.ToHashSet().SetEquals(liveRooms.Keys), "Save rooms do not match their construction history.");
    }

    private void ReplayLobby(LedgerEntry entry)
    {
        RequireSave(entry.EntityId.HasValue && entry.Floor == 0 && entry.LobbyHeight is >= 1 and <= 3
            && entry.AddedLobbyMask > 0 && entry.AddedLobbyMask <= SiteMask, "A lobby purchase needs an ID, base, height and added bays.");
        var added = entry.AddedLobbyMask!.Value;
        // Re-run the authoritative command on this detached world. A drag's paid outermost bays
        // determine the same transaction, including an extension spanning an existing lobby.
        var count = _ledger.Count;
        var built = BuildLobby(0, FirstBay(added), EndBay(added),
            entry.LobbyHeight!.Value);
        RequireSave(built.Success && _ledger.Count == count + 1, "Saved lobby purchase was blocked or redundant.");
        var actual = _ledger[count];
        RequireSave(actual.Category == entry.Category && actual.EntityId == entry.EntityId
            && actual.AddedLobbyMask == added && actual.PreviousLobbyMask == entry.PreviousLobbyMask
            && actual.LobbyVariantId == entry.LobbyVariantId && actual.AmountMinor == entry.AmountMinor,
            "Saved lobby purchase disagrees with its identity, footprint, height or cost.");
        _ledger.RemoveAt(count); // The caller records the original timestamp and description.
    }

    private bool RoomCouldFit(SortedDictionary<int, BigInteger> coverage, FacilityDefinition definition, int floor)
    {
        var shared = SiteMask;
        for (var level = floor; level < floor + definition.Height; level++)
            shared &= coverage.GetValueOrDefault(level);
        return Runs(shared).Any(run => run.LastExclusive - run.First >= definition.Width);
    }

    private static void RequireSave(bool condition, string message)
    {
        if (!condition) throw new SaveValidationException(message);
    }
}
