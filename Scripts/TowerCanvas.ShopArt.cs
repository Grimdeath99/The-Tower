using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // One cached cutaway per shop style, never one node per item. The merchandise
    // and its light pools are paint only. Active tills are a separate live layer.
    private sealed partial class ShopArt
    {
        private readonly record struct Finish(string Sign, string Enamel, string Accent, string Wall, string Floor);
        private const string Ink = "282131", Wood = "7c4737", Amber = "ffc266", Milk = "fff4d7", Ice = "c5f9ff";
        private static readonly string[] Stock = ["f66552", "ffbc53", "6ecf95", "71bae1", "cb83be", "f7e1b5", "96a7ec", "6cd3c4"];
        private readonly PixelArt p;
        private readonly int w, b, style;
        private readonly string id, destination;
        private readonly Finish paint;
        private string Dark => paint.Enamel;
        private string Trim => paint.Accent;

        public ShopArt(PixelArt pixels, string definition, int variant, string city)
        {
            p = pixels;
            w = p.Width;
            b = p.Height - 3;
            id = definition;
            style = variant;
            destination = city;
            paint = FinishFor(id);
        }

        private static Finish FinishFor(string id) => id switch
        {
            "shop" => new("CORNER", "982921", "ff874a", "bd784e", "efc589"),
            "supermarket" => new("FRESH MARKET", "20543d", "9cca45", "98b2a1", "e4d8b8"),
            "household-essentials" => new("HOUSEHOLD", "135b74", "71dae8", "a9c5c6", "d3d5c3"),
            "discount-variety" => new("BARGAINS", "b22f33", "ffce37", "bd7e49", "e5b973"),
            "bakery-shop" => new("BAKERY", "762c2b", "ed975a", "cf9660", "b6764f"),
            "clothing-store" => new("CLOTHING", "224468", "8bb7e3", "b9adb0", "dbb394"),
            "shoe-store" => new("SHOES", "85342a", "ff9454", "ae7556", "e9c49b"),
            "childrens-clothing" => new("LITTLE THREADS", "89548b", "f09fc1", "d2abc7", "f7d388"),
            "bags-luggage" => new("LUGGAGE", "30394b", "d8a464", "947a71", "b8a595"),
            "cosmetics" => new("COSMETICS", "6f2848", "ff9eae", "d59796", "f5cdbe"),
            "bath-body" => new("BATH", "2e665f", "8bc7ad", "bfcab8", "e5c7a6"),
            "home-textiles" => new("LINENS", "505381", "d0bada", "ba9889", "eed4b3"),
            "kitchenware" => new("KITCHEN", "3e454f", "e48e51", "c79c71", "adc3bd"),
            "furniture-showroom" => new("FURNITURE", "754e36", "d6af7c", "a0b1aa", "c79066"),
            "plant-shop" => new("GREENHOUSE", "175245", "83c370", "9eb6ac", "c59165"),
            "bookshop" => new("BOOKS", "64302f", "e8ac63", "945746", "c88e54"),
            "stationery" => new("STATIONERY", "285e73", "9ed4d3", "a4b8ad", "d4ae7f"),
            "art-craft" => new("ART SUPPLY", "934045", "e8af50", "b9916e", "c8b791"),
            "toy-shop" => new("TOYS", "2256a0", "ffd052", "93bddd", "e9a95e"),
            "electronics" => new("ELECTRONICS", "24396d", "5ae6ed", "547aa7", "8399af"),
            "mobile-accessories" => new("MOBILE", "11716e", "83edcf", "639d9f", "b7d2cb"),
            "video-games" => new("GAMES", "312053", "fb76c6", "605394", "766294"),
            "sporting-goods" => new("SPORT", "1a3444", "b0e945", "567b89", "c4916c"),
            "computer-store" => new("COMPUTERS", "284a66", "76c2fb", "859cae", "b7cacc"),
            "souvenir-shop" => new("SOUVENIRS", "315383", "f3b154", "bd916a", "d7a15d"),
            "florist" => new("FLOWERS", "8f394f", "ffa7ac", "ac8b78", "dbbf94"),
            "pet-supplies" => new("PET SUPPLIES", "437764", "f6c65e", "c3ab87", "e6ceaa"),
            "music-records" => new("VINYL", "4f2c56", "cc86af", "734e5f", "b78564"),
            "jewelry-store" => new("JEWELRY", "23444b", "ffe3a4", "4c7475", "bc9e7a"),
            "watch-boutique" => new("WATCHES", "282946", "daa457", "65565b", "a88975"),
            "designer-fashion" => new("COUTURE", "392739", "e7c698", "a08983", "c9ae92"),
            "gourmet-gifts" => new("GOURMET", "53263a", "f7c878", "956859", "c99a6e"),
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Missing shop artwork.")
        };

        public static string FasciaFor(string id) => FinishFor(id).Enamel;
        private void R(int x, int y, int width, int height, string color) => p.R(x, y, width, height, color);
        private void L(int x, int y, int toX, int toY, string color) => p.Line(x, y, toX, toY, color);
        private void O(int x, int y, int rx, int ry, string color) => p.Oval(x, y, rx, ry, color);
        private string Item(int n) => Stock[(n + style * 3) % Stock.Length];

        // Three by five letters on the backlit shop fascias.
        private static void Sign(PixelArt art, string text, int cx, int y, string ink)
        {
            int x = cx - (text.Length * 4 - 1) / 2;
            foreach (char ch in text)
            {
                string rows = ch switch
                {
                    'A' => "25755", 'B' => "65656", 'C' => "74447", 'D' => "65556",
                    'E' => "74647", 'F' => "74644", 'G' => "74557", 'H' => "55755",
                    'I' => "72227", 'J' => "71152", 'K' => "55655", 'L' => "44447",
                    'M' => "57755", 'N' => "57775", 'O' => "25552", 'P' => "65644",
                    'Q' => "25573", 'R' => "65655", 'S' => "74217", 'T' => "72222",
                    'U' => "55557", 'V' => "55552", 'W' => "55775", 'X' => "55255",
                    'Y' => "55222", 'Z' => "71247", _ => "00000"
                };
                for (int j = 0; j < 5; j++)
                for (int i = 0; i < 3; i++)
                    if ((rows[j] & (4 >> i)) != 0) art.R(x + i, y + j, 1, 1, ink);
                x += 4;
            }
        }

        public static void ClosedSign(PixelArt art)
        {
            int cx = art.Width / 2;
            art.R(cx - 16, 3, 32, 11, Ink);
            art.R(cx - 15, 4, 30, 9, "a13333");
            Sign(art, "CLOSED", cx, 6, "ffdeaf");
        }

        public void Paint()
        {
            R(0, 0, w, b, paint.Wall);
            for (int x = 6; x < w; x += 12)
            {
                R(x, 12, 1, b - 17, Dark);
                R(x + 1, 12, 1, b - 17, Trim);
            }
            R(0, b - 8, w, 2, Dark);
            R(0, b - 6, w, 7, paint.Floor);
            for (int i = 3; i < w; i += 13) L(i, b - 6, i - 4, b, "907467");
            R(0, b - 3, w, 1, "ffdda5");
            R(0, b - 2, w, 1, paint.Floor);
            // Left bay is the real entrance. The door slides behind a narrow mullion.
            R(3, 12, 18, 38, Ink);
            R(5, 14, 14, 36, "3b5062");
            R(6, 15, 7, 34, "758b92");
            R(7, 18, 5, 29, "4c6877");
            L(7, 29, 11, 25, "91b5c3"); L(7, 32, 10, 29, "7a98ad");
            R(12, 29, 1, 8, Amber); R(6, 16, 12, 2, Trim);
            R(3, 50, 20, 3, Dark); R(5, 51, 15, 1, Trim);
            if (id == "furniture-showroom") Showroom();
            else
            {
                // Add new modules as a floor gets wider. Only the gaps change size.
                int count = (w - 54) / 24;
                for (int n = 0; n < count; n++)
                {
                    int cx = 35 + n * (w - 78) / (count - 1);
                    Display(cx, n, count);
                    R(cx - 7, 13, 14, 1, Milk);
                    p.Glow(cx, 15, 14, 9, id is "video-games" or "electronics" ? Ice : "ffe8ad");
                }
            }
            Checkout(w - 29);
            // Ceiling and backlit store name.
            R(2, 4, w - 4, 9, Dark); R(2, 12, w - 4, 1, Trim);
            int half = paint.Sign.Length * 2 + 5;
            for (int i = 6; i < w - 5; i += 7)
            {
                if (Math.Abs(i - w / 2) < half) continue;
                if (id is "florist" or "bakery-shop" or "shop" or "supermarket")
                {
                    R(i, 4, 4, 6, Trim); R(i, 5, 4, 1, Milk);
                    R(i, 10, 5, 2, Ink); R(i + 1, 10, 3, 1, Trim);
                }
                else R(i, 8, 3, 1, Trim);
            }
            R(w / 2 - half, 4, half * 2, 9, Dark);
            Sign(p, paint.Sign, w / 2, 6, Milk);
        }

        private void Checkout(int x)
        {
            R(x, 15, 25, 30, Dark); R(x + 1, 16, 23, 28, paint.Wall);
            R(x + 3, 17, 18, 5, Milk); R(x + 4, 18, 4, 3, Trim);
            R(x + 10, 18, 9, 1, Dark); R(x + 10, 20, 6, 1, Dark);
            Desk(p, x, b, 25, false);
            R(x, b - 12, 25, 12, Ink); R(x + 1, b - 12, 23, 10, Dark);
            R(x + 1, b - 12, 23, 2, Trim);
            for (int i = 4; i < 23; i += 4) R(x + i, b - 9, 1, 6, paint.Wall);
            R(x + 18, b - 20, 6, 6, "b68558"); R(x + 19, b - 19, 4, 4, Amber);
            R(x + 19, b - 22, 4, 1, Wood); R(x + 20, b - 21, 1, 2, Wood);
            p.Glow(x + 12, 15, 12, 11, "fff4ca");
        }
    }

    private void DrawShopService(CanvasItem surface, RoomPresentation view, int x, int b, int w, int pulse)
    {
        // Workload counts serving orders only. No fictional cashier or transaction.
        Rect(surface, x + w - 23, b - 25, 11, 6, "326561");
        Rect(surface, x + w - 22, b - 24, 5 + pulse, 1, "b1ffc5");
        Rect(surface, x + w - 22, b - 22, 3, 1, "77d8c6");
        if (view.Room.DefinitionId is "florist" or "plant-shop" or "gourmet-gifts" or "jewelry-store" or "bakery-shop")
        {
            Rect(surface, x + w - 12, b - 21, 8, 7, "8c3648");
            Rect(surface, x + w - 12, b - 21, 8, 2, "f3a5a2");
            Rect(surface, x + w - 9, b - 21, 2, Math.Min(7, 3 + pulse * 2), "ffd36c");
            if (pulse > 1) Rect(surface, x + w - 11, b - 22, 6, 2, "ffd36c");
        }
        else Rect(surface, x + w - 10, b - 16 - pulse, 4, 2 + pulse, "f9eed1");
    }
}
