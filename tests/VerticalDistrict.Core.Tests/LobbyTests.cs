using System.Numerics;

namespace VerticalDistrict.Core.Tests;

internal static partial class Program
{
    private static void LobbyVolumes()
    {
        foreach (var (height, price) in new[] { (1, 200_000L), (2, 325_000L), (3, 475_000L) })
        {
            var world = World(rank: 1);
            var original = Snapshot(world);
            var preview = world.QuoteLobby(0, 3, 10, height);
            Equal(7L, preview.Width, "Selected width");
            Equal(7 * price, Succeeds(preview.Check).CostMinor, "Seven-bay price");
            Equal(original, Snapshot(world), "Preview has no structural or financial side effects");
            var built = Succeeds(world.BuildLobby(0, 3, 10, height));
            Equal(7 * price, built.CostMinor, "Committed quote");
            Equal(1, world.TopologyVersion, "One structural transaction");
            Equal(1, world.Ledger.Count, "One payment");
            var room = world.Rooms.Single();
            Equal(7, world.RoomWidth(room), "Variable width");
            Equal(height, world.RoomHeight(room), "Reserved height");
            Equal(_catalog.GetLobby(height).Id, world.Ledger.Single().LobbyVariantId, "Stable variant ID");
            Equal(ConstructionWorld.SpanMask(3, 10), world.LobbySupportMask(height), "Exact roof footprint");
            Equal(new[] { 0 }, world.Floors.ToArray(), "Only G is walkable");
            for (int level = 0; level < height; level++)
            {
                RejectedUnchanged(world, () => world.BuildRoom("office", 4, level), "No room in the lobby");
                if (level == 0) continue;
                Equal(ConstructionWorld.SpanMask(3, 10), world.LobbyVoidMask(level), "Exact open volume");
                True(!world.HasFloor(level, 5), "No intermediate corridor");
                var quote = world.QuoteFloorSpan(level, 1, 4);
                True(!quote.Check.Success && quote.Check.Message.Contains("lobby"), "Explicit floor conflict");
                RejectedUnchanged(world, () => world.BuildFloorSpan(level, 1, 4), "No partial clipping into a lobby");
                Succeeds(world.BuildFloorSpan(level, 10, 15));
                Succeeds(world.BuildRoom("office", 10, level));
            }
        }
    }

    private static void LobbyExtensions()
    {
        var world = World();
        var id = Succeeds(world.BuildLobby(0, 6, 8, 3)).EntityId!.Value;
        var initial = world.Ledger.Single();
        var quote = world.QuoteLobby(0, 4, 10, 3);
        Equal(2, quote.ExistingCount, "Reused bays");
        Equal(4, quote.NewCount, "Purchased bays");
        Equal(4 * 475_000L, quote.Check.CostMinor, "Only both edges charged");
        var extension = Succeeds(world.BuildLobby(0, 4, 10, 3));
        Equal(id, extension.EntityId, "Same room ID");
        Equal(4, world.Rooms.Single().X, "New street edge");
        Equal(6, world.RoomWidth(world.Rooms.Single()), "Connected extent");
        Equal(initial, world.Ledger.First(), "Original payment is immutable");
        Equal(2, world.TopologyVersion, "One change per drag");
        Equal<BigInteger?>(0xC0, world.Ledger.Last().PreviousLobbyMask, "Original two bays");
        Equal<BigInteger?>(0x330, world.Ledger.Last().AddedLobbyMask, "Exactly four added bays");
        var before = Snapshot(world);
        Equal(0L, Succeeds(world.BuildLobby(0, 5, 9, 3)).CostMinor, "Repeated coverage is free");
        Equal(before, Snapshot(world), "No duplicate ledger or topology changes");
        Succeeds(world.BuildLobby(0, 10, 11, 3));
        Succeeds(world.BuildLobby(0, 3, 4, 3));
        Equal(8 * 475_000L, world.RoomConstructionCost(world.Rooms.Single()), "Total construction price");
        Equal(-4 * 475_000L, Succeeds(world.DemolishRoom(id)).CostMinor, "Salvage includes all additions");
        Equal(0u, world.LobbyVoidMask(1), "Demolition removes the volume");
        Succeeds(world.BuildFloorSpan(1, 3, 11));
    }

