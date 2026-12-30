using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // Enclosed shafts obscure furniture. Open stair flights leave the room visible.
    // Index physical bays only. Landing clearances and spacing still show room art.
    private readonly Dictionary<(int X, int Floor), int> _passages = [];
    private readonly Dictionary<int, int> _shaftWidths = [];
    private TransportSystem? _passageTransport;
    private int _passageVersion, _passageWorldVersion;
    private readonly Dictionary<(int X, int Floor), (int Base, int Height)> _lobbyStairRuns = [];

    // The lower landing determines the view. The whole opening must fit inside
    // one lobby, including its open upper levels. B1 entering G stays side-on.
    private readonly Dictionary<(int X, int Floor), (int End, int Base, int Height)> _lobbyOpenings = [];

    internal bool UsesLobbyEscalator(int x, int lower, int widthBays)
    {
        RefreshPassages();
        return _lobbyOpenings.TryGetValue((x, lower), out var hall) && x + widthBays <= hall.End;
    }

    internal (int Base, int Height) VisibleStairRun(int x, int lower)
    {
        RefreshPassages();
        return _lobbyStairRuns.GetValueOrDefault((x, lower), (lower, 1));
    }

    private void RefreshPassages()
    {
        var transport = OwnerGame.Session.Transport;
        if (_passageTransport == transport && _passageVersion == transport.TopologyVersion &&
            _passageWorldVersion == OwnerGame.World.TopologyVersion) return;
        _passageWorldVersion = OwnerGame.World.TopologyVersion;
        _passageTransport = transport;
        _passageVersion = transport.TopologyVersion;
        _lobbyOpenings.Clear();
        void IndexHall(int first, int end, int bottom, int height)
        {
            for (int bay = first; bay < end; bay++)
            for (int floor = bottom; floor < bottom + height; floor++)
                _lobbyOpenings[(bay, floor)] = (end, bottom, height);
        }
        foreach (var room in OwnerGame.World.Rooms)
            if (room.DefinitionId == "lobby")
                IndexHall(room.X, room.X + OwnerGame.World.RoomWidth(room), room.Floor, OwnerGame.World.RoomHeight(room));
        foreach (var hall in OwnerGame.World.SkyStructures)
            if (!hall.IsBridge)
                IndexHall(hall.X, hall.End, hall.Floor, hall.Height);
        _passages.Clear();
        _shaftWidths.Clear();
        foreach (var bank in transport.Banks)
        {
            _shaftWidths.Add(bank.Definition.Id, transport.LaneWidth(bank.Definition));
            foreach (var part in transport.FootprintsFor(bank.Definition))
            {
                if (part.Channel != PlacementChannel.TransportInstallation) continue;
                for (int bay = part.X; bay < part.X + part.Width; bay++)
                for (int floor = part.Floor; floor < part.Floor + part.Height; floor++)
                    _passages[(bay, floor)] = bank.Definition.Id;
            }
        }
        // A complete aligned stack shares one sprite, even when built flight by flight
        // or loaded from a save. Missing flights leave the others individually visible.
        _lobbyStairRuns.Clear();
        var flights = new HashSet<(int X, int Lower, bool Belt)>();
        foreach (var stair in transport.Stairs)
            if (transport.ConnectionWidth(stair) * Bay == StairWidth)
                flights.Add((stair.X, stair.LowerFloor, stair.Direction != 0));
        foreach (var (x, lower, belt) in flights)
        {
            if (!_lobbyOpenings.TryGetValue((x, lower), out var hall) || hall.Base != lower ||
                hall.Height is not (2 or 3) || x + StairWidth / Bay > hall.End ||
                !flights.Contains((x, lower + 1, belt)) ||
                hall.Height == 3 && !flights.Contains((x, lower + 2, belt))) continue;
            // Separate stacks can share an axis, e.g. a street hall and several
            // transfer halls directly above it. Index every rider's current leg.
            for (int level = lower; level < lower + hall.Height; level++)
                _lobbyStairRuns[(x, level)] = (lower, hall.Height);
        }
    }

    private bool VisiblePassage(int bay, int floor) =>
        OwnerGame.ActiveTool != "inspect-room" && _passages.TryGetValue((bay, floor), out int bank) && OwnerGame.ShowShaft(bank);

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
        if (width == 3 * Bay) return CoreOpening(bay, floor, width);
        bool Clear(int x, int level) => OwnerGame.World.HasFloor(level, x) && OwnerGame.RoomAt(x, level) == null
            && OwnerGame.World.SkyAt(x, level) == null
            && !OwnerGame.Session.Transport.Occupies(x, level);
        // Two separate flights can trim into the same empty bay from opposite sides.
        float Apron(int x) => Clear(x, floor) && Clear(x, floor + 1) ? Bay * .45f : 0;

        int right = bay + width / Bay;
        float leftApron = Apron(bay - 1), rightApron = Apron(right);
        return new Rect2(bay * Bay - leftApron, -(floor + 1) * Story, width + leftApron + rightApron, Story);
    }

    private void DrawLiftShaft(BankView bank, int column, int floor, int width, bool door)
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
        if (door)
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

    private void DrawLiftCar(CarView car, Rect2 body, string type)
    {
        float x = body.Position.X, y = body.Position.Y, w = body.Size.X, h = body.Size.Y;
        bool disabled = car.IsOutOfService || car.PowerLost || car.State == CarState.OutOfService;
        string trim = type switch { "deluxe" => "efc977", "freight" or "service" => "f0a363", _ => "91acba" };
        DrawRect(body.Grow(1), C("0c151c"));
        DrawRect(body, C(disabled ? "8a7973" : trim));
        Rect(x + 1, y + 1, w - 2, 3, disabled ? "af9690" : "d4f4fa");
        Rect(x + 2, y + 5, w - 4, h - 9, disabled ? "514d50" : type == "deluxe" ? "4b4269" : "426e86");
        Rect(x + 3, y + 6, w - 6, 4, disabled ? "665d60" : "96c7da");
        Rect(x + 4, y + 11, Math.Max(1, w * .28f), h - 17, disabled ? "77676b" : "6798ae");
        Rect(x + w * .68f, y + 10, Math.Max(1, w * .13f), h - 19, disabled ? "77676b" : "86b9cc");
        if (car.State is CarState.Opening or CarState.Unloading or CarState.Boarding)
        {
            Rect(x + w * .29f, y + 9, w * .42f, h - 14, "29444e");
            Rect(x + w * .32f, y + 10, w * .35f, 4, "c1b19a");
        }
        else Rect(x + w * .5f, y + 6, 1, h - 10, "2c485b");
        if (!disabled && type is ("freight" or "service"))
            for (float i = 3; i < w - 3; i += 5)
                DrawLine(new Vector2(x + i, y + 5), new Vector2(x + i + 2, y + 8), C("2c3944"), 2);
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
    }

    private static Vector2 StairPosition(Rect2 bounds, int floor, double progress)
    {
        float t = (float)Math.Clamp(progress, 0, 1);
        if (bounds.Size.X == 3 * Bay)
        {
            // The first and last three bays line up on every stacked flight.
            // Sixteen 3 × 2 treads lead to a short horizontal half landing.
            float rise = t <= .5f ? t * 2 : 2 - t * 2;
            float run = Math.Min(1, rise * 1.125f);
            float y = (t <= .5f ? run : 2 - run) * 32;
            return new Vector2(bounds.Position.X + 13 + 54 * rise, -floor * Story - 7 - y);
        }
        float x = bounds.Position.X + bounds.Size.X * (.11f + .78f * (1 - Math.Abs(2 * t - 1)));
        return new Vector2(x, -(floor + t) * Story - 6);
    }

    // Treads and glass rails are separate transparent layers, with passengers between them.
    private const int StairWidth = 3 * Bay;
    private readonly record struct FlightArt(int X, int Lower, int Floors, int Direction, int Width, bool PowerLost = false);
    private readonly List<FlightArt> _visibleFlights = [];
    private readonly Texture2D?[] _stairSheets = new Texture2D?[3];
    private readonly Texture2D?[] _escalatorSheets = new Texture2D?[3];

    private Texture2D? _narrowEscalator, _sideEscalator;

    private void DrawFlightLayer(FlightArt flight, int layer, Color tint)
    {
        bool belt = flight.Direction != 0;
        var sheets = belt ? _escalatorSheets : _stairSheets;
        int height = Story * flight.Floors + (belt ? 24 : 20);
        bool side = belt && !UsesLobbyEscalator(flight.X, flight.Lower, flight.Width / Bay);
        bool narrow = belt && !side && flight.Width == Bay;
        var sheet = side ? (_sideEscalator ??= GD.Load<Texture2D>("res://Assets/Cutaway/escalator-side.png"))
            : narrow ? (_narrowEscalator ??= GD.Load<Texture2D>("res://Assets/Cutaway/escalator-narrow.png"))
            : (sheets[flight.Floors - 1] ??= LoadFlightSheet(belt, flight.Floors));
        int phase = belt && !flight.PowerLost && RoomMotion ? (int)(_decorSeconds * 12) % 8 : 0;
        int sourceWidth = narrow ? Bay : StairWidth;
        var target = new Rect2(flight.X * Bay, -flight.Lower * Story - height, flight.Width, height);
        int row = side ? flight.Lower & 1 : 0;
        var source = new Rect2((phase * 2 + layer) * sourceWidth, row * height, sourceWidth, height);
        DrawTextureRectRegion(sheet, target, source, tint);
    }

    private static Texture2D LoadFlightSheet(bool belt, int floors)
    {
        string family = belt ? "escalator" : "stairs";
        string suffix = floors == 1 ? "" : $"-{floors}";
        return GD.Load<Texture2D>($"res://Assets/Cutaway/{family}{suffix}.png");
    }

    private void DrawStairwell(int column, int lower, int width, int direction, Color trim, int floors, bool powerLost)
    {
        if (width == StairWidth || direction != 0)
        {
            var flightArt = new FlightArt(column, lower, floors, direction, width, powerLost);
            DrawFlightLayer(flightArt, 0, Colors.White);
            _visibleFlights.Add(flightArt);
            return;
        }

        // Keep pre-expansion stairs within their original opening.
        var area = StairOpening(column, lower, width);
        for (int flight = 0; flight < 2; flight++)
        {
            Vector2 start = StairPosition(area, lower, flight / 2f);
            Vector2 end = StairPosition(area, lower, (flight + 1) / 2f);
            const int steps = 10;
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
    }
}
