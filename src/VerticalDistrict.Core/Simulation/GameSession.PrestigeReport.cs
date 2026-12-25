namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    public static int RequiredRank(FacilityDefinition d) => d.Local?.Rank ?? Math.Max(d.MinimumRank, d.Operations.Model switch
    {
        "Shop" => 2,
        "Hotel" or "HotelService" => 3,
        "Event" => 4,
        _ when d.Id is "dock" or "subway" => 4,
        _ => 1
    });

    private string? ConstructionIssue(int minimumRank, int bottom, int top)
    {
        if (World.AuthoringLayout) return null;
        if (CareerEnded) return "This career has ended.";
        if (ExpansionRestricted) return "Restore a nonnegative cash balance before expanding.";
        if (World.Rank < minimumRank) return $"Requires rank {minimumRank} · {World.Catalog.GetRank(minimumRank).Name}. Open Rankings.";
        if (top >= PermitLevels) return $"Your permit covers {PermitLevels} levels including G.";
        if (bottom < -BasementLevels) return "Below the permitted basement depth.";
        return null;
    }

    private static string[] RankRewards(int rank) => rank switch
    {
        1 => ["Small offices, apartments, café and basic services"],
        2 => ["Retail, larger leases, service lifts, escalators and utility upgrades"],
        3 => ["Hotels, express and high-capacity lifts, sky lobbies and skybridges"],
        4 => ["Conferences, landmark venues and eligible arrival terminals"],
        5 => ["Full-height permit, international visitors and showcase contracts"],
        6 => ["Worldwide opens with 240 imports from the other four countries", "Luxury hospitality, upgraded reception and VIP stays"],
        _ => ["Seven-star badge, signature trim, ceremony and elite guest invitations"]
    };

    private PrestigeCard RankCard(int rank)
    {
        var definition = World.Catalog.GetRank(rank);
        int permit = Math.Min(_prestige.Site.HeightLimit, definition.AboveGroundFloorCap);
        if (rank == 1) return new(1, definition.Name, permit, 0, 0, 0,
            ["Starting permit · includes ground"], RankRewards(1));
        var r = QualificationRule(rank);
        var req = new List<string>
        {
            $"{r.Population:N0} committed people · satisfaction {r.Satisfaction} or higher",
            $"Positive operating result and {r.ServicePercent}% service journeys completed each day",
            $"Meet all daily targets together for {r.Days} consecutive days"
        };
        if (r.MeanWaitMinutes > 0) req.Add($"Mean elevator wait at most {r.MeanWaitMinutes} game minutes");
        switch (rank)
        {
            case 5: req.Add("Deliver a landmark program at an open, qualifying venue."); break;
            case 6: req.Add("Last 14 days · 50 different visitors per market in 3 markets and 3 showcases across 2 types."); break;
            case 7:
                req.Add("All hotel targets for 14 days, 100 completed stays, 3 VIPs scoring 95+ and an assessment.");
                req.Add("Guest ratings 95+ · 99.5% journeys · P90 elevator wait at most 5 min.");
                req.Add("70% occupied · positive department result · 99% arrivals ready · 95% work on time.");
                break;
        }
        return new(rank, definition.Name, permit, r.Population, r.Satisfaction, r.Days,
            req.ToArray(), RankRewards(rank));
    }

    public PrestigeReport ProgressReport()
    {
        var p = _prestige;
        var last = p.Days.LastOrDefault();
        var next = EarnedRank < 7 ? QualificationRule(EarnedRank + 1) : null;
        var issues = UnmetRankRequirements().ToArray();
        int members = PermanentMembers(), beds = RecentBeds(_billing.LastSettledDay);
        var summary = new List<string>
        {
            $"Committed {members + beds / 7m:0.##} · {members:N0} permanent people + {beds} occupied beds / 7 nights",
            $"Today · operating result ${TodayProfitMinor / 100m:N2} · journeys {p.Arrived:N0} / {p.Requests:N0} · {p.Active.Count} in progress",
            "Every connected wing is included. Shoppers do not increase committed population.",
            $"Site limits · {_prestige.Site.HeightLimit} levels including G · {BasementLevels} basement levels"
        };
        var hotel = new List<string>();
        var stays = p.Stays();
        hotel.Add($"Last 14 days · {stays.Stays} / 100 completed stays · {stays.Vips} / 3 qualifying VIPs");
        if (last != null)
        {
            summary.Add($"Day {last.Day} · ${last.Profit / 100m:N2} operating · {PrestigeDay.Ratio(last.RatingTotal, last.RatingCount)} satisfaction from {last.RatingCount} ratings");
            summary.Add($"Service {PrestigeDay.Ratio(last.Arrived, last.Requests, 100,"%")} · mean elevator wait {PrestigeDay.Ratio(last.WaitSeconds, last.LiftTrips * 60, 1, " min")}.");
            hotel.Add($"Guest satisfaction {PrestigeDay.Ratio(last.GuestRatingTotal, last.GuestCount)} · journeys {PrestigeDay.Ratio(last.GuestArrived, last.GuestRequests, 100,"%")}");
            hotel.Add($"Guest P90 wait · {(last.GuestLiftTrips == 0 ? "no sample" : $"{last.GuestP90 / 60m:0.##} min")}");
            hotel.AddRange(last.Hotel.Summary);
        }
        else summary.Add(p.SkipThrough >= Day ? "Imported mid-day. Qualification starts tomorrow." : "The first report arrives at midnight.");
        hotel.AddRange(LiveHotelIssues().Select(x => $"Coverage needed · {x}"));
        if (p.LastAttempt is { } attempt) hotel.Add($"Last assessment · day {(ClockOriginSeconds + attempt.Tick) / 86400 + 1} · {(attempt.Issues.Length == 0 ? "awarded" : $"{attempt.Issues.Length} issues")}");
        var reach = p.Worldwide();
        string[] international = [.. EventGuide(), $"14-day reach · {reach.Groups} / 3 markets · {reach.Events} / 3 showcases · {reach.Types} / 2 types",
            .. reach.Counts, .. last?.Events.Summary ?? []];
        int target = EarnedRank < 7 ? next!.ServicePercent : 99;
        string standing = last == null || last.Requests == 0 ? "Awaiting journeys" :
            100L * last.Arrived >= (long)target * last.Requests ? "On target" : "Needs attention";
        return new(EarnedRank, CareerGoal, PermitLevels, next == null ? 0 : p.Streak(next), next?.Days ?? 0,
            p.Attempts, !Sandbox && EarnedRank >= CareerGoal, EarnedRank == 6 && issues.Length == 0, Sandbox,
            CareerEnded, ExpansionRestricted, CareerDifficulty, standing, issues, summary.ToArray(), hotel.ToArray(),
            international,
            p.Days.AsEnumerable().Reverse().Select(d => $"Day {d.Day} · {d.Population:0.##} people · {PrestigeDay.Ratio(d.RatingTotal,d.RatingCount)} satisfaction · {PrestigeDay.Ratio(d.Arrived,d.Requests,100,"%")} served · ${d.Profit / 100m:N2}").ToArray(),
            Enumerable.Range(1,EarnedRank).SelectMany(RankRewards).ToArray(),
            Enumerable.Range(1,7).Select(RankCard).ToArray())
        {
            CommittedPopulation = members + beds / 7m,
            LastSatisfaction = last is { RatingCount: > 0 } ? last.RatingTotal / (decimal)last.RatingCount : null
        };
    }
}
