using Godot;
using Pixels = VerticalDistrict.Game.TowerCanvas.PixelArt;

namespace VerticalDistrict.Game;

public partial class TitleBackdrop
{
    private static void PaintShade(Pixels p)
    {
        for (int x = 0; x < p.Width; x++)
        {
            float t = (float)x / p.Width;
            float opacity = .99f - .11f * Mathf.SmoothStep(0, .35f, t) - .88f * Mathf.SmoothStep(.26f, .559f, t);
            p.R(x, 0, 1, 1, new Color(new Color("091425"), opacity).ToHtml());
        }
    }

    private static void PaintUpperSky(Pixels p)
    {
        var rng = new Random(672);
        for (int y = 0; y < p.Height; y++)
        {
            float t = (float)y / (p.Height - 1);
            p.R(0, y, p.Width, 1, new Color("091326").Lerp(new Color("0d1d39"), t * t).ToHtml());
            if (rng.Next(p.Height) < y)
                p.R(rng.Next(p.Width), y, 1, 1, rng.Next(4) == 0 ? "91aec7" : "527ca1");
        }
    }

    // The distant skyline is painted once at half resolution. No geography, clock, seed,
    // simulation or save is consulted. The near street and cutaway are twice as detailed.
    private static void PaintSky(Pixels p)
    {
        var rng = new Random(451);
        (int Y, string Color)[] sky =
        [
            (0, "0d1d39"), (84, "1b3961"), (154, "395885"), (207, "7075a2"),
            (245, "a77f9d"), (278, "ec9789"), (323, "ffca95"), (432, "edab93")
        ];
        for (int i = 1; i < sky.Length; i++)
        {
            var (y0, from) = sky[i - 1];
            var (y1, to) = sky[i];
            for (int y = y0; y < y1; y++)
                p.R(0, y, p.Width, 1, new Color(from).Lerp(new Color(to), (y-y0)/(float)(y1-y0)).ToHtml());
        }
        for (int i = 0; i < 238; i++)
        {
            int x = rng.Next(p.Width), y = rng.Next(4, 178);
            if (i % 22 == 0)
            {
                p.R(x - 1, y, 3, 1, "698dba");
                p.R(x, y - 1, 1, 3, "698dba");
                p.R(x, y, 1, 1, "fff6da");
            }
            else p.R(x, y, 1, 1, i % 4 == 0 ? "91aec7" : "527ca1");
        }
        p.Glow(732, 78, 42, 42, "6a8bb5");
        p.Oval(732, 78, 12, 12, "ecf0d7");
        p.Oval(732, 78, 11, 11, "fff5d5");
        p.Oval(727, 73, 2, 1, "f0eaca");
        p.Oval(737, 81, 3, 2, "f6e8c1");
        p.R(731, 85, 3, 1, "f4e7c4");

        void Cloud(int x, int y, int width, int height, string top, string edge)
        {
            int crest = x + width * 2 / 3;
            for (int i = 0; i < width / 3; i++)
            {
                int dx = rng.Next(width);
                int h = Math.Max(1, height - Math.Abs(crest - x - dx) * height / (width * 2 / 3));
                p.Oval(x + dx, y - 1, rng.Next(3, 14), rng.Next(1, h + 1), top);
            }
            for (int i = 0; i < width / 4; i++)
            {
                int px = x + rng.Next(-14, width + 15);
                p.R(px, y + rng.Next(0, 5), rng.Next(2, 28), 1, edge);
                p.R(px - 10, y + rng.Next(3, 9), rng.Next(1, 6), 1, top);
            }
        }
        for (int x = 0; x < p.Width; x += 410)
        {
            Cloud(x + 45, 114, 125, 6, "2f4979", "465a8a");
            Cloud(x + 224, 153, 114, 9, "455689", "636997");
            Cloud(x + 26, 193, 184, 12, "645f92", "a5799c");
            Cloud(x + 182, 230, 160, 12, "9a7199", "df8e92");
            Cloud(x + 41, 254, 145, 7, "bf7c93", "fda37f");
        }
        string[] shades = ["a67791","925f82","ef9d88","ffc090"];
        for (int i = 0; i < 200; i++)
        {
            int y = rng.Next(200, 300);
            p.R(rng.Next(p.Width), y, rng.Next(3, 30), 1, shades[(y - 200) / 25]);
        }

        // Progressively cooler silhouettes and selective window groups convey depth.
        for (int x = -6; x < p.Width;)
        {
            int width = rng.Next(8, 24), y = rng.Next(262, 321);
            p.R(x, y, width, 420 - y, "8c7493");
            p.R(x + 1, y, width / 4, 420 - y, "9c8097");
            p.R(x + 4, y - 5, width / 3, 5, "8c7493");
            x += width + rng.Next(0, 4);
        }
        void CityBlock(int x, int y, int w, int depth)
        {
            string face = depth switch { 0 => "575b83", 1 => "313e65", _ => "172c4a" };
            string side = depth switch { 0 => "6d6488", 1 => "485177", _ => "283b5d" };
            string mid = depth switch { 0 => "474f76", 1 => "263960", _ => "12203a" };
            string glint = depth switch { 0 => "c99a97", 1 => "d1a283", _ => "eab889" };
            int height = 427 - y, pitch = depth + 4;
            p.R(x, y, w, height, face);
            p.R(x, y, w / 4, height, side);
            p.R(x - 1, y - 2, w + 2, 2, mid);
            p.R(x + 3, y - 6, w / 2, 4, face);
            if (w >= 27)
            {
                p.R(x + 6, y - 12, w / 2 - 4, 6, mid);
                p.R(x + 9, y - 23, 1, 11, face);
                p.R(x + 9, y - 24, 1, 1, "fd908a");
                p.R(x + w - 4, y, 2, height, side);
            }
            for (int wy = y + 3; wy < 423; wy += pitch + 1)
            {
                if (w % 3 == 0) p.R(x + 1, wy - 1, w - 3, pitch - 1, mid);
                for (int wx = x + 2; wx < x + w - pitch; wx += pitch)
                {
                    int light = rng.Next(14);
                    var shade = light switch
                    {
                        0 => glint, 1 => "8094ac", 2 or 3 => side,
                        4 when depth > 0 => "b2816d", 5 when depth > 0 => "607ba2", _ => mid
                    };
                    p.R(wx, wy, pitch - 2, pitch - 3, shade);
                    if (depth > 0 && light is 0 or 4)
                        p.R(wx, wy, pitch - 2, 1, light == 0 ? "ffd6a2" : "ddad87");
                }
            }
        }
        for (int x = -4; x < p.Width; x += rng.Next(18, 30))
            CityBlock(x, rng.Next(235, 335), rng.Next(12, 34), 0);
        for (int x = -15; x < p.Width; x += rng.Next(24, 45))
            CityBlock(x, rng.Next(289, 359), rng.Next(19, 39), 1);
        CityBlock(658, 210, 34, 1);
        CityBlock(696, 260, 28, 1);
        CityBlock(1120, 228, 39, 1);
        for (int x = -14; x < p.Width; x += rng.Next(24, 49))
            CityBlock(x, rng.Next(340, 396), rng.Next(24, 57), 2);
        p.R(0, 390, p.Width, 42, "13223a");
        p.R(0, 391, p.Width, 1, "486185");
        for (int x = 0; x < p.Width; x += 24)
        {
            p.R(x, 398, 19, 21, "213a55");
            p.R(x + 1, 399, 16, 1, "77909c");
            for (int j = 0; j < 3; j++)
                p.R(x + 1 + j * 6, 401, 4, 13, rng.Next(4) == 1 ? "bd8a6c" : "465877");
        }
        PaintBoulevard(p, rng);
    }

