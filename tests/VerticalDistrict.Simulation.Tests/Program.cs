using System.Text.Json;
using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

if (args is ["--live-cpu"]) return CpuDiagnostic.Run();
if (args is ["--background-cpu"]) return CpuDiagnostic.Background();

var dataPath = Path.Combine(AppContext.BaseDirectory, "Data");
var catalog = ContentCatalog.Load(File.ReadAllText(Path.Combine(dataPath, "construction.catalog.json")));
var locations = LocationCatalog.Load(File.ReadAllText(Path.Combine(dataPath, "locations.json")));
var rulesJson = File.ReadAllText(Path.Combine(dataPath, "simulation.rules.json"));
var rules = SimulationRules.Load(rulesJson, catalog);
var checkpoints = new SaveContinuationCases(catalog, rules, locations);
if (args is ["--reopen-bridge", var folder])
{
    checkpoints.ReopenBridge(folder);
    return 0;
}
var cases = new List<(string Name, Action Test)>();
DailyTrafficCases.Register(cases, catalog, rules, locations);
LiveTowerCases.Register(cases, catalog, rules, locations);
LocalTowerCases.Register(cases, catalog, rules, locations);
LocalRoomCases.Register(cases, catalog, rules, locations);
CpuPolicyCases.Register(cases);
PrestigeEventCases.Register(cases, catalog, rules, locations);
cases.Add(("Commerce: shopper arriving during a blackout leaves unpaid across save and recovery",
    () => CpuCommerceCases.Blackout(catalog, rules, locations)));
new PoolCases(catalog, rules, locations).Register(cases);
UtilitySolverCases.Register(cases);
GameSessionUtilityCases.Register(cases, catalog, rules, locations);
cases.Add(("Duplex entrances use public routes and private stairs stay inside one household",
    () => ResidentialAccessCases.Run(catalog, rules, locations)));
void Check(bool value, string message) { if (!value) throw new Exception(message); }
void Succeed(CommandResult result) { Check(result.Success, result.Message); }
long Build(GameSession game, string id, int x, int floor)
{
    var result = game.BuildRoom(id, x, floor);
    Succeed(result);
    return result.EntityId!.Value;
}
cases.Add(("Only a physical entrance on G unlocks player floor commands", () =>
{
    var game = new GameSession(catalog, rules, locations, sandbox: true);
    Succeed(game.World.BuildFloorSpan(1, 0, 7)); // pre-rule structural history
    Build(game, "lobby", 0, 1); // a historic transfer hall is not a street entrance
    string old = game.Serialize();
    game = GameSession.Deserialize(catalog, rules, locations, old);
    foreach (var level in new[] { -1, 1, 2 })
    {
        Check(!game.QuoteFloorSpan(level, 0, 12).Check.Success, "missing entrance passed preview");
        Check(!game.BuildFloorSpan(level, 0, 12).Success && old == game.Serialize(), "missing entrance debited or built");
    }
    var hall = game.BuildLobby(0, 8, 11, 2);
    Succeed(hall);
    Succeed(game.SetOpen(hall.EntityId!.Value, false));
    Succeed(game.BuildFloorSpan(2, 8, 11));
    Succeed(game.BuildFloorSpan(-1, 8, 11));
    Check(!game.BuildFloorSpan(1, 8, 11).Success, "entrance permit subdivided upper void");
}));
cases.Add(("Floor release rechecks the lobby after demolition", () =>
{
    var game = new GameSession(catalog, rules, locations);
    var id = Build(game, "lobby", 0, 0);
    Succeed(game.QuoteFloorSpan(1, 0, 6).Check);
    Succeed(game.DemolishRoom(id));
    var before = game.Serialize();
    Check(!game.BuildFloorSpan(1, 0, 6).Success && before == game.Serialize(), "stale entrance permit");
}));

GameSession Tower(bool bank = true, string location = "tokyo", string site = "central", bool sandbox = false, SimulationRules? tuning = null)
{
    var game = new GameSession(catalog, tuning ?? rules, locations, location, site, sandbox);
    for (var floor = 1; floor <= 3; floor++) Succeed(game.World.BuildFloor(floor));
    Build(game, "lobby", 0, 0);
    if (bank) Succeed(game.Transport.InstallBank(new BankDefinition(1, 29, 0, 3, [0, 1, 2, 3]), game.Rules.ElevatorCostMinor));
    return game;
}
void Until(GameSession game, Func<bool> condition, int maximumSeconds, string failure)
{
    for (var elapsed = 0; elapsed < maximumSeconds && !condition(); elapsed++) game.Step();
    Check(condition(), $"{failure} (at {game.ClockText}, tick {game.Tick}).");
}
RoomOperation Op(GameSession game, long room) => game.OperationFor(room) ?? throw new Exception("Missing commissioned operation.");
void ValidateLedger(GameSession game)
{
    var cash = game.Sandbox ? 2_500_000_000L : 250_000_000L;
    long sequence = 0;
    foreach (var entry in game.World.Ledger)
    {
        Check(entry.Sequence > sequence, "Duplicate or unordered ledger sequence.");
        cash = checked(cash + entry.AmountMinor);
        Check(cash == entry.BalanceAfterMinor, "Ledger intermediate balance does not reconcile.");
        sequence = entry.Sequence;
    }
    Check(cash == game.World.CashMinor, "Cash does not match signed transactions.");
}
void ValidateOwnership(GameSession game)
{
    var people = game.People.Select(p => p.Id).ToHashSet();
    Check(people.Count == game.People.Count, "Duplicate logical person.");
    var journeys = game.Transport.Journeys.ToDictionary(j => j.PersonId);
    Check(journeys.Keys.All(people.Contains), "Transport owns a journey for a missing logical person.");
    var riders = game.Transport.Cars.SelectMany(c => c.PassengerIds).ToArray();
    Check(riders.Distinct().Count() == riders.Length, "A passenger occupies more than one car.");
    Check(riders.All(id => people.Contains(id) && journeys[id].State == JourneyState.Riding), "Passenger/car ownership mismatch.");
    Check(game.Transport.Cars.All(c => c.PassengerCount <= c.Capacity), "Car overloaded.");
    foreach (var op in game.Operations)
        Check(op.ReservationPersonId is null || people.Contains(op.ReservationPersonId.Value), "Hotel reservation references a missing guest.");
}

