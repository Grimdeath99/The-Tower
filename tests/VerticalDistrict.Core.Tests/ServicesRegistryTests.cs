using VerticalDistrict.Core.Persistence;

namespace VerticalDistrict.Core.Tests;

internal static partial class Program
{
    private static void ServicesRegistry()
    {
        Equal(24, _catalog.Definitions.Count(d => d.Service != null), "Registered service facilities");
        True(ServiceCatalog.Groups.SequenceEqual(["Healthcare", "Education", "Convenience", "Operations"]), "Service navigation order");
        foreach (var group in ServiceCatalog.Groups)
            Equal(6, ServiceCatalog.Rooms.Count(d => d.Group == group), $"Rooms in {group}");
        foreach (var d in ServiceCatalog.Rooms)
        {
            Equal(d.Id, ServiceCatalog.ResolvePackId(d.PackId), $"Alias for {d.Id}");
            Equal(d.Id, ServiceCatalog.ResolvePackId(d.PackId.Replace('_', '-')), $"Dashed alias for {d.Id}");
            var facility = _catalog.Get(d.Id);
            Equal(d, facility.Service, $"Shared policy for {d.Id}");
            True(facility.Width == d.Width && facility.Height == d.Height && facility.MinimumRank == d.Rank
                && facility.CostMinor == d.CostMinor && facility.Operations.DailyUpkeepMinor == d.UpkeepMinor,
                $"Inconsistent construction metadata for {d.Id}");
        }
        Equal("service-room", ServiceCatalog.ResolvePackId("janitor_station"), "One Janitor Station");
        Equal("security-room", ServiceCatalog.ResolvePackId("security_office"), "One Security Office");
        True(_catalog.Get("tower-service-center") is { Width: 6, Height: 3, MinimumRank: 7,
            Service: { Capacity: 8, Staff: 9, FeeMinor: 0 } }, "Tower Service Center specification");
        True(_catalog.Get("parcel-lockers").Service is { Staff: 0 }, "Unattended pickup");
        var previous = AlterCatalog(root => { root.Remove("includeServices"); root.Remove("includeOffices"); root.Remove("includeHotelTypes"); });
        Equal(160, previous.Definitions.Count, "Pre-Services registered rooms");
        Equal(ContentFingerprint.ForCatalog(previous, beforeSubway: true), ContentFingerprint.ForCatalog(_catalog, beforeServices: true),
            "Pre-Services fingerprint includes new rooms or aliases");
    }
}
