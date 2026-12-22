using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Core.Persistence;

/// <summary>Detached, ordered cutaway geometry derived from a validated session.
/// The portable file needs no additional image attachment or rendering metadata.</summary>
public sealed class TowerPreview : IEquatable<TowerPreview>
{
    public enum Kind { Slab, Room, Lobby, SkyLobby, Bridge, Shaft, Car }
    public readonly record struct Part(Kind Type, int X, int Floor, int Width, int Height,
        string? ColorHex = null, bool Building = false);

    public string LocationId { get; }
    public string SiteId { get; }
    public long Seconds { get; }
    public IReadOnlyList<Part> Parts { get; }

    private TowerPreview(GameSession game, List<Part> parts)
    {
        LocationId = game.LocationId;
        SiteId = game.SiteId;
        Seconds = game.Tick + game.ClockOriginSeconds;
        Parts = Array.AsReadOnly(parts.ToArray());
    }

    public static TowerPreview Capture(GameSession game)
    {
        var world = game.World;
        var parts = new List<Part>();
        // Match TowerCanvas.GroundFrontage. The permanent foundation is the
        // entire parcel, but the street facade only covers developed bays.
        var ground = world.FloorMask(1);
        foreach (var room in world.Rooms)
            if (room.Floor == 0)
                ground |= ConstructionWorld.SpanMask(room.X, room.X + world.RoomWidth(room));
        foreach (int floor in world.Floors)
            foreach (var (first, end) in ConstructionWorld.Runs(floor == 0 ? ground : world.FloorMask(floor)))
                parts.Add(new(Kind.Slab, first, floor, end - first, 1));

        foreach (var room in world.Rooms)
            parts.Add(new(room.DefinitionId == "lobby" ? Kind.Lobby : Kind.Room, room.X, room.Floor,
                world.RoomWidth(room), world.RoomHeight(room), world.Catalog.Get(room.DefinitionId).ColorHex));
        foreach (var sky in world.SkyStructures)
            parts.Add(new(sky.IsBridge ? Kind.Bridge : Kind.SkyLobby, sky.X, sky.Floor,
                sky.Width, sky.Height, Building: sky.WorkRemaining > 0));
        foreach (var bank in game.Transport.Banks)
        {
            var d = bank.Definition;
            void Shaft(int x) => parts.Add(new(Kind.Shaft, x, d.MinFloor, 1, d.MaxFloor - d.MinFloor + 1));
            Shaft(d.X);
            foreach (var extra in d.AdditionalShafts ?? []) Shaft(extra.X);
        }
        foreach (var car in game.Transport.Cars)
            parts.Add(new(Kind.Car, car.X, (int)Math.Round(car.DrawFloor), 1, 1));
        return new TowerPreview(game, parts);
    }

    public bool Equals(TowerPreview? other) => ReferenceEquals(this, other) || other != null
        && LocationId == other.LocationId && SiteId == other.SiteId && Seconds == other.Seconds
        && Parts.SequenceEqual(other.Parts);
    public override bool Equals(object? obj) => obj is TowerPreview other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(LocationId, SiteId, Seconds, Parts.Count);
}
