using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

// A ticket belongs to a specific guest on a specific stay. Its identity survives a
// room move. No separate wallet, transport network, linen ledger or booking clock.
public sealed record HotelBenefitOrder(long Id, long BookingId, long PersonId, long FacilityId, string Design,
    long Day, long RequestedAt, string Status, long PriceMinor, long StartedAt = 0, long DueAt = 0,
    long FinishedAt = 0, long? TaskId = null, long? SuggestedRoomId = null, string Reason = "")
{
    internal bool Open => Status is not ("Completed" or "Cancelled");
}

public sealed record HotelCleaningRemainder(long TaskId, int Seconds);
public sealed record HotelServicesSnapshot(long NextOrder, HotelBenefitOrder[] Orders, HotelCleaningRemainder[] Interrupted);

public sealed partial class GameSession
{
    private readonly SortedDictionary<long, HotelBenefitOrder> _hotelOrders = new();
    private readonly Dictionary<long, int> _hotelWorkLeft = new();
    private readonly Dictionary<long,long> _hotelOrderByGuest = new();
    private long _nextHotelOrder = 1;
    private HotelBenefitOrder? HotelOrderFor(long guest) => _hotelOrderByGuest.TryGetValue(guest,out long id) ? _hotelOrders[id] : null;
    public IReadOnlyList<HotelBenefitOrder> HotelBenefitOrders => _hotelOrders.Values.ToArray();
    public const long HotelTrayPriceMinor = 2_000;

    public int HotelServiceOccupancy(long id) => _facilities.ContainsKey(id)
        ? _people.Values.Count(p => p.RoomId == id && p.Role == "Staff")
        : _hotelOrders.Values.Count(o => o.FacilityId == id && o.Status == "Seated");

    public string HotelServiceLine(long id)
    {
        if (Room(id) is not { } site) return "Removed";
        if (ServiceFor(id) is { } report && site.DefinitionId is "hotel-housekeeping" or "hotel-laundry")
            return $"{report.AvailableStaff} free · {report.Active} assigned · {report.EnRoute} traveling · {report.Waiting} queued" +
                (site.DefinitionId == "hotel-laundry" ? $" · {report.Stock}/40 clean sets" : "");
        var orders = _hotelOrders.Values.Where(o => o.FacilityId == id && o.Day == Day).ToArray();
        int completed = orders.Count(o => o.Status == "Completed");
        if (site.DefinitionId == "hotel-pantry")
            return $"{orders.Count(o => o.Status == "Preparing")} preparing · {orders.Count(o => o.Status == "Ready")} ready · " +
                $"{orders.Count(o => o.Status == "Delivering")} delivering · {completed} served today";
        var waiting = orders.Where(o => o.Status == "Waiting").ToArray();
        return $"{HotelServiceOccupancy(id)} active · {waiting.Length} waiting · {completed} served today" +
            (waiting.Length == 0 ? "" : $" · {waiting[0].Reason}");
    }

    private bool HotelBenefitRoute(RoomInstance from, RoomInstance to, string design, bool stepFree)
    {
        if (design == "hotel-pantry")
            return Transport.CanReach(to.Floor, to.X, from.Floor, from.X, TransportActivity.HousekeepingDuty) &&
                Transport.CanReach(from.Floor, from.X, to.Floor, to.X, TransportActivity.HousekeepingDuty);
        if (stepFree) return Transport.CanTravelStepFree(from.Floor, from.X, to.Floor, to.X) &&
            Transport.CanTravelStepFree(to.Floor, to.X, from.Floor, from.X);
        return Transport.CanReach(from.Floor, from.X, to.Floor, to.X) &&
            Transport.CanReach(to.Floor, to.X, from.Floor, from.X);
    }

    private bool HotelFacilityReady(long id) => OperatingWarning(id) == "Operating" &&
        (!_facilities.TryGetValue(id, out var facility) || !facility.Paused);

    public bool HotelBenefitReachable(long roomId, string design) => Room(roomId) is { } origin &&
        World.Rooms.Any(r => r.DefinitionId == design && _operations.TryGetValue(r.Id, out var op) &&
            Rules.For(design) is { } rule && Ready(r,op,rule,hours:false) &&
            HotelBenefitRoute(origin, r, design, HotelCatalog.Find(origin.DefinitionId)?.StepFree == true));

    private static int BenefitDuration(string design) => design switch
    {
        "hotel-breakfast" => 1800, "hotel-pantry" => 300, "hotel-concierge" => 450, _ => 1200
    };

