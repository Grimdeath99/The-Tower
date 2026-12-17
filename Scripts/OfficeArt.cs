using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

internal static class OfficeArt
{
    internal static int PreviewFrame(FacilityDefinition d, double seconds) =>
        (int)(seconds * (d.Office!.PackId is "games_studio" or "media_duplex" ? 5 : 3)) & 3;

    // Sample employees are part of the catalogue sprites. In the tower the
    // person layer places the actual lease members at their assigned desks.
    internal static Texture2D Preview(FacilityDefinition d, int frame = 0, string state = "busy")
    {
        int phase = state is "vacant" or "closed" ? 0 : frame & 3;
        return RoomSprites.Get(d.Id, $"catalog-{state}-{phase}");
    }

    internal static Texture2D Interior(OfficeDefinition d, int frame, string state)
    {
        if (state is "some" or "busy") state = "quiet";
        int phase = state == "quiet" ? frame & 3 : 0;
        return RoomSprites.Get(d.Id, $"tower-{state}-{phase}");
    }
}
