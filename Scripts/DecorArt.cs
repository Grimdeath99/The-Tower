using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    internal static void DecorLettering(PixelArt p, string label, int cx, int y, string ink) =>
        ShopArt.Sign(p, label, cx, y, ink);
}

// Motion chooses frames on the same timeline as visitors. The catalogue and
// the tower use separate pixel grids, with matching seat coordinates.
internal static partial class DecorArt
{
    private static readonly Dictionary<string, Vector2[]> Places = [];

    internal static Texture2D Room(string id, int frame = 0) => RoomSprites.Get(id, $"catalog-{frame & 3}");

    internal static Texture2D Piece(string id, int frame = 0, bool powered = true, bool left = false) =>
        PieceTexture(id, frame, powered, left, "piece");

    // Circular fixtures have a wider source profile in the tower's narrow bays.
    internal static Texture2D TowerPiece(string id, int frame, bool powered, bool left) =>
        PieceTexture(id, frame, powered, left, id is "lobby-clock" or "hotel-sign" or "dining-sign"
            or "skyline-marquee" or "tower-directory" ? "tower" : "piece");

    private static Texture2D PieceTexture(string id, int frame, bool powered, bool left, string view)
    {
        if (left && id == "direction-arrow") return RoomSprites.Get(id, "piece-left");
        var design = DecorCatalog.Get(id);
        if (!powered && design.Powered) return RoomSprites.Get(id, $"{view}-off");
        return RoomSprites.Get(id, $"{view}-{(design.Fps > 0 ? frame & 3 : 0)}");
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
}
