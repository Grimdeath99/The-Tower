namespace VerticalDistrict.Core.Simulation;

public enum CivicMilestone
{
    Lobby, UpperFloor, Elevator, Offices, Utility, Maintenance, Cafe, Restroom,
    MorningRush, StairRoute, Income, Promotion, CompareCommutes, Complete
}

public sealed record CommuteSample(long Day, int Arrivals, long TotalSeconds)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public double MeanMinutes => Arrivals == 0 ? 0 : TotalSeconds / (Arrivals * 60d);
}

public sealed record CivicCommutes(CommuteSample First, CommuteSample Latest);

public sealed partial class GameSession
{
    public CivicCommutes? CivicCommuteHistory { get; private set; }

    private void RecordCivicArrival(PersonState person)
    {
        var sample = CivicCommuteHistory?.Latest;
        if (sample?.Day != Day) sample = new CommuteSample(Day, 0, 0);
        sample = sample with { Arrivals = sample.Arrivals + 1, TotalSeconds = sample.TotalSeconds + Tick - person.CreatedAt };
        var first = CivicCommuteHistory?.First;
        CivicCommuteHistory = new(first == null || first.Day == Day ? sample : first, sample);
    }

    public CivicMilestone CivicObjective()
    {
        bool Staffed(string id) => World.Rooms.Any(r => r.DefinitionId == id && IsAccessible(r.Id)
            && OperationFor(r.Id) is { Open: true, Staff: > 0 });
        if (Entrance == null) return CivicMilestone.Lobby;
        if (!World.Floors.Any(f => f > 0)) return CivicMilestone.UpperFloor;
        if (!Transport.Banks.Any(b => !b.IsOutOfService && !b.Definition.ServiceOnly
            && b.Definition.Stops.Contains(0) && b.Definition.Stops.Any(f => f > 0))) return CivicMilestone.Elevator;
        if (World.Rooms.Count(r => r.DefinitionId == "office" && r.Floor > 0 && IsAccessible(r.Id)) < 4)
            return CivicMilestone.Offices;
        if (!Staffed("utility-room")) return CivicMilestone.Utility;
        if (!Staffed("service-room")) return CivicMilestone.Maintenance;
        var cafes = World.Rooms.Where(r => r.DefinitionId == "cafe" && IsAccessible(r.Id)).ToList();
        if (cafes.Count == 0) return CivicMilestone.Cafe;
        if (!cafes.Any(r => HasRestroomService(r.Id))) return CivicMilestone.Restroom;
        if (CivicCommuteHistory == null || CivicCommuteHistory.Latest.Arrivals < Rules.For("office")!.Capacity
            && CivicCommuteHistory.Latest.Day == CivicCommuteHistory.First.Day)
            return CivicMilestone.MorningRush;
        if (!Transport.Stairs.Any(s => s.Direction == 0 && s.LowerFloor == 0
            && World.Rooms.Any(r => r.DefinitionId == "office" && r.Floor > 0
                && Transport.CanReach(1, s.X, r.Floor, r.X, service: true)))) return CivicMilestone.StairRoute;
        if (!World.Ledger.Any(e => e.Category == "Lease.Office" && e.AmountMinor > 0)
            || !World.Ledger.Any(e => e.Category == "Sales.Food" && e.AmountMinor > 0)) return CivicMilestone.Income;
        if (World.Rank < 2) return CivicMilestone.Promotion;
        if (CivicCommuteHistory.Latest.Day == CivicCommuteHistory.First.Day
            || CivicCommuteHistory.Latest.Arrivals < Rules.For("office")!.Capacity) return CivicMilestone.CompareCommutes;
        return CivicMilestone.Complete;
    }
}
