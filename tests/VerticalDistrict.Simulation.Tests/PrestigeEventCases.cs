using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;

internal static class PrestigeEventCases
{
    internal static void Register(List<(string Name, Action Test)> cases, ContentCatalog catalog, SimulationRules rules,
        LocationCatalog locations)
    {
        cases.Add(("Showcases require delivered programs, 50 real ratings, 90 satisfaction and 98% of all trips", Criteria));
        cases.Add(("International markets exclude the host, archived showcases cannot be replayed", () =>
        {
            foreach (var city in locations.Locations)
            {
                var game = new GameSession(catalog, rules, locations, city.Id, city.Sites[0].Id);
                var markets = game.InternationalMarkets();
                Check(markets.Distinct().Count() == 4 && !game.SetShowcases(true).Success, city.Id);
                var ids = Enumerable.Range(1, 50).Select(i => (long)i).ToArray();
                var result = new PrestigeEventDay(ids, ids.Select(i => markets[i % 4]).ToArray(), [12], ["cultural"], []);
                result.Validate(1, markets);
                Invalid(() => result.Validate(18, markets));
                Invalid(() => (result with { Types = ["observation"] }).Validate(1, markets));
                Invalid(() => (result with { EventIds = [12, 12], Types = ["cultural", "cultural"] }).Validate(1, markets));
                Invalid(() => (result with { Markets = Enumerable.Repeat(GameSession.AllMarkets.Except(markets).Single(), 50).ToArray() }).Validate(1, markets));
                ids[1] = ids[0];
                Invalid(() => result.Validate(1, markets));
            }
        }));
        cases.Add(("International conference uses paid attendees and survives an in-flight checkpoint", () =>
        {
            var game = new GameSession(catalog, rules, locations, sandbox: true);
            Check(game.BuildLobby(0, 0, 6, 1).Success && game.BuildRoom("event-hall", 14, 0).Success, "Venue setup");
            Check(!game.ShowcasesEnabled && game.SetShowcases(true).Success, "Contract opt-in");
            game.Advance(8 * 3600 - game.ClockOriginSeconds);
            var active = game.People.Count(p => p.Role == "Attendee");
            Check(active is > 0 and <= 24 && game.World.Ledger.Count(e => e.Category == "Event.Preparation") == 1, "Real conference requests");
            var resumed = GameSession.Deserialize(catalog, rules, locations, game.Serialize());
            var fork = game.ForkForSimulation();
            Check(fork.SetShowcases(false).Success && game.ShowcasesEnabled && fork.EventGuide().Any(s => s.Contains("cancelled")), "Independent cancellation");
            game.Advance(150);
            resumed.Advance(150);
            Check(game.EventGuide().SequenceEqual(resumed.EventGuide()) && game.Serialize() == resumed.Serialize(), "Resume diverged");
            Check(game.World.Ledger.Count(e => e.Category == "Sales.Event") == active &&
                game.World.Ledger.Count(e => e.Category == "Event.Preparation") == 1, "Admission receipts or preparation duplicated");
            Check(game.SetShowcases(false).Success && game.SetShowcases(true).Success &&
                game.EventGuide().Any(s => s.Contains("cancelled")), "Re-enabling revived a cancelled program");
        }));
    }

    private static void Criteria()
    {
        var p = new ShowcaseProgram { Day = 1, RoomId = 1, Kind = "conference", End = 100 };
        Check(!p.Qualifies, "Empty event");
        for (int id = 1; id <= 50; id++)
        {
            p.Bookings.Add(id, new(id, "Japan", false, 1 + id % 4, 2, id > 2 ? 2 : 1, false, 90));
            if (id == 49) Check(!p.Qualifies, "Undersized program");
        }
        Check(p.Qualifies && p.Reached == 98 && p.Journeys == 100, "Exact thresholds");
        p.RefusedTrips++;
        Check(!p.Qualifies, "Excluded a refused journey");
        p.RefusedTrips--;
        p.Bookings[1] = p.Bookings[1] with { Rating = 89 };
        Check(!p.Qualifies, "Rounded satisfaction");
        p.Bookings[1] = p.Bookings[1] with { Rating = 90 };
        var incomplete = p.Copy();
        foreach (var b in p.Bookings.Values.Where(b => b.Session == 4))
            incomplete.Bookings[b.PersonId] = b with { Session = 1 };
        Check(!incomplete.Qualifies && p.Qualifies, "Missing conference session");
        p.Cancellation = "cancelled";
        Check(!p.Qualifies, "Cancelled program");
    }

    private static void Invalid(Action action)
    {
        try { action(); }
        catch (SaveValidationException) { return; }
        throw new Exception("Invalid showcase record passed validation.");
    }

    private static void Check(bool success, string message)
    {
        if (!success) throw new Exception(message);
    }
}