    private bool BreakfastSlot(long id) => _hotelOrders.Values.Count(o => o.FacilityId == id &&
        o.Design == "hotel-breakfast" && o.StartedAt > 0 && o.StartedAt > Tick - 3600 && o.Status != "Cancelled") < 32;

    public CommandResult RequestHotelBenefit(long personId, string design)
    {
        if (design is not ("hotel-breakfast" or "hotel-concierge" or "hotel-lounge" or "hotel-pantry"))
            return new(false, "Select a guest benefit.");
        if (!_people.TryGetValue(personId, out var person) || person.IsDisplaced ||
            BookingForPerson(personId) is not { Status: HotelBookingStatus.CheckedIn } stay ||
            Room(stay.RoomId) is not { } home || person.RoomId != home.Id || person.Activity != PersonActivity.Visiting ||
            OutingFor(personId) != null || _serviceVisits.ContainsKey(personId))
            return new(false, "The guest must be checked in and in their room.");
        if (design == "hotel-lounge" && !stay.Club) return new(false, "Club access is not included.");
        if (design == "hotel-breakfast" && (!stay.Breakfast || Hour is < 6 or >= 11))
            return new(false, "Breakfast requires a covered stay between 06:00 and 11:00.");
        if (design is "hotel-pantry" or "hotel-breakfast" && DiningNeedMet(personId,"Meal"))
            return new(false,"This guest has already received a meal today.");
        if (_nextHotelOrder == long.MaxValue || _hotelOrders.Values.Any(o => o.PersonId == personId &&
                (o.Open || o.BookingId == stay.Id && o.Design == design && o.Day == Day &&
                o.Status == "Completed" && design is "hotel-breakfast" or "hotel-pantry")))
            return new(false, "Already ordered or redeemed.");
        if (stay.CheckoutAt <= Tick + BenefitDuration(design)) return Refuse(TooLate);
        long price = design == "hotel-pantry" ? HotelTrayPriceMinor : 0;
        if (!_wallets.TryGetValue(personId, out var wallet) || wallet.BalanceMinor - CommittedFunds(personId) < price)
            return Refuse("Insufficient guest budget.");

        foreach (var target in World.Rooms.Where(r => r.DefinitionId == design && AutoVisits(r.Id) && HotelFacilityReady(r.Id))
            .OrderBy(r => _hotelOrders.Values.Count(o => o.FacilityId == r.Id && o.Open))
            .ThenBy(r => Math.Abs(r.Floor - home.Floor) * 20 + Math.Abs(r.X - home.X)).ThenBy(r => r.Id))
        {
            if (!HotelBenefitRoute(home, target, design, stay.StepFree)) continue;
            long id = _nextHotelOrder;
            var order = new HotelBenefitOrder(id, stay.Id, personId, target.Id, design, Day, Tick,
                design == "hotel-pantry" ? "Waiting" : "Traveling", price);
            if (design != "hotel-pantry")
            {
                if (Transport.PrepareDiversion(personId, target.Floor, target.X, stepFree: stay.StepFree) is not { } visit) continue;
                visit();
                _outings[person.Id] = new(person.Id, home.Id, target.Id, "HotelService", stay.CheckoutAt, false, null, Tick);
                _people[person.Id] = person with { RoomId = target.Id, Activity = PersonActivity.Arriving, ActionAt = 0 };
            }
            _hotelOrders.Add(id, order);
            _prestigeHotel.Orders.Add(new(id, Math.Min(Tick + 3600, stay.CheckoutAt)));
            _hotelOrderByGuest.Add(personId,id);
            _nextHotelOrder++;
            return new(true, $"Guest request #{id} accepted.", EntityId: id);
        }
        return Refuse("No staffed facility with a round trip for this guest.");

        CommandResult Refuse(string reason)
        {
            _prestigeHotel.Refused++;
            return new(false, reason);
        }
    }

