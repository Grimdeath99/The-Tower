using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

internal static class LeisureArt
{
    internal static int PreviewFrame(FacilityDefinition d, double seconds) =>
        (int)(seconds * (d.Id == "indoor-sky-wheel" ? 9 : 6)) % Cycle(d.Id);

    private static int Cycle(string id) => id switch
    {
        "indoor-sky-wheel" => 96,
        "badminton-court" or "climbing-gym" or "mirror-maze" or "multiplex-cinema" => 16,
        _ => 8
    };

    // The full-size Cinema uses its tower pixels for previews to keep the screen
    // and recliners in proportion. Other venues have separate 40 × 48 card art.
    internal static Vector2I PreviewSize(FacilityDefinition d) => d.Id == "multiplex-cinema"
        ? new(429, 184) : new(d.Width * LeisureCatalog.BayPixels, d.Height * LeisureCatalog.FloorPixels);

    // Close the curtains once, then leave them shut while the aisle lights cycle.
    internal const int CinemaDark = 16;
    internal static int CinemaClosedFrame(double elapsedSeconds) => elapsedSeconds < 2
        ? Math.Max(0, (int)(elapsedSeconds * 8))
        : CinemaDark + (int)((elapsedSeconds - 2) * 4) % 16;

    internal const int CinemaBuildFrames = 48;
    internal const int CinemaBuildStill = 16;
    internal const double CinemaBuildPreviewSeconds = 6;

    internal static int CinemaBuildFrame(double progress, bool motion) => motion
        ? Math.Min(CinemaBuildFrames - 1, (int)(Math.Clamp(progress, 0, 1) * CinemaBuildFrames))
        : CinemaBuildStill;

    internal static Texture2D Preview(FacilityDefinition d, int frame = 0, string state = "quiet")
    {
        int phase = state == "closed" && d.Id == "multiplex-cinema" ? Math.Clamp(frame, 0, 31)
            : state == "construction" && d.Id == "multiplex-cinema" ? Math.Clamp(frame, 0, CinemaBuildFrames - 1)
            : state is "some" or "busy" ? frame % Cycle(d.Id) : 0;
        return RoomSprites.Get(d.Id, $"catalog-{state}-{phase}");
    }

    internal static Texture2D Interior(LeisureVenue venue, int frame, string state, int staff, bool legacyCinema = false)
    {
        if (state == "closed" && venue.Id == "multiplex-cinema" && !legacyCinema)
            return RoomSprites.Get(venue.Id, $"tower-closed-staff0-{Math.Clamp(frame, 0, 31)}");
        if (state == "construction" && venue.Id == "multiplex-cinema" && !legacyCinema)
            return RoomSprites.Get(venue.Id, $"tower-construction-staff0-{Math.Clamp(frame, 0, CinemaBuildFrames - 1)}");

        // Other venues use the shared shutter overlay. The
        // eight identical wheel cabins repeat after one eighth of a turn.
        if (state is "vacant" or "construction" or "closed") staff = 0;
        staff = Math.Clamp(staff, 0, venue.Staff);
        if (state == "closed") state = "quiet";
        if (state == "busy") state = "some";
        int period = venue.Id == "indoor-sky-wheel" ? 12 : Cycle(venue.Id);
        int phase = state == "some" ? frame % period : 0;
        string prefix = legacyCinema ? "legacy-tower" : "tower";
        return RoomSprites.Get(venue.Id, $"{prefix}-{state}-staff{staff}-{phase}");
    }

    // Markers are returned at the foot of the standing figure or the lower
    // edge of a seated sprite. The host's seated hip is seven pixels above it.
    internal static Vector2 Marker(FacilityDefinition d, int slot, int frame = 0, bool tower = false) =>
        Point(d.Id, slot, frame % Cycle(d.Id), tower);

    private static Vector2 Point(string id, int i, int f, bool tower)
    {
        int side = i % 2 == 0 ? -1 : 1;
        int n = i / 2;
        return id switch
        {
            "cardio-club" => new(29 + 34*i, 39),
            "yoga-studio" => new(27 + 28*i, 43),
            "cycling-studio" => new(31 + 35*i, 42),
            "strength-gym" => new(29 + 30*i, 43),
            "climbing-gym" => new(33 + 35*i, 38 + i%3*12 + Math.Abs((f+i*5)%16-8)*3),
            "badminton-court" => new(120 + side*(55+n*30), 90 - n*6),
            "video-arcade" => new(27 + 34*i, 43),
            "board-game-room" => new(47 + 66*n + 18*side, 43),
            "billiards-hall" => new(29+i*29, 43),
            "rhythm-arcade" => new(46 + i*55, 42),
            "bowling-club" => new(37 + i*54, 43),
            "esports-arena" => new(37 + i*41, 90),
            "karaoke-room" => new(i switch { 0 => 51, 1 => 89, _ => 106 }, 43),
            "comedy-club" => new(63 + i*17, 43),
            "multiplex-cinema" => CinemaAudience.Seat(i),
            "jazz-club" => new(89 + i*19, 90 - i*3),
            "playhouse" => new(70 + 17*i, 90 - i*3),
            "grand-concert-hall" => new(84 + 17*i, 137 - 4*i),
            "photo-studio" => new(39 + i*52, 43),
            "mirror-maze" => new(31 + i*35 + (Math.Abs((f+i*3)%16-8)-4)*2, 42 - i%2*4),
            "mini-golf" => new(27 + i*38, 43),
            "observation-deck" => new(33 + i*27, 90),
            "planetarium" => new(35 + i*19, 90 - Math.Abs(5-i)*3),
            "indoor-sky-wheel" => Cabin(i, f, tower) + new Vector2(0, 10),
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Missing leisure marker")
        };
    }

    private static Vector2 Cabin(int i, int frame, bool tower)
    {
        double angle = ((i*12+frame)%96) * Math.Tau / 96;
        return new Vector2(160 + (tower ? 100 : 52)*(float)Math.Sin(angle), 66 + 52*(float)Math.Cos(angle)).Round();
    }

    internal static bool Seated(string id, int i) => id switch
    {
        "karaoke-room" => i > 0,
        "board-game-room" or "cycling-studio" or "esports-arena" or "comedy-club" or "multiplex-cinema"
        or "jazz-club" or "playhouse" or "grand-concert-hall" or "photo-studio" or "planetarium"
        or "indoor-sky-wheel" => true,
        _ => false
    };

    internal static bool FaceLeft(string id, int i) => id switch
    {
        "badminton-court" or "board-game-room" or "billiards-hall" => i%2 != 0,
        "comedy-club" or "jazz-club" or "playhouse" or "grand-concert-hall" => true,
        "multiplex-cinema" => true,
        "planetarium" => i >= 5,
        "karaoke-room" => i > 0,
        _ => false
    };
}
