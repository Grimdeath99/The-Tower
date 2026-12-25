using Godot;

namespace VerticalDistrict.Game;

public partial class Main
{
    // Each merchandise mark is drawn once. The guide, catalogue and inspector
    // share the same texture even when the corresponding business is closed.
    private readonly Dictionary<string, Texture2D> _shopIcons = new();

    private Texture2D ShopIcon(string id)
    {
        if (_shopIcons.TryGetValue(id, out var cached)) return cached;
        const string white = "e1f4ff", gold = "f7c275", sky = "71cfff", green = "82e0aa", pink = "ff90aa",
            shadow = "263956", red = "db596c", blue = "4681c9", lilac = "c0a3ff";

        // A 32-unit drawing grid keeps even the smallest shop badges readable.
        static string Shape(string fill, string path) => $"<path fill='#{fill}' d='{path}'/>";
        static string Line(string ink, string path, int width = 2) =>
            $"<path fill='none' stroke='#{ink}' stroke-width='{width}' stroke-linecap='round' stroke-linejoin='round' d='{path}'/>";
        static string Rect(string fill, int x, int y, int w, int h, int r) =>
            $"<rect fill='#{fill}' x='{x}' y='{y}' width='{w}' height='{h}' rx='{r}'/>";
        static string Dot(string fill, int x, int y, int r) => $"<circle fill='#{fill}' cx='{x}' cy='{y}' r='{r}'/>";

        static string Bottle(string ink, int x, int cap) =>
            Rect(white, x + 2, cap, 6, 6, 1) + Rect(ink, x, cap + 4, 10, 24 - cap, 4) +
            Rect(white, x + 1, cap + 9, 8, 4, 1);
        static string Shirt(string ink) =>
            Shape(ink, "M11 5 Q16 12 21 5 L27 8 Q28 8.5 28.5 10 L30 14 Q30.5 15 29 16 L24 18 V25 Q24 27 22 27 H10 Q8 27 8 25 V18 L3 16 Q1.5 15 2 14 L3.5 10 Q4 8.5 5 8Z");
        static string Towel(string ink, int y) =>
            Rect(blue, 4, y, 24, 7, 3) + Rect(ink, 4, y, 24, 5, 2) + Rect(white, 9, y, 4, 5, 1);

        var art = id switch
        {
            "shop" =>
                Rect(white, 5, 10, 22, 18, 2) + Rect(shadow, 7, 13, 18, 13, 1) +
                Rect(sky, 9, 16, 7, 7, 1) + Rect(blue, 18, 16, 5, 12, 1) +
                Shape(white, "M6 5 H26 L29 12 Q29 18 24 14 Q21 18 18.5 14 Q16 18 13.5 14 Q11 18 8 14 Q3 18 3 12Z") +
                Shape(red, "M6 5 H10 L8 13 C8 17 3 17 3 12 Z M14 5 H18 L19 12 C19 17 13 17 13 12 Z M22 5 H26 L29 12 C29 17 24 17 24 13Z"),
            "supermarket" =>
                Rect(green, 10, 7, 7, 11, 3) + Rect(gold, 18, 4, 5, 14, 2) + Dot(pink, 24, 13, 4) +
                Line(white, "M2 5 H6 L10 22 H25", 3) +
                Shape(sky, "M9 11 H29 L26 19 H10Z") + Line(blue, "M15 14 V16 M20 14 V16 M25 14 L24 16") +
                Dot(white, 12, 27, 2) + Dot(white, 24, 27, 2),
            "household-essentials" =>
                Bottle(green, 3, 4) + Rect(white, 15, 10, 14, 18, 2) +
                Rect(sky, 17, 12, 10, 3, 1) + Dot(blue, 22, 21, 4) + Dot(white, 22, 21, 2),
            "discount-variety" =>
                Rect(pink, 5, 5, 24, 23, 6) + Rect(red, 3, 3, 24, 23, 6) +
                Dot(white, 10, 10, 3) + Dot(white, 20, 19, 3) + Line(gold, "M10 20 L20 9", 3),
            "bakery-shop" =>
                Shape("c97446", "M3 16 H29 L27 23 Q26 26 23 26 H9 Q6 26 5 23Z") +
                Rect(gold, 2, 8, 28, 14, 7) + Line(white, "M10 9 L7 14 M17 9 L14 14 M24 9 L21 14", 3),
            "clothing-store" =>
                Shirt(sky) + Rect(blue, 8, 23, 16, 4, 2) + Shape(white, "M16 12 H22 V16 L19 18 L16 16Z"),
            "childrens-clothing" =>
                Shape(gold, "M12 7 Q16 13 20 7 Q23 7 28 13 L23 17 L21 15 V21 L24 25 Q19 30 16 26 Q13 30 8 25 L11 21 V15 L9 17 L4 13 Q9 7 12 7Z") +
                Rect(pink, 11, 17, 10, 4, 1) + Line(white, "M14 25 H18"),
            "designer-fashion" =>
                Shirt(lilac) + Shape(shadow, "M11 5 L16 9 L21 5 L17 16 V27 H15 V16Z") +
                Line(white, "M11 7 L14 13 M21 7 L18 13") + Rect(gold, 8, 17, 16, 3, 1) + Dot(white, 16, 18, 2),
            "shoe-store" =>
                Shape(red, "M3 9 Q3 6 6 8 Q10 12 13 8 Q15 6 17 9 L22 16 Q30 16 30 22 H3Z") +
                Shape(pink, "M3 9 Q9 13 9 21 H3Z M21 17 Q30 15 30 22 H19Z") +
                Line(white, "M13 14 L17 11 M17 17 L20 14") + Rect(white, 2, 21, 28, 5, 2),
            "bags-luggage" =>
                Line(white, "M11 10 V4 Q11 3 13 3 H19 Q21 3 21 4 V10", 3) +
                Dot(sky, 10, 28, 2) + Dot(sky, 22, 28, 2) + Rect(gold, 5, 8, 22, 19, 4) +
                Line(white, "M10 12 V23") + Rect(red, 18, 8, 4, 19, 1) + Rect(white, 17, 14, 6, 4, 1),
            "cosmetics" =>
                Rect(pink, 9, 16, 4, 13, 2) + Dot(pink, 11, 13, 9) + Dot(white, 11, 13, 6) +
                Line(sky, "M9 15 L13 11") + Shape(red, "M22 18 V9 Q22 7 27 5 Q28 5 28 7 V18Z") +
                Rect(lilac, 20, 15, 10, 14, 2) + Rect(gold, 20, 15, 10, 4, 1),
            "bath-body" =>
                Bottle(lilac, 3, 6) + Bottle(pink, 15, 10) + Dot(sky, 24, 6, 4) +
                Dot(white, 23, 5, 1) + Dot(sky, 16, 4, 2),
            "home-textiles" => Towel(pink, 6) + Towel(sky, 13) + Towel(lilac, 20),
            "kitchenware" =>
                Rect(gold, 12, 4, 8, 5, 2) + Shape(white, "M4 12 Q6 7 16 7 Q26 7 28 12Z") +
                Rect(gold, 1, 15, 30, 4, 2) + Rect(blue, 5, 14, 22, 13, 5) +
                Shape(sky, "M5 13 H27 V19 Q27 24 22 24 H10 Q5 24 5 19Z") + Line(white, "M10 16 V20", 3),
            "furniture-showroom" =>
                Rect(gold, 5, 22, 4, 6, 1) + Rect(gold, 23, 22, 4, 6, 1) +
                Rect(green, 5, 6, 10, 14, 4) + Rect(green, 17, 6, 10, 14, 4) +
                Rect(white, 7, 16, 18, 5, 2) + Rect(blue, 3, 19, 26, 6, 3) +
                Rect(sky, 1, 13, 7, 11, 3) + Rect(sky, 24, 13, 7, 11, 3),
            "plant-shop" =>
                Line(green, "M16 20 V8") +
                Shape(green, "M16 13 Q9 7 16 1 Q23 7 16 13Z M16 17 Q5 18 4 9 Q14 8 16 17Z") +
                Shape("51b788", "M16 17 Q17 7 28 7 Q28 17 16 17Z") +
                Shape("ce744d", "M8 19 H24 L22 27 Q22 29 20 29 H12 Q10 29 10 27Z") + Rect(gold, 6, 17, 20, 5, 2),
            "florist" =>
                Shape(green, "M16 21 Q4 21 2 13 Q10 11 16 21 Q22 11 30 13 Q28 21 16 21Z") +
                Dot(red, 16, 7, 5) + Dot(pink, 9, 12, 5) + Dot(gold, 23, 12, 5) +
                Dot(white, 9, 12, 2) + Dot(white, 23, 12, 2) + Dot(gold, 16, 7, 2) +
                Shape(white, "M5 16 L16 19 L27 16 L19 29 H13Z") + Rect(pink, 10, 22, 12, 4, 2),
            "bookshop" =>
                Shape(blue, "M2 7 H30 V26 Q22 24 16 28 Q10 24 2 26Z") +
                Shape(white, "M2 5 Q10 3 15 7 V24 Q9 21 2 23Z M17 7 Q22 3 30 5 V23 Q22 21 17 24Z") +
                Line(sky, "M5 10 L11 11 M5 14 L11 15 M5 18 L11 19") + Shape(red, "M21 5 H26 V16 L23.5 14 L21 16Z"),
            "stationery" =>
                Rect(sky, 4, 4, 17, 25, 3) + Rect(white, 6, 6, 13, 21, 2) +
                Line(blue, "M9 11 H16 M9 15 H16 M9 19 H13") +
                Shape(white, "M23 22 H29 L26 29Z") + Rect(gold, 23, 4, 6, 19, 1) + Rect(pink, 23, 3, 6, 5, 2),
            "art-craft" =>
                Shape(gold, "M16 3 C34 3 33 21 24 20 C18 19 23 29 15 29 C0 29 -3 3 16 3Z") +
                Dot(red, 8, 15, 3) + Dot(blue, 14, 9, 3) + Dot(green, 22, 11, 3) + Dot(white, 14, 22, 3),
            "toy-shop" =>
                Dot(gold, 7, 8, 5) + Dot(gold, 25, 8, 5) + Dot(pink, 7, 8, 3) + Dot(pink, 25, 8, 3) +
                Dot(gold, 16, 15, 11) + Dot(shadow, 11, 13, 2) + Dot(shadow, 21, 13, 2) +
                Rect(white, 10, 16, 12, 7, 4) + Rect(shadow, 13, 16, 6, 3, 2) +
                Shape(pink, "M10 23 L16 25 L22 23 V30 L16 28 L10 30Z"),
            "electronics" =>
                Rect(white, 14, 20, 4, 8, 1) + Rect(white, 8, 26, 16, 3, 1) +
                Rect(sky, 1, 5, 30, 19, 3) + Rect(shadow, 4, 8, 24, 13, 1) +
                Shape(blue, "M23 8 H28 V21 H16Z") + Line(white, "M7 12 H14 M7 16 H10"),
            "mobile-accessories" =>
                Rect(white, 7, 1, 18, 30, 4) + Rect(blue, 9, 4, 14, 21, 2) +
                Shape(sky, "M11 4 H21 Q23 4 23 6 L9 19 V6 Q9 4 11 4Z") +
                Rect(shadow, 13, 4, 6, 2, 1) + Rect(sky, 13, 27, 6, 2, 1),
            "video-games" =>
                Shape(lilac, "M4 12 Q6 5 13 8 H19 Q26 5 28 12 L31 23 C31 29 25 28 21 22 H11 C7 28 1 29 1 23Z") +
                Line(shadow, "M7 15 H13 M10 12 V18", 3) + Dot(red, 20, 17, 2) + Dot(green, 24, 13, 2),
            "sporting-goods" =>
                Dot(gold, 16, 16, 14) + Line(shadow, "M2 16 H30 M16 2 V30 M7 5 Q17 16 7 27 M25 5 Q15 16 25 27"),
            "computer-store" =>
                Rect(sky, 4, 5, 24, 20, 3) + Rect(shadow, 6, 7, 20, 15, 1) +
                Line(green, "M10 11 L14 14 L10 17") + Line(white, "M17 17 H22") +
                Shape(white, "M1 23 H31 Q31 28 27 28 H5 Q1 28 1 23Z"),
            "souvenir-shop" =>
                Rect(white, 1, 5, 30, 22, 3) + Rect(sky, 3, 7, 26, 18, 1) + Dot(gold, 23, 12, 3) +
                Shape(shadow, "M5 22 V15 H10 V22 H12 V10 H16 V22 H18 V17 H22 V22Z") + Rect(blue, 3, 21, 26, 4, 1),
            "pet-supplies" =>
                Dot(white, 5, 14, 3) + Dot(white, 12, 7, 4) + Dot(white, 21, 7, 4) + Dot(white, 28, 14, 3) +
                Shape(gold, "M16 13 C24 13 32 32 20 28 Q16 26 12 28 C0 32 8 13 16 13Z"),
            "music-records" =>
                Dot(lilac, 16, 16, 14) + Dot(shadow, 16, 16, 11) + Dot(pink, 16, 16, 5) + Dot(white, 16, 16, 2) +
                Line(blue, "M8 17 Q7 12 12 9 M24 15 Q25 20 20 23"),
            "jewelry-store" =>
                Shape(blue, "M2 12 L8 5 H24 L30 12 L16 28Z") + Shape(sky, "M2 12 L8 5 H24 L30 12Z M10 12 H22 L16 28Z") +
                Shape(white, "M10 12 L16 5 L22 12Z") + Line(white, "M3 12 H29 M9 5 H23"),
            "watch-boutique" =>
                Rect(gold, 11, 1, 10, 30, 3) + Dot(gold, 16, 16, 11) + Dot(shadow, 16, 16, 8) +
                Line(white, "M16 11 V16 L21 18", 3),
            "gourmet-gifts" =>
                Line(gold, "M16 10 C3 12 6 -3 16 10 C26 -3 29 12 16 10Z", 3) +
                Rect(red, 5, 12, 22, 17, 2) + Rect(pink, 3, 10, 26, 6, 2) + Rect(gold, 14, 10, 4, 19, 1),
            _ => null
        };
        if (art == null) return DistrictIcons.For("shop");
        return _shopIcons[id] = MenuTexture(art, 32, 32);
    }
}