    private void ResolveHotelBenefit(PersonState person, Outing outing, JourneyView journey)
    {
        var order = HotelOrderFor(person.Id);
        var stay = BookingForPerson(person.Id);
        if (order == null || stay is not { Status: HotelBookingStatus.CheckedIn } || stay.Id != order.BookingId ||
            (order.Status != "Seated" || Tick >= order.DueAt || Tick % 60 == 0) &&
            !HotelFacilityReady(order.FacilityId) && !(order.Design == "hotel-breakfast" &&
                order.Status == "Seated" && Tick == order.DueAt && Hour == 11 && Minute == 0))
        {
            if (order != null) CancelHotelBenefit(order, "Service interrupted. No charge.");
            ReturnFromOuting(person, outing);
            return;
        }
        if (journey.State != JourneyState.Arrived) return;
        if (order.Status == "Traveling")
        {
            CompletedTrips++;
            Activity = Activity with { Reached = Activity.Reached + 1 };
            _hotelOrders[order.Id] = order = order with { Status = "Waiting" };
        }
        if (order.Status == "Waiting")
        {
            int duration = BenefitDuration(order.Design);
            if (Tick + duration >= outing.ResumeUntil ||
                order.Design == "hotel-breakfast" && Tick + duration > Midnight(Tick) + 11 * 3600)
            {
                CancelHotelBenefit(order, TooLate);
                ReturnFromOuting(person, outing);
                return;
            }
            int cap = order.Design switch { "hotel-breakfast" => 24, "hotel-lounge" => 16, _ => 1 };
            if (HotelServiceOccupancy(order.FacilityId) >= cap ||
                _hotelOrders.Values.Any(o => o.FacilityId == order.FacilityId && o.Status == "Waiting" && o.Id < order.Id) ||
                order.Design == "hotel-breakfast" && !BreakfastSlot(order.FacilityId))
            {
                string reason = order.Design switch { "hotel-breakfast" => "Breakfast capacity", "hotel-lounge" => "Lounge full", _ => "Desk busy" };
                if (order.Reason != reason) _hotelOrders[order.Id] = order with { Reason = reason };
                return;
            }
            _hotelOrders[order.Id] = order with { Status = "Seated", StartedAt = Tick, DueAt = Tick + duration, Reason = "" };
            _people[person.Id] = person with { Activity = PersonActivity.Visiting, ActionAt = Tick + duration };
            return;
        }
        if (order.DueAt > Tick) return;
        long? suggestion = null;
        if (order.Design == "hotel-concierge")
        {
            var home = Room(stay.RoomId)!;
            suggestion = World.Rooms.Where(r => Rules.For(r.DefinitionId)?.Model == "Food" &&
                    Ready(r, _operations[r.Id], Rules.For(r.DefinitionId)!) && CanAffordVisit(person.Id,r) &&
                    ReservedCapacity(r.Id) < FacilityCapacity(r.Id) && HotelBenefitRoute(home,r,order.Design,stay.StepFree) &&
                    Tick + ProductServiceSeconds(r.Id) + 120 < stay.CheckoutAt)
                .OrderByDescending(r => DemandFor(r.Id).Score).ThenBy(r => r.Id).Select(r => (long?)r.Id).FirstOrDefault();
        }
        if (order.Design == "hotel-breakfast" &&
            !PostBatch([new(order.FacilityId, -(1_000L * CurrentTuning.IngredientsPercent + 99) / 100,
                "Operations.Ingredients", $"Included breakfast #{order.Id} for guest #{person.Id}.")]))
        {
            CancelHotelBenefit(order, "Breakfast materials could not be posted.");
            ReturnFromOuting(person, outing);
            return;
        }
        if (order.Design == "hotel-breakfast") FulfilNeed(person.Id,"Meal","breakfast-cafe-1");
        _hotelOrderByGuest.Remove(order.PersonId);
        _hotelOrders[order.Id] = order with { Status = "Completed", FinishedAt = Tick, SuggestedRoomId = suggestion };
        CountService();
        RecordManagementOutcome(order.FacilityId,true);
        static int AfterService(int rating) => Math.Min(100, rating + 3);
        if (_prestigeHotel.GuestScores.TryGetValue(person.Id, out int rating))
            _prestigeHotel.GuestScores[person.Id] = AfterService(rating);
        ReturnFromOuting(person with { Satisfaction = AfterService(person.Satisfaction) }, outing);
    }

    private HotelBenefitOrder? HotelTrayFor(long id) => HotelOrderFor(id) is { Design: "hotel-pantry" } tray ? tray : null;
    private HotelBenefitOrder? TrayOrder(long taskId) =>
        _hotelOrders.Values.FirstOrDefault(o => o.TaskId == taskId && o.Open);

    private void CancelHotelBenefit(HotelBenefitOrder order, string reason)
    {
        if (order.TaskId is long taskId && _serviceTasks.TryGetValue(taskId, out var task) && !ServiceTaskIsTerminal(task))
        {
            FinishServiceTask(task,ServiceTaskStatus.Cancelled,reason);
            if (task.WorkerPersonId is long id && _people.TryGetValue(id,out var worker) && !worker.IsDisplaced)
                ReturnServiceWorker(worker);
        }
        _hotelOrderByGuest.Remove(order.PersonId);
        _hotelOrders[order.Id] = order with { Status = "Cancelled", FinishedAt = Tick, Reason = reason };
    }

