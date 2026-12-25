using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

var root = Path.Combine(AppContext.BaseDirectory, "Data");
string Data(string file) => File.ReadAllText(Path.Combine(root, file));
var catalog = ContentCatalog.Load(Data("construction.catalog.json"));
var rules = SimulationRules.Load(Data("simulation.rules.json"), catalog);
var locations = LocationCatalog.Load(Data("locations.json"));
int checks = 0;
void Check(bool ok, string detail)
{
    if (!ok) throw new InvalidOperationException(detail);
    checks++;
}
void Must(CommandResult result) => Check(result.Success, result.Message);
GameSession Reload(GameSession g) => GameSession.Deserialize(catalog, rules, locations, g.Serialize());
void Reject(Action act)
{
    try { act(); }
    catch (SaveValidationException) { checks++; return; }
    throw new InvalidOperationException("Bad evidence accepted.");
}
var caps = new[] { 10, 20, 40, 70, 250, 250, 250 };
var people = new[] { 60, 250, 1000, 2500, 2500, 2500 };
var scores = new[] { 60, 65, 75, 80, 85, 90 };
var days = new[] { 2, 4, 7, 7, 7, 14 };
var waits = new[] { 0, 8, 8, 0, 6, 0 };
var hotel = new PrestigeHotelMetrics(7, 10, 99, 100, 95, 100, 3, 1, 1, 1440, new int[GameSession.HotelCoverage.Length]);
var good = hotel.Report([], []);
var empty = new PrestigeEventDay([], [], [], [], []);
foreach (var location in locations.Locations.Where(l => l.Id != LocationCatalog.CivicCenterId))
{
    var site = location.Sites.First();
    var g = new GameSession(catalog, rules, locations, location.Id, site.Id);
    var cards = g.ProgressReport().Ranks;
    Check(cards.Select(c => c.Permit).SequenceEqual(caps) && g.EarnedRank == 1 && g.CareerGoal == 5, "Start " + location.Id);
    Must(g.SetCareerGoal(7));
    Must(g.SetCareerDifficulty("Expert"));
    Must(g.BuildLobby(0, 0, 16, 1));
    for (int i = 1; i < 10; i++) Must(g.BuildFloorSpan(i, 0, 16));
    var unchanged = g.Serialize();
    Check(!g.QuoteFloorSpan(10, 0, 16).Check.Success && !g.BuildFloorSpan(10, 0, 16).Success &&
        !g.Transport.BuildEscalator(0, 0, 1).Success && !g.BuildRoom("hotel-room", 2, 1).Success &&
        !g.Transport.InstallBank(new(1, 2, 0, 2, [0,2], TypeId:"express")).Success &&
        !g.BuildRoom("shop", 2, 1).Success && !g.RequestAssessment().Success && g.Serialize() == unchanged,
        "An unearned permit mutated " + location.Id);
    Check(Reload(g).Serialize() == unchanged, "Round trip " + location.Id);
    for (int i = 0; i < 6; i++)
    {
        var rule = rules.Promotions[i];
        Check(rule.Population == people[i] && rule.Satisfaction == scores[i] && rule.Days == days[i] &&
            rule.MeanWaitMinutes == waits[i] && rule.ServicePercent == (i >= 4 ? 99 : 98), "Incorrect tuning");
        var row = new PrestigeDay(1, people[i] - 1, 7, 10, scores[i] * 10, 1, 1000, rule.ServicePercent * 10,
            1, waits[i] * 60, 2, 190, 200, 199, 1, 300, empty, good);
        void Fail(PrestigeDay d) => Check(d.Failures(rule).Length > 0, "Threshold underflow rank " + rule.Rank);
        Check(row.Failures(rule).Length == 0, "Boundary rank " + rule.Rank);
        Fail(row with { BedsLastWeek = 6 });
        Fail(row with { RatingTotal = row.RatingTotal - 1 });
        Fail(row with { RatingCount = 0, RatingTotal = 0 });
        Fail(row with { Requests = 0, Arrived = 0 });
        Fail(row with { Arrived = row.Arrived - 1 });
        Fail(row with { Profit = 0 });
        if (waits[i] > 0)
        {
            Fail(row with { LiftTrips = 0, WaitSeconds = 0 });
            Fail(row with { WaitSeconds = row.WaitSeconds + 1 });
        }
        if (rule.Rank == 7)
        {
            Fail(row with { GuestRatingTotal = 189 });
            Fail(row with { GuestCount = 0, GuestRatingTotal = 0 });
            Fail(row with { GuestArrived = 198 });
            Fail(row with { GuestRequests = 0, GuestArrived = 0 });
            Fail(row with { GuestP90 = 301 });
            Fail(row with { GuestLiftTrips = 0 });
            foreach (var bad in new[] { hotel with { Sold = 6 }, hotel with { Ready = 98 }, hotel with { OnTime = 94 },
                hotel with { RevenueMinor = 2 }, hotel with { Minutes = 1439 }, hotel with { Ready = 0, Arrivals = 0 },
                hotel with { OnTime = 0, Due = 0 }, hotel with { Rooms = 0, Sold = 0 } })
                Fail(row with { Hotel = bad.Report([], []) });
        }
        var p = new PrestigeLedger();
        for (int day = 1; day <= rule.Days; day++)
        {
            p.Days.Add(row with { Day = day });
            Check(p.Streak(rule) == day, "Consecutive daily data");
        }
        p.Days.Add(row with { Day = rule.Days + 1, Profit = -1 });
        Check(p.Streak(rule) == 0, "Broken streak");
        p.Awards.Add(new(rule.Rank, rule.Days + 1));
        p.Days.Add(row with { Day = rule.Days + 2 });
        Check(p.Streak(rule) == 1, "Fresh window");
    }
    Console.WriteLine($"PASS {location.Id} · permits and six daily threshold boundaries");
}
Check(PrestigeLedger.NearestP90([600, 1, 300, 70, 45, 50, 20, 100, 200, 0]) == 300 &&
    PrestigeLedger.NearestP90([1, 2, 3, 4, 5, 6, 7, 8, 301]) == 301, "Nearest-rank P90");
