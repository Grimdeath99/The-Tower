using VerticalDistrict.Core.Persistence;

namespace VerticalDistrict.Core.Tests;

internal static partial class Program
{
    private static void LeisureRegistry()
    {
        Equal(24, _catalog.Definitions.Count(d => d.Leisure != null), "Registered venues");
        True(LeisureCatalog.Groups.SequenceEqual(["Fitness", "Games", "Shows", "Attractions"]), "Leisure navigation order");
        foreach (var group in LeisureCatalog.Groups)
            Equal(6, LeisureCatalog.Venues.Count(v => v.Group == group), $"Venues in {group}");
        foreach (var v in LeisureCatalog.Venues)
        {
            Equal(v.Id, LeisureCatalog.ResolvePackId(v.PackId), $"Alias for {v.Id}");
            Equal(v, _catalog.Get(v.Id).Leisure, $"Placement and booking use the same {v.Id} policy");
        }
        True(_catalog.Get("cinema") is { Width: 8, Height: 1, Leisure: null }, "Legacy cinema definition changed");
        Equal("multiplex-cinema", LeisureCatalog.ResolvePackId("cinema"), "Pack cinema alias");
        True(_catalog.Get("multiplex-cinema") is { Width: 16, Height: 3, MinimumRank: 3,
            Operations.Capacity: 230,
            Leisure: { Capacity: 230, PriceMinor: 1600, VisitMinutes: 100, ResetMinutes: 20 } }, "Cinema specification");
        True(_catalog.Get("grand-concert-hall") is { MinimumRank: 7 }, "Rank 7 reward");
        True(_catalog.Get("home-gym-condo").Leisure == null && _catalog.Get("planet-gallery").Leisure == null,
            "Private or free activity became a ticketed venue");
        var previous = BeforePricing("includeOffices", "includeServices", "includeLeisure");
        Equal(ContentFingerprint.ForCatalog(previous, beforeSubway: true), ContentFingerprint.ForCatalog(_catalog, beforeLeisure: true),
            "Older single-storey lobby fingerprints do not include Leisure");
    }

    private static void CinemaFootprint()
    {
        const string cinema = "multiplex-cinema", single = "hotel-compact-single";
        const int x = 9, end = x + 16;
        var world = World(rank: 3);
        void Reject(int floor)
        {
            var preview = world.ValidateRoom(cinema, x, 0);
            Fails(preview);
            True(preview.Message.Contains($"floor {floor}", StringComparison.OrdinalIgnoreCase),
                $"Cinema preview missed floor {floor}: {preview.Message}");
            RejectedUnchanged(world, () => world.BuildRoom(cinema, x, 0), "Cinema requires all 48 bays");
        }

        Succeeds(world.BuildFloorSpan(1, x, end));
        Succeeds(world.BuildFloorSpan(2, x, end - 1));
        Reject(2); // Only the very last bay lacks support.
        Succeeds(world.BuildFloorSpan(2, end - 1, end));
        foreach (var (floor, bay) in new[] { (1, x), (2, end - 1) })
        {
            var obstruction = Succeeds(world.BuildRoom(single, bay, floor)).EntityId!.Value;
            Reject(floor);
            Succeeds(world.DemolishRoom(obstruction));
        }

        long id = Succeeds(world.BuildRoom(cinema, x, 0)).EntityId!.Value;
        var loaded = ConstructionWorld.FromSnapshot(_catalog, world.CaptureSnapshot());
        var room = loaded.Rooms.Single();
        True(room.Id == id && loaded.RoomWidth(room) == 16 && loaded.RoomHeight(room) == 3,
            "Cinema must reload as one three-level room");
        RejectedUnchanged(loaded, () => loaded.DemolishFloor(2), "Cinema roof level in use");
        for (int level = 0; level < 3; level++)
            for (int bay = x; bay < end; bay++)
                Fails(loaded.ValidateRoom(single, bay, level), $"Cinema left bay {bay} on floor {level} unoccupied");
        Succeeds(loaded.ValidateRoom(single, end, 0));
        Succeeds(loaded.DemolishRoom(id));
        Succeeds(loaded.ValidateRoom(cinema, x, 0));
    }

    private static void LeisureConstruction()
    {
        foreach (var v in LeisureCatalog.Venues)
        {
            var x = ConstructionWorld.Width - v.Width;
            var world = World(rank: v.Rank);
            for (int level = 1; level < v.Height; level++)
            {
                RejectedUnchanged(world, () => world.BuildRoom(v.Id, x, 0), $"{v.Id}: unsupported upper level");
                Succeeds(world.BuildFloorSpan(level, x, world.SiteWidth));
            }
            if (v.Rank > 1)
            {
                var locked = World(rank: v.Rank - 1);
                Fails(locked.ValidateRoom(v.Id, x, 0), $"{v.Id}: rank locked");
            }
            long cash = world.CashMinor;
            long id = Succeeds(world.BuildRoom(v.Id, x, 0)).EntityId!.Value;
            Equal(cash - v.CostMinor, world.CashMinor, "Whole venue cost");
            Equal(1, world.Rooms.Count, "One entrance");
            var restored = ConstructionWorld.FromSnapshot(_catalog, world.CaptureSnapshot());
            for (int row = 0; row < v.Height; row++)
                RejectedUnchanged(restored, () => restored.BuildRoom("karaoke-room", x, row), $"{v.Id}: overlap on {row}");
            Succeeds(restored.DemolishRoom(id));
            Equal(cash - v.CostMinor + v.CostMinor / 2, restored.CashMinor, "Whole venue salvage");
            RejectedUnchanged(restored, () => restored.DemolishRoom(id), "No duplicate salvage");
            for (int row = 0; row < v.Height; row++) Succeeds(restored.BuildRoom("karaoke-room", x, row));
        }
    }
}
