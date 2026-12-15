using Godot;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    internal static Texture2D? DiningIcon(string id)
    {
        if (!DiningArt.Palettes.TryGetValue(id, out var palette)) return null;
        using var icon = new PixelArt(32, 32);
        icon.R(1, 1, 30, 30, palette.Dark);
        icon.R(2, 27, 28, 2, palette.Trim);
        DiningArt.Dish(icon, id, 16, 23, 2);
        return icon.Finish();
    }

    // One static cutaway per venue. The entrance, pass and table geometry are also
    // used for moving actors in the portrait and in the tower.
    private static partial class DiningArt
    {
        internal readonly record struct Finish(string Sign, string Dark, string Trim, string Wall, string Filling);
        internal static readonly Dictionary<string, Finish> Palettes = new()
        {
            ["rice-bowl-counter"] = new("BOWL", "a53f36", "ffb744", "c67641", "de762e"),
            ["sandwich-deli"] = new("DELI", "1d6762", "ffc857", "94af95", "ebaf60"),
            ["noodle-bar"] = new("NOODLE", "953936", "ffa84b", "99604b", "eec66c"),
            ["burger-grill"] = new("GRILL", "c82f35", "f9b836", "c7a58d", "e89333"),
            ["dumpling-kitchen"] = new("DUMPLING", "a64b24", "f6ca6f", "ad8462", "f5dbad"),
            ["taco-counter"] = new("TACO", "0c7861", "f3cc4e", "e3914c", "f5be4e"),
            ["family-diner"] = new("DINER", "227988", "fb7973", "b5d8ce", "df6540"),
            ["pizza-kitchen"] = new("PIZZA", "b73032", "f8ba55", "a45a3d", "f1b645"),
            ["curry-house"] = new("CURRY", "ad4624", "f8a81b", "ce8254", "eca328"),
            ["pasta-trattoria"] = new("PASTA", "345c43", "e4a357", "b66544", "fbd07c"),
            ["tower-canteen"] = new("CANTEEN", "2b5665", "f4a63a", "82a2a3", "e79945"),
            ["conveyor-sushi"] = new("SUSHI", "283955", "f76a46", "a67854", "f36e56"),
            ["korean-barbecue"] = new("BBQ", "742d33", "eb6d39", "63494a", "d46d47"),
            ["hot-pot-restaurant"] = new("HOT POT", "9d2529", "f9a349", "875345", "f56243"),
            ["levantine-mezze-house"] = new("MEZZE", "237b86", "f8ad63", "a99e84", "d9975a"),
            ["garden-bistro"] = new("BISTRO", "356346", "a7d95f", "8db190", "8ec452"),
            ["seafood-grill"] = new("SEAFOOD", "143d5f", "51cdd5", "638b9e", "f38d65"),
            ["steakhouse"] = new("STEAK", "542427", "c27843", "754434", "b95439"),
            ["skyline-brasserie"] = new("BRASSERIE", "20394c", "efbd6e", "5e7285", "c97844"),
            ["chefs-tasting-room"] = new("CHEF", "272032", "f7d397", "654459", "eb947d"),
            ["espresso-kiosk"] = new("ESPRESSO", "412933", "e5a251", "aa7057", "a86036"),
            ["juice-and-smoothie-bar"] = new("JUICE", "1e866f", "fff060", "f2a341", "ffac2e"),
            ["bubble-tea-shop"] = new("BOBA", "783c7e", "fb96b5", "a780ac", "f7af83"),
            ["matcha-stand"] = new("MATCHA", "32573d", "abce67", "97a077", "9ccf69"),
            ["breakfast-cafe"] = new("BREAKFAST", "2b7890", "ffd24a", "c7b184", "ffc548"),
            ["neighbourhood-coffee-shop"] = new("COFFEE", "156759", "f3c07d", "a98265", "bd7546"),
            ["pour-over-coffee-house"] = new("POUR OVER", "394052", "e59e54", "836550", "9d553e"),
            ["afternoon-tea-lounge"] = new("TEA", "53476b", "edb690", "a5879c", "e7a359"),
            ["crepe-cafe"] = new("CREPES", "843451", "ff9978", "cc856d", "ffce89"),
            ["gelato-parlour"] = new("GELATO", "128983", "f89aac", "8ccac8", "e88fa6"),
            ["patisserie-cafe"] = new("PATISSERIE", "97526c", "f7ada6", "d4999c", "fbb47c"),
            ["parfait-and-dessert-lounge"] = new("PARFAIT", "602f68", "ea80b5", "885e92", "f776a4"),
        };

        internal const string Ink = "281f30", White = "fff4d9", Gold = "ffbe57", Steel = "97babc";
        internal const int FirstTable = 66;
        internal static int Tables(int width) => (width - 53) / 26;
        internal static int Center(int width, int table) =>
            FirstTable + table * (width - 19 - FirstTable) / (Tables(width) - 1);

        internal static (int X, int Inset, bool Left) Place(int width, int seat)
        {
            int pair = seat / 2;
            int depth = pair / Tables(width);
            int center = Center(width, pair % Tables(width));
            bool left = seat % 2 == 1;
            return (center + (left ? 8 : -8) + (depth % 2 == 0 ? 0 : 3), 8 + depth*6, left);
        }

        public static void Paint(PixelArt p, string id, string mode)
        {
            var f = Palettes[id];
            int w = p.Width, b = p.Height - 3;
            bool pickup = mode == "Pickup";
            bool rail = mode == "Counter";
            bool elegant = id is "afternoon-tea-lounge" or "chefs-tasting-room" or "skyline-brasserie" or "steakhouse";
            // Glazed door occupies the first bay. All freestanding pieces start behind it.
            p.R(0, 0, w, p.Height, f.Wall);
            p.R(0, b - 11, w, 3, f.Dark);
            p.R(0, b - 8, w, 12, elegant ? "553a3d" : "9f674a");
            for (int i = 3; i < w; i += 13) p.Line(i, b - 8, i - 4, b + 2, "644343");
            p.R(0, b, w, 1, "d99b69");
            p.R(2, 10, 18, 41, Ink);
            p.R(4, 12, 14, 38, "47687a");
            p.R(5, 14, 12, 5, "a7d7e5");
            p.R(5, 21, 12, 26, "688fa4");
            for (int j = 0; j < 3; j++) p.Line(6, 32 + 3*j, 15, 23 + 3*j, "a3c9cf");
            p.R(5, 31, 2, 7, Gold); p.R(3, 51, 17, 1, f.Trim);
            for (int t = 0; t < Tables(w); t++)
            {
                int cx = Center(w, t);
                if (id == "family-diner")
                {
                    for (int k = 0; k < 6; k++) p.R(cx - 12 + k*4, 34, 4, 6, k%2 == 0 ? Ink : White);
                }
                if (pickup || id is "korean-barbecue" or "tower-canteen" or "patisserie-cafe" ||
                    elegant && t % 2 == 0 && id != "skyline-brasserie")
                {
                    p.R(cx - 11, 13, 23, 22, f.Dark);
                    p.R(cx - 10, 14, 21, 20, Ink);
                    if (pickup && t == 0 || id is "tower-canteen" or "korean-barbecue")
                    {
                        for (int i = 0; i < 4; i++)
                        {
                            p.R(cx - 8, 17 + 4*i, 9 + (i*7)%4, 1, i==0 ? f.Trim : White);
                            p.R(cx + 5, 17 + 4*i, 3, 1, Gold);
                        }
                    }
                    else
                    {
                        for (int j = 0; j < 2; j++)
                        {
                            for (int k = 0; k < 4; k++)
                            {
                                int tx = cx - 8 + k*4, ty = 22 + j*9;
                                string tone = k == 1 ? Gold : (k + j)%2 == 0 ? f.Trim : "7bb8a4";
                                p.R(tx, ty - 4, 3, 5, tone); p.R(tx+1, ty-6, 1, 2, tone);
                                p.R(tx, ty-3, 2, 1, White);
                            }
                            p.R(cx-10, 23 + j*9, 21, 1, "cf875b");
                        }
                    }
                }
                else Window(p, cx - 11, 13, 22, 23);
                if (id is "matcha-stand" or "noodle-bar" or "conveyor-sushi" or "hot-pot-restaurant")
                {
                    for (int a=-12; a<11; a+=8)
                    {
                        p.R(cx+a, 9, 7, 9, f.Dark);
                        p.R(cx+a+3, 12, 1, 4, White);
                        p.R(cx+a+2, 13, 3, 1, White);
                    }
                }
                else if (id is "garden-bistro" or "neighbourhood-coffee-shop" or "juice-and-smoothie-bar")
                {
                    p.R(cx-12, 13, 25, 2, "684532");
                    for(int i = 0; i < 8; i++)
                    {
                        p.Oval(cx-11+3*i, 14+i%3, 2, 2, i%2==0 ? "427441" : "a6d35c");
                        p.R(cx-10+3*i, 15, 1, 3+i%5, i%2 == 0 ? "629250" : "80ab52");
                    }
                }
                else if (id is "korean-barbecue" or "hot-pot-restaurant")
                {
                    p.R(cx-2, 10, 5, 14, "535153"); p.R(cx, 10, 2, 14, Steel);
                    p.R(cx-5, 24, 11, 3, Ink); p.R(cx-4, 25, 9, 1, Gold);
                }
                else if (!pickup && (t % 2 == 1 || elegant)) Pendant(p,cx,9,elegant ? 7 : 5);
                if (!pickup) Table(p, id, f, cx, b, rail);
            }
            if (pickup)
            {
                p.R(50, b-15, w-52, 14, f.Dark);
                p.R(50, b-16, w-52, 3, f.Trim);
                for (int j=0; j<3; j++)
                {
                    int tx = 60 + 10*j;
                    p.R(tx, b-21-j, 6, 5+j, White); p.R(tx-1,b-21-j,8,2,f.Dark);
                    p.R(tx,b-18,6,1,f.Trim);
                }
                Plant(p,w-10,b);
                ShopArt.Sign(p,"PICK UP",w-27,b-10,White);
            }
            int station = 22;
            p.R(station, 10, 31, 37, f.Dark);
            for (int j=0; j<6; j++)
                for (int i=0; i<5; i++)
                    p.R(station+1+i*6, 11+4*j, 5, 3, (i+j)%3 == 0 ? "ae7d64" : f.Wall);
            p.R(station, 14, 31, 2, Ink);
            p.R(station+1, 15, 29, 1, White);
            p.Glow(station+15,19,17,8,Gold);
            p.R(station-1,b-17,33,17,Ink);
            p.R(station,b-16,31,14,f.Dark);
            for(int i=1;i<31;i+=4) p.R(station+i,b-13,1,11,f.Wall);
            p.R(station-1,b-18,33,3,White); p.R(station,b-16,31,2,f.Trim);
            Equipment(p,id,station+1,b-18);
            p.R(0,0,w,11,Ink); p.R(1,2,w-2,8,f.Dark);
            p.R(1,10,w-2,1,f.Trim);
            int half = f.Sign.Length*2+5;
            for (int i=5;i<w/2-half;i+=8)
            {
                p.R(i,5,4,2,f.Trim); p.R(w-i-4,5,4,2,f.Trim);
            }
            ShopArt.Sign(p,f.Sign,w/2,4,White);
        }

        private static void Table(PixelArt p, string id, Finish f, int x, int b, bool rail)
        {
            if (id is "family-diner" or "steakhouse" or "parfait-and-dessert-lounge" or "korean-barbecue")
            {
                p.R(x-12,b-18,25,15,Ink); p.R(x-11,b-17,23,13,f.Dark);
                for(int i=-10;i<11;i+=4) p.R(x+i,b-16,2,9,f.Trim);
            }
            for (int dx=-8; dx<9; dx+=16)
            {
                p.R(x+dx-1,b-7,2,7,Ink); p.R(x+dx-3,b-1,6,1,Ink);
                p.R(x+dx-4,b-8,8,3,f.Dark); p.R(x+dx-4,b-9,8,2,f.Trim);
                if (!rail) p.R(x+dx+(dx<0?-4:2),b-15,2,10,f.Dark);
            }
            p.R(x-1,b-12,3,12,Ink); p.R(x-4,b-1,9,1,Ink);
            p.R(x-8,b-13,17,3,f.Dark); p.R(x-8,b-14,17,2,White);
            if (rail)
            {
                p.R(x-14,b-15,29,4,f.Dark);
                p.R(x-14,b-15,29,1,Steel);
                p.R(x-14,b-12,29,1,f.Trim);
            }
            if (id is "korean-barbecue" or "hot-pot-restaurant")
            {
                p.R(x-5,b-16,11,3,Ink); p.R(x-4,b-16,9,1,Steel);
                if (id == "hot-pot-restaurant") p.R(x-4,b-20,9,5,"686472");
            }
            else if (id is "afternoon-tea-lounge" or "chefs-tasting-room" or "skyline-brasserie")
            {
                p.R(x-6,b-14,13,7,White); p.R(x,b-19,1,5,Gold);
                p.R(x-1,b-20,3,2,White); p.Glow(x,b-20,8,9,Gold);
            }
            else
            {
                p.R(x-4,b-16,3,2,White); p.R(x+2,b-18,2,4,f.Trim); p.R(x+2,b-19,2,1,Ink);
            }
        }
    }
}
