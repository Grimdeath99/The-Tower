using Pixels = VerticalDistrict.Game.TowerCanvas.PixelArt;

namespace VerticalDistrict.Game;

public partial class TitleBackdrop
{
    // Sixteen pixels of transparent space at either side for overhanging eaves.
    private static void PaintFacade(Pixels p)
    {
        int core = Shaft + 16;
        p.R(12, Ground - 5, TowerWidth + 8, 9, "0b172a");
        p.R(12, Ground - 5, TowerWidth + 8, 2, "c4a780");
        p.R(9, Ground + 1, TowerWidth + 14, 2, "636573");
        for (int level = 0; level < Levels; level++)
        {
            int y = Ground - Story * (level + 1);
            int left = 16 + (level >= 9 ? 172 : level >= 5 ? 101 : 0);
            int right = 16 + (level >= 8 ? 580 : level >= 3 ? 684 : TowerWidth);
            int span = right - left;
            p.R(left, y, span, Story, "101b2c");
            p.R(left + 3, y + 3, span - 6, Story - 8, "24354b");
            p.R(left, y + Story - 7, span, 7, "0c182b");
            p.R(left + 2, y + Story - 7, span - 4, 1, "b78d74");
            p.R(left, y + Story - 5, span, 2, "425164");
            p.R(left, y + Story - 4, span, 1, "2c3c4d");
            for (int x = left + 14; x < right - 4; x += 32)
                p.R(x, y + Story - 5, 1, 2, "162639");
            foreach (int side in new[] { left, right - 5 })
            {
                p.R(side, y, 5, Story, "142034");
                p.R(side + 1, y + 1, 2, Story - 5, "546980");
                p.R(side + 3, y + 1, 1, Story - 7, "859199");
                p.R(side - 2, y + Story - 8, 9, 8, "0d1524");
                p.R(side - 1, y + Story - 7, 7, 2, "79828c");
                p.R(side, y + Story - 6, 3, 1, "c7bb9c");
                p.R(side + 1, y + 4, 2, 8, "ffc577");
            }
        }
        PaintTerrace(p, 14, Ground - 5 * Story, 103, (29, 71), (75, 58));
        PaintTerrace(p, 117, Ground - 9 * Story, 71, (37, 66));
        PaintTerrace(p, 596, Ground - 8 * Story, 105, (30, 59), (76, 72));
        PaintTerrace(p, 700, Ground - 3 * Story, 54, (28, 63));
        PaintTerrace(p, 188, Roof, 408, (43, 74), (358, 67));
        // A deep copper canopy shelters the doors. Keep the entrance, desk and
        // pedestrians at their in-game scale under the three-storey glass.
        p.R(1, Ground - 47, 21, 5, "142132");
        p.R(2, Ground - 48, 19, 1, "f2b571");
        p.R(3, Ground - 43, 16, 2, "b86a46");
        p.R(4, Ground - 42, 14, 1, "ffeaac");
        p.R(8, Ground - 41, 2, 41, "384556");
        p.R(8, Ground - 39, 1, 37, "c08b61");
        for (int i = 0; i < 3; i++)
        {
            int x = 7 - i * 3, y = Ground + i * 3;
            p.R(x, y, 340 + 4 * i, 3, "293143");
            p.R(x, y, 340 + 4 * i, 1, "b09578");
            p.R(x + 7, y, 41, 1, "ffdc9c");
        }
        PaintShaft(p, core);
        PaintCrown(p, core + ShaftWidth / 2);
    }

    private static void PaintShaft(Pixels p, int x)
    {
        p.R(x - 4, Roof - 12, ShaftWidth + 8, Ground - Roof + 12, "0e1c2a");
        for (int bank = 0; bank < 2; bank++)
        {
            int left = x + 3 + bank * 42;
            p.R(left, Roof, 40, Ground - Roof, "132334");
            for (int y = Roof; y < Ground; y += Story)
            {
                p.R(left + 4, y + 9, 32, 48, "0e1929");
                p.R(left + 5, y + 13, 30, 42, "2a4051");
                p.R(left + 8, y + 15, 2, 38, "394f61");
                p.R(left + 19, y + 13, 2, 42, "142236");
                p.R(left + 5, y + 55, 30, 2, "708290");
                p.R(left + 14, y + 3, 12, 6, "081427");
                p.R(left + 18, y + 5, 4, 2, "68c9c4");
                p.R(left + 1, y + 59, 38, 1, "466075");
                p.R(left + 4, y + 60, 32, 2, "1e2c3f");
                foreach (int rail in new[] { left, left + 38 })
                {
                    p.R(rail, y, 2, Story, "3b4e60");
                    p.R(rail, y, 1, Story - 2, "7c8e96");
                    p.R(rail, y + 7, 2, 2, "c0b9a2");
                    p.R(rail, y + 49, 2, 2, "b7ad94");
                }
            }
        }
        foreach (int side in new[] { x - 4, x + ShaftWidth - 2 })
        {
            p.R(side, Roof, 6, Ground - Roof, "132637");
            p.R(side + 1, Roof, 3, Ground - Roof - 3, "346475");
            p.R(side + 2, Roof, 1, Ground - Roof - 3, "81d6cd");
            for (int y = Roof; y < Ground; y += Story) p.R(side, y, 6, 5, "203a4e");
        }
    }

