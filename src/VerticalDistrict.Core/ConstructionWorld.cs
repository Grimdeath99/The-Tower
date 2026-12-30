using System.Collections.Immutable;
using System.Numerics;
using System.Text.Json.Serialization;
using VerticalDistrict.Core.Persistence;

namespace VerticalDistrict.Core;

public sealed record CommandResult(bool Success, string Message, long CostMinor = 0, long? EntityId = null);
public sealed record RoomInstance(
    [property: JsonRequired] long Id,
    [property: JsonRequired] string DefinitionId,
    [property: JsonRequired] int X,
    [property: JsonRequired] int Floor)
{
    // Fixed catalogue rooms, including original lobby sections and transfer halls, omit both.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? LobbyWidth { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? LobbyHeight { get; init; }

    // Only the historical catalogue can introduce a compact station. It keeps its
    // paid footprint even if the player later builds a full station beside it.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool LegacySubway { get; init; }

    // A compact Cinema stays on its original two slabs after a catalogue upgrade.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool LegacyCinema { get; init; }

    // Shops built before the Convenience Store expansion keep their original four bays.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool LegacyShop { get; init; }

    // Older Electronics Stores occupy eight bays, even beside new twelve-bay stores.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool LegacyElectronics { get; init; }

    // Existing Video Game Stores keep their six paid bays and the larger capacity.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool LegacyVideoGames { get; init; }

    // Existing Sporting Goods Stores retain their original eight bays.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool LegacySportingGoods { get; init; }

    // Existing Computer Stores retain their original eight bays.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool LegacyComputerStore { get; init; }

    // Existing fashion stores retain their original six bays.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool LegacyClothingStore { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool LegacyShoeStore { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool LegacyChildrensClothing { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool LegacyBagsLuggage { get; init; }
}

