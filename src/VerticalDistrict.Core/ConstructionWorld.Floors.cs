using System.Numerics;

namespace VerticalDistrict.Core;

/// <summary>Half-open span on one level. Mask bits refer to absolute, zero-based bays.</summary>
public sealed record FloorProposal(int Floor, int First, int LastExclusive, BigInteger Existing, BigInteger Added,
    BigInteger Unsupported, CommandResult Check)
{
    public long Width => (long)LastExclusive - First;
    public int NewCount => ConstructionWorld.BayCount(Added);
    public int ExistingCount => ConstructionWorld.BayCount(Existing);
    public bool NoChange => Check.Success && Added == 0;
}

public sealed partial class ConstructionWorld
{
    // One non-negative bitset per built storey, including the permanent ground.
    // No per-cell allocation for empty space. A missing ledger mask always means
    // the original 32 paid bays, regardless of the current parcel dimensions.
    private static readonly BigInteger LegacySlab = SpanMask(0, LegacyWidth);
    private readonly Dictionary<int,BigInteger> _skyVoids = new();
    private int _skyTopology = -1;
    // Keep the paid underlying slab in structural replay. Walking and landings use the finished gallery.
    public BigInteger SuiteVoidMask(int floor)
    {
        if (_skyTopology != TopologyVersion)
        {
            _skyVoids.Clear();
            foreach (var room in _rooms.Where(r => r.DefinitionId == HotelCatalog.Sky))
                _skyVoids[room.Floor+1] = _skyVoids.GetValueOrDefault(room.Floor+1) | SpanMask(room.X+1,room.X+3);
            _skyTopology = TopologyVersion;
        }
        return _skyVoids.GetValueOrDefault(floor);
    }

    public BigInteger FloorMask(int floor) => _floorMasks.GetValueOrDefault(floor);
    public bool HasFloor(int floor, int x) => (uint)x < SiteWidth && ((FloorMask(floor) >> x) & 1) != 0;

    public static BigInteger SpanMask(int first, int lastExclusive)
    {
        if (first < 0 || lastExclusive > MaximumSiteWidth || first >= lastExclusive) return 0;
        return ((BigInteger.One << (lastExclusive - first)) - 1) << first;
    }

    public bool Covers(int floor, int first, int lastExclusive)
    {
        if (lastExclusive > SiteWidth) return false;
        var needed = SpanMask(first, lastExclusive);
        return !needed.IsZero && (FloorMask(floor) & needed) == needed;
    }

    public static int BayCount(BigInteger mask) => (int)BigInteger.PopCount(mask);
    public static int FirstBay(BigInteger mask) => (int)BigInteger.TrailingZeroCount(mask);
    public static int EndBay(BigInteger mask) => (int)mask.GetBitLength();

    public static IEnumerable<(int First, int LastExclusive)> Runs(BigInteger mask)
    {
        while (mask.Sign > 0)
        {
            int first = FirstBay(mask);
            // Carry through the lowest uninterrupted run, then drop exactly those bits.
            var carried = mask + (BigInteger.One << first);
            yield return (first, FirstBay(carried));
            mask &= carried;
        }
    }

    // The catalogue is priced per original 32 bays. Preserve per-bay costs and
    // difference-of-totals rounding when extending an existing level in any order.
    public static long FloorSpanCost(long fullCostMinor, BigInteger before, BigInteger added)
    {
        Int128 Total(BigInteger mask) => (Int128)fullCostMinor * BayCount(mask) / LegacyWidth;
        return checked((long)(Total(before | added) - Total(before)));
    }

    public FloorProposal QuoteFloorSpan(int floor, int first, int lastExclusive)
    {
        var selected = lastExclusive <= SiteWidth ? SpanMask(first, lastExclusive) : BigInteger.Zero;
        if (selected == 0)
            return new(floor, first, lastExclusive, 0, 0, 0, Fail($"Select a span inside bays 1–{SiteWidth}."));
        BigInteger before = FloorMask(floor);
        BigInteger existing = before & selected;
        BigInteger added = selected & ~before;
        long cost = FloorSpanCost(Catalog.FloorConstructionCostMinor, before, added);
        var bounds = ValidateFloorBounds(floor);
        if (!bounds.Success) return new(floor, first, lastExclusive, existing, added, 0, bounds with { CostMinor = cost });
        BigInteger sky = added & SkyMask(floor);
        if (sky != 0)
            return new(floor, first, lastExclusive, existing, added, sky,
                new(false, $"Bay {FirstBay(sky) + 1} is reserved for a Sky Lobby or Skybridge.", cost));
        // A tall lobby has no walkable intermediate surface. Its roof carries a normal paid slab.
        BigInteger reserved = added & LobbyVoidMask(floor);
        if (reserved != 0)
            return new(floor, first, lastExclusive, existing, added, reserved,
                new(false, $"Bay {FirstBay(reserved) + 1} is inside an open lobby. Build above its ceiling.", cost));
        if (added == 0) return new(floor, first, lastExclusive, existing, 0, 0, new(true, "Already built. No charge."));
        int support = floor - Math.Sign(floor);
        BigInteger unsupported = added & ~(FloorMask(support) | LobbySupportMask(floor));
        var check = unsupported == 0
            ? ValidateTransaction(cost, "Supported span.")
            : new CommandResult(false, $"Bay {FirstBay(unsupported) + 1} needs support on level {support} first.", cost);
        return new(floor, first, lastExclusive, existing, added, unsupported, check);
    }

    public CommandResult BuildFloorSpan(int floor, int first, int lastExclusive)
    {
        // Never trust a cached quote. Validate cost, structure, rank and counters on this command tick.
        var quote = QuoteFloorSpan(floor, first, lastExclusive);
        if (!quote.Check.Success || quote.NoChange) return quote.Check;
        var transaction = PrepareTransaction("Construction.Floor", null, floor, -quote.Check.CostMinor,
            quote.Added == LegacySlab ? $"Built floor {floor}." : $"Added {quote.NewCount} bay(s) on floor {floor} within bays {first + 1}–{lastExclusive}.")
            with { AddedFloorMask = quote.Added == LegacySlab ? null : quote.Added };
        _floorMasks[floor] = FloorMask(floor) | quote.Added;
        Commit(transaction);
        return quote.Check with { Message = transaction.Description };
    }

    // Preserve the single, complete-slab scenario API (including duplicate-command rejection).
    public CommandResult ValidateFloor(int floor) => FloorMask(floor) == SiteMask
        ? Fail("A floor slab already exists here.") : QuoteFloorSpan(floor, 0, SiteWidth).Check;

    public CommandResult BuildFloor(int floor) => FloorMask(floor) == SiteMask
        ? Fail("A floor slab already exists here.") : BuildFloorSpan(floor, 0, SiteWidth);
}
