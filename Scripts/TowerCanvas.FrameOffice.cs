using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // Keep the entire private footprint between the active docks. The directory
    // moves the public floor labels inside the left edge of the cutaway.
    internal void FrameOffice(RoomInstance room, int? level = null)
    {
        int width = OwnerGame.World.RoomWidth(room);
        int height = OwnerGame.World.RoomHeight(room);
        float left = RailLeft + (OwnerGame.ManageListVisible ? 56 : 12);
        float right = RailRight - 12;
        float fit = Math.Min((right - left) / (width * Bay), (Size.Y - 48) / (height * Story));
        if (Zoom > fit) ChangeZoom(fit / Zoom);
        var first = CellCenter(room.X, level ?? room.Floor);
        var last = CellCenter(room.X + width - 1, level ?? (room.Floor + height - 1));
        Pan(new Vector2((left + right) * .5f, Size.Y * .5f) - (first + last) * .5f);
    }
}
