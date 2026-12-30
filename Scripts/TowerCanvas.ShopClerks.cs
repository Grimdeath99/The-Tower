using Godot;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private readonly Dictionary<(int Style, int Till, bool Working, int Frame), ImageTexture> _cashiers = [];

    private Texture2D CashierSprite(int style, int till, bool working, int frame)
    {
        var key = (style, till, working, frame);
        if (_cashiers.TryGetValue(key, out var sprite)) return sprite;

        using var p = new PixelArt(16, 29);
        var look = Wardrobe[(style * 7 + till * 11) % Wardrobe.Length];
        const string ink = PersonInk, navy = "133458", teal = "156677", mint = "9cfff1", gold = "ffdc60";
        string apron = (style % 3) switch { 0 => "14d8bb", 1 => "3bc5ff", _ => "51e2b2" };
        int lean = working && frame is 1 or 3 ? 1 : 0;
        int nod = working ? lean : frame == 2 ? 1 : 0;

        // The countertop hides the legs and the bottom of the apron from row 22.
        p.R(5, 18, 8, 9, ink);
        p.R(6, 20, 2, 7, navy); p.R(10, 20, 2, 7, "415575");
        p.R(4, 27, 5, 2, ink); p.R(9, 27, 5, 2, ink);
        p.R(4, 11, 10, 9, ink); p.R(5, 10, 8, 9, navy);
        p.R(7, 7, 4, 4, ink); p.R(8, 8, 2, 3, look.Skin);
        p.R(6, 10, 2, 1, mint); p.R(7, 11, 2, 1, mint);
        p.R(5, 12, 6, 9, teal); p.R(5, 12, 4, 7, apron);
        p.R(9, 10, 1, 4, apron); p.R(5, 12, 4, 1, mint);
        p.R(6, 13, 3, 2, navy); p.R(6, 13, 2, 1, gold);
        p.R(5, 19, 6, 1, mint);

        // Left-facing profile with a peaked cap and a bright staff pin.
        int x = 5 - lean, y = nod;
        p.R(x, y + 2, 8, 6, ink); p.R(x + 1, y + 8, 5, 1, ink);
        p.R(x + 1, y + 4, 5, 4, look.Skin); p.R(x, y + 6, 1, 1, look.Skin);
        p.R(x + 5, y + 3, 3, 5, look.Hair); p.R(x + 5, y + 5, 1, 2, look.Skin);
        p.R(x + 7, y + 4, 1, 2, look.Shine);
        if ((style + till) % 3 == 1)
        {
            p.R(x + 8, y + 4, 2, 6, look.Hair); p.R(x + 8, y + 4, 2, 1, apron);
            p.R(x + 9, y + 6, 1, 2, look.Shine);
        }
        p.R(x + 1, y + 5, !working && frame == 2 ? 2 : 1, 1, ink);
        p.R(x + 3, y + 6, 1, 1, "de815f");
        p.R(x + 1, y, 6, 1, ink); p.R(x, y + 1, 8, 3, ink);
        p.R(x + 1, y + 1, 6, 2, navy); p.R(x + 3, y + 1, 3, 1, teal);
        p.R(x - 3, y + 3, 9, 1, ink); p.R(x - 2, y + 3, 7, 1, apron);
        p.R(x + 1, y + 1, 2, 2, gold); p.R(x + 1, y + 1, 1, 1, "fff8d8");

        // The near arm reaches over the register. Keep the elbow under the sleeve.
        var (handX, handY) = working
            ? frame switch { 0 => (6, 14), 1 => (4, 13), 2 => (5, 16), _ => (3, 14) }
            : frame switch { 1 => (5, 17), 3 => (6, 18), _ => (5, 18) };
        p.R(10, 10, 3, 7, ink); p.R(10, 11, 2, 5, teal);
        p.R(10, 11, 2, 1, mint); p.R(10, 14, 3, 1, apron);
        p.Line(11, 17, handX, handY + 2, ink);
        p.Line(11, 16, handX, handY + 1, look.Skin);
        p.Line(11, 15, handX, handY, look.Skin);
        if (working && frame < 2)
        {
            // Sweep a scanner across the boxed item.
            p.R(0, 15, 6, 7, ink); p.R(1, 16, 4, 5, "875ade");
            p.R(1, 16, 4, 1, "fff3dc"); p.R(2, 18, 2, 2, "c4bcff");
            p.R(handX - 2, handY - 2, 4, 3, ink); p.R(handX - 1, handY - 2, 2, 1, mint);
            if (frame == 1)
            {
                p.Line(2, 13, 1, 16, "ff5055"); p.R(1, 16, 4, 1, "ff8a75");
            }
        }
        else if (working)
        {
            // Lift the paper bag by its handle, then offer it to the left.
            p.R(handX - 2, handY, 4, 4, ink); p.R(handX - 1, handY + 1, 2, 2, gold);
            p.R(handX - 3, handY + 2, 6, 6, ink); p.R(handX - 2, handY + 3, 4, 4, "d18a4d");
            p.R(handX - 2, handY + 3, 3, 4, "ffe0a2"); p.R(handX - 1, handY + 4, 2, 2, teal);
        }
        p.R(handX, handY, 2, 2, look.Skin);
        return _cashiers[key] = p.Finish();
    }
}
