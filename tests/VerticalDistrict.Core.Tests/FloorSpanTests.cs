using System.Numerics;

namespace VerticalDistrict.Core.Tests;

internal static partial class Program
{
    // At 3,200 minor units for 32 bays, each paid bay costs exactly 100.
    private static ConstructionWorld SpanWorld(long cash = GenerousCash)
        => World(cash, catalog: AlterCatalog(root => root["floorConstructionCostMinor"] = 3_200));

    private static void SpanExtensions()
    {
        var world = SpanWorld();
        Succeeds(world.BuildFloorSpan(1, 2, 5));
        Succeeds(world.BuildFloorSpan(1, 8, 10));
        Succeeds(world.BuildFloorSpan(1, 19, 20));
        var before = Snapshot(world);
        var quote = world.QuoteFloorSpan(1, 2, 7);
        Succeeds(quote.Check);
        Equal(5L, quote.Width, "Selected bays 2 through 6");
        Equal(0x1Cu, quote.Existing, "Bays 2 through 4 were already paid");
        Equal(0x60u, quote.Added, "Only bays 5 and 6 are new");
        Equal(2, quote.NewCount, "Two new bays");
        Equal(200L, quote.Check.CostMinor, "Two-bay quote");
        Equal(before, Snapshot(world), "Preview preserves all original geometry and finances");

        int version = world.TopologyVersion, entries = world.Ledger.Count;
        long balance = world.CashMinor;
        Equal(200L, Succeeds(world.BuildFloorSpan(1, 2, 7)).CostMinor, "Committed extension cost");
        Equal(balance - 200, world.CashMinor, "Balance after extension");
        Equal(version + 1, world.TopologyVersion, "One topology invalidation for the span");
        Equal(entries + 1, world.Ledger.Count, "One ledger entry for the span");
        Equal(-200L, world.Ledger[^1].AmountMinor, "Exact extension ledger debit");
        Equal<BigInteger?>(0x60, world.Ledger[^1].AddedFloorMask, "Exact extension ledger geometry");

        var join = world.QuoteFloorSpan(1, 0, 9);
        Equal(0x83u, join.Added, "Left extension and enclosed gap are the only new bays");
        Equal(300L, Succeeds(world.BuildFloorSpan(1, 0, 9)).CostMinor, "Quote charges all three new bays");
        True(ConstructionWorld.Runs(world.FloorMask(1)).SequenceEqual([(0, 10), (19, 20)]),
            "Joining the first wings preserves the gap before the independent wing");
        before = Snapshot(world);
        var noChange = world.QuoteFloorSpan(1, 3, 10);
        True(noChange.NoChange && noChange.ExistingCount == 7, "Existing coverage is a seven-bay no-op");
        Equal(0L, Succeeds(world.BuildFloorSpan(1, 3, 10)).CostMinor, "Repeating paid coverage is free");
        Equal(before, Snapshot(world), "A no-op keeps funds, ledger, masks and topology unchanged");
    }

    private static void SpanSupport()
    {
        foreach (int direction in new[] { -1, 1 })
        {
            var world = SpanWorld();
            int floor = 2 * direction;
            Succeeds(world.BuildFloorSpan(direction, 0, 5));
            Succeeds(world.BuildFloorSpan(direction, 7, 10));
            Succeeds(world.BuildFloorSpan(floor, 1, 4));
            var quote = world.QuoteFloorSpan(floor, 2, 9);
            Fails(quote.Check, "Mixed support must block the full command");
            Equal(0x60u, quote.Unsupported, "Only bays 5 and 6 lack inward support");
            Equal(0xCu, quote.Existing, "Already-built bays remain compatible");
            Equal(500L, quote.Check.CostMinor, "The complete proposed price remains visible");
            RejectedUnchanged(world, () => world.BuildFloorSpan(floor, 2, 9), "Cannot purchase just the supported subset");
            Succeeds(world.BuildFloorSpan(direction, 5, 7));
            Succeeds(world.BuildFloorSpan(floor, 2, 9));
            Equal(0x1FEu, world.FloorMask(floor), "Filled support makes the exact selection buildable");
        }
    }

    private static void SpanAtrium()
    {
        var world = SpanWorld();
        var atrium = _catalog.Get("atrium");
        const int x = 4;
        int end = x + atrium.Width;
        Succeeds(world.BuildFloorSpan(1, x - 2, end + 2));
        Succeeds(world.BuildFloorSpan(2, x, x + 2));
        Succeeds(world.BuildFloorSpan(2, x + 3, end));
        RejectedUnchanged(world, () => world.BuildRoom(atrium.Id, x, 1), "Upper story has a one-bay hole inside the footprint");
        Succeeds(world.BuildFloorSpan(2, x + 2, x + 3));
        long? id = Succeeds(world.BuildRoom(atrium.Id, x, 1)).EntityId;
        var room = world.Rooms.Single();
        var quote = world.QuoteFloorSpan(2, x - 2, end + 2);
        Succeeds(quote.Check);
        Equal(atrium.Width, quote.ExistingCount, "The entire upper atrium remains compatible coverage");
        Equal(400L, Succeeds(world.BuildFloorSpan(2, x - 2, end + 2)).CostMinor, "Charge only for bays outside the atrium");
        True(ReferenceEquals(room, world.Rooms.Single()) && room.Id == id, "The original double-height room survives the extension");
        RejectedUnchanged(world, () => world.BuildRoom(SingleRoom().Id, x, 2), "The upper interior stays reserved by the same room");
    }

