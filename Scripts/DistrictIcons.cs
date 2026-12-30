using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

/// <summary>Menu marks are independent from the cutaway and actor sprites.</summary>
internal static class DistrictIcons
{
    private static readonly Dictionary<string, Texture2D> Cache = new();
    private static readonly Dictionary<(string Group, int Size), Texture2D> UtilityIcons = new();
    private const string Ice = "b3dcf9", Mint = "87e0cb", Gold = "ffca78", Cream = "fff0ce",
        Coral = "ff8870", Leaf = "95db83", Ink = "19334e", Cocoa = "9a6048", Rose = "ff9ab9";

    public static Texture2D For(string id)
    {
        if (Cache.TryGetValue(id, out var cached)) return cached;
        if (UtilityCatalog.Find(id) is { } unit) return Utility(unit.Group, 32);
        var body = FacilityMark(id) ?? DiningMark(id);
        return Cache[id] = body != null ? Main.MenuTexture(body, 32, 32) : SharedMark(id);
    }

    internal static Texture2D Utility(string group, int size)
    {
        if (UtilityIcons.TryGetValue((group, size), out var cached)) return cached;
        return UtilityIcons[(group, size)] = group switch
        {
            "Power" => Main.HudIcon("bolt", size, Gold),
            "Water" => Main.MenuTexture(Fill(Ice, "M16 2 C13 7 5 15 5 19 A11 11 0 0 0 27 19 C27 15 19 7 16 2Z") +
                Line(Ink, "M10 20Q11 24 15 25"), size, 32),
            "Climate" => Main.MenuTexture(Line(Ice, "M4 10H16 A4 4 0 1 0 12 6 M3 16H25 A4 4 0 1 0 21 12 M6 22H19 A4 4 0 1 1 15 26", 3), size, 32),
            "Telecom" => Main.MenuTexture(Line(Mint, "M3 12 Q16 0 29 12 M7 17 Q16 8 25 17 M11 22 Q16 17 21 22", 3) +
                Dot(Mint, 16, 26, 2), size, 32),
            "Waste" => Main.HudIcon("trash", size, Mint),
            "Maintenance" => Main.HudIcon("wrench", size, Ice),
            _ => Main.HudIcon("layers", size)
        };
    }

    private static Texture2D SharedMark(string id)
    {
        var (symbol, tint) = id switch
        {
            "district" => ("district", Ice),
            "office" => ("office", Ice),
            "home" or "studio" or "condo" => ("home", Mint),
            "cafe" => ("cup", Gold),
            "shop" => ("storefront", Mint),
            "service-room" => ("service", Ice),
            "subway" => ("subway", Mint),
            "cinema" => ("film", Rose),
            "event-hall" => ("star", Gold),
            _ when HotelCatalog.Find(id) is { IsService: true } => ("service", Mint),
            "hotel-room" => ("bed", Ice),
            _ when HotelCatalog.Find(id) is { } hotel => ("bed", hotel.IsSuite ? Gold : Ice),
            _ when DecorCatalog.IsRoom(id) => ("plant", Mint),
            _ => ("cube", Ice)
        };
        return Main.HudIcon(symbol, 32, tint);
    }

    // Each path uses a 32-unit square, with rounded ends on the fine details.
    private static string Fill(string color, string d) => $"<path fill='#{color}' d='{d}'/>";
    private static string Line(string color, string d, int width = 2) =>
        $"<path fill='none' stroke='#{color}' stroke-width='{width}' stroke-linecap='round' stroke-linejoin='round' d='{d}'/>";
    private static string Dot(string color, int x, int y, int r) =>
        $"<circle fill='#{color}' cx='{x}' cy='{y}' r='{r}'/>";
    private static string Box(string color, int x, int y, int width, int height, int radius = 2) =>
        $"<rect fill='#{color}' x='{x}' y='{y}' width='{width}' height='{height}' rx='{radius}'/>";

