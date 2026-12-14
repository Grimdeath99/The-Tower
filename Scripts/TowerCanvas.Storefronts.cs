using Godot;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // Floor, ceiling, checkout and end caps keep their native scale. Shelves fill the span.
    private static void PaintShop(PixelArt p, int style)
    {
        int w = p.Width, b = p.Height - 3;
        string enamel = style switch { 0 => "bd3132", 1 => "23675b", _ => "304579" };
        string trim = style switch { 0 => "ff783a", 1 => "5acc95", _ => "5f9ee0" };
        p.R(0, 0, w, b, "a15b36"); p.R(0, b - 8, w, 9, "ecc99e");
        for (int i = 3; i < w; i += 9) p.Line(i, b - 8, i - 4, b, "c89364");
        p.R(0, b - 4, w, 1, "fce3ad");
        p.R(2, 4, w - 4, 8, enamel); p.R(2, 5, w - 4, 2, trim);
        for (int i = 3; i < w - 4; i += 7)
        {
            p.R(i, 7, 3, 5, "ffde90"); p.R(i, 7, 3, 1, "fffae7");
            p.R(i + 1, 12, 3, 1, "522925");
        }
        p.R(3, 13, w - 6, 2, "fff6da");
        string[] labels = ["ec5041","61b77a","f4af40","d0e7e8","6caad3","bb6494","e2ca4a","329988"];
        for (int shelf = 5; shelf + 22 < w - 28; shelf += 23)
        {
            p.R(shelf - 1, 15, 23, b - 19, "3d2932");
            p.R(shelf, 15, 21, b - 21, "625454");
            for (int row = 0; row < 4; row++)
            {
                int bottom = b - 9 - row * 8;
                for (int j = 0; j < 5; j++)
                {
                    int x = shelf + 1 + j * 4;
                    int item = (style * 3 + shelf + j / 2 + row * 5) % labels.Length;
                    int height = 4 + (j + row + style) % 2;
                    p.R(x, bottom - height, 3, height, labels[item]);
                    p.R(x, bottom - height + 1, 1, height - 1, "ffeeab");
                    if (row % 2 == 0) p.R(x + 1, bottom - height - 1, 1, 2, "fff8e4");
                    p.R(x + 1, bottom - 2, 2, 1, "fbecce");
                }
                p.R(shelf, bottom, 21, 2, "ad8364");
                p.R(shelf, bottom, 21, 1, "ffdfaa"); p.R(shelf + 5, bottom, 3, 2, "fff8e4");
            }
            p.R(shelf - 1, 15, 1, b - 20, "d7c4a0");
            p.R(shelf, 15, 21, 1, "ffc962"); p.Glow(shelf + 10, 15, 13, 9, "fff192");
        }
        int till = w - 29;
        p.R(till, 15, 26, 22, "5b3837"); p.R(till + 2, 17, 22, 18, "dfba80");
        p.R(till + 3, 18, 8, 6, enamel); p.R(till + 5, 19, 4, 4, "ffefa9");
        p.R(till + 13, 18, 9, 6, "f8eaca"); p.R(till + 14, 20, 6, 2, trim);
        Desk(p, till, b, 25, false);
        p.R(till, b - 12, 24, 12, "652e28"); p.R(till + 1, b - 11, 22, 9, "ae6241");
        p.R(till + 2, b - 10, 20, 2, trim); p.R(till + 2, b - 8, 20, 4, enamel);
        p.R(till + 5, b - 7, 13, 1, "f5cd89");
        p.R(till + 18, b - 21, 6, 7, "886a52"); p.R(till + 19, b - 20, 4, 4, "deaa67");
    }

    private Texture2D Storefront(string id, int width, bool passage)
    {
        return Art($"front-{id}-{width}-{passage}", width, 49, p =>
        {
            bool venue = id is "cinema" or "event-hall";
            string trim = id switch
            {
                "cafe" => "84412a", "shop" => "ba2828", "cinema" => "43507c",
                "event-hall" => "663347", "dock" => "1d6569", _ => "35516b"
            };
            p.R(0, 0, width, 8, trim);
            p.R(0, 0, width, 1, "f8c677"); p.R(0, 7, width, 1, "462d36");
            for (int i = 2; i < width - 2; i += 6)
                p.R(i, 2, 3, venue ? 2 : 4, venue ? "fff6c1" : "ea8e4d");
            int center = width / 2;
            if (id == "cafe")
            {
                // A glazed timber shopfront keeps the tables visible after hours.
                for (int a = passage ? 19 : 0; a < width; a += 20)
                {
                    p.R(a, 8, 20, 41, "1c172588"); p.R(a, 8, 2, 41, "4c2b28");
                    p.R(a + 2, 8, 1, 41, "976040"); p.R(a, 19, 20, 2, "532924");
                    p.R(a, 37, 20, 12, "522b2a"); p.R(a + 2, 39, 16, 8, "784032");
                    p.R(a + 2, 39, 16, 1, "996045"); p.Line(a + 6, 32, a + 15, 23, "46515b");
                    p.Line(a + 6, 28, a + 11, 23, "35404b");
                }
                p.R(center - 12, 1, 24, 13, "462637");
                p.R(center - 11, 2, 22, 11, "78412d");
                p.R(center - 5, 5, 9, 5, "ffdfa0"); p.R(center - 6, 11, 12, 1, "ffeaca");
                p.R(center + 4, 6, 3, 3, "ffdfa0"); p.R(center + 4, 7, 2, 1, "78412d");
                return;
            }
            if (venue)
            {
                p.R(center - 33, 2, 66, 12, "111a33"); p.R(center - 30, 2, 60, 9, "e0c692");
                p.R(center - 29, 3, 58, 7, "222640");
                for (int i = -2; i <= 2; i++) p.R(center + 7 * i, 5, 4, 3, "ffda84");
            }
            // Roller grille with horizontal gaps. The darkened interior is still visible.
            int span = venue ? 36 : 24;
            int first = passage ? 19 : 0;
            for (int i = first; i < width; i += span)
            {
                int bay = Math.Min(width - i, span);
                p.R(i, 8, bay, 41, "0b102479");
                for (int row = 9; row < 47; row += 5)
                {
                    p.R(i, row, bay, 2, "0b1120"); p.R(i, row, bay, 1, "455065");
                    p.R(i + 3, row, Math.Min(6, bay - 4), 1, "657185");
                }
                p.R(i, 7, 2, 42, "101521"); p.R(i + 2, 8, 1, 39, "7a7471");
            }
            p.R(first, 46, width - first, 3, "101625"); p.R(first, 46, width - first, 1, "827268");
            if (venue)
            {
                p.R(center - 26, 11, 52, 37, "283044");
                for (int i = center - 23; i < center + 23; i += 12)
                {
                    p.R(i, 14, 10, 32, "9e9285"); p.R(i + 1, 15, 8, 30, "192131");
                    p.R(i + 1, 34, 8, 2, "b78c51"); p.Line(i + 2, 26, i + 7, 20, "38465c");
                }
            }
        });
    }

    // Seven-pixel lettering on the diagonal letting board keeps its hard edges at any zoom.
    private Texture2D LettingBoard(bool sale) => Art(sale ? "sale-board" : "lease-board", 63, 26, p =>
    {
        string word = sale ? "FOR SALE" : "FOR LEASE";
        int width = word.Length * 6 + 7;
        for (int i = 0; i < width; i++)
        {
            int y = 10 - i / 6;
            p.R(i, y, 1, 16, "4c2329"); p.R(i + 1, y + 1, 1, 13, "b12229");
            if (i > 1 && i < width - 2) p.R(i, y + 2, 1, 11, "ffe25b");
        }
        for (int i = 0; i < word.Length; i++)
        {
            ReadOnlySpan<byte> rows = word[i] switch
            {
                'F' => [31,16,16,30,16,16,16], 'O' => [14,17,17,17,17,17,14],
                'R' => [30,17,17,30,20,18,17], 'S' => [15,16,16,14,1,1,30],
                'A' => [14,17,17,31,17,17,17], 'L' => [16,16,16,16,16,16,31],
                'E' => [31,16,16,30,16,16,31], _ => []
            };
            for (int j = 0; j < rows.Length; j++)
            for (int k = 0; k < 5; k++)
                if ((rows[j] & (16 >> k)) != 0)
                    p.R(4 + i * 6 + k, 14 + j - (4 + i * 6 + k) / 6, 1, 1, "811f27");
        }
    });
}
