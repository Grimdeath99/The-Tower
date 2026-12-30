using System.Text.Json;
using System.Text.Json.Nodes;
using VerticalDistrict.Core.Persistence;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    // Historical hashes still cover every original product, cost and timing. Filter only
    // the businesses and their same-ID assortments introduced after the saved catalogue.
    // The projected rules are used exclusively for validation. Gameplay uses the full set.
    private static SimulationRules RulesForSavedCatalogue(ContentCatalog catalog, CatalogueRevision revision, SimulationRules rules, bool beforePrestige)
    {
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
        if (revision == CatalogueRevision.BeforeWorldwide)
            foreach (var business in prior["businesses"]!.AsArray())
                if (LocalRoomCatalog.Find(business!["id"]!.GetValue<string>()) is { } design)
                    business["upkeepMinor"] = design.CostMinor / 200;
        if (revision <= CatalogueRevision.BeforeFashionStores)
            foreach (var business in prior["businesses"]!.AsArray())
                if (ContentFingerprint.PreviousFashionCapacity(business!["id"]!.GetValue<string>()) is int capacity)
                    business["capacity"] = capacity;
        if (revision <= CatalogueRevision.BeforeComputerStore && prior["businesses"]!.AsArray()
            .FirstOrDefault(b => b!["id"]!.GetValue<string>() == "computer-store") is { } computer)
            computer["capacity"] = ContentFingerprint.PreviousComputerStoreCapacity;
        if (revision <= CatalogueRevision.BeforeSportingGoods && prior["businesses"]!.AsArray()
            .FirstOrDefault(b => b!["id"]!.GetValue<string>() == "sporting-goods") is { } sportingGoods)
            sportingGoods["capacity"] = ContentFingerprint.PreviousSportingGoodsCapacity;
        if (revision <= CatalogueRevision.BeforeVideoGameStore && prior["businesses"]!.AsArray()
            .FirstOrDefault(b => b!["id"]!.GetValue<string>() == "video-games") is { } games)
            games["capacity"] = ContentFingerprint.PreviousVideoGamesCapacity;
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
        if (beforePrestige) prior["promotions"] = JsonSerializer.SerializeToNode(new PromotionRule[]
        {
            new(2, 4, 10000, 2, 45, 30, 0, 10),
            new(3, 12, 100000, 3, 50, 45, 0, 30),
            new(4, 24, 250000, 4, 55, 55, 2, 60),
            new(5, 40, 500000, 5, 60, 65, 4, 100),
            new(6, 64, 1000000, 6, 70, 75, 6, 180),
            new(7, 90, 1800000, 8, 80, 85, 10, 300)
        }, SimulationRules.JsonOptions);
        return prior.Deserialize<SimulationRules>(SimulationRules.JsonOptions)!;
    }
}
