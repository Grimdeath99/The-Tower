using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // Wide lobbies reuse fixed-size sections. Only the first has an entrance and desk.
    private const int LobbySection = 12;
    internal Texture2D LobbyArtwork(RoomInstance room) =>
        LobbyArtwork(room, Math.Min(OwnerGame.World.RoomWidth(room), LobbySection), true);

    private Texture2D LobbyArtwork(RoomInstance room, int bays, bool entrance)
    {
        int height = OwnerGame.World.RoomHeight(room);
        var style = OwnerGame.Catalog.GetLobby(height).VisualId;
        bool furnished = OwnerGame.Session.PiecesFor(room.Id).Any();
        string section = entrance ? "entrance" : "extension";
        string fixtures = furnished ? "furnished" : "default";
        return RoomSprites.Get("lobby", $"section-{style}-{bays}-{section}-{fixtures}");
    }

    private void DrawLobby(RoomInstance room, RoomPresentation view)
    {
        var world = OwnerGame.World;
        int top = room.Floor + world.RoomHeight(room), y = -top * Story;
        int first = room.X, end = first + world.RoomWidth(room);
        int x = first * Bay, w = (end - first) * Bay;
        // A newly paid upper slab replaces only the corresponding stretch of parapet.
        if (top > 1)
        {
            var exposed = ConstructionWorld.SpanMask(Math.Max(first, _visibleFirst), Math.Min(end, _visibleEnd))
                & ~world.FloorMask(top);
            foreach (var (left, right) in ConstructionWorld.Runs(exposed))
            {
                DrawTextureRect(RoomSprites.Get("lobby", "section-parapet"),
                    new Rect2(left * Bay, y - 6, (right - left) * Bay, 6), false);
            }
        }
        int section = first + Math.Max(0, _visibleFirst - first) / LobbySection * LobbySection;
        for (; section < Math.Min(end, _visibleEnd); section += LobbySection)
        {
            var texture = LobbyArtwork(room, Math.Min(LobbySection, end - section), section == first);
            DrawTexture(texture, new Vector2(section * Bay, y), RoomLight(view));
        }
        DrawPieces(this, view, Vector2.Zero);
        // Paint after all extensions, even when the entrance is off screen.
        DrawRoomDetails(this, x, y, w, LobbyArtwork(room).GetHeight(), view);
        if (OwnerGame.SelectedId == room.Id)
            DrawRect(new Rect2(x + 1, y + 1, w - 2, -room.Floor * Story - y - 8), C(OwnerGame.Managing ? "5be4ff" : "ffcd77"), false, OwnerGame.Managing ? 3 / Zoom : 2);
    }
}