    private static void LobbyRejection()
    {
        var world = World(cash: 950_000);
        Succeeds(world.QuoteLobby(0, 0, 2, 3).Check);
        Succeeds(world.ApplyOperatingTransaction(-1, 0, "Expense", null, "Operating expense"));
        RejectedUnchanged(world, () => world.BuildLobby(0, 0, 2, 3), "One cent short at release");
        Succeeds(world.ApplyOperatingTransaction(1, 0, "Income", null, "Operating income"));
        Succeeds(world.BuildLobby(0, 0, 2, 3));
        Equal(0L, world.CashMinor, "Exact budget");
        Succeeds(world.BuildLobby(0, 0, 2, 3));
        world = World();
        Succeeds(world.QuoteLobby(0, 2, 10, 3).Check);
        Succeeds(world.BuildFloorSpan(1, 7, 12));
        Succeeds(world.BuildFloorSpan(2, 7, 12));
        Succeeds(world.BuildRoom("office", 7, 2));
        var neighbor = world.Rooms.Single();
        True(world.QuoteLobby(0, 2, 10, 3).Check.Message.Contains("Office"), "Identifies the upper conflict");
        RejectedUnchanged(world, () => world.BuildLobby(0, 2, 10, 3), "Upper room built between preview and release");
        RejectedUnchanged(world, () => world.BuildLobby(0, 2, 10, 2), "Upper slab conflict");
        Succeeds(world.BuildLobby(0, 2, 7, 3));
        RejectedUnchanged(world, () => world.BuildLobby(0, 2, 8, 3), "Entire extension rejected if it would disturb the upper room");
        True(ReferenceEquals(neighbor, world.Rooms[0]), "Adjacent room is preserved");
        RejectedUnchanged(world, () => world.BuildLobby(0, 0, 1, 3), "Disconnected proposal");
        RejectedUnchanged(world, () => world.BuildLobby(0, 1, 2, 2), "Incompatible adjacent height");
        RejectedUnchanged(world, () => world.BuildLobby(0, 2, 7, 1), "Height conversion denied");
        RejectedUnchanged(world, () => world.BuildRoom("lobby", 12, 0), "Legacy command cannot bypass the matching height rule");
    }

    private static void LobbyRoofs()
    {
        var world = World();
        var id = Succeeds(world.BuildLobby(0, 5, 10, 3)).EntityId!.Value;
        RejectedUnchanged(world, () => world.BuildFloorSpan(3, 4, 10), "Outside the roof is unsupported");
        RejectedUnchanged(world, () => world.BuildRoom("office", 5, 3), "The lobby price does not buy a walkable floor");
        Equal(5 * 15_625L, Succeeds(world.BuildFloorSpan(3, 5, 10)).CostMinor, "Only the normal slab is charged");
        Equal(0L, Succeeds(world.BuildFloorSpan(3, 5, 10)).CostMinor, "No duplicate slab");
        var office = Succeeds(world.BuildRoom("office", 5, 3)).EntityId!.Value;
        Succeeds(world.BuildLobby(0, 7, 13, 3));
        Succeeds(world.BuildFloorSpan(3, 8, 13));
        Succeeds(world.BuildFloorSpan(4, 5, 13));
        RejectedUnchanged(world, () => world.DemolishRoom(id), "Supports upper floor");
        Succeeds(world.DemolishFloor(4));
        Succeeds(world.DemolishRoom(office));
        Succeeds(world.DemolishFloor(3));
        Succeeds(world.DemolishRoom(id));
        Equal(0u, world.LobbySupportMask(3), "Removed roof cannot support a new slab");
        RejectedUnchanged(world, () => world.BuildFloorSpan(3, 5, 10), "No floating slab");
    }