    private static void SpanStaleQuote()
    {
        var world = SpanWorld(cash: 400);
        Equal(400L, Succeeds(world.QuoteFloorSpan(1, 0, 4).Check).CostMinor, "Exact opening affordability");
        Succeeds(world.ApplyOperatingTransaction(-1, 0, "Operations", null, "Operating expense"));
        RejectedUnchanged(world, () => world.BuildFloorSpan(1, 0, 4), "One minor unit short at release");
        Succeeds(world.ApplyOperatingTransaction(1, 0, "Operations", null, "Operating income"));
        var preview = world.QuoteFloorSpan(1, 0, 4);
        Succeeds(preview.Check);
        Succeeds(world.BuildFloorSpan(1, 1, 3));
        var result = Succeeds(world.BuildFloorSpan(1, preview.First, preview.LastExclusive));
        Equal(200L, result.CostMinor, "An intervening purchase reduces the amount due at commit");
        Equal(0L, world.CashMinor, "Exactly affordable final balance");
        Equal<BigInteger?>(0x9, world.Ledger[^1].AddedFloorMask, "One transaction pays the two remaining ends");
        Equal(0xFu, world.FloorMask(1), "Exactly the original selected width is now committed");
    }

    private static void SpanBoundaries()
    {
        var world = World();
        Equal(256, world.SiteWidth, "Default plot in construction bays");
        int width = world.SiteWidth;
        var highBit = BigInteger.One << (width - 1);
        Equal((BigInteger.One << width) - 1, world.FloorMask(0), "All starting ground bays exist");
        True(ConstructionWorld.Runs(world.SiteMask).SequenceEqual([(0, width)]), "A complete mask is one run");
        True(ConstructionWorld.Runs(highBit | 1).SequenceEqual([(0, 1), (width - 1, width)]), "The two extreme bits are independent bays");
        foreach (var (first, last) in new[] { (-1, 1), (width - 1, width + 1), (0, 0), (12, 8), (int.MinValue, int.MaxValue) })
        {
            Fails(world.QuoteFloorSpan(1, first, last).Check);
            RejectedUnchanged(world, () => world.BuildFloorSpan(1, first, last), "Invalid endpoints must not be clamped");
        }
        True(!world.HasFloor(0, -1) && !world.HasFloor(0, width), "Out-of-bounds queries cannot wrap to an occupied bit");
        for (int floor = -1; floor >= -10; floor--)
            Succeeds(world.BuildFloorSpan(floor, 0, 1));
        for (int floor = 1; floor <= 249; floor++)
            Succeeds(world.BuildFloorSpan(floor, width - 1, width));
        Equal(BigInteger.One, world.FloorMask(-10), "B10 includes the leftmost bay");
        Equal(highBit, world.FloorMask(249), "Floor 249 includes the rightmost bay");
        True(!world.HasFloor(249, 31) && !world.HasFloor(249, 63) && !world.HasFloor(249, 127),
            "The last bay may not alias any earlier word");
        foreach (int floor in new[] { -11, 250, int.MinValue, int.MaxValue })
            RejectedUnchanged(world, () => world.BuildFloorSpan(floor, 0, 1), "Outside the world floor limits");

        var permit = World(rank: 1);
        int cap = _catalog.GetRank(1).AboveGroundFloorCap;
        for (int floor = 1; floor < cap; floor++)
            Succeeds(permit.BuildFloorSpan(floor, 13, 14));
        RejectedUnchanged(permit, () => permit.BuildFloorSpan(cap, 13, 14), "Supported bay above current permit");
        Succeeds(permit.PromoteRank(2));
        Succeeds(permit.BuildFloorSpan(cap, 13, 14));
    }

    private static void SpanRounding()
    {
        foreach (int fullPrice in new[] { 1, 101 })
        {
            var catalog = AlterCatalog(root => root["floorConstructionCostMinor"] = fullPrice);
            long total = (long)fullPrice * ConstructionWorld.Width / ConstructionWorld.LegacyWidth;
            var world = World(total, catalog: catalog);
            for (int i = 0; i < world.SiteWidth; i++)
            {
                int x = i * 13 % world.SiteWidth;
                var quote = world.QuoteFloorSpan(1, x, x + 1);
                True(!quote.NoChange && quote.NewCount == 1, "A new bay is real construction even when its prorated price is zero");
                long due = (i + 1) * fullPrice / ConstructionWorld.LegacyWidth - i * fullPrice / ConstructionWorld.LegacyWidth;
                Equal(due, Succeeds(world.BuildFloorSpan(1, x, x + 1)).CostMinor, "Carry fractional minor units to later purchases");
            }
            Equal(0L, world.CashMinor, "Separate purchases equal the complete slab price at the original rate");
            Equal(world.SiteMask, world.FloorMask(1), "Every bit present regardless of purchase order");
            Equal(world.SiteWidth, world.TopologyVersion, "Zero-price and positive-price purchases each change topology once");
        }
    }
}
