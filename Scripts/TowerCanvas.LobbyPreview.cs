using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private LobbyProposal? _lobbyQuote;
    private (object Session, int Structure, int Transport, int Rank, long Cash) _lobbyState;

    internal LobbyProposal CurrentLobbyProposal()
    {
        var (first, end, floor, height) = DragSpan();
        var game = OwnerGame.BuildingSession;
        var world = game.World;
        var state = (game.RuntimeIdentity, world.TopologyVersion, game.Transport.TopologyVersion, world.Rank, world.CashMinor);
        if (_lobbyQuote == null || _lobbyQuote.First != first || _lobbyQuote.LastExclusive != end ||
            _lobbyQuote.Floor != floor || _lobbyQuote.Height != height || _lobbyState != state)
        {
            _lobbyQuote = game.QuoteLobby(floor, first, end, height);
            _lobbyState = state;
        }
        return _lobbyQuote;
    }

    private void DrawLobbyPreview()
    {
        if (!_hovering && !HasFloorDrag) return;
        var q = CurrentLobbyProposal();
        bool valid = q.Check.Success && IsWorldPoint(FloorPoint);
        var ink = C(!valid ? "ff9083" : q.NoChange ? "9bcdff" : "84ffce");
        int top = -Story * q.Height;
        var bounds = new Rect2(q.First * Bay, top, q.Width * Bay, -top);
        DrawRect(bounds, new Color(C("0a2542"), .60f));
        for (int x = Math.Max(_visibleFirst, q.First); x < Math.Min(_visibleEnd, q.LastExclusive); x++)
        {
            bool old = (q.Existing & (System.Numerics.BigInteger.One << x)) != 0;
            var mark = old ? C("a5d6ff") : ink;
            DrawRect(new Rect2(x * Bay + 1, top + 3, Bay - 2, -top - 6), new Color(mark, old ? .12f : .23f));
            DrawRect(new Rect2(x * Bay + 1, -8, Bay - 2, 6), mark);
            DrawString(Main.PixelHeading, new Vector2(x * Bay, -23), old ? "=" : valid ? "+" : "X",
                HorizontalAlignment.Center, Bay, 27, mark);
        }
        DrawRect(bounds, ink, false, 2);
        DrawRect(new Rect2(q.First * Bay, top, q.Width * Bay, 4), ink);
        if (_floorAnchor is { } anchor)
        {
            DrawRect(new Rect2(anchor.X * Bay, top, Bay, -top), C("ffde89"), false, 2);
            DrawRect(new Rect2(anchor.X * Bay + 6, top, Bay - 12, 6), C("ffde89"));
        }
        if (q.Floor == 0 && q.First >= 0 && q.LastExclusive <= OwnerGame.World.SiteWidth)
        {
            DraftTag(bounds.Position + new Vector2(0, -6), $"ABOVE   {Main.FloorName(q.Height)}", ink);
            if (q.Height > 1 && q.Width * Bay * Zoom >= 114)
                DraftTag(new Vector2(bounds.GetCenter().X - 49 / Zoom, top + (q.Height - 1) * Story / 2f + 10 / Zoom),
                    "OPEN VOLUME", ink);
        }
    }

    private void DrawLobbyFeedback()
    {
        var q = CurrentLobbyProposal();
        bool closed = q.Check.EntityId is long id && OwnerGame.BuildingSession.OperationFor(id)?.Open == false;
        if (OwnerGame.HudPlacement(
            $"Lobby · {q.Width} × {q.Height} · G · bays {q.First + 1}–{q.LastExclusive}", q.Check,
            !IsWorldPoint(FloorPoint) ? "Release here to cancel." : !q.Check.Success ? q.Check.Message :
            closed ? "Warning · This lobby will stay closed." : q.NoChange ? "Already built. No charge." :
            $"{q.NewCount} new bays · includes ceiling support.")) return;
        var panel = ConstructionHintArea(76);
        if (GridCorner(0, 0).Y > panel.Position.Y - 4)
            panel.Position = new Vector2(panel.Position.X, 12);
        bool inWorld = IsWorldPoint(FloorPoint);
        var color = C(!inWorld || !q.Check.Success ? "ff9e92" : q.NoChange ? "93c8ff" : "89edbd");
        string state = !inWorld ? "CANCEL" : !q.Check.Success ? "BLOCKED" :
            q.NoChange ? "BUILT" : OwnerGame.IsPlanning ? "PLAN" : "READY";
        DrawRect(panel, C("0c1b2f"));
        DrawRect(panel, C("426283"), false, 1);
        DrawRect(new Rect2(panel.Position, new Vector2(4, panel.Size.Y)), color);
        var label = panel.Position + new Vector2(17, 27);
        DrawString(Main.PixelHeading, label, state, HorizontalAlignment.Left, 110, 26, color);
        var heading = $"{q.Height}F Lobby    Width {q.Width}    + {q.NewCount} new    = {q.ExistingCount} existing    Above {Main.FloorName(q.Height)}";
        Caption(label + new Vector2(118, -1), heading, 16, C("e9f4ff"), panel.Size.X - 310);
        bool offPlot = q.First < 0 || q.LastExclusive > OwnerGame.World.SiteWidth;
        DrawString(Main.PixelHeading, panel.Position + new Vector2(panel.Size.X - 175, 28),
            offPlot ? "—" : Main.ExactMoney(q.Check.CostMinor), HorizontalAlignment.Right, 156, 27, color);
        string help = !inWorld ? "Release here to cancel." : !q.Check.Success ? q.Check.Message :
            closed ? "Access warning. This lobby is closed. Extending it will keep it closed." :
            q.NoChange ? "These bays are already part of the lobby. No charge." :
            $"G   ·   Bays {q.First + 1}–{q.LastExclusive}   ·   Street entrance on G. Ceiling support included.";
        Caption(label + new Vector2(0, 28), help, 15, C(closed && q.Check.Success ? "ffcc84" : "bbd1e8"), panel.Size.X - 178);
        DrawString(OwnerGame.Theme.DefaultFont, panel.Position + new Vector2(panel.Size.X - 162, 55),
            HasFloorDrag ? "Esc cancels" : "Drag on G", HorizontalAlignment.Right, 142, 15, C("90b5d8"));
    }
}