    private void DeliverHotelTray(PersonState worker, ServiceTask task)
    {
        var order = TrayOrder(task.Id);
        if (order == null)
        {
            FinishServiceTask(task, ServiceTaskStatus.Cancelled, "Guest order was cancelled.");
            ReturnServiceWorker(worker);
            return;
        }
        if (BookingForPerson(order.PersonId) is not { Status: HotelBookingStatus.CheckedIn } stay ||
            stay.Id != order.BookingId || stay.RoomId != task.RoomId || stay.CheckoutAt <= Tick ||
            !_operations[stay.RoomId].Open || !HotelFacilityReady(order.FacilityId) ||
            Room(stay.RoomId) is not { } target || !HotelBenefitRoute(target, Room(order.FacilityId)!, order.Design,false))
        {
            CancelHotelBenefit(order, "Guest moved, departed or lost access. No charge.");
            return;
        }
        if (OutingFor(order.PersonId) != null)
        {
            // The runner cannot hand a tray to a guest who is in a lift or visiting another business.
            _people[worker.Id] = worker with { ActionAt = Tick + 60 };
            _serviceTasks[task.Id] = task with { WorkDueTick = Tick + 60, Reason = "Waiting for guest to return." };
            return;
        }
        long cost = (order.PriceMinor * CurrentTuning.IngredientsPercent + 99) / 100;
        if (!PayFromWallet(order.PersonId,
            new(order.FacilityId,order.PriceMinor,"Sales.Food",$"Hotel tray #{order.Id}, guest #{order.PersonId}: delivered."),
            new(order.FacilityId,-cost,"Operations.Ingredients",$"Hotel tray #{order.Id} materials.")))
        {
            CancelHotelBenefit(order, "Tray payment failed. No charge.");
            return;
        }
        FulfilNeed(order.PersonId,"Meal",order.Design);
        _hotelOrderByGuest.Remove(order.PersonId);
        _hotelOrders[order.Id] = order with { Status = "Completed", FinishedAt = Tick };
        FinishWorkOrder(task, worker);
        FinishServiceTask(task, ServiceTaskStatus.Completed,"Tray delivered. Returning to pantry.");
        CountService();
        RecordManagementOutcome(order.FacilityId,true);
        ReturnServiceWorker(worker);
    }

    private void AdvanceTray(HotelBenefitOrder order, HotelBooking stay)
    {
        // One cook per pantry. The runner has a separate dispatch slot and return journey.
        if (!HotelFacilityReady(order.FacilityId) || !Ready(Room(stay.RoomId)!,_operations[stay.RoomId],
                Rules.For(Room(stay.RoomId)!.DefinitionId)!,hours:false))
        {
            CancelHotelBenefit(order,"Kitchen, guest room or staff unavailable. No charge.");
            return;
        }
        if (order.Status == "Waiting")
        {
            if (_hotelOrders.Values.Any(o => o.FacilityId == order.FacilityId && o.Status == "Preparing")) return;
            _hotelOrders[order.Id] = order with { Status = "Preparing", StartedAt = Tick, DueAt = Tick + 300 };
        }
        else if (order.Status == "Preparing" && Tick >= order.DueAt)
            _hotelOrders[order.Id] = order with { Status = "Ready" };
        else if (order.Status == "Ready" && order.TaskId == null)
        {
            if (_serviceTasks.Values.Any(t => t.RoomId == stay.RoomId && t.Kind == ServiceTaskKind.HotelDelivery &&
                    !ServiceTaskIsTerminal(t))) return;
            var task = NewTask(stay.RoomId,ServiceTaskKind.HotelDelivery);
            _hotelOrders[order.Id] = order with { TaskId = task.Id };
            AssignServiceWork(stay.RoomId);
        }
        else if (order.TaskId is long id)
        {
            if (!_serviceTasks.TryGetValue(id, out var task) || ServiceTaskIsTerminal(task))
                CancelHotelBenefit(order,"Runner unavailable. No charge.");
            else if (task.RoomId != stay.RoomId)
            {
                FinishServiceTask(task,ServiceTaskStatus.Cancelled,"Redirected to guest's new room.");
                if (task.WorkerPersonId is long person && _people.TryGetValue(person,out var runner)) ReturnServiceWorker(runner);
                _hotelOrders[order.Id] = order with { TaskId = null, Status = "Ready" };
            }
            else
            {
                string state = ServiceTaskIsClaimed(task) ? "Delivering" : "Ready";
                if (state != order.Status) _hotelOrders[order.Id] = order with { Status = state };
            }
        }
    }

