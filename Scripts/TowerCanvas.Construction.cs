using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private TransportDraft? _dragSeed;
    private bool _editTop;
    public bool HasTransportDraft => _dragSeed != null;
    public void CancelTransportDraft() { _dragSeed = null; QueueRedraw(); }

    public TransportDraft TransportDraftAt(int x, int floor)
    {
        if (_dragSeed is { } seed)
        {
            if (seed.Tool == "extend-elevator") return seed with {
                MinFloor = _editTop ? seed.MinFloor : floor, MaxFloor = _editTop ? floor : seed.MaxFloor };
            return seed with { MinFloor = Math.Min(seed.MinFloor, floor), MaxFloor = Math.Max(seed.MinFloor, floor) };
        }
        return new(OwnerGame.ActiveTool, x, floor,
            Main.IsConnectionTool(OwnerGame.ActiveTool) || Main.IsElevatorBuildTool(OwnerGame.ActiveTool) ? floor + 1 : floor);
    }

    private void BeginTransportDraft(Vector2 point)
    {
        var cell = Cell(point);
        if (OwnerGame.ActiveTool == "extend-elevator")
        {
            var bank = OwnerGame.ElevatorAt(cell.X, cell.Floor)?.Definition;
            if (bank == null || cell.Floor != bank.MinFloor && cell.Floor != bank.MaxFloor)
            { OwnerGame.SetStatus("Choose the top or bottom handle of an existing elevator."); return; }
            _editTop = cell.Floor == bank.MaxFloor;
            _dragSeed = new("extend-elevator", bank.X, bank.MinFloor, bank.MaxFloor, bank.Id);
        }
        else _dragSeed = new(OwnerGame.ActiveTool, cell.X, cell.Floor, cell.Floor);
        QueueRedraw();
    }

    public override void _Input(InputEvent @event)
    {
        if (_dragSeed == null || @event is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } released) return;
        var local = GetGlobalTransformWithCanvas().AffineInverse() * released.Position;
        var inside = new Rect2(Vector2.Zero, Size).HasPoint(local);
        _hover = local; _hovering = inside;
        var cell = Cell(local); var draft = TransportDraftAt(cell.X, cell.Floor);
        CancelTransportDraft();
        if (inside && !OwnerGame.BlocksWorldInput) OwnerGame.CommitTransportDraft(draft);
        else OwnerGame.SetStatus("Placement cancelled outside the cutaway. Nothing was changed.");
        GetViewport().SetInputAsHandled();
    }

    private (TransportDraft Draft, CommandResult Check) CurrentDraft()
    {
        var cell = Cell(_hover); var draft = TransportDraftAt(cell.X, cell.Floor);
        return (draft, OwnerGame.PreviewTransportDraft(draft));
    }

    private bool DrawTransportFeedback()
    {
        if (!Main.IsTransportTool(OwnerGame.ActiveTool)) return false;
        var (draft, check) = CurrentDraft();
        var warning = check.Success ? OwnerGame.TransportPlacementWarning(draft) : "";
        var panel = new Rect2(16, Size.Y - 96, Math.Max(200, Size.X - 32), 80);
        var color = C(check.Success ? "a5e8cd" : "ffd0bd");
        DrawRect(panel, C("102631")); DrawRect(panel, color, false, 1);
        Caption(panel.Position + new Vector2(12, 19), (check.Success ? "VALID · " : "BLOCKED · ") + check.Message, 12, color, panel.Size.X - 24);
        Caption(panel.Position + new Vector2(12, 38), $"Bay {draft.X + 1} · {Main.FloorName(draft.MinFloor)} to {Main.FloorName(draft.MaxFloor)} · {Main.Money(check.CostMinor)} · Escape cancels", 12, C("bad1d5"), panel.Size.X - 24);
        Caption(panel.Position + new Vector2(12, 59), warning.Length > 0 ? warning : "Preview only. Existing slabs required; no hidden floor construction.", 12,
            C(warning.Length > 0 ? "f0c889" : "93b2ba"), panel.Size.X - 24);
        return true;
    }

    private bool DrawTransportDraft()
    {
        if (!Main.IsTransportTool(OwnerGame.ActiveTool)) return false;
        if (OwnerGame.ActiveTool == "extend-elevator") DrawElevatorHandles();
        var (draft, check) = CurrentDraft();
        var color = C(check.Success ? "a5e8cd" : "efa68c");
        if (draft.Tool is "inspect-transport" or "remove-transport")
        {
            if (OwnerGame.ConnectionAt(draft.X, draft.MinFloor) is { } stair)
                draft = draft with { X = stair.X, MinFloor = stair.LowerFloor, MaxFloor = stair.LowerFloor + 1,
                    Tool = stair.Direction == 0 ? "stair" : "escalator-up" };
            else if (OwnerGame.ElevatorAt(draft.X, draft.MinFloor) is { } bank)
                draft = draft with { X = bank.Definition.X, MinFloor = bank.Definition.MinFloor, MaxFloor = bank.Definition.MaxFloor,
                    Tool = bank.Definition.ServiceOnly ? "elevator-service" : "elevator", BankId = bank.Definition.Id };
        }
        var selectedBank = draft.BankId == 0 ? null : OwnerGame.Session.Transport.Banks.FirstOrDefault(bank => bank.Definition.Id == draft.BankId)?.Definition;
        var family = selectedBank == null ? Main.DraftFamily(draft.Tool) : selectedBank.ServiceOnly ? TransportFamily.ServiceElevator : TransportFamily.PublicElevator;
        var geometry = OwnerGame.Session.Transport.Ruleset.PlacementFor(family);
        var width = geometry.WidthBays * Bay;
        var area = new Rect2(draft.X * Bay, -(draft.MaxFloor + 1) * Story, width, Math.Max(1, draft.MaxFloor - draft.MinFloor + 1) * Story);
        var footprints = OwnerGame.TransportDraftFootprints(draft);
        if (footprints.Count == 0) { DrawRect(area, new Color(color, .18f)); DrawRect(area, color, false, 2); }
        foreach (var footprint in footprints.Where(part => part.Channel != PlacementChannel.StructuralSupport))
        {
            var bounds = new Rect2(footprint.X * Bay, -(footprint.Floor + footprint.Height) * Story,
                footprint.Width * Bay, footprint.Height * Story);
            if (footprint.Channel == PlacementChannel.TransportInstallation)
            { DrawRect(bounds, new Color(color, .18f)); DrawRect(bounds, color, false, 2); }
            else
            {
                DrawRect(bounds, new Color(color, .55f), false, 1);
                for (var floor = footprint.Floor; floor < footprint.Floor + footprint.Height; floor++)
                    DrawLine(new Vector2(bounds.Position.X, -floor * Story - 5), new Vector2(bounds.End.X, -floor * Story - 5), color, 2);
            }
        }
        if (Main.IsConnectionTool(draft.Tool))
        {
            DrawConnectionPath(draft.X, draft.MinFloor, width, draft.Tool == "stair" ? 0 : draft.Tool == "escalator-up" ? 1 : -1, color);
            Caption(new Vector2(area.Position.X + width + 4, -draft.MinFloor * Story - 9), "LOWER · anchor", 11, color);
            Caption(new Vector2(area.Position.X + width + 4, -draft.MaxFloor * Story - 9), "UPPER", 11, color);
        }
        return true;
    }

    private void DrawElevatorHandles()
    {
        foreach (var bank in OwnerGame.Session.Transport.Banks)
        foreach (var floor in new[] { bank.Definition.MinFloor, bank.Definition.MaxFloor })
        {
            var center = new Vector2((bank.Definition.X + .5f) * Bay, -(floor + .5f) * Story);
            DrawRect(new Rect2(center - new Vector2(9, 9), new Vector2(18, 18)), C("e0b174"), false, 2);
            Caption(center + new Vector2(13, 4), $"#{bank.Definition.Id} {(floor == bank.Definition.MinFloor ? "BOTTOM" : "TOP")}", 11, C("f0c889"));
        }
    }

    private void DrawConnectionPath(int x, int lower, int width, int direction, Color color)
    {
        var start = new Vector2(x * Bay + width * .15f, -lower * Story - 5);
        var end = new Vector2(x * Bay + width * .85f, -(lower + 1) * Story - 5);
        DrawLine(start - new Vector2(3, 0), start + new Vector2(5, 0), color, 3);
        DrawLine(end - new Vector2(5, 0), end + new Vector2(3, 0), color, 3);
        for (var step = 0; step < 8; step++)
        {
            var a = start.Lerp(end, step / 8f); var b = start.Lerp(end, (step + 1) / 8f);
            DrawLine(a, new Vector2(b.X, a.Y), color, 2);
            DrawLine(new Vector2(b.X, a.Y), b, color, 1);
        }
        if (direction != 0) Caption(start.Lerp(end, .5f) + new Vector2(4, 0), direction > 0 ? "↑" : "↓", 15, color);
    }
}