    private static void LegacyLobbyExtension()
    {
        var world = World(catalog: AlterCatalog(root => Facility(root, "lobby")["costMinor"] = 1_000_001));
        Succeeds(world.BuildFloor(1));
        var transfer = Succeeds(world.BuildRoom("lobby", 8, 1)).EntityId;
        var left = Succeeds(world.BuildRoom("lobby", 6, 0)).EntityId;
        var right = Succeeds(world.BuildRoom("lobby", 12, 0)).EntityId;
        var before = Snapshot(world);
        Succeeds(world.BuildLobby(0, 8, 16, 1));
        Equal(before, Snapshot(world), "Overlapping original sections are free");
        Equal(right, Succeeds(world.BuildLobby(0, 8, 21, 1)).EntityId, "Extend only the right section");
        Equal(left, Succeeds(world.BuildLobby(0, 4, 17, 1)).EntityId, "Extend only the left section");
        Equal(transfer, world.Rooms[0].Id, "Transfer hall identity preserved");
        Equal(6, world.RoomWidth(world.Rooms[0]), "Transfer hall left untouched");
        Equal(9, world.RoomWidth(world.Rooms[2]), "New right section width");
        Equal(8, world.RoomWidth(world.Rooms[1]), "New left section width");
        Equal(-700_000L, Succeeds(world.DemolishRoom(left!.Value)).CostMinor, "Legacy price and extension rounded once");
    }

    private static void WideLobbies()
    {
        for (int height = 1; height <= 3; height++)
        {
            var world = World();
            int edge = ConstructionWorld.LegacyWidth;
            var id = Succeeds(world.BuildLobby(0, edge - 5, edge, height)).EntityId;
            Succeeds(world.BuildFloorSpan(height, edge - 5, edge));
            var extension = Succeeds(world.BuildLobby(0, edge - 1, 132, height));
            Equal(id, extension.EntityId, "A right extension preserves lobby identity");
            Equal((132 - edge) * _catalog.GetLobby(height).CostPerBayMinor, extension.CostMinor, "Charge only for added bays");
            Equal(ConstructionWorld.SpanMask(edge - 5, edge), world.FloorMask(height), "No slab was added by extending the lobby");
            for (int level = 1; level < height; level++)
            {
                Equal(BigInteger.Zero, world.FloorMask(level), "No intermediate floor in an open lobby");
                RejectedUnchanged(world, () => world.BuildFloorSpan(level, 128, 132), "High bays remain reserved");
            }
            Succeeds(world.BuildFloorSpan(height, edge - 1, 64));
            Succeeds(world.BuildFloorSpan(height, 65, 132));
            RejectedUnchanged(world, () => world.BuildFloorSpan(height + 1, 63, 66), "A one-bay gap still blocks support");
            var shop = Succeeds(world.BuildRoom("shop", 128, height));
            Succeeds(world.DemolishRoom(shop.EntityId!.Value));
            True(world.Covers(height, 128, 132) && !world.HasFloor(height, 64), "Demolition kept the new slab and the gap");
        }
    }

    private static void LobbyContent()
    {
        RejectCatalog(root => root.Remove("lobbyVariants"), "Missing lobby options");
        RejectCatalog(root => root["lobbyVariants"]![1]!["height"] = 3, "Duplicate lobby height");
        RejectCatalog(root => root["lobbyVariants"]![2]!["id"] = "lobby-1", "Duplicate variant ID");
        RejectCatalog(root => root["lobbyVariants"]![1]!["costPerBayMinor"] = long.MaxValue, "Unrepresentable price");
        var world = World(rank: 1, catalog: AlterCatalog(root => root["ranks"]![0]!["aboveGroundFloorCap"] = 2));
        RejectedUnchanged(world, () => world.BuildLobby(0, 0, 1, 3), "All stories count against the rank limit");
        foreach (var (floor, first, end, height) in new[]
                 { (-1, 2, 6, 1), (1, 3, 4, 1), (0, 0, 1, 4), (0, 0, 1, 0), (0, 0, 0, 1),
                   (0, -1, 1, 2), (0, world.SiteWidth - 1, world.SiteWidth + 1, 2), (0, int.MinValue, int.MaxValue, 2) })
            RejectedUnchanged(world, () => world.BuildLobby(floor, first, end, height), "Invalid lobby request");
        Succeeds(world.BuildLobby(0, world.SiteWidth - 1, world.SiteWidth, 2));
        Succeeds(world.BuildLobby(0, 0, world.SiteWidth, 2));
        Equal(world.SiteMask, world.LobbyVoidMask(1), "The entire width can be reserved");
    }
}