/// <summary>
/// AmountMinor is a signed cash change. Construction entries use the adopted simulation clock,
/// or command sequence time in standalone worlds. UsesSimulationTimestamp identifies old ordinal
/// entries after migration; their original timestamps are never fabricated or rewritten.
/// </summary>
public sealed record LedgerEntry(
    [property: JsonRequired] long Sequence,
    [property: JsonRequired] long TimestampTicks,
    [property: JsonRequired] string Category,
    [property: JsonRequired] long? EntityId,
    [property: JsonRequired] int? Floor,
    [property: JsonRequired] long AmountMinor,
    [property: JsonRequired] long BalanceAfterMinor,
    [property: JsonRequired] string Description)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public long CompanyId { get; init; }
    // Legacy whole-storey commands have no mask. Partial purchases record only the newly paid bays.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonConverter(typeof(BayMaskConverter))]
    public BigInteger? AddedFloorMask { get; init; }
    // A lobby extension retains the purchased room ID. Keep both masks for strict replay,
    // including the first time a legacy fixed-width section is widened.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonConverter(typeof(BayMaskConverter))]
    public BigInteger? AddedLobbyMask { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonConverter(typeof(BayMaskConverter))]
    public BigInteger? PreviousLobbyMask { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? LobbyHeight { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? LobbyVariantId { get; init; }
    // Piece edits belong to one parent room. Replay payloads keep the decoration's
    // stable identity separate from EntityId, which links finances to the parent.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Simulation.DecorPiece? Decor { get; init; }
    // Keep the new purchase distinguishable even after the room is demolished.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ExpandedSubway { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ExpandedCinema { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ExpandedShop { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ExpandedElectronics { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ExpandedVideoGames { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ExpandedSportingGoods { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ExpandedComputerStore { get; init; }
    // The four fashion shops share a migration, but their new widths and prices differ.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ExpandedFashionStore { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SkyChange? Sky { get; init; }
}

/// <summary>
/// Authoritative construction and cash ledger. Slabs, room footprints, and a reserved corridor layer
/// are separate: slabs support rooms; room footprints cannot overlap; corridor space is implicit and
/// may overlay a footprint. Other simulation systems post operating transactions through the ledger
/// without changing structural topology. The world is owned and commanded by one simulation thread.
/// </summary>
public sealed partial class ConstructionWorld
{
    // Width is the fallback for older location catalogues and standalone construction.
    // The configured/saved parcel determines every runtime bound through SiteWidth.
    public const int Width = 256;
    internal const int LegacySubwayWidth = 8;
    internal const int LegacyCinemaWidth = 6, LegacyCinemaHeight = 2;
    internal const int LegacyShopWidth = 4;
    internal const int LegacyElectronicsWidth = 8;
    internal const int LegacyVideoGamesWidth = 6;
    internal const int LegacySportingGoodsWidth = 8;
    internal const int LegacyComputerStoreWidth = 8;
    internal const int LegacyFashionStoreWidth = 6;
    internal static bool IsExpandedFashionStore(string id) =>
        id is "clothing-store" or "shoe-store" or "childrens-clothing" or "bags-luggage";
    public const int LegacyWidth = 32; // Historical slab price unit and original unmasked purchases.
    public const int MaximumSiteWidth = 4096; // Bound custom content and untrusted mask allocation.
    public int SiteWidth { get; }
    public BigInteger SiteMask { get; }
    public const int MinFloor = -10;
    public const int MaxFloor = 249;
    private readonly SortedDictionary<int, BigInteger> _floorMasks = new();
    private readonly List<RoomInstance> _rooms = [];
    // A fork can share the immutable history, regardless of the tower's age.
    // Appending a charge only touches the builder of the current owner.
    private readonly ImmutableList<LedgerEntry>.Builder _ledger;
    private long _nextRoomId = 1;
    private long _commandSequence;
    private ConstructionClockSnapshot? _clock;

    public ContentCatalog Catalog { get; }
    public long StartingCashMinor { get; }
    public long CashMinor { get; private set; }
    public int Rank { get; private set; }
    // Paid floors above a new permit survive replay. Only a scenario factory
    // or a detached ledger validator may use the previous height limits.
    internal bool AuthoringLayout { get; set; }
    internal int InheritedLevels { get; set; }
    private int HeightLimit => Math.Max(Catalog.GetRank(Rank).AboveGroundFloorCap, AuthoringLayout ? InheritedLevels : 0);
    public int TopologyVersion { get; private set; }
    public long? SimulationClockTicks => _clock?.CurrentTick;
    public long FloorCostMinor => FloorSpanCost(Catalog.FloorConstructionCostMinor, 0, SiteMask);
    public IReadOnlyCollection<int> Floors => _floorMasks.Keys;
    public IReadOnlyList<RoomInstance> Rooms { get; }
    public IReadOnlyList<LedgerEntry> Ledger { get; }

    public ConstructionWorld(ContentCatalog catalog, long startingCash = 250_000_000, int rank = 1, int siteWidth = Width)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        if (startingCash < 0) throw new ArgumentOutOfRangeException(nameof(startingCash), "Starting cash cannot be negative.");
        if (siteWidth is < LegacyWidth or > MaximumSiteWidth) throw new ArgumentOutOfRangeException(nameof(siteWidth));
        SiteWidth = siteWidth;
        SiteMask = SpanMask(0, siteWidth);
        _floorMasks.Add(0, SiteMask);
        catalog.GetRank(rank);
        Catalog = catalog;
        StartingCashMinor = startingCash;
        CashMinor = startingCash;
        Rank = rank;
        _ledger = ImmutableList.CreateBuilder<LedgerEntry>();
        Rooms = _rooms.AsReadOnly();
        SkyStructures = _sky.AsReadOnly();
        Ledger = _ledger.AsReadOnly();
    }

    // Called at a completed tick on the owner's thread. Room, sky and ledger
    // records are immutable. Never share their editable lists or lazy caches.
    internal ConstructionWorld ForkForSimulation() => new(this);

    private ConstructionWorld(ConstructionWorld source)
    {
        SiteWidth = source.SiteWidth;
        SiteMask = source.SiteMask;
        Catalog = source.Catalog;
        StartingCashMinor = source.StartingCashMinor;
        CashMinor = source.CashMinor;
        Rank = source.Rank;
        InheritedLevels = source.InheritedLevels;
        TopologyVersion = source.TopologyVersion;
        _nextRoomId = source._nextRoomId;
        _commandSequence = source._commandSequence;
        _clock = source._clock;
        _floorMasks = new(source._floorMasks);
        _rooms.AddRange(source._rooms);
        _ledger = source._ledger.ToImmutable().ToBuilder();
        _sky.AddRange(source._sky);
        _skyAccessVersion = source._skyAccessVersion;
        _skyJobs = source._skyJobs;
        _skyTopology = source._skyTopology;
        _skyVoids = new(source._skyVoids);
        _skyMasks = new(source._skyMasks);
        Rooms = _rooms.AsReadOnly();
        SkyStructures = _sky.AsReadOnly();
        Ledger = _ledger.AsReadOnly();
    }

    public CommandResult ValidateRoom(string definitionId, int x, int floor)
    {
        if (string.IsNullOrWhiteSpace(definitionId) || !Catalog.TryGet(definitionId, out var definition)) return Fail("Unknown facility definition.");
        return ValidateRoom(definition!, x, floor);
    }

    private CommandResult ValidateRoom(FacilityDefinition room, int x, int floor)
    {
        var definitionId = room.Id;
        if (Rank < room.MinimumRank) return Fail($"{room.Name} requires rank {room.MinimumRank}.");
        if (definitionId == "lobby" && floor == 0 && _rooms.Any(r => r.LobbyHeight.HasValue))
            return Fail("Use the matching Lobby tool to extend the existing street entrance.");
        // Use long before adding to reject hostile/extreme input without integer wrapping.
        if (x < 0 || (long)x + room.Width > SiteWidth)
        {
            if (room.Office != null)
                return Fail($"Floor {floor}, bay {(long)(x < 0 || x >= SiteWidth ? x : SiteWidth) + 1} is outside this site.");
            return Fail($"Room must fit within columns 0 to {SiteWidth - 1}.");
        }
        var bounds = ValidateFloorBounds(floor);
        if (!bounds.Success) return room.Office == null ? bounds
            : bounds with { Message = $"Floor {floor}, bay {x + 1}. {bounds.Message}" };
        var topFloor = (long)floor + room.Height - 1;
        if (definitionId == "subway" && topFloor >= 0)
            return Fail($"The whole Subway Concourse must be underground. Start on B{room.Height} or deeper.");
        int floorLimit = Math.Min(MaxFloor + 1, HeightLimit);
        if (topFloor >= floorLimit)
            return room.Office == null ? Fail($"Floor {topFloor} exceeds rank {Rank}'s floor limit.")
                : Fail($"Floor {floorLimit}, bay {x + 1} exceeds the {floorLimit}-floor limit at rank {Rank}.");
        if (_sky.Count > 0)
            for (int level = floor; level <= topFloor; level++)
            {
                var overlap = SkyMask(level) & SpanMask(x, x + room.Width);
                if (overlap != 0)
                    return Fail($"Floor {level}, bay {FirstBay(overlap) + 1} is reserved for a Sky Lobby or Skybridge.");
            }
        // Report the first missing slab or overlapping room, bottom-up and left-to-right.
        if (room.Office != null)
        {
            for (int level = floor; level <= topFloor; level++)
            {
                var occupied = _rooms.Where(r => level >= r.Floor && level < r.Floor + RoomHeight(r)
                    && r.X < x + room.Width && r.X + RoomWidth(r) > x).MinBy(r => r.X);
                for (int bay = x; bay < x + room.Width; bay++)
                {
                    if (occupied != null && bay >= occupied.X)
                        return Fail($"Floor {level}, bay {bay + 1} overlaps {Catalog.Get(occupied.DefinitionId).Name} #{occupied.Id}.");
                    if (!Covers(level, bay, bay + 1))
                        return Fail($"Floor {level}, bay {bay + 1} needs a supporting slab.");
                }
            }
        }
        else
        {
            foreach (var placed in _rooms)
            {
                if (x < placed.X + RoomWidth(placed) && x + room.Width > placed.X
                    && floor < placed.Floor + RoomHeight(placed) && floor + room.Height > placed.Floor)
                    return Fail($"Room footprint overlaps {Catalog.Get(placed.DefinitionId).Name} #{placed.Id} on floor {Math.Max(floor, placed.Floor)}.");
            }
            for (var level = floor; level <= topFloor; level++)
                if (!Covers(level, x, x + room.Width)) return Fail($"Build floor {level} beneath the full room footprint first.");
        }
        if (_nextRoomId == long.MaxValue) return Fail("No additional room IDs are available.");
        return ValidateTransaction(room.CostMinor, $"Build {room.Name} structural shell.");
    }

    public CommandResult BuildRoom(string definitionId, int x, int floor)
    {
        var result = ValidateRoom(definitionId, x, floor);
        if (!result.Success) return result;
        var room = new RoomInstance(_nextRoomId, definitionId, x, floor);
        var nextRoomId = checked(_nextRoomId + 1);
        var transaction = PrepareTransaction("Construction.Room", room.Id, floor, -result.CostMinor, $"Built {Catalog.Get(definitionId).Name} #{room.Id}.");
        if (definitionId == "subway") transaction = transaction with { ExpandedSubway = true };
        if (definitionId == "multiplex-cinema" && Catalog.Get(definitionId).Width > LegacyCinemaWidth)
            transaction = transaction with { ExpandedCinema = true };
        if (definitionId == "shop" && Catalog.Get(definitionId).Width > LegacyShopWidth)
            transaction = transaction with { ExpandedShop = true };
        if (definitionId == "electronics" && Catalog.Get(definitionId).Width > LegacyElectronicsWidth)
            transaction = transaction with { ExpandedElectronics = true };
        if (definitionId == "video-games" && Catalog.Get(definitionId).Width > LegacyVideoGamesWidth)
            transaction = transaction with { ExpandedVideoGames = true };
        if (definitionId == "sporting-goods" && Catalog.Get(definitionId).Width > LegacySportingGoodsWidth)
            transaction = transaction with { ExpandedSportingGoods = true };
        if (definitionId == "computer-store" && Catalog.Get(definitionId).Width > LegacyComputerStoreWidth)
            transaction = transaction with { ExpandedComputerStore = true };
        if (IsExpandedFashionStore(definitionId) && Catalog.Get(definitionId).Width > LegacyFashionStoreWidth)
            transaction = transaction with { ExpandedFashionStore = definitionId };
        _rooms.Add(room);
        _nextRoomId = nextRoomId;
        Commit(transaction);
        return result with { Message = transaction.Description, EntityId = room.Id };
    }

    public CommandResult ValidateDemolishRoom(long id)
    {
        var room = _rooms.Find(r => r.Id == id);
        if (room is null) return Fail("This room no longer exists.");
        if (room.DefinitionId == "lobby" && room.Floor == 0 && _sky.Count > 0
            && !_rooms.Any(r => r.Id != id && r.Floor == 0 && r.DefinitionId == "lobby"))
            return Fail("The Sky Lobbies need a street entrance. Keep the last ground lobby.");
        if (room.LobbyHeight is > 1 && (FloorMask(room.Floor + RoomHeight(room)) & RoomMask(room)) != 0)
            return Fail("Remove the floor supported by this lobby's ceiling first.");
        // Salvage is rounded down in minor units, once, on removing the actual instance.
        var refund = RoomConstructionCost(room) / 2;
        return ValidateTransaction(-refund, "Demolish room and recover 50% of construction cost.") with { EntityId = id };
    }

    public CommandResult DemolishRoom(long id)
    {
        var result = ValidateDemolishRoom(id);
        if (!result.Success) return result;
        var index = _rooms.FindIndex(r => r.Id == id);
        var room = _rooms[index];
        var transaction = PrepareTransaction("Demolition.Room", id, room.Floor, -result.CostMinor, $"Demolished {Catalog.Get(room.DefinitionId).Name} #{id}.");
        _rooms.RemoveAt(index);
        Commit(transaction);
        return result with { Message = transaction.Description };
    }

    public CommandResult ValidateDemolishFloor(int floor)
    {
        if (floor == 0) return Fail("The ground floor is the permanent structural foundation.");
        if (!_floorMasks.ContainsKey(floor)) return Fail("There is no floor slab here.");
        if ((SkyMask(floor) & FloorMask(floor)) != 0) return Fail("Remove the Sky Lobby on this floor first.");
        if (_rooms.Any(room => floor >= room.Floor && floor < room.Floor + (room.LobbyHeight.HasValue ? 1 : RoomHeight(room))))
            return Fail("Demolish every room touching this floor first.");
        if (Floors.Any(other => floor > 0 ? other > floor : other < floor))
            return Fail("This slab supports floors farther from ground. Remove those floors first.");
        return ValidateTransaction(0, "Demolish slab. Slabs have no salvage refund.");
    }

    public CommandResult DemolishFloor(int floor)
    {
        var result = ValidateDemolishFloor(floor);
        if (!result.Success) return result;
        var transaction = PrepareTransaction("Demolition.Floor", null, floor, 0, $"Demolished floor {floor}.");
        _floorMasks.Remove(floor);
        Commit(transaction);
        return result with { Message = transaction.Description };
    }

    /// <summary>Posts an operating receipt or expense without invalidating structural routes.</summary>
    public CommandResult ApplyOperatingTransaction(long amountMinor, long timestampTicks, string category,
        long? entityId, string description)
        => ApplyOperatingTransaction(amountMinor, timestampTicks, category, entityId, description, null);

    internal CommandResult ApplyOperatingTransaction(long amountMinor, long timestampTicks, string category,
        long? entityId, string description, Simulation.DecorPiece? decor, long companyId = 0)
    {
        var valid = ValidateOperatingTransaction(amountMinor, timestampTicks, category, entityId, description);
        if (!valid.Success) return valid;
        var transaction = new LedgerEntry(checked(_commandSequence + 1), timestampTicks, category, entityId,
            null, amountMinor, checked(CashMinor + amountMinor), description) { Decor = decor, CompanyId = companyId };
        Commit(transaction, structuralChange: false);
        return new CommandResult(true, description, EntityId: entityId);
    }

    /// <summary>Pure preflight shared by command previews and their atomic ledger commit.</summary>
    public CommandResult ValidateOperatingTransaction(long amountMinor, long timestampTicks, string category,
        long? entityId, string description)
    {
        if (timestampTicks < 0) return Fail("Transaction time cannot be negative.");
        if (_clock is not null && timestampTicks != _clock.CurrentTick)
            return Fail("Transaction time must match the adopted simulation clock.");
        if (string.IsNullOrWhiteSpace(category) || category.StartsWith("Construction.", StringComparison.Ordinal)
            || category.StartsWith("Demolition.", StringComparison.Ordinal))
            return Fail("Operating transactions require a non-construction category.");
        if (entityId is <= 0) return Fail("Entity references must be positive IDs.");
        if (string.IsNullOrWhiteSpace(description)) return Fail("Transaction description is required.");
        try
        {
            _ = checked(_commandSequence + 1);
            _ = checked(CashMinor + amountMinor);
        }
        catch (OverflowException)
        {
            return Fail("This transaction would exceed the supported accounting range.");
        }
        return new CommandResult(true, description, EntityId: entityId);
    }

    /// <summary>Only the progression evaluator should call this after satisfying its requirements.</summary>
    public CommandResult PromoteRank(int newRank)
    {
        if (newRank is < 1 or > 7) return Fail("Rank must be between 1 and 7.");
        if (newRank <= Rank) return Fail("Promotion requires a higher rank.");
        Catalog.GetRank(newRank);
        Rank = newRank;
        return new CommandResult(true, $"Promoted to rank {newRank}.");
    }

    /// <summary>
    /// Adopts a deterministic session clock, then advances it monotonically. Earlier structural
    /// timestamps remain command ordinals, identified by the saved first-simulation sequence.
    /// </summary>
    public void SetSimulationClock(long timestampTicks)
    {
        if (timestampTicks < 0 || (_clock is not null && timestampTicks < _clock.CurrentTick))
            throw new ArgumentOutOfRangeException(nameof(timestampTicks), "Simulation time cannot be negative or move backwards.");
        _clock = _clock is null
            ? new ConstructionClockSnapshot(timestampTicks, checked(_commandSequence + 1))
            : _clock with { CurrentTick = timestampTicks };
    }

    public bool UsesSimulationTimestamp(LedgerEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return !IsStructuralCategory(entry.Category)
            || (_clock is not null && entry.Sequence >= _clock.FirstSimulationSequence);
    }

    private static bool IsStructuralCategory(string category) => category.StartsWith("Construction.", StringComparison.Ordinal)
        || category.StartsWith("Demolition.", StringComparison.Ordinal);

    private CommandResult ValidateFloorBounds(int floor)
    {
        if (floor < MinFloor || floor > MaxFloor) return Fail($"Floor must be between {MinFloor} and {MaxFloor} (ground is 0).");
        var cap = HeightLimit;
        if (floor >= cap) return Fail($"Rank {Rank} supports {cap} above-ground floors, including ground (0 to {cap - 1}).");
        return new CommandResult(true, "Within structural bounds.");
    }

    private CommandResult ValidateTransaction(long costMinor, string message)
    {
        if (costMinor > 0 && costMinor > CashMinor) return new CommandResult(false, "Insufficient construction funds.", costMinor);
        try
        {
            _ = checked(CashMinor - costMinor);
            _ = checked(_commandSequence + 1);
            _ = checked(TopologyVersion + 1);
        }
        catch (OverflowException)
        {
            return Fail("This command would exceed the supported accounting or topology range.");
        }
        return new CommandResult(true, message, costMinor);
    }

    private LedgerEntry PrepareTransaction(string category, long? entityId, int floor, long amountMinor, string description)
    {
        var sequence = checked(_commandSequence + 1);
        var balance = checked(CashMinor + amountMinor);
        return new LedgerEntry(sequence, _clock?.CurrentTick ?? sequence, category, entityId, floor, amountMinor, balance, description);
    }

    private void Commit(LedgerEntry transaction, bool structuralChange = true)
    {
        _ledger.Add(transaction);
        CashMinor = transaction.BalanceAfterMinor;
        _commandSequence = transaction.Sequence;
        if (structuralChange) TopologyVersion = checked(TopologyVersion + 1);
    }

    private static CommandResult Fail(string message) => new(false, message);
}