    private static void PaintGardenTree(Pixels p, int x, int foot, int height)
    {
        var rng = new Random(x);
        int top = foot - height + 14;
        // Forked trunks catch a little of the amber light from the path.
        p.R(x - 2, top + 8, 5, foot - top - 8, "131e2d");
        p.R(x - 1, top + 12, 3, foot - top - 12, "63413a");
        p.R(x - 1, top + 20, 1, foot - top - 20, "d59258");
        foreach (int side in new[] { -1, 1 })
        {
            int fork = top + rng.Next(24, 31);
            p.Line(x, fork, x + 13 * side, top + 9, "171e2b");
            p.Line(x - 1, fork, x + 13 * side - 1, top + 9, "80553d");
        }
        bool lime = height % 2 == 0;
        foreach (var (dx, dy) in new[] { (-10, 11), (0, 13), (11, 10), (-9, 3), (6, 1), (-1, -6) })
        {
            int cx = x + dx + rng.Next(-2, 3), cy = top + dy + rng.Next(-2, 3);
            int r = rng.Next(6, 9);
            p.Oval(cx, cy, r + 1, r, "0b2630");
            p.Oval(cx, cy - 1, r, r - 1, lime ? "225137" : "175248");
            p.Oval(cx - 1, cy - 3, r - 2, r - 3, lime ? "577b36" : "358166");
            for (int i = 0; i < 24; i++)
            {
                int u = rng.Next(-r, r), v = rng.Next(-r, r);
                if (u * u + v * v > r * (r + 1)) continue;
                string leaf = v < -3 ? (lime ? "aec955" : "7db674") :
                    v < 1 ? (lime ? "688d46" : "468c58") : "0e3938";
                p.R(cx + u, cy + v, rng.Next(1, 4), rng.Next(1, 3), leaf);
            }
            p.R(cx - 3, cy - r, 2, 1, "dfcf78");
            if (dy > 8)
            {
                p.R(cx, cy + r - 2, 3, 2, "d28838");
                p.R(cx + 1, cy + r - 2, 1, 1, "fff4a8");
            }
        }
    }

    private static void PaintTerrace(Pixels p, int x, int y, int width, params (int Offset, int Height)[] trees)
    {
        p.R(x - 5, y - 11, width + 10, 11, "0b1b2b");
        p.R(x - 3, y - 10, width + 6, 2, "9eabc0");
        p.R(x - 3, y - 8, width + 6, 4, "41576d");
        p.R(x - 5, y - 5, width + 10, 1, "9caaaf");
        p.R(x - 2, y - 2, width + 4, 1, "ffc580");
        foreach (var (offset, height) in trees) PaintGardenTree(p, x + offset, y - 11, height);
        // A clipped hedge and low balustrade on each setback.
        var rng = new Random(x);
        for (int i = 3; i < width - 3; i += 5)
        {
            int top = y - rng.Next(18, 26);
            p.R(x + i - 2, top, 5, y - 11 - top, "133440");
            p.R(x + i - 2, top - 1, 5, 5, "246054");
            p.R(x + i - 2, top - 2, 4, 2, "68916a");
            p.R(x + i - 2, top - 3, 2, 1, "c9be6d");
        }
        for (int i = 0; i < width; i += 15)
        {
            p.R(x + i, y - 26, 2, 15, "1f2c43");
            p.R(x + i, y - 23, 1, 11, "8c9a9e");
            if (i % 45 == 0) p.R(x + i, y - 27, 3, 2, "ffdb93");
        }
        p.R(x, y - 25, width, 2, "273c4d");
        p.R(x, y - 25, width, 1, "8ba3ad");
        foreach (int light in new[] { x + 5, x + width - 7 })
        {
            p.R(light, y - 31, 2, 20, "132135");
            p.Glow(light, y - 31, 7, 7, "edab5e");
            p.R(light - 1, y - 33, 4, 5, "ef9950");
            p.R(light, y - 33, 2, 4, "fff9c9");
        }
    }

