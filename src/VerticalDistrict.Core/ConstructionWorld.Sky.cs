using System.Numerics;
using System.Text.Json.Serialization;

namespace VerticalDistrict.Core;

/// <summary>Sky halls and decks use room IDs but have no lease, tenants or business operation.
/// X..End is the paid footprint. A deck's two public ports belong to the neighbouring halls.</summary>
public sealed record SkyStructure(
    [property: JsonRequired] long Id,
    [property: JsonRequired] bool IsBridge,
    [property: JsonRequired] int Floor,
    [property: JsonRequired] int X,
    [property: JsonRequired] int Width,
    [property: JsonRequired] int Height,
    [property: JsonRequired] int WingId,
    [property: JsonRequired] long LeftLobbyId,
    [property: JsonRequired] long RightLobbyId,
    [property: JsonRequired] long CostMinor,
    [property: JsonRequired] int WorkRemaining,
    [property: JsonRequired] bool Closed = false,
    [property: JsonRequired] bool PendingRemoval = false,
    [property: JsonRequired] long Crossings = 0,
    [property: JsonRequired] long CrossingsToday = 0)
{
    [JsonIgnore] public int End => X + Width;
    [JsonIgnore] public bool Open => WorkRemaining == 0 && !Closed && !PendingRemoval;
}

public sealed record SkyProposal(SkyStructure? Structure, CommandResult Check);
public sealed record SkyChange([property: JsonRequired] SkyStructure? Before, [property: JsonRequired] SkyStructure? After);

public sealed partial class ConstructionWorld
{
    private readonly List<SkyStructure> _sky = [];
    public IReadOnlyList<SkyStructure> SkyStructures { get; }
    private int _skyAccessVersion;
    private int _skyJobs;
    public SkyStructure? SkyById(long id) => _sky.Find(s => s.Id == id);
    public SkyStructure? SkyAt(int x, int floor) => _sky.Find(s => x >= s.X && x < s.End
        && floor >= s.Floor && floor < s.Floor + s.Height);

    private bool SkyOpen(SkyStructure s) => s.Open && (!s.IsBridge ||
        SkyById(s.LeftLobbyId) is { Open: true } && SkyById(s.RightLobbyId) is { Open: true });
    public bool SkyOpen(long id) => SkyById(id) is { } s && SkyOpen(s);

    // Construction and transport both query these masks. A deck never changes FloorMask or
    // provides support. A tall hall may enclose already purchased slabs like a hotel atrium.
    private readonly record struct SkyCoverage(BigInteger Reserved, BigInteger Voids, BigInteger Closed,
        BigInteger Bridges, BigInteger OpenBridges);
    private readonly Dictionary<int, SkyCoverage> _skyMasks = [];
    private SkyCoverage SkyMasks(int floor)
    {
        if (_sky.Count == 0 || floor is < 1 or > MaxFloor) return default;
        if (_skyMasks.TryGetValue(floor, out var cached)) return cached;
        BigInteger reserved = 0, voids = 0, closed = 0, bridges = 0, openBridges = 0;
        foreach (var s in _sky)
        {
            if (floor < s.Floor || floor >= s.Floor + s.Height) continue;
            var span = SpanMask(s.X, s.End);
            reserved |= span;
            if (s.IsBridge)
            {
                bridges |= span;
                if (SkyOpen(s)) openBridges |= span;
            }
            else
            {
                if (!s.Open) closed |= span;
                if (floor > s.Floor) voids |= span;
            }
        }
        return _skyMasks[floor] = new(reserved, voids, closed, bridges, openBridges);
    }
    public BigInteger SkyMask(int floor) => SkyMasks(floor).Reserved;
    // Transport may share a hall, but never a deck. Upper voids have no general
    // corridor, even where a stair or escalator carries its own local landing.
    public BigInteger SkyBridgeMask(int floor) => SkyMasks(floor).Bridges;
    public BigInteger SkyWalkMask(int floor) => SkyMasks(floor).OpenBridges;
    public BigInteger SkyClosedMask(int floor) => SkyMasks(floor).Closed;
    public BigInteger SkyVoidMask(int floor) => SkyMasks(floor).Voids;
    public BigInteger SkyBlockedMask(int floor)
    {
        var coverage = SkyMasks(floor);
        return coverage.Closed | coverage.Voids;
    }

