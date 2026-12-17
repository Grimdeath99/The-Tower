using Godot;

namespace VerticalDistrict.Game;

internal static partial class SubwayArt
{
    private const int Flight = 88, Landing = 34, TwoFlights = Flight * 2 + Landing;
    private const int Hall = 81, PlatformRun = Hall + 2 * TwoFlights;
    internal const int Circuit = Hall + PlatformRun + 2 * TwoFlights;

    // Each stair pair has two 36-pixel runs and a 16-pixel half-landing.
    // Riders stand on the treads instead of cutting through the landings.
    private static int Drop(int run)
    {
        int steps = (Math.Min(36, run) + Math.Max(0, run - 52)) / 3;
        return (steps * 8 + 1) / 3;
    }

    internal static (int X, int Y, bool Left) AtDistance(int d)
    {
        if (d < Hall) return (246 + d, 49, false);
        if (d >= Hall + TwoFlights && d < Circuit - TwoFlights)
            return (537 - (d - Hall - TwoFlights), 177, true);
        bool descending = d < Hall + TwoFlights;
        int run = descending ? d - Hall : Circuit - d;
        int y = 49 + Drop(Math.Min(run, Flight)) + Drop(Math.Max(0, run - Flight - Landing));
        return (descending ? 327 + run : 246 - run, y, false);
    }

    private static readonly Texture2D?[,,] Walkers = new Texture2D?[16, 2, 7];
    private static Texture2D Commuter(int style, bool left, int step) =>
        Walkers[style, left ? 1 : 0, step] ??=
            RoomSprites.Get("subway", $"rider-{style}-{(left ? "left" : "right")}-{step}");

