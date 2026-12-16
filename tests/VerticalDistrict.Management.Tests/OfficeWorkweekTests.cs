using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class OfficeWorkweekTests
{
    internal static void Register(List<(string Name, Action Run)> cases, ContentCatalog catalog,
        SimulationRules rules, LocationCatalog locations)
    {
        cases.Add(("Expanded offices: two full workweeks, stair commutes, staggered lunches and renewal replays",
            () => TwoWeeks(catalog, rules, locations)));
    }

    private static void TwoWeeks(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
    {
        var g = new GameSession(catalog, rules, locations, "tokyo", "transit", sandbox: true);
        void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException($"Day {g.Day} {g.Hour:00}:{g.Minute:00}. {detail}");
        }
        void Must(CommandResult result) => Check(result.Success, result.Message);
        long Build(string definition, int x, int floor)
        {
            var result = g.BuildRoom(definition, x, floor);
            Must(result);
            return result.EntityId!.Value;
        }
        void At(int day, int hour, int minute = 0, int second = 0)
        {
            int target = (day-1)*86400 + hour*3600 + minute*60 + second - g.ClockOriginSeconds;
            g.Advance(checked((int)(target - g.Tick)));
        }
        void Replay(int seconds, string moment)
        {
            string snapshot = g.Serialize();
            var loaded = GameSession.Deserialize(catalog, rules, locations, snapshot);
            Check(snapshot == loaded.Serialize(), $"Lost state while loading {moment}.");
            g.Advance(seconds);
            for (int i=0; i<seconds; i++) loaded.Step();
            Check(g.Serialize() == loaded.Serialize(), $"Save replay diverged during {moment}.");
            g = loaded;
        }

        Must(g.BuildLobby(0, 0, 6, 1));
        Must(g.BuildFloorSpan(1, 0, 24));
        Must(g.Transport.BuildStair(0, 8, rules.StairCostMinor));
        long suite = Build("office-open-plan", 10, 1);
        Must(g.SetOfficeAsk(suite, 80));
        Build("service-room", 16, 0);
        long restaurant = Build("rice-bowl-counter", 10, 0);
        g.Advance(7200);
        var lease = g.TenantFor(suite) ?? throw new InvalidOperationException("No lease after two listing hours.");
        string employer = g.OfficeCompany(suite);
        long[] members = lease.MemberIds;
        Check(lease.AgreedRentMinor == 13000 && members.Distinct().Count() == 12 && employer.Length > 0,
            "Expected one employer at $130/day with 12 distinct workers.");
        var workers = members.ToHashSet();
        long Rent() => g.World.Ledger.Where(e => e.EntityId == suite && e.Category == "Lease.Office")
            .Sum(e => e.AmountMinor);
        long[] AtWork() => g.PresentationFor(suite).Occupants.Select(p => p.Id).Where(workers.Contains).Order().ToArray();

        // The first signing is at 09:55, after Monday's arrival window.
        // Observe fourteen complete shifts from Tuesday through the following Monday.
        int weekdays=0, weekends=0;
        int[] lunches = [0,0], requests = [0,0];
        bool replayedLunch = false;
        for (int day=2;day<=15;day++)
        {
            bool weekend = (day-1)%7 >= 5;
            At(day,8,0,2);
            if (day==2)
            {
                long first=members[0];
                Check(g.People.SingleOrDefault(p => p.Id==first)?.Activity == PersonActivity.Arriving &&
                    g.Transport.JourneyFor(first) is { State: not JourneyState.Arrived } && !AtWork().Contains(first),
                    "A worker must travel from the lobby before occupying a chair.");
                Replay(120, "morning commute");
            }
            if (day is 8 or 15)
            {
                At(day,9,54,59);
                Replay(1, "lease expiry");
                Check(Rent()==(day-1)*13000L, "Whole-suite rent did not reconcile to the signed price.");
                Check(g.TenantFor(suite)?.RenewalDay == day+7, "The healthy discounted contract did not renew.");
            }
            At(day,10);
            Check(g.TenantFor(suite) is { Status: TenancyStatus.Active } current && current.Id==lease.Id &&
                current.MemberIds.SequenceEqual(members) && g.OfficeCompany(suite)==employer,
                "The employer, contract or assignments changed between shifts.");
            if (weekend)
            {
                weekends++;
                Check(AtWork().Length==0 && g.PresentationFor(suite).State==RoomVisualState.Closed &&
                    !g.People.Any(p => workers.Contains(p.Id)), "Weekend generated an office commute.");
                At(day,13);
                Check(!g.People.Any(p => workers.Contains(p.Id)), "Weekend generated a lunch outing.");
            }
            else
            {
                weekdays++;
                Check(AtWork().SequenceEqual(members.Order()) && members.Select(g.OfficeMemberIndex)
                    .SequenceEqual(Enumerable.Range(0,12)), "Morning arrivals lost a worker or occupied two desks.");
                for (int wave=0;wave<2;wave++)
                for (int pair=0;pair<6;pair++)
                {
                    At(day,11+wave,30+pair);
                    long id=members[2*pair+wave];
                    if (g.OutingFor(id) is not { Purpose: "Food", Returning: false } trip) continue;
                    requests[wave]++;
                    Check(trip.OriginRoomId==suite && trip.DestinationRoomId==restaurant && trip.StartedAt==g.Tick &&
                        !AtWork().Contains(id) && g.Transport.JourneyFor(id)!=null,
                        "Lunch reserved the wrong restaurant or left a duplicate worker at the desk.");
                    if (!replayedLunch)
                    {
                        Replay(30, "restaurant outing");
                        replayedLunch=true;
                    }
                }
                At(day,13,30);
                Check(AtWork().SequenceEqual(members.Order()) && members.All(id => g.OutingFor(id)==null),
                    "A worker failed to return from lunch to the assigned office.");
                for(int i=0;i<members.Length;i++)
                    if (g.DiningNeedMet(members[i],"Meal")) lunches[i%2]++;
            }
            At(day,19);
            Check(!g.People.Any(p => workers.Contains(p.Id)) && g.ContractedOccupancy(suite)==12,
                "Workers remained after closing or physical departure erased contracted jobs.");
        }
        Check(weekdays==10 && weekends==4 && replayedLunch && requests.All(n=>n>0) && lunches.All(n=>n>0),
            $"Missing workday, weekend or lunch wave. Requests {string.Join(",",requests)}, meals {string.Join(",",lunches)}.");
    }
}