var world = new PrestigeLedger();
for (int day = 1; day <= 3; day++)
{
    var program = new PrestigeEventDay(Enumerable.Range(day * 100, 50).Select(x => (long)x).ToArray(),
        Enumerable.Repeat("market" + day, 50).ToArray(), [day * 10 + (day == 3 ? 2 : 1)], [day == 3 ? "cultural" : "conference"], []);
    world.Days.Add(new(day, 2500, 0, 1, 90, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, program, good));
}
Check(world.Worldwide() is { Groups:3, Types:2, Events:3 }, "Worldwide reach");
world.Days.Add(world.Days[0]);
Check(world.Worldwide().Events == 3, "Duplicate programs");
world.Days.RemoveAt(3);
world.Days.RemoveAt(0);
Check(world.Worldwide().Groups == 2 && world.Worldwide().Events == 2, "Rolling expiration");
Reject(() => world.Days[0].Events.Validate(9, ["market2"]));

// Run out of cash on a staffed site. Two actual daily upkeep settlements must
// separate permanent failure from restructuring or sandbox continuation.
foreach (string mode in new[] { "Relaxed", "Standard", "Expert", "Sandbox" })
{
    var failing = new GameSession(catalog, rules, locations, sandbox: mode == "Sandbox");
    if (!failing.Sandbox) Must(failing.SetCareerDifficulty(mode));
    Must(failing.BuildLobby(0, 0, 16, 1));
    Must(failing.BuildRoom("service-room", 16, 0));
    Must(failing.World.ApplyOperatingTransaction(-failing.World.CashMinor, failing.Tick, "Test.Balance", null, "Zero opening cash."));
    failing.Advance((int)failing.Billing.NextDueTick);
    Check(failing.World.CashMinor < 0 && !failing.ExpansionRestricted && !failing.CareerEnded, mode + " first deficit");
    failing.Advance(86400);
    Check(failing.CareerEnded == (mode is "Standard" or "Expert") &&
        failing.ExpansionRestricted == !failing.Sandbox, mode + " second deficit");
    long tick = failing.Tick;
    failing.Step();
    Check((tick == failing.Tick) == failing.CareerEnded, mode + " clock on insolvency");
    if (mode == "Relaxed")
    {
        Must(failing.World.ApplyOperatingTransaction(5_000_000, failing.Tick, "Test.Balance", null, "Rebuild reserves."));
        Check(!failing.ExpansionRestricted, "Relaxed restructuring");
    }
}

foreach (bool sandbox in new[] { false, true })
{
    var limited = new GameSession(catalog, rules, locations, sandbox: sandbox, careerSite: new(0, 2, 1200));
    Must(limited.BuildLobby(0, 0, 16, 1));
    Must(limited.BuildFloorSpan(1, 0, 16));
    var limitedSave = Reload(limited);
    var cards = limitedSave.ProgressReport().Ranks;
    Check(limitedSave.BasementLevels == 0 && limitedSave.PermitLevels == 2 && cards.All(c => c.Permit == 2) &&
        cards[3].Population == 1000 && cards.Skip(4).All(c => c.Population == 1200), "Authored site terms");
    var cash = limitedSave.World.CashMinor;
    foreach (var level in new[] { -1, 2 })
        Check(!limitedSave.QuoteFloorSpan(level, 0, 16).Check.Success && !limitedSave.BuildFloorSpan(level, 0, 16).Success &&
            cash == limitedSave.World.CashMinor, "Site cap survives sandbox and reload");
}

