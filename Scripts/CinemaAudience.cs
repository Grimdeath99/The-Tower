using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

internal static class CinemaAudience
{
    internal const int Capacity = 230, Stalls = 150;
    private static readonly Vector2[] Spots = BuildSeats();
    private static readonly Texture2D?[,] Poses = new Texture2D?[17, 12];

    // Traversal goes back to front on each deck. Consecutive tickets spread over
    // both decks. The permutation is independent of which guests happen to arrive.
    internal static int Place(int slot) => (slot * 71 + 40) % Capacity;
    internal static Vector2 Seat(int slot, bool compact = false) => Position(Place(slot), compact);
    private static Vector2 Position(int place, bool compact) => compact
        ? new Vector2(24 + place % 23 * 5, 75 + place / 23 * 4) : Spots[place];

    private static Vector2[] BuildSeats()
    {
        var seats = new Vector2[Capacity];
        for (int n = 0; n < Capacity; n++)
        {
            bool upper = n >= Stalls;
            int local = upper ? n - Stalls : n, columns = upper ? 20 : 25;
            int back = (upper ? 3 : 5) - local / columns;
            double t = local % columns / (double)(columns - 1);
            double x = upper ? 183 + back * 8 + t * (127 - 8 * back)
                             : 57 + back * 10 + t * (243 - 13 * back);
            double y = upper ? 114 - (x - 183) * .168 - 5.3 * back
                             : 180 - Math.Pow((x - 57) / 243, 1.36) * 22 - 4.9 * back;
            seats[n] = new Vector2((float)Math.Round(x), (float)Math.Round(y));
        }
        return seats;
    }

    // One beat per eighth second. People shift, blink, drink and eat on their own
    // schedules. A crowded house can also share a staggered reaction to the film.
    internal static int Pose(int beat, int seat, int occupied)
    {
        if (beat < 0) return 0;
        int offset = seat * 73 + 19;
        int response = (beat + 96 - offset % 7) % 96;
        if (occupied >= 80 && offset % Capacity < occupied / 2 && response is >= 39 and <= 46)
            return occupied >= 155 && seat % 2 == 0 ? 8 + response % 2 : 10 + response % 2;
        return ((beat + offset) % 79) switch
        {
            2 or 5 => 1,
            3 or 4 => 2,
            9 or 57 => 4,
            18 or 21 when seat % 3 == 0 => 5,
            19 or 20 when seat % 3 == 0 => 6,
            37 or 38 when seat % 3 == 1 => 7,
            61 or 63 => 1,
            62 => 3,
            _ => 0
        };
    }

    private static void DrawSeats(CanvasItem surface, Vector2 origin, float scale, bool compact,
        ReadOnlySpan<long> guests, int count, int beat)
    {
        for (int n = 0; n < Capacity; n++)
        {
            if (guests[n] == 0) continue;
            int variant = (int)(guests[n] % 17);
            int pose = Pose(beat, n, count);
            var art = Poses[variant,pose] ??= RoomSprites.Get("cinema-audience", $"look-{variant}-{pose}");
            var size = compact ? new Vector2(5, 6) : new Vector2(9, 12);
            var p = Position(n, compact) - new Vector2(Mathf.Floor(size.X / 2), size.Y);
            var light = new Color(.86f, .86f, .93f);
            surface.DrawTextureRect(art, new Rect2(origin + p * scale, size * scale), false, light);
        }
    }

    internal static void Live(CanvasItem surface, Vector2 origin, RoomPresentation view, GameSession game, int beat)
    {
        Span<long> guests = stackalloc long[Capacity];
        guests.Clear();
        int seated = 0;
        foreach (var person in view.Occupants)
        {
            if (game.LeisureSlotFor(person.Id) is not int slot) continue;
            guests[Place(slot)] = person.Id;
            seated++;
        }
        DrawSeats(surface, origin, 1, view.Room.LegacyCinema, guests, seated, beat);
    }

    internal static void Sample(CanvasItem surface, Vector2 origin, float scale, int count, int beat)
    {
        Span<long> guests = stackalloc long[Capacity];
        guests.Clear();
        for (int slot = 0; slot < count; slot++) guests[Place(slot)] = slot * 5 + 3;
        DrawSeats(surface, origin, scale, false, guests, count, beat);
    }
}