    private long SkyRefund(long value) => (long)((Int128)value * Catalog.SkyRates.RefundPercent / 100);
    private bool NeedsSkyRoof(SkyStructure hall, BigInteger removed) => hall.Height > 1
        && (FloorMask(hall.Floor + hall.Height) & ~FloorMask(hall.Floor + hall.Height - 1) & removed) != 0;

    public SkyProposal QuoteSkyLobby(int floor, int first, int lastExclusive, int height, long? resizeId = null)
    {
        if (height is < 1 or > 3) return new(null, Fail("Choose a 1F, 2F or 3F Sky Lobby."));
        if (first < 0 || lastExclusive > SiteWidth || (long)lastExclusive - first < 2)
            return new(null, Fail($"Drag across at least two bays inside bays 1–{SiteWidth}."));
        if (floor is < 1 or > MaxFloor) return new(null, Fail("Start a Sky Lobby on a floor above G."));
        var previous = resizeId.HasValue ? SkyById(resizeId.Value) : null;
        if (resizeId.HasValue && previous is not { IsBridge: false })
            return new(null, Fail("Select an existing Sky Lobby to resize."));
        int width = lastExclusive - first;
        var rates = Catalog.SkyRates;
        long value = rates.LobbyBayMinor * width * height;
        long delta = value - (previous?.CostMinor ?? 0);
        long price = delta >= 0 ? delta : -SkyRefund(-delta);
        // Wing identity is anchored to the slab run at purchase, not to the pixel
        // position or the order in which the halls were drawn.
        int wing = previous?.WingId ?? Runs(FloorMask(floor))
            .FirstOrDefault(run => first >= run.First && first < run.LastExclusive).First + 1;
        var hall = new SkyStructure(previous?.Id ?? _nextRoomId, false, floor, first, width, height,
            wing, 0, 0, value, previous == null ? rates.LobbyWorkTicks : 0, previous?.Closed ?? false);
        SkyProposal Block(string message) => new(hall, new(false, message, price));
        var bounds = ValidateFloorBounds(floor + height - 1);
        if (!bounds.Success) return Block(bounds.Message);
        if (previous == null && _nextRoomId == long.MaxValue) return Block("No additional room IDs are available.");
        var selected = SpanMask(first, lastExclusive);
        if (previous != null)
        {
            if (previous.WorkRemaining != 0 || previous.PendingRemoval)
                return Block("Finish construction or cancel removal before resizing.");
            if (previous.Floor != floor || previous.Height != height || (previous.X != first && previous.End != lastExclusive))
                return Block("Keep the lobby height, walking floor and opposite end fixed.");
            if (previous.Width == width) return Block("Move one end to change the lobby width.");
            if (_sky.Any(s => s.IsBridge && ((s.LeftLobbyId == previous.Id && lastExclusive != s.X)
                || (s.RightLobbyId == previous.Id && first != s.End))))
                return Block("This end holds a Skybridge. Resize the other end or remove the bridge first.");
            if (NeedsSkyRoof(previous, SpanMask(previous.X, previous.End) & ~selected))
                return Block("The removed bays support the floor above this Sky Lobby.");
        }
        if (!Covers(floor, first, lastExclusive))
            return Block($"Floor {floor}, bay {FirstBay(selected & ~FloorMask(floor)) + 1} needs a supporting floor in the same wing.");
        for (int level = floor; level < floor + height; level++)
        {
            foreach (var room in _rooms)
                if (level >= room.Floor && level < room.Floor + RoomHeight(room) && first < room.X + RoomWidth(room) && lastExclusive > room.X)
                    return Block($"Floor {level}, bay {Math.Max(first, room.X) + 1} overlaps {Catalog.Get(room.DefinitionId).Name} #{room.Id}.");
            foreach (var s in _sky)
                if (s.Id != resizeId && level >= s.Floor && level < s.Floor + s.Height && first < s.End && lastExclusive > s.X)
                    return Block($"Floor {level}, bay {Math.Max(first, s.X) + 1} is already occupied by {(s.IsBridge ? "Skybridge" : "Sky Lobby")} #{s.Id}.");
        }
        return new(hall, ValidateTransaction(price, previous == null ? "Build Sky Lobby." : "Resize Sky Lobby.")
            with { EntityId = resizeId });
    }

