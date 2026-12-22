using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private readonly Dictionary<long, UtilityInfo?> _utilityReadings = [];
    private string _meterGroup = "";
    private (object Session, int Structure, int Transport, long Minute, int X, int Floor, string Id) _forecastKey;
    private UtilityForecast? _forecast;
    private ulong _forecastTime;

    private UtilityInfo? ReadUtility(long id)
    {
        if (!_utilityReadings.TryGetValue(id, out var reading))
            _utilityReadings[id] = reading = OwnerGame.Session.UtilityInfo(id, OwnerGame.UtilityOverlay);
        return reading;
    }

    private void DrawServiceMap(RoomInstance room, FacilityDefinition definition)
    {
        var group = OwnerGame.UtilityOverlay;
        if (definition.Utility is { } machine && group != "All" && machine.Group != group) return;
        var info = ReadUtility(room.Id);
        string state = info?.State ?? (OwnerGame.Session.HasUtilities(room.Id) ? "Served" : "Constrained");
        var color = C(Main.UtilityColor(state));
        int height = OwnerGame.World.RoomHeight(room) * Story;
        var area = new Rect2(room.X * Bay + 2, -room.Floor * Story - height + 4,
            OwnerGame.World.RoomWidth(room) * Bay - 4, height - 10);
        bool targeted = OwnerGame.SelectedId == room.Id;
        var focus = OwnerGame.SelectedId is long selected ? ReadUtility(selected) : null;
        bool same = focus == null || info?.Zone == focus.Zone;
        DrawRect(area, new Color(color, same ? .31f : .07f));
        if (targeted || same && focus != null && definition.Utility != null)
            DrawRect(area, targeted ? C("fff1a0") : color, false, 2 / Zoom);
        var band = RoomSignBand(room);
        if (band.Width < 30 || Zoom < .42f) return;
        string label = band.Width >= 118 ? state : state switch
        {
            "Served" => "OK", "Constrained" => "LOW", "Disconnected" => "CUT", _ => "OFF"
        };
        var textWidth = OwnerGame.Theme.DefaultFont.GetStringSize(label, fontSize: 12).X;
        float width = Math.Min(textWidth + 10, band.Width - 4);
        // Keep company signs and the selected-room title at the top visible.
        var xy = new Vector2(band.X + band.Width - width - 3, area.Position.Y + Story - 31);
        DrawRect(new Rect2(xy, new Vector2(width, 18)), C("0c1b2f"));
        Caption(xy + new Vector2(4, 13), label, 12, color, width - 6);
    }

    private UtilityForecast PlantForecast(int x, int floor)
    {
        var game = OwnerGame.BuildingSession;
        var key = (game.RuntimeIdentity, game.World.TopologyVersion, game.Transport.TopologyVersion,
            game.Tick / 60, x, floor, OwnerGame.ActiveDefinition);
        ulong now = Time.GetTicksMsec();
        if (_forecast == null || _forecastKey != key || now - _forecastTime >= 500)
        {
            _forecast = game.ForecastUtility(OwnerGame.ActiveDefinition, x, floor);
            _forecastKey = key;
            _forecastTime = now;
        }
        return _forecast;
    }

    private void DrawUtilityBenefits(int x, int floor)
    {
        var draft = PlantForecast(x, floor);
        var world = OwnerGame.BuildingSession.World;
        var ink = C("6be8ff");
        foreach (int level in draft.Floors)
        {
            float top = -(level + 1) * Story;
            if (top * Zoom + Origin.Y > Size.Y || (top + Story) * Zoom + Origin.Y < 0) continue;
            // Mark the projected reach in the preview column. Only outline
            // the individual rooms whose delivered service actually rises.
            if (!world.HasFloor(level, x)) continue;
            DrawRect(new Rect2(x * Bay, top, Bay, Story), new Color(ink, .15f));
            DrawRect(new Rect2(x * Bay + 1, top + 3, 3 / Zoom, Story - 6), ink);
        }
        if (draft.Consumers.Length == 0) return;
        foreach (var room in world.Rooms)
        {
            int width = world.RoomWidth(room) * Bay;
            int height = world.RoomHeight(room) * Story;
            float y = -room.Floor * Story - height;
            if (y * Zoom + Origin.Y > Size.Y || (y + height) * Zoom + Origin.Y < 0 ||
                !VisibleSpan(room.X * Bay, room.X * Bay + width) || !draft.Consumers.Contains(room.Id)) continue;
            var rectangle = new Rect2(room.X * Bay + 2, y + 3, width - 4, height - 6);
            DrawRect(rectangle, new Color(ink, .18f));
            DrawRect(rectangle, ink, false, 2 / Zoom);
        }
    }

    private void DrawUtilityFeedback(int x, int floor, CommandResult result)
    {
        bool move = OwnerGame.MovingUtility.HasValue;
        var draft = result.Success && !move ? PlantForecast(x, floor) : null;
        string message = draft?.Message ?? result.Message;
        var font = OwnerGame.Theme.DefaultFont;
        var width = Math.Max(1, ConstructionHintArea(0).Size.X - 30);
        float lines = font.GetMultilineStringSize(message, HorizontalAlignment.Left, width, 14).Y;
        var panel = ConstructionHintArea(Math.Max(74, lines + 51));
        if (_hover.Y >= panel.Position.Y - 36) panel.Position = new(panel.Position.X, 12);
        var ink = C(result.Success ? "92f4bd" : "ff9e92");
        DrawRect(panel, C("0c1b2f"));
        DrawRect(panel, C("426283"), false, 1);
        DrawRect(new Rect2(panel.Position, new Vector2(4, panel.Size.Y)), ink);
        string title = result.Success ? move ? "MOVE" : "BUILD" : "BLOCKED";
        string floorRange = draft is { Floors.Length: > 0 } ? $"    ·    +{draft.Floors.Length} levels" : "";
        string price = result.Success ? Main.ExactMoney(result.CostMinor) : "";
        float costWidth = Main.PixelHeading.GetStringSize(price, fontSize: 24).X;
        Caption(panel.Position + new Vector2(15, 24),
            $"{title}   ·   Floor {Main.FloorName(floor)}   ·   Bay {x + 1}{floorRange}", 15, ink, width - costWidth - 8);
        DrawString(Main.PixelHeading, panel.Position + new Vector2(15, 25), price,
            HorizontalAlignment.Right, width, 24, ink);
        DrawMultilineString(font, panel.Position + new Vector2(15, 39 + font.GetAscent(14)), message,
            HorizontalAlignment.Left, width, 14, -1, result.Success ? C("e9f4ff") : ink);
    }
}
