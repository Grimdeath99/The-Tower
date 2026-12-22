using System.Text.Json.Nodes;

namespace VerticalDistrict;

// Keep synthetic historical catalogues independent of the runtime fingerprint projection.
internal static class LegacyStore
{
    internal static void BeforeElectronics(JsonObject catalog)
    {
        var electronics = catalog["facilities"]!.AsArray().Single(r => (string?)r!["id"] == "electronics")!;
        electronics["width"] = 8;
        electronics["operations"]!["capacity"] = 10;
        electronics["provenance"]!["visualStatus"] = "Original modular pixel art.";
    }

    internal static void RestoreDefinition(JsonObject catalog)
    {
        BeforeElectronics(catalog);
        var shop = catalog["facilities"]!.AsArray().Single(r => (string?)r!["id"] == "shop")!;
        shop["name"] = "Corner Shop";
        shop["width"] = 4;
        shop["description"] = "Original Corner Shop. Uses the Shop operating model; inspect for staffing, condition, access, and prices.";
        shop["operations"]!["capacity"] = 6;
        shop["provenance"]!["visualStatus"] = "Original temporary code-drawn art; production art pending";
    }

    internal static void RestoreRule(JsonObject rules)
    {
        rules["businesses"]!.AsArray().Single(r => (string?)r!["id"] == "electronics")!["capacity"] = 10;
        rules["businesses"]!.AsArray().Single(r => (string?)r!["id"] == "shop")!["capacity"] = 6;
    }
}
