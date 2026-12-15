namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private sealed partial class ShopArt
    {
        private void Library(int x, int n)
        {
            Shelf(x, false);
            for (int j = 0; j < 3; j++)
            {
                int y = 25 + j * 9;
                R(x - 10, y, 21, 2, Wood); R(x - 10, y, 21, 1, Trim);
                for (int i = 0; i < 7; i++)
                {
                    int h = 4 + (i * 3 + j * 2 + n) % 4;
                    R(x - 10 + i * 3, y - h, 2, h, Item(i + j + n));
                    R(x - 10 + i * 3, y - h + 1, 2, 1, Milk);
                }
            }
            if (n != 2) return;
            R(x - 11, 40, 23, 3, Amber); R(x - 9, 43, 3, 7, Wood); R(x + 6, 43, 3, 7, Wood);
            R(x - 9, 31, 18, 9, Ink); R(x - 8, 31, 8, 8, Milk); R(x + 1, 31, 7, 8, "edd3af");
            for (int i = 0; i < 3; i++) R(x - 7, 32 + 2 * i, 5, 1, "b69f81");
            R(x + 2, 32, 5, 4, "97b2bb");
        }

        private void Crafts(int x, int n)
        {
            if (n % 2 == 0)
            {
                L(x, 16, x - 9, 49, Wood); L(x, 16, x + 9, 49, Wood);
                ArtPrint(p, x - 10, 21, 20, 17); R(x - 11, 38, 23, 2, Wood);
                O(x + 4, 27, 2, 2, Item(n)); L(x - 6, 31, x - 2, 26, Milk);
                return;
            }
            Shelf(x, false);
            for (int i = 0; i < 5; i++)
            {
                int a = x - 9 + i * 4;
                R(a, 18 + i % 2, 3, 10, Item(i + n)); R(a, 18 + i % 2, 2, 1, Milk);
                for (int j = 0; j < 2; j++)
                {
                    R(a, 32 + j * 7, 3, 4, Item(i + j)); R(a, 31 + j * 7, 3, 1, Milk);
                }
            }
            R(x - 10, 29, 21, 1, Trim); R(x - 10, 36, 21, 1, Trim);
        }

        private void Toys(int x, int n)
        {
            Shelf(x, false);
            if (n % 2 == 0)
            {
                O(x - 5, 21, 3, 3, Amber); O(x + 5, 21, 3, 3, Amber);
                O(x, 25, 7, 6, Amber); O(x, 27, 4, 2, Milk);
                R(x - 4, 24, 2, 2, Ink); R(x + 3, 24, 2, 2, Ink); R(x, 26, 2, 1, Ink);
                O(x, 36, 6, 7, Item(n)); O(x - 6, 35, 3, 3, Amber); O(x + 6, 35, 3, 3, Amber);
                O(x - 4, 42, 3, 2, Amber); O(x + 4, 42, 3, 2, Amber);
            }
            else for (int i = 0; i < 3; i++)
            {
                int y = 24 + i * 9;
                R(x - 8, y - 4, 16, 3, Item(i + n)); R(x - 5, y - 7, 8, 4, Item(i + n));
                R(x - 4, y - 6, 6, 2, Ice); O(x - 5, y - 1, 2, 2, Ink); O(x + 5, y - 1, 2, 2, Ink);
                R(x - 10, y + 1, 21, 1, Trim);
            }
        }

        private void Devices(int x, int n)
        {
            if (id == "mobile-accessories")
            {
                Shelf(x, false);
                for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    int a = x - 9 + i * 7, y = 18 + j * 9;
                    R(a + 2, y - 1, 1, 2, Milk); R(a, y, 5, 7, Item(i + j + n));
                    R(a + 1, y + 1, 3, 5, Ink);
                    if (n == 1) R(a + 1, y + 1, 3, 3, Ice);
                    else R(a + 1, y + 1, 1, 1, Milk);
                }
                return;
            }
            if (id == "video-games" && n % 2 != 0) { Library(x, 1); return; }
            if (id == "electronics" && n % 2 == 0)
            {
                // Hi-fi speakers, receiver and paired tweeters flank the TV wall.
                R(x - 11, 42, 23, 7, Dark); R(x - 11, 42, 23, 2, Trim);
                for (int i = -1; i <= 1; i += 2)
                {
                    int cx = x + 6 * i;
                    R(cx - 5, 18, 11, 24, Ink); R(cx - 4, 19, 9, 21, "344058");
                    O(cx, 33, 4, 4, "0b172a"); O(cx, 33, 3, 3, "7385a0"); O(cx, 33, 2, 2, Ink);
                    O(cx, 24, 2, 2, "101829"); O(cx, 24, 1, 1, Trim);
                }
                R(x - 8, 39, 17, 4, "20253d"); R(x - 6, 40, 6, 1, Trim); R(x + 4, 40, 2, 2, Milk);
                return;
            }
            if (id == "computer-store" && n % 3 == 1)
            {
                // Vertical cases with two exposed cooling fans and a peripheral shelf.
                R(x - 11, 43, 23, 6, Dark); R(x - 11, 43, 23, 1, Ice);
                R(x - 9, 17, 18, 26, Ink); R(x - 8, 18, 10, 23, Dark);
                R(x + 4, 18, 4, 2, Trim); R(x + 4, 21, 4, 1, Milk);
                for (int j = 0; j < 2; j++)
                {
                    O(x - 3, 24 + j * 10, 4, 4, j == 0 ? Trim : "e089d7");
                    O(x - 3, 24 + j * 10, 3, 3, Ink); O(x - 3, 24 + j * 10, 1, 1, Ice);
                }
                R(x + 3, 26, 5, 1, "7f8e98"); R(x + 3, 28, 5, 1, "7f8e98");
                return;
            }
            int v = id == "computer-store" ? 22 : 17;
            R(x - 11, v, 23, 15, Ink); R(x - 10, v + 1, 21, 12, Dark);
            if (id == "video-games")
            {
                R(x - 2, v + 3, 5, 8, Trim);
                for (int i = 0; i < 4; i++) R(x - 6 + i, v + 7 - i, 13 - i * 2, 2, Trim);
                R(x, v + 4, 1, 2, Milk); R(x, v + 9, 1, 3, Amber);
            }
            else if (id == "computer-store")
            {
                R(x - 10, v + 1, 21, 2, "76a9cd");
                for (int i = 0; i < 4; i++)
                {
                    R(x - 9, v + 4 + 2 * i, 2, 1, Ice);
                    R(x - 6 + i % 2, v + 4 + 2 * i, i == 2 ? 9 : 5, 1, Item(i + n));
                }
                R(x + 4, v + 2, 6, 5, Trim); R(x + 5, v + 3, 4, 3, "379098");
            }
            else
            {
                O(x + 4, v + 5, 3, 3, Item(n + 1));
                for (int i = -10; i <= 10; i++)
                {
                    int h = 7 - Math.Abs(i + 3) / 2;
                    R(x + i, v + 13 - h, 1, h, Trim);
                }
                R(x - 9, v + 2, 6, 1, Ice);
            }
            R(x - 1, v + 15, 3, 4, Ink); R(x - 6, v + 18, 13, 1, Ink);
            R(x - 11, 41, 23, 2, Ice); R(x - 10, 43, 21, 6, Dark);
            R(x - 10, 43, 21, 1, Trim);
            if (id == "computer-store")
            {
                R(x - 10, 39, 15, 2, "293946"); R(x - 10, 39, 13, 1, "9bb0c9");
                R(x + 7, 30, 4, 11, Ink); R(x + 8, 33, 2, 1, Trim);
            }
            else
            {
                O(x, 38, 6, 2, Ink); R(x - 4, 37, 3, 1, Milk); R(x + 3, 37, 1, 1, Trim);
            }
        }

        private void Sport(int x, int n)
        {
            if (n % 2 == 1)
            {
                L(x - 8, 44, x + 2, 28, Ink); L(x - 7, 44, x + 3, 28, Amber);
                O(x + 4, 25, 7, 9, Trim); O(x + 4, 25, 5, 7, Dark);
                for (int j = -1; j <= 1; j++)
                {
                    R(x, 25 + j * 3, 9, 1, "8fb9ad"); R(x + 4 + j * 3, 20, 1, 11, "8fb9ad");
                }
            }
            else
            {
                Shelf(x, false);
                for (int i = 0; i < 2; i++)
                {
                    int y = 23 + i * 14;
                    O(x, y, 6, 6, i == 0 ? "f78737" : Milk);
                    R(x, y - 6, 1, 13, Ink); R(x - 6, y, 13, 1, Ink);
                    L(x - 5, y - 3, x + 3, y + 5, Ink);
                    R(x - 10, y + 7, 21, 1, Trim);
                }
            }
        }

        private void Records(int x, int n)
        {
            R(x - 10, 16, 21, 18, Item(n + 3)); O(x, 25, 8, 8, Ink); O(x, 25, 3, 3, Trim);
            R(x, 25, 1, 1, Milk); L(x + 3, 20, x + 5, 22, "6c6879");
            for (int i = 0; i < 4; i++)
            {
                R(x - 9 + 2 * i, 33 + i, 12, 10, Item(i + n)); R(x - 9 + 2 * i, 33 + i, 12, 1, Milk);
            }
            R(x - 11, 42, 23, 7, Dark); R(x - 11, 42, 23, 2, Trim);
        }

        private void Postcards(int x, int n)
        {
            // Local postcard rack. Art and lettering never enter demand calculations.
            var (code, sky, motif) = destination switch
            {
                "tokyo" => ("TYO", "db856b", 0), "osaka" => ("OSA", "c2628e", 1),
                "seoul" => ("SEL", "886fd0", 0), "dubai" => ("DXB", "d89b55", 2),
                "abu-dhabi" => ("AUH", "f7bc81", 3), "new-york" => ("NYC", "689fb8", 2),
                "shanghai" => ("SHA", "d66b80", 0), "hong-kong" => ("HKG", "489b90", 2),
                "beijing" => ("BJS", "d9924c", 1), "las-vegas" => ("LAS", "9360ab", 3),
                "san-francisco" => ("SFO", "768dbb", 4), "chicago" => ("CHI", "478bb2", 2),
                "hawaii" => ("HNL", "51c4bf", 5), _ => ("CITY", "6f96be", 2)
            };
            Shelf(x, false);
            R(x - 9, 17, 19, 17, sky); O(x + 5, 21, 3, 3, "ffe891");
            R(x - 9, 31, 19, 3, "3d759a"); R(x + 3, 32, 4, 1, Milk);
            switch (motif)
            {
                case 0:
                    L(x, 18, x - 4, 30, Ink); L(x, 18, x + 4, 30, Ink);
                    R(x - 3, 24, 7, 2, Milk); R(x - 2, 28, 5, 1, Ink);
                    break;
                case 1:
                    for (int i = 0; i < 3; i++)
                    {
                        R(x - 3, 20 + i * 4, 7, 3, "ba4133"); R(x - 5 - i, 20 + i * 4, 11 + i * 2, 1, Ink);
                    }
                    break;
                case 2:
                    R(x - 7, 23, 4, 8, Ink); R(x - 2, 20, 4, 11, Ink); R(x, 18, 1, 4, Ink);
                    R(x + 3, 26, 5, 5, Ink); R(x - 1, 22, 1, 6, Ice);
                    break;
                case 3: L(x - 7, 30, x, 20, Milk); L(x, 20, x + 8, 30, Ink); R(x - 7, 30, 16, 1, Ink); break;
                case 4:
                    R(x - 6, 20, 2, 11, "ad3624"); R(x + 5, 20, 2, 11, "ad3624");
                    R(x - 9, 28, 19, 1, Ink); L(x - 6, 20, x, 26, Milk); L(x, 26, x + 5, 20, Milk);
                    break;
                default:
                    L(x - 3, 31, x, 22, Wood); L(x, 22, x - 7, 20, "296545");
                    L(x, 22, x + 6, 24, "296545"); L(x, 22, x - 6, 25, "296545"); break;
            }
            if (n == 0) Sign(p, code, x, 37, Milk);
            else { Parcel(x - 9, 43, sky); Parcel(x + 1, 43, Amber); }
        }
    }
}
