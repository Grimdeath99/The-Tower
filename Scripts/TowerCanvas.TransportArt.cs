using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // The transport layer obscures furniture, not the corridor in front of it.
    // Index physical bays only. Landing clearances and spacing still show room art.
    private readonly Dictionary<(int X, int Floor), (int Bank, bool UpperOnly)> _passages = [];
    private TransportSystem? _passageTransport;
    private int _passageVersion;

    private void RefreshPassages()
    {
        var transport = OwnerGame.Session.Transport;
        if (_passageTransport == transport && _passageVersion == transport.TopologyVersion) return;
        _passageTransport = transport;
        _passageVersion = transport.TopologyVersion;
        _passages.Clear();
        foreach (var bank in transport.Banks)
        foreach (var part in transport.FootprintsFor(bank.Definition))
        {
            if (part.Channel != PlacementChannel.TransportInstallation) continue;
            for (int bay = part.X; bay < part.X + part.Width; bay++)
            for (int floor = part.Floor; floor < part.Floor + part.Height; floor++)
                _passages[(bay, floor)] = (bank.Definition.Id, false);
        }
        foreach (var stair in transport.Stairs)
        {
            int width = OwnerGame.PlacementWidth(stair.Direction == 0 ? "stair" : "escalator-up");
            for (int bay = stair.X; bay < stair.X + width; bay++)
            {
                _passages[(bay, stair.LowerFloor)] = (0, false);
                // A continuing flight owns the shared landing, regardless of build order.
                _passages.TryAdd((bay, stair.LowerFloor + 1), (0, true));
            }
        }
    }

    private bool VisiblePassage(int bay, int floor) =>
        OwnerGame.ActiveTool != "inspect-room" && _passages.TryGetValue((bay, floor), out var part)
        && (part.Bank == 0 || OwnerGame.ShowShaft(part.Bank));

    private IEnumerable<(int Start, int End)> RoomSpans(int x, int floor, int width)
    {
        int start = x;
        for (int bay = x; bay < x + width; bay++)
        {
            if (!VisiblePassage(bay, floor)) continue;
            if (start < bay) yield return (start, bay);
            start = bay + 1;
        }
        if (start < x + width) yield return (start, x + width);
    }

    // Signs and badges share the longest clear section of the top fascia.
    // Keep the underlying room and its artwork at their original coordinates.
    private (int X, int Width) RoomSignBand(RoomInstance room)
    {
        int width = OwnerGame.World.RoomWidth(room);
        if (_passages.Count == 0 || OwnerGame.ActiveTool == "inspect-room")
            return (room.X * Bay + 2, width * Bay - 3);
        int top = room.Floor + OwnerGame.World.RoomHeight(room) - 1;
        var band = RoomSpans(room.X, top, width).DefaultIfEmpty().MaxBy(span => span.End - span.Start);
        return (band.Start * Bay + 2, Math.Max(0, (band.End - band.Start) * Bay - 3));
    }

    // Keep rails, doors and cars on the same axis all the way up the shaft.
    private static Rect2 CoreOpening(int bay, int floor, int width)
        => new(bay * Bay, -(floor + 1) * Story, width, Story);

    private Rect2 StairOpening(int bay, int floor, int width)
    {
        bool Clear(int x, int level) => OwnerGame.World.HasFloor(level, x) && OwnerGame.RoomAt(x, level) == null
            && !OwnerGame.Session.Transport.Occupies(x, level);
        // Two separate flights can trim into the same empty bay from opposite sides.
        float Apron(int x) => Clear(x, floor) && Clear(x, floor + 1) ? Bay * .45f : 0;

        int right = bay + width / Bay;
        float leftApron = Apron(bay - 1), rightApron = Apron(right);
        return new Rect2(bay * Bay - leftApron, -(floor + 1) * Story, width + leftApron + rightApron, Story);
    }

    private void DrawLiftShaft(BankView bank, int column, int floor, int width)
    {
        var opening = CoreOpening(column, floor, width);
        float x = Mathf.Round(opening.Position.X), y = opening.Position.Y;
        float w = Mathf.Round(opening.Size.X);
        DrawRect(new Rect2(x, y, w, Story), C("101b26"));
        Rect(x + 5, y + 3, w - 10, Story - 6, "1b2b35");
        Rect(x + 6, y + 5, w - 12, 4, "24343f");
        // Door lintel, individual guide rails, lift ropes and steel frame fasteners.
        foreach (float rail in new[] { x + 3, x + w - 5 })
        {
            Rect(rail - 2, y, 4, Story, "121a20"); Rect(rail, y, 1, Story, "a4a8a6");
            Rect(rail + 1, y + 2, 1, Story - 2, "525d60");
            Rect(rail, y + 11, 2, 2, "d1c9a9"); Rect(rail, y + 49, 2, 1, "899193");
        }
        float inset = w > 36 ? 9 : 5;
        float center = x + w / 2;
        Rect(center - 2, y, 1, Story, "465664"); Rect(center + 2, y, 1, Story, "66737b");
        if (bank.Definition.Stops.Contains(floor))
        {
            Rect(x + inset, y + 13, w - 2 * inset, 43, "29363c");
            Rect(x + inset + 2, y + 15, w - 2 * inset - 4, 39, "35434b");
            Rect(center - 1, y + 15, 2, 40, "17232c");
            Rect(x + inset + 4, y + 19, 2, 32, "4c5a60");
            Rect(x + inset + 1, y + 54, w - 2 * inset - 2, 2, "73818a");
            Rect(center - 5, y + 8, 10, 4, "0b1720");
            Rect(center - 2, y + 9, 4, 1, bank.IsOutOfService ? "d46d55" : "9bd2cd");
        }
        else if (bank.Definition.Landings?.Contains(floor) == true)
            DrawRect(new Rect2(center - 3, y + 8, 6, 4), C("c49f63"), false, 1);
        Rect(x, y + Story - 5, w, 5, "141b20"); Rect(x + 1, y + Story - 5, w - 2, 1, "7a7f7c");
    }

    private void DrawLiftCar(CarView car, Rect2 body)
    {
        float x = body.Position.X, y = body.Position.Y, w = body.Size.X, h = body.Size.Y;
        bool disabled = car.State == CarState.OutOfService;
        if (w < 10)
        {
            DrawRect(body, C(disabled ? "8a7973" : "91acba"));
            Rect(x, y + 3, w, 3, disabled ? "af9690" : "d4f4fa");
            Rect(x, y + h - 5, w, 3, "426e86");
            return;
        }
        DrawRect(body.Grow(1), C("0c151c"));
        DrawRect(body, C(disabled ? "8a7973" : "91acba"));
        Rect(x + 1, y + 1, w - 2, 3, disabled ? "af9690" : "d4f4fa");
        Rect(x + 2, y + 5, w - 4, h - 9, disabled ? "514d50" : "426e86");
        Rect(x + 3, y + 6, w - 6, 4, disabled ? "665d60" : "96c7da");
        Rect(x + 4, y + 11, Math.Max(1, w * .28f), h - 17, disabled ? "77676b" : "6798ae");
        Rect(x + w * .68f, y + 10, Math.Max(1, w * .13f), h - 19, disabled ? "77676b" : "86b9cc");
        if (car.State is CarState.Opening or CarState.Unloading or CarState.Boarding)
        {
            Rect(x + w * .29f, y + 9, w * .42f, h - 14, "29444e");
            Rect(x + w * .32f, y + 10, w * .35f, 4, "c1b19a");
        }
        else Rect(x + w * .5f, y + 6, 1, h - 10, "2c485b");
        Rect(x + 2, y + h - 4, w - 4, 2, disabled ? "ac8b80" : "bfdce2");
        // A compact window view follows the actual passenger manifest. The
        // count includes riders behind the first row in a crowded car.
        int visible = Math.Min(car.PassengerIds.Count, Math.Max(1, (int)((w - 4) / 8)));
        for (int i = 0; i < visible; i++)
        {
            long id = car.PassengerIds[i];
            var outfit = Wardrobe[(int)(id % Wardrobe.Length)];
            float px = Mathf.Round(x + w * .5f - visible * 4 + 8 * i);
            float py = Mathf.Round(y + 11);
            Rect(px + 1, py, 6, 6, outfit.Hair);
            Rect(px + 2, py + 2, 4, 5, outfit.Skin);
            Rect(px, py + 7, 8, 10, "1c344b");
            Rect(px + 1, py + 7, 6, 9, outfit.Coat);
            Rect(px + 3, py + 7, 2, 3, "d7d0bc");
        }
        if (w >= 14 && (car.PassengerCount > 0 || OwnerGame.SelectedBankId == car.BankId || OwnerGame.Overlay == "Traffic"))
        {
            Rect(x + 3, y + h - 16, 13, 10, "193448");
            Caption(new Vector2(x + 4, y + h - 8), car.PassengerCount.ToString(), 9, Colors.White);
        }
    }

    private static Vector2 StairPosition(Rect2 bounds, int floor, double progress)
    {
        float t = (float)Math.Clamp(progress, 0, 1);
        float x = bounds.Position.X + bounds.Size.X * (.11f + .78f * (1 - Math.Abs(2 * t - 1)));
        return new Vector2(x, -(floor + t) * Story - 6);
    }

    private static void PaintStairWall(PixelArt p, bool basement, bool alternate)
    {
        int w = p.Width, h = p.Height;
        p.R(0, 0, w, h, "242c33");
        p.R(2, 2, w - 5, h - 4, basement ? "515c5e" : alternate ? "716d64" : "697172");
        p.R(3, 5, w - 7, 5, basement ? "434c4f" : "555958");
        p.R(3, 10, w - 7, 2, basement ? "4a5557" : "626663");
        p.R(2, h / 2 - 1, w - 5, 5, basement ? "3c484c" : "4b5557");
        p.R(3, h / 2 + 5, w - 7, 1, basement ? "65706d" : "88877b");
        p.R(3, h - 12, w - 6, 9, basement ? "3e494d" : "475154");
        p.R(2, h - 4, w - 4, 2, "787b72");
        p.R(w - 6, 3, 3, h - 7, "434b4c"); p.R(w - 3, 2, 2, h - 3, "252f34");
        p.R(2, 1, w - 4, 2, "7b7f78"); p.R(4, 4, w - 8, 1, "414949");

        // A recessed door at the lower landing, with a glazed upper panel and horizontal push bar.
        int dx = 5, dw = Math.Clamp(w / 4, 8, 16), dy = h - 28;
        p.R(dx + 2, dy - 1, dw + 2, 26, "354044");
        p.R(dx, dy, dw, 25, "202c32"); p.R(dx + 1, dy + 1, dw - 2, 23, "7c8581");
        p.R(dx + 2, dy + 2, dw - 4, 21, basement ? "485957" : "536367");
        p.R(dx + 3, dy + 4, dw - 6, 8, "32444b"); p.R(dx + 4, dy + 5, Math.Max(1, dw - 8), 4, "829290");
        p.R(dx + 2, dy + 14, dw - 4, 1, "b8beb0"); p.R(dx + 2, dy + 15, dw - 4, 1, "3a4649");
        p.R(dx + 2, dy - 4, dw - 4, 2, basement ? "82ac94" : "a3b7a3");

        // Modest stepped pools of light keep the pale rails in front legible.
        int lamp = Math.Clamp((int)(w * .68f), 9, w - 8);
        p.R(lamp - 2, 10, 5, 5, "838075"); p.R(lamp - 4, 13, 9, 6, "817f72");
        p.R(lamp - 5, 19, 11, 5, "77786d"); p.R(lamp - 6, 24, 13, 3, "70736b");
        p.R(lamp - 3, 8, 7, 3, "3b474a"); p.R(lamp - 2, 9, 5, 2, "f3d9a1");
        p.R(lamp - 1, 11, 3, 1, "c4ae80");
        if (basement)
        {
            p.R(w - 9, 7, 2, h - 14, "788582"); p.R(w - 10, 16, 4, 2, "495557");
        }
    }

    private void DrawStairwell(int column, int lower, int width, int direction, Color trim)
    {
        var area = StairOpening(column, lower, width);
        float x = area.Position.X, w = area.Size.X;
        float floorY = -lower * Story - 6;
        int pixels = Mathf.RoundToInt(w);
        bool basement = lower < 0, alternate = lower % 2 == 0;
        var wall = Art($"stair-wall-{pixels}-{basement}-{alternate}", pixels, Story, p => PaintStairWall(p, basement, alternate));
        DrawTextureRect(wall, new Rect2(x, floorY - Story, w, Story), false);
        // Mark the last upper landing against the room interior.
        if (_passages[(column, lower + 1)].UpperOnly &&
            OwnerGame.RoomAt(column, lower + 1) != null)
        {
            float left = column * Bay, top = floorY - Story - 37;
            Rect(left, top, width, 37, "222e37");
            Rect(left + 2, top + 2, width - 4, 34, "525f63");
            Rect(left + 4, top + 8, width - 8, 28, "24303c");
            Rect(left + 6, top + 10, width - 12, 24, "3d5059");
            Rect(left + 8, top + 12, width - 16, 8, "84a0a9");
            Rect(left + 6, top + 23, width - 12, 1, "bfc9bf");
            Rect(left + width / 2 - 4, top + 4, 8, 2, direction == 0 ? "a7ead1" : "ffcd77");
            DrawLine(new(left, top + 37), new(left + width, top + 37), trim, 2);
        }
        int flights = direction == 0 ? 2 : 1;
        for (int flight = 0; flight < flights; flight++)
        {
            Vector2 start = direction == 0 ? StairPosition(area, lower, flight / 2f)
                : new Vector2(x + w * .09f, floorY);
            Vector2 end = direction == 0 ? StairPosition(area, lower, (flight + 1) / 2f)
                : new Vector2(x + w * .91f, floorY - Story);
            int steps = flights == 2 ? 10 : 14;
            DrawLine(start + new Vector2(0, 2), end + new Vector2(0, 2), C("282f33"), 3);
            for (int s = 0; s < steps; s++)
            {
                var a = start.Lerp(end, s / (float)steps);
                var b = start.Lerp(end, (s + 1) / (float)steps);
                DrawLine(a, new Vector2(b.X, a.Y), trim, 2);
                DrawLine(new Vector2(b.X, a.Y), b, C("8f9695"), 1);
                if (s % 3 == 0) DrawLine(a - new Vector2(0, 1), a - new Vector2(0, 9), C("bcc4c4"), 1);
            }
            DrawLine(start - new Vector2(0, 9), end - new Vector2(0, 9), C("e1e3db"), 1.5f);
            DrawLine(start - new Vector2(4, 0), start + new Vector2(4, 0), trim, 2);
        }
        if (direction != 0) Caption(new Vector2(x + 4, floorY - 5), OwnerGame.PairedEscalators ? "↑↓" : direction > 0 ? "↑" : "↓", 13, C("f2c789"));
    }
}
