using VerticalDistrict.Core.Persistence;

namespace VerticalDistrict.Core.Simulation;

public sealed record PrestigeCard(int Rank, string Name, int Permit, int Population, int Satisfaction,
    int Days, string[] Requirements, string[] Rewards);
public sealed record PrestigeReport(int Rank, int Goal, int Permit, int Streak, int RequiredDays, int Attempts,
    bool GoalMet, bool CanAssess, bool Sandbox, bool Ended, bool Restricted, string Difficulty, string Standing,
    string[] Issues, string[] Summary, string[] Hotel, string[] International, string[] History, string[] Rewards, PrestigeCard[] Ranks)
{
    public decimal CommittedPopulation { get; init; }
    public decimal? LastSatisfaction { get; init; }
}

public sealed record PrestigeTrip(int InitialWait, int InitialRides);
public sealed record PrestigeAward(int Rank, int Day);
public sealed record PrestigeAttempt(long Tick, string[] Issues);
public sealed record PrestigeDay(int Day, int Members, int BedsLastWeek, int RatingCount, long RatingTotal,
    long Profit, int Requests, int Arrived, int LiftTrips, long WaitSeconds, int GuestCount, long GuestRatingTotal,
    int GuestRequests, int GuestArrived, int GuestLiftTrips, int GuestP90, PrestigeEventDay Events, PrestigeHotelDay Hotel)
{
    internal decimal Population => Members + BedsLastWeek / 7m;
    internal static string Ratio(long sum, int count, int factor = 1, string suffix = "") =>
        count == 0 ? "no sample" : $"{factor * (decimal)sum / count:0.##}{suffix}";

    internal string[] Failures(PromotionRule rule)
    {
        var issues = new List<string>();
        if (Population < rule.Population) issues.Add($"Committed population {Population:0.##} / {rule.Population:N0}.");
        if (Profit <= 0) issues.Add($"Operating result ${Profit / 100m:N2} must be positive.");
        if (RatingCount == 0 || RatingTotal < (long)rule.Satisfaction * RatingCount)
            issues.Add($"Tower satisfaction {Ratio(RatingTotal, RatingCount)} / {rule.Satisfaction}.");
        if (Requests == 0 || 100L * Arrived < (long)rule.ServicePercent * Requests)
            issues.Add($"Service journeys {Ratio(Arrived, Requests, 100, "%")} / {rule.ServicePercent}%.");
        if (rule.MeanWaitMinutes > 0 && (LiftTrips == 0 || WaitSeconds > 60L * LiftTrips * rule.MeanWaitMinutes))
            issues.Add($"Mean elevator wait {Ratio(WaitSeconds, LiftTrips * 60, 1, " min")} · maximum {rule.MeanWaitMinutes} min.");
        if (rule.Rank == 7)
        {
            if (GuestCount == 0 || GuestRatingTotal < 95L * GuestCount)
                issues.Add($"Guest satisfaction {Ratio(GuestRatingTotal, GuestCount)} / 95.");
            if (GuestRequests == 0 || 1000L * GuestArrived < 995L * GuestRequests)
                issues.Add($"Guest journeys {Ratio(GuestArrived, GuestRequests, 100, "%")} / 99.5%.");
            if (GuestLiftTrips == 0 || GuestP90 > 300)
                issues.Add($"Guest P90 wait {(GuestLiftTrips == 0 ? "no sample" : $"{GuestP90 / 60m:0.##} min")} · maximum 5 min.");
            issues.AddRange(Hotel.Issues);
        }
        return issues.ToArray();
    }
}

// Scenario settings are chosen before a tower is opened and travel with its saves.
public sealed record CareerSite(int BasementLevels = 10, int HeightLimit = 250, int? HotelPopulation = null)
{
    internal bool Valid => BasementLevels is >= 0 and <= -ConstructionWorld.MinFloor &&
        HeightLimit is >= 1 and <= ConstructionWorld.MaxFloor + 1 && HotelPopulation is null or > 0;
}

public sealed class PrestigeLedger
{
    public CareerSite Site { get; set; } = new();
    public int Rank { get; set; } = 1;
    public int Goal { get; set; } = 5;
    public string Difficulty { get; set; } = "Standard";
    public int SkipThrough { get; set; }
    public int LossDays { get; set; }
    public int Attempts { get; set; }
    public PrestigeAttempt? LastAttempt { get; set; }
    public List<PrestigeAward> Awards { get; set; } = [];
    public List<PrestigeDay> Days { get; set; } = [];
    public SortedDictionary<long, PrestigeTrip> Active { get; set; } = [];
    public SortedDictionary<long, int> Ratings { get; set; } = [];
    public SortedDictionary<long, int> GuestRatings { get; set; } = [];
    public int Requests { get; set; }
    public int Arrived { get; set; }
    public int LiftTrips { get; set; }
    public long WaitSeconds { get; set; }
    public int GuestRequests { get; set; }
    public int GuestArrived { get; set; }
    public List<int> GuestWaits { get; set; } = [];
    // Settled rows and award records are immutable. Never share an open-day accumulator.
    internal PrestigeLedger Copy()
    {
        var copy = (PrestigeLedger)MemberwiseClone();
        copy.Awards = [.. Awards];
        copy.Days = [.. Days];
        copy.Active = new(Active);
        copy.Ratings = new(Ratings);
        copy.GuestRatings = new(GuestRatings);
        copy.GuestWaits = [.. GuestWaits];
        return copy;
    }
    internal void ResetDay()
    {
        Ratings.Clear();
        GuestRatings.Clear();
        GuestWaits.Clear();
        Requests = Arrived = LiftTrips = GuestRequests = GuestArrived = 0;
        WaitSeconds = 0;
    }
    internal int Streak(PromotionRule rule) => Days.AsEnumerable().Reverse()
        .TakeWhile(d => d.Day > (Awards.LastOrDefault()?.Day ?? SkipThrough) && d.Failures(rule).Length == 0)
        .Take(rule.Days).Count();

    internal static int NearestP90(List<int> seconds)
    {
        if (seconds.Count == 0) return 0;
        seconds.Sort();
        return seconds[seconds.Count - seconds.Count / 10 - 1];
    }

    internal (int Stays, int Vips) Stays() => (Days.SelectMany(d => d.Hotel.CompletedStays).Distinct().Count(),
        Days.SelectMany(d => d.Hotel.VipStays).Distinct().Count());

    internal (string[] Counts, int Groups, int Events, int Types) Worldwide()
    {
        var markets = Days.SelectMany(d => d.Events.VisitorIds.Zip(d.Events.Markets)).DistinctBy(x => x.First)
            .GroupBy(x => x.Second).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).ToArray();
        var events = Days.SelectMany(d => d.Events.EventIds.Zip(d.Events.Types)).DistinctBy(x => x.First).ToArray();
        return (markets.Select(g => $"{g.Key} · {g.Count()} / 50").ToArray(), markets.Count(g => g.Count() >= 50),
            events.Length, events.Select(e => e.Second).Distinct().Count());
    }
}

public sealed record PrestigeSave(int Version, PrestigeLedger Career, PrestigeEventState Events, PrestigeHotelState Hotel);
