using System.Text.Json.Serialization;

namespace VerticalDistrict.Core.Transport;

public enum StandbyPeriod { Morning, Lunch, Evening, Night }

/// <summary>Each destination is a served floor, or null for Hold. A null schedule denotes all-day operation.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record StandbySchedule(
    [property: JsonRequired] int? Morning,
    [property: JsonRequired] int? Lunch,
    [property: JsonRequired] int? Evening,
    [property: JsonRequired] int? Night)
{
    public int? For(StandbyPeriod period) => period switch
    {
        StandbyPeriod.Morning => Morning,
        StandbyPeriod.Lunch => Lunch,
        StandbyPeriod.Evening => Evening,
        StandbyPeriod.Night => Night,
        _ => throw new ArgumentOutOfRangeException(nameof(period))
    };

    internal bool UsesOnly(int[] stops)
    {
        bool Served(int? floor) => !floor.HasValue || stops.Contains(floor.Value);
        return Served(Morning) && Served(Lunch) && Served(Evening) && Served(Night);
    }

    public StandbySchedule RetainStops(IReadOnlyCollection<int> stops)
    {
        int? Keep(int? floor) => floor is int f && stops.Contains(f) ? f : null;
        return new(Keep(Morning), Keep(Lunch), Keep(Evening), Keep(Night));
    }
}

public sealed partial class TransportSystem
{
    private const int SecondsPerDay = 86_400;
    private readonly int _clockOriginSeconds, _ticksPerDay;

    // Scale the elapsed fraction of a day before applying the world's start
    // time. Reducing the tick first keeps the product bounded on long saves.
    private int ClockSecond => (int)((CurrentTick % _ticksPerDay * SecondsPerDay / _ticksPerDay
        + _clockOriginSeconds) % SecondsPerDay);

    public string StandbyTime
    {
        get
        {
            int now = ClockSecond;
            return FormattableString.Invariant($"{now / 3600:00}:{now / 60 % 60:00}");
        }
    }

    public StandbyPeriod ActiveStandbyPeriod => ClockSecond switch
    {
        >= 6 * 3600 and < 11 * 3600 => StandbyPeriod.Morning,
        >= 11 * 3600 and < 15 * 3600 => StandbyPeriod.Lunch,
        >= 15 * 3600 and < 21 * 3600 => StandbyPeriod.Evening,
        _ => StandbyPeriod.Night
    };
}