// End-to-end career. All income, travel, wages, ratings and occupancy use production ticks.
var game = new GameSession(catalog, rules, locations);
Check(game.ProgressReport() is { CommittedPopulation: 0, LastSatisfaction: null }, "Empty tower has no satisfaction sample");
Must(game.BuildLobby(0, 0, 40, 1));
Must(game.BuildFloorSpan(1, 0, 40));
Must(game.Transport.InstallBank(new BankDefinition(1, 3, 0, 1, [0,1], Capacity:64), rules.ElevatorCostMinor));
for (int i = 0; i < 8; i++) Must(game.BuildRoom("office", i * 5, 1));
foreach (var (id, x) in new[] { ("service-room",40), ("utility-room",47), ("security-room",52), ("cafe",57), ("public-restroom",62) })
    Must(game.BuildRoom(id,x,0));
for (int t = 0; t < 9000 && game.Transport.Metrics.Riding == 0; t++) game.Step();
Check(game.Transport.Metrics.Riding > 0, "Actual lift passenger");
var restored = Reload(game);
var fork = game.ForkForSimulation();
using var pool = new TowerWorkerPool(4);
void AdvanceWorkers(int ticks) => pool.TryCoordinate(() => fork.Advance(ticks))!.GetAwaiter().GetResult();
game.Advance(600);
restored.Advance(600);
AdvanceWorkers(600);
Check(game.Serialize() == restored.Serialize() && game.Serialize() == fork.Serialize(), "In-flight serialization or lane fork drift");
for (int day = 1; day <= 5 && game.EarnedRank == 1; day++)
{
    game.Advance((int)(game.Billing.NextDueTick - game.Tick - 1));
    restored = Reload(game);
    game.Step(); restored.Step();
    AdvanceWorkers((int)(game.Tick - fork.Tick));
    Check(game.Serialize() == restored.Serialize() && game.Serialize() == fork.Serialize(),
        "Settlement drifted during reload or four-worker replay");
    var report = game.ProgressReport();
    Check(report is { CommittedPopulation: 64, LastSatisfaction: >= 60 and <= 100 } &&
        report.LastSatisfaction == restored.ProgressReport().LastSatisfaction, "Rank progress after office settlement and reload");
    Console.WriteLine(string.Join(" / ", report.History.Take(1)) + " · " + string.Join(", ", game.UnmetRankRequirements()));
}
Check(game.EarnedRank == 2 && game.World.Rank == 2 && game.PermitLevels == 20 && game.ProgressReport().Streak == 0, "Earned rank 2 naturally");
Check(Reload(game).Notices.Count(n => n.Kind == "Promotion") == 1, "Repeated award");
Must(game.BuildRoom("shop", 70, 0));
Check(!game.BuildRoom("hotel-room", 80, 0).Success, "Premature hotel");
Console.WriteLine($"PRESTIGE_PASS · {checks} checks including live office promotion, passenger reload and settlement.");

// Optional longer playtest using only the ordinary site budget and paid commands.
if (args.Contains("--district"))
{
    for (int level = 2; level <= 4; level++) Must(game.BuildFloorSpan(level, 0, 40));
    foreach (int x in new[] { 10, 22, 34 })
        Must(game.Transport.InstallBank(new BankDefinition(x, x, 0, 4, [0,1,2,3,4], Capacity:64), rules.ElevatorCostMinor));
    for (int level = 0; level < 4; level++) Must(game.Transport.BuildStair(level, 16, rules.StairCostMinor));
    for (int level = 2; level <= 4; level++)
        for (int i = 0; i < 8; i++) Must(game.BuildRoom("office", i * 5, level));
    foreach (var (id, x) in new[] { ("service-room",80), ("utility-room",88), ("utility-room",96), ("utility-room",104) })
        Must(game.BuildRoom(id,x,0));
    for (int i = 0; i < 10 && game.EarnedRank < 3; i++)
    {
        game.Advance((int)(game.Billing.NextDueTick - game.Tick));
        Console.WriteLine(game.ProgressReport().History[0] + " · " + string.Join(", ", game.UnmetRankRequirements()));
    }
    Check(Reload(game).EarnedRank == 3, "Live District permit");
    Console.WriteLine($"DISTRICT_PASS · Earned District on day {game.Billing.LastSettledDay} with paid construction and real journeys.");
}