    private void UpdateHotelServices()
    {
        if (_hotelOrderByGuest.Count == 0 && Tick % 60 != 0) return;
        foreach (var id in _hotelOrderByGuest.Values.Order().ToArray())
        {
            var order = _hotelOrders[id];
            if (BookingForPerson(order.PersonId) is not { Status: HotelBookingStatus.CheckedIn } stay ||
                stay.Id != order.BookingId || stay.CheckoutAt <= Tick || Room(order.FacilityId) == null)
            {
                CancelHotelBenefit(order,"Stay or service ended. No charge.");
                continue;
            }
            if (order.Design == "hotel-pantry")
            {
                if (order.Status != "Preparing" || Tick >= order.DueAt || Tick % 60 == 0) AdvanceTray(order,stay);
            }
            else if (OutingFor(order.PersonId) is not { Purpose: "HotelService", Returning: false })
                CancelHotelBenefit(order,"Visit interrupted. No charge.");
        }
        if (Tick % 60 != 0) return;
        // Deterministic opportunities. Build capacity never creates a new guest or a second spending budget.
        if (Hour is not (7 or 8 or 9 or 15 or 16 or 17 or 20)) return;
        if (!World.Rooms.Any(r => r.DefinitionId is "hotel-pantry" or "hotel-lounge" or "hotel-concierge" or "hotel-breakfast"))
            return;
        foreach (var person in _people.Values.Where(p => p.Role == "Guest" && p.Activity == PersonActivity.Visiting).ToArray())
        {
            if (!AutoVisits(person.RoomId) || OutingFor(person.Id) != null || HotelOrderFor(person.Id) != null || _serviceVisits.ContainsKey(person.Id) ||
                BookingForPerson(person.Id) is not { Status: HotelBookingStatus.CheckedIn } stay) continue;
            if (Hour == 17 && Minute == person.Id % 30 &&
                _hotelOrders.Values.FirstOrDefault(o => o.BookingId == stay.Id && o.Day == Day && o.PersonId == person.Id &&
                    o.Design == "hotel-concierge" && o.Status == "Completed" && o.SuggestedRoomId != null) is { } request &&
                Room(request.SuggestedRoomId!.Value) is { } dinner)
            {
                TryHotelMeal(person,dinner);
                continue;
            }
            if (Minute != person.Id % 45) continue;
            string? benefit = Hour switch
            {
                7 or 8 or 9 when stay.Breakfast => "hotel-breakfast",
                15 when stay.Club => "hotel-lounge",
                16 => "hotel-concierge",
                20 when (Day + person.Id) % 2 == 0 => "hotel-pantry",
                _ => null
            };
            if (benefit != null) RequestHotelBenefit(person.Id,benefit);
        }
    }

    private void HotelLinenFor(HotelBooking booking)
    {
        foreach (long person in booking.Members)
            if (HotelOrderFor(person) is { } pending) CancelHotelBenefit(pending, "Guest checked out before service.");
        if (Room(booking.RoomId) is not { } guestRoom) return;
        var laundries = _facilities.Values.Where(f => f.DefinitionId is "central-laundry" or "hotel-laundry").ToArray();
        if (laundries.Length == 0) return; // Local supplies remain part of the ordinary cleaning cost.
        var unit = HotelCatalog.Find(guestRoom.DefinitionId);
        int sets = unit == null ? 1 : Math.Min(unit.BedCount, booking.PartySize);
        // Consume available replacement stock once at turnover. A used set generates one
        // physical laundry run through the same inventory and queues as Central Laundry.
        int replacements = sets;
        foreach (var depot in laundries.Where(f => f.DefinitionId == "hotel-laundry" && f.Stock > 0 && DepotOnShift(f.RoomId) &&
            Room(f.RoomId) is { } source && HotelBenefitRoute(guestRoom, source, "hotel-pantry", false)))
        {
            int used = Math.Min(replacements, depot.Stock);
            _facilities[depot.RoomId] = depot with { Stock = depot.Stock - used };
            replacements -= used;
            if (replacements == 0) break;
        }
        for (int i = 0; i < sets; i++)
            BufferOrder(guestRoom.Id,ServiceTaskKind.Linen);
    }
}
