using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

// One local coordinate system per venue. In the tower only the fixtures and
// staffed posts are painted here. Visitors belong to TowerCanvas.PersonVisuals.
internal static partial class LeisureArt
{
    private readonly record struct Key(string Id, bool Tower, int Phase, string State, int Staff, int Seats);
    private static readonly Dictionary<Key, Texture2D> Frames = [];

    internal static int PreviewFrame(FacilityDefinition d, double seconds) =>
        (int)(seconds * (d.Id == "indoor-sky-wheel" ? 9 : 6)) % Cycle(d.Id);

    private static int Cycle(string id) => id switch
    {
        "indoor-sky-wheel" => 96,
        "badminton-court" or "climbing-gym" or "mirror-maze" or "multiplex-cinema" => 16,
        _ => 8
    };

    internal static Texture2D Preview(FacilityDefinition d, int frame = 0, string state = "quiet", int[]? slots = null)
    {
        var venue = d.Leisure!;
        int count = state switch { "busy" => venue.Capacity, "some" => Math.Min(2, venue.Capacity / 2), _ => 0 };
        int mask = (1 << count) - 1;
        if (slots != null && state is "busy" or "some")
        {
            mask = 0;
            foreach (int i in slots)
                if (i >= 0 && i < venue.Capacity) mask |= 1 << i;
        }
        // Arbitrary live subsets do not accumulate as textures in the gallery cache.
        return Render(venue, false, frame, state, state is "busy" or "some" ? venue.Staff : 0, mask, slots == null);
    }

    internal static Texture2D Interior(LeisureVenue venue, int frame, string state, int staff) =>
        Render(venue, true, frame, state, staff, 0, true);

    private static Texture2D Render(LeisureVenue venue, bool tower, int frame, string state, int staff, int seats, bool cache)
    {
        if (state is "vacant" or "construction" or "closed") staff = 0;
        if (state is not ("some" or "busy")) frame = 0;
        if (tower && state is "closed" or "busy") state = state == "closed" ? "quiet" : "some";
        // Identical cabins every 45 degrees. Rider bindings travel the full 360.
        frame %= venue.Id == "indoor-sky-wheel" && seats == 0 ? 12 : Cycle(venue.Id);
        var key = new Key(venue.Id, tower, frame, state, staff, seats);
        if (cache && Frames.TryGetValue(key, out var saved)) return saved;
        using var pixels = new TowerCanvas.PixelArt(venue.Width * 40, venue.Height * 48);
        var painter = new Painter(pixels, key);
        painter.Draw(venue);
        if (tower) painter.Project();
        Texture2D texture = pixels.Finish();
        if (cache) Frames.Add(key, texture);
        return texture;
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
            "multiplex-cinema" => new(47 + i*19, 90 - 3*Math.Abs(5-i)),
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
        "multiplex-cinema" or "planetarium" => i >= 5,
        "karaoke-room" => i > 0,
        _ => false
    };

    private sealed partial class Painter(TowerCanvas.PixelArt pixels, Key key) : CutawayPainter(pixels, key.Tower)
    {
        private readonly int f = key.Phase;
        private readonly bool live = key.State is "some" or "busy";
        internal void Draw(LeisureVenue venue)
        {
            if (key.State is "construction" or "vacant")
            {
                Shell(key.State == "construction");
                return;
            }
            switch (venue.Group)
            {
                case "Fitness": Fitness(); break;
                case "Games": Games(); break;
                case "Shows": Shows(venue.Capacity); break;
                case "Attractions": Attractions(); break;
                default: throw new ArgumentOutOfRangeException(nameof(venue));
            }
            for (int i=0;i<venue.Capacity;i++)
            {
                if ((key.Seats & (1<<i)) == 0) continue;
                var point = Point(key.Id, i, f, key.Tower);
                Figure((int)point.X,(int)point.Y,i,false,Seated(key.Id,i),FaceLeft(key.Id,i));
            }
            FinishFrame(key.State == "closed");
        }

        protected override void Builder(int x,int y,int index) => Figure(x,y,index,true);

        private void Figure(int x,int y,int i,bool staff,bool seated = false,bool left = false)
        {
            // Illustrations only for Build, or an allocated staff post. Real
            // visitors always use the actor renderer and never this stand-in.
            int dir = left ? -1 : 1;
            int top = y - (seated ? 17 : 20);
            string coat = staff ? "ecbd5d" : Colors[(i+2)%8];
            string face = (i%3) switch { 0=>"ffc59a", 1=>"cb815b", _=>"ffe3be" };
            int t = live ? Wave(f+i) : 0;
            R(x-3,top,6,6,Ink); R(x-2,top+1,4,5,face);
            R(x+dir,top+3,1,1,Ink); R(x-2,top-1,4,2,Ink);
            if (staff)
            {
                R(x-3,top,6,1,coat);
                R(left?x-4:x+1,top+1,4,1,coat);
            }
            Box(x-3,top+6,7,7,coat);
            R(x-2,top+7,2,1,White);
            L(x,top+8,x+dir*5,top+9+t,face);
            if (!staff)
            {
                int reach = x + dir*5;
                switch (key.Id)
                {
                    case "badminton-court":
                        L(reach,top+9+t,x+dir*10,top+t,White);
                        O(x+dir*10,top+t,3,4,Ink); O(x+dir*10,top+t,2,3,Ice);
                        R(x+dir*10,top-2+t,1,5,Steel);
                        break;
                    case "billiards-hall":
                        L(x-dir*5,top+4,reach+dir*8,top+13,White);
                        break;
                    case "climbing-gym":
                    case "rhythm-arcade":
                    case "yoga-studio":
                        L(x-2,top+7,x-5,top+t,face); L(x+2,top+7,x+5,top-t,face);
                        break;
                    case "mini-golf":
                        L(reach,top+8,reach+2,y,Silver);
                        R(reach+1,y-1,4,2,Ink);
                        break;
                    case "karaoke-room" when i==0:
                        L(reach,top+9,reach+1,top+3,Gold);
                        O(reach+1,top+3,2,2,Ink);
                        break;
                    case "strength-gym":
                        R(reach-4,top+8+t,10,1,Silver);
                        R(reach-4,top+6+t,2,5,Ink); R(reach+5,top+6+t,2,5,Ink);
                        break;
                }
            }
            if (seated)
            {
                R(x-2,y-6,5,3,Navy);
                L(x,y-5,x+dir*4,y-5,Ink); R(x+dir*3,y-5,2,5,Ink);
            }
            else
            {
                R(x-2,y-8,2,8,Ink); R(x+1,y-8,2,8,Navy);
                R(x-2,y-2,3,2,Ink); R(x+1,y-2,3,2,Ink);
            }
        }

        private void Desk(int x, int team = 1)
        {
            if (key.Staff >= team) Figure(x,b-1,team,true);
            Box(x-8,b-11,17,11,Navy); R(x-7,b-10,15,2,Gold);
            R(x-6,b-6,10,1,Steel); R(x-6,b-4,5,1,Steel);
            Box(x+2,b-15,6,5,Cyan);
        }
    }
}
