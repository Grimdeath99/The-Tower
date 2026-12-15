using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // One design bay corresponds to one buildable bay. Convert the small source
    // cutaway once per frame, so all placed copies and portraits share a texture.
    private static readonly Dictionary<(string, int), Texture2D> DecorFrames = [];
    private double _decorSeconds;

    private int DecorFrame(DecorDesign design) => RoomMotion ? (int)(_decorSeconds * design.Fps) & 3 : 0;

    private static Texture2D DecorInterior(string id, int frame)
    {
        if (DecorFrames.TryGetValue((id, frame), out var cached)) return cached;
        var d = DecorCatalog.Get(id);
        using var pixels = DecorArt.TowerRoom(id, frame).GetImage();
        pixels.Resize(d.Width * Bay - 3, d.Height * Story - 8, Image.Interpolation.Nearest);
        return DecorFrames[(id, frame)] = ImageTexture.CreateFromImage(pixels);
    }

    private static Rect2 PieceRect(DecorDesign d, int x, int floor) =>
        new(x * Bay, -(floor + d.Height) * Story + 2, d.Width * Bay, d.Height * Story - 8);

    private void DrawPieces(CanvasItem surface, RoomPresentation view, Vector2 origin, bool portrait = false)
    {
        var room = view.Room;
        if (room.DefinitionId is not ("lobby" or "atrium")) return;
        var pieces = OwnerGame.Session.PiecesFor(room.Id);
        if (!pieces.Any()) return;
        foreach (var piece in pieces.OrderBy(p => DecorCatalog.Get(p.DefinitionId).Mount switch
                     { "wall" => 0, "surface" => 1, "floor" => 2, _ => 3 }))
        {
            var d = DecorCatalog.Get(piece.DefinitionId);
            if (!portrait && (piece.X + d.Width <= _visibleFirst || piece.X >= _visibleEnd)) continue;
            var area = PieceRect(d, piece.X, piece.Floor);
            area.Position -= origin;
            var texture = DecorArt.TowerPiece(d.Id, view.State != RoomVisualState.Closed ? DecorFrame(d) : 0, OwnerGame.Session.PiecePowered(piece), piece.Left);
            surface.DrawTextureRect(texture, area, false, RoomLight(view));
            if (d.Id == "floor-plaque")
                surface.DrawString(OwnerGame.Theme.DefaultFont, area.Position + new Vector2(10, 25),
                    Main.FloorName(piece.Floor), HorizontalAlignment.Center, 15, 8, C("fff4cc"));
            if (!portrait && OwnerGame.SelectedPieceId == piece.Id)
                surface.DrawRect(area.Grow(-1), C("6fe7ff"), false, 1.5f / Zoom);
        }
    }

    private bool DecorPost(RoomInstance room, DecorMarker marker, out Vector2 position, out PersonPose pose, out bool left)
    {
        var piece = marker.PieceId is long id ? OwnerGame.Session.PieceFor(id) : null;
        var d = DecorCatalog.Get(piece?.DefinitionId ?? room.DefinitionId);
        var bounds = piece != null ? PieceRect(d, piece.X, piece.Floor) :
            new Rect2(room.X * Bay + 2, -(room.Floor + d.Height) * Story + 3, d.Width * Bay - 3, d.Height * Story - 8);
        var foot = DecorArt.Marker(d.Id, marker.Index);
        position = (bounds.Position + foot * bounds.Size / new Vector2(d.Width * 40, d.Height * 48)).Round();
        left = foot.X > d.Width * 20;
        pose = marker.Seated ? PersonPose.Read : PersonPose.Stand;
        return true;
    }

    private void DrawPieceGhost(int x, int floor)
    {
        var preview = OwnerGame.PiecePreview(x, floor);
        var d = DecorCatalog.Get(OwnerGame.PieceDefinition);
        var area = PieceRect(d, x, preview.Piece?.Floor ?? floor);
        var color = C(preview.Check.Success ? "94ffce" : "ff887e");
        DrawRect(area, new Color(color, .17f));
        DrawTextureRect(DecorArt.TowerPiece(d.Id, 0, true, preview.Piece?.Left ?? false), area, false, new Color(color, .88f));
        DrawRect(area, color, false, 1.5f / Zoom);
        float edge = d.Mount == "ceiling" ? area.Position.Y : area.End.Y;
        DrawLine(new(area.Position.X, edge), new(area.End.X, edge), color, 3f / Zoom);
    }
}
