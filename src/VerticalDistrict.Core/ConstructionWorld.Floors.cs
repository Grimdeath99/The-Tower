using System.Numerics;

namespace VerticalDistrict.Core;

/// <summary>Half-open span on one level. Mask bits refer to absolute, zero-based bays.</summary>
public sealed record FloorProposal(int Floor, int First, int LastExclusive, uint Existing, uint Added,
    uint Unsupported, CommandResult Check)
{
    public long Width => (long)LastExclusive - First;
    public int NewCount => BitOperations.PopCount(Added);
    public int ExistingCount => BitOperations.PopCount(Existing);
    public bool NoChange => Check.Success && Added == 0;
}

public sealed partial class ConstructionWorld
{
    // One bit per bay on this 32-bay plot. A level exists iff it contains at least one paid bay or is G.
    public uint FloorMask(int floor) => _floorMasks.GetValueOrDefault(floor);
    public bool HasFloor(int floor, int x) => (uint)x < Width && (FloorMask(floor) & (1u << x)) != 0;

    public static uint SpanMask(int first, int lastExclusive)
    {
        if (first < 0 || lastExclusive > Width || first >= lastExclusive) return 0;
        // Never shift a uint by 32: C# would wrap the shift count back to zero.
        return (uint.MaxValue << first) & (uint.MaxValue >> (Width - lastExclusive));
    }

    public bool Covers(int floor, int first, int lastExclusive)
    {
        uint needed = SpanMask(first, lastExclusive);
        return needed != 0 && (FloorMask(floor) & needed) == needed;
    }

    public static IEnumerable<(int First, int LastExclusive)> Runs(uint mask)
    {
        while (mask != 0)
        {
            int first = BitOperations.TrailingZeroCount(mask);
            int end = first + BitOperations.TrailingZeroCount(~(mask >> first));
            yield return (first, end);
            mask &= ~SpanMask(first, end);
        }
    }

    // Pro-rate the catalogue's complete-slab price. Difference of cumulative costs keeps pennies
    // consistent across any order of extensions, even for custom prices not divisible by Width.
    public static long FloorSpanCost(long fullCostMinor, uint before, uint added)
    {
        long Total(uint mask) => (long)((Int128)fullCostMinor * BitOperations.PopCount(mask) / Width);
        return Total(before | added) - Total(before);
    }

    public FloorProposal QuoteFloorSpan(int floor, int first, int lastExclusive)
    {
        uint selected = SpanMask(first, lastExclusive);
        if (selected == 0)
            return new(floor, first, lastExclusive, 0, 0, 0, Fail($"Select a span inside bays 1–{Width}."));
        uint before = FloorMask(floor);
        uint existing = before & selected;
        uint added = selected & ~before;
        long cost = FloorSpanCost(FloorCostMinor, before, added);
        var bounds = ValidateFloorBounds(floor);
        if (!bounds.Success) return new(floor, first, lastExclusive, existing, added, 0, bounds with { CostMinor = cost });
        // A tall lobby has no walkable intermediate surface. Its roof carries a normal paid slab.
        uint reserved = added & LobbyVoidMask(floor);
        if (reserved != 0)
            return new(floor, first, lastExclusive, existing, added, reserved,
                new(false, $"Bay {BitOperations.TrailingZeroCount(reserved) + 1} is inside an open lobby. Build above its ceiling.", cost));
        if (added == 0) return new(floor, first, lastExclusive, existing, 0, 0, new(true, "Already built. No charge."));
        int support = floor - Math.Sign(floor);
        uint unsupported = added & ~(FloorMask(support) | LobbySupportMask(floor));
        var check = unsupported == 0
            ? ValidateTransaction(cost, "Supported span.")
            : new CommandResult(false, $"Bay {BitOperations.TrailingZeroCount(unsupported) + 1} needs support on level {support} first.", cost);
        return new(floor, first, lastExclusive, existing, added, unsupported, check);
    }

    public CommandResult BuildFloorSpan(int floor, int first, int lastExclusive)
    {
        // Never trust a cached quote. Validate cost, structure, rank and counters on this command tick.
        var quote = QuoteFloorSpan(floor, first, lastExclusive);
        if (!quote.Check.Success || quote.NoChange) return quote.Check;
        var transaction = PrepareTransaction("Construction.Floor", null, floor, -quote.Check.CostMinor,
            quote.Added == uint.MaxValue ? $"Built floor {floor}." : $"Added {quote.NewCount} bay(s) on floor {floor} within bays {first + 1}–{lastExclusive}.")
            with { AddedFloorMask = quote.Added == uint.MaxValue ? null : quote.Added };
        _floorMasks[floor] = FloorMask(floor) | quote.Added;
        Commit(transaction);
        return quote.Check with { Message = transaction.Description };
    }

    // Preserve the single, complete-slab scenario API (including duplicate-command rejection).
    public CommandResult ValidateFloor(int floor) => FloorMask(floor) == uint.MaxValue
        ? Fail("A floor slab already exists here.") : QuoteFloorSpan(floor, 0, Width).Check;

    public CommandResult BuildFloor(int floor) => FloorMask(floor) == uint.MaxValue
        ? Fail("A floor slab already exists here.") : BuildFloorSpan(floor, 0, Width);
}
