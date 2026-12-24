using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

internal readonly record struct SkyAnchor(string Tool, int X, int Floor, int Height,
    long? Room = null, int Fixed = 0, bool Left = false)
{
    internal (int First, int End) Bounds(int bay) => Tool != "sky-resize"
        ? (Math.Min(X, bay), Math.Max(X, bay) + 1)
        : Left ? (bay, Fixed) : (Fixed, bay + 1);

    internal SkyProposal Quote(GameSession game, (int X, int Floor) cell)
    {
        if (Tool == "skybridge")
        {
            if (cell.Floor != Floor) return new(null, new(false, $"Finish on floor {Main.FloorName(Floor)}. A Skybridge must be level."));
            if (game.World.SkyAt(X, Floor)?.Id != Room) return new(null, new(false, "Start landing changed. Choose it again."));
            return game.QuoteSkybridge(Floor, X, cell.X);
        }
        var (first, end) = Bounds(cell.X);
        return game.QuoteSkyLobby(Floor, first, end, Height, Room);
    }
}

public partial class Main
{
    internal void CommitSky(SkyAnchor anchor, (int X, int Floor) release)
    {
        var q = anchor.Quote(BuildingSession, release);
        if (!q.Check.Success || q.Structure is not { } s) { SetStatus(q.Check.Message); return; }
        if (IsPlanning)
        {
            StageBlueprint(new(anchor.Tool, anchor.Tool, s.IsBridge ? s.X - 1 : s.X, s.Floor,
                s.IsBridge ? s.End + 1 : s.End, ConstructionWorld.SpanMask(s.X, s.End), Height: s.Height));
            return;
        }
        var result = s.IsBridge ? EditSession().BuildSkybridge(s.Floor, anchor.X, release.X)
            : EditSession().BuildSkyLobby(s.Floor, s.X, s.End, s.Height, anchor.Room);
        if (!result.Success) { SetStatus(result.Message); return; }
        SelectSky(result.EntityId ?? s.Id);
        PlayCue(660);
        var charge = result.CostMinor < 0 ? "Refund" : "Paid";
        SetStatus($"{(s.IsBridge ? "Skybridge" : "Sky Lobby")}   ·   {s.Width} bays   ·   {charge} {ExactMoney(Math.Abs(result.CostMinor))}");
    }
}

public partial class TowerCanvas
{
    private SkyAnchor? _skyAnchor;

    // Both sides of the drawn wall should be clickable. Only snap from the
    // first empty bay, never through an obstacle or onto another storey.
    private (int X, int Floor) SkyPoint(Vector2 local)
    {
        var (x, floor) = Cell(local);
        if (OwnerGame.ActiveTool != "skybridge") return (x, floor);
        var world = OwnerGame.BuildingSession.World;
        if (x < 0 || x >= world.SiteWidth || world.HasFloor(floor, x) || world.SkyAt(x, floor) != null)
            return (x, floor);
        bool Landing(int bay) => world.SkyAt(bay, floor) is { IsBridge: false } hall && hall.Floor == floor;
        int near = local.X < CellCenter(x, floor).X ? -1 : 1;
        if (Landing(x + near)) return (x + near, floor);
        if (Landing(x - near)) return (x - near, floor);
        return (x, floor);
    }

