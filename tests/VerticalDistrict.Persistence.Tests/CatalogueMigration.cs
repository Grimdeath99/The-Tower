using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Persistence;

namespace VerticalDistrict.Persistence.Tests;

internal static class CatalogueMigration
{
    // Reconstruct the frozen inventory independently of the runtime migration,
    // whose selection is based on the saved world fingerprint.
    internal static void BeforeLeisure(JsonObject projected)
    {
        var businesses = projected["businesses"]!.AsArray();
        foreach (var row in businesses.OfType<JsonObject>().Where(b =>
            (string?)b["model"] is "Leisure" or "Operations" or "PublicService"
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

    // Frozen towers acquire the additive facility definition when saved again. Check both versions
    // explicitly so comparisons of the rest of the world still cover every field and ledger entry.
    internal static void ExpectExpandedCatalogue(JsonObject expected, ContentCatalog catalog)
    {
        var world = expected["world"]!.AsObject();
        if ((string?)world["contentFingerprint"] != ContentFingerprint.ForCatalog(catalog, beforePublicRestroom: true))
            throw new InvalidOperationException("Historical fixture no longer matches the original facility catalogue.");
        world["contentFingerprint"] = ContentFingerprint.ForCatalog(catalog);
        // The extra land is metadata only. In particular, do not edit the fixture's
        // paid floor entries or transport geometry in the expected snapshot.
        world["siteWidth"] = ConstructionWorld.Width;
    }
}