cases.Add(("An inaccessible upper-floor office earns no rent and receives no workers", () =>
{
    var game = Tower(bank: false);
    var office = Build(game, "office", 0, 1);
    game.Advance(12 * 3600);
    Check(!game.IsAccessible(office), "Upper-floor office unexpectedly accessible.");
    Check(Op(game, office).GrossRevenueMinor == 0 && game.People.Count == 0, "Income or people created without an access route.");
    Check(game.OperatingWarning(office).Contains("route"), "Missing route warning.");
    ValidateLedger(game);
}));
cases.Add(("Office workers physically arrive, pay one contract rent, and depart", () =>
{
    var game = Tower();
    var office = Build(game, "office", 0, 1);
    Until(game, () => game.Occupancy(office) > 0, 3600, "No office worker completed arrival");
    Check(game.CompletedTrips > 0, "Arrival did not count a completed trip.");
    Until(game, () => Op(game, office).GrossRevenueMinor > 0, 7200, "Occupied office did not pay its scheduled lease");
    Check(Op(game, office).GrossRevenueMinor == rules.For("office")!.PriceMinor, "Rent must be charged once per contract/day, not once per worker.");
    var revenue = Op(game, office).GrossRevenueMinor;
    game.Advance(1800);
    Check(Op(game, office).GrossRevenueMinor == revenue, "Office rent charged repeatedly within the same day.");
    Until(game, () => game.Hour >= 19 && game.People.All(p => p.RoomId != office), 12 * 3600, "Office workers did not physically leave");
    Check(game.CompletedTrips >= 2, "Departure did not complete a journey.");
    ValidateOwnership(game); ValidateLedger(game);
}));
cases.Add(("Food staffing and closure control real sales", () =>
{
    var game = Tower();
    var cafe = Build(game, "cafe", 0, 1);
    Succeed(game.SetStaff(cafe, 0)); game.Advance(7200);
    Check(Op(game, cafe).GrossRevenueMinor == 0, "Unstaffed cafe sold meals.");
    Succeed(game.SetStaff(cafe, rules.For("cafe")!.Staff));
    Until(game, () => Op(game, cafe).GrossRevenueMinor > 0, 3600, "Staffed cafe did not serve an arriving guest");
    Succeed(game.SetOpen(cafe, false));
    var revenue = Op(game, cafe).GrossRevenueMinor;
    game.Advance(3600);
    Check(Op(game, cafe).GrossRevenueMinor == revenue, "Closed cafe made additional sales.");
    Check(game.People.All(p => p.RoomId != cafe), "Closing failed to release customers through transport.");
    ValidateLedger(game);
}));
cases.Add(("Management rejects invalid changes without changing state", () =>
{
    var game = Tower(); var cafe = Build(game, "cafe", 0, 1);
    var original = Op(game, cafe);
    Check(!game.SetPrice(cafe, -1).Success && !game.SetPrice(cafe, 100_000_001).Success, "Invalid price accepted.");
    Check(!game.SetStaff(cafe, -1).Success && !game.SetStaff(cafe, 21).Success, "Invalid staffing accepted.");
    Check(!game.SetOpen(long.MaxValue, false).Success, "Unknown room managed.");
    Check(Op(game, cafe) == original, "Failed management command mutated operation.");
}));
cases.Add(("Hotel reserves one room before arrival and charges one stay", () =>
{
    var game = Tower(sandbox: true); var hotel = Build(game, "hotel-room", 0, 2);
    Until(game, () => Op(game, hotel).ReservationPersonId != null, 8 * 3600, "Hotel failed to reserve a guest");
    Check(game.ReservedCapacity(hotel) == 1, "Hotel reservation exceeds one room.");
    Check(game.Occupancy(hotel) == 0, "Reservation teleported guest into hotel.");
    Until(game, () => game.Occupancy(hotel) == 1, 1800, "Reserved hotel guest never arrived");
    var paid = Op(game, hotel).GrossRevenueMinor;
    Check(paid == rules.For("hotel-room")!.PriceMinor * rules.For("hotel-room")!.StayDays, "Stay was not billed once for the agreed duration.");
    game.Advance(3600);
    Check(game.ReservedCapacity(hotel) == 1 && Op(game, hotel).GrossRevenueMinor == paid, "Duplicate guest or repeated hotel charge.");
    ValidateOwnership(game); ValidateLedger(game);
}));
cases.Add(("Hotel checkout remains dirty until staffed cleaning physically completes", () =>
{
    var game = Tower(sandbox: true); var hotel = Build(game, "hotel-room", 0, 2);
    Until(game, () => game.Occupancy(hotel) == 1, 8 * 3600, "Hotel never opened a stay");
    Succeed(game.SetOpen(hotel, false));
    Until(game, () => Op(game, hotel).Dirty && game.People.All(p => p.RoomId != hotel), 3600, "Checkout did not leave the room dirty");
    Succeed(game.SetOpen(hotel, true));
    game.Advance(3600);
    Check(Op(game, hotel).Dirty && game.ReservedCapacity(hotel) == 0, "Dirty unserviced room was reassigned.");
    var depot = Build(game, "service-room", 6, 0);
    Succeed(game.Transport.InstallBank(new BankDefinition(2, 27, 0, 3, [0, 1, 2, 3], ServiceOnly: true), rules.ElevatorCostMinor));
    Succeed(game.SetStaff(depot, 0)); game.Advance(600);
    Check(Op(game, hotel).Dirty, "An unstaffed depot cleaned a room.");
    Succeed(game.SetStaff(depot, rules.For("service-room")!.Staff));
    Until(game, () => game.People.Any(p => p.ServiceTargetId == hotel), 600, "No physical cleaning job dispatched");
    Check(Op(game, hotel).Dirty, "Cleaning completed before staff reached the room.");
    Until(game, () => !Op(game, hotel).Dirty, 3600, "Cleaning worker did not complete hotel turnaround");
    Check(Op(game, hotel).Cleanliness >= 90, "Completed cleaning did not restore cleanliness.");
    ValidateOwnership(game);
}));
cases.Add(("Condominium sale and buyback preserve the original ownership price", () =>
{
    var game = Tower(); var condo = Build(game, "condo", 0, 1);
    Until(game, () => Op(game, condo).CondoSold, 12 * 3600, "Condo never sold after evening arrival");
    var salePrice = Op(game, condo).CondoSaleMinor;
    Check(salePrice > 0, "Missing recorded ownership price.");
    Check(!game.DemolishRoom(condo).Success && !game.SetOpen(condo, false).Success, "Owned condo allowed destructive closure.");
    Check(!game.SetPrice(condo, 0).Success, "Owned unit accepted a new listing.");
    var beforeBuyback = game.World.CashMinor;
    Succeed(game.BuyBackCondo(condo));
    Check(game.World.CashMinor == beforeBuyback - salePrice, "Buyback used the edited asking price instead of recorded sale price.");
    Check(!game.BuyBackCondo(condo).Success && game.World.CashMinor == beforeBuyback - salePrice, "Repeated buyback changed cash.");
    Until(game, () => game.People.All(p => p.RoomId != condo), 3600, "Bought-back owner did not depart");
    Succeed(game.DemolishRoom(condo)); ValidateLedger(game);
}));
cases.Add(("Maintenance cannot repair across a disconnected service route", () =>
{
    var game = Tower(sandbox: true); var office = Build(game, "office", 0, 1);
    game.Advance(18 * 3600);
    Check(Op(game, office).Condition < 85, "Test room did not age into a maintenance need.");
    Succeed(game.Transport.SetBankOutOfService(1, true));
    Build(game, "service-room", 6, 0);
    var condition = Op(game, office).Condition;
    game.Advance(1200);
    Check(Op(game, office).Condition <= condition, "Disconnected room was remotely repaired.");
    Check(game.People.All(p => p.ServiceTargetId != office), "Staff dispatched through a nonexistent service route.");
    Check(!game.RepairRoom(office).Success, "Maintenance request claimed success without an available route.");
    Succeed(game.Transport.SetBankOutOfService(1, false));
    Succeed(game.Transport.InstallBank(new BankDefinition(2, 27, 0, 3, [0, 1, 2, 3], ServiceOnly: true), rules.ElevatorCostMinor));
    Succeed(game.RepairRoom(office));
    Check(game.People.Any(p => p.ServiceTargetId == office), "Maintenance command did not immediately dispatch a physical worker.");
    var assignedCount = game.People.Count(p => p.ServiceTargetId == office);
    Succeed(game.RepairRoom(office));
    Check(game.People.Count(p => p.ServiceTargetId == office) == assignedCount, "Repeated request duplicated an assigned worker.");
    Until(game, () => game.People.Any(p => p.ServiceTargetId == office), 1800, "Restoring transport did not dispatch maintenance");
    Check(Op(game, office).Condition < 85, "Maintenance finished before worker travel and work.");
    Until(game, () => Op(game, office).Condition >= 90, 1800, "Routed maintenance never completed");
    Check(game.World.Ledger.Any(l => l.EntityId == office && l.Category == "Maintenance.Repair" && l.AmountMinor < 0), "Physical repair did not charge its expense.");
    ValidateOwnership(game); ValidateLedger(game);
}));
cases.Add(("Event preparation charges once and ticket revenue requires guests", () =>
{
    var game = Tower(sandbox: true); var hall = Build(game, "event-hall", 0, 1);
    var before = game.World.CashMinor;
    Succeed(game.ScheduleEvent(hall));
    var prepared = game.World.CashMinor;
    Check(prepared < before, "Event preparation was free.");
    Check(!game.ScheduleEvent(hall).Success && game.World.CashMinor == prepared, "Duplicate event preparation charged again.");
    game.Advance(1800);
    Check(Op(game, hall).GrossRevenueMinor == 0, "Event earned ticket revenue before its scheduled time.");
    Until(game, () => Op(game, hall).GrossRevenueMinor > 0, 7200, "Scheduled event received no ticketed arrivals");
    Check(game.CompletedTrips > 0, "Event ticket revenue did not require a trip."); ValidateLedger(game);
}));
cases.Add(("Occupied rooms and active shafts cannot be demolished", () =>
{
    var game = Tower(); var office = Build(game, "office", 0, 1);
    Until(game, () => game.Occupancy(office) > 0, 3600, "Office never occupied");
    var before = game.World.CashMinor;
    Check(!game.DemolishRoom(office).Success, "Demolished an occupied office.");
    Check(!game.DemolishFloor(3).Success, "Demolished a floor carrying a shaft.");
    Check(game.World.CashMinor == before, "Rejected demolition changed cash.");
    Succeed(game.SetOpen(office, false));
    Until(game, () => game.People.All(p => p.RoomId != office), 3600, "Office failed to empty");
    Succeed(game.DemolishRoom(office)); ValidateLedger(game);
}));
cases.Add(("Transport demolition preserves a working office and cancels uncompleted bank maintenance", () =>
{
    var game = Tower(sandbox: true);
    var office = Build(game, "office", 26, 1);
    Until(game, () => game.Occupancy(office) > 0 && game.Transport.ValidateRemoveBank(1).Success,
        3600, "The office never received workers from the elevator");
    // The first office commute no longer puts a whole point of wear on a new bank.
    var worn = game.CaptureSnapshot();
    worn.Transport.Banks[0] = worn.Transport.Banks[0] with { LiftMaintenance = new(12, 0, null, false) };
    game = GameSession.Deserialize(catalog, rules, locations, JsonSerializer.Serialize(worn, SimulationRules.JsonOptions));
    Succeed(game.RequestLiftService(1));
    Succeed(game.Transport.BuildStair(0, 25));
    Succeed(game.Transport.BuildEscalator(0, 20, 1));
    var occupancy = game.Occupancy(office);
    var cash = game.World.CashMinor;
    var rooms = JsonSerializer.Serialize(game.World.Rooms);
    Succeed(game.Transport.RemoveBank(1));
    Check(game.Transport.MaintenanceFor(1) == null && !game.RequestLiftService(1).Success,
        "Removed elevator retained a maintenance order.");
    Succeed(game.Transport.RemoveStair(0, 25));
    Check(game.IsAccessible(office), "Removing stairs also removed the escalator.");
    Succeed(game.Transport.RemoveStair(0, 20));
    Check(!game.IsAccessible(office) && game.Occupancy(office) == occupancy &&
        JsonSerializer.Serialize(game.World.Rooms) == rooms && game.World.CashMinor == cash,
        "Transport removal affected tenants, rooms or finances.");
    game = GameSession.Deserialize(catalog, rules, locations, game.Serialize());
    Check(game.Occupancy(office) == occupancy && game.Transport.Banks.Count == 0 && game.Transport.Stairs.Count == 0,
        "Transport demolition did not survive reloading.");
    Succeed(game.Transport.InstallBank(new(1, 29, 0, 3, [0, 1, 2, 3]), rules.ElevatorCostMinor));
    Check(game.Transport.MaintenanceFor(1) is { Wear: 0, WorkRemaining: 0 } && game.IsAccessible(office),
        "Replacement bank inherited an old work order or failed to restore access.");
    ValidateOwnership(game);
    ValidateLedger(game);
}));
cases.Add(("Room and transport placement preserve separate occupancy channels and symmetric family exclusions", () =>
{
    foreach (var transportFirst in new[] { false, true })
    {
        var game = Tower(bank: false, sandbox: true);
        void PlaceTransport()
        {
            Succeed(game.Transport.InstallBank(new(1, 29, 0, 3, [0, 1, 2, 3]), rules.ElevatorCostMinor));
            Succeed(game.Transport.BuildStair(1, 25, rules.StairCostMinor));
        }
        if (transportFirst) PlaceTransport();
        var hotel = Build(game, "hotel-room", 27, 1);
        var home = Build(game, "studio", 22, 1);
        var rooms = JsonSerializer.Serialize(game.World.Rooms);
        var operations = JsonSerializer.Serialize(game.Operations);
        var hotelCapacity = game.Rules.For("hotel-room")!.Capacity;
        var homeCapacity = game.Rules.For("studio")!.Capacity;
        if (!transportFirst) PlaceTransport();
        Check(rooms == JsonSerializer.Serialize(game.World.Rooms) && operations == JsonSerializer.Serialize(game.Operations),
            "Compatible transport changed room IDs, footprints, or operating state.");
        Check(game.OperationFor(hotel) != null && game.OperationFor(home) != null
            && game.Rules.For("hotel-room")!.Capacity == hotelCapacity && game.Rules.For("studio")!.Capacity == homeCapacity,
            "Transport placement replaced a room or reduced tenant capacity.");
        Check(game.Transport.Occupies(29, 1) && game.Transport.Occupies(25, 1), "Colocated transport lost its own footprint.");
        Succeed(game.Transport.RemoveStair(1, 25)); Succeed(game.Transport.RemoveBank(1));
        Check(rooms == JsonSerializer.Serialize(game.World.Rooms) && operations == JsonSerializer.Serialize(game.Operations),
            "Removing transport damaged its colocated rooms.");
        Check(!game.BuildRoom("parking", 0, 1).Success, "Room compatibility bypassed the basement-only parking rule.");
        ValidateLedger(game);
    }

    // A deliberately restrictive per-family profile still rejects the same pair in
    // either construction order, through the authoritative session command boundary.
    var restricted = rules.Transport with { Placement = rules.Transport.Placement.Select(rule =>
        rule.Family is TransportFamily.Stair or TransportFamily.PublicElevator ? rule with { AllowsRooms = false } : rule).ToArray() };
    var rulesNode = JsonNode.Parse(rulesJson)!;
    rulesNode["transport"] = JsonSerializer.SerializeToNode(restricted, SimulationRules.JsonOptions);
    var restrictedRules = SimulationRules.Load(rulesNode.ToJsonString(), catalog);
    var upperConflict = Tower(bank: false, sandbox: true, tuning: restrictedRules);
    Succeed(upperConflict.Transport.BuildStair(1, 29, rules.StairCostMinor));
    var prior = upperConflict.Serialize();
    var quote = upperConflict.ValidateRoom("compact-maisonette", 27, 0);
    Check(!quote.Success && quote.Message.Contains("floor 1", StringComparison.OrdinalIgnoreCase)
        && !upperConflict.BuildRoom("compact-maisonette", 27, 0).Success && upperConflict.Serialize() == prior,
        "A restricted landing on the upper floor needs a floor-specific atomic rejection.");
    foreach (var elevator in new[] { false, true })
    foreach (var transportFirst in new[] { false, true })
    {
        var game = Tower(bank: false, sandbox: true, tuning: restrictedRules);
        CommandResult Place() => elevator
            ? game.Transport.InstallBank(new(1, 29, 0, 3, [0, 1, 2, 3]), rules.ElevatorCostMinor)
            : game.Transport.BuildStair(1, 29, rules.StairCostMinor);
        if (transportFirst) Succeed(Place()); else Build(game, "hotel-room", 27, 1);
        var before = game.Serialize();
        var rejected = transportFirst ? game.BuildRoom("hotel-room", 27, 1) : Place();
        Check(!rejected.Success && before == game.Serialize(), "Family-specific room exclusion was asymmetric or changed state on failure.");
    }
}));
cases.Add(("Utility capacity and staffed plants affect which rooms operate", () =>
{
    var game = Tower(); var rooms = new List<long>();
    for (var floor = 1; floor <= 3; floor++)
        for (var x = 0; x < 24; x += 4) rooms.Add(Build(game, "studio", x, floor));
    var last = rooms[^1];
    Check(!game.HasUtilities(last), "Municipal utility capacity silently serves unlimited rooms.");
    var plant = Build(game, "utility-room", 6, 0);
    Check(game.HasUtilities(last), "Staffed accessible utility plant did not increase capacity.");
    Succeed(game.SetStaff(plant, 0));
    Check(!game.HasUtilities(last), "Unstaffed utility plant kept capacity online.");
}));
cases.Add(("All thirteen locations support ordinary office income without exclusive transport", () =>
{
    foreach (var location in locations.Locations)
    {
        var game = Tower(location: location.Id); var office = Build(game, "office", 0, 1);
        game.Advance(2 * 3600);
        Check(Op(game, office).GrossRevenueMinor > 0, $"Ordinary operating path failed in {location.Name}.");
        Check(game.World.Rooms.All(r => r.DefinitionId is not ("subway" or "dock")), "Ordinary path depends on exclusive transport.");
    }
}));
cases.Add(("Session construction keeps all geography restrictions in sandbox", () =>
{
    foreach (var location in locations.Locations)
    foreach (var site in location.Sites)
    {
        var game = new GameSession(catalog, rules, locations, location.Id, site.Id, true);
        Build(game, "lobby", 25, 0);
        for (int level = -1; level >= -3; level--)
        {
            Succeed(game.BuildFloorSpan(level, 0, 32));
            Succeed(game.Transport.BuildStair(level, 24, rules.StairCostMinor));
        }
        Check(game.ValidateRoom("subway", 0, -3).Success == (location.HasOperatingSubway && site.SubwayConnection), $"Subway gate bypass in {location.Id}/{site.Id}.");
        Check(game.ValidateRoom("dock", 0, 0).Success == (location.Id == "hawaii" && site.Waterfront), $"Dock gate bypass in {location.Id}/{site.Id}.");
        Check(!game.ValidateRoom("subway", 0, 0).Success && !game.ValidateRoom("dock", 0, -1).Success, "Transport facility allowed wrong elevation.");
    }
    var normal = new GameSession(catalog, rules, locations, "hawaii", "waterfront");
    Check(!normal.ValidateRoom("dock", 0, 0).Success, "Normal rank-one tower bypassed optional dock rank.");
}));
cases.Add(("Subway demand follows the local clock, service hours and station capacity", () =>
{
    var station = rules.For("subway")!;
    int[] hourly = [0, 0, 0, 0, 0, 0, 8, 40, 40, 40, 16, 24, 24, 24, 16, 16, 16, 40, 40, 40, 16, 8, 8, 8];
    for (int hour = 0; hour < hourly.Length; hour++)
        Check(SubwayDemand.BaseVisitorsPerTrain(station, hour) == hourly[hour], $"Incorrect subway demand at {hour:D2}:00.");
    Check(SubwayDemand.BaseVisitorsPerTrain(station with { Capacity = 5 }, 8) == 5, "Train exceeded station capacity.");
    Check(SubwayDemand.BaseVisitorsPerTrain(station with { OpenHour = 9 }, 8) == 0 &&
        SubwayDemand.BaseVisitorsPerTrain(station with { CloseHour = 18 }, 18) == 0, "Outside service hours.");
}));
cases.Add(("Subway demand can fill all 1,300 places with real passengers on a single train", () =>
{
    var game = new GameSession(catalog, rules, locations, "tokyo", "transit", sandbox: true);
    game.Advance(8 * 3600 - game.ClockOriginSeconds);
    Succeed(game.BuildLobby(0, 0, 8, 1));
    for (int floor = -1; floor >= -3; floor--)
    {
        Succeed(game.BuildFloorSpan(floor, 0, 32));
        Succeed(game.Transport.BuildStair(floor, 2, rules.StairCostMinor));
    }
    long station = Build(game, "subway", 6, -3);
    // Five food courts provide 2,160 places. Commission the block together
    // so the test exercises real construction and prices with a single sync.
    for (int i = 0; i < 7; i++) Succeed(game.World.BuildRoom("utility-room", 8 + i * 4, 0));
    for (int floor = 1; floor <= 5; floor++)
    {
        Succeed(game.World.BuildFloorSpan(floor, 0, 224));
        Succeed(game.Transport.BuildStair(floor - 1, 2, rules.StairCostMinor));
        for (int x = 8; x < 224; x += catalog.Get("cafe").Width)
            Succeed(game.World.BuildRoom("cafe", x, floor));
    }
    game.SynchronizeConstruction();
    game.Advance(60);
    int capacity = rules.For("subway")!.Capacity;
    var passengers = game.People.Where(p => p.Role == "Tourist").ToArray();
    Check(capacity == 1300 && passengers.Length == capacity && Op(game, station).LastSubwayArrivals == capacity &&
        game.SubwayPassengers(station) == capacity, $"High-demand train brought {passengers.Length}, platform holds {game.SubwayPassengers(station)}.");
    var orders = game.FoodOrders.ToDictionary(order => order.PersonId);
    Check(passengers.All(p => p.CreatedAt == game.Tick && game.WalletBalance(p.Id).HasValue &&
        game.Transport.JourneyFor(p.Id) != null && orders.TryGetValue(p.Id, out var order) && order.RoomId == p.RoomId),
        "A subway passenger lacks a wallet, journey or matching café order.");
    Check(game.World.Rooms.Where(r => r.DefinitionId == "cafe").All(r => game.ReservedCapacity(r.Id) <= rules.For("cafe")!.Capacity),
        "A train overbooked a destination.");
    ValidateOwnership(game);
    string save = game.Serialize();
    var resumed = GameSession.Deserialize(catalog, rules, locations, save);
    Check(resumed.SubwayPassengers(station) == capacity && resumed.Serialize() == save, "Full station changed on reload.");
    Console.WriteLine($"Subway station · {passengers.Length} passengers from one train with {orders.Count} total café orders.");
}));
cases.Add(("Subway demand sends more people at rush hour, survives reload and stops on closure", () =>
{
    (GameSession Game, long Station, int Visitors) FirstTrain(int hour)
    {
        var game = new GameSession(catalog, rules, locations, "tokyo", "transit", sandbox: true);
        game.Advance(hour * 3600 - game.ClockOriginSeconds);
        Succeed(game.BuildLobby(0, 0, 8, 1));
        for (int floor = -1; floor >= -3; floor--)
        {
            Succeed(game.BuildFloorSpan(floor, 0, 32));
            Succeed(game.Transport.BuildStair(floor, 2, rules.StairCostMinor));
        }
        var id = Build(game, "subway", 6, -3);
        // Same destination mix and spare capacity for both trains. Street customers
        // have a different role and must not inflate the subway headcount.
        for (int i = 0; i < 6; i++) Build(game, "cafe", 8 + i * catalog.Get("cafe").Width, 0);
        game.Advance(60);
        int visitors = game.People.Count(p => p.Role == "Tourist");
        Check(Op(game, id).LastArrivalTick == game.Tick && Op(game, id).LastSubwayArrivals == visitors && visitors > 0 &&
            visitors <= rules.For("subway")!.Capacity, $"Invalid {hour}:00 train ({visitors}).");
        ValidateOwnership(game);
        return (game, id, visitors);
    }

    var (game, id, peak) = FirstTrain(8);
    int late = FirstTrain(21).Visitors;
    Check(peak > 8 && peak > late, $"Expected a larger morning wave, got {peak} morning and {late} late.");
    Console.WriteLine($"Subway station · {peak} visitors in the morning and {late} late in the evening.");
    long first = game.Tick;
    int interval = rules.For("subway")!.ArrivalIntervalSeconds;
    var beforeCounts = game.CaptureSnapshot();
    int stationIndex = Array.FindIndex(beforeCounts.Operations, o => o.RoomId == id);
    beforeCounts.Operations[stationIndex] = Op(game, id) with { LastSubwayArrivals = null };
    var legacy = GameSession.Deserialize(catalog, rules, locations, JsonSerializer.Serialize(beforeCounts, SimulationRules.JsonOptions));
    Check(Op(legacy, id).LastSubwayArrivals == null && Op(legacy, id).LastArrivalTick == first, "Legacy station lost its schedule.");
    beforeCounts.Operations[stationIndex] = Op(game, id) with { LastSubwayArrivals = 1301 };
    try
    {
        GameSession.Deserialize(catalog, rules, locations, JsonSerializer.Serialize(beforeCounts, SimulationRules.JsonOptions));
        throw new Exception("A corrupted passenger count was accepted.");
    }
    catch (SaveValidationException) { }
    var resumed = GameSession.Deserialize(catalog, rules, locations, game.Serialize());
    Check(Op(resumed, id).LastSubwayArrivals == peak && resumed.SubwayPassengers(id) == peak,
        "Saved station headcount changed on reload.");
    var noDestinations = GameSession.Deserialize(catalog, rules, locations, game.Serialize());
    foreach (var room in noDestinations.World.Rooms.Where(r => r.DefinitionId == "cafe"))
        Succeed(noDestinations.SetOpen(room.Id, false));
    noDestinations.Advance(interval);
    Check(Op(noDestinations, id).LastArrivalTick == first + interval && Op(noDestinations, id).LastSubwayArrivals == 0 &&
        noDestinations.SubwayPassengers(id) == 0, "A rush-hour train admitted visitors without open destinations.");
    game.Advance(interval);
    legacy.Advance(interval);
    resumed.Advance(interval);
    Check(Op(resumed, id).LastArrivalTick == first + interval &&
        Op(resumed, id).LastSubwayArrivals == resumed.People.Count(p => p.Role == "Tourist" && p.CreatedAt == resumed.Tick) &&
        resumed.Serialize() == game.Serialize() && resumed.Serialize() == legacy.Serialize(),
        "Resuming a live train duplicated or lost arrivals.");
    Succeed(resumed.SetOpen(id, false));
    long closed = resumed.Tick;
    resumed.Advance(interval);
    Check(Op(resumed, id).LastArrivalTick == closed && !resumed.People.Any(p => p.Role == "Tourist" && p.CreatedAt > closed),
        "A closed station admitted another train.");
}));
cases.Add(("Subway rank-four permit, three basement floors, shared transport and one purchase", () =>
{
    var game = new GameSession(catalog, rules, locations, "tokyo", "transit");
    Build(game, "lobby", 0, 0);
    var definition = catalog.Get("subway");
    Check(definition is { Width: 24, Height: 3 }, "Wrong station footprint.");
    void Reject(int x, int floor, string reason)
    {
        string before = game.Serialize();
        var preview = game.ValidateRoom("subway", x, floor);
        Check(!preview.Success && preview.Message.Contains(reason, StringComparison.OrdinalIgnoreCase) &&
            !game.BuildRoom("subway", x, floor).Success && before == game.Serialize(),
            $"Subway {x}/{floor} expected {reason}, got {preview.Message}.");
    }

    Reject(0, -3, "rank 4");
    Succeed(game.World.PromoteRank(4));
    for (int floor = -1; floor >= -3; floor--)
        Succeed(game.BuildFloorSpan(floor, 0, floor == -3 ? 23 : 96));
    Reject(0, -3, "footprint");
    Succeed(game.BuildFloorSpan(-3, 23, 96));
    foreach (var floor in new[] { -2, -1, 0, 1 }) Reject(0, floor, "underground");
    Reject(0, -3, "both directions");
    for (int level = -1; level >= -3; level--) Succeed(game.Transport.BuildStair(level, 20, rules.StairCostMinor));
    Succeed(game.Transport.BuildEscalator(-1, 40, 1, rules.EscalatorCostMinor));
    Succeed(game.Transport.InstallBank(new(1, 66, -2, 0, [-2, 0]), rules.ElevatorCostMinor));
    Succeed(game.ValidateRoom("subway", 40, -3));
    Succeed(game.ValidateRoom("subway", 66, -3));
    var room = Build(game, "office", 80, -1);
    Reject(72, -3, "overlap");
    Succeed(game.DemolishRoom(room));
    var cash = game.World.CashMinor;
    int count = game.World.Ledger.Count;
    Check(game.ValidateRoom("subway", 0, -3).CostMinor == definition.CostMinor, "Wrong construction preview price.");
    long station = Build(game, "subway", 0, -3);
    Check(game.IsAccessible(station) && game.World.CashMinor == cash - definition.CostMinor &&
        game.World.Ledger.Count == count + 1, "Station cost or route incorrect.");
    var saved = game.Serialize();
    for (int level = -1; level >= -3; level--)
        Check(!game.BuildRoom("office", 23, level).Success && !game.World.ValidateDemolishFloor(level).Success,
            $"Station lost support or occupancy on {level}.");
    Check(game.Serialize() == saved, "Rejected room overlap changed the station.");
    Succeed(game.Transport.BuildStair(-1, 16, rules.StairCostMinor));
    Succeed(game.Transport.BuildEscalator(-2, 12, 1, rules.EscalatorCostMinor));
    Succeed(game.Transport.InstallBank(new BankDefinition(2, 2, -3, 0, [-3, -2, -1, 0]), rules.ElevatorCostMinor));
    var connected = game.Serialize();
    Check(GameSession.Deserialize(catalog, rules, locations, connected).Serialize() == connected,
        "Connections on the three station levels changed on reload.");
    game = GameSession.Deserialize(catalog, rules, locations, saved);
    Check(game.Serialize() == saved, "Station changed on reload.");
    // Removing the only connection blocks the terminal. One new escalator
    // reconnects both routes, including when built with the former down flag.
    var detour = GameSession.Deserialize(catalog, rules, locations, saved);
    Succeed(detour.Transport.RemoveStair(-3, 20));
    Check(!detour.IsAccessible(station) && !detour.ValidateRoom("subway", 70, -3).Success,
        "An isolated terminal admitted visitors.");
    Succeed(detour.Transport.BuildEscalator(-3, 28, -1, rules.EscalatorCostMinor));
    Check(detour.Transport.CanReach(0, 0, -3, 0) && detour.Transport.CanReach(-3, 0, 0, 0) &&
        detour.IsAccessible(station) && detour.ValidateRoom("subway", 70, -3).Success,
        "A single escalator did not reconnect the station in both directions.");
    Succeed(game.DemolishRoom(station));
    Check(game.World.CashMinor == cash - definition.CostMinor + definition.CostMinor / 2 &&
        !game.DemolishRoom(station).Success, "Incorrect station salvage.");
    for (int level = -1; level >= -3; level--) Build(game, "office", 0, level);
    var removed = game.Serialize();
    Check(GameSession.Deserialize(catalog, rules, locations, removed).Serialize() == removed,
        "Station demolition prevented loading.");
}));
cases.Add(("Fixed steps produce identical sessions across render deltas and speeds", () =>
{
    GameSession Run(double delta, int frames, int speed)
    {
        var game = Tower(); Build(game, "office", 0, 1); Build(game, "cafe", 5, 1);
        var runner = new FixedStepRunner(rules); runner.SetSpeed(speed);
        for (var i = 0; i < frames; i++) runner.Advance(delta, game.Step);
        while (runner.BacklogSeconds >= 1) runner.Advance(0, game.Step);
        Check(game.Tick == 3600, "Equal simulated hour did not produce 3600 seconds.");
        return game;
    }
    var sixty = Run(1.0 / 60, 3600, 1);
    var thirty = Run(1.0 / 30, 1800, 1);
    var fast = Run(1.0 / 60, 900, 4);
    Check(sixty.Serialize() == thirty.Serialize() && sixty.Serialize() == fast.Serialize(), "Presentation cadence or speed changed simulation outcomes.");
}));
cases.Add(("Bounded catch-up preserves time and pause freezes backlog", () =>
{
    var runner = new FixedStepRunner(rules); long ticks = 0;
    var produced = runner.Advance(60, () => ticks++);
    Check(produced == rules.MaxStepsPerFrame && ticks <= rules.MaxStepsPerFrame, "Frame exceeded fixed-step work bound.");
    var queued = runner.BacklogSeconds;
    Check(queued > 0, "Overload silently discarded time.");
    runner.SetSpeed(0); runner.Advance(60, () => ticks++);
    Check(runner.BacklogSeconds == queued && ticks == produced, "Paused simulation consumed backlog or accepted new elapsed game time.");
    runner.SetSpeed(1);
    while (runner.BacklogSeconds >= 1) runner.Advance(0, () => ticks++);
    Check(ticks == 60L * rules.GameSecondsPerRealSecond, "Catch-up skipped or invented ticks.");
    foreach (var invalid in new[] { -1.0, double.NaN, double.PositiveInfinity })
    {
        var rejected = false; try { runner.Advance(invalid, () => ticks++); } catch (ArgumentOutOfRangeException) { rejected = true; }
        Check(rejected, "Invalid frame delta accepted.");
    }
}));
cases.Add(("Active elevator travel survives session save and deterministic continuation", () =>
{
    var game = Tower(); Build(game, "office", 0, 3); Build(game, "cafe", 5, 2);
    Until(game, () => game.Transport.Journeys.Any(j => j.State == JourneyState.Riding), 3600, "No riding state reached for checkpoint");
    var checkpoint = game.Serialize();
    var restored = GameSession.Deserialize(catalog, rules, locations, checkpoint);
    Check(restored.Serialize() == checkpoint, "Save roundtrip changed active session state.");
    game.Advance(7200); restored.Advance(7200);
    Check(game.Serialize() == restored.Serialize(), "Restored active travel diverged from uninterrupted simulation.");
    ValidateOwnership(restored); ValidateLedger(restored);
}));
cases.Add(("Three-day mixed tower preserves passenger ownership and exact finances", () =>
{
    var game = Tower(sandbox: true);
    Build(game, "service-room", 6, 0); Build(game, "security-room", 9, 0);
    Build(game, "office", 0, 1); Build(game, "cafe", 5, 1); Build(game, "studio", 9, 1);
    Build(game, "hotel-room", 0, 2); Build(game, "hotel-room", 3, 2); Build(game, "condo", 6, 2);
    Build(game, "shop", 11, 2); Build(game, "cinema", 0, 3);
    for (var hour = 0; hour < 72; hour++) { game.Advance(3600); ValidateOwnership(game); ValidateLedger(game); }
    Check(game.Reports.Count >= 3, "No daily reports produced during multiday operation.");
    Check(game.CompletedTrips > 50 && game.Operations.Sum(o => o.GrossRevenueMinor) > 0, "Mixed tower did not actually operate.");
    Check(game.Reports.Any(r => r.Arrivals > 0) && game.Reports.Any(r => r.Departures > 0), "Reports failed to record physical arrivals and departures.");
    var restored = GameSession.Deserialize(catalog, rules, locations, game.Serialize());
    game.Advance(3600); restored.Advance(3600);
    Check(game.Serialize() == restored.Serialize(), "Multiday save continuation lost operational state.");
}));
cases.Add(("Release progression requires real success and defines all seven ranks", () =>
{
    Check(rules.Promotions.Select(p => p.Rank).SequenceEqual(Enumerable.Range(2, 6)), "Missing seven-rank promotion thresholds.");
    Check(rules.Provenance.Contains("provisional", StringComparison.OrdinalIgnoreCase), "Unapproved tuning must be identified.");
    var game = new GameSession(catalog, rules, locations);
    game.Advance(3 * 86400);
    Check(game.World.Rank == 1, "Empty tower automatically promoted.");
}));
cases.Add(("Empty thresholds cannot bypass the seven-rank progression rules", () =>
{
    var node = JsonNode.Parse(rulesJson)!.AsObject();
    foreach (var promotion in node["promotions"]!.AsArray())
    {
        foreach (var key in new[] { "population", "dailyProfitMinor", "satisfaction", "cleanliness", "hotelRooms", "successfulTrips" }) promotion![key] = 0;
        promotion!["diversity"] = 1;
    }
    try { SimulationRules.Load(node.ToJsonString(), catalog); }
    catch (ContentValidationException) { return; }
    throw new Exception("An empty tower could bypass daily evidence and the final assessment.");
}));