    private static string? FacilityMark(string id) => id switch
    {
        "lobby" or "atrium" =>
            Fill(Gold, "M3 9 15 3 Q16 2.5 17 3 L29 9 Q31 11 28 11 H4 Q1 11 3 9Z") +
            Line(Ice, "M7 15V24 M16 15V24 M25 15V24 M4 28H28", 3),
        "utility-room" => Fill(Gold, "M18 2 5 18 Q4 20 7 20 H14 L12 30 27 13 Q28 11 25 11 H18 L21 3 Q21 1 18 2Z"),
        "security-room" => Fill(Ice, "M16 2 Q21 5 28 6 C28 20 25 25 16 30 C7 25 4 20 4 6 Q11 5 16 2Z") +
            Line(Ink, "M10 15 14 19 22 11", 3),
        "parking" => Box(Ice, 4, 3, 24, 26, 5) + Line(Ink, "M12 23V9H18 A5 5 0 0 1 18 19 H12", 3),
        "dock" => Box(Ice, 9, 7, 14, 11) + Box(Ice, 14, 3, 4, 6, 1) + Box(Ink, 12, 10, 8, 3, 1) +
            Fill(Mint, "M2 19 16 14 30 19 26 24 H6Z") + Line(Ice, "M3 28 Q6 25 9 28 T16 28 T23 28 T29 28"),
        "billboard" => Box(Ice, 2, 5, 28, 17, 3) + Line(Ink, "M7 17 12 12 16 16 21 10 25 14") +
            Line(Gold, "M11 24V28 M21 24V28", 3),
        "public-restroom" => Dot(Mint, 9, 7, 3) + Dot(Ice, 23, 7, 3) +
            Line(Mint, "M9 13V27 M5 20V15Q5 13 9 13T13 15V20", 3) +
            Fill(Ice, "M21 12H25L29 23H17Z") + Line(Ice, "M23 22V27", 3),
        _ => null
    };

    private static string Bowl(string color) => Fill(color, "M3 15H29 Q28 26 16 26 Q4 26 3 15Z") +
        Line(color, "M11 28H21") + Line(Cream, "M4 15H28");

    private static string Cup(string color) => Line(color, "M22 13H25 A4 4 0 0 1 25 21H21", 3) +
        Fill(color, "M4 11H23V17 Q23 25 14 25 Q4 25 4 17Z") + Line(color, "M4 28H25");

    private static string Steam => Line(Cream, "M10 8 Q8 6 10 4 M16 8 Q14 6 16 3");
    private static string Cover(string color) => Dot(color, 16, 8, 2) +
        Fill(color, "M3 22 A13 12 0 0 1 29 22Z") + Line(Cream, "M3 25H29", 3) +
        Line(Ink, "M8 18 Q9 15 13 14");

