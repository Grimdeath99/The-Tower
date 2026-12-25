using System.Text.Json.Nodes;
using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Persistence.Tests;

internal static class CatalogueMigration
{
    // Both historical fixtures were saved partway through day one. Reconstruct
    // the expected empty career and retain only outstanding journey baselines.
    internal static void ExpectFirstDayPrestige(JsonNode expected)
    {
        var career = new PrestigeLedger { SkipThrough = 1 };
        foreach (var trip in expected["transport"]!["journeys"]!.AsArray())
            if ((string?)trip!["state"] is "Walking" or "Riding" or "Waiting")
                career.Active.Add((long)trip["personId"]!, new PrestigeTrip(0, 0));
        expected["prestige"] = JsonSerializer.SerializeToNode(new PrestigeSave(2, career, new(), new()), SimulationRules.JsonOptions);
    }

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
        foreach (var group in new[] { "businesses", "products" })
            if (projected[group] is JsonArray rows)
                foreach (var row in rows.OfType<JsonObject>().Where(row =>
                    ((string?)row["id"])?.StartsWith("local-", StringComparison.Ordinal) == true).ToArray())
                    rows.Remove(row);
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
        projected["promotions"] = JsonNode.Parse("""
            [
                {"rank":2,"population":4,"dailyProfitMinor":10000,"diversity":2,"satisfaction":45,"cleanliness":30,"hotelRooms":0,"successfulTrips":10},
                {"rank":3,"population":12,"dailyProfitMinor":100000,"diversity":3,"satisfaction":50,"cleanliness":45,"hotelRooms":0,"successfulTrips":30},
                {"rank":4,"population":24,"dailyProfitMinor":250000,"diversity":4,"satisfaction":55,"cleanliness":55,"hotelRooms":2,"successfulTrips":60},
                {"rank":5,"population":40,"dailyProfitMinor":500000,"diversity":5,"satisfaction":60,"cleanliness":65,"hotelRooms":4,"successfulTrips":100},
                {"rank":6,"population":64,"dailyProfitMinor":1000000,"diversity":6,"satisfaction":70,"cleanliness":75,"hotelRooms":6,"successfulTrips":180},
                {"rank":7,"population":90,"dailyProfitMinor":1800000,"diversity":8,"satisfaction":80,"cleanliness":85,"hotelRooms":10,"successfulTrips":300}
            ]
            """);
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
