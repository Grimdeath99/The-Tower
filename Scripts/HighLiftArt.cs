using Godot;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

internal static class HighLiftArt
{
    private static readonly Dictionary<string, Texture2D> Cache = new();
    private static Texture2D Sheet(string name)
    {
        if (Cache.TryGetValue(name, out var sprite)) return sprite;
        return Cache[name] = GD.Load<Texture2D>($"res://vd_world/art/{name}.png");
    }

    public static Texture2D Sprite(bool express, string name) => Sheet((express ? "express-" : "large-") + name);

    public static Texture2D Machinery(string type) => Sheet(type switch
    {
        HighCapacityLift.LargeId => "large-plant",
        HighCapacityLift.ExpressLargeId => "express-plant",
        "express" => "express-standard-plant",
        "service" or "freight" => "service-plant",
        _ => "local-plant"
    });

    public static Texture2D Preview(bool express) => Sprite(express, "card");
}

public partial class TowerCanvas
{
    private void DrawMachineRoom(string type, int x, int floor, int bays, int frame, Color tint)
    {
        var target = new Rect2(x * Bay, -(floor + 1) * Story, bays * Bay, Story);
        if (!VisibleSpan(target.Position.X, target.End.X) || target.Position.Y * Zoom + Origin.Y > Size.Y ||
            target.End.Y * Zoom + Origin.Y < 0) return;
        var sheet = HighLiftArt.Machinery(type);
        int width = sheet.GetWidth() / 5;
        DrawTextureRectRegion(sheet, target, new Rect2(frame * width, 0, width, Story), tint);
    }

    private void HighLiftTile(HighCapacityLift spec, string name, int frame, Rect2 target, Color? tint = null)
    {
        var image = HighLiftArt.Sprite(spec.Express, name);
        var source = new Rect2(frame * target.Size.X, 0, target.Size.X, target.Size.Y);
        DrawTextureRectRegion(image, target, source, tint ?? Colors.White);
    }

    private void DrawLargeCar(HighCapacityLift spec, CarView car, Rect2 area, bool bankOff)
    {
        bool off = bankOff || car.IsOutOfService || car.PowerLost;
        bool open = car.State is CarState.Opening or CarState.Unloading or CarState.Boarding;
        bool crowded = (open || car.State == CarState.Closing) && car.PassengerCount * 4 >= 3 * car.Capacity;
        var tint = off ? C("a1878a") : Colors.White;
        int door = open ? 3 : 0;
        if (car.State == CarState.Opening) door = car.RemainingTicks > 1 ? 1 : 2;
        if (car.State == CarState.Closing) door = car.RemainingTicks > 1 ? 2 : 1;
        HighLiftTile(spec, "car", 0, area, tint);
        if (!off && crowded) HighLiftTile(spec, "crowd", 0, area);
        else if (!off)
        {
            int across = spec.Width * 2;
            int n = Math.Min(across * 2, car.PassengerCount);
            for (int i = 0; i < n; i++)
            {
                int row = i >= across ? 1 : 0;
                int count = Math.Min(across, n - row * across);
                float left = Mathf.Floor((area.Size.X - count * 9) / 2);
                HighLiftTile(spec, "riders", (int)(car.PassengerIds[i] % 8),
                    new Rect2(area.Position + new Vector2(left + (i % across) * 9 - row, 12 + row * 4), new(9, 23)),
                    row == 0 && n > across ? C("b1b8c2") : Colors.White);
            }
        }
        HighLiftTile(spec, "car", 1 + door, area, tint);
    }
}
