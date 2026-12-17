using VerticalDistrict.Core.Persistence;

namespace VerticalDistrict.Core.Tests;

internal static partial class Program
{
    private static void OfficeRegistry()
    {
        var previous = AlterCatalog(root => root.Remove("includeHotelTypes"));
        Equal(206, previous.Definitions.Count, "Pre-pricing inventory");
        Equal(ContentFingerprint.ForCatalog(previous), ContentFingerprint.ForCatalog(_catalog,beforeHotelTypes:true), "Hotel upgrade fingerprint");
        var old = AlterCatalog(root => { root.Remove("includeOffices"); root.Remove("includeHotelTypes"); });
        Equal(182, old.Definitions.Count, "Pre-office inventory");
        Equal(ContentFingerprint.ForCatalog(old), ContentFingerprint.ForCatalog(_catalog, beforeOffices: true),
            "Legacy fixed-width lobby fingerprint");
        var tower = new ConstructionWorld(old, GenerousCash, 7);
        Succeeds(tower.BuildLobby(0, 0, 8, 3));
        Succeeds(tower.BuildRoom("office", 8, 0));
        var snapshot = tower.CaptureSnapshot();
        Equal(ContentFingerprint.ForLobbyCatalog(_catalog, beforeOffices: true), snapshot.ContentFingerprint,
            "Legacy variable lobby fingerprint");
        var migrated = ConstructionWorld.FromSnapshot(_catalog, snapshot);
        RejectedUnchanged(migrated, () => migrated.BuildRoom("office-open-plan", 0, 2),
            "An upper lobby void cannot be occupied by an office.");
        foreach (var office in OfficeCatalog.Rooms)
        {
            var world = World(rank: office.Rank);
            int x = world.SiteWidth - office.Width;
            for (int i = 1; i < office.Height; i++) Succeeds(world.BuildFloorSpan(i, x, world.SiteWidth));
            long cash = world.CashMinor;
            long id = Succeeds(world.BuildRoom(office.Id, x, 0)).EntityId!.Value;
            var copy = ConstructionWorld.FromSnapshot(_catalog, world.CaptureSnapshot());
            Equal(cash - office.CostMinor, copy.CashMinor, $"Whole cost for {office.Id}");
            for (int i = 0; i < office.Height; i++)
                Fails(copy.ValidateRoom("public-restroom", x, i), $"Reserved level {i} of {office.Id}");
            Succeeds(copy.DemolishRoom(id));
            Equal(cash - office.CostMinor + office.CostMinor / 2, copy.CashMinor, $"Whole salvage for {office.Id}");
            RejectedUnchanged(copy, () => copy.DemolishRoom(id), $"Duplicate salvage for {office.Id}");
            Succeeds(copy.ValidateRoom(office.Id, x, 0));
        }
    }
}
