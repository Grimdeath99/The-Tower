using VerticalDistrict.Core.Persistence;

namespace VerticalDistrict.Core.Tests;

internal static partial class Program
{
    private static void DuplexConstruction()
    {
        var homes = _catalog.Definitions.Where(d => d.Residential != null && d.Height == 2).ToArray();
        Equal(5, homes.Length, "Number of two-storey homes");
        foreach (var home in homes)
        {
            var world = World(rank: home.MinimumRank);
            int x = world.SiteWidth - home.Width;
            Succeeds(world.BuildFloorSpan(1, x, world.SiteWidth));
            long cash = world.CashMinor;
            var built = Succeeds(world.BuildRoom(home.Id, x, 0));
            Equal(cash - home.CostMinor, world.CashMinor, "Whole-home price at the site edge");
            Equal(2, world.Ledger.Count, "One supporting floor purchase and one room");
            Equal(built.EntityId!.Value, world.Rooms.Single().Id, "Single room identity");
            var restored = ConstructionWorld.FromSnapshot(_catalog, world.CaptureSnapshot());
            Equal(Snapshot(world), Snapshot(restored), "Reload preserves both rows and original cost");
            RejectedUnchanged(restored, () => restored.DemolishFloor(1), "Upper slab still in use");
            foreach (int row in new[] { 0, 1 })
                RejectedUnchanged(restored, () => restored.BuildRoom("micro-studio", x - 1, row),
                    $"One overlapping bay on floor {row}");
            Succeeds(restored.DemolishRoom(built.EntityId.Value));
            Equal(cash - home.CostMinor + home.CostMinor / 2, restored.CashMinor, "One salvage payment");
            RejectedUnchanged(restored, () => restored.DemolishRoom(built.EntityId.Value), "No duplicate salvage");
            Succeeds(restored.BuildRoom("micro-studio", x, 0));
            Succeeds(restored.BuildRoom("micro-studio", x, 1));
            Equal(Snapshot(restored), Snapshot(ConstructionWorld.FromSnapshot(_catalog, restored.CaptureSnapshot())),
                "Both slabs can be reused after demolition and reload");
        }
    }

    private static void DuplexRejection()
    {
        const string id = "compact-maisonette";
        var home = _catalog.Get(id);
        var world = World(rank: home.MinimumRank);
        void BlockedAt(int floor, int obstruction)
        {
            var check = world.ValidateRoom(id, 4, floor);
            Fails(check);
            True(check.Message.Contains($"floor {obstruction}", StringComparison.OrdinalIgnoreCase),
                $"Preview should identify floor {obstruction} in '{check.Message}'");
            RejectedUnchanged(world, () => world.BuildRoom(id, 4, floor), "Both rows must be clear");
        }
        Succeeds(world.BuildFloorSpan(1, 4, 6));
        BlockedAt(0, 1);
        Succeeds(world.BuildFloorSpan(1, 6, 8));
        Succeeds(world.ValidateRoom(id, 4, 0));
        Succeeds(world.BuildRoom("micro-studio", 6, 1));
        BlockedAt(0, 1);
        int cap = _catalog.GetRank(world.Rank).AboveGroundFloorCap;
        BlockedAt(cap - 1, cap);
        world = World(rank: 7);
        BlockedAt(249, 250);
        var slab = world.QuoteFloorSpan(1, 4, 7).Check.CostMinor;
        world = World(home.CostMinor + slab - 1, rank: 7);
        Succeeds(world.BuildFloorSpan(1, 4, 7));
        RejectedUnchanged(world, () => world.BuildRoom(id, 4, 0), "Cannot afford the whole home");
        Succeeds(world.ApplyOperatingTransaction(1, 0, "Operations", null, "Income"));
        Succeeds(world.BuildRoom(id, 4, 0));
        Equal(0L, world.CashMinor, "Exact budget buys the whole home");
    }
}
