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

    // Sample visitors exist only in the catalogue. The live room draws the
    // real visitors who have reached a reserved position.
    internal static Texture2D Preview(string id, string state, int frame = 0)
    {
        int phase = frame & 3;
        return state switch
        {
            "construction" => RoomSprites.Get("decor-states", $"construction-{DecorCatalog.Get(id).Width}-{phase}"),
            "closed" => RoomSprites.Get(id, "catalog-closed"),
            "some" or "busy" => RoomSprites.Get(id, $"catalog-{state}-{phase}"),
            _ => Room(id, phase)
        };
    }

    // Coordinates in the native 40 × 48 grid. Chair positions are hips.
    // Other positions are feet. Their order matches the simulation's slots.
    private static Vector2[] SmallRoomPlaces(string id) => id switch
    {
        "bonsai-nook" => [new(10, 45)],
        "reading-seat" => [new(19, 36)],
        "porcelain-niche" => [new(10, 45)],
        "moon-window" => [new(21, 36)],
        "jellyfish-tank" => [new(11, 45), new(29, 45)],
        "clock-niche" => [new(11, 45)],
        "orchid-corner" => [new(28, 45)],
        "hearth-nook" => [new(29, 45)],
        "lantern-cove" => [new(12, 45)],
        "glass-mosaic" => [new(10, 45)],
        "bamboo-spring" => [new(29, 45)],
        "velvet-seat" => [new(20, 36)],
        "fern-bench" => [new(27, 36), new(53, 36)],
        "map-gallery" => [new(14, 45), new(40, 45), new(66, 45)],
        "sunset-sofa" => [new(23, 36), new(48, 36), new(68, 45)],
        "rain-wall" => [new(18, 45), new(61, 45)],
        "record-lounge" => [new(20, 36), new(59, 45)],
        "star-alcove" => [new(17, 45), new(60, 45)],
        _ => throw new ArgumentOutOfRangeException(nameof(id))
    };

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
            if (DecorCatalog.IsSmallRoom(id)) return (Places[id] = SmallRoomPlaces(id))[index];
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
