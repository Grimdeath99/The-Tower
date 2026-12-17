using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

// One quote/queue ticket per person. Only a started visit owns a numbered place.
// Daycare keeps the dependent's place while the guardian returns to the original assignment.
public sealed record ServiceVisit(long Id, long PersonId, long RoomId, string Kind, long RequestedAt,
    long ReturnBy, long PriceMinor, long? ArrivedAt = null, long? StartedAt = null, int? Slot = null,
    long? EndsAt = null, long? PickupAt = null, bool Collecting = false, bool Cancelled = false, int? Locker = null);

public sealed record ServiceFacility(long RoomId, string DefinitionId, int OpenHour, int CloseHour, long ReadyAt,
    bool Paused = false, int Completed = 0, int Refused = 0, int NoRoute = 0, int Full = 0,
    long WaitSeconds = 0, long TravelSeconds = 0, int Stock = 0, string LastIssue = "");

public sealed record ServiceReport(string State, string Status, string Reason, int Capacity, int Active, int Waiting,
    int EnRoute, int Staff, int AvailableStaff, int Available, int OpenHour, int CloseHour, bool Paused,
    long? OldestTick, long? NextCompletionTick, int Completed, int Refused, int NoRoute, int Full,
    int AverageWaitSeconds, int AverageTravelSeconds, long RevenueMinor, long CostsMinor, int[] OccupiedSlots,
    long[] OccupantIds, int Stock, string Supply)
{
    public long ProfitMinor => RevenueMinor - CostsMinor;
}

public sealed partial class GameSession
{
    private readonly SortedDictionary<long, ServiceFacility> _facilities = new();
    private readonly SortedDictionary<long, ServiceVisit> _serviceVisits = new();
    private long _nextVisit = 1;
    public IReadOnlyList<ServiceVisit> ServiceVisits => _serviceVisits.Values.ToArray();
    public int? ServiceSlotFor(long personId) => _serviceVisits.GetValueOrDefault(personId)?.Slot;
    public int[] DaycareSlots(long roomId) => _serviceVisits.Values.Where(v => v.RoomId == roomId &&
        v.Kind == "daycare" && v.Slot.HasValue).Select(v => v.Slot!.Value).ToArray();

    private void AddService(RoomInstance room, ServiceDefinition d)
    {
        if (!d.IsOperations) _publicSites++;
        _facilities.Add(room.Id, new(room.Id, d.Id, d.OpenHour, d.CloseHour, d.IsLegacy ? Tick : Tick + 18));
    }

    public bool FittingService(long id) => _facilities.TryGetValue(id, out var f) && Tick < f.ReadyAt;
    private static bool AlwaysOpen(ServiceFacility f) => f.OpenHour == 0 && f.CloseHour == 24;
    private bool OnShift(ServiceFacility f) => Hour >= f.OpenHour && Hour < f.CloseHour && Tick >= f.ReadyAt;
    private long LastFinish(ServiceFacility f) => AlwaysOpen(f) ? long.MaxValue : Midnight(Tick) + f.CloseHour * 3600;

    private static int ServiceCapacity(ServiceDefinition d, int staff) =>
        d.IsOperations ? Math.Clamp(staff - (d.Id is "tower-service-center" or "hotel-pantry" ? 1 : 0), 0, d.Capacity) :
        d.Staff == 0 ? d.Capacity : Math.Min(d.Capacity, d.Capacity * staff / d.Staff);

    public CommandResult SetServiceHours(long roomId, int openHour, int closeHour)
    {
        if (!_facilities.TryGetValue(roomId, out var f)) return new(false, "Select a service room.");
        if (openHour < 0 || closeHour > 24 || openHour >= closeHour ||
            (closeHour - openHour) * 60 < ServiceCatalog.Find(f.DefinitionId)!.VisitMinutes)
            return new(false, "Choose a single shift long enough for one request between 00 and 24.");
        _facilities[roomId] = f with { OpenHour = openHour, CloseHour = closeHour };
        _presentations?.Invalidate();
        if (!OnShift(_facilities[roomId])) InterruptFacility(roomId);
        return new(true, $"Shift updated to {openHour:00}:00–{closeHour:00}:00.");
    }

    public CommandResult PauseService(long roomId, bool paused)
    {
        if (!_facilities.TryGetValue(roomId, out var f)) return new(false, "Select a service room.");
        _facilities[roomId] = f with { Paused = paused };
        return new(true, paused ? "New requests paused. Existing work can finish." : "Accepting new requests.");
    }

    private void InterruptFacility(long id)
    {
        foreach (var t in _serviceVisits.Values.Where(v => v.RoomId == id).ToArray())
            EndServiceVisit(t, "Service interrupted. No fee taken.");
        CancelDepotServiceTasks(id);
        foreach (var order in _hotelOrders.Values.Where(o => o.Open && o.FacilityId == id && o.Design == "hotel-pantry").ToArray())
            CancelHotelBenefit(order,"Kitchen closed. No charge.");
    }

