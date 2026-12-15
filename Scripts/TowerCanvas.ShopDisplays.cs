namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private sealed partial class ShopArt
    {
        private void Apparel(int x, int n)
        {
            bool couture = id == "designer-fashion", small = id == "childrens-clothing";
            if (n == 0 || couture && n == 2)
            {
                // A headless display form on a brass pedestal.
                R(x - 9, 47, 19, 2, Dark); R(x, 19, 1, 28, Wood);
                R(x - 2, 20, 5, 5, "efc796");
                string fabric = couture ? n == 0 ? Dark : "91314b" : small ? "f17c9e" : "386b9e";
                R(x - 6, 23, 13, 4, fabric); R(x - 4, 24, 9, 10, fabric);
                L(x - 3, 23, x, 26, Milk); L(x + 3, 23, x, 26, Milk);
                for (int i = 0; i < (small ? 5 : 10); i++)
                    R(x - 4 - i / 2, 31 + i, 9 + i, 1, fabric);
                R(x - 4, 30, 9, 1, Trim); R(x - 1, 30, 3, 1, Amber);
                R(x - 3, 26, 1, 4, Trim); L(x - 3, 31, x - 5, small ? 35 : 40, Trim);
                return;
            }
            if (n == 3 && !couture)
            {
                O(x, 26, 9, 11, Wood); O(x, 26, 8, 10, "95bcce"); L(x - 6, 28, x + 3, 19, Ice);
                R(x - 11, 42, 23, 6, Dark);
                for (int j = 0; j < 3; j++)
                {
                    R(x - 9 + j, 40 - j * 2, 18 - 2 * j, 2, Item(j + 1));
                    R(x - 7 + j, 40 - j * 2, 7, 1, Milk);
                }
                return;
            }
            R(x - 11, 17, 23, 2, Wood);
            int items = couture ? 2 : small ? 4 : 3;
            for (int j = 0; j < items; j++)
            {
                int a = x - 10 + (j * 2 + 1) * 10 / items;
                string fabric = couture ? j == 0 ? "712f49" : "f2d5a4" : Item(n * 2 + j);
                R(a, 18, 1, 4, Ink); L(a - 3, 23, a, 21, Milk); L(a + 3, 23, a, 21, Milk);
                R(a - 3, 23, 7, 4, fabric); R(a - 2, 24, 5, small ? 7 : couture ? 16 : 12, fabric);
                R(a - 2, 23, 2, 1, Milk); R(a - 2, 26, 1, 4, "ffddb0");
            }
            R(x - 10, 44, 21, 2, Dark); R(x - 9, 44, 19, 1, Trim);
            if (small) for (int j = 0; j < 3; j++) Parcel(x - 9 + 5 * j, 44, Item(j + n));
        }

        private void Suitcase(int x, int y, int width, int height, string tint)
        {
            int a = x - width / 2, top = y - height;
            R(x - 2, top - 3, 5, 1, Ink); R(x - 2, top - 2, 1, 2, Ink); R(x + 2, top - 2, 1, 2, Ink);
            R(a, top, width, height, Ink); R(a + 1, top + 1, width - 2, height - 2, tint);
            R(a + 1, top + 1, width - 2, 1, Milk); R(a + 2, top + 1, 1, height - 2, Trim);
            R(a + width - 3, top + 3, 1, height - 4, Dark);
            R(a + 1, y, 2, 1, Ink); R(a + width - 3, y, 2, 1, Ink);
        }

        private void Showroom()
        {
            for (int i = 0; i < 4; i++)
            {
                int x = 25 + i * 65;
                R(x, 13, 2, 34, Wood);
                if (i % 2 == 0) Window(p, x + 7, 15, 24, 22);
                else ArtPrint(p, x + 22, 16, 25, 16);
                Pendant(p, x + 49, 13, 6);
                R(x + 7, 47, 50, 4, i < 2 ? "bb694a" : "6c857b");
                R(x + 10, 48, 44, 2, "f2c07f");
                if (i == 1) Bed(p, x + 5, 49, 41, "64858f", "b7dace");
                else if (i == 2)
                {
                    for (int cx = x + 2; cx < x + 61; cx += 48)
                    {
                        R(cx, 28, 8, 11, Wood); R(cx, 37, 12, 4, Trim);
                        R(cx + 1, 41, 2, 8, Wood); R(cx + 9, 41, 2, 8, Wood);
                    }
                    R(x + 11, 35, 40, 4, Wood); R(x + 12, 35, 38, 1, Milk);
                    R(x + 16, 38, 3, 11, Wood); R(x + 44, 38, 3, 11, Wood);
                    O(x + 30, 32, 4, 2, "d59257");
                }
                else
                {
                    Sofa(p, x + 6, 49, 38, i == 0 ? "3b6066" : "85536a", i == 0 ? "8baeb0" : "cc938d");
                    R(x + 12, 35, 7, 6, Milk); R(x + 29, 34, 8, 7, Trim);
                    Plant(p, x + 54, 49);
                }
            }
        }

        private void Nursery(int x, int n)
        {
            R(x - 11, 40, 23, 8, Wood); R(x - 11, 40, 23, 2, Trim);
            R(x - 9, 43, 18, 3, Dark);
            if (id == "plant-shop")
            {
                if (n == 0 || n == 3) { Plant(p, x, 41); Plant(p, x + 4, 49); }
                else
                {
                    for (int i = 0; i < 3; i++)
                    {
                        int a = x - 7 + i * 7;
                        R(a - 2, 34, 5, 6, "a24737"); R(a - 3, 34, 7, 2, "eea35c");
                        O(a, 31, 2, 4, "477453"); O(a - 1, 31, 1, 2, "8fba67");
                        R(a - 2, 29, 2, 2, "fe876f");
                    }
                    R(x - 10, 23, 21, 2, Wood);
                    for (int i = 0; i < 3; i++) R(x - 9 + i * 7, 18, 5, 5, i % 2 == 0 ? "ce7849" : Milk);
                }
            }
            else
            {
                for (int i = 0; i < 2; i++)
                {
                    int a = x - 5 + i * 10;
                    for (int j = -2; j <= 2; j++)
                    {
                        int top = 21 + (i * 3 + j * 5 + 13 + n * 2) % 7;
                        L(a, 38, a + 2 * j, top, "3d6c47"); O(a + j, 30 + j, 2, 1, "629349");
                        O(a + j * 2, top, 2, 2, Item(i * 3 + n * 2 + (j + 2) % 2));
                        R(a + j * 2, top, 1, 1, Milk);
                    }
                    R(a - 4, 33, 8, 2, Ice); R(a - 3, 35, 6, 5, "6c8890");
                    R(a - 2, 35, 1, 5, Ice);
                }
            }
        }

        private void Showcase(int x, int n)
        {
            bool watches = id == "watch-boutique";
            R(x - 11, 15, 23, 31, Ink); R(x - 10, 16, 21, 28, Dark);
            R(x - 7, 17, 15, 1, Trim);
            if (watches)
            {
                R(x - 3, 18, 7, 18, n == 0 ? "985738" : "8d9198");
                O(x, 27, 7, 7, Trim); O(x, 27, 6, 6, Ink);
                R(x, 22, 1, 2, Milk); R(x, 31, 1, 2, Milk); R(x - 5, 27, 2, 1, Milk); R(x + 4, 27, 2, 1, Milk);
                L(x, 27, x - 3, 24, Milk); L(x, 27, x + 4, 25, Amber);
            }
            else
            {
                R(x - 4, 20, 9, 13, Ink); R(x - 7, 23, 15, 6, Ink);
                string metal = n % 2 == 1 ? Ice : Trim;
                L(x - 5, 22, x, 29, metal); L(x + 5, 22, x, 29, metal);
                O(x, 29, 1, 2, Item(n + 2)); R(x, 28, 1, 1, Milk);
                R(x - 6, 33, 13, 2, Trim);
            }
            R(x - 11, 37, 23, 1, Ice); R(x - 11, 38, 23, 6, "416277");
            for (int i = 0; i < 3; i++)
            {
                int a = x - 7 + i * 7;
                R(a - 2, 42, 5, 2, Ink); O(a, 41, 1, 1, Trim); R(a, 40, 1, 1, Milk);
            }
            L(x - 5, 43, x, 38, Ice);
            R(x - 11, 44, 23, 5, Ink); R(x - 11, 44, 23, 1, Trim);
        }
    }
}
