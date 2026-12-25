using VerticalDistrict.Core.Persistence;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    private PrestigeLedger _prestige = new();
    public int EarnedRank => _prestige.Rank;
    public int CareerGoal => _prestige.Goal;
    public string CareerDifficulty => _prestige.Difficulty;
    public int PermitLevels => Math.Min(_prestige.Site.HeightLimit, World.Catalog.GetRank(World.Rank).AboveGroundFloorCap);
    public int BasementLevels => _prestige.Site.BasementLevels;

    private PromotionRule QualificationRule(int rank)
    {
        var rule = Rules.Promotions[rank - 2];
        return rank >= 5 && _prestige.Site.HotelPopulation is int threshold ? rule with { Population = threshold } : rule;
    }
    public bool CareerEnded => !Sandbox && CareerDifficulty != "Relaxed" && _prestige.LossDays >= 2;
    public bool ExpansionRestricted => !Sandbox && _prestige.LossDays >= 2 && World.CashMinor < 0;

    public CommandResult SetCareerGoal(int goal)
    {
        if (Sandbox || Day != 1 || goal is < 5 or > 7 || EarnedRank != 1) return new(false, "Choose a goal on the first day of a career.");
        _prestige.Goal = goal;
        return new(true, $"Goal set to {World.Catalog.GetRank(goal).Name}.");
    }

    public CommandResult SetCareerDifficulty(string difficulty)
    {
        if (Sandbox || Day != 1 || difficulty is not ("Standard" or "Relaxed" or "Expert"))
            return new(false, "Choose difficulty on day one of a career.");
        _prestige.Difficulty = difficulty;
        return new(true, $"Playing on {difficulty}.");
    }

    private int PermanentMembers() => _tenants.Values
        .Where(t => t.Status is TenancyStatus.Active or TenancyStatus.Notice)
        .SelectMany(t => t.MemberIds)
        .Concat(_ownerships.Values.Where(o => o.Status == CondoOwnershipStatus.Owned).SelectMany(o => o.ResidentIds))
        .Select(MemberIdentity).Distinct().Count();

    private int RecentBeds(long day) => _hotelNights.Where(n => n.Day <= day && n.Day > day - 7).Sum(n => n.Guests);

    private void StartPrestigeTrip(long id, int wait, int rides) => _prestige.Active[id] = new(wait, rides);

    private void FinishPrestigeTrip(long id, int wait, int rides, bool completed)
    {
        var p = _prestige;
        if (!p.Active.Remove(id, out var start)) return;
        bool guest = _people.GetValueOrDefault(id)?.Role == "Guest" || BookingForPerson(id) != null;
        p.Requests++;
        if (guest) p.GuestRequests++;
        if (!completed) return;
        p.Arrived++;
        if (guest) p.GuestArrived++;
        if (rides <= start.InitialRides) return;
        int seconds = wait - start.InitialWait;
        p.LiftTrips++;
        p.WaitSeconds += seconds;
        if (guest) p.GuestWaits.Add(seconds);
    }

    private void RecordUnservedDeparture(PersonState person)
    {
        _prestige.Requests++;
        if (person.Role == "Guest" || BookingForPerson(person.Id) != null) _prestige.GuestRequests++;
        if (ProgramFor(person.Id) is { } program) program.RefusedTrips++;
    }

    private void RecordPrestigeRating(PersonState person)
    {
        if (person.Role == "Staff" || person.Satisfaction is < 0 or > 100) return;
        _prestige.Ratings[MemberIdentity(person.Id)] = person.Satisfaction;
        if (person.Role == "Guest") _prestige.GuestRatings[person.Id] = HotelPrestigeRating(person);
    }

    private void SamplePrestigeRatings()
    {
        // Arriving actors have only the spawn default. Record actual experiences.
        foreach (var person in _people.Values)
            if (person.Activity is PersonActivity.Visiting or PersonActivity.BeingServed)
                RecordPrestigeRating(person);
    }

    private void SettlePrestige(int day)
    {
        var p = _prestige;
        var hotel = ClosePrestigeHotel(day);
        var events = ClosePrestigeEvents(day);
        events.Validate(day, InternationalMarkets());
        SamplePrestigeRatings();
        if (day > p.SkipThrough)
        {
            var row = new PrestigeDay(day, PermanentMembers(), RecentBeds(day), p.Ratings.Count,
                p.Ratings.Values.Sum(x => (long)x), TodayProfitMinor, p.Requests, p.Arrived, p.LiftTrips, p.WaitSeconds,
                p.GuestRatings.Count, p.GuestRatings.Values.Sum(x => (long)x), p.GuestRequests, p.GuestArrived,
                p.GuestWaits.Count, PrestigeLedger.NearestP90(p.GuestWaits), events, hotel);
            p.Days.Add(row);
            if (p.Days.Count > 14) p.Days.RemoveAt(0);
            if (!Sandbox)
            {
                if (World.CashMinor >= 0) p.LossDays = 0;
                else if (TodayProfitMinor < 0) p.LossDays = Math.Min(2, p.LossDays + 1);
                else if (p.LossDays < 2) p.LossDays = 0;
                if (p.LossDays > 0) Notice(CareerEnded ? "Career ended after two loss days with negative cash."
                    : ExpansionRestricted ? "Restructure the tower. Expansion resumes when the cash balance recovers."
                    : "Negative cash and an operating loss. A second loss day triggers insolvency.", "Warning");
            }
            if (!CareerEnded && EarnedRank < 6 && UnmetRankRequirements().Count == 0) AwardPrestige(day);
        }
        p.ResetDay();
    }

    private void AwardPrestige(int day)
    {
        int rank = EarnedRank + 1;
        if (World.Rank < rank && !World.PromoteRank(rank).Success)
            throw new InvalidOperationException("The earned building permit could not be issued.");
        _prestige.Rank = rank;
        _prestige.Awards.Add(new(rank, day));
        var title = World.Catalog.GetRank(rank).Name;
        Notice($"Rank {rank}: {title}. Permanent permit for {PermitLevels} above-ground levels.", "Promotion");
        if (!Sandbox && rank == CareerGoal) Notice($"Career goal achieved · {title}. Keep operating your district.", "Victory");
    }

    public CommandResult RequestAssessment()
    {
        if (EarnedRank != 6 || CareerEnded)
            return new(false, EarnedRank == 7 ? "Seven-Star Destination already awarded." : "Reach Global Icon before assessment.");
        var issues = UnmetRankRequirements().ToArray();
        _prestige.Attempts++;
        _prestige.LastAttempt = new(Tick, issues);
        if (issues.Length > 0) return new(false, string.Join("\n", issues));
        AwardPrestige((int)_billing.LastSettledDay);
        return new(true, "Seven-Star Destination awarded. Your district remains open.");
    }

    public IReadOnlyList<string> UnmetRankRequirements()
    {
        if (EarnedRank >= 7) return [];
        var rule = QualificationRule(EarnedRank + 1);
        var p = _prestige;
        int streak = p.Streak(rule);
        var issues = new List<string>();
        if (CareerEnded) issues.Add("This career has ended.");
        if (ExpansionRestricted) issues.Add("Resolve the cash deficit.");
        if (streak < rule.Days)
        {
            issues.Add($"Qualifying days {streak} / {rule.Days} in a row.");
            if (p.Days.LastOrDefault() is { } last && last.Day > (p.Awards.LastOrDefault()?.Day ?? p.SkipThrough))
                issues.AddRange(last.Failures(rule));
            else issues.Add("Awaiting the first full settlement for this rank.");
        }
        if (rule.Rank == 5) issues.AddRange(LandmarkIssues());
        if (rule.Rank == 6)
        {
            var reach = p.Worldwide();
            if (reach.Groups < 3) issues.Add($"International markets with 50 visitors · {reach.Groups} / 3.");
            if (reach.Events < 3 || reach.Types < 2) issues.Add($"Successful showcases {reach.Events} / 3 · program types {reach.Types} / 2.");
        }
        if (rule.Rank == 7)
        {
            var counts = p.Stays();
            if (counts.Stays < 100) issues.Add($"Completed stays {counts.Stays} / 100.");
            if (counts.Vips < 3) issues.Add($"Qualifying VIP stays {counts.Vips} / 3.");
            issues.AddRange(LiveHotelIssues());
            if (Entrance == null) issues.Add("Reopen a ground lobby.");
            foreach (var room in World.Rooms)
            {
                if (!_operations.TryGetValue(room.Id, out var op) || !op.Open) continue;
                if (!IsAccessible(room.Id)) issues.Add($"Room #{room.Id} · access outage.");
                if (!HasUtilities(room.Id)) issues.Add($"Room #{room.Id} · utility outage.");
            }
        }
        return issues.Distinct().ToArray();
    }
}
