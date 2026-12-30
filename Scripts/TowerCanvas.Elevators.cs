using Godot;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // Cars only share a drawing when their roofs land on the same screen row.
    // The full-size cab and all of its click targets use this same geometry.
    internal readonly record struct CarGroup(Rect2 Area, CarView[] Cars)
    {
        public int Count => Cars.Length;
        public int Occupied => Cars.Sum(c => c.PassengerCount);
        public int Capacity => Cars.Sum(c => c.Capacity);
        public bool Up => Cars.Any(c => c.Direction > 0);
        public bool Down => Cars.Any(c => c.Direction < 0);

        public Vector2 Target(int index) => new(Area.Position.X + (index + .5f) * Area.Size.X / Count, Area.GetCenter().Y);
        public CarView At(float x) => Cars[Math.Clamp((int)((x - Area.Position.X) * Count / Area.Size.X), 0, Count - 1)];
    }

    private IEnumerable<CarGroup> CarGroups(BankDefinition bank, IEnumerable<CarView> installed)
    {
        int width = OwnerGame.Session.Transport.LaneWidth(bank) * Bay;
        int rail = HighCapacityLift.IsLarge(bank.TypeId) ? 4 : 3;
        foreach (var row in installed.GroupBy(c => Mathf.RoundToInt((float)(-c.DrawFloor * Story - 52) * Zoom))
                     .OrderBy(row => row.Key))
        {
            var cars = row.OrderBy(c => c.Slot).ToArray();
            yield return new CarGroup(new Rect2(cars[0].X * Bay + rail, row.Key / Zoom, width - 2 * rail, 46), cars);
        }
    }

    internal CarGroup? CarDisplay(int bankId, int carId)
    {
        var transport = OwnerGame.Session.Transport;
        var bank = transport.Banks.FirstOrDefault(b => b.Definition.Id == bankId);
        var cars = transport.Cars;
        var car = cars.FirstOrDefault(c => c.BankId == bankId && c.CarId == carId);
        if (bank == null || car == null) return null;
        return CarGroups(bank.Definition, cars.Where(c => c.BankId == bankId && c.X == car.X))
            .First(g => g.Cars.Any(c => c.CarId == carId));
    }

    public Vector2? BankScreenPosition(int id, int carId = 1)
    {
        if (CarDisplay(id, carId) is not { } group) return null;
        int index = Array.FindIndex(group.Cars, c => c.CarId == carId);
        return Origin + group.Target(index) * Zoom;
    }

    private CarView? CarAtPoint(Vector2 point)
    {
        var local = (point - Origin) / Zoom;
        var transport = OwnerGame.Session.Transport;
        var banks = transport.Banks.ToDictionary(b => b.Definition.Id);
        CarView? closest = null;
        float distance = float.PositiveInfinity;
        foreach (var lane in transport.Cars.GroupBy(c => (c.BankId, c.X)))
        {
            if (!OwnerGame.ShowShaft(lane.Key.BankId)) continue;
            var bank = banks[lane.Key.BankId].Definition;
            if (local.X < lane.Key.X * Bay || local.X >= (lane.Key.X + transport.LaneWidth(bank)) * Bay) continue;
            foreach (var group in CarGroups(bank, lane))
            {
                if (!group.Area.HasPoint(local)) continue;
                float dy = Math.Abs(group.Area.GetCenter().Y - local.Y);
                if (dy >= distance) continue;
                distance = dy;
                closest = group.At(local.X);
            }
        }
        return closest;
    }

    private void DrawShaftCars(BankView bank, IEnumerable<CarView> installed)
    {
        var large = HighCapacityLift.Find(bank.Definition.TypeId);
        var groups = CarGroups(bank.Definition, installed).Where(g =>
            g.Area.Position.Y * Zoom + Origin.Y <= Size.Y && g.Area.End.Y * Zoom + Origin.Y >= 0).ToArray();
        foreach (var group in groups)
        {
            var front = group.Cars.MaxBy(c => (c.DriveEnabled, c.PassengerCount))!;
            if (large != null) DrawLargeCar(large, front, group.Area, bank.IsOutOfService);
            else DrawLiftCar(front, group.Area, bank.Definition.TypeId);
        }
        if (OwnerGame.Overlay == "Utilities") return;
        for (int i = 0; i < groups.Length; i++)
        {
            var group = groups[i];
            int selected = Array.FindIndex(group.Cars, c =>
                OwnerGame.SelectedBankId == c.BankId && (OwnerGame.SelectedCarId ?? 1) == c.CarId ||
                OwnerGame.SelectedPersonId is { } personId && c.PassengerIds.Contains(personId));
            // Cars a half-storey apart can pass each other without hiding
            // the next car's arrow under the preceding car's seat bar.
            bool crossing = i > 0 && group.Area.Position.Y - groups[i - 1].Area.Position.Y < 56 ||
                i + 1 < groups.Length && groups[i + 1].Area.Position.Y - group.Area.Position.Y < 56;
            DrawCarGauge(group, selected, crossing);
            if (selected >= 0) DrawRect(group.Area.Grow(1), C("b1f0cc"), false, 1.5f);
        }
    }

    private void DrawCarGauge(CarGroup group, int selected, bool crossing)
    {
        var area = group.Area;
        float x = area.Position.X, y = area.Position.Y, width = area.Size.X;
        int aboard = group.Occupied, seats = group.Capacity;
        float load = aboard / (float)seats;
        float bar = width - 2;
        float barY = y + (crossing ? 29 : 38);
        Rect(x, barY, width, 6, "081725");
        Rect(x + 1, barY + 1, bar, 4, "3f5664");
        if (aboard > 0) Rect(x + 1, barY + 1, Math.Max(1, bar * load), 4, load >= 1 ? "ff956b" : "79ebc3");

        bool up = group.Up, down = group.Down;
        float center = area.GetCenter().X;
        if (up || down)
        {
            int half = up && down ? 10 : 6;
            float arrowY = y + (crossing ? 8 : 1);
            Rect(center - half, arrowY, half * 2, 9, "091725");
            if (up) DrawCallArrow(center - (down ? 5 : 0), arrowY + 2, true);
            if (down) DrawCallArrow(center + (up ? 5 : 0), arrowY + 2, false);
        }
        if (Zoom < .55f) return;
        string value = width >= 45 ? $"{aboard}/{seats}" : aboard.ToString();
        var font = OwnerGame.Theme.DefaultFont;
        if (font.GetStringSize(value, fontSize: 10).X > width - 2) value = aboard.ToString();
        Rect(x, barY - 12, width, 12, "0a1a2bee");
        DrawString(font, new Vector2(x, barY - 2), value, HorizontalAlignment.Center, width,
            width < 30 && value.Length > 3 ? 8 : 10, Colors.White);
        if (group.Count < 2) return;
        float countY = y + (crossing ? -2 : -10);
        Rect(center - 10, countY, 20, 11, "123651");
        Caption(new Vector2(center - 7, countY + 9), $"×{group.Count}", 10, C("bef0ff"));
        if (Zoom < 1.45f) return;
        // The small lights double as position cues for picking parallel cars.
        for (int i = 0; i < group.Count; i++)
            Rect(group.Target(i).X - 1, y + 44, 2, 2, selected == i ? "9bffbe" : "45728b");
    }

    private void DrawCallArrow(float center, float top, bool up)
    {
        for (int i = 0; i < 4; i++)
            Rect(center - i - .5f, top + (up ? i : 3 - i), i * 2 + 1, 1, up ? "76e8ff" : "ffbc7b");
    }

    internal static Color QueueTint(long seconds)
    {
        var pink = C("ff9cbd");
        return seconds <= 12 * 60 ? Colors.White.Lerp(pink, Math.Max(0, seconds) / 720f)
            : pink.Lerp(C("ff3838"), Math.Min(1, (seconds - 720) / 1080f));
    }

    private const int QueueSpacing = 13;
    private readonly record struct QueueFigure(Vector2 Feet, bool Up, long Seconds, int Index, int LabelCount)
    {
        public Color Tint => QueueTint(Seconds);
    }
    private readonly Dictionary<long, QueueFigure> _queueFigures = [];

    // Keep the oldest calls at the door. Only the drawing is capped. The
    // inspector and Traffic overlay continue to count every waiting rider.
    private void PlaceElevatorQueues(long? focus) =>
        LayoutElevatorQueues(OwnerGame.Session.Transport.ElevatorQueue(), Zoom, OwnerGame.Overlay == "Utilities", focus);

    private void LayoutElevatorQueues(IEnumerable<ElevatorWait> calls, float zoom, bool utilities, long? focus = null)
    {
        _queueFigures.Clear();
        if (utilities) return;
        var lines = calls.GroupBy(q => (q.BankId, q.X, q.Floor, q.Direction)).ToArray();
        if (lines.Length == 0) return;
        RefreshPassages();
        int Edge(ElevatorWait q) => q.Direction > 0 ? q.X : q.X + _shaftWidths[q.BankId];
        var entrances = lines.Select(line => (line.Key.Floor, Edge(line.First()), line.Key.Direction)).ToHashSet();
        int limit = Math.Clamp(Mathf.CeilToInt(zoom * 6), 1, 10);
        foreach (var line in lines)
        {
            int floor = line.Key.Floor, edge = Edge(line.First());
            int side = line.Key.Direction > 0 ? -1 : 1;
            int bays = 0;
            // Look far enough to share a corridor fairly with an opposing line.
            while (bays * Bay < 2 * QueueSpacing * limit)
            {
                int x = edge + side * bays - (side < 0 ? 1 : 0);
                if (!OwnerGame.World.HasFloor(floor, x) || VisiblePassage(x, floor)) break;
                bays++;
            }
            int space = bays * Bay;
            if (entrances.Contains((floor, edge + side * bays, -line.Key.Direction))) space /= 2;
            int count = Math.Min(limit, space / QueueSpacing);
            if (count == 0) continue;
            var visible = line.OrderByDescending(q => q.Seconds).ThenBy(q => q.PersonId).Take(count).ToArray();
            if (focus is long id && !visible.Any(q => q.PersonId == id) && line.Any(q => q.PersonId == id))
                visible[^1] = line.First(q => q.PersonId == id);
            // Riders often arrive together. One bracket over the run conveys
            // their shared wait without repeating the same label ten times.
            int end = 0;
            for (int i = 0; i < visible.Length; i++)
            {
                var call = visible[i];
                var feet = new Vector2(edge * Bay + side * (7 + i * QueueSpacing), -floor * Story - 7);
                int labelCount = 0;
                if (i == end)
                {
                    end++;
                    while (end < visible.Length && DisplayAge(visible[end].Seconds) == DisplayAge(call.Seconds)) end++;
                    labelCount = end - i;
                }
                _queueFigures[call.PersonId] = new(feet, call.Direction > 0, call.Seconds, i, labelCount);
            }
        }
    }

    private static long DisplayAge(long age) => age < 60 ? age : age < 3600 ? age / 60 * 60 : age / 3600 * 3600;

    private void DrawQueueMark(QueueFigure figure)
    {
        var feet = figure.Feet;
        if (Zoom < 1.4f)
        {
            Rect(feet.X - 5, feet.Y - 38, 10, 7, "0b1c2f");
            DrawCallArrow(feet.X, feet.Y - 36, figure.Up);
            return;
        }
        if (figure.LabelCount == 0) return;
        long age = figure.Seconds;
        string elapsed = age < 60 ? $"{age}s" : age < 3600 ? $"{age / 60}m" : $"{age / 3600}h";
        float y = feet.Y - 42 - (figure.Index % 2) * 12;
        float left = feet.X - 11 + (figure.Index == 0 ? (figure.Up ? -4 : 4) : 0);
        if (figure.LabelCount > 1)
        {
            float span = (figure.LabelCount - 1) * QueueSpacing;
            float start = feet.X - (figure.Up ? span : 0);
            Rect(start, y + 5, span, 3, "0b1c2f");
            DrawLine(new(start, y + 6), new(start + span, y + 6), figure.Tint, 1);
            left = start + span * .5f - 6;
            Rect(left - 9, y, 10, 11, "0b1c2f");
            DrawCallArrow(left - 3, y + 4, figure.Up);
        }
        Rect(left, y, 22, 11, "0b1c2f");
        DrawString(OwnerGame.Theme.DefaultFont, new Vector2(left, y + 9), elapsed,
            HorizontalAlignment.Center, 22, 9, figure.Tint);
    }

    internal void VerifyElevatorQueues()
    {
        // Use the real River Gate landing and vary only the queue presented
        // to the renderer. The freight shaft bounds the right-hand line.
        var call = OwnerGame.Session.Transport.ElevatorQueue().First(q => q.BankId == 1);
        var crowd = Enumerable.Range(1, 15).SelectMany(i => new[]
        {
            call with { PersonId = i, Direction = 1, Seconds = i * 120 },
            call with { PersonId = 100 + i, Direction = -1, Seconds = i * 120 }
        }).ToArray();
        try
        {
            LayoutElevatorQueues(crowd, 2.4f, false);
            int left = call.X * Bay, right = left + _shaftWidths[call.BankId] * Bay;
            var up = _queueFigures.Values.Where(q => q.Up).ToArray();
            var down = _queueFigures.Values.Where(q => !q.Up).ToArray();
            if (up.Length != 10 || up.Any(q => q.Feet.X >= left) || down.Length != 4 ||
                down.Any(q => q.Feet.X < right || q.Feet.X >= right + 2 * Bay))
                throw new InvalidOperationException("Landing lines exceeded the available floor or faced the wrong way.");
            if (_queueFigures[15].Index != 0 || !_queueFigures[15].Tint.IsEqualApprox(C("ff3838")) ||
                !_queueFigures[6].Tint.IsEqualApprox(C("ff9cbd")) || _queueFigures.ContainsKey(5))
                throw new InvalidOperationException("Landing figures lost their wait order or elapsed-time colors.");
            LayoutElevatorQueues(crowd, .5f, false);
            if (_queueFigures.Count != 6) throw new InvalidOperationException("Zoom did not limit the two landing lines.");
            LayoutElevatorQueues(crowd, 2.4f, true);
            if (_queueFigures.Count != 0) throw new InvalidOperationException("Landing figures covered the Utilities overlay.");
        }
        finally { PlaceElevatorQueues(OwnerGame.SelectedPersonId); }
    }
}