    private void BeginSkyDrag(int x, int floor, Vector2 local)
    {
        var game = OwnerGame.BuildingSession;
        var at = game.World.SkyAt(x, floor);
        if (OwnerGame.ActiveTool == "sky-resize")
        {
            if (at is not { IsBridge: false } || at.Id != OwnerGame.SelectedSkyId || x != at.X && x != at.End - 1)
            { OwnerGame.SetStatus("Start on the left or right handle of the selected lobby."); return; }
            bool left = x == at.X;
            _skyAnchor = new("sky-resize", x, at.Floor, at.Height, at.Id, left ? at.End : at.X, left);
        }
        else if (OwnerGame.ActiveTool == "skybridge")
        {
            (x, floor) = SkyPoint(local);
            at = game.World.SkyAt(x, floor);
            if (at is not { IsBridge: false })
            { OwnerGame.SetStatus("Start at a Sky Lobby wall and drag to the facing hall."); return; }
            if (at.Floor != floor)
            { OwnerGame.SetStatus($"Start at the base of this Sky Lobby on {at.Floor}F."); return; }
            if (!at.Open)
            {
                OwnerGame.SetStatus(at.WorkRemaining > 0
                    ? OwnerGame.IsPlanning ? "Build the plan and run time until both Sky Lobbies open."
                        : $"Run time for {at.WorkRemaining} more seconds to finish this Sky Lobby."
                    : at.PendingRemoval ? "Cancel removal of this Sky Lobby first." : "Reopen this Sky Lobby first.");
                return;
            }
            _skyAnchor = new("skybridge", x, floor, 1, at.Id);
        }
        else _skyAnchor = new("sky-lobby", x, floor, OwnerGame.SkyHeight);
        _floorAnchor = (x, _skyAnchor.Value.Floor, _skyAnchor.Value.Height);
        _floorPointer = GetGlobalTransformWithCanvas() * local;
        QueueRedraw();
    }

    internal SkyProposal CurrentSkyProposal()
    {
        return _skyAnchor?.Quote(OwnerGame.BuildingSession, SkyPoint(FloorPoint))
            ?? new SkyProposal(null, new(false, "Drag to preview the size and price."));
    }

    private static bool HasFacingHall(ConstructionWorld world, SkyStructure origin, bool left)
    {
        var occupied = world.FloorMask(origin.Floor) | world.SkyMask(origin.Floor) | world.LobbyVoidMask(origin.Floor);
        foreach (var other in world.SkyStructures)
        {
            if (other.IsBridge || !other.Open || other.Floor != origin.Floor || other.WingId == origin.WingId) continue;
            int start = left ? other.End : origin.End;
            int end = left ? origin.X : other.X;
            if (start < end && (occupied & ConstructionWorld.SpanMask(start, end)).IsZero) return true;
        }
        return false;
    }

    private void DrawSkyDraft()
    {
        var world = OwnerGame.BuildingSession.World;
        var aqua = C("75edff");
        if (OwnerGame.ActiveTool is "skybridge" or "sky-resize")
        {
            foreach (var s in world.SkyStructures)
            {
                bool edit = OwnerGame.ActiveTool == "sky-resize";
                if (s.IsBridge || (edit ? s.Id != OwnerGame.SelectedSkyId : !s.Open)) continue;
                foreach (var x in new[] { s.X, s.End - 1 })
                {
                    bool left = x == s.X;
                    if (!edit && !HasFacingHall(world, s, left)) continue;
                    float y = -(s.Floor + (edit ? s.Height : 1)) * Story;
                    var r = new Rect2(x * Bay, y, Bay, (edit ? s.Height : 1) * Story);
                    var ink = edit || !OwnerGame.BuildingSession.Transport.SkyLandingConnected(s, !left)
                        ? C("ffcf71") : aqua;
                    DrawRect(r, new Color(ink, .22f));
                    DrawRect(r.Grow(-1), ink, false, 2);
                    var center = r.GetCenter();
                    DrawRect(new Rect2(center - new Vector2(10, 11), new Vector2(20, 22)), C("0c2239"));
                    for (int i = 0; i <= 5; i++)
                    {
                        float px = center.X + (left ? -1 : 1) * (3 - i);
                        DrawRect(new Rect2(px, center.Y + i, 2, 2), ink);
                        DrawRect(new Rect2(px, center.Y - i, 2, 2), ink);
                    }
                }
            }
        }
        if (_skyAnchor is not { } a) return;
        var q = CurrentSkyProposal();
        var cell = SkyPoint(FloorPoint);
        var (first, end) = a.Bounds(cell.X);
        int x0 = q.Structure?.X ?? first;
        int width = q.Structure?.Width ?? Math.Max(1, end - first);
        bool valid = q.Check.Success && IsWorldPoint(FloorPoint);
        var color = C(valid ? "72ffc2" : "ff8277");
        var bounds = new Rect2(x0 * Bay, -(a.Floor + a.Height) * Story, width * Bay, a.Height * Story);
        if (q.Structure is { } preview)
            DrawSkyPreview(preview.IsBridge, x0, a.Floor, width, a.Height, new Color(Colors.White, .78f));
        DrawRect(bounds, new Color(color, .21f));
        DrawRect(bounds, color, false, 2 / Zoom);
        DrawRect(new Rect2(bounds.Position.X, bounds.End.Y - 5, bounds.Size.X, 4), color);
        if (a.Tool == "skybridge" && cell.Floor != a.Floor)
            DrawLine(new Vector2((a.X + .5f) * Bay, -(a.Floor + .5f) * Story),
                new Vector2((cell.X + .5f) * Bay, -(cell.Floor + .5f) * Story), color, 2 / Zoom);
        DraftTag(bounds.Position + new Vector2(0, -6), $"{width} BAYS   ×   {a.Height}F", color);
    }