    private static void PaintCrown(Pixels p, int x)
    {
        // Antenna and service enclosures above the two lift motor rooms.
        int y = Roof - 55;
        p.R(x - 1, y - 59, 2, 59, "6f859c");
        p.R(x - 2, y - 25, 4, 28, "778899");
        p.R(x - 4, y - 15, 8, 15, "35495d");
        p.R(x - 3, y - 13, 2, 12, "a4afae");
        p.R(x - 2, y - 40, 4, 3, "c78970");
        p.Glow(x, y - 60, 11, 11, "fa6858");
        p.R(x - 1, y - 61, 3, 3, "ff9065");
        p.R(x, y - 61, 1, 2, "fff4c2");
        foreach (int side in new[] { x - 96, x + 39 })
        {
            p.R(side, y + 23, 57, 22, "162639");
            p.R(side, y + 22, 57, 2, "8f9ea9");
            p.R(side + 9, y + 17, 24, 5, "2e4454");
            p.R(side + 8, y + 16, 26, 1, "8b9b9f");
            for (int i = 0; i < 6; i++)
                p.R(side + 5, y + 26 + 3 * i, 48, 1, "3a5566");
            p.R(side + 18, y + 24, 2, 19, "1c3246");
            p.R(side + 37, y + 24, 2, 19, "1c3246");
            p.R(side - 3, y + 42, 62, 1, "dfa86a");
        }
        p.R(x - 56, y + 9, 112, 42, "18283b");
        p.R(x - 55, y + 7, 110, 2, "7792a5");
        p.R(x - 43, y, 86, 51, "0c182c");
        p.R(x - 42, y - 1, 84, 2, "5e7687");
        p.R(x - 39, y + 3, 78, 1, "6cc7c7");
        p.R(x - 37, y + 7, 74, 34, "1e364c");
        for (int i = -36; i < 37; i += 4) p.R(x + i, y + 7, 2, 33, "142638");
        p.Glow(x, y + 24, 32, 25, "27666d");
        for (int i = -1; i <= 1; i++)
        {
            int h = i == 0 ? 23 : i < 0 ? 13 : 17;
            p.R(x - 3 + i * 9, y + 34 - h, 7, h, "61e1d2");
            p.R(x - 3 + i * 9, y + 34 - h, 2, h, "d7fff1");
        }
        p.R(x - 17, y + 34, 35, 2, "bbffeb");
        p.R(x - 47, y + 46, 94, 2, "437e83");
    }

    private static void PaintCar(Pixels p)
    {
        p.R(0, 0, 36, 50, "8bb2bb");
        p.R(1, 1, 34, 48, "224962");
        p.R(1, 1, 34, 3, "b2fff3");
        p.R(3, 5, 30, 39, "51889a");
        p.R(4, 6, 28, 4, "bde6da");
        p.R(6, 10, 24, 32, "68b2be");
        p.R(6, 10, 6, 32, "78cace");
        p.R(28, 10, 2, 32, "a2dcd8");
        p.R(3, 39, 30, 1, "3f7b80");
        p.R(2, 45, 32, 2, "d3f0e2");
    }

    private static void PaintPerson(Pixels p, int index, int pose)
    {
        string coat = index switch { 0 => "367286", 1 => "dd684a", 2 => "e5b55e", _ => "56749b" };
        string trim = index switch { 0 => "8dc4c1", 1 => "ffb47e", 2 => "ffda9d", _ => "9dc5e2" };
        string skin = index % 2 == 0 ? "efbb8c" : "c88e6b";
        int stride = pose switch { 1 => 3, 3 => -3, _ => 0 };
        p.R(5, 16, 6, 3, "1e2231");
        p.R(5, 18, 2, 5, "202538");
        p.R(8, 18, 3, 5, "363e52");
        p.R(5 - stride/2, 22, 2, 3, "202538");
        p.R(9 + stride/2, 22, 2, 3, "363e52");
        p.R(5 - stride, 24, 2, 4, "202538");
        p.R(9 + stride, 24, 2, 4, "363e52");
        p.R(4 - stride, 27, 4, 2, "10192a");
        p.R(9 + stride, 27, 4, 2, "10192a");
        int y = stride == 0 ? 0 : 1;
        p.R(4, y + 8, 8, 9, "172334");
        p.R(5, y + 8, 6, 8, coat);
        p.R(9, y + 8, 2, 4, "fff2bd");
        p.R(5 - stride / 2, y + 9, 2, 6, trim);
        p.R(5 - stride / 2, y + 15, 2, 2, skin);
        if (index == 0) p.R(1, y + 17, 6, 5, "593838");
        p.R(5, y + 1, 6, 6, "211d2b");
        p.R(6, y, 4, 1, "2d2531");
        p.R(7, y + 3, 4, 5, skin);
        p.R(10, y + 4, 1, 1, "282333");
        p.R(6, y + 1, 5, 1, "654441");
        if (index == 1) p.R(4, y + 3, 3, 8, "453039");
    }
}