    private static void DrawTravellers(CanvasItem surface, Vector2 origin, string city, int t, int busy, bool still, Color tint)
    {
        // The schedule selects the number of open boarding queues, how many
        // rows alight, and the background traffic between trains.
        var (doors, waves, circuit, concourse, upstairs) = busy switch
        {
            1 => (2, 1, 4, 1, 2),
            2 => (4, 2, 12, 4, 4),
            3 => (6, 2, 19, 7, 6),
            4 => (6, 3, 28, 11, 10),
            _ => (6, 4, 38, 16, 14)
        };
        // A packed station uses at most 140 representative sprites. Four
        // tightly spaced rows fit between adjacent doors (56 pixels apart).
        int spacing = busy >= 5 ? 14 : 18;
        int boardingRows = busy >= 5 ? 3 : busy >= 4 ? 2 : 1;
        void Rider(int x, int y, int id, bool left, int pose = -1, float opacity = 1)
        {
            int frame = pose >= 0 ? pose : still ? 4 : (t / 6 + id) & 3;
            surface.DrawTexture(Commuter(id & 15, left, frame), origin + new Vector2(x - 8, y - 29),
                opacity == 1 ? tint : new Color(tint, tint.A * opacity));
        }
        void Wait(int x, int y, int id, bool left) =>
            Rider(x, y, id, left, (t + id * 31) % Cycle < 260 ? 6 : 4);

        // These are railway passengers. Only the simulation can admit
        // customers through the actual tower entrance or generate receipts.
        Wait(56, 46, 2, true);
        Rider(236, 177, 6, false, 5);
        if (busy >= 2)
        {
            Wait(514, 46, 7, false);
            Wait(302, 109, 12, true);
            Rider(398, 177, 15, true, 5);
        }
        if (busy >= 3)
        {
            Wait(538, 46, 1, true);
            Wait(251, 109, 5, false);
            Wait(595, 109, 14, true);
            Rider(260, 177, 3, true, 5);
        }
        if (busy >= 4)
        {
            Wait(75, 46, 10, true);
            Wait(555, 46, 4, false);
            Wait(271, 109, 0, true);
            Wait(73, 109, 8, false);
            Wait(327, 109, 9, true);
            Rider(362, 177, 11, false, 5);
            Rider(374, 177, 1, false, 5);
        }
        if (busy >= 5)
        {
            // Fill the ticket banks, lockers, gates and remaining seats
            // while keeping the platform countdown and stair entries clear.
            Wait(96, 46, 13, true);
            Wait(487, 46, 3, false);
            Wait(588, 46, 15, true);
            Wait(53, 109, 6, false);
            Wait(231, 109, 14, false);
            Wait(491, 109, 2, false);
            Wait(564, 109, 1, true);
            Wait(594, 174, 4, true);
            Wait(612, 174, 10, true);
            Rider(224, 177, 7, false, 5);
            Rider(248, 177, 9, true, 5);
            Rider(272, 177, 12, true, 5);
            Rider(386, 177, 2, false, 5);
            Rider(410, 177, 8, true, 5);
        }

        // Trace a journey from an open door to the street stairs, or in
        // reverse for riders who queue on the platform before the train arrives.
        void Exchange(int door, int age, int id, int row, bool exiting)
        {
            if (age < 0) return;
            int side = door < Width / 2 ? -1 : 1;
            int reach = side < 0 ? door - 36 : 537 - door;
            int queue = 16 + row * spacing;
            int distance = exiting ? age : age - Math.Clamp(age - queue, 0, 60);
            bool left = exiting == (side < 0);
            if (distance <= reach)
            {
                int y = 156 + Math.Min(exiting ? 21 : 16, distance);
                if (!exiting) y += Math.Max(0, 5 - (reach - distance));
                Rider(door + side * distance, y, id, left, !exiting && distance == queue ? 4 : -1,
                    Math.Min(1, age / 5f));
                return;
            }
            int ascent = distance - reach;
            if (ascent <= TwoFlights)
            {
                var (x, y, _) = AtDistance(side < 0 ? Circuit - TwoFlights + ascent : Hall + TwoFlights - ascent);
                Rider(x, y, id, !left);
                return;
            }
            int across = ascent - TwoFlights, run = side < 0 ? 56 : 88;
            int climb = Math.Max(0, across - run);
            if (climb < 19)
                Rider((side < 0 ? 246 : 327) + side * Math.Min(across, run), 49 - climb, id, left,
                    opacity: Math.Min(1, (19 - climb) / 8f));
        }
        // All rows cross the sill during the fully open part of the dwell.
        for (int i = 0; i < doors; i++)
        {
            int door = i % 2 == 0 ? 126 + i / 2 * 56 : 462 - i / 2 * 56;
            for (int row = 0; row < boardingRows; row++)
                Exchange(door, (92 + row * spacing - i + Cycle - t) % Cycle, 9 + i + row * 5, row, false);
            for (int row = 0; row < waves; row++)
                Exchange(door, t - 19 - i - row * spacing, 3 + i + row * 7, row, true);
        }

        // Offset each walker along a continuous route so pausing or loading
        // a save reproduces the same step, even at the wrap point.
        for (int i = 0; i < circuit; i++)
        {
            int d = (t * Circuit / Cycle + i * Circuit / circuit + 13 * i % 11) % Circuit;
            var (x, y, left) = AtDistance(d);
            Rider(x, y, i, left);
        }
        surface.DrawTexture(Handrails(city), origin, tint);
        for (int i = 0; i < concourse; i++)
        {
            int d = (t * 9 / 5 + i * 1080 / concourse) % 1080;
            Rider(52 + Math.Min(d, 1080 - d), d >= 540 ? 115 : 111, i + 6, d >= 540);
        }

        // Walk between the upper ticket banks and the stair entrances.
        for (int i = 0; i < upstairs; i++)
        {
            int distance = (t * 3 / 5 + i / 2 * 360 / (upstairs / 2) + i % 2 * 39) % 360;
            int dir = i % 2 == 0 ? 1 : -1;
            int x = (dir == 1 ? 66 : 507) + dir * Math.Min(distance, 360 - distance);
            Rider(x, distance >= 180 ? 51 : 48, i + 8, (distance >= 180) == (dir == 1));
        }
    }
}
