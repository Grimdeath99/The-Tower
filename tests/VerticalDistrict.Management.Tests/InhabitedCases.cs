using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

public static partial class Program
{
    private static void InhabitedDistrict()
    {
        var game = InhabitedScenario.Create(Catalog, Rules, Locations);
        long Room(string definition) => game.World.Rooms.Single(r => r.DefinitionId == definition).Id;
        var entrance = game.World.Rooms.Single(r => r.DefinitionId == "lobby");
        long office = Room("office"), home = Room("studio"), condo = Room("condo"), shop = Room("shop");
        var hotels = game.World.Rooms.Where(r => r.DefinitionId == "hotel-room").Select(r => r.Id).ToArray();
        var normal = new FixedStepRunner(Rules);
        void At(int day, int hour, int minute = 0)
        {
            long tick = (day - 1) * 86400 + hour * 3600 + minute * 60 - game.ClockOriginSeconds;
            Action step = game.Step;
            while (game.Tick < tick) normal.Advance(1.0 / 60, step);
            Check(game.Tick == tick, "The normal-speed clock missed a scheduled check.");
        }
        void Resume()
        {
            var before = game.Serialize();
            game = Restore(game);
            Check(game.Serialize() == before, $"State changed on reload at {game.ClockText}.");
        }
        bool Inside(long id, long room) => game.People.Any(p => p.Id == id && p.RoomId == room
            && p.Activity == PersonActivity.Visiting && game.Transport.JourneyFor(id)?.State == JourneyState.Arrived);
        void CheckEntrance(IEnumerable<long> members)
        {
            foreach (var id in members)
                Check(game.Transport.JourneyFor(id) is { Floor: 0 } journey && journey.X == entrance.X,
                    $"Member {id} did not enter at the street lobby.");
        }
        void CheckOrders(int day)
        {
            long start = (day - 1) * 86400 - game.ClockOriginSeconds;
            foreach (var (orders, category) in new[] { (game.FoodOrders, "Sales.Food"), (game.RetailOrders, "Sales.Shop") })
            {
                var accepted = orders.Where(o => o.Status == FoodOrderStatus.Completed && o.FinishedAt >= start)
                    .Select(o => (o.FinishedAt, o.RoomId, o.AgreedPriceMinor)).Order().ToArray();
                var receipts = game.World.Ledger.Where(e => e.Category == category && e.TimestampTicks >= start)
                    .Select(e => (e.TimestampTicks, e.EntityId!.Value, e.AmountMinor)).Order();
                Check(accepted.Length > 0 && accepted.SequenceEqual(receipts),
                    $"Day {day} {category} did not match delivered orders, rooms, prices and completion times.");
            }
        }

        Check(game.Tick == 0 && game.PhysicalPopulation == 0 && game.Tenants.Count == 0 && hotels.Length == 2,
            "The example must start with opportunities, not pre-filled rooms.");
        At(1, 8);
        var company = game.TenantFor(office)!;
        Check(company.MemberIds.Length == 8 && game.ReservedCapacity(office) == 8, "Missing office assignments.");
        CheckEntrance(company.MemberIds);
        Until(game, () => game.Transport.Cars.Any(c => c.BankId == 1 && c.PassengerCount == c.Capacity)
            && game.Transport.Banks.Single(b => b.Definition.Id == 1).WaitingCount > 0, 300, "The morning lift never filled.");
        Check(company.MemberIds.All(id => game.Transport.JourneyFor(id)?.State is JourneyState.Riding or JourneyState.Waiting),
            "A full lift lost part of the office queue.");
        Resume();
        At(1, 9);
        Check(company.MemberIds.All(id => Inside(id, office)), "Not all workers got to their leased office.");
        Until(game, () => game.RetailOrders.Any(o => o.Status == FoodOrderStatus.Serving), 4 * 3600,
            "The first shop never served a visitor.");
        var purchase = game.RetailOrders.First(o => o.Status == FoodOrderStatus.Serving);
        Check(game.Occupancy(shop) > 0 && purchase.QueuedAt > purchase.CreatedAt, "The shop began work without a physical arrival.");
        Resume();
        Until(game, () => game.People.All(p => p.Id != purchase.PersonId), 1800, "The external shopper failed to leave.");
        Check(game.RetailOrders.Single(o => o.Id == purchase.Id).Status == FoodOrderStatus.Completed
            && game.World.Ledger.Single(e => e.Category == "Sales.Shop" && e.TimestampTicks == purchase.CompletesAt
                && e.EntityId == shop).AmountMinor == purchase.AgreedPriceMinor, "The restored order did not settle once.");

        At(1, 12);
        Until(game, () => game.FoodOrders.Any(o => company.MemberIds.Contains(o.PersonId)
            && o.Status == FoodOrderStatus.Serving), 3600, "No office worker reached lunch.");
        var lunch = game.FoodOrders.First(o => company.MemberIds.Contains(o.PersonId) && o.Status == FoodOrderStatus.Serving);
        var beforeLunch = game.WalletBalance(lunch.PersonId);
        Check(beforeLunch >= lunch.AgreedPriceMinor && !Inside(lunch.PersonId, office)
            && game.ContractedOccupancy(office) == company.MemberIds.Length, "Lunch lost the job or exceeded the worker's budget.");
        Resume();
        At(1, 14);
        Check(game.FoodOrders.Single(o => o.Id == lunch.Id).Status == FoodOrderStatus.Completed
            && game.WalletBalance(lunch.PersonId) == beforeLunch - lunch.AgreedPriceMinor && Inside(lunch.PersonId, office),
            "The employee did not pay for lunch once and return to work.");
        At(1, 18);
        var household = game.TenantFor(home)!;
        var offer = game.OwnershipFor(condo)!;
        Check(household.MemberIds.Length == 2 && offer.Status == CondoOwnershipStatus.PendingSale,
            "Household or purchase reservation is missing.");
        CheckEntrance(household.MemberIds.Concat(offer.ResidentIds));
        Resume();
        At(1, 18, 30);
        Check(household.MemberIds.All(id => Inside(id, home)) && offer.ResidentIds.All(id => Inside(id, condo))
            && game.People.All(p => !company.MemberIds.Contains(p.Id)), "Incomplete move-in or shift departure.");
        Check(game.CondoStateFor(condo) == CondoAvailability.Owned, "Ownership did not transfer on arrival.");
        At(1, 19);
        Until(game, () => game.RetailOrders.Any(o => offer.ResidentIds.Contains(o.PersonId)
            && o.Status == FoodOrderStatus.Serving), 3600, "A homeowner did not reach the shop during evening hours.");
        var owner = game.RetailOrders.First(o => offer.ResidentIds.Contains(o.PersonId)
            && o.Status == FoodOrderStatus.Serving).PersonId;
        Resume();
        VerifyOwnerDiversion(game, owner, condo, shop);
        At(1, 23);
        Check(game.PresentationFor(office) is { State: RoomVisualState.Closed, Assignment: "Leased",
            ClosureReason: "Outside opening hours" }, "Overnight office lost its lease or remained open.");
        Check(hotels.All(id => game.PresentationFor(id) is { State: RoomVisualState.SomePeople,
            Hotel: HotelReadiness.Occupied, Inside: 1 }), "Closing check-in hid a guest.");
        CheckOrders(1);
        Check(game.RetailOrders.Any(o => household.MemberIds.Contains(o.PersonId) && o.Status == FoodOrderStatus.Completed)
            && household.MemberIds.All(id => Inside(id, home)), "Residents did not shop and return to the same home.");
        var bookings = game.HotelBookings.Where(b => b.Status == HotelBookingStatus.CheckedIn).ToArray();
        Check(bookings.Length == 2 && hotels.All(room => bookings.Count(b => b.RoomId == room) == 1)
            && bookings.All(b => b.Nights == Rules.For("hotel-room")!.StayDays), "Hotel assignment overlapped or was missing.");
        Resume();
        game.Advance(3599);
        Resume();
        game.Step();
        Check(game.Billing.LastSettledDay == 1 && game.World.Ledger.Count(e => e.Category == "Lease.Home") == 1,
            "The first midnight did not bill one household.");
        At(2, 10);
        Check(company.MemberIds.All(id => Inside(id, office)) && game.TenantFor(office)!.Id == company.Id,
            "Returning workers or their employer changed identity.");
        Check(bookings.Any(b => game.FoodOrders.Any(o => o.PersonId == b.PersonId && o.Status == FoodOrderStatus.Completed))
            && bookings.All(b => Inside(b.PersonId, b.RoomId) && game.HotelBookingFor(b.RoomId)?.Id == b.Id),
            "Guest breakfast changed a booking or the diners failed to return.");
        At(2, 15);
        Check(game.PresentationFor(home) is { State: RoomVisualState.Quiet, Assignment: "Household assigned" }
            && game.PresentationFor(condo) is { State: RoomVisualState.Quiet, Assignment: "Owned" },
            "An absent household became available to a new tenant or buyer.");
        Check(game.People.All(p => !household.MemberIds.Contains(p.Id) && !offer.ResidentIds.Contains(p.Id))
            && game.ContractedOccupancy(home) == 2 && game.OwnershipFor(condo)!.Id == offer.Id,
            "Daytime absence lost a resident assignment.");
        At(2, 18, 30);
        Check(household.MemberIds.All(id => Inside(id, home)) && offer.ResidentIds.All(id => Inside(id, condo))
            && game.TenantFor(home)!.Id == household.Id, "Household members did not return under their existing agreements.");

        At(2, 23);
        CheckOrders(2);
        At(3, 11);
        Check(bookings.All(b => b.CheckoutAt == game.Tick), "The booked stays were not scheduled for 11:00 checkout.");
        Check(hotels.All(id => game.OperationFor(id)!.Dirty && game.HotelBookingFor(id) == null
            && game.HotelStateFor(id) != HotelReadiness.Available), "A room was resold or cleaned instantly at checkout.");
        Resume();
        Until(game, () => hotels.Any(id => game.ServiceTaskForRoom(id)?.Status == ServiceTaskStatus.InProgress), 1800,
            "Housekeeping did not start a room turnover.");
        var task = game.ServiceTasks.First(t => hotels.Contains(t.RoomId) && t.Status == ServiceTaskStatus.InProgress);
        Check(game.PresentationFor(task.RoomId) is { State: RoomVisualState.Cleaning, StaffInside: 1, VisitorsInside: 0 }
            && game.RoomForPerson(task.WorkerPersonId!.Value)?.Room.Id == task.RoomId,
            "Cleaning staff counted in the wrong room.");
        Check(task.WorkerPersonId is { } worker && game.Transport.JourneyFor(worker)?.State == JourneyState.Arrived
            && game.HotelStateFor(task.RoomId) == HotelReadiness.Cleaning, "Cleaning started without the worker in the room.");
        Resume();
        Until(game, () => hotels.All(id => game.HotelStateFor(id) == HotelReadiness.Available), 3600,
            "Inventory did not recover after cleaning.");
        Check(hotels.All(id => game.PresentationFor(id) is { State: RoomVisualState.Vacant, Assignment: "Ready" }),
            "Clean inventory did not become available.");
        Check(hotels.All(id => game.ServiceTasks.Any(t => t.RoomId == id && t.Status == ServiceTaskStatus.Completed
            && t.FinishedTick >= bookings.Single(b => b.RoomId == id).CheckoutAt)), "A dirty room reopened without a completed job.");
        At(4, 0);
        CheckOrders(3);
        Resume();
        var ledger = game.World.Ledger;
        foreach (var (contract, category) in new[] { (company, "Lease.Office"), (household, "Lease.Home") })
        {
            var bills = ledger.Where(e => e.Category == category).ToArray();
            Check(bills.Length == 3 && bills.All(e => e.EntityId == contract.RoomId && e.AmountMinor == contract.AgreedRentMinor)
                && bills.Select(e => e.TimestampTicks / 86400).Distinct().Count() == 3,
                $"{category} must post once per lease period at the agreed price.");
        }
        Check(ledger.Single(e => e.Category == "Sales.Condo").AmountMinor == offer.AgreedPriceMinor &&
            game.OwnershipFor(condo)!.ResidentIds.SequenceEqual(offer.ResidentIds), "Duplicate sale or rerolled ownership.");
        Check(ledger.Count(e => e.Category == "Sales.Hotel") == game.HotelBookings.Count(b => b.ChargedMinor > 0)
            && ledger.Where(e => e.Category == "Sales.Hotel").Sum(e => e.AmountMinor) == game.HotelBookings.Sum(b => b.ChargedMinor),
            "Hotel charges do not match prepaid stays.");
        Check(game.ServiceTasks.Any(t => t.Status == ServiceTaskStatus.Completed && t.Kind != ServiceTaskKind.Cleaning)
            && ledger.Any(e => e.Category == "Maintenance.Repair" && e.AmountMinor < 0)
            && ledger.Any(e => e.Category == "Operations.Wages" && e.AmountMinor < 0), "Maintenance, material or wage expenses missing.");
        long cash = game.World.StartingCashMinor;
        foreach (var entry in ledger)
        {
            cash = checked(cash + entry.AmountMinor);
            Check(cash == entry.BalanceAfterMinor, $"Invalid balance at entry {entry.Sequence}.");
        }
        Check(game.Billing.LastSettledDay == 3 && game.Reports.Count == 3 && game.World.CashMinor == cash
            && cash == game.LifetimeFinances.OpeningCashMinor + game.LifetimeFinances.NetCashFlowMinor,
            "Settlements or the treasury do not reconcile.");
        Check(game.RegisteredPopulation == company.MemberIds.Length + household.MemberIds.Length + offer.ResidentIds.Length
            && game.Activity.Admitted == game.Activity.Departures + game.Population && game.Activity.Served > 0,
            "Registration, current occupants or cumulative movement counters do not reconcile.");

        // Compare the entire resumed simulation with a continuous run at 4x and a different frame cadence.
        var uninterrupted = InhabitedScenario.Create(Catalog, Rules, Locations);
        var runner = new FixedStepRunner(Rules);
        runner.SetSpeed(4);
        Action advance = uninterrupted.Step;
        long frames = game.Tick * 30 / (4 * Rules.GameSecondsPerRealSecond);
        for (long frame = 0; frame < frames; frame++) runner.Advance(1.0 / 30, advance);
        if (uninterrupted.Tick < game.Tick)
            runner.Advance((game.Tick - uninterrupted.Tick) / (4.0 * Rules.GameSecondsPerRealSecond), advance);
        Check(game.Serialize() == uninterrupted.Serialize(), "Render pacing, repeated saves or speed changed the district.");
        Console.WriteLine($"INHABITED day {game.Day} at {game.Hour:00}:{game.Minute:00}, {game.CompletedTrips} trips, " +
            $"{ledger.Count(e => e.Category == "Sales.Shop")} retail purchases, {ledger.Count(e => e.Category == "Sales.Food")} meals, " +
            $"{game.HotelBookings.Count(b => b.ChargedMinor > 0)} stays, {ledger.Count} entries, cash {cash} minor units.");
    }

