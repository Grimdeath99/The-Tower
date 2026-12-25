using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class DailyTrafficCases
{
    internal static void Register(List<(string Name, Action Test)> cases, ContentCatalog catalog, SimulationRules rules,
        LocationCatalog locations)
    {
        GameSession New() => new(catalog, rules, locations, sandbox: true);
        GameSession Reload(GameSession g)
        {
            string saved = g.Serialize();
            var restored = GameSession.Deserialize(catalog, rules, locations, saved);
            Check(restored.Serialize() == saved, "A traffic checkpoint changed during restart.");
            return restored;
        }

        cases.Add(("Daily traffic: stopped and per-room intake retain active manual and roster journeys", () =>
        {
            var g = New();
            long lobby = Build(g, "lobby", 0);
            Good(g.World.BuildFloor(1));
            long office = Build(g, "office", 0, 1);
            Good(g.Transport.InstallBank(new(1, 24, 0, 1, [0, 1], 6)));
            Good(g.SetAutoVisits(office, false));
            Good(g.SetDailyTraffic(null));
            Good(g.Transport.RequestJourney(1, 0, 0, 1, 0));
            Check(!g.SetDailyTraffic(office).Success, "An office was accepted as an entry.");
            g = Reload(g);
            At(g, 1, 8, 1);
            Check(g.Population == 0 && g.Transport.JourneyFor(1)?.State == JourneyState.Arrived,
                "Disabled traffic adopted, blocked or removed a manual passenger.");
            Good(g.SetDailyTraffic(lobby));
            g.Advance(60);
            Check(g.Population == 0 && !g.AutoVisits(office), "Reopening created a second roster for a host-supplied office.");
            Good(g.SetAutoVisits(office, true));
            At(g, 1, 9);
            var team = g.TenantFor(office)!;
            Check(team.MemberIds.All(id => id != 1) && g.Occupancy(office) == team.MemberIds.Length, "Owner ID collision.");
            Good(g.SetDailyTraffic(null));
            g = Reload(g);
            At(g, 1, 19);
            Check(g.Population == 0 && g.Transport.JourneyFor(1)?.State == JourneyState.Arrived, "Active workers did not finish their trips.");
            long employee = team.MemberIds[0];
            Good(g.Transport.RequestJourney(employee, 0, 0, 1, 10));
            Good(g.SetDailyTraffic(lobby));
            g = Reload(g);
            At(g, 2, 9);
            Check(g.People.All(p => p.Id != employee) && g.Transport.JourneyFor(employee) is { DestinationX: 10, State: JourneyState.Arrived },
                "Morning service adopted a manual trip sharing a roster ID.");
        }));

        cases.Add(("Daily traffic: outside visitor limits leave worker lunch and return journeys intact", () =>
        {
            var g = New();
            long lobby = Build(g, "lobby", 0);
            long cafe = Build(g, "cafe", 8);
            Good(g.World.BuildFloor(1));
            long office = Build(g, "office", 0, 1);
            Good(g.Transport.InstallBank(new(1, 24, 0, 1, [0, 1], 12)));
            Good(g.SetDailyVisitors(cafe, 0));
            Good(g.SetDailyTraffic(lobby));
            At(g, 1, 11, 25);
            Check(g.FoodOrders.Count == 0 && g.Occupancy(office) == 8,
                "Zero street demand admitted outside customers or prevented worker arrivals.");
            var team = g.TenantFor(office)!;
            Check(!g.SetDailyVisitors(cafe, 100000).Success && !g.SetDailyVisitors(cafe, -1).Success,
                "Invalid visitor budget was accepted.");
            var resumed = Reload(g);
            At(g, 1, 14);
            At(resumed, 1, 14);
            Check(resumed.Serialize() == g.Serialize() && g.Occupancy(office) == team.MemberIds.Length &&
                g.FoodOrders.Any(o => o.Status == FoodOrderStatus.Completed && o.MemberVisit) &&
                g.FoodOrders.All(o => team.MemberIds.Contains(o.PersonId)),
                "A meal was invented or a member never returned to their desk.");
            Good(g.SetDailyVisitors(cafe, 4, 23 * 60, 2 * 60));
            g = Reload(g);
            Check(g.VisitorWindow(cafe) is { Opens: 1380, Closes: 120 }, "Overnight intake window lost.");
        }));


        cases.Add(("Daily traffic: an accepted counter visit misses closing and cannot post a sale on restart", () =>
        {
            var g = New();
            long a = Build(g, "lobby", 0);
            long cafe = Build(g, "cafe", 8);
            long b = Build(g, "lobby", 24);
            Good(g.SetDailyTraffic(b));
            Good(g.SetDailyVisitors(cafe, 1, 21 * 60 + 59, 22 * 60));
            At(g, 1, 21, 59);
            var order = g.FoodOrders.Single();
            Check(order.Status == FoodOrderStatus.Traveling && g.Transport.JourneyFor(order.PersonId) is { X: 24 },
                "The café did not use the specified entrance.");
            Good(g.SetDailyTraffic(a));
            Good(g.SetDailyTraffic(null));
            g = Reload(g);
            At(g, 1, 22);
            Check(g.FoodOrders.Single().Status == FoodOrderStatus.Abandoned &&
                g.Transport.JourneyFor(order.PersonId)?.DestinationX == 24,
                "The interrupted sale retained an unpaid order or switched an existing visitor's exit.");
            g = Reload(g);
            g.Advance(300);
            Check(g.Population == 0 && !g.World.Ledger.Any(e => e.Category is "Sales.Food" or "Operations.Ingredients"),
                "A closing-time visit triggered a ghost charge.");
            Good(g.DemolishRoom(cafe));
            Check(Reload(g).VisitorWindow(cafe) == null, "Demolition kept a visitor generator.");
        }));

        cases.Add(("Daily traffic: a service outage cannot generate a visit or backfill missed arrivals", () =>
        {
            var g = New();
            Build(g, "lobby", 0);
            Good(g.World.BuildFloor(1));
            long cafe = Build(g, "cafe", 8, 1);
            Good(g.Transport.InstallBank(new(1, 24, 0, 1, [0, 1], 6)));
            Good(g.SetDailyVisitors(cafe, 3, 540, 543));
            Good(g.Transport.SetBankOutOfService(1, true));
            At(g, 1, 9);
            Good(g.Transport.SetBankOutOfService(1, false));
            Good(g.SetUtilitySupply("Grid", false));
            At(g, 1, 9, 1);
            Check(g.FoodOrders.Count == 0 && g.Population == 0, "A closed shaft or unavailable counter generated a visitor.");
            Good(g.SetUtilitySupply("Grid", true));
            g = Reload(g);
            At(g, 1, 9, 3);
            Check(g.FoodOrders.Count == 1, "The reopened counter replayed missed customers.");
        }));


        cases.Add(("Daily traffic: a finite counter sells its last item once, and zero stock stops future visits", () =>
        {
            var g = New();
            long lobby = Build(g, "lobby", 0);
            long cafe = Build(g, "cafe", 8);
            Check(!g.SetCounterStock(cafe, -1).Success && !g.SetCounterStock(lobby, 2).Success, "Invalid counter accepted.");
            Good(g.SetCounterStock(cafe, 0));
            Good(g.SetDailyVisitors(cafe, 6, 540, 546));
            At(g, 1, 9);
            Check(g.Population == 0 && g.OperatingWarning(cafe) == "Out of stock", "An empty counter took a booking.");
            Good(g.SetCounterStock(cafe, 1));
            At(g, 1, 9, 3);
            Check(g.CounterStock(cafe) == 1 && g.FoodOrders.Any(o => o.Status == FoodOrderStatus.Serving),
                "A place in the queue consumed stock.");
            g = Reload(g);
            At(g, 1, 9, 30);
            Check(g.CounterStock(cafe) == 0 && g.FoodOrders.Count(o => o.Status == FoodOrderStatus.Completed) == 1 &&
                g.World.Ledger.Count(e => e.Category == "Sales.Food") == 1 &&
                g.World.Ledger.Count(e => e.Category == "Operations.Ingredients") == 1,
                "The last item was billed more than once or went missing.");
            g = Reload(g);
            Good(g.SetCounterStock(cafe, null));
            Check(g.CounterStock(cafe) == null, "Normal procurement did not resume.");
        }));


        cases.Add(("Daily traffic: a pre-feature session stays on its existing model until a lobby is selected", () =>
        {
            var g = New();
            long lobby = Build(g, "lobby", 0);
            long cafe = Build(g, "cafe", 8);
            var prior = g.CaptureSnapshot() with { DailyTraffic = null };
            string original = System.Text.Json.JsonSerializer.Serialize(prior, SimulationRules.JsonOptions);
            var legacy = GameSession.Deserialize(catalog, rules, locations, original);
            Check(legacy.CaptureSnapshot().DailyTraffic is { LegacyTiming: true, Enabled: true } &&
                legacy.CounterStock(cafe) == null && legacy.VisitorWindow(cafe) == null, "Old visitor model was replaced.");
            Good(legacy.SetDailyTraffic(lobby));
            Good(legacy.SetDailyVisitors(cafe));
            Check(Reload(legacy).CaptureSnapshot().DailyTraffic is { LegacyTiming: false, Windows: [{ DailyVisitors: 8, Opens: 540, Closes: 1200 }] },
                "Default external visitor window was not saved.");
        }));

        cases.Add(("Daily traffic: one linked resident and employee alternate on the clock without duplicate occupancy", () =>
        {
            var g = New();
            Build(g, "lobby", 0);
            Good(g.World.BuildFloor(1));
            long office = Build(g, "office", 0, 1);
            long home = Build(g, "studio", 12, 1);
            Good(g.Transport.InstallBank(new(1, 24, 0, 1, [0, 1], 12)));
            At(g, 1, 19);
            var employee = g.TenantFor(office)!.MemberIds[0];
            var resident = g.TenantFor(home)!.MemberIds[0];
            int baseline = g.RegisteredPopulation;
            Good(g.SetMemberLink(resident, employee));
            Check(g.RegisteredPopulation == baseline - 1 && g.MemberIdentity(employee) == resident, "Duplicate permanent member.");
            var other = g.ForkForSimulation();
            Good(other.SetMemberLink(resident, null));
            Check(other.RegisteredPopulation == baseline && g.RegisteredPopulation == baseline - 1, "Fork shared its role index.");
            g = Reload(g);
            At(g, 2, 7, 59);
            Check(g.People.All(p => g.MemberIdentity(p.Id) != resident), "Linked resident remained in their unit.");
            At(g, 2, 9);
            Check(g.People.Single(p => g.MemberIdentity(p.Id) == resident) is { Role: "Worker", Activity: PersonActivity.Visiting },
                "The resident missed work or occupied the home and office together.");
            g = Reload(g);
            At(g, 2, 19);
            Check(g.People.Single(p => g.MemberIdentity(p.Id) == resident) is { Role: "Resident", Activity: PersonActivity.Visiting },
                "The resident did not return after their shift.");
            Good(g.EndTenancy(office));
            Check(Reload(g).MemberIdentity(employee) == employee, "Ending a lease retained a stale role link.");
        }));
    }

    private static void At(GameSession g, int day, int hour, int minute = 0) =>
        g.Advance(checked((int)((day - 1) * 86400L + hour * 3600 + minute * 60 - g.ClockOriginSeconds - g.Tick)));
    private static long Build(GameSession g, string type, int x, int floor = 0)
    {
        var result = g.BuildRoom(type, x, floor);
        Good(result);
        return result.EntityId!.Value;
    }
    private static void Good(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}
