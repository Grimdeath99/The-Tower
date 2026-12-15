using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    internal static void DecorLettering(PixelArt p, string label, int cx, int y, string ink) =>
        ShopArt.Sign(p, label, cx, y, ink);
}

// Draw only the installed architecture and fixtures. People use the same local
// geometry as the furnishings and are supplied by the live simulation.
internal static partial class DecorArt
{
    private static readonly Dictionary<(string Id, int Frame, bool On, bool Left, bool Tower), Texture2D> Cache = [];
    private static readonly Dictionary<string, Vector2[]> Places = [];

    internal static Texture2D Room(string id, int frame = 0) => Texture(id, frame, true, false, true);
    internal static Texture2D Piece(string id, int frame = 0, bool powered = true, bool left = false) =>
        Texture(id, frame, powered, left, false);

    // At 27×64 per tower cell circular features need a wider source profile
    // than in the 40×48 catalogue. Only those motifs get an alternate texture.
    internal static Texture2D TowerRoom(string id, int frame = 0) =>
        Texture(id, frame, true, false, true, id is "clock-hall" or "planet-gallery" or "coral-gallery");
    internal static Texture2D TowerPiece(string id, int frame = 0, bool powered = true, bool left = false) =>
        Texture(id, frame, powered, left, false, id is "lobby-clock" or "hotel-sign" or "dining-sign" or "skyline-marquee" or "tower-directory");

    private static Texture2D Texture(string id, int frame, bool on, bool left, bool room, bool tower = false)
    {
        var d = DecorCatalog.Get(id);
        on |= !d.Powered || room;
        left &= id == "direction-arrow";
        frame = room || on && d.Fps > 0 ? frame & 3 : 0;
        var key = (id, frame, on, left, tower);
        if (Cache.TryGetValue(key, out var saved)) return saved;
        using var pixels = new TowerCanvas.PixelArt(d.Width * 40, d.Height * 48);
        var painter = new Painter(pixels, frame, tower);
        if (room) painter.Interior(id);
        else painter.Furnishing(id, on, left);
        return Cache[key] = pixels.Finish();
    }

    // Center of the chair, in the same pixel coordinates as the sprite.
    // The first slots are seats. Standing visitors approach along the front path.
    private static int[] SeatCenters(string id, int w) => id switch
    {
        "reading-lounge" => [39, 86, 133],
        "fireside-lounge" => [34, 65, 139, 170],
        "conversation-room" => [38, 67, 96, 156, 185, 214],
        "piano-salon" => [36, 67, 179, 210],
        "sky-library" => [37, 71, 105, 179, 213, 247],
        "oak-bench" or "window-sofa" => [23, 57],
        "reading-chair" => [20],
        "planter-bench" => [42, 78],
        "bistro-table" => [15, 65],
        "lobby-banquette" => [26, 60, 94],
        "lounge-chairs" => [25, 95],
        "reading-nook" => [40],
        _ => [33, w - 24]
    };

    internal static Vector2 Marker(string id, int index)
    {
        if (!Places.TryGetValue(id, out var markers))
        {
            var d = DecorCatalog.Get(id);
            int w = d.Width * 40, h = d.Height * 48;
            int[] seats = SeatCenters(id, w);
            markers = new Vector2[Math.Max(d.Capacity, d.Seats)];
            for (int i = 0; i < d.Seats; i++) markers[i] = new(seats[i], h - 4);
            int count = d.Capacity - d.Seats;
            for (int i = 0; i < count; i++)
            {
                int x = id switch
                {
                    "reading-lounge" => i == 0 ? 62 : 110,
                    "fireside-lounge" => i == 0 ? 90 : 114,
                    "conversation-room" => 126,
                    "piano-salon" => 94 + i * 29,
                    "sky-library" => 122 + i * 20,
                    _ when d.Seats == 0 => 27 + (w - 44) * i / (count - 1),
                    _ => 55 + (w - 102) * i / (count - 1)
                };
                markers[d.Seats + i] = new(x, h - 2);
            }
            Places.Add(id, markers);
        }
        return markers[index];
    }

    private sealed partial class Painter
    {
        private const string Ink = "1b1933", Wood = "7f4336", Walnut = "4b2930", Oak = "c47842",
            Pale = "ffedbf", Gold = "ffbf5b", Cream = "fff8e3", Steel = "7997aa", Ice = "caf6ff";
        private readonly TowerCanvas.PixelArt p;
        private readonly int w, h, cx, b, f, sway;
        private readonly bool tower;

        internal Painter(TowerCanvas.PixelArt pixels, int frame, bool inTower)
        {
            p = pixels;
            tower = inTower;
            w = p.Width;
            h = p.Height;
            cx = w / 2;
            b = h - 4;
            f = frame;
            sway = Wave(f);
        }

        private static int Wave(int phase) => (phase & 3) switch { 1 => 1, 3 => -1, _ => 0 };
        // Stable speckles, leaves, sky windows and book spines. No shared random state.
        private static int Noise(int x, int y, int spread)
        {
            uint a = unchecked((uint)(x * 715827883 ^ y * 134775813));
            a = unchecked((a ^ (a >> 16)) * 0x7feb352d);
            return (int)((a ^ (a >> 15)) % (uint)spread);
        }

        private void R(int x, int y, int width, int height, string color) => p.R(x, y, width, height, color);
        private void Dot(int x, int y, string color) => R(x, y, 1, 1, color);
        private void O(int x, int y, int rx, int ry, string color) => p.Oval(x, y, rx, ry, color);
        private void L(int x, int y, int u, int v, string color) => p.Line(x, y, u, v, color);

        private void Frame(int x, int y, int width, int height, string color)
        {
            R(x,y,width,1,color); R(x,y+height-1,width,1,color);
            R(x,y,1,height,color); R(x+width-1,y,1,height,color);
        }

        private void Tri(int x, int y, int u, int v, int a, int z, string color)
        {
            // Scanlines follow the two edges meeting this row, including flat caps.
            if (y > v) (x,y,u,v) = (u,v,x,y);
            if (v > z) (u,v,a,z) = (a,z,u,v);
            if (y > v) (x,y,u,v) = (u,v,x,y);
            for (int j = y; j <= z; j++)
            {
                int t = x + (a - x) * (j - y) / Math.Max(1, z - y);
                int s = j < v ? x + (u - x) * (j - y) / (v - y)
                    : u + (a - u) * (j - v) / Math.Max(1, z - v);
                R(Math.Min(t,s), j, Math.Abs(t-s) + 1, 1, color);
            }
        }

        private void Spark(int x, int y, int radius, string color)
        {
            R(x-radius,y,2*radius+1,1,color);
            R(x,y-radius,1,2*radius+1,color);
            Dot(x,y,Cream);
        }

        private void Shadow(int x, int y, int radius) => O(x,y,radius,1,"17183089");

        private void Sign(int x, int y, string title, string color) =>
            TowerCanvas.DecorLettering(p, title, x, y, color);
    }
}