    public SkyProposal QuoteSkybridge(int floor, int startBay, int endBay)
    {
        var a = SkyAt(startBay, floor);
        var b = SkyAt(endBay, floor);
        if (a is not { IsBridge: false } || a.Floor != floor)
            return new(null, Fail("Start on the walking floor of a Sky Lobby."));
        if (b is not { IsBridge: false } || b.Floor != floor)
            return new(null, Fail("Finish on the opposite Sky Lobby's walking floor at the same level."));
        if (a.Id == b.Id) return new(null, Fail("Choose two Sky Lobbies in separate wings."));
        if (a.X > b.X) (a, b) = (b, a);
        int width = b.X - a.End;
        if (width <= 0) return new(null, Fail("The two wings need an open gap between them."));
        var rates = Catalog.SkyRates;
        long price = rates.ConnectionMinor + rates.BridgeBayMinor * width;
        var deck = new SkyStructure(_nextRoomId, true, floor, a.End, width, 1, a.WingId,
            a.Id, b.Id, price, rates.BridgeWorkTicks);
        SkyProposal Block(string message) => new(deck, new(false, message, price));
        if (_nextRoomId == long.MaxValue) return Block("No additional room IDs are available.");
        foreach (var hall in new[] { a, b })
        {
            var end = hall == a ? "Left" : "Right";
            if (hall.WorkRemaining != 0) return Block($"{end} Sky Lobby is still under construction.");
            if (!hall.Open) return Block($"{end} Sky Lobby is closed or awaiting removal.");
            if (!Covers(floor, hall.X, hall.End)) return Block($"{end} landing needs support.");
        }
        if (a.WingId == b.WingId || HasFloor(floor, a.End) || HasFloor(floor, b.X - 1))
            return Block("Extend each Sky Lobby to the exposed edge of its own wing.");
        var gap = SpanMask(a.End, b.X);
        var reserved = gap & SkyMask(floor);
        if (reserved != 0) return Block($"Bay {FirstBay(reserved) + 1} already contains a Skybridge or Sky Lobby.");
        var blocked = gap & (FloorMask(floor) | LobbyVoidMask(floor));
        if (blocked != 0) return Block($"Bay {FirstBay(blocked) + 1} is blocked. The span must cross clear air.");
        return new(deck, ValidateTransaction(price, "Connect the two Sky Lobbies."));
    }

    public CommandResult BuildSkyLobby(int floor, int first, int lastExclusive, int height, long? resizeId = null)
    {
        var proposal = QuoteSkyLobby(floor, first, lastExclusive, height, resizeId);
        if (!proposal.Check.Success) return proposal.Check;
        var before = resizeId.HasValue ? SkyById(resizeId.Value) : null;
        return CommitSky(before == null ? "Construction.SkyLobby" : "Construction.SkyResize",
            new(before, proposal.Structure), proposal.Check);
    }

    public CommandResult BuildSkybridge(int floor, int startBay, int endBay)
    {
        var proposal = QuoteSkybridge(floor, startBay, endBay);
        if (!proposal.Check.Success) return proposal.Check;
        return CommitSky("Construction.Skybridge", new(null, proposal.Structure), proposal.Check);
    }

    public CommandResult QuoteSkyRemoval(long id)
    {
        if (SkyById(id) is not { } s) return Fail("This structure no longer exists.");
        if (!s.IsBridge && _sky.Any(deck => deck.LeftLobbyId == id || deck.RightLobbyId == id))
            return Fail("Remove attached Skybridges first.");
        if (NeedsSkyRoof(s, SpanMask(s.X, s.End))) return Fail("Remove the floor supported by this hall first.");
        return ValidateTransaction(-SkyRefund(s.CostMinor), $"Remove {(s.IsBridge ? "Skybridge" : "Sky Lobby")} #{id}.")
            with { EntityId = id };
    }

    public CommandResult RemoveSky(long id)
    {
        var check = QuoteSkyRemoval(id);
        if (!check.Success) return check;
        // The pending flag is a gate for new admissions, not a closure requested by the player.
        return CommitSky("Demolition.Sky", new(SkyById(id)! with { PendingRemoval = false }, null), check);
    }

