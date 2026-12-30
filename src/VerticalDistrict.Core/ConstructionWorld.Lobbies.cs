using System.Numerics;

namespace VerticalDistrict.Core;

/// <summary>A width selection on G. Each bit describes the full selected height at one bay.</summary>
public sealed record LobbyProposal(int Floor, int First, int LastExclusive, int Height, BigInteger Existing,
    BigInteger Added, CommandResult Check)
{
    public long Width => (long)LastExclusive - First;
    public int NewCount => ConstructionWorld.BayCount(Added);
    public int ExistingCount => ConstructionWorld.BayCount(Existing);
    public bool NoChange => Check.Success && Added == 0;
}

public sealed partial class ConstructionWorld
{
    public int RoomWidth(RoomInstance room) => room.LegacySubway ? LegacySubwayWidth : room.LegacyCinema ? LegacyCinemaWidth
        : room.LegacyShop ? LegacyShopWidth : room.LegacyElectronics ? LegacyElectronicsWidth
        : room.LegacyVideoGames ? LegacyVideoGamesWidth : room.LegacySportingGoods ? LegacySportingGoodsWidth
        : room.LegacyComputerStore ? LegacyComputerStoreWidth
        : room.LegacyClothingStore || room.LegacyShoeStore || room.LegacyChildrensClothing || room.LegacyBagsLuggage ? LegacyFashionStoreWidth
        : room.LobbyWidth ?? Catalog.Get(room.DefinitionId).Width;
    public int RoomHeight(RoomInstance room) => room.LegacySubway ? 1 : room.LegacyCinema ? LegacyCinemaHeight
        : room.LobbyHeight ?? Catalog.Get(room.DefinitionId).Height;
    private BigInteger RoomMask(RoomInstance room) => SpanMask(room.X, room.X + RoomWidth(room));

    public long RoomConstructionCost(RoomInstance room)
    {
        if (room.LobbyWidth is null) return Catalog.Get(room.DefinitionId).CostMinor;
        // A legacy section's original fixed price can differ from the new per-bay tuning.
        return _ledger.Where(entry => entry.EntityId == room.Id
                && entry.Category is "Construction.Lobby" or "Construction.LobbyExtension" or "Construction.Room")
            .Sum(entry => -entry.AmountMinor);
    }

    // Only the base supplies a floor. A stair can carry its own walkable landing
    // in the upper volume without adding a slab or supporting another room.
    public BigInteger LobbyVoidMask(int floor)
    {
        BigInteger mask = SkyVoidMask(floor);
        if (floor is < 1 or > 2) return mask;
        foreach (var room in _rooms)
            if (room.LobbyHeight > floor) mask |= RoomMask(room);
        return mask;
    }

    public BigInteger LobbySupportMask(int floor)
    {
        BigInteger mask = 0;
        foreach (var hall in _sky)
            if (hall is { IsBridge: false, WorkRemaining: 0, PendingRemoval: false } && hall.Floor + hall.Height == floor)
                mask |= SpanMask(hall.X, hall.End);
        if (floor is < 1 or > 3) return mask;
        foreach (var room in _rooms)
            if (room.LobbyHeight == floor) mask |= RoomMask(room);
        return mask;
    }

