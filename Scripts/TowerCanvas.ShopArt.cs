using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private static class ShopArt
    {
        // Three by five letters on the backlit shop fascias.
        public static void Sign(PixelArt art, string text, int cx, int y, string ink)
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
    }

    private static void DrawShopService(CanvasItem surface, RoomPresentation view, int x, int b, int w, int pulse)
    {
        bool gift = view.Room.DefinitionId is "florist" or "plant-shop" or "gourmet-gifts" or "jewelry-store" or "bakery-shop";
        var sprite = RoomSprites.Get("props-checkout", (gift ? "gift-" : "receipt-") + pulse);
        surface.DrawTexture(sprite, new Vector2(x + w - 23, b - 25));
    }
}
