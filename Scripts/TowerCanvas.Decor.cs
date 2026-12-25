using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private double _decorSeconds;

    private int DecorFrame(DecorDesign design) => RoomMotion ? (int)(_decorSeconds * design.Fps) & 3 : 0;

    private static Texture2D DecorInterior(string id, int frame) => RoomSprites.Get(id, $"tower-{frame & 3}");

    private Texture2D SmallDecorInterior(RoomPresentation view, DecorDesign design)
    {
        if (OwnerGame.Session.DecorFittingProgress(view.Room) is double progress)
        {
            int frame = RoomMotion ? Math.Clamp((int)(progress * 4), 0, 3) : 0;
            return RoomSprites.Get("decor-states", $"tower-construction-{design.Width}-{frame}");
        }
        if (view.SpriteState == RoomVisualState.Closed || !view.Powered)
            return RoomSprites.Get(design.Id, "tower-unlit");

        // A fixed offset keeps animation independent of placement order or undo.
        int phase = RoomMotion ? (DecorFrame(design) + (int)(view.Room.Id & 3)) & 3 : 0;
        return DecorInterior(design.Id, phase);
    }

    private void DrawSmallDecorVisitor(CanvasItem surface, PersonVisual visual, int look)
    {
        bool seated = visual.Pose == PersonPose.DecorSeat;
        int phase = RoomPhase(visual.Person.Id, 30, 4);
        var sprite = RoomSprites.Get("decor-states", $"{(seated ? "seat" : "stand")}-{look}-{phase}");
        // Narrower than a corridor sprite so two viewers fit in one bay.
        var corner = (visual.Position - new Vector2(6, 25)).Round();
        surface.DrawTextureRect(sprite, new Rect2(corner, new Vector2(visual.FacingLeft ? -12 : 12, 25)), false);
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
            var texture = DecorArt.TowerPiece(d.Id, view.SpriteState != RoomVisualState.Closed ? DecorFrame(d) : 0, OwnerGame.Session.PiecePowered(piece), piece.Left);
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
        if (piece == null && DecorCatalog.IsSmallRoom(d.Id))
        {
            // The visitor sprite's hip is seven pixels above the feet.
            if (marker.Seated) position.Y += 7;
            pose = marker.Seated ? PersonPose.DecorSeat : PersonPose.DecorView;
        }
        else pose = marker.Seated ? PersonPose.Read : PersonPose.Stand;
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
