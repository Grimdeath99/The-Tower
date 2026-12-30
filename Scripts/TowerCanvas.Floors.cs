using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // Only the integer anchor lives for the duration of a gesture. A moving camera always
    // reprojects the pointer, never the anchor, and the release performs a fresh quote.
    // A zero height selects the ordinary slab command. A positive height locks a lobby gesture.
    private (int X, int Floor, int Height)? _floorAnchor;
    private Vector2 _floorPointer;
    private FloorProposal? _floorPreview;
    private string _floorNote = "";
    private (object Session, int Structure, int Transport, int Rank, long Cash, long? Entrance) _pricedState;
    internal bool HasFloorDrag => _floorAnchor.HasValue;

    private void BeginFloorDrag(Vector2 local)
    {
        if (HasFloorDrag || !IsWorldPoint(local)) return;
        var (x, floor) = Cell(local);
        if (OwnerGame.IsSkyTool)
        {
            BeginSkyDrag(x, floor, local);
            return;
        }
        if (OwnerGame.IsLobbyTool && (floor != 0 || x < 0 || x >= OwnerGame.World.SiteWidth))
        {
            OwnerGame.SetStatus("Start a lobby on G inside the plot. Drag sideways to choose its width.");
            return;
        }
        _floorAnchor = (x, floor, OwnerGame.IsLobbyTool ? OwnerGame.LobbyHeight : 0);
        _floorPointer = GetGlobalTransformWithCanvas() * local;
        QueueRedraw();
    }

    internal void CancelFloorDrag()
    {
        if (!HasFloorDrag) return;
        _floorAnchor = null;
        _skyAnchor = null;
        _hovering = false;
        QueueRedraw();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusOut || what == NotificationWMWindowFocusOut)
        {
            CancelFloorDrag();
            if (HasTransportDraft) CancelTransportDraft();
        }
    }

    private bool IsWorldPoint(Vector2 local)
    {
        if (!new Rect2(Vector2.Zero, Size).HasPoint(local) || OwnerGame.BlocksWorldInput) return false;
        var global = GetGlobalTransformWithCanvas() * local;
        bool Blocks(Control? panel) => panel != null && panel.IsVisibleInTree()
            && new Rect2(Vector2.Zero, panel.Size).HasPoint(panel.GetGlobalTransformWithCanvas().AffineInverse() * global);
        return !Blocks(_buildSidebar) && !Blocks(_propertySidebar) && !Blocks(OwnerGame.FinderPanel) && !Blocks(OwnerGame.UtilityViewBar)
            && (_floatingStatus == null || !_floatingStatus.GetChildren().OfType<Control>()
                .Any(panel => panel.MouseFilter != MouseFilterEnum.Ignore && Blocks(panel)));
    }

    private bool HandleFloorInput(InputEvent input)
    {
        if (!HasFloorDrag) return false;
        if (DistrictInput.Cancel(input)
            || input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right or MouseButton.Middle })
        {
            CancelFloorDrag();
            if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Middle }) GetViewport().SetInputAsHandled();
            return true;
        }
        if (input is InputEventMouseMotion motion)
        {
            _floorPointer = motion.Position;
            _hovering = true;
            QueueRedraw();
            return true;
        }
        if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } released) return false;
        var point = GetGlobalTransformWithCanvas().AffineInverse() * released.Position;
        if (_skyAnchor is { } sky)
        {
            CancelFloorDrag();
            if (IsWorldPoint(point) && OwnerGame.ActiveTool == sky.Tool)
                OwnerGame.CommitSky(sky, SkyPoint(point));
            else OwnerGame.SetStatus("Construction cancelled. No charge.");
            GetViewport().SetInputAsHandled();
            return true;
        }
        var (start, floor, height) = _floorAnchor!.Value;
        CancelFloorDrag();
        bool sameTool = height == 0 ? OwnerGame.ActiveTool == "floor" : OwnerGame.IsLobbyTool && OwnerGame.LobbyHeight == height;
        if (sameTool && IsWorldPoint(point))
        {
            int end = Cell(point).X;
            if (height == 0) OwnerGame.CommitFloor(floor, Math.Min(start, end), Math.Max(start, end) + 1);
            else OwnerGame.CommitLobby(floor, Math.Min(start, end), Math.Max(start, end) + 1, height);
            _hover = point;
            // A vertical release may be over an upper void. Show the paid hall until the next motion.
            _hovering = height == 0;
        }
        else OwnerGame.SetStatus("Construction cancelled outside the cutaway. Nothing was built.");
        GetViewport().SetInputAsHandled();
        return true;
    }

    private Vector2 FloorPoint => HasFloorDrag ? GetGlobalTransformWithCanvas().AffineInverse() * _floorPointer : _hover;

    private (int First, int End, int Floor, int Height) DragSpan()
    {
        var cell = Cell(FloorPoint);
        var anchor = _floorAnchor ?? (cell.X, cell.Floor, Height: OwnerGame.IsLobbyTool ? OwnerGame.LobbyHeight : 0);
        return (Math.Min(anchor.X, cell.X), Math.Max(anchor.X, cell.X) + 1, anchor.Floor, anchor.Height);
    }

    internal FloorProposal CurrentFloorProposal()
    {
        var (first, end, floor, _) = DragSpan();
        var game = OwnerGame.BuildingSession;
        var world = game.World;
        var entrance = Main.FloorEntrance(game);
        var state = (game.RuntimeIdentity, world.TopologyVersion, game.Transport.TopologyVersion, world.Rank, world.CashMinor, entrance?.Id);
        if (_floorPreview == null || _floorPreview.Floor != floor || _floorPreview.First != first
            || _floorPreview.LastExclusive != end || _pricedState != state)
        {
            _floorPreview = game.QuoteFloorSpan(floor, first, end);
            _floorNote = Main.FloorAccessNote(game, _floorPreview, entrance);
            _pricedState = state;
        }
        return _floorPreview;
    }

    private void DrawFloorPreview()
    {
        if (!_hovering && !HasFloorDrag) return;
        var quote = CurrentFloorProposal();
        int y = -(quote.Floor + 1) * Story;
        var ok = quote.Check.Success && IsWorldPoint(FloorPoint);
        var line = C(ok ? quote.NoChange ? "94cfff" : "83ffcd" : "ff887e");
        var footprint = new Rect2(quote.First * Bay, y, quote.Width * Bay, Story);
        DrawRect(footprint, new Color(C("0a2542"), .67f));
        DrawRect(footprint, line, false, 2);
        // Old, new and unsupported bays have different marks as well as different colours.
        for (int i = Math.Max(_visibleFirst, quote.First); i < Math.Min(_visibleEnd, quote.LastExclusive); i++)
        {
            var bit = System.Numerics.BigInteger.One << i;
            bool old = (quote.Existing & bit) != 0;
            bool blocked = (quote.Unsupported & bit) != 0 || !ok && quote.Unsupported == 0;
            var color = C(old ? "93c8ff" : blocked ? "ff897a" : "78f6c7");
            var tile = new Rect2(i * Bay + 1, y + 2, Bay - 2, Story - 4);
            DrawRect(tile, new Color(color, old ? .12f : .25f));
            DrawRect(new Rect2(i * Bay + 1, y + Story - 7, Bay - 2, 5), color);
            DrawString(Main.HeadingFont, new Vector2(i * Bay, y + 39), old ? "=" : blocked ? "X" : "+",
                HorizontalAlignment.Center, Bay, 27, color);
        }
        if (_floorAnchor is { } anchor)
        {
            DrawRect(new Rect2(anchor.X * Bay, y, Bay, Story), C("fff2c0"), false, 2);
            DrawRect(new Rect2(anchor.X * Bay + 7, y, Bay - 14, 5), C("fff2c0"));
        }
    }

    private void DrawFloorFeedback()
    {
        var quote = CurrentFloorProposal();
        if (OwnerGame.HudPlacement(
            $"Floor {Main.FloorName(quote.Floor)} · bays {quote.First + 1}–{quote.LastExclusive} · {quote.NewCount} new",
            quote.Check, !IsWorldPoint(FloorPoint) ? "Release here to cancel." : quote.Check.Success ? _floorNote : quote.Check.Message)) return;
        var panel = ConstructionHintArea(72);
        // Keep the entire gesture visible while excavating near the bottom of the viewport.
        float y = CellCenter(0, quote.Floor).Y;
        if (y + Story * Zoom * .5f >= panel.Position.Y - 4)
            panel.Position = new Vector2(panel.Position.X, 12);
        bool inWorld = IsWorldPoint(FloorPoint);
        var ink = C(!inWorld || !quote.Check.Success ? "ff9e92" : quote.NoChange ? "93c8ff" : "89edbd");
        string state = !inWorld ? "CANCEL" : !quote.Check.Success ? "BLOCKED" :
            quote.NoChange ? "BUILT" : OwnerGame.IsPlanning ? "PLAN" : "READY";
        DrawRect(panel, C("0c1b2f"));
        DrawRect(panel, C("426283"), false, 1);
        DrawRect(new Rect2(panel.Position, new Vector2(4, panel.Size.Y)), ink);
        var label = panel.Position + new Vector2(17, 26);
        DrawString(Main.HeadingFont, label, state, HorizontalAlignment.Left, 110, 26, ink);
        bool outside = quote.First < 0 || quote.LastExclusive > OwnerGame.World.SiteWidth;
        var span = $"Floor {Main.FloorName(quote.Floor)}     Bays {quote.First + 1}–{quote.LastExclusive}     Width {quote.Width}";
        var counts = outside ? "" : $"     + {quote.NewCount} new     = {quote.ExistingCount} existing";
        Caption(label + new Vector2(118, -1), span + counts, 16, C("e9f4ff"), panel.Size.X - 310);
        DrawString(Main.HeadingFont, panel.Position + new Vector2(panel.Size.X - 175, 27),
            outside ? "—" : Main.ExactMoney(quote.Check.CostMinor), HorizontalAlignment.Right, 156, 27, ink);
        var help = !inWorld ? "Release here to cancel." : _floorNote;
        var action = HasFloorDrag ? "Esc cancels" : "Drag to build";
        Caption(label + new Vector2(0, 27), help, 15, C("bbd1e8"), panel.Size.X - 196);
        DrawString(OwnerGame.Theme.DefaultFont, panel.Position + new Vector2(panel.Size.X - 169, 53), action,
            HorizontalAlignment.Right, 150, 15, C("90b5d8"));
    }
}
