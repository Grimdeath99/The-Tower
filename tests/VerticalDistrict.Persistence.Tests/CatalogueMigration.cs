using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Persistence;

namespace VerticalDistrict.Persistence.Tests;

internal static class CatalogueMigration
{
    internal static (string Catalog, string Rules) BeforeStationCapacity(string catalog, string rules)
    {
        var old = JsonNode.Parse(catalog)!;
        LegacyStore.RestoreDefinition(old.AsObject());
        old.AsObject().Remove("includeUtilities");
        var station = old["facilities"]!.AsArray().Single(r => (string?)r!["id"] == "subway")!;
        station["operations"]!["capacity"] = 20;
        var balances = JsonNode.Parse(rules)!.AsObject();
        PreviousStationRule(balances);
        return (old.ToJsonString(), balances.ToJsonString());
    }

    private static void PreviousStationRule(JsonObject rules)
    {
        LegacyStore.RestoreRule(rules);
        rules["businesses"]!.AsArray().Single(r => (string?)r!["id"] == "subway")!["capacity"] = 20;
    }

    // Reconstruct the frozen inventory independently of the runtime migration,
    // whose selection is based on the saved world fingerprint.
    internal static void BeforeLeisure(JsonObject projected)
    {
        PreviousStationRule(projected);
        var businesses = projected["businesses"]!.AsArray();
        foreach (var row in businesses.OfType<JsonObject>().Where(b =>
            (string?)b["model"] is "Leisure" or "Operations" or "PublicService"
            || (string?)b["model"] == "Utility" && (string?)b["id"] != "utility-room"
            || ((string?)b["id"])?.StartsWith("hotel-", StringComparison.Ordinal) == true && (string?)b["id"] != "hotel-room"
            || ((string?)b["id"])?.StartsWith("office-", StringComparison.Ordinal) == true).ToArray())
            businesses.Remove(row);
    }

    internal static void BeforeDecor(JsonObject projected)
    {
        BeforeLeisure(projected);
        var businesses = projected["businesses"]!.AsArray();
        foreach (var row in businesses.OfType<JsonObject>().Where(b => (string?)b["model"] == "Public"
            && (string?)b["id"] is not ("public-restroom" or "lobby" or "atrium")).ToArray())
            businesses.Remove(row);
    }

    internal static void BeforeShops(JsonObject projected)
    {
        BeforeDecor(projected);
        var businesses = projected["businesses"]!.AsArray();
        foreach (var row in businesses.OfType<JsonObject>()
            .Where(b => (string?)b["model"] == "Shop" && (string?)b["id"] != "shop"
                || (string?)b["model"] == "Food" && (string?)b["id"] != "cafe"
                || (string?)b["model"] == "Home" && (string?)b["id"] != "studio"
                || (string?)b["model"] == "Condo" && (string?)b["id"] != "condo").ToArray())
            businesses.Remove(row);
        if (projected["products"] is JsonArray products)
            foreach (var row in products.OfType<JsonObject>().Where(p => (string?)p["model"] == "Shop"
                && (string?)p["id"] is not ("shop-essentials" or "shop-gifts")
                || (string?)p["model"] == "Food" && (string?)p["id"] is not ("cafe-classic" or "cafe-lunch")).ToArray())
                products.Remove(row);
    }

    // The old inspector used a fixed rotation. Build the expected import independently
    // so comparing historical JSON still covers every lease field and related entity.
    internal static void ExpectCompanyDirectory(JsonObject expected)
    {
        string[] labels = ["Nexus Tech", "Meridian Studio", "Northline Engineering", "Aster & Co.",
            "Atlas Publishing", "Kite Systems", "Oro Finance", "Acorn Design", "Signal Works",
            "Portico Media", "Sumida Group", "Banyan Apps"];
        var records = new JsonArray();
        foreach (var t in expected["management"]!["businesses"]!["tenants"]!.AsArray().OfType<JsonObject>()
                     .Where(t => (string?)t["kind"] == "Office").OrderBy(t => (long)t["id"]!))
        {
            long id = (long)t["id"]!;
            string name = labels[(id-1) % labels.Length];
            long branch = (id-1) / labels.Length + 1;
            t["companyId"] = records.Count + 1;
            records.Add(new JsonObject { ["id"] = records.Count + 1, ["officeId"] = "office",
                ["name"] = branch == 1 ? name : $"{name} {branch}", ["leaseIds"] = new JsonArray(JsonValue.Create(id)) });
        }
        var site = (string)expected["locationId"]!;
        expected["companies"] = new JsonObject { ["version"] = 1, ["seed"] = 2407,
            ["site"] = site == "civic-center" ? "" : site, ["records"] = records };
    }

    internal static void ExpectLegacyShops(JsonObject expected)
    {
        foreach (var room in expected["world"]!["rooms"]!.AsArray().OfType<JsonObject>())
            if ((string?)room["definitionId"] == "shop") room["legacyShop"] = true;
    }

    // Frozen towers acquire the additive facility definition when saved again. Check both versions
    // explicitly so comparisons of the rest of the world still cover every field and ledger entry.
    internal static void ExpectExpandedCatalogue(JsonObject expected, ContentCatalog catalog)
    {
        ExpectCompanyDirectory(expected);
        ExpectLegacyShops(expected);
        var world = expected["world"]!.AsObject();
        if ((string?)world["contentFingerprint"] != ContentFingerprint.ForCatalog(catalog, beforePublicRestroom: true))
            throw new InvalidOperationException("Historical fixture no longer matches the original facility catalogue.");
        world["contentFingerprint"] = ContentFingerprint.ForCatalog(catalog);
        // The extra land is metadata only. In particular, do not edit the fixture's
        // paid floor entries or transport geometry in the expected snapshot.
        world["siteWidth"] = ConstructionWorld.Width;
    }
}
