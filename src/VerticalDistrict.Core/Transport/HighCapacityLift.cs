namespace VerticalDistrict.Core.Transport;

/// <summary>Shared-shaft high-capacity equipment. Prices are in cents, time in game seconds.</summary>
public sealed record HighCapacityLift(string Id, string Name, bool Express, int Capacity, int TravelTicksPerFloor,
    int DoorTicks, int Width, int Power, long DailyUpkeepMinor,
    long CarMinor, long ShaftLevelMinor, long MachineryMinor)
{
    public const string LargeId = "elevator_large_capacity";
    public const string ExpressLargeId = "elevator_express_large_capacity";
    public static readonly HighCapacityLift Large = new(LargeId, "Large Capacity Elevator", false,
        24, TransportRuleset.PrototypeTravelTicksPerFloor, TransportRuleset.PrototypeDoorTicks,
        2, 24, 36_000, 4_800_000, 240_000, 800_000);
    public static readonly HighCapacityLift ExpressLarge = new(ExpressLargeId, "Express Large Capacity Elevator", true,
        32, TransportRuleset.PrototypeTravelTicksPerFloor, TransportRuleset.PrototypeDoorTicks,
        3, 38, 64_000, 8_400_000, 340_000, 1_400_000);

    public static HighCapacityLift? Find(string? typeId) => typeId switch
    {
        LargeId => Large, ExpressLargeId => ExpressLarge, _ => null
    };
    public static bool IsLarge(string? typeId) => Find(typeId) != null;

    public long CostMinor(int bottom, int top, int lanes, int carsPerShaft = 1) =>
        checked((CarMinor * carsPerShaft + MachineryMinor + (top - (long)bottom + 1) * ShaftLevelMinor) * lanes);

    public BankDefinition Definition(int id, int x, int bottom, int top, int lanes, int[] intermediates, int carsPerShaft = 1)
    {
        if (lanes is < 1 or > 4) throw new ArgumentOutOfRangeException(nameof(lanes));
        int[] stops = Express ? [bottom, .. intermediates.Order(), top]
            : bottom >= ConstructionWorld.MinFloor && top >= bottom && top <= ConstructionWorld.MaxFloor
                ? Enumerable.Range(bottom, top - bottom + 1).ToArray() : [];
        var extra = Enumerable.Range(1, lanes - 1).Select(i => new ShaftDefinition(i + 1, x + i * Width)).ToArray();
        return new(id, x, bottom, top, stops, Capacity, TravelTicksPerFloor, DoorTicks, false, extra,
            (int[])stops.Clone(), Id) { CarsPerShaft = carsPerShaft };
    }
}

public static class HighCapacityTiming
{
    private const int GameDay = 86_400;

    /// <summary>Direct ride from boarding through alighting, excluding the queue and any extra calls.</summary>
    public static int TripTicks(BankDefinition bank, int from, int to, int ticksPerDay = GameDay)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ticksPerDay);
        if (!HighCapacityLift.IsLarge(bank.TypeId) || !bank.Stops.Contains(from) || !bank.Stops.Contains(to))
            throw new ArgumentException("Choose two served stops of a high-capacity elevator.");
        if (from == to) return 0;
        int Scale(int seconds) => checked((int)(((long)seconds * ticksPerDay + GameDay - 1) / GameDay));
        // Close at the origin, travel directly, open at the destination and unload.
        return checked(2 * Scale(bank.DoorTicks) + Scale(Math.Abs(to - from) * bank.TravelTicksPerFloor) + Scale(1));
    }
}