    private void DrawSkyFeedback()
    {
        if (_skyAnchor is not { } a) { OwnerGame.ClearHudPlacement(); return; }
        var q = CurrentSkyProposal();
        bool inside = IsWorldPoint(FloorPoint);
        var ink = C(inside && q.Check.Success ? "92f4bd" : "ff9e92");
        var hint = inside && q.Check.Success && q.Structure is { IsBridge: true } span
            ? OwnerGame.BuildingSession.SkyApproachHint(span) : null;
        string state = !inside ? "Release here to cancel." : !q.Check.Success ? q.Check.Message :
            OwnerGame.IsPlanning ? "Release to add this footprint to the plan." : "Release to confirm.";
        if (hint != null) state = (OwnerGame.IsPlanning ? "Release to plan. " : "Release to build. ") + hint;
        var (first, end) = a.Bounds(SkyPoint(FloorPoint).X);
        int count = q.Structure?.Width ?? Math.Max(0, end - first);
        string floor = Main.FloorName(a.Floor) + (a.Height > 1 ? "–" + Main.FloorName(a.Floor + a.Height - 1) : "");
        string name = a.Tool == "skybridge" ? "Skybridge" : a.Tool == "sky-resize" ? "Resize" : "Sky Lobby";
        if (OwnerGame.HudPlacement($"{name} · {count} bays · floor {floor}", q.Check, state)) return;
        var font = OwnerGame.Theme.DefaultFont;
        float textWidth = ConstructionHintArea(0).Size.X - 32;
        float lines = font.GetMultilineStringSize(state, HorizontalAlignment.Left, textWidth, 14).Y;
        var panel = ConstructionHintArea(Math.Max(76, 53 + lines));
        if (FloorPoint.Y >= panel.Position.Y - 36) panel.Position = new(panel.Position.X, 12);
        DrawRect(panel, C("0c1b2f"));
        DrawRect(panel, C("426283"), false, 1);
        DrawRect(new Rect2(panel.Position, new Vector2(4, panel.Size.Y)), ink);
        string total = q.Structure == null ? "" : (q.Check.CostMinor < 0 ? "Refund " : "") + Main.ExactMoney(Math.Abs(q.Check.CostMinor));
        Caption(panel.Position + new Vector2(16, 26), $"{name}   ·   {count} bays   ·   Floor {floor}", 16,
            C("e9f4ff"), panel.Size.X - 198);
        DrawString(Main.PixelHeading, panel.Position + new Vector2(panel.Size.X - 189, 28), total,
            HorizontalAlignment.Right, 172, 25, ink);
        DrawMultilineString(font, panel.Position + new Vector2(16, 42 + font.GetAscent(14)), state,
            HorizontalAlignment.Left, textWidth, 14, -1, hint == null ? ink : C("ffcf71"));
    }
}