    private LedgerEntry? LastSkyEdit()
    {
        for (int i = _ledger.Count - 1; i >= 0; i--)
            if (IsStructuralCategory(_ledger[i].Category))
                return _ledger[i] is { Sky: not null, Category: not "Construction.SkyUndo" } entry ? entry : null;
        return null;
    }
    public SkyChange? SkyUndoChange => LastSkyEdit()?.Sky;
    public SkyStructure? SkyUndoTarget => SkyUndoChange is { } edit ? edit.After ?? edit.Before : null;
    public bool CanUndoSky => LastSkyEdit() != null;

    public CommandResult UndoSky()
    {
        if (LastSkyEdit() is not { Sky: { } prior } entry) return Fail("No recent sky construction to undo.");
        var live = prior.After == null ? null : SkyById(prior.After.Id);
        if (live is { PendingRemoval: true }) return Fail("Cancel pending removal before undoing construction.");
        if (prior.Before is { IsBridge: true } span && (SkyById(span.LeftLobbyId) is { PendingRemoval: true }
            || SkyById(span.RightLobbyId) is { PendingRemoval: true }))
            return Fail("Cancel removal of the landing before restoring its Skybridge.");
        var check = ValidateTransaction(entry.AmountMinor, $"Undo {entry.Description}");
        if (!check.Success) return check;
        return CommitSky("Construction.SkyUndo", new(live, prior.Before), check);
    }

    private CommandResult CommitSky(string category, SkyChange change, CommandResult check)
    {
        var s = (change.After ?? change.Before)!;
        var entry = PrepareTransaction(category, s.Id, s.Floor, -check.CostMinor, check.Message) with { Sky = change };
        int index = _sky.FindIndex(h => h.Id == s.Id);
        if (change.Before is { WorkRemaining: > 0 }) _skyJobs--;
        if (change.After is { WorkRemaining: > 0 }) _skyJobs++;
        if (change.After == null) _sky.RemoveAt(index);
        else if (index >= 0) _sky[index] = change.After;
        else
        {
            _sky.Add(change.After);
            if (category != "Construction.SkyUndo") _nextRoomId++;
        }
        _skyMasks.Clear();
        Commit(entry);
        return check with { EntityId = s.Id };
    }

    public CommandResult SetSkyClosed(long id, bool closed)
    {
        int i = _sky.FindIndex(s => s.Id == id);
        if (i < 0) return Fail("This structure no longer exists.");
        if (_sky[i].PendingRemoval) return Fail("Cancel removal before changing public access.");
        if (_sky[i].Closed != closed)
        {
            _sky[i] = _sky[i] with { Closed = closed };
            SkyAccessChanged();
        }
        return new(true, closed ? "Closed to new journeys." : "Manual closure lifted.", EntityId: id);
    }

    public CommandResult SetSkyPending(long id, bool pending)
    {
        int i = _sky.FindIndex(s => s.Id == id);
        if (i < 0) return Fail("This structure no longer exists.");
        if (pending && QuoteSkyRemoval(id) is { Success: false } blocked) return blocked;
        if (_sky[i].PendingRemoval != pending)
        {
            _sky[i] = _sky[i] with { PendingRemoval = pending };
            SkyAccessChanged();
        }
        return new(true, pending ? "Waiting for pedestrians to clear." : "Removal cancelled.", EntityId: id);
    }

    private void SkyAccessChanged()
    {
        _skyMasks.Clear();
        _skyAccessVersion++;
        TopologyVersion++;
    }

    public void StepSkyWork()
    {
        if (_skyJobs == 0) return;
        for (int i = 0; i < _sky.Count; i++)
        {
            var s = _sky[i];
            if (s.WorkRemaining == 0) continue;
            _sky[i] = s with { WorkRemaining = s.WorkRemaining - 1 };
            if (s.WorkRemaining == 1)
            {
                _skyJobs--;
                SkyAccessChanged();
            }
        }
    }

    public void RecordSkyCrossing(long id)
    {
        int i = _sky.FindIndex(s => s.Id == id);
        if (i < 0 || _sky[i] is not { IsBridge: true, WorkRemaining: 0 } deck || deck.Crossings == long.MaxValue) return;
        // A passenger already on the deck may finish while admissions are suspended.
        _sky[i] = deck with { Crossings = deck.Crossings + 1, CrossingsToday = deck.CrossingsToday + 1 };
    }

    public void ResetSkyDaily()
    {
        for (int i = 0; i < _sky.Count; i++)
            if (_sky[i].CrossingsToday > 0) _sky[i] = _sky[i] with { CrossingsToday = 0 };
    }
}