    public LobbyProposal QuoteLobby(int floor, int first, int lastExclusive, int height)
    {
        var selected = lastExclusive <= SiteWidth ? SpanMask(first, lastExclusive) : BigInteger.Zero;
        if (height is < 1 or > 3 || selected == 0)
            return new(floor, first, lastExclusive, height, 0, 0, Fail(height is < 1 or > 3
                ? "Choose a 1, 2 or 3 floor lobby." : $"Select a span inside bays 1–{SiteWidth}."));

        var variant = Catalog.GetLobby(height);
        var entrances = _rooms.Where(room => room.DefinitionId == "lobby" && room.Floor == 0).ToArray();
        BigInteger compatible = 0;
        foreach (var room in entrances)
            if (RoomHeight(room) == height) compatible |= RoomMask(room);
        BigInteger existing = compatible & selected;
        BigInteger added = selected & ~compatible;
        long cost = variant.CostPerBayMinor * ConstructionWorld.BayCount(added);
        LobbyProposal Quote(CommandResult result) => new(floor, first, lastExclusive, height, existing, added, result);
        LobbyProposal Block(string message) => Quote(new(false, message, cost));

        if (floor != 0) return Block("Start the entrance lobby on street level G.");
        var definition = Catalog.Get("lobby");
        if (Rank < definition.MinimumRank) return Block($"A lobby requires rank {definition.MinimumRank}.");
        var bounds = ValidateFloorBounds(height - 1);
        if (!bounds.Success) return Block(bounds.Message);
        if (!Covers(0, first, lastExclusive)) return Block("A lobby requires a complete ground foundation.");
        if (entrances.FirstOrDefault(room => RoomHeight(room) != height) is { } mismatch)
            return Block($"This lobby is {RoomHeight(mismatch)} floor(s) tall. Select the same height to extend it.");
        if (added == 0)
            return Quote(new(true, "Already part of the lobby. No charge.",
                EntityId: entrances.First(room => (RoomMask(room) & selected) != 0).Id));

        RoomInstance? target = null;
        if (entrances.Length != 0)
        {
            if (!IsContinuous(compatible | added))
                return Block("Keep the lobby connected. Drag across the gap to the existing lobby.");
            // Legacy buildings may have several adjoining, independently managed sections.
            // Grow one in place without consuming the IDs or paid bays of its neighbours.
            target = entrances.FirstOrDefault(room => IsContinuous(RoomMask(room) | added));
            if (target is null) return Block("This lobby has separate sections. Extend one edge at a time.");
            if (definition.CostMinor > long.MaxValue - variant.CostPerBayMinor * SiteWidth
                && RoomConstructionCost(target) > long.MaxValue - cost)
                return Block("The extended lobby price would exceed the accounting range.");
        }
        else if (_nextRoomId == long.MaxValue) return Block("No additional room IDs are available.");

        foreach (var room in _rooms)
        {
            if (room.Floor >= height || room.Floor + RoomHeight(room) <= 0) continue;
            BigInteger overlap = RoomMask(room) & added;
            if (overlap != 0)
                return Block($"Bay {FirstBay(overlap) + 1} overlaps {Catalog.Get(room.DefinitionId).Name} #{room.Id}.");
        }
        for (int level = 1; level < height; level++)
        {
            if ((added & SkyMask(level)) != 0) return Block($"Floor {level} is reserved for a Sky Lobby or Skybridge.");
            BigInteger blocked = added & FloorMask(level);
            if (blocked != 0)
                return Block($"Floor {level} occupies bay {FirstBay(blocked) + 1} inside this lobby.");
        }
        return Quote(ValidateTransaction(cost, target == null ? $"Build {variant.Name}." : $"Extend {variant.Name}.")
            with { EntityId = target?.Id });
    }

    private static bool IsContinuous(BigInteger mask) => mask != 0 && ConstructionWorld.BayCount(mask)
        == EndBay(mask) - FirstBay(mask);

    public CommandResult BuildLobby(int floor, int first, int lastExclusive, int height)
    {
        var proposal = QuoteLobby(floor, first, lastExclusive, height);
        if (!proposal.Check.Success || proposal.NoChange) return proposal.Check;
        var variant = Catalog.GetLobby(height);
        int index = proposal.Check.EntityId is long existing ? _rooms.FindIndex(room => room.Id == existing) : -1;
        BigInteger previous = index < 0 ? 0 : RoomMask(_rooms[index]);
        BigInteger footprint = previous | proposal.Added;
        long id = index < 0 ? _nextRoomId : _rooms[index].Id;
        var lobby = new RoomInstance(id, "lobby", FirstBay(footprint), 0)
        {
            LobbyWidth = ConstructionWorld.BayCount(footprint),
            LobbyHeight = height
        };
        var transaction = PrepareTransaction(index < 0 ? "Construction.Lobby" : "Construction.LobbyExtension",
            id, 0, -proposal.Check.CostMinor, $"{(index < 0 ? "Built" : "Extended")} {variant.Name} #{id} by {proposal.NewCount} bay(s).")
            with
            {
                AddedLobbyMask = proposal.Added, PreviousLobbyMask = index < 0 ? null : previous,
                LobbyVariantId = variant.Id, LobbyHeight = height
            };
        if (index >= 0) _rooms[index] = lobby;
        else
        {
            _rooms.Add(lobby);
            _nextRoomId++;
        }
        Commit(transaction);
        return proposal.Check with { Message = transaction.Description, EntityId = id };
    }
}
