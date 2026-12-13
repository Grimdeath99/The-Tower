namespace VerticalDistrict.Core.Simulation;

/// <summary>Zero days selects the live day. Other windows end before today's midnight.</summary>
public sealed record AnalyticsScope(int? Floor = null, string? Model = null, int Days = 0)
{
    public bool Includes(int floor, string model) => (Floor == null || floor == Floor) && (Model == null || Model == model);
    public long FirstDay(long today) => today - Days;
    public long LastDay(long today) => Days == 0 ? today : today - 1;
}

public sealed record AnalyticsPoint(string Label, double? Value);

public sealed record AnalyticsArchive(int Version, TrafficArchive Traffic, ConditionArchive Conditions);