    private static string? DiningMark(string id) => id switch
    {
        "rice-bowl-counter" => Fill(Cream, "M5 15 Q6 7 11 8 Q15 2 21 8 Q27 8 27 15Z") +
            Dot(Leaf, 12, 11, 2) + Dot(Coral, 18, 9, 2) + Bowl(Coral),
        "sandwich-deli" => Line(Gold, "M5 25H27 M5 13H27", 5) +
            Line(Leaf, "M4 17 Q7 15 10 17 T16 17 T22 17 T28 17", 3) + Line(Coral, "M6 21H26", 3) +
            Fill(Cream, "M3 13 24 4 Q27 3 28 13Z"),
        "noodle-bar" => Line(Gold, "M10 15V9Q10 7 12 7T14 9V15 M18 14V8 M22 14V8") +
            Line(Cream, "M11 7 28 3 M11 7 29 7") + Bowl(Ice),
        "burger-grill" => Fill(Gold, "M3 13 Q4 5 16 5 Q28 5 29 13Z") +
            Dot(Cream, 11, 10, 1) + Dot(Cream, 16, 8, 1) + Dot(Cream, 21, 10, 1) +
            Line(Leaf, "M4 16 Q7 14 10 16 T16 16 T22 16 T28 16", 3) +
            Box(Cocoa, 3, 18, 26, 5) + Box(Gold, 4, 23, 24, 4),
        "dumpling-kitchen" => Fill(Cream, "M3 20Q5 7 16 7Q27 7 29 20 Q16 28 3 20Z") +
            Line(Gold, "M7 12L11 16 M12 9L14 14 M20 9L18 14 M25 12L21 16") + Line(Coral, "M8 26H24"),
        "taco-counter" => Fill(Leaf, "M2 19Q1 12 8 12Q8 5 14 8 Q19 2 22 9Q30 8 29 18Z") +
            Dot(Coral, 10, 12, 3) + Dot(Coral, 21, 11, 3) +
            Fill(Gold, "M3 24Q4 12 16 12Q28 12 30 24Z") + Dot(Cocoa, 11, 19, 1) + Dot(Cocoa, 16, 17, 1),
        "family-diner" => Dot(Ice, 16, 16, 13) + Dot(Ink, 16, 16, 10) +
            Fill(Cream, "M9 17Q7 11 14 11Q18 6 22 12Q26 16 22 19Q21 23 14 22Q9 23 9 17") + Dot(Gold, 16, 16, 4),
        "pizza-kitchen" => Fill(Gold, "M4 9Q16 3 28 9L17 29Q16 30 15 29Z") +
            Line(Cocoa, "M4 9Q16 2 28 9", 5) + Dot(Coral, 11, 13, 3) + Dot(Coral, 21, 12, 3) + Dot(Coral, 16, 21, 3),
        "curry-house" => Dot(Cream, 16, 16, 13) + Dot(Gold, 16, 16, 10) +
            Fill(Cream, "M16 5 Q19 11 14 17 Q10 22 16 27 A11 11 0 0 1 16 5Z") +
            Dot(Cocoa, 20, 12, 2) + Dot(Coral, 18, 20, 2) + Dot(Leaf, 23, 17, 2),
        "pasta-trattoria" => Line(Gold, "M5 15Q16 2 27 15 M9 15Q16 7 23 15 M13 16Q16 13 19 16", 3) +
            Dot(Coral, 15, 8, 3) + Line(Leaf, "M17 7L21 4", 3) + Bowl(Cream),
        "tower-canteen" => Box(Mint, 2, 6, 28, 21, 4) + Box(Ink, 5, 9, 12, 15) +
            Dot(Cream, 11, 16, 5) + Dot(Gold, 11, 16, 2) + Box(Coral, 19, 9, 8, 6) + Box(Leaf, 19, 17, 8, 7),
        "conveyor-sushi" => Box(Cream, 5, 14, 22, 10, 5) +
            Fill(Coral, "M2 17Q2 8 16 8 T30 17Z") + Box(Ink, 13, 8, 6, 16, 1) + Line(Ice, "M4 27H28"),
        "korean-barbecue" => Dot(Ice, 16, 16, 13) + Dot(Cocoa, 16, 16, 11) +
            Line(Ink, "M7 18 18 7 M10 23 23 10 M15 25 25 15") +
            Line(Coral, "M7 14 16 23 M16 9 23 16", 5) + Line(Cream, "M7 14 16 23 M16 9 23 16"),
        "hot-pot-restaurant" => Steam + Box(Coral, 5, 11, 22, 15, 5) + Box(Gold, 6, 11, 20, 5) +
            Line(Cream, "M2 16H5 M27 16H30 M12 28H20", 3) + Dot(Leaf, 12, 13, 2) + Dot(Cocoa, 21, 14, 2),
        "levantine-mezze-house" => Dot(Cream, 16, 16, 13) + Dot(Cocoa, 11, 12, 5) +
            Dot(Leaf, 20, 19, 5) + Dot(Coral, 22, 10, 3) + Dot(Gold, 11, 21, 3) + Dot(Cream, 11, 12, 2),
        "garden-bistro" => Fill(Leaf, "M16 18 Q2 18 3 6 Q14 5 16 18 Q15 3 28 3 Q31 17 16 18Z") +
            Line(Ink, "M21 13 25 8 M8 10 12 14") + Dot(Coral, 17, 14, 4) + Bowl(Mint),
        "seafood-grill" => Fill(Ice, "M2 16Q11 2 23 13L30 8V24L23 19Q11 30 2 16Z") +
            Dot(Ink, 9, 15, 2) + Line(Ink, "M14 11Q18 16 14 21"),
        "steakhouse" => Fill(Coral, "M3 17Q4 7 14 5Q25 3 28 14Q32 26 21 27Q17 28 15 24Q1 26 3 17Z") +
            Line(Cocoa, "M8 16 16 9 M12 20 21 12 M18 21 24 16", 3) + Dot(Cream, 22, 22, 3),
        "skyline-brasserie" => Cover(Ice) + Line(Gold, "M24 5V11 M21 8H27"),
        "chefs-tasting-room" => Fill(Cream, "M8 21Q-2 17 4 9Q6 7 10 8Q16 -1 22 8Q30 6 30 14Q30 19 24 21V27H8Z") +
            Line(Gold, "M9 23H23 M13 19V15 M19 19V15"),

        "espresso-kiosk" => Steam + Cup(Gold) + Box(Cocoa, 6, 12, 15, 3),
        "juice-and-smoothie-bar" => Line(Cream, "M17 15 21 4H26", 3) +
            Fill(Gold, "M7 10H25L22 28H10Z") + Dot(Leaf, 8, 10, 6) + Dot(Cream, 8, 10, 4) +
            Line(Leaf, "M5 10H11 M8 7V13") + Line(Cream, "M14 15 15 23"),
        "bubble-tea-shop" => Line(Rose, "M16 12 21 3", 4) + Fill(Rose, "M6 11H26L23 29H9Z") +
            Box(Cream, 4, 9, 24, 4) + Dot(Ink, 13, 21, 2) + Dot(Ink, 19, 19, 2) + Dot(Ink, 18, 25, 2),
        "matcha-stand" => Fill(Leaf, "M3 14Q16 5 29 14L27 17H5Z") +
            Line(Gold, "M15 14L22 4 M20 14L22 4 M25 14L22 4L24 2") + Bowl(Leaf),
        "breakfast-cafe" => Box(Cocoa, 6, 8, 20, 20, 3) + Box(Gold, 3, 4, 26, 11, 5) +
            Box(Gold, 6, 10, 20, 15, 3) + Dot(Cream, 16, 16, 7) + Dot(Coral, 16, 16, 3),
        "neighbourhood-coffee-shop" => Steam + Cup(Mint) +
            Fill(Ink, "M14 21Q6 16 10 14Q12 13 14 15Q16 13 18 14Q22 16 14 21Z"),
        "pour-over-coffee-house" => Fill(Ice, "M6 4H26L19 15H13Z") + Box(Cocoa, 11, 9, 10, 3) +
            Fill(Cream, "M12 17H20L26 26Q27 29 24 29H8Q5 29 6 26Z") + Box(Cocoa, 10, 23, 12, 4),
        "afternoon-tea-lounge" => Line(Rose, "M23 13C33 10 31 22 24 21 M8 18 3 12", 4) +
            Box(Rose, 6, 10, 20, 17, 8) + Line(Cream, "M10 10H22 M15 6H17", 3) + Dot(Cream, 16, 18, 3),
        "crepe-cafe" => Fill(Gold, "M3 10Q16 1 29 10L16 30Z") + Line(Cocoa, "M9 15 23 11 M12 20 22 17") +
            Dot(Rose, 12, 8, 4) + Dot(Cream, 19, 7, 5) + Dot(Coral, 23, 10, 3),
        "gelato-parlour" => Fill(Gold, "M7 14H25L17 29Q16 31 15 29Z") +
            Dot(Mint, 11, 13, 6) + Dot(Rose, 21, 13, 6) + Dot(Cream, 16, 8, 6),
        "patisserie-cafe" => Box(Rose, 4, 12, 24, 15, 2) + Box(Cream, 4, 18, 24, 4, 1) +
            Box(Cream, 4, 10, 24, 5) + Dot(Coral, 16, 8, 4) + Line(Leaf, "M17 5 20 2"),
        "parfait-and-dessert-lounge" => Fill(Rose, "M5 12H27Q24 23 16 23Q8 23 5 12Z") +
            Line(Ice, "M16 23V28 M10 29H22", 3) + Dot(Rose, 10, 11, 4) + Dot(Cream, 17, 9, 6) +
            Dot(Gold, 23, 11, 4) + Dot(Coral, 20, 5, 3),
        _ => null
    };
}
