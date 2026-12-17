using System.Text.Json;

namespace VerticalDistrict.Core.Tests;

internal static partial class Program
{
    private static void SmallDecorRegistry()
    {
        (string Id, int Rank, int Capacity, int Seats, int Build, int Upkeep)[] expected =
        [
            ("bonsai-nook",     1, 1, 0, 150, 2),
            ("reading-seat",    1, 1, 1, 165, 2),
            ("porcelain-niche", 2, 1, 0, 190, 2),
            ("moon-window",     1, 1, 1, 145, 2),
            ("jellyfish-tank",  3, 2, 0, 295, 5),
            ("clock-niche",     2, 1, 0, 215, 3),
            ("orchid-corner",   1, 1, 0, 155, 2),
            ("hearth-nook",     2, 1, 0, 240, 4),
            ("lantern-cove",    1, 1, 0, 145, 2),
            ("glass-mosaic",    2, 1, 0, 205, 2),
            ("bamboo-spring",   2, 1, 0, 235, 4),
            ("velvet-seat",     1, 1, 1, 170, 2),
            ("fern-bench",      1, 2, 2, 285, 3),
            ("map-gallery",     1, 3, 0, 310, 3),
            ("sunset-sofa",     2, 3, 2, 350, 4),
            ("rain-wall",       3, 2, 0, 475, 7),
            ("record-lounge",   2, 2, 1, 385, 5),
            ("star-alcove",     3, 2, 0, 445, 5)
        ];
        var old = AlterCatalog(root => root.Remove("includeSmallDecorRooms"));
        var rooms = DecorCatalog.Rooms;
        Equal(42, rooms.Count, "Decor room count");
        Equal(48, DecorCatalog.Pieces.Count, "Furnishings remain separate");
        True(rooms.Take(24).All(d => old.TryGet(d.Id, out _)) &&
            rooms.All(d => _catalog.Definitions.Count(f => f.Id == d.Id) == 1), "Original or duplicate room IDs");
        Equal(old.Definitions.Count + expected.Length, _catalog.Definitions.Count, "Small Decor inventory");
        var existing = JsonSerializer.SerializeToNode(_catalog.Get("bonsai-nook"), new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        existing["description"] = "Already installed in this registry.";
        var merged = AlterCatalog(root => root["facilities"]!.AsArray().Add(existing.DeepClone()));
        Equal(_catalog.Definitions.Count, merged.Definitions.Count, "Register only missing designs");
        Equal("Already installed in this registry.", merged.Get("bonsai-nook").Description, "Retain matching metadata");
        existing["width"] = 2;
        RejectCatalog(root => root["facilities"]!.AsArray().Add(existing.DeepClone()), "Reject conflicting pre-registered bays");
        var bench = DecorCatalog.Get("oak-bench");
        for (int i = 0; i < expected.Length; i++)
        {
            var item = expected[i];
            var d = rooms[24 + i];
            var f = _catalog.Get(item.Id);
            int width = i < 12 ? 1 : 2;
            Equal(item.Id, d.Id, "Room and page order");
            True(!old.TryGet(d.Id, out _) && DecorCatalog.IsSmallRoom(d.Id) && !DecorCatalog.IsPiece(d.Id)
                && d.Group == (width == 1 ? "1 Bay" : "2 Bays") && d.Width == width && d.Height == 1 &&
                f.Width == width && f.Height == 1 && d.Fps > 0, d.Id + " group, footprint or animation");
            True(d.Rank == item.Rank && f.MinimumRank == item.Rank && d.Capacity == item.Capacity &&
                d.Seats == item.Seats && f.Operations is { Model: "Public", StaffRequired: 0 } &&
                f.Operations.Capacity == item.Capacity, d.Id + " rank or public capacity");
            Equal(bench.CostMinor * item.Build / 100, f.CostMinor, d.Id + " construction");
            Equal(bench.UpkeepMinor * item.Upkeep, f.Operations.DailyUpkeepMinor, d.Id + " maintenance");
        }
    }

    private static void SmallDecorGap()
    {
        var world = World();
        // Bays 01–04 contain the Reading Lounge. Bay 05 is clear. Bays 06–07 hold the Fern Bench.
        Succeeds(world.BuildRoom("reading-lounge", 0, 0));
        Succeeds(world.BuildRoom("fern-bench", 5, 0));
        var neighbors = world.Rooms.ToArray();
        foreach (var d in DecorCatalog.Rooms.Where(d => d.Group == "2 Bays"))
        {
            Fails(world.ValidateRoom(d.Id, 4, 0), d.Id + " second bay blocked");
            RejectedUnchanged(world, () => world.BuildRoom(d.Id, 4, 0), d.Id + " second bay blocked");
        }
        var single = DecorCatalog.Rooms.Where(d => d.Group == "1 Bay").ToArray();
        foreach (var d in single)
        {
            Succeeds(world.ValidateRoom(d.Id, 4, 0));
            long id = Succeeds(world.BuildRoom(d.Id, 4, 0)).EntityId!.Value;
            Fails(world.ValidateRoom(d.Id, 4, 0));
            Succeeds(world.DemolishRoom(id));
            True(neighbors.SequenceEqual(world.Rooms), "The gap changed a neighbor");
        }
        for (int i = 0; i < single.Length; i++) Succeeds(world.BuildRoom(single[i].Id, 7 + i, 0));
        var loaded = ConstructionWorld.FromSnapshot(_catalog, world.CaptureSnapshot());
        var row = loaded.Rooms.Where(r => r.X >= 7).ToArray();
        Equal(12, row.Select(r => r.Id).Distinct().Count(), "Twelve independent IDs");
        Equal(13, row.Sum(r => _catalog.Get(r.DefinitionId).Operations.Capacity), "Visitor places");
        Equal(3, row.Sum(r => DecorCatalog.Get(r.DefinitionId).Seats), "Built-in seats");
        foreach (var room in row)
        {
            Succeeds(loaded.DemolishRoom(room.Id));
            Succeeds(loaded.ValidateRoom(room.DefinitionId, room.X, 0));
        }
        True(neighbors.SequenceEqual(loaded.Rooms), "Individual demolition removed a neighbor");
    }

    private static void SmallDecorEdges()
    {
        int last = ConstructionWorld.Width - 1;
        var high = World();
        for (int floor = 1; floor <= ConstructionWorld.MaxFloor; floor++)
            Succeeds(high.BuildFloorSpan(floor, last, last + 1));
        RejectedUnchanged(high, () => high.BuildRoom("fern-bench", last - 1, ConstructionWorld.MaxFloor), "Missing first slab");
        Succeeds(high.BuildRoom("bonsai-nook", last, ConstructionWorld.MaxFloor));
        var partial = World();
        Succeeds(partial.BuildFloorSpan(1, 8, 9));
        RejectedUnchanged(partial, () => partial.BuildRoom("fern-bench", 8, 1), "Missing second slab");
        Succeeds(partial.BuildRoom("moon-window", 8, 1));
        foreach (var d in DecorCatalog.Rooms.Where(d => DecorCatalog.IsSmallRoom(d.Id)))
        {
            int x = ConstructionWorld.Width - d.Width;
            if (d.Rank > 1) Fails(World(rank: d.Rank - 1).ValidateRoom(d.Id, x, 0), d.Id + " locked");
            var shortCash = World(d.CostMinor - 1);
            RejectedUnchanged(shortCash, () => shortCash.BuildRoom(d.Id, x, 0), d.Id + " short by one cent");
            var exact = World(d.CostMinor, d.Rank);
            RejectedUnchanged(exact, () => exact.BuildRoom(d.Id, x + 1, 0), d.Id + " out of bounds");
            long id = Succeeds(exact.BuildRoom(d.Id, x, 0)).EntityId!.Value;
            True(exact.CashMinor == 0 && exact.Ledger.Single().AmountMinor == -d.CostMinor, d.Id + " purchase");
            Succeeds(exact.DemolishRoom(id));
            Equal(d.CostMinor / 2, exact.CashMinor, d.Id + " single salvage");
            RejectedUnchanged(exact, () => exact.DemolishRoom(id), d.Id + " repeat salvage");
        }
    }
}
