using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

public static partial class Program
{
    private static void RegisterDemolitionBusinessCases(Action<string, Action> test)
    {
        static GameSession RemoveAndReload(GameSession game, long id)
        {
            var before = game.Serialize();
            var quote = game.QuoteDemolition(id);
            Check(quote.Check.Success && quote.NeedsConfirmation, $"Expected a confirmable removal. {quote.Check.Message} {quote.Detail}");
            Check(!game.DemolishRoom(id).Success && before == game.Serialize(), "An obligation was resolved without consent.");
            var tick = game.Tick;
            var people = game.People.Select(p => p.Id).ToArray();
            var cash = game.World.CashMinor;
            var history = game.World.Ledger.ToArray();
            Succeed(game.DemolishRoom(id, quote));
            Check(people.SequenceEqual(game.People.Select(p => p.Id)) && game.Tick == tick, "Removing a room lost people or advanced the clock.");
            Check(game.OperationFor(id) == null && game.ReservedCapacity(id) == 0 &&
                game.People.All(p => p.RoomId != id && p.ServiceTargetId != id), "Active references survived demolition.");
            Check(game.World.CashMinor == cash + quote.NetMinor && game.World.Ledger.Take(history.Length).SequenceEqual(history),
                "The cash change differed from the quote or an old transaction was changed.");
            var after = game.Serialize();
            Check(!game.DemolishRoom(id, quote).Success && after == game.Serialize(), "Repeated demolition mutated the tower.");
            var loaded = Restore(game);
            Check(loaded.Serialize() == after, "Removal did not round-trip while people were still leaving.");
            return loaded;
        }

        test("Demolition: reserved and prepaid hotel stays end once and retain the correct receipts", () =>
        {
            var (game, room) = TenantTower("hotel-room");
            Until(game, () => game.HotelBookingFor(room)?.Status == HotelBookingStatus.Reserved, 16 * 3600, "No hotel reservation.");
            var reservation = game.HotelBookingFor(room)!;
            var stale = game.QuoteDemolition(room);
            var unpaid = RemoveAndReload(Restore(game), room);
            Check(unpaid.HotelBookingFor(room) == null && unpaid.People.Single(p => p.Id == reservation.PersonId).IsDisplaced,
                "Cancelling a booking left an active guest assignment.");
            unpaid.Advance(1800);
            Check(unpaid.World.Ledger.All(e => e.Category != "Sales.Hotel"), "An unarrived guest was charged.");

            Until(game, () => game.HotelBookingFor(room)?.Status == HotelBookingStatus.CheckedIn, 1200, "Guest did not check in.");
            var charge = game.HotelBookingFor(room)!.ChargedMinor;
            var before = game.Serialize();
            Check(!game.DemolishRoom(room, stale).Success && game.Serialize() == before, "A reserved-room quote removed a paid stay.");
            var lobby = game.World.Rooms.Single(r => r.DefinitionId == "lobby").Id;
            var lobbyBefore = game.OperationFor(lobby);
            var paid = RemoveAndReload(game, room);
            Check(paid.OperationFor(lobby) == lobbyBefore && paid.HotelBookingFor(room) == null, "Checkout dirtied the exit or kept the stay.");
            paid.Advance(1800);
            Check(paid.World.Ledger.Single(e => e.Category == "Sales.Hotel").AmountMinor == charge,
                "Early checkout lost or duplicated the prepaid stay.");
        });

        foreach (var definition in new[] { "shop", "cafe" })
            test($"Demolition: {definition} cancels unfinished purchases without reversing completed sales", () =>
            {
                var game = NewGame(2);
                Build(game, "lobby", 0, 0);
                var room = Build(game, definition, 6, 0);
                var category = definition == "shop" ? "Sales.Shop" : "Sales.Food";
                IReadOnlyList<FoodOrder> Orders() => definition == "shop" ? game.RetailOrders : game.FoodOrders;
                Until(game, () => Orders().Any(o => o.Status == FoodOrderStatus.Completed)
                    && Orders().Any(o => o.Status == FoodOrderStatus.Serving), 10 * 3600, "No second order in service.");
                var receipts = game.World.Ledger.Where(e => e.Category == category).ToArray();
                var loaded = RemoveAndReload(game, room);
                Check(loaded.FoodOrders.Concat(loaded.RetailOrders).All(o => o.RoomId != room)
                    && loaded.ProductForRoom(room) == null, "Live service references survived.");
                loaded.Advance(3600);
                Check(receipts.Length > 0 && receipts.SequenceEqual(loaded.World.Ledger.Where(e => e.Category == category)),
                    "A cancelled purchase posted revenue or a completed sale was refunded.");
            });

        test("Demolition: removing a service target releases the worker and cancels pending materials", () =>
        {
            var (game, office, depot) = ServiceFixture();
            Succeed(game.RepairRoom(office));
            Until(game, () => game.ServiceTaskForRoom(office)?.Status == ServiceTaskStatus.InProgress, 1200, "Worker never arrived.");
            var work = game.ServiceTaskForRoom(office)!;
            var loaded = RemoveAndReload(game, office);
            Check(loaded.ServiceTasks.Single(t => t.Id == work.Id) is { Status: ServiceTaskStatus.Cancelled, WorkDueTick: null }
                && loaded.People.Single(p => p.Id == work.WorkerPersonId).RoomId == depot, "Cancelled job kept a deadline or lost the depot.");
            Until(loaded, () => loaded.People.All(p => p.Id != work.WorkerPersonId), 1800, "Worker never returned.");
            Check(!loaded.World.Ledger.Any(e => e.EntityId == office && e.Category.StartsWith("Maintenance.")),
                "Cancelled on-site work posted materials.");
        });

        test("Demolition: removing a staffed depot requeues the surviving room's job for a replacement depot", () =>
        {
            var (game, office, depot) = ServiceFixture();
            Succeed(game.RepairRoom(office));
            Until(game, () => game.ServiceTaskForRoom(office)?.Status == ServiceTaskStatus.InProgress, 1200, "Worker never arrived.");
            var work = game.ServiceTaskForRoom(office)!;
            var loaded = RemoveAndReload(game, depot);
            Check(loaded.ServiceTaskForRoom(office) is { Status: ServiceTaskStatus.Blocked, WorkerPersonId: null,
                    DepotRoomId: null, WorkDueTick: null } job && job.Id == work.Id
                && loaded.People.Single(p => p.Id == work.WorkerPersonId).IsDisplaced, "The old depot retained a live claim.");
            var replacement = Build(loaded, "service-room", 8, 0);
            Succeed(loaded.RepairRoom(office));
            Check(loaded.ServiceTaskForRoom(office) is { } reassigned && reassigned.Id == work.Id
                && reassigned.DepotRoomId == replacement && reassigned.WorkerPersonId != work.WorkerPersonId,
                "A new depot could not claim the existing job.");
            Until(loaded, () => loaded.ServiceTasks.Any(t => t.Id == work.Id && t.Status == ServiceTaskStatus.Completed)
                && loaded.People.All(p => p.Id != work.WorkerPersonId), 3600, "Replacement work or safe departure failed.");
            Check(loaded.World.Ledger.Count(e => e.EntityId == office && e.Category == "Maintenance.Repair") == 1,
                "Reassigned repair billed the wrong number of times.");
        });

        test("Demolition: cancelling an upcoming event keeps its paid preparation and prevents admission", () =>
        {
            var game = NewGame(4);
            Build(game, "lobby", 0, 0);
            var hall = Build(game, "event-hall", 6, 0);
            Succeed(game.ScheduleEvent(hall));
            var loaded = RemoveAndReload(game, hall);
            loaded.Advance(3900);
            Check(loaded.World.Ledger.Single(e => e.Category == "Event.Preparation").AmountMinor == -Rules.EventPreparationCostMinor
                && loaded.World.Ledger.All(e => e.Category != "Sales.Event") && loaded.People.All(p => p.Role != "Attendee"),
                "A removed event was refunded, scheduled again or admitted a guest.");
        });

        foreach (var definition in new[] { "cinema", "event-hall" })
            test($"Demolition: active {definition} ends with only already paid admissions", () =>
            {
                var game = NewGame(4);
                Build(game, "lobby", 0, 0);
                var room = Build(game, definition, 6, 0);
                if (definition == "event-hall") Succeed(game.ScheduleEvent(room));
                var category = definition == "cinema" ? "Sales.Cinema" : "Sales.Event";
                Until(game, () => game.Occupancy(room) > 0, 8 * 3600, "Audience never arrived.");
                var count = game.World.Ledger.Count(e => e.Category == category);
                var loaded = RemoveAndReload(game, room);
                loaded.Advance(1800);
                Check(count > 0 && loaded.World.Ledger.Count(e => e.Category == category) == count
                    && loaded.People.All(p => p.Role is not ("Audience" or "Attendee")), "Admission tally changed or audience never left.");
            });

        test("Demolition: parking settles only visiting drivers and preserves separate salvage", () =>
        {
            var game = NewGame();
            Succeed(game.World.BuildFloor(-1));
            Build(game, "lobby", 0, 0);
            var room = Build(game, "parking", 6, -1);
            Succeed(game.Transport.InstallBank(new BankDefinition(1, 27, -1, 0, [-1, 0], 12), Rules.ElevatorCostMinor));
            Until(game, () => game.Occupancy(room) > 0, 4 * 3600, "No parked vehicle.");
            var drivers = game.Occupancy(room);
            var price = game.OperationFor(room)!.PriceMinor;
            var history = game.World.Ledger.Count;
            var loaded = RemoveAndReload(game, room);
            loaded.Advance(1800);
            var rows = loaded.World.Ledger.Skip(history).Where(e => e.EntityId == room).ToArray();
            Check(rows.Count(e => e.Category == "Demolition.Room") == 1
                && rows.Where(e => e.Category == "Parking.Departure").Sum(e => e.AmountMinor) == drivers * price,
                "Parking departure fees and room salvage failed to reconcile.");
        });
    }
}