    private void ServiceRefusal(long roomId, string reason)
    {
        var f = _facilities[roomId];
        _facilities[roomId] = f with { Refused = f.Refused + 1, LastIssue = reason,
            Full = f.Full + (reason == QueueFull ? 1 : 0), NoRoute = f.NoRoute + (reason == RouteLost ? 1 : 0) };
        NoteBlock(roomId, reason);
    }

    private void ServiceResult(long id, long wait, long travel, bool received = false)
    {
        var f = _facilities[id];
        _facilities[id] = f with { Completed = f.Completed + 1, WaitSeconds = f.WaitSeconds + wait,
            TravelSeconds = f.TravelSeconds + travel, Stock = f.Stock + (received ? 1 : 0), LastIssue = "" };
    }

    private void StartServiceDay()
    {
        _careToday.Clear();
        _collectedToday.Clear();
        foreach (var f in _facilities.Values.ToArray())
            _facilities[f.RoomId] = f with { Completed = 0, Refused = 0, NoRoute = 0, Full = 0,
                TravelSeconds = 0, WaitSeconds = 0, LastIssue = "" };
    }

    public ServiceReport? ServiceFor(long roomId)
    {
        if (!_facilities.TryGetValue(roomId, out var f)) return null;
        var d = ServiceCatalog.Find(f.DefinitionId)!;
        var op = _operations[roomId];
        var issue = OperatingWarning(roomId);
        var open = issue == "Operating";
        int staff = open ? op.Staff : 0;
        int capacity = ServiceCapacity(d, staff);
        var visits = _serviceVisits.Values.Where(v => v.RoomId == roomId).OrderBy(v => v.Slot).ToArray();
        var seats = visits.Where(v => v.Slot.HasValue).ToArray();
        var jobs = _serviceTasks.Values.Where(j => j.DepotRoomId == roomId && !ServiceTaskIsTerminal(j)).ToArray();
        int active = d.IsOperations ? jobs.Count(ServiceTaskIsClaimed) : seats.Length;
        int waiting = d.IsOperations ? jobs.Length - active : visits.Count(v => v.ArrivedAt != null && !v.Slot.HasValue);
        int traveling = d.IsOperations ? jobs.Count(j => j.Status is ServiceTaskStatus.Assigned or ServiceTaskStatus.Traveling)
            : visits.Count(v => v.ArrivedAt == null);
        int away = d.IsOperations ? _people.Values.Count(p => p.RoomId == roomId && p.Role == "Staff") : 0;
        int busy = d.IsOperations ? away + (d.Id == "tower-service-center" ? 1 : 0) : (active * d.Staff + d.Capacity - 1) / d.Capacity;
        int available = f.Paused ? 0 : Math.Max(0, capacity - (d.IsOperations ? away : visits.Length));
        var state = FittingService(roomId) ? "construction" : !open ? "closed" : active == 0 ? "quiet" :
            active >= capacity || waiting > 0 ? "busy" : "some";
        string status = !open ? issue : f.Paused ? "Intake paused" : active > 0 ? "In service" :
            waiting > 0 ? "Queue" : traveling > 0 ? "Arriving" : "Open";
        string reason = !open ? issue : f.Paused ? "Accept requests to resume intake" :
            capacity < d.Capacity ? "Partial shift. Assign staff to open more places." :
            f.LastIssue.Length > 0 ? f.LastIssue : active + waiting + traveling == 0 ?
            d.IsOperations ? "Ready for work orders" : "Ready for visitors" : "Operating";
        long? oldest = d.IsOperations ? jobs.Min(j => (long?)j.CreatedTick) : visits.Min(v => (long?)v.RequestedAt);
        long? due = d.IsOperations ? jobs.Min(j => j.WorkDueTick) : seats.Min(v => v.EndsAt);
        var stock = d.Id == "parcel-lockers" ? visits.Count(v => v.Locker.HasValue) : f.Stock;
        string supply = d.Id switch { "central-laundry" => "Clean loads returned", "recycling-center" => "Loads recycled",
            "hotel-laundry" => "Clean sets available", "parcel-lockers" => "Lockers in use", "post-office" => "Mail accepted", "daycare" => "Pickups",
            "laundromat" => "Washes", _ => "Items" };
        return new(state, status, reason, d.Capacity, active, waiting, traveling, staff, Math.Max(0, staff - busy),
            available, f.OpenHour, f.CloseHour, f.Paused, oldest, due, f.Completed, f.Refused, f.NoRoute, f.Full,
            (int)(f.WaitSeconds / Math.Max(1, f.Completed)), (int)(f.TravelSeconds / Math.Max(1, f.Completed)),
            op.GrossRevenueMinor, op.CostsMinor, seats.Select(v => v.Slot!.Value).ToArray(),
            seats.Select(v => v.PersonId).ToArray(), stock, supply);
    }
}
