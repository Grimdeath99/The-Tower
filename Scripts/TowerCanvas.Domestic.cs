namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // Keep bedding, side lamps and seats in the same native pixels as the actor
    // anchors and the housekeeping overlays. Style changes the fabrics and decor.
    private readonly record struct Fabric(string Shadow, string Face, string Edge, string Trim);

    internal static void PaintDomestic(PixelArt p, string id, bool vacant, int style)
    {
        int w = p.Width, b = p.Height - 3;
        bool hotel = id == "hotel-room", condo = id == "condo";
        bool bare = vacant && !hotel;
        var cloth = style switch
        {
            1 => new Fabric("25325a", "3b61a0", "7ca8db", "f7bb57"),
            2 => new Fabric("163f47", "177774", "62b899", "f7ad65"),
            _ => new Fabric("682139", "bd4349", "fa8062", "ffd37a")
        };
        string wall = bare ? "b8bbc0" : hotel ? "ab675a" : condo ? "edc588" : "c2c397";
        p.R(0, 0, w, p.Height, wall);
        p.R(0, 0, w, 5, bare ? "6c6d78" : "5b383a");
        p.R(1, 3, w - 2, 1, bare ? "edf1e8" : "f2bf75");
        p.R(0, 5, w, 1, bare ? "84878d" : "996248");
        if (hotel)
        {
            for (int x = 2; x < w; x += 8)
                for (int y = 8; y < b - 14; y += 8)
                {
                    p.R(x, y, 1, 3, "d79266"); p.R(x - 1, y + 1, 3, 1, "d79266");
                    p.R(x + 4, y + 5, 1, 1, "803e48");
                }
        }
        int dado = b - 19;
        p.R(0, dado, w, 15, bare ? "9a9fa6" : "9a5c43");
        for (int x = 2; x < w; x += 12)
        {
            p.R(x, dado + 3, 10, 11, bare ? "7b818c" : "6c3e35");
            p.R(x + 1, dado + 4, 9, 10, bare ? "b8b8b4" : "ae724c");
        }
        p.R(0, dado, w, 1, bare ? "f2eee4" : "ffdb93");
        p.R(0, dado + 1, w, 1, bare ? "7e8287" : "603734");
        p.R(0, b - 7, w, 2, bare ? "666b77" : "482832");
        p.R(0, b - 5, w, 8, bare ? "b19982" : "bc7d4f");
        p.R(0, b - 5, w, 1, bare ? "d7c6a9" : "edb06c");
        for (int x = 1; x < w + 4; x += 10)
            p.Line(x, b - 5, x - 4, b + 2, bare ? "7e6f67" : "764435");

        Window(p, 8, 10, 30, 22);
        if (condo) Window(p, 49, 9, 28, 24);
        if (bare)
        {
            // Unfurnished homes still have a recessed entry, sockets and skirting.
            int door = w - 23;
            p.R(door, 10, 20, b - 14, "686474");
            p.R(door + 1, 11, 18, b - 16, "e6dcc0");
            p.R(door + 3, 13, 14, b - 18, "958476");
            p.R(door + 4, 14, 12, 21, "b7a089");
            p.R(door + 4, 37, 12, 9, "b7a089");
            p.R(door + 4, 31, 3, 2, "544955"); p.R(door + 4, 31, 3, 1, "f3d37b");
            foreach (int x in new[] { 15, door - 10 })
            {
                p.R(x, b - 13, 5, 4, "eee8dc");
                p.R(x + 1, b - 12, 1, 2, "656675"); p.R(x + 3, b - 12, 1, 2, "656675");
            }
            return;
        }

        // The narrow carpet is seen nearly edge-on in the cutaway.
        p.R(18, b - 3, w - 34, 4, cloth.Shadow);
        p.R(19, b - 2, w - 36, 2, cloth.Face);
        for (int x = 21; x < w - 18; x += 5) p.R(x, b, 2, 1, cloth.Trim);
        foreach (int x in new[] { 4, 36 })
        {
            p.R(x, 8, 6, 27, cloth.Shadow); p.R(x + 1, 8, 4, 26, cloth.Face);
            p.R(x + 1, 9, 1, 23, cloth.Edge);
            p.R(x + 3, 10, 1, 14, cloth.Shadow);
            p.R(x, 24, 6, 2, cloth.Trim); p.R(x, 26, 6, 1, "84513b");
        }
        p.R(3, 7, 40, 2, "623638"); p.R(4, 7, 38, 1, "ffcd76");
        if (hotel)
        {
            p.R(4, 9, 38, 4, cloth.Shadow); p.R(5, 9, 36, 2, cloth.Face);
            for (int x = 7; x < 42; x += 6) p.R(x, 11, 3, 2, cloth.Trim);
        }
        Bed(p, 5, b, 32, cloth.Face, cloth.Edge);
        p.R(5, b - 23, 4, 22, "59313a"); p.R(6, b - 22, 2, 20, "a8633d");
        p.R(5, b - 24, 5, 2, "f2b66f"); p.R(10, b - 19, 10, 5, "fff6da");
        p.R(11, b - 15, 8, 1, "d7b897"); p.R(18, b - 17, 22, 2, "fff3d4");
        p.R(18, b - 15, 22, 1, cloth.Edge);
        p.R(19, b - 14, 4, 8, cloth.Trim); p.R(20, b - 14, 1, 8, "ffefcc");
        for (int x = 25; x < 39; x += 5)
        {
            p.R(x, b - 12, 2, 2, cloth.Edge); p.R(x, b - 10, 2, 1, cloth.Shadow);
        }
        p.R(8, b - 7, 32, 1, cloth.Shadow); p.R(8, b - 4, 32, 2, "542e30");
        p.R(9, b - 5, 30, 1, "d89056");

        if (hotel)
        {
            // Folded towels on a slatted luggage rack are permanent hotel fittings.
            TravelPrint(p, 46, 9, style);
            p.R(42, b - 8, 14, 2, "583337"); p.R(42, b - 9, 14, 1, "edbc75");
            p.Line(43, b - 6, 54, b - 1, "4f3940"); p.Line(54, b - 6, 43, b - 1, "4f3940");
            for (int i = 0; i < 2; i++)
            {
                p.R(43 + i, b - 12 - i * 3, 11 - i, 3, "b9acaa");
                p.R(43 + i, b - 12 - i * 3, 10 - i, 2, "fff2ce");
                p.R(50, b - 12 - i * 3, 1, 2, cloth.Face);
            }
        }
        else if (condo)
        {
            Sofa(p, 49, b, 29, cloth.Shadow, cloth.Face);
            p.R(52, b - 17, 23, 1, cloth.Edge); p.R(64, b - 16, 10, 6, cloth.Face);
            p.R(53, b - 14, 7, 6, "d38b4e"); p.R(54, b - 14, 6, 5, "ffe494");
            p.R(68, b - 14, 6, 6, cloth.Edge); p.R(70, b - 13, 2, 3, "fff1cf");
            p.R(53, b - 8, 21, 1, cloth.Edge); p.R(63, b - 8, 1, 3, cloth.Shadow);
            Pendant(p, 85, 5, 8);
            Plant(p, 85, b);
            Bookcase(p, 92, b, style);
            TravelPrint(p, 113, 8, style);
        }
        else
        {
            Bookcase(p, 44, b, style);
            TravelPrint(p, 83, 8, style);
            p.R(64, 18, 16, 2, "684034"); p.R(64, 17, 16, 1, "f5ca85");
            p.R(66, 12, 4, 5, "a93c35"); p.R(67, 11, 2, 1, "ed9951");
            p.R(71, 13, 6, 4, "246b6a"); p.R(73, 10, 2, 3, "247d78");
            p.R(72, 10, 4, 1, "89d1a5");
        }

        int lamp = w - (hotel ? 11 : 16);
        int left = hotel ? 57 : condo ? 110 : 64;
        p.Glow(lamp, b - 20, 17, 18, "ffb747");
        p.R(left, b - 12, w - left - 3, 12, "593337");
        p.R(left - 1, b - 14, w - left, 2, "bb713d"); p.R(left - 1, b - 14, w - left, 1, "ffe599");
        for (int i = 0; i < 2; i++)
        {
            p.R(w - 18, b - 11 + i * 5, 14, 4, "bd7349");
            p.R(w - 17, b - 11 + i * 5, 13, 1, "edac69");
            p.R(w - 13, b - 10 + i * 5, 4, 1, "5b3e40");
        }
        if (!hotel && !condo)
        {
            // Leave knee room below the studio writing desk.
            p.R(66, b - 11, 19, 10, "7a4e42");
            p.R(66, b - 1, 19, 1, cloth.Face);
            p.R(67, b - 17, 10, 3, "2c5261"); p.R(67, b - 16, 9, 1, "f0d7b2");
            p.R(69, b - 19, 10, 2, "d35238");
        }
        p.R(lamp - 3, b - 15, 7, 1, "5c352c"); p.R(lamp - 1, b - 21, 3, 6, "784433");
        p.R(lamp, b - 20, 1, 5, "ffdc6b");
        p.R(lamp - 5, b - 24, 11, 5, "ac6536"); p.R(lamp - 4, b - 25, 9, 5, "f4b65b");
        p.R(lamp - 3, b - 24, 5, 4, "ffe9a8"); p.R(lamp - 5, b - 20, 11, 1, "fff7ce");
    }

    private static void Bookcase(PixelArt p, int x, int b, int style)
    {
        string[] covers = ["b33b43", "e1a74a", "5eb4a3", "eee0be", "517bb5", "ce7651"];
        p.R(x, b - 44, 17, 44, "5c3332"); p.R(x + 2, b - 42, 13, 39, "312432");
        p.R(x - 1, b - 45, 19, 2, "b96b3d"); p.R(x - 1, b - 45, 19, 1, "ffd082");
        p.R(x + 1, b - 43, 1, 42, "d79456"); p.R(x + 15, b - 43, 1, 42, "8c4633");
        for (int shelf = 0; shelf < 4; shelf++)
        {
            int baseY = b - 34 + 10 * shelf;
            p.R(x + 1, baseY, 15, 2, "875039"); p.R(x + 1, baseY, 15, 1, "d59355");
            bool stacked = shelf == style + 1;
            for (int j = 0; j < (stacked ? 2 : 5); j++)
            {
                int spine = x + 3 + j * 2 + (j > 2 ? 1 : 0);
                int height = 4 + (j * 3 + shelf + style * 2) % 4;
                p.R(spine, baseY - height, 2, height, covers[(j + shelf * 2 + style) % covers.Length]);
                p.R(spine, baseY - 2, 1, 1, "fff7bf");
            }
            if (!stacked) continue;
            for (int j = 0; j < 3; j++)
            {
                p.R(x + 8 + j % 2, baseY - 2 - j * 2, 6, 2, covers[j + style]);
                p.R(x + 9 + j % 2, baseY - 1 - j * 2, 4, 1, "e2c29f");
            }
        }
    }

    private static void TravelPrint(PixelArt p, int x, int y, int style)
    {
        p.R(x, y, 15, 16, "583239"); p.R(x + 1, y + 1, 13, 14, "fff0c4");
        p.R(x + 3, y + 3, 9, 10, style == 1 ? "d98960" : "65b3c5");
        p.Oval(x + (style == 2 ? 5 : 9), y + 5, 2, 2, "ffdf68");
        for (int i = 0; i < 9; i++)
        {
            int peak = Math.Max(0, 5 - Math.Abs(i - 3));
            p.R(x + 3 + i, y + 12 - peak, 1, peak + 1, style == 2 ? "34695b" : "465379");
        }
        p.R(x + 3, y + 12, 9, 1, "216374"); p.R(x + 7, y + 11, 4, 1, "9edbd2");
    }
}
