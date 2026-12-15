namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private sealed partial class ShopArt
    {
        private void Display(int x, int n, int count)
        {
            switch (id)
            {
                case "shop":
                    Pantry(x, n, n == 1);
                    break;
                case "supermarket":
                    if (n == count - 1) Checkout(x - 13);
                    else if (n % 4 == 0) Produce(x, n);
                    else Pantry(x, n, n % 4 == 2);
                    break;
                case "household-essentials":
                case "discount-variety":
                case "bath-body":
                case "pet-supplies":
                case "stationery":
                case "gourmet-gifts":
                    Pantry(x, n, false);
                    break;
                case "bakery-shop": Bakery(x, n); break;
                case "clothing-store":
                case "childrens-clothing":
                case "designer-fashion":
                    Apparel(x, n);
                    break;
                case "shoe-store":
                    Shelf(x, false);
                    for (int j = 0; j < 3; j++)
                    for (int i = 0; i < 2; i++)
                    {
                        int a = x - 9 + i * 10, y = 22 + j * 9;
                        R(a, y - 4, 4, 4, Item(n + j)); R(a, y - 2, 8, 2, Item(n + j));
                        R(a, y, 8, 1, Milk); R(a + 3, y - 3, 2, 1, Milk);
                        R(a, y + 1, 9, 1, Wood);
                    }
                    if (n == 1) Sofa(p, x - 11, b, 22, "864133", "d8835d");
                    break;
                case "bags-luggage":
                    Shelf(x, false);
                    Suitcase(x - 6, 31, 8, 9, Item(n * 2 + 1)); Suitcase(x + 4, 31, 9, 8, "ad7552");
                    R(x - 10, 32, 21, 2, Wood);
                    Suitcase(x - 4, 48, 11, 12, Item(n + 4)); Suitcase(x + 5, 49, 8, 9, Item(n));
                    break;
                case "home-textiles":
                    Shelf(x, false);
                    if (n == 0)
                    {
                        for (int i = 0; i < 6; i++)
                        {
                            R(x - 9 + i * 3, 17, 3, 30 - i % 3, Item(i + 2));
                            R(x - 9 + i * 3, 17, 1, 30 - i % 3, "ffdab3");
                        }
                        R(x - 10, 16, 21, 2, Wood);
                    }
                    else for (int row = 0; row < 3; row++)
                    {
                        int y = 24 + row * 10;
                        for (int i = 0; i < 3; i++)
                        {
                            int a = x - 9 + i, v = y - i * 3;
                            R(a, v - 2, 18 - 2 * i, 3, Item(n + row + i));
                            R(a + 1, v - 2, 14 - 2 * i, 1, Milk); R(a + 13 - i, v - 1, 2, 2, Wood);
                        }
                        R(x - 10, y + 1, 21, 1, Wood);
                    }
                    break;
                case "kitchenware": Cookware(x, n); break;
                case "cosmetics": Beauty(x, n); break;
                case "plant-shop":
                case "florist":
                    Nursery(x, n);
                    break;
                case "bookshop": Library(x, n); break;
                case "art-craft": Crafts(x, n); break;
                case "toy-shop": Toys(x, n); break;
                case "electronics":
                case "mobile-accessories":
                case "video-games":
                case "computer-store":
                    Devices(x, n);
                    break;
                case "sporting-goods": Sport(x, n); break;
                case "souvenir-shop": Postcards(x, n); break;
                case "music-records": Records(x, n); break;
                case "jewelry-store":
                case "watch-boutique":
                    Showcase(x, n);
                    break;
            }
        }

        // All displays sit against the back wall. A continuous foreground aisle
        // remains clear at y = 50..53 even on the compact four-bay footprint.
        private void Shelf(int x, bool cool)
        {
            R(x - 11, 15, 23, 33, Ink); R(x - 10, 16, 21, 29, cool ? "336582" : Dark);
            R(x - 11, 15, 1, 32, cool ? Ice : Trim);
            R(x - 10, 45, 21, 2, cool ? "8fbace" : Wood);
            R(x - 10, 16, 21, 1, cool ? Ice : Trim);
        }

        private void Pantry(int x, int n, bool cool)
        {
            Shelf(x, cool);
            for (int r = 0; r < 3; r++)
            {
                int y = 25 + r * 9;
                R(x - 10, y, 21, 2, Wood); R(x - 10, y, 21, 1, cool ? Ice : Milk);
                R(x - 7, y, 3, 2, Amber); R(x + 3, y, 3, 2, Milk);
                for (int i = 0; i < 4; i++)
                {
                    int a = x - 9 + 5 * i;
                    string color = Item((n + r) * 2 + i / 2);
                    if (id == "household-essentials" && (n + r) % 2 == 0)
                    {
                        R(a, y - 6, 4, 6, "bbdbdd"); R(a, y - 6, 4, 2, Milk);
                        R(a + 1, y - 6, 2, 1, "658699"); R(a, y - 2, 4, 1, Trim);
                    }
                    else if (id == "pet-supplies")
                    {
                        R(a, y - 6, 4, 6, color); R(a, y - 6, 4, 1, Milk);
                        R(a + 1, y - 3, 2, 2, Milk); R(a, y - 4, 1, 1, Milk); R(a + 3, y - 4, 1, 1, Milk);
                    }
                    else if (id == "stationery")
                    {
                        if (r == 1)
                        {
                            R(a, y - 6, 5, 6, color); R(a, y - 6, 1, 6, Ink);
                            R(a + 2, y - 5, 2, 2, Milk);
                        }
                        else
                        {
                            L(a, y - 7, a + 1, y - 2, Item(i + 1));
                            R(a + 2, y - 6, 1, 4, Amber); R(a + 3, y - 7, 1, 4, color);
                            R(a, y - 3, 4, 3, Milk); R(a, y - 2, 4, 1, color);
                        }
                    }
                    else if (id == "gourmet-gifts")
                    {
                        if (i % 2 == 0) Parcel(a, y, i == 0 ? Trim : color);
                    }
                    else if (id == "bath-body" && r == 1)
                    {
                        for (int j = 1; j <= 3; j++)
                        { R(a, y - j * 2, 4, 2, Item(i + j)); R(a, y - j * 2, 3, 1, Milk); }
                    }
                    else
                    {
                        int h = 4 + (i + n + r) % 2;
                        R(a, y - h, 4, h, color); R(a, y - h, 1, h - 1, Milk);
                        R(a + 1, y - 3, 3, 1, Milk);
                        if (cool || r % 2 == 0 || id == "bath-body") R(a + 1, y - h - 2, 2, 2, cool ? Ice : Milk);
                    }
                }
            }
            if (cool)
            {
                R(x, 16, 1, 29, "89b4c0"); R(x + 1, 26, 1, 9, Milk);
                L(x - 9, 29, x - 2, 21, Ice); L(x + 3, 41, x + 9, 35, Ice);
            }
            if (id == "discount-variety" && n % 2 == 0)
            {
                for (int i = 0; i < 7; i++) O(x - 9 + i * 3, 39 + i % 3, 2, 2, Item(i + n));
                R(x - 11, 41, 23, 9, Dark); R(x - 11, 41, 23, 2, Trim);
                R(x - 9, 44, 19, 5, Amber); Sign(p, "SALE", x, 44, Dark);
            }
            if (id == "pet-supplies" && n == 1)
            {
                O(x, 45, 11, 4, Ink); O(x, 44, 11, 4, Trim); O(x, 43, 9, 2, "c28046");
                O(x + 4, 40, 3, 3, "e66e49"); R(x + 3, 38, 2, 1, Milk);
            }
        }

        private void Parcel(int x, int y, string color)
        {
            R(x, y - 6, 9, 6, color); R(x, y - 6, 9, 1, Milk);
            R(x + 4, y - 6, 1, 6, Milk); R(x + 2, y - 7, 5, 1, Amber);
            R(x + 1, y - 5, 2, 4, "a14c3a");
        }

        private void Produce(int x, int n)
        {
            Shelf(x, false);
            for (int j = 0; j < 3; j++)
            {
                int y = 24 + j * 10;
                string fruit = ((n + j) % 3) switch { 0 => "dc453a", 1 => "91c235", _ => "ffad36" };
                for (int i = 0; i < 5; i++)
                {
                    int a = x - 8 + i * 4;
                    O(a, y - 2 - i % 2, 2, 2, fruit);
                    R(a - 1, y - 3 - i % 2, 1, 1, Milk); R(a, y - 5 - i % 2, 2, 1, "47703c");
                }
                R(x - 10, y, 21, 3, "b56a35"); R(x - 10, y, 21, 1, Amber); R(x - 3, y, 6, 2, Milk);
            }
        }

        private void Bakery(int x, int n)
        {
            R(x - 11, 17, 23, 30, "754233");
            R(x - 10, 18, 21, 25, "ad6c42");
            for (int j = 0; j < 3; j++)
            {
                int y = 25 + j * 9;
                for (int i = 0; i < 2; i++)
                {
                    int a = x - 5 + i * 10;
                    O(a, y - 2, 4, 2, "c46c31"); O(a, y - 3, 4, 2, "ffbe57");
                    if ((j + n) % 2 == 0)
                    {
                        L(a - 2, y - 3, a - 1, y - 5, Milk); L(a + 1, y - 3, a + 2, y - 5, Milk);
                    }
                    else
                    {
                        O(a, y - 3, 2, 1, "995537"); R(a - 4, y - 4, 3, 1, "ffdd94");
                    }
                }
                R(x - 10, y, 21, 2, Wood); R(x - 10, y, 21, 1, Milk);
            }
            R(x - 11, 32, 23, 1, Ice); L(x - 9, 40, x - 3, 34, Ice);
            R(x - 11, 45, 23, 4, Dark); R(x - 11, 45, 23, 1, Trim);
        }

        private void Cookware(int x, int n)
        {
            R(x - 11, 17, 23, 2, Dark);
            for (int i = 0; i < 3; i++)
            {
                int cx = x - 7 + i * 7;
                R(cx, 17, 1, 7, Ink); O(cx, 25, 3, 3, Dark);
                O(cx, 25, 2, 2, (i + n) % 2 == 0 ? "79939b" : Trim);
                R(cx - 2, 24, 2, 1, Milk);
            }
            for (int i = 0; i < 2; i++)
            {
                int y = 37 + i * 9;
                R(x - 11, y, 23, 2, Wood);
                R(x - 8, y - 5, 16, 5, Dark); R(x - 7, y - 5, 12, 4, Item(i + n));
                R(x - 7, y - 5, 2, 4, Ice); R(x - 10, y - 4, 20, 1, Dark);
                R(x - 8, y - 6, 16, 1, Milk); R(x - 2, y - 7, 4, 1, Dark);
            }
        }

        private void Beauty(int x, int n)
        {
            if (n == 0)
            {
                O(x, 26, 10, 11, Dark); O(x, 26, 8, 10, Milk); O(x, 26, 7, 9, "92bfce");
                L(x - 5, 30, x + 4, 21, Ice); L(x - 1, 29, x + 4, 24, Ice);
            }
            else
            {
                R(x - 11, 16, 23, 22, Milk); R(x - 10, 17, 21, 20, "d27a87");
                for (int i = 0; i < 4; i++)
                {
                    R(x - 9 + i * 5, 20 + i, 4, 13 - i, Dark);
                    R(x - 8 + i * 5, 18 + i, 2, 6, Item(i)); R(x - 9 + i * 5, 24 + i, 4, 1, Amber);
                }
            }
            R(x - 11, 41, 23, 8, Dark); R(x - 11, 41, 23, 2, Milk);
            for (int i = 0; i < 5; i++)
            {
                R(x - 9 + 4 * i, 37, 3, 4, Item(i + n)); R(x - 8 + 4 * i, 35, 1, 3, Ink);
                R(x - 9 + 4 * i, 38, 1, 2, Milk);
            }
        }
    }
}