    // Branch from the same evening and keep the original tower running unchanged.
    private static void VerifyOwnerDiversion(GameSession original, long owner, long condo, long shop)
    {
        var game = Restore(original);
        var wallet = game.WalletBalance(owner);
        var receipts = game.World.Ledger.Count(e => e.Category == "Sales.Shop");
        var quote = game.QuoteDemolition(shop);
        Check(quote.NeedsConfirmation, "Removing an active shop skipped the purchase cancellation warning.");
        Succeed(game.DemolishRoom(shop, quote));
        Check(game.OutingFor(owner) is { Returning: true } trip && trip.DestinationRoomId == condo
            && game.OperationFor(shop) == null && game.ReservedCapacity(shop) == 0
            && game.People.All(p => p.RoomId != shop && p.ServiceTargetId != shop && game.OutingFor(p.Id)?.DestinationRoomId != shop),
            "The shop disappeared without redirecting the homeowner or clearing its reservations.");
        game = Restore(game);
        Until(game, () => game.OutingFor(owner) == null, 1800, "The redirected owner could not return to the condo.");
        Check(game.People.Any(p => p.Id == owner && p.RoomId == condo && p.Activity == PersonActivity.Visiting)
            && game.WalletBalance(owner) == wallet && game.World.Ledger.Count(e => e.Category == "Sales.Shop") == receipts
            && game.World.Ledger.Count(e => e.Category == "Sales.Condo") == 1, "The owner was displaced or double charged.");
    }

    private static void InhabitedIsolation()
    {
        var game = InhabitedScenario.Create(Catalog, Rules, Locations);
        Succeed(game.Transport.SetBankOutOfService(1, true));
        game.Advance(12 * 3600);
        Check(game.Population == 0 && game.Tenants.Count == 0 && game.Ownerships.Count == 0
            && game.RetailOrders.Count == 0 && game.FoodOrders.Count == 0 && game.HotelBookings.Count == 0
            && !game.World.Ledger.Any(e => e.AmountMinor > 0), "A service-only lift admitted a public visit or payment.");
        Check(game.Activity.Candidates > 0 && game.Activity.Admitted == 0 && game.Activity.Blocked > 0
            && !string.IsNullOrEmpty(game.Activity.LastBlock), "The activity view did not explain blocked demand.");
        Succeed(game.Transport.SetBankOutOfService(1, false));
        Until(game, () => game.World.Ledger.Any(e => e.Category == "Sales.Shop"), 7200,
            "Demand failed to resume after restoring the public route.");
    }
}
