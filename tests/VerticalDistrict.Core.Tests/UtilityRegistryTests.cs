using VerticalDistrict.Core.Persistence;

namespace VerticalDistrict.Core.Tests;

internal static partial class Program
{
    private static void UtilityRegistry()
    {
        var old = AlterCatalog(root =>
        {
            LegacyStore.RestoreDefinition(root);
            root.Remove("includeUtilities");
        });
        Equal(256, old.Definitions.Count, "Pre-Utilities inventory");
        Equal(286, _catalog.Definitions.Count(d => d.Local == null), "Original inventory");
        Equal(ContentFingerprint.ForCatalog(old), ContentFingerprint.ForCatalog(_catalog, beforeUtilities: true), "Fixed lobby migration");
        Equal(ContentFingerprint.ForLobbyCatalog(old), ContentFingerprint.ForLobbyCatalog(_catalog, beforeUtilities: true), "Variable lobby migration");
        Equal(ContentFingerprint.ForSkyCatalog(old), ContentFingerprint.ForSkyCatalog(_catalog, beforeUtilities: true), "Skybridge migration");
        True(UtilityCatalog.All.Where(d => d.Starter).Select(d => d.PackId).SequenceEqual(
            ["power", "water", "hvac", "telecom", "waste", "maintenance_department"]), "Starter IDs changed");
        Equal(24, UtilityCatalog.All.Count(d => !d.Starter), "Utilities additions");
        foreach (var d in UtilityCatalog.All)
        {
            Equal(d.Id, UtilityCatalog.ResolvePackId(d.PackId), $"Pack ID for {d.Id}");
            var facility = _catalog.Get(d.Id);
            Equal(d, facility.Utility, $"Attached profile for {d.Id}");
            Equal(1, _catalog.Definitions.Count(f => f.Id == d.Id), $"Duplicate facility for {d.Id}");
            True(facility is { Height: 1, Category: "Utilities", Operations: { Capacity: 0, Model: "Utility" } }
                && facility.Width == d.Width && facility.Operations.StaffRequired == d.Staff, $"Metadata for {d.Id}");
            if (d.Rank > 1) Fails(World(rank: d.Rank - 1).ValidateRoom(d.Id, 0, 0), d.Id + " locked");
            var world = World(d.CostMinor, d.Rank);
            int x = world.SiteWidth - d.Width;
            RejectedUnchanged(world, () => world.BuildRoom(d.Id, x + 1, 0), "Utility beyond site boundary");
            var id = Succeeds(world.BuildRoom(d.Id, x, 0)).EntityId!.Value;
            Equal(0L, world.CashMinor, "Charge once");
            Succeeds(world.DemolishRoom(id));
            Equal(d.CostMinor / 2, world.CashMinor, "Salvage once");
        }
        foreach (var id in new[] { "floor-network-cabinet", "waste-chute-inlet" })
            Equal(80, _catalog.Get(id).Width * UtilityCatalog.BayPixels, $"Native width of {id}");
        True(_catalog.Get("utility-room") is { CostMinor: 2_500_000, Utility: null, Operations.Capacity: 40 },
            "Legacy utility plant changed");
    }
}
