using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

internal static class OfficeArt
{
    // Columns in the two Broadcast Office sheets. Both the placement ghost
    // and the live suite use the lower floor and leftmost bay.
    private static readonly string[] Broadcast = ["newsroom", "weather", "sports", "finance", "world"];
    internal static int BroadcastCount => Broadcast.Length;
    internal const int SuiteCount = 10;

    internal static int Style(OfficeDefinition d, int x, int floor) => d.PackId == "media_duplex"
        ? Mathf.PosMod(x / d.Width + floor * 2, Broadcast.Length)
        : Mathf.PosMod(x / d.Width + floor * 3, SuiteCount);

    private static Texture2D Sprite(OfficeDefinition d, string sheet, string state, int phase, int style)
    {
        string key = d.PackId == "media_duplex" ? $"{sheet}-{Broadcast[style]}-{state}-{phase}"
            : $"{sheet}-{style + 1:00}-{state}-{phase}";
        return RoomSprites.Get(d.Id, key);
    }

    internal static int PreviewFrame(FacilityDefinition d, double seconds) =>
        (int)(seconds * (d.Office!.PackId is "games_studio" or "media_duplex" ? 5 : 3)) & 3;

    // Sample employees are part of the catalogue sprites. In the tower the
    // person layer places the actual lease members at their assigned desks.
    internal static Texture2D Preview(FacilityDefinition d, int frame = 0, string state = "busy", int style = 0)
    {
        int phase = state is "vacant" or "closed" ? 0 : frame & 3;
        return Sprite(d.Office!, "catalog", state, phase, style);
    }

    internal static Texture2D Interior(OfficeDefinition d, int frame, string state, int style = 0)
    {
        if (state is "some" or "busy") state = "quiet";
        int phase = state == "quiet" ? frame & 3 : 0;
        return Sprite(d, "tower", state, phase, style);
    }
}
