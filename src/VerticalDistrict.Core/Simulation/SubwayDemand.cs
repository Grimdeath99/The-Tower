namespace VerticalDistrict.Core.Simulation;

public enum SubwayPeriod { Closed, Quiet, Daytime, Lunch, RushHour }

/// <summary>Local station time controls both the visible crowd and potential tower visitors.</summary>
public static class SubwayDemand
{
    private const int RushBase = 40;

    // Demand is the sum of open places multiplied by each business's 0–100 appeal.
    // The timetable supplies a small walk-in pool and sets the share of demand
    // travelling by rail. Only the free space in the station is a hard limit.
    internal static int Requests(BusinessRule rule, int hour, long demand, int present)
    {
        int baseline = BaseVisitorsPerTrain(rule, hour);
        long interested = demand * baseline / (100L * RushBase);
        return (int)Math.Min(Math.Max(0, rule.Capacity - present), Math.Max(baseline, interested));
    }

    public static SubwayPeriod Period(BusinessRule rule, int hour)
    {
        if (hour < rule.OpenHour || hour >= rule.CloseHour) return SubwayPeriod.Closed;
        return hour switch
        {
            >= 7 and < 10 or >= 17 and < 20 => SubwayPeriod.RushHour,
            >= 11 and < 14 => SubwayPeriod.Lunch,
            10 or >= 14 and < 17 or 20 => SubwayPeriod.Daytime,
            _ => SubwayPeriod.Quiet
        };
    }

    public static int BaseVisitorsPerTrain(BusinessRule rule, int hour) =>
        Math.Min(rule.Capacity, Period(rule, hour) switch
        {
            SubwayPeriod.RushHour => RushBase,
            SubwayPeriod.Lunch => 24,
            SubwayPeriod.Daytime => 16,
            SubwayPeriod.Quiet => 8,
            _ => 0
        });
}