cases.Add(("Office commute factory purchases one accessible normal-budget scenario", () =>
{
    foreach (var count in new[] { 1, 3, 6 })
    {
        var game = OfficeCommuteScenario.Create(catalog, rules, locations, count);
        Check(!game.Sandbox && game.World.Rank == 1 && game.Tick == 0, "Scenario bypassed normal starting conditions.");
        Check(game.World.Floors.Order().SequenceEqual(new[] { 0, 1, 2, 3 }), "Scenario must have exactly four slabs.");
        var offices = game.World.Rooms.Where(r => r.DefinitionId == "office").ToArray();
        Check(offices.Length == count && game.World.Rooms.Count == count + 1, "Unexpected scenario facilities.");
        Check(count != 3 || offices.All(r => r.Floor == 3), "Default offices must be on floor three.");
        Check(offices.All(r => game.IsAccessible(r.Id)), "Scenario created inaccessible offices.");
        Check(game.Transport.Banks.Count == 1 && game.Transport.Cars[0].Capacity == 6 && game.Transport.Stairs.Count == 0,
            "A bypass route or wrong car capacity changed the queue experiment.");
        var expectedCost = 3 * catalog.FloorConstructionCostMinor + catalog.Get("lobby").CostMinor
            + count * catalog.Get("office").CostMinor + rules.ElevatorCostMinor;
        Check(game.World.CashMinor == 250_000_000 - expectedCost, "Factory omitted construction or transport costs.");
        Check(game.People.Count == 0 && game.Transport.Journeys.Count == 0, "Factory fabricated starting occupants.");
        ValidateLedger(game);
    }
    foreach (var count in new[] { 0, 7 })
    {
        var rejected = false;
        try { OfficeCommuteScenario.Create(catalog, rules, locations, count); } catch (ArgumentOutOfRangeException) { rejected = true; }
        Check(rejected, "Invalid office count was accepted.");
    }
}));
cases.Add(("Office commute accounts for every worker through queues, rent, the 18:00 shift end and physical exit", () =>
{
    var game = OfficeCommuteScenario.Create(catalog, rules, locations);
    var offices = game.World.Rooms.Where(r => r.DefinitionId == "office").ToArray();
    var demand = offices.Length * rules.For("office")!.Capacity;
    Until(game, () => game.People.Count == demand, 600, "The 08:00 office demand did not appear");
    var original = game.People.Select(p => p.Id).ToHashSet();
    var boarded = new HashSet<long>(); var returnedByCar = new HashSet<long>(); var arrived = new HashSet<long>(); var exited = new HashSet<long>();
    var arrivalTimes = new HashSet<long>();
    var maximumQueue = 0; var fullDepartureWithQueue = false; var sawActualTravel = false; var shiftEndObserved = false;
    var previousPeople = game.People.ToDictionary(p => p.Id);
    var previousJourneys = game.Transport.Journeys.ToDictionary(j => j.PersonId);
    var previousTick = game.Tick;
    while (game.Tick < 13 * 3600 && exited.Count < demand)
    {
        game.Step();
        ValidateOwnership(game);
        var people = game.People.ToDictionary(p => p.Id);
        var journeys = game.Transport.Journeys.ToDictionary(j => j.PersonId);
        Check(people.Keys.All(original.Contains), "The commute replaced or invented a worker.");
        foreach (var person in people.Values)
        {
            Check(person.Role == "Worker", "Non-worker demand entered the isolated scenario.");
            var journey = journeys[person.Id];
            if (journey.State == JourneyState.Riding)
            {
                if (person.Activity == PersonActivity.Arriving) boarded.Add(person.Id);
                if (person.Activity == PersonActivity.Leaving) returnedByCar.Add(person.Id);
            }
            if (person.Activity == PersonActivity.Visiting)
            {
                Check(journey.State == JourneyState.Arrived && journey.Floor == 3, "An office worker also owns a queue or car.");
                Check(boarded.Contains(person.Id), "Worker reached an office without an elevator ride.");
                Check(person.ActionAt == person.CreatedAt + 10 * 3600, "Commute duration moved the 18:00 shift deadline.");
                if (arrived.Add(person.Id)) arrivalTimes.Add(game.Tick);
            }
        }
        foreach (var removed in previousPeople.Keys.Except(people.Keys))
        {
            Check(previousPeople[removed].Activity == PersonActivity.Leaving && returnedByCar.Contains(removed), "Worker disappeared without a return trip.");
            var last = previousJourneys[removed];
            Check(last.Floor == 0 && last.DrawFloor == 0 && last.X <= 1, "Worker disappeared before walking through the ground entrance.");
            exited.Add(removed);
        }
        Check(people.Count + exited.Count == demand, "Logical workers were lost or duplicated.");
        foreach (var office in offices)
            Check(game.Occupancy(office.Id) == people.Values.Count(p => p.RoomId == office.Id && p.Activity == PersonActivity.Visiting), "Office occupancy disagrees with logical workers.");
        var car = game.Transport.Cars[0];
        var queue = journeys.Values.Count(j => j.State == JourneyState.Waiting);
        maximumQueue = Math.Max(maximumQueue, queue);
        fullDepartureWithQueue |= car.PassengerCount == car.Capacity && car.State == CarState.Traveling && queue > 0;
        sawActualTravel |= car.State == CarState.Traveling && car.DrawFloor > 0 && car.DrawFloor < 3;
        if (game.Hour == 18 && game.Minute == 0 && !shiftEndObserved)
        {
            Check(previousTick + 1 == game.Tick && arrived.Count == demand, "Not all workers arrived before their shift ended.");
            Check(people.Values.All(p => p.Activity == PersonActivity.Leaving), "Workers with different arrival times did not all leave at 18:00.");
            shiftEndObserved = true;
        }
        previousPeople = people; previousJourneys = journeys; previousTick = game.Tick;
    }
    Check(demand == 24 && maximumQueue > 6 && fullDepartureWithQueue && sawActualTravel, "The scenario did not exercise a full car and real queues/travel.");
    Check(boarded.SetEquals(original) && returnedByCar.SetEquals(original) && arrived.SetEquals(original) && exited.SetEquals(original), "Not every original worker completed both car journeys.");
    Check(arrivalTimes.Count > 1 && shiftEndObserved, "Staggered arrivals and fixed shift end were not observed.");
    Check(game.CompletedTrips == demand * 2 && game.People.Count == 0 && game.Transport.Journeys.Count == 0
        && game.Transport.Metrics.Waiting == 0 && game.Transport.Cars[0].PassengerCount == 0, "Evening demand failed to drain completely.");
    foreach (var office in offices)
    {
        var receipts = game.World.Ledger.Where(e => e.Category == "Lease.Office" && e.EntityId == office.Id).ToArray();
        Check(receipts.Length == 1 && receipts[0].AmountMinor == rules.For("office")!.PriceMinor, "Office contract rent was omitted or charged more than once.");
    }
    Check(game.Transport.Metrics.AbandonedTrips == 0, "Default commute lost workers to patience.");
    ValidateLedger(game);
}));
cases.Add(("Office commute saves a full moving car and waiting queue with identical continuation", () =>
{
    var game = OfficeCommuteScenario.Create(catalog, rules, locations);
    Until(game, () => game.Transport.Cars[0].State == CarState.Traveling && game.Transport.Cars[0].PassengerCount == 6
        && game.Transport.Metrics.Waiting > 0, 900, "No full-car/queue checkpoint occurred");
    var checkpoint = game.Serialize();
    var restored = GameSession.Deserialize(catalog, rules, locations, checkpoint);
    Check(restored.Serialize() == checkpoint, "Checkpoint roundtrip changed active commute ownership.");
    for (var step = 0; step < 60; step++)
    {
        game.Advance(60); restored.Advance(60);
        Check(game.Serialize() == restored.Serialize(), "Restored commute diverged across a car cycle or rent event.");
        ValidateOwnership(restored);
    }
    Check(restored.CompletedTrips == 24 && restored.Population == 24, "Checkpoint continuation lost an arriving worker.");
}));
cases.Add(("Office commute rejects occupied edits atomically and recovers disconnected departing workers", () =>
{
    var game = OfficeCommuteScenario.Create(catalog, rules, locations);
    Until(game, () => game.Transport.Cars[0].State == CarState.Traveling && game.Transport.Cars[0].PassengerCount > 0,
        900, "No occupied traveling car for edit protection");
    var bank = game.Transport.Banks[0].Definition;
    var original = game.Serialize();
    Check(!game.Transport.ConfigureBank(bank with { Stops = [0, 1, 2] }).Success, "Stop edit erased an onboard destination.");
    Check(!game.Transport.RemoveBank(bank.Id).Success, "Moving bank was removed.");
    Check(!game.DemolishFloor(3).Success, "Occupied transport slab was removed.");
    Check(game.Serialize() == original, "A rejected edit changed the authoritative session.");
    Until(game, () => game.People.Count == 24 && game.People.All(p => p.Activity == PersonActivity.Visiting)
        && game.Transport.Cars[0].State == CarState.Idle, 1200, "Workers did not settle into offices");
    var people = game.People.Select(p => p.Id).ToHashSet();
    Succeed(game.Transport.ConfigureBank(bank with { Stops = [0, 1, 2] }));
    var outbound = game.CaptureSnapshot().Prestige!.Career.Requests;
    foreach (var office in game.World.Rooms.Where(r => r.DefinitionId == "office")) Succeed(game.SetOpen(office.Id, false));
    game.Advance(120);
    Check(game.CaptureSnapshot().Prestige!.Career.Requests == outbound + 24, "Unserved return trips were missed or counted twice.");
    Check(game.People.Count == 24 && game.People.All(p => p.Activity == PersonActivity.Stranded), "Disconnected departures disappeared or bypassed the missing stop.");
    Check(game.Transport.Journeys.All(j => j.Floor == 3 && j.State == JourneyState.Arrived), "Disconnected workers changed physical floor.");
    ValidateOwnership(game);
    Succeed(game.Transport.ConfigureBank(bank));
    Until(game, () => game.People.Count == 0, 1800, "Restored stop did not recover physically stranded workers");
    Check(game.CompletedTrips == people.Count * 2 && game.Transport.Journeys.Count == 0, "Controlled retry lost or duplicated a journey.");
    ValidateOwnership(game); ValidateLedger(game);
}));
cases.Add(("Office commute pause and 1x versus 4x preserve identical car and queue state", () =>
{
    GameSession RunCommute(int speed, int frames)
    {
        var game = OfficeCommuteScenario.Create(catalog, rules, locations);
        var runner = new FixedStepRunner(rules); runner.SetSpeed(speed);
        for (var frame = 0; frame < frames; frame++) runner.Advance(1d / 60, game.Step);
        return game;
    }
    var normal = RunCommute(1, 400);
    var fast = RunCommute(4, 100);
    Check(normal.Tick == 400 && normal.Serialize() == fast.Serialize(), "Speed changed a live office commute.");
    Check(normal.Transport.Metrics.Waiting > 0 || normal.Transport.Metrics.Riding > 0, "Pause fixture missed active transport.");
    var paused = normal.Serialize();
    var runner = new FixedStepRunner(rules); runner.SetSpeed(0);
    for (var frame = 0; frame < 600; frame++) runner.Advance(1d / 60, normal.Step);
    Check(normal.Serialize() == paused, "Paused commute advanced people, cars, money, or time.");
}));
cases.Add(("Office commute late-arrival fixture departs physically after the shift without entering or earning rent", () =>
{
    var game = OfficeCommuteScenario.Create(catalog, rules, locations, officeCount: 1, elevatorCapacity: 8);
    Until(game, () => game.Transport.Cars[0].State == CarState.Traveling && game.Transport.Cars[0].PassengerCount == 8,
        900, "No fully boarded late-arrival checkpoint");
    // Explicit edge-case fixture: the same in-flight arriving save is placed at the shift
    // deadline. Arriving ActionAt remains its existing duration format; no rules are changed.
    var state = game.CaptureSnapshot();
    var shiftEnd = state.People.Single(p => p.Id == 1).CreatedAt + state.People.Single(p => p.Id == 1).ActionAt;
    // The synthetic time jump has no intervening hourly observations. Start a fresh analytics window at the jump.
    state = state with { Analytics = null, Tick = shiftEnd, World = state.World with { Clock = state.World.Clock! with { CurrentTick = shiftEnd } },
        Transport = state.Transport with { CurrentTick = shiftEnd } };
    var late = GameSession.Deserialize(catalog, rules, locations, JsonSerializer.Serialize(state, SimulationRules.JsonOptions));
    for (var tick = 0; tick < 600 && late.People.Count > 0; tick++)
    {
        late.Step(); ValidateOwnership(late);
        Check(late.People.All(p => p.Activity != PersonActivity.Visiting), "Worker entered an office after its original shift ended.");
    }
    Check(late.People.Count == 0 && late.CompletedTrips == 16, "Late workers did not physically return through the elevator.");
    Check(late.World.Ledger.All(e => e.Category != "Lease.Office"), "A closed-shift late arrival earned office rent.");
}));

