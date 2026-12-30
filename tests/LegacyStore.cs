using System.Text.Json.Nodes;

namespace VerticalDistrict;

// Keep synthetic historical catalogues independent of the runtime fingerprint projection.
internal static class LegacyStore
{
    private static readonly (string Id, int Capacity)[] OriginalFashionStores =
        [("clothing-store", 8), ("shoe-store", 7), ("childrens-clothing", 8), ("bags-luggage", 6)];

    internal static void BeforeFashionStores(JsonObject catalog)
    {
        foreach (var (id, capacity) in OriginalFashionStores)
        {
            var store = catalog["facilities"]!.AsArray().Single(r => (string?)r!["id"] == id)!;
            store["width"] = 6;
            store["operations"]!["capacity"] = capacity;
            store["provenance"]!["visualStatus"] = "Original modular pixel art.";
        }
    }

    internal static void BeforeFashionStoresRule(JsonObject rules)
    {
        foreach (var (id, capacity) in OriginalFashionStores)
            rules["businesses"]!.AsArray().Single(r => (string?)r!["id"] == id)!["capacity"] = capacity;
    }

    internal static void BeforeComputerStore(JsonObject catalog)
    {
        BeforeFashionStores(catalog);
        var computer = catalog["facilities"]!.AsArray().Single(r => (string?)r!["id"] == "computer-store")!;
        computer["width"] = 8;
        computer["operations"]!["capacity"] = 8;
        computer["provenance"]!["visualStatus"] = "Original modular pixel art.";
    }

    internal static void BeforeComputerStoreRule(JsonObject rules)
    {
        BeforeFashionStoresRule(rules);
        rules["businesses"]!.AsArray().Single(r => (string?)r!["id"] == "computer-store")!["capacity"] = 8;
    }

    internal static void BeforeSportingGoods(JsonObject catalog)
    {
        BeforeComputerStore(catalog);
        var gear = catalog["facilities"]!.AsArray().Single(r => (string?)r!["id"] == "sporting-goods")!;
        gear["width"] = 8;
        gear["operations"]!["capacity"] = 9;
        gear["provenance"]!["visualStatus"] = "Original modular pixel art.";
    }

    internal static void BeforeSportingGoodsRule(JsonObject rules)
    {
        BeforeComputerStoreRule(rules);
        rules["businesses"]!.AsArray().Single(r => (string?)r!["id"] == "sporting-goods")!["capacity"] = 9;
    }

    internal static void BeforeVideoGames(JsonObject catalog)
    {
        BeforeSportingGoods(catalog);
        var games = catalog["facilities"]!.AsArray().Single(r => (string?)r!["id"] == "video-games")!;
        games["width"] = 6;
        games["operations"]!["capacity"] = 8;
        games["provenance"]!["visualStatus"] = "Original modular pixel art.";
    }

    internal static void BeforeVideoGamesRule(JsonObject rules)
    {
        BeforeSportingGoodsRule(rules);
        rules["businesses"]!.AsArray().Single(r => (string?)r!["id"] == "video-games")!["capacity"] = 8;
    }

    internal static void BeforeElectronics(JsonObject catalog)
    {
        BeforeVideoGames(catalog);
        catalog.Remove("includeLocalRooms");
        catalog["ranks"] = JsonNode.Parse("""
            [
                {"rank":1,"name":"Local Foundation","aboveGroundFloorCap":20,"provenance":"Original draft name; Phase 1 capacity from master prompt. Mixed promotion thresholds are provisional in simulation.rules.json."},
                {"rank":2,"name":"Growing Address","aboveGroundFloorCap":40,"provenance":"Original provisional tuning and draft name. Mixed promotion thresholds are provisional in simulation.rules.json."},
                {"rank":3,"name":"City Landmark","aboveGroundFloorCap":80,"provenance":"Original provisional tuning and draft name. Mixed promotion thresholds are provisional in simulation.rules.json."},
                {"rank":4,"name":"Metropolitan Anchor","aboveGroundFloorCap":150,"provenance":"Original provisional tuning and draft name. Mixed promotion thresholds are provisional in simulation.rules.json."},
                {"rank":5,"name":"Skyline Destination","aboveGroundFloorCap":250,"provenance":"Original draft name; full height unlock confirmed by master prompt. Mixed promotion thresholds are provisional in simulation.rules.json."},
                {"rank":6,"name":"Global Icon","aboveGroundFloorCap":250,"provenance":"Draft name from master prompt; worldwide recognition theme. Mixed promotion thresholds are provisional in simulation.rules.json."},
                {"rank":7,"name":"Seven-Star Destination","aboveGroundFloorCap":250,"provenance":"Draft name from master prompt; seven-star hotel experience theme. Mixed promotion thresholds are provisional in simulation.rules.json."}
            ]
            """);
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
        BeforeVideoGamesRule(rules);
        rules["businesses"]!.AsArray().Single(r => (string?)r!["id"] == "electronics")!["capacity"] = 10;
        rules["businesses"]!.AsArray().Single(r => (string?)r!["id"] == "shop")!["capacity"] = 6;
    }
}
