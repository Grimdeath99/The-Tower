using System.Text.Json;
using System.Text.Json.Nodes;
using VerticalDistrict.Core.Persistence;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    // Historical hashes still cover every original product, cost and timing. Filter only
    // the businesses and their same-ID assortments introduced after the saved catalogue.
    // The projected rules are used exclusively for validation. Gameplay uses the full set.
    private static SimulationRules RulesForSavedCatalogue(ContentCatalog catalog, ConstructionSnapshot world, SimulationRules rules)
    {
        var revision = ContentFingerprint.RevisionOf(catalog, world);
        if (revision == CatalogueRevision.Current) return rules;
        var additions = catalog.Definitions.Where(d => !ContentFingerprint.Includes(revision, d))
            .SelectMany(d => (d.Dining?.Products ?? []).Append(d.Id)).ToHashSet(StringComparer.Ordinal);
        var prior = JsonSerializer.SerializeToNode(rules, SimulationRules.JsonOptions)!.AsObject();
        foreach (var group in new[] { "businesses", "products" })
        {
            var rows = prior[group]!.AsArray();
            for (int i = rows.Count - 1; i >= 0; i--)
                if (additions.Contains(rows[i]!["id"]!.GetValue<string>())) rows.RemoveAt(i);
        }
        if (revision <= CatalogueRevision.BeforeElectronicsStore && prior["businesses"]!.AsArray()
            .FirstOrDefault(b => b!["id"]!.GetValue<string>() == "electronics") is { } electronics)
            electronics["capacity"] = ContentFingerprint.PreviousElectronicsCapacity;
        if (revision <= CatalogueRevision.BeforeConvenienceStore && prior["businesses"]!.AsArray()
            .FirstOrDefault(b => b!["id"]!.GetValue<string>() == "shop") is { } shop)
            shop["capacity"] = ContentFingerprint.PreviousShopCapacity;
        if (revision <= CatalogueRevision.BeforeStationCapacity && prior["businesses"]!.AsArray()
            .FirstOrDefault(b => b!["id"]!.GetValue<string>() == "subway") is { } station)
            station["capacity"] = ContentFingerprint.PreviousStationCapacity;
        if (revision <= CatalogueRevision.BeforeCinemaSeating && prior["businesses"]!.AsArray()
            .FirstOrDefault(b => b!["id"]!.GetValue<string>() == "multiplex-cinema") is { } cinema)
            cinema["capacity"] = LeisureCatalog.LegacyCinemaCapacity;
        if (revision == CatalogueRevision.BeforeHotelExpansion)
        {
            var rows = prior["businesses"]!.AsArray();
            var original = rows.First(b => b!["id"]!.GetValue<string>() == "hotel-room")!;
            foreach (var b in rows.Where(row => HotelRoomTypes.IsStandard(row!["id"]!.GetValue<string>())).ToArray())
            {
                var old = original.DeepClone();
                old["id"] = b!["id"]!.GetValue<string>();
                old["priceMinor"] = 20_000;
                rows[rows.IndexOf(b)] = old;
            }
        }
        return prior.Deserialize<SimulationRules>(SimulationRules.JsonOptions)!;
    }
}
