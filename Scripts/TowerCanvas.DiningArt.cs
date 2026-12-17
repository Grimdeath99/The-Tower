using Godot;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    internal static Texture2D? DiningIcon(string id) =>
        RoomSprites.Has("props-icons", id) ? RoomSprites.Get("props-icons", id) : null;

    // Actor anchors on the dining room sprites, measured from the left edge.
    private static class DiningArt
    {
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
    }
}
