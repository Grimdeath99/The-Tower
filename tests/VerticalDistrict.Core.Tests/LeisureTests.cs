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
        True(_catalog.Get("multiplex-cinema") is { Width: 6, Height: 2, MinimumRank: 3,
            Leisure: { Capacity: 10, PriceMinor: 1600, VisitMinutes: 100, ResetMinutes: 20 } }, "Cinema specification");
        True(_catalog.Get("grand-concert-hall") is { MinimumRank: 7 }, "Rank 7 reward");
        True(_catalog.Get("home-gym-condo").Leisure == null && _catalog.Get("planet-gallery").Leisure == null,
            "Private or free activity became a ticketed venue");
        var previous = AlterCatalog(root => { root.Remove("includeLeisure"); root.Remove("includeServices"); root.Remove("includeOffices"); root.Remove("includeHotelTypes"); });
        Equal(ContentFingerprint.ForCatalog(previous, beforeSubway: true), ContentFingerprint.ForCatalog(_catalog, beforeLeisure: true),
            "Older single-storey lobby fingerprints do not include Leisure");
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
