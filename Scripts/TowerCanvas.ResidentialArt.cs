namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private static void PaintHome(PixelArt p, HomePlan plan, int style, bool bedDown)
    {
        int w = p.Width;
        var fabric = ((plan.Rank + style + (plan.Owned ? 1 : 0)) % 4) switch
        {
            0 => new Fabric("713049", "c75758", "f79571", "ffe292"),
            1 => new Fabric("1f4150", "267878", "75c5a5", "ffe58e"),
            2 => new Fabric("373456", "6464a7", "a7a5de", "ffbd64"),
            _ => new Fabric("6f3746", "a54f69", "ed93a3", "ffda89")
        };
        string wall = plan.Rank >= 5 ? "958980" : plan.Owned ? "e6ba89" : "c8ba99";
        string panel = plan.Rank >= 5 ? "68423e" : plan.Owned ? "996052" : "956247";
        for (int level = 0; level <= (plan.Stair.HasValue ? 1 : 0); level++)
        {
            int b = p.Height - 3 - level * Story;
            p.R(0, b - 53, w, 56, wall);
            p.R(0, b - 53, w, 5, "4c3440"); p.R(1, b - 50, w - 2, 1, fabric.Trim);
            p.R(0, b - 48, w, 1, panel);
            for (int col = 2; col < w; col += 6)
            {
                p.R(col, b - 47, 1, 25, plan.Rank >= 5 ? "a99883" : "ddc6a9");
                p.R(col, b - 20, 5, 12, panel);
            }
            p.R(0, b - 22, w, 2, "6c4442"); p.R(0, b - 22, w, 1, "ffda90");
            p.R(0, b - 8, w, 3, "593943"); p.R(0, b - 5, w, 8, "ad7051");
            p.R(0, b - 5, w, 1, "f6c783");
            for (int i = 3; i < w; i += 9) p.Line(i, b - 4, i - 3, b + 2, "7e5041");
            p.R(0, b + 2, w, 1, "5c4144");
            if (level == 0)
            {
                // Public door, brass knob, threshold and entry sconce.
                p.R(1, b - 38, 13, 34, "50333b"); p.R(2, b - 37, 11, 32, "b67954");
                p.R(3, b - 36, 9, 30, "774640"); p.R(4, b - 35, 7, 18, "945644");
                p.R(4, b - 16, 7, 9, "975a42"); p.R(6, b - 30, 2, 2, fabric.Trim);
                p.R(9, b - 20, 3, 2, "51383e"); p.R(9, b - 20, 3, 1, "ffe9a1");
                p.R(1, b - 3, 13, 3, fabric.Shadow); p.R(2, b - 3, 11, 2, fabric.Face);
                p.Glow(7, b - 40, 10, 10, "ffb95a"); p.R(4, b - 43, 7, 2, "654041");
                p.R(5, b - 41, 5, 2, "fff4b1");
                if (plan.Stair.HasValue)
                {
                    p.R(0, b - 61, w, 8, "272431"); p.R(0, b - 58, w, 2, "4b4350");
                }
            }
            else
            {
                Window(p, 2, b - 42, 11, 26);
                Plant(p, 8, b - 1);
            }
        }
        foreach (var bay in plan.Bays)
            PaintHomeBay(p, bay, p.Height - 3 - bay.Level * Story, fabric, bedDown);
        if (plan.Stair is { } stair) PaintHomeStair(p, stair, p.Height - 3);
    }

    private static void PaintHomeStair(PixelArt p, HomeBay bay, int b)
    {
        // Two eight-riser flights meet at a landing halfway up the stairwell.
        // The aligned opening cuts through the slab only in this bay.
        p.R(bay.X, b - 64, bay.Width, 62, "48333c");
        p.R(bay.X + 2, b - 64, bay.Width - 4, 60, "70463c");
        p.R(bay.X + 1, b - 34, bay.Width - 2, 3, "402f39");
        p.R(bay.X + 1, b - 34, bay.Width - 2, 1, "ffcf89");
        for (int n = 0; n <= 16; n++)
        {
            int x = bay.StepX(n), y = b - 4 * n;
            p.R(x - 2, y - 2, 5, 4, "482d36"); p.R(x - 2, y - 2, 5, 1, "ffc680");
            p.R(x - 2, y - 1, 5, 1, "b46943");
            if (n % 2 == 0) p.R(x, y - 14, 1, 12, "372e3c");
            if (n == 0) continue;
            p.Line(bay.StepX(n - 1), y - 10, x, y - 14, "342738");
            p.Line(bay.StepX(n - 1), y - 11, x, y - 15, "ffcd76");
        }
        Pendant(p, bay.Center, b - Story - 47, 12);
    }

    private static void PaintHomeBay(PixelArt p, HomeBay bay, int b, Fabric f, bool bedDown)
    {
        const string ink = "4c3038", oak = "ad6942", wood = "edac69", light = "fff0bc";
        int x = bay.X + 1, w = bay.Width - 2, c = bay.Center;
        switch (bay.Code)
        {
            case 'K':
                // Tiled splashback, fitted cupboards, hob and a tiny enamel pan.
                p.R(x, b - 41, w, 26, "84564b");
                p.R(x, b - 30, w, 14, "769c93");
                for (int i = 0; i < w - 2; i += 4)
                    for (int j = 0; j < 3; j++) p.R(x + i, b - 29 + j * 4, 3, 3, "bcd6bb");
                foreach (int side in new[] { x + 1, c })
                {
                    p.R(side, b - 40, w / 2 - 1, 9, f.Face);
                    p.R(side, b - 40, w / 2 - 1, 1, f.Edge);
                    p.R(side + 2, b - 33, 3, 1, light);
                }
                p.R(x, b - 15, w, 15, ink); p.R(x, b - 16, w, 2, light);
                p.R(x + 1, b - 13, w - 2, 11, f.Face);
                p.R(x + 2, b - 11, 7, 7, "242635"); p.R(x + 3, b - 10, 5, 4, "445364");
                p.R(x + 3, b - 13, 1, 1, light); p.R(x + 5, b - 13, 1, 1, f.Trim);
                p.R(x + w - 5, b - 12, 3, 1, f.Trim);
                p.R(c, b - 19, 7, 3, "ab413c"); p.R(c - 3, b - 20, 10, 1, ink);
                p.R(c + 2, b - 21, 3, 1, ink); p.R(x + 1, b - 21, 2, 5, "467759");
                break;
            case 'D' or 'S' or 'B' or 'X':
                p.R(bay.X, b - 47, 2, 45, ink); p.R(bay.X, b - 46, 1, 44, wood);
                if (bay.Code == 'X')
                {
                    p.R(x + 1, b - 42, w - 1, 40, ink); p.R(x + 2, b - 41, w - 3, 36, oak);
                    if (!bedDown)
                    {
                        p.R(x + 3, b - 40, w - 5, 35, wood); p.R(c - 2, b - 37, 5, 1, ink);
                        HomeDesk(p, c, b, w, f);
                        break;
                    }
                    p.R(x + 3, b - 40, w - 5, 14, f.Shadow); p.R(c - 3, b - 37, 6, 2, f.Trim);
                    p.R(c - 2, b - 35, 4, 1, light);
                }
                if (bay.Code == 'B')
                {
                    for (int i = 0; i < 2; i++)
                    {
                        int y = b - 19 * i;
                        p.R(x + 1, y - 20, w - 1, 19, ink); p.R(x + 2, y - 19, w - 3, 11, oak);
                        p.R(c - 6, y - 16, 9, 5, light); p.R(x + 2, y - 11, w - 3, 9, f.Face);
                        p.R(x + 2, y - 11, w - 3, 2, f.Edge); p.R(x + 1, y - 3, w - 1, 2, wood);
                    }
                    for (int i = 0; i < 6; i++) p.R(x + w - 6, b - 28 + i * 5, 6, 1, light);
                    p.R(x + w - 6, b - 30, 1, 30, wood); p.R(x + w - 1, b - 30, 1, 30, wood);
                }
                else
                {
                    if (bay.Code != 'X')
                    {
                        Window(p, x + 3, b - 43, w - 5, 17);
                        p.R(x + 1, b - 44, 3, 18, f.Face); p.R(x + w - 3, b - 44, 3, 18, f.Face);
                        p.R(x + 1, b - 45, w - 1, 1, ink); p.R(x + 1, b - 34, 3, 1, f.Trim);
                    }
                    int mattress = bay.Code == 'D' ? w - 1 : 13;
                    int bed = c - mattress / 2;
                    p.R(bed, b - 25, mattress, 25, ink); p.R(bed + 1, b - 24, mattress - 2, 21, oak);
                    p.R(bed, b - 25, mattress, 1, wood);
                    if (bay.Code == 'D')
                    {
                        p.R(c - 9, b - 21, 8, 6, "fff8e0"); p.R(c + 1, b - 21, 8, 6, "fff8e0");
                    }
                    else p.R(c - 4, b - 21, 9, 6, "fff8e0");
                    p.R(bed + 1, b - 16, mattress - 2, 12, f.Face);
                    p.R(bed + 1, b - 16, mattress - 2, 2, f.Edge); p.R(bed + 1, b - 14, mattress - 2, 1, light);
                    for (int i = 3; i < mattress - 2; i += 4) p.R(bed + i, b - 9, 2, 2, f.Trim);
                    p.R(bed, b - 4, mattress, 1, wood);
                }
                break;
            case 'H' or 'I':
                p.R(x, b - 41, w, 39, ink); p.R(x + 1, b - 40, w - 2, 37, oak);
                p.R(x, b - 42, w, 2, wood); p.R(x + 1, b - 35, w - 2, 1, light);
                for (int i = 0; i < 2; i++)
                {
                    int hook = x + 5 + i * 7;
                    p.R(hook, b - 34, 1, 4, ink); p.R(hook - 2, b - 31, 5, 16, i == 0 ? f.Face : "9f3c3b");
                    p.R(hook - 3, b - 29, 1, 9, ink); p.R(hook, b - 30, 1, 12, f.Trim);
                }
                p.R(x, b - 10, w, 10, ink); p.R(x, b - 11, w, 2, light);
                p.R(x + 1, b - 8, w - 2, 6, oak); p.R(c - 2, b - 7, 5, 1, wood);
                if (bay.Code == 'I')
                {
                    p.R(c, b - 40, w / 2 - 1, 28, light); p.R(c + 1, b - 39, w / 2 - 3, 26, "7da6b6");
                    p.Line(c + 1, b - 27, c + 6, b - 32, "dceced");
                }
                break;
            case 'T':
                Pendant(p, c, b - 48, 9);
                p.R(x, b - 19, 4, 19, ink); p.R(x, b - 19, 3, 10, f.Face);
                p.R(x, b - 9, 8, 3, f.Edge); p.R(x + 7, b - 7, 1, 7, ink);
                p.R(c + 1, b - 12, 3, 12, ink); p.R(c - 2, b - 2, 9, 2, oak);
                p.R(x + 3, b - 14, w - 3, 3, oak); p.R(x + 3, b - 15, w - 3, 1, light);
                p.R(c - 3, b - 17, 7, 2, "ffe9bd"); p.R(c - 2, b - 18, 5, 1, "cf5c3a");
                p.R(x + w - 4, b - 20, 3, 5, "75b4b1"); p.R(x + w - 4, b - 20, 3, 1, light);
                break;
            case 'L':
                Window(p, x + 1, b - 43, w - 2, 23);
                Sofa(p, x, b, w, f.Shadow, f.Face);
                p.R(x + 3, b - 15, 5, 5, f.Trim); p.R(x + w - 8, b - 14, 5, 5, f.Edge);
                p.R(x + 3, b - 8, w - 6, 1, f.Edge);
                break;
            case 'R':
                Bookcase(p, c - 8, b, bay.X % 3);
                Sofa(p, c - 7, b, 14, f.Shadow, f.Face);
                p.R(c - 4, b - 9, 8, 1, f.Trim);
                break;
            case 'O':
                TravelPrint(p, c - 7, b - 45, bay.X % 3);
                HomeDesk(p, c, b, w, f, bay.DeskFacesRight);
                break;
            case 'U': break;
            default: PaintHomeHobby(p, bay, b, f); break;
        }
    }

    private static void HomeDesk(PixelArt p, int c, int b, int w, Fabric f, bool right = false)
    {
        int x = c - w / 2;
        p.R(x, b - 15, w, 3, "77463a"); p.R(x, b - 15, w, 1, "ffdb92");
        p.R(x + 1, b - 12, 2, 12, "683939"); p.R(x + w - 3, b - 12, 2, 12, "683939");
        int screen = right ? c + 2 : c - 2, chair = right ? c - 4 : c + 4;
        p.R(screen - 1, b - 19, 2, 4, "2b2634"); p.R(screen - 5, b - 27, 11, 9, "292b3c");
        p.R(screen - 4, b - 26, 9, 6, "526c7c"); p.R(screen - 3, b - 25, 4, 1, "9ab1b0");
        p.R(chair + (right ? -4 : 1), b - 17, 3, 13, f.Shadow); p.R(chair - 4, b - 8, 8, 3, f.Face);
        p.R(chair - 1, b - 5, 2, 5, "40323d"); p.R(chair - 3, b - 1, 6, 1, "40323d");
    }

    private static void PaintHomeHobby(PixelArt p, HomeBay bay, int b, Fabric f)
    {
        const string ink = "3e2937", oak = "9e583f", brass = "ffc670", paper = "fff4ce";
        int x = bay.X + 1, w = bay.Width - 2, c = bay.Center;
        switch (bay.Code)
        {
            case 'Y':
                TravelPrint(p, c - 7, b - 43, 1);
                p.Oval(c, b - 2, w / 2, 4, f.Shadow); p.Oval(c, b - 2, w / 2 - 1, 3, f.Edge);
                for (int i = 0; i < 3; i++)
                {
                    int column = c - 7 + i * 5;
                    p.R(column, b - 7, 4, 5, i == 0 ? "ca493a" : i == 1 ? "3684af" : "efb044");
                    p.R(column + 1, b - 6, 2, 1, paper);
                }
                p.R(c + 2, b - 12, 4, 5, f.Face); p.R(c + 3, b - 11, 2, 1, paper);
                p.R(x, b - 20, w, 2, oak); p.R(x + 2, b - 23, 8, 3, "d85142");
                p.R(x + 4, b - 25, 4, 2, "d85142");
                p.R(x + 3, b - 21, 2, 2, ink); p.R(x + 7, b - 21, 2, 2, ink);
                break;
            case 'P' or 'G':
                bool glazed = bay.Code == 'G';
                Window(p, x + 1, b - 44, w - 2, glazed ? 36 : 24);
                if (glazed)
                {
                    p.R(c, b - 44, 1, 34, ink); p.R(x, b - 26, w, 1, ink);
                    p.Line(x + 1, b - 43, c, b - 34, paper);
                    p.Line(x + w - 2, b - 43, c, b - 34, paper);
                    Plant(p, c, b, 2);
                    p.R(x + 2, b - 8, w - 4, 3, brass);
                    p.R(x + 3, b - 5, 2, 5, ink); p.R(x + w - 5, b - 5, 2, 5, ink);
                }
                else
                {
                    Plant(p, c - 4, b - 8); Plant(p, c + 4, b - 4);
                    p.R(x, b - 9, w, 8, ink); p.R(x + 1, b - 8, w - 2, 5, oak);
                    p.R(x, b - 10, w, 2, brass);
                    for (int i = x + 3; i < x + w; i += 5)
                    {
                        p.R(i, b - 8, 1, 5, "834439");
                        p.R(i - 1, b - 16 - i % 5, 2, 2, i % 2 == 0 ? "ff9c6e" : "ffdf86");
                    }
                }
                break;
            case 'M':
                // Upright piano with a two-page score, keys, pedals and stool.
                p.R(x, b - 26, w, 26, ink); p.R(x, b - 27, w, 1, brass);
                p.R(x + 2, b - 24, w - 4, 7, "643936"); p.R(c - 4, b - 25, 9, 7, paper);
                p.R(c, b - 25, 1, 7, oak);
                for (int i = 0; i < 4; i++) p.R(c - 3 + i * 2, b - 23 + i % 2 * 2, 1, 1, ink);
                p.R(x + 1, b - 16, w - 2, 3, paper);
                for (int i = 2; i < w - 2; i += 2)
                    if (i % 7 != 0 && i % 7 != 3) p.R(x + i, b - 16, 1, 2, ink);
                p.R(x + 2, b - 11, w - 4, 10, "583337");
                p.R(c - 3, b - 3, 2, 2, brass); p.R(c, b - 3, 2, 2, brass);
                p.R(c, b - 8, 9, 3, f.Face); p.R(c + 1, b - 5, 1, 5, ink); p.R(c + 7, b - 5, 1, 5, ink);
                p.R(x, b - 34, w, 2, oak);
                for (int i = 1; i < w - 2; i += 3)
                    p.R(x + i, b - 41 + i % 3, 2, 7 - i % 3, i % 2 == 0 ? paper : f.Face);
                break;
            case 'A':
                p.Line(c + 1, b - 33, x + 3, b, ink); p.Line(c + 1, b - 33, x + w - 2, b, ink);
                p.R(c, b - 34, 2, 29, oak);
                ArtPrint(p, x, b - 45, 11, 13); ArtPrint(p, x + w - 9, b - 43, 9, 10);
                TravelPrint(p, c - 6, b - 30, (bay.X / 4) % 3);
                p.R(c - 7, b - 14, 17, 2, brass); p.R(x, b - 6, 5, 6, "687990");
                p.Line(x + 2, b - 4, x, b - 10, ink); p.R(x + 3, b - 11, 1, 6, "bc4834");
                break;
            case 'W':
                p.R(x, b - 42, w, 20, ink); p.R(x + 1, b - 41, w - 2, 18, oak);
                for (int i = x + 2; i < x + w - 1; i += 3)
                    for (int j = b - 39; j < b - 24; j += 3) p.R(i, j, 1, 1, ink);
                p.R(x + 4, b - 36, 2, 11, brass); p.R(x + 2, b - 37, 7, 4, "adb7b9");
                p.R(c + 2, b - 35, 2, 9, "79848b"); p.R(c + 1, b - 32, 4, 7, "d44531");
                p.R(x + w - 4, b - 38, 2, 11, "c4c6b7");
                p.R(x, b - 15, w, 14, ink); p.R(x, b - 16, w, 2, brass);
                for (int i = 0; i < 2; i++)
                {
                    p.R(x + 1, b - 13 + 6 * i, w - 2, 5, f.Face);
                    p.R(c - 2, b - 12 + 6 * i, 5, 1, paper);
                }
                p.R(c, b - 20, 7, 4, "b66c43"); p.R(c, b - 20, 7, 1, brass);
                break;
            case 'F':
                Window(p, x + 1, b - 43, w - 2, 20);
                p.R(x, b - 2, w, 2, ink);
                p.Oval(c + 3, b - 7, 6, 6, ink); p.Oval(c + 3, b - 7, 4, 4, f.Face);
                p.Oval(c + 3, b - 7, 2, 2, brass);
                p.Line(c, b - 6, c - 4, b - 12, "d8e2d2"); p.R(c - 7, b - 12, 7, 2, ink);
                p.Line(c + 5, b - 10, c + 7, b - 18, ink); p.R(c + 3, b - 19, 7, 2, ink);
                p.R(c + 6, b - 22, 4, 3, "408696");
                break;
        }
    }
}
