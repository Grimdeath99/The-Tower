using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

internal static class ServiceArt
{
    internal static int PreviewFrame(FacilityDefinition d, double seconds) =>
        (int)(seconds * (d.Id is "laundromat" or "central-laundry" ? 7 : 4)) & 7;

    internal static Texture2D Preview(FacilityDefinition d, int frame = 0, string state = "quiet")
    {
        int phase = state is "some" or "busy" ? frame & 7 : 0;
        return RoomSprites.Get(d.Id, $"catalog-{state}-{phase}");
    }

    internal static Texture2D Interior(ServiceDefinition v, int frame, string state, int staff, int work, int stations = 0)
    {
        if (state is "vacant" or "construction" or "closed") staff = 0;
        if (state == "closed") state = "quiet";
        if (state == "busy") state = "some";
        int phase = state == "some" ? frame & 7 : 0;
        int jobs = v.IsOperations && state == "some" ? Math.Clamp(work, 0, v.Capacity) : 0;
        staff = Math.Clamp(staff, 0, v.Staff - jobs);
        string variant = $"tower-{state}-staff{staff}-jobs{jobs}-{phase}";
        if (stations != 0 && state is ("quiet" or "some")
            && v.Id is ("daycare" or "laundromat" or "parcel-lockers"))
            return OccupiedStations(v.Id, variant, v.Capacity, stations);
        return RoomSprites.Get(v.Id, variant);
    }

    // Only daycare children, open lockers and running washers need layers.
    // Reuse recent combinations instead of storing every possible seat mask.
    private const int CacheLimit = 192;
    private readonly record struct LayerKey(string Id, string Variant, int Mask);
    private static readonly Dictionary<LayerKey, Texture2D> Composites = [];
    private static readonly Queue<LayerKey> InsertionOrder = [];

    private static Texture2D OccupiedStations(string id, string variant, int count, int stations)
    {
        var key = new LayerKey(id, variant, stations);
        if (Composites.TryGetValue(key, out var saved)) return saved;
        using var room = RoomSprites.GetImage(id, variant);
        for (int slot = 0; slot < count; slot++)
        {
            if ((stations & (1 << slot)) == 0) continue;
            using var layer = RoomSprites.GetImage(id, $"{variant}-slot{slot}");
            room.BlendRect(layer, new Rect2I(Vector2I.Zero, layer.GetSize()), Vector2I.Zero);
        }
        if (Composites.Count >= CacheLimit) Composites.Remove(InsertionOrder.Dequeue());
        InsertionOrder.Enqueue(key);
        return Composites[key] = ImageTexture.CreateFromImage(room);
    }

    internal static Vector2 Marker(FacilityDefinition d,int slot) => Place(d.Id,slot);

    // Every floor uses private internal space. None of these markers is a door.
    private static Vector2 Place(string id,int i) => id switch
    {
        "first-aid-room" => new(41+48*i,42),
        "dental-office" or "eye-clinic" => new(37+42*i,42),
        "family-clinic" or "physiotherapy" => new(35+32*i,42),
        "medical-center" => new(39+40*(i%5),90-48*(i/5)),
        "daycare" => new(34+26*i,42),
        "tutoring-room" => new(31+27*i,42),
        "language-school" => new(30+25*i,42),
        "computer-lab" => new(29+29*i,42),
        "art-school" => new(30+25*i,42),
        "continuing-education" => new(36+29*(i%8),90-48*(i/8)),
        "information-desk" => new(41+50*i,42),
        "post-office" => new(39+40*i,42),
        "parcel-lockers" => new(18+38*i,42),
        "bank-branch" => new(37+41*i,42),
        "laundromat" => new(27+29*i,42),
        "civic-center" => new(42+51*(i%4),90-48*(i/4)),
        "security-room" or "service-room" => new(34+52*i,42),
        "maintenance-shop" or "central-laundry" => new(36+64*i,42),
        "recycling-center" => new(42+76*i,42),
        "tower-service-center" => new(48+70*(i%3),138-48*(i/3)),
        _ => throw new ArgumentOutOfRangeException(nameof(id),id,"Missing service marker")
    };

    internal static bool Seated(string id) => id is "first-aid-room" or "dental-office" or "eye-clinic" or
        "family-clinic" or "medical-center" or "daycare" or "tutoring-room" or "language-school" or
        "computer-lab" or "continuing-education" or "civic-center";
}
