using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private void DrawSubway(CanvasItem surface, int x, int y, RoomPresentation view)
    {
        if (view.Room.LegacySubway || SubwayArt.IsDark(view)) return;
        var game = OwnerGame.Session;
        if (game.OperationFor(view.Room.Id) is not { } op) return;

        var rule = game.Rules.For("subway")!;
        int interval = rule.ArrivalIntervalSeconds;
        long elapsed = op.LastArrivalTick >= 0 ? game.Tick - op.LastArrivalTick : interval - 1;
        int phase = (int)(elapsed % interval * SubwayArt.Cycle / interval);
        int density = (int)SubwayDemand.Period(rule, game.Hour);
        if (density > 0 && op.LastSubwayArrivals >= rule.Capacity / 2) density = 5;
        SubwayArt.Animate(surface, new(x, y), game.LocationId, phase, density, !RoomMotion, RoomLight(view));
    }
}

internal static partial class SubwayArt
{
    internal const int Cycle = 600;
    private const int TrainWidth = 1008, Stop = -182;
    internal static readonly Color Night = new(.46f, .49f, .59f);

    internal static bool IsDark(RoomPresentation view) =>
        !view.Powered || view.State == RoomVisualState.Closed;

    // The first visible door center is at x=14. The other doors and platform
    // gates repeat every 56 pixels. Both sets move during the same dwell.
    internal static int DoorStep(int phase) => phase switch
    {
        < 6 or >= 135 => 0,
        < 12 or >= 129 => 1,
        < 18 or >= 123 => 2,
        _ => 3
    };

    internal static int TrainOffset(int phase) => phase switch
    {
        < 145 => Stop,
        < 300 => Stop + (Width - Stop) * (phase - 145) * (phase - 145) / (155 * 155),
        < 430 => Width,
        _ => Stop - (TrainWidth + Stop) * (Cycle - phase) * (Cycle - phase) / (170 * 170)
    };

    internal static Texture2D Cars(string city, int doorStep, int frame) =>
        doorStep is 1 or 2 ? Layer(city, $"train-slide-{doorStep}") : Train(city, doorStep == 3, frame);

    internal static Texture2D Edge(string city, int doorStep) => Layer(city, $"edge-{doorStep}");
    internal static Texture2D Lights(string city, int frame) => Layer(city, $"lights-{frame & 3}");
    internal static Texture2D Closed(string city) => Layer(city, "night");

    internal static void Animate(CanvasItem surface, Vector2 origin, string city, int phase, int busy, bool reduced, Color tint)
    {
        if (busy == 0) return;
        int t = reduced ? 60 : phase;
        int step = DoorStep(t);
        int x = TrainOffset(t), left = Math.Max(2, x), right = Math.Min(Width - 2, x + TrainWidth);
        if (right > left)
        {
            var cars = Cars(city, step, t / 15);
            surface.DrawTextureRectRegion(cars, new(origin + new Vector2(left, 125), new Vector2(right - left, 38)),
                new Rect2(left - x, 0, right - left, 38), tint);
        }
        surface.DrawTexture(Edge(city, step), origin + new Vector2(0, 125), tint);
        surface.DrawTexture(Platform(city), origin, tint);
        surface.DrawTexture(Lights(city, t / 15), origin, tint);
        int minutes = t < 135 ? 0 : (Cycle - t + 59) / 60;
        var indicator = RoomSprites.Get("subway", $"arrival-{minutes}");
        surface.DrawTexture(indicator, origin + new Vector2(328, 158), tint);
        DrawTravellers(surface, origin, city, t, busy, reduced, tint);
    }
}
