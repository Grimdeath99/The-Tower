using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private Texture2D? _demolitionHammer;
    // Transport is painted in front of tenants. A blocked flight must never
    // fall through to a real room, even if the room can be removed immediately.
    private (RoomInstance? Room, Main.TransportRemoval? Transport) DemolitionTarget()
    {
        if (OwnerGame.ActiveTool != "demolish" || !_hovering || !IsWorldPoint(_hover)) return default;
        var (x, floor) = Cell(_hover);
        if (!Input.IsKeyPressed(Key.Shift) && OwnerGame.TransportRemovalAt(x, floor) is { } transport)
            return (null, transport);
        return (OwnerGame.RoomAt(x, floor), null);
    }

    internal long? DemolitionHoverId => DemolitionTarget().Room?.Id;

    private void DrawDemolitionPreview()
    {
        var (room, transport) = DemolitionTarget();
        if (transport == null)
        {
            if (room != null) DrawDemolition(room);
            else OwnerGame.ClearHudPlacement();
            return;
        }

        bool allowed = transport.Check.Success;
        Rect2 bounds = default;
        foreach (var part in transport.Parts)
        {
            var top = GridCorner(part.X, part.Floor + part.Height).Round();
            var area = new Rect2(top, GridCorner(part.X + part.Width, part.Floor).Round() - top);
            DrawRemovalMarker(area, allowed);
            bounds = bounds.HasArea() ? bounds.Merge(area) : area;
        }
        var detail = (allowed ? transport.Detail : transport.Check.Message) + " Shift-click to target the room behind it.";
        DrawRemovalHint(bounds, allowed, allowed ? "REVIEW" : "BLOCKED", $"{transport.Title}  ·  {transport.Levels}",
            allowed ? "No charge" : "No change", detail);
    }

    private void DrawDemolition(RoomInstance room)
    {
        var quote = OwnerGame.Session.QuoteDemolition(room.Id);
        int width = OwnerGame.World.RoomWidth(room), height = OwnerGame.World.RoomHeight(room);
        var topLeft = GridCorner(room.X, room.Floor + height).Round();
        var area = new Rect2(topLeft, GridCorner(room.X + width, room.Floor).Round() - topLeft);
        bool allowed = quote.Check.Success;
        DrawRemovalMarker(area, allowed);
        var level = Main.FloorName(room.Floor);
        if (height > 1) level += "–" + Main.FloorName(room.Floor + height - 1);
        string bays = width == 1 ? $"Bay {room.X + 1}" : $"Bays {room.X + 1}–{room.X + width}";
        string title = $"{quote.Name} #{room.Id}    ·    {level}    ·    {bays}";
        string state = !allowed ? "BLOCKED" : quote.NeedsConfirmation ? "REVIEW" : "DEMOLISH";
        string net = !allowed ? "No change" : quote.NetMinor < 0
            ? "Net  −" + Main.ExactMoney(-quote.NetMinor)
            : (quote.DepartureMinor > 0 ? "Net  +" : "Salvage  +") + Main.ExactMoney(quote.NetMinor);
        string detail = !allowed ? quote.Check.Message : quote.DepartureMinor > 0
            ? $"Recover {Main.ExactMoney(quote.SalvageMinor)} in salvage. {quote.Detail}" : quote.Detail;
        DrawRemovalHint(area, allowed, state, title, net, detail);
    }

    private void DrawRemovalMarker(Rect2 area, bool allowed)
    {
        var accent = C(allowed ? "ffce68" : "ff9288");
        var ink = C("071629");
        var hammer = _demolitionHammer ??= DemolitionArt.Hammer();
        DrawRect(area, new Color(accent, .24f));
        DrawRect(area.Grow(-2.5f), ink, false, 5);
        DrawRect(area.Grow(-2.5f), accent, false, 3);
        // Alternating bands reinforce the demolition target without obscuring the
        // individual room artwork or the outlines of the neighboring structural bays.
        DrawRect(new Rect2(area.Position + Vector2.One, new Vector2(area.Size.X - 2, 5)), accent);
        DrawRect(new Rect2(area.Position + new Vector2(1, area.Size.Y - 6), new Vector2(area.Size.X - 2, 5)), accent);
        float firstMark = area.Position.X + 5 + 12 * Math.Max(0, Mathf.FloorToInt(-area.Position.X / 12));
        for (float x = firstMark; x < Math.Min(area.End.X - 8, Size.X); x += 12)
        {
            DrawLine(new Vector2(x, area.Position.Y + 6), new Vector2(x + 4, area.Position.Y + 2), ink, 3);
            DrawLine(new Vector2(x, area.End.Y - 2), new Vector2(x + 4, area.End.Y - 6), ink, 3);
        }
        float side = Math.Min(area.Size.X, area.Size.Y) >= 48 ? 32 : 16;
        if (area.Size.X >= side + 6 && area.Size.Y >= side + 6)
        {
            var badge = new Rect2((area.GetCenter() - Vector2.One * side / 2).Round(), Vector2.One * side);
            DrawRect(badge.Grow(2), ink);
            if (allowed) DrawTextureRect(hammer, badge, false);
            else
            {
                DrawLine(badge.Position + Vector2.One * 3, badge.End - Vector2.One * 3, accent, 3);
                DrawLine(badge.Position + new Vector2(3, side - 3), badge.End - new Vector2(3, side - 3), accent, 3);
            }
        }
    }

    private void DrawRemovalHint(Rect2 area, bool allowed, string state, string title, string net, string detail)
    {
        if (OwnerGame.HudPlacement($"{state}  ·  {title}  ·  {net}", new(allowed, detail), detail)) return;
        var accent = C(allowed ? "ffce68" : "ff9288");
        var hammer = _demolitionHammer ??= DemolitionArt.Hammer();
        var font = OwnerGame.Theme.DefaultFont;
        int size = 16;
        int heading = size + 12;
        float textWidth = ConstructionHintArea(0).Size.X - 42;
        float lineHeight = font.GetMultilineStringSize(detail, HorizontalAlignment.Left, textWidth, size).Y;
        float top = heading + 18;
        var panel = ConstructionHintArea(top + Mathf.Ceil(lineHeight) + 13);
        // Move the card away from a low target. For a zoomed-in hall spanning most
        // of the screen, prefer the edge farthest from the pointer.
        if (area.End.Y > panel.Position.Y - 6 && (area.Position.Y > panel.Size.Y + 18 || _hover.Y > Size.Y / 2))
            panel.Position = new Vector2(panel.Position.X, 12);
        DrawRect(panel, C("0b192c"));
        DrawRect(panel, C("59738f"), false, 1);
        DrawRect(new Rect2(panel.Position, new Vector2(5, panel.Size.Y)), accent);
        DrawTexture(hammer, panel.Position + new Vector2(16, 8));
        float stateWidth = Main.HeadingFont.GetStringSize(state, fontSize: heading).X;
        float priceWidth = Main.HeadingFont.GetStringSize(net, fontSize: heading).X;
        var baseline = panel.Position + new Vector2(59, heading + 5);
        DrawString(Main.HeadingFont, baseline, state, HorizontalAlignment.Left, -1, heading, accent);
        DrawString(Main.HeadingFont, panel.Position + new Vector2(0, heading + 5), net,
            HorizontalAlignment.Right, panel.Size.X - 19, heading, !allowed ? C("ced9e7") : C("96e7c7"));
        Caption(baseline + new Vector2(stateWidth + 18, -2), title, size + 1, C("eef5ff"),
            panel.Size.X - stateWidth - priceWidth - 113);
        DrawMultilineString(font, panel.Position + new Vector2(21, top + font.GetAscent(size)), detail,
            HorizontalAlignment.Left, textWidth, size, -1, OwnerGame.Preferences.HighContrast ? Colors.White : C("c6daef"));
    }
}
