using Godot;
using System.Text.Json;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

/// <summary>The room and scheduled performance determine the film. Browsing cannot change a ticket.</summary>
internal static class CinemaFilms
{
    internal const int Count = 50;
    internal const int Frames = 48;
    internal const int Fps = 8;
    internal static readonly Vector2 Screen = new(12, 43);
    internal static readonly string[] Titles = ReadTitles();

    private static string[] ReadTitles()
    {
        var titles = JsonSerializer.Deserialize<string[]>(
            Godot.FileAccess.GetFileAsString("res://Data/cinema-films.json"));
        if (titles == null || titles.Length != Count || titles.Any(string.IsNullOrWhiteSpace) ||
            titles.Distinct(StringComparer.OrdinalIgnoreCase).Count() != Count)
            throw new InvalidDataException("The Cinema needs 50 unique film titles.");
        return titles;
    }

    // Seven daily slots from 10:15 to 22:15. A manager can stagger them by up to
    // 30 minutes. Use the actual start, even in a restored or staggered show.
    internal static int At(GameSession session, long roomId, long start)
    {
        long local = start + session.ClockOriginSeconds;
        long day = local / 86400;
        long slot = (local / 3600 % 24 - 10) / 2;
        return (int)((roomId % Count + 7 * day + slot) % Count);
    }

    internal static int Current(GameSession session, long roomId) =>
        At(session, roomId, session.LastLeisureStart(roomId) ?? session.Tick);

    internal static Texture2D Frame(int film, int phase) =>
        RoomSprites.Get("cinema-films", $"film-{film + 1:00}-{phase}");

    internal static int Phase(double seconds) => (int)(seconds * Fps % Frames);
}