    private static void PaintBoulevard(Pixels p, Random rng)
    {
        p.R(0, 423, p.Width, 47, "172338");
        p.R(0, 424, p.Width, 3, "3b4760");
        p.R(0, 428, p.Width, 7, "596278");
        p.R(0, 431, p.Width, 1, "2d3e53");
        p.R(0, 435, p.Width, 1, "a9a092");
        p.R(0, 436, p.Width, 3, "1c293f");
        p.R(0, 448, p.Width, 2, "203049");
        p.R(0, 467, p.Width, 3, "101b2c");
        for (int x = 0; x < p.Width; x += 22)
            p.Line(x, 428, x - 4, 434, "38445b");
        for (int x = 0; x < p.Width; x += 60)
            p.R(x, 454, 35, 1, "75675d");
        for (int i = 0; i < 1600; i++)
            p.R(rng.Next(p.Width), rng.Next(440, 470), rng.Next(1, 12), 1,
                i % 3 == 0 ? "101e32" : "21334b");
        void Reflection(int x, int width, string glow, string edge)
        {
            for (int i = 0; i < width * 3; i++)
            {
                int d = rng.Next(30);
                int rx = x + rng.Next(-width, width) / 2;
                p.R(rx, 437 + d, rng.Next(1, 10), 1, d + rng.Next(20) < 21 ? edge : glow);
            }
        }
        for (int x = 23; x < p.Width; x += 84)
        {
            if (x > 737 && x < 1102) continue;
            p.R(x - 2, 424, 5, 6, "08172b");
            p.R(x - 1, 387, 2, 41, "0d182d");
            p.R(x - 6, 395, 13, 1, "0d182d");
            foreach (int dx in new[] { -5, 5 })
            {
                p.Glow(x + dx, 391, 12, 13, "e1935b");
                p.R(x + dx - 3, 387, 7, 8, "41333b");
                p.R(x + dx - 2, 388, 5, 6, "ffd492");
                p.R(x + dx - 1, 388, 3, 6, "fff3c7");
            }
            Reflection(x, 10, "4c3b39", "cf8863");
            // Layered street canopies, with a warm rim facing the lamps.
            int tx = x + 39;
            p.R(tx, 389, 4, 38, "0d1728");
            p.R(tx, 392, 1, 32, "6e5956");
            for (int j = 0; j < 16; j++)
            {
                int dx = rng.Next(-13, 14), dy = rng.Next(-10, 10);
                p.Oval(tx + dx, 385 + dy, 9, 8, "102038");
                p.Oval(tx + dx - 1, 383 + dy, 8, 6, "153647");
                p.Oval(tx + dx - 3, 381 + dy, 5, 4, "24605b");
                p.R(tx + dx - 5, 378 + dy, 3, 1, "83a46d");
            }
            p.R(tx - 12, 421, 27, 6, "192c43");
            p.R(tx - 13, 421, 29, 1, "516473");
        }
        foreach (int x in new[] { 748, 775, 806, 853, 889, 969, 1000, 1040, 1074, 1096 })
            Reflection(x, 16, "4a3e45", "966451");
        Reflection(924, 12, "284357", "467c83");
    }
}