RoomPresentationCases.Register(cases, catalog, rules, locations);
RoomDisplacementCases.Register(cases, catalog, rules, locations);
TransferCases.Register(cases, catalog, rules, locations);
LiftMaintenanceCases.Register(cases, catalog, rules, locations);
LiftPriorityCases.Register(cases, catalog, rules, locations);
HighLiftCases.Register(cases, catalog, rules, locations);
CivicCenterCases.Register(cases, catalog, rules, locations);
TransportActivityCases.Register(cases, catalog, rules, locations);
SimulationActivityEdgeCases.Register(cases, catalog, rules, locations);
checkpoints.Register(cases);
new SimulationLaneCases(catalog, rules, locations).Register(cases);
SimulationForkCases.Register(cases, catalog, rules, locations);
var failures = 0;
var selected = cases.Where(c => args.Length == 0 || c.Name.Contains(args[0], StringComparison.OrdinalIgnoreCase)).ToArray();
foreach (var (name, test) in selected)
{
    var timer = System.Diagnostics.Stopwatch.StartNew();
    try { test(); Console.WriteLine($"PASS {name} ({timer.ElapsedMilliseconds}ms)"); }
    catch (Exception error) { failures++; Console.Error.WriteLine($"FAIL {name}: {error.Message}\n{error.StackTrace}"); }
}
Console.WriteLine($"{selected.Length - failures}/{selected.Length} simulation cases passed; {failures} failed.");
return failures == 0 && selected.Length > 0 ? 0 : 1;
