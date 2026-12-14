namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private static void Garage(PixelArt p)
    {
        int w = p.Width, h = p.Height;
        p.R(0, 0, w, h, "45465a"); p.R(0, h - 15, w, 15, "7b7a82");
        p.R(0, 32, w, 4, "a58b5d"); p.R(0, 33, w, 1, "e6b753");
        for (int i = 0; i < 4; i++)
        {
            int a = 4 + 46 * i;
            p.Line(a + 5, h - 15, a, h - 2, "f2dbac");
            p.R(a + 5, h - 16, 43, 1, "d2ccbf");
            p.R(a + 41, 5, 6, 39, "33374b"); p.R(a + 42, 5, 3, 39, "6a7081");
            for (int k = 0; k < 4; k++)
                p.Line(a + 41, 28 + k * 5, a + 45, 24 + k * 5, "ffca57");
            p.R(a + 13, 11, 19, 3, "bed7dc"); p.R(a + 13, 13, 19, 1, "ffffff");
            p.Glow(a + 22, 14, 21, 17, "cae2ff");
        }
        p.R(w - 23, 14, 17, 15, "28548b");
        p.R(w - 18, 17, 2, 9, "ebf6f7"); p.R(w - 17, 17, 6, 2, "ebf6f7");
        p.R(w - 13, 18, 2, 5, "ebf6f7"); p.R(w - 17, 21, 6, 2, "ebf6f7");
    }

    private static void FinishInterior(PixelArt p, string id)
    {
        int w = p.Width, h = p.Height, b = h - 3;
        bool industrial = id is "utility-room" or "service-room" or "parking" or "subway" or "security-room";
        switch (id)
        {
            case "office":
                for (int x = 7; x < w - 24; x += 32)
                {
                    p.R(x, 10, 24, 2, "3b4860");
                    p.R(x + 2, 5, 20, 3, "ced9db"); p.R(x + 2, 6, 20, 1, "ffffff");
                    p.Glow(x + 11, 7, 17, 9, "e5f4ff");
                }
                break;
            case "cafe":
                for (int i = 0; i < 5; i++)
                {
                    p.R(6 + i * 6, b - 13, 4, 11, "68372f");
                    p.R(7 + i * 6, b - 12, 3, 9, "af5832");
                }
                p.R(3, b - 17, 35, 1, "ffe9ac");
                p.R(30, 11, 6, 15, "603d35"); p.R(31, 12, 4, 13, "e9c984");
                p.R(31, 17, 4, 5, "a26242");
                LobbyTree(p, 97, b, false);
                break;
            case "cinema" or "event-hall":
                int edge = id == "cinema" ? 57 : 54;
                foreach (int x in new[] { 1, edge })
                {
                    p.R(x, 5, 6, 38, "5e142e"); p.R(x + 1, 5, 2, 37, "b63940");
                    p.R(x + 4, 5, 1, 37, "da5342"); p.R(x, 30, 6, 3, "eca04c");
                }
                p.R(5, 5, 51, 4, "802838"); p.R(5, 8, 51, 1, "ebb255");
                if (id == "cinema")
                {
                    for (int x = 65; x < w - 12; x += 19)
                    {
                        p.R(x, b - 14, 12, 11, "72233b"); p.R(x + 1, b - 13, 10, 6, "b83644");
                        p.R(x + 1, b - 13, 10, 1, "ff8161"); p.R(x - 3, b - 6, 13, 3, "a63748");
                    }
                    for (int x = 77; x < w; x += 38)
                    {
                        p.R(x, 10, 5, 11, "5b2931"); p.R(x + 1, 11, 3, 6, "ffdb6f");
                        p.Glow(x + 2, 13, 12, 16, "ff9450");
                    }
                }
                break;
            case "utility-room" or "service-room":
                p.R(1, 8, w - 2, 4, "373641"); p.R(2, 9, w - 4, 1, "d79851");
                p.R(2, 12, w - 4, 1, "f7bc67");
                for (int x = 10; x < w - 18; x += 22)
                {
                    p.R(x + 5, 13, 4, 11, "46515b"); p.R(x + 6, 13, 1, 11, "dee1b5");
                    p.R(x, b - 29, 19, 1, "e4e6d3"); p.R(x, b - 2, 19, 2, "31404a");
                    p.R(x + 17, b - 29, 2, 29, "4c5f65");
                }
                if (id == "service-room")
                {
                    p.R(6, 7, 40, 9, "233445"); p.R(7, 8, 38, 1, "97a592");
                    for (int n = 0; n < 6; n++) p.R(9 + n * 6, 11, 4, 3, "4d707a");
                }
                break;
            case "billboard":
                p.R(7, 9, w - 14, 2, "344552"); p.R(8, 11, w - 16, 27, "176365");
                p.Oval(23, 23, 9, 9, "e9ac4b"); p.Oval(23, 23, 7, 7, "f6d670");
                p.Line(18, 24, 24, 18, "fffcec");
                for (int i = 0; i < 3; i++) p.R(37 + i * 4, 18 - i * 2, 3, 7 + i * 2, "ffeab1");
                p.R(37, 27, 26, 2, "f7d998"); p.R(37, 31, 19, 1, "90d4b8");
                break;
            case "security-room":
                for (int x = 8; x < w - 15; x += 18)
                {
                    p.R(x, 15, 15, 12, "162b44"); p.R(x + 1, 16, 13, 9, "316185");
                    p.Line(x + 3, 23, x + 7, 18, "95d6db"); p.Line(x + 7, 18, x + 12, 23, "6ca1bf");
                    p.R(x + 10, 16, 2, 1, "b1ebd4");
                }
                break;
            case "public-restroom":
                p.R(27, b - 25, 6, 2, "546664"); p.R(28, b - 24, 2, 5, "68757c");
                p.R(4, 5, w - 8, 5, "4c8688"); p.R(10, 6, 4, 3, "f7fedc");
                p.R(20, 6, 4, 3, "f7fedc");
                break;
            case "subway" or "dock":
                p.R(4, 4, 36, 10, "213449"); p.R(4, 13, 36, 1, "e0b15f");
                if (id == "dock")
                {
                    p.R(1, 17, w - 2, 11, "8ecce0"); p.R(1, 23, w - 2, 4, "e7d3a6");
                    for (int x = 21; x < w - 16; x += 33) p.R(x, 32, 9, 1, "e5f1d7");
                    p.Oval(w - 26, 33, 6, 6, "d95d39"); p.Oval(w - 26, 33, 3, 3, "8cb2bb");
                    p.R(w - 27, 27, 3, 3, "ffefd1"); p.R(w - 27, 37, 3, 3, "ffefd1");
                }
                else
                {
                    for (int x = 9; x < w - 22; x += 31)
                    {
                        p.R(x + 1, 22, 18, 11, "274460"); p.R(x + 2, 23, 16, 7, "618aaa");
                        p.R(x + 10, 23, 2, 7, "c4c6b7"); p.R(x, 34, 20, 3, "346dbc");
                    }
                }
                break;
            case "atrium":
                LobbyTree(p, 39, b, true); LobbyTree(p, w - 43, b, true);
                for (int i = 0; i < 3; i++) Pendant(p, w / 2 - 18 + i * 18, 1, 39 + 14 * (1 - i % 2));
                break;
        }
        p.R(0, 0, w, 3, "242031"); p.R(0, 3, w, 1, industrial ? "8a9da7" : "c48c58");
        p.R(0, 0, 2, h, "39303a"); p.R(w - 2, 0, 2, h, "302738");
        p.R(2, h - 2, w - 4, 1, industrial ? "788491" : "d69959");
        p.R(0, h - 1, w, 1, "322b38");
    }
}
