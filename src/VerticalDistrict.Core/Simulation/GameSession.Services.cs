using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    private readonly SortedDictionary<long, ServiceTask> _serviceTasks = new();
    private long _nextServiceTaskId = 1;

    public IReadOnlyList<ServiceTask> ServiceTasks => _serviceTasks.Values.ToArray();
    public IReadOnlyList<ServiceStaffSummary> StaffSummaries => SummarizeStaff(AllocateLiftCrew());
    private IReadOnlyList<ServiceStaffSummary> SummarizeStaff(LiftDispatch lifts) => World.Rooms
        .Where(room => ServiceCatalog.Find(room.DefinitionId) is { IsOperations: true }).OrderBy(room => room.Id)
        .Select(room =>
        {
            var op = _operations[room.Id];
            var workers = _people.Values.Where(person => person.Role == "Staff" && person.RoomId == room.Id).ToArray();
            var accessible = IsAccessible(room.Id, TransportActivity.StaffCommute);
            int elevatorCrew = lifts.ByDepot.GetValueOrDefault(room.Id);
            return new ServiceStaffSummary(room.Id, op.Staff,
                DepotOnShift(room.Id) ? Math.Max(0, FreeWorkers(room.Id) - elevatorCrew) : 0, workers.Length + elevatorCrew,
                workers.Count(person => person.Activity == PersonActivity.Arriving),
                workers.Count(person => person.Activity == PersonActivity.Working) + elevatorCrew,
                workers.Count(person => person.Activity is PersonActivity.Returning or PersonActivity.Stranded or PersonActivity.Leaving),
                checked(op.Staff * Rules.For(room.DefinitionId)!.StaffSalaryMinor), op.Open, accessible) { ElevatorCrew = elevatorCrew };
        }).ToArray();

    public ServiceTask? ServiceTaskForRoom(long roomId) => RoomCareFor(roomId) ?? _serviceTasks.Values
        .FirstOrDefault(task => task.RoomId == roomId && !ServiceTaskIsTerminal(task));
    public bool IsRoomBeingServiced(long roomId) => _serviceTasks.Values.Any(task => task.RoomId == roomId
        && task.Status == ServiceTaskStatus.InProgress);

    private static bool ServiceTaskIsTerminal(ServiceTask task)
        => task.Status is ServiceTaskStatus.Completed or ServiceTaskStatus.Cancelled;
    private static bool ServiceTaskIsClaimed(ServiceTask task)
        => task.Status is ServiceTaskStatus.Assigned or ServiceTaskStatus.Traveling or ServiceTaskStatus.InProgress;
    private bool NeedsCleaning(RoomOperation operation)
        => operation.Dirty || operation.Cleanliness < Rules.Management.ServiceCleanThreshold;
    private bool NeedsMaintenance(RoomOperation operation)
        => operation.Condition < Rules.Management.ServiceRepairThreshold || UtilityRepairRequested(operation.RoomId);
    private ServiceTaskKind NeededServiceKind(RoomOperation operation)
        => NeedsCleaning(operation) ? NeedsMaintenance(operation) ? ServiceTaskKind.CleaningAndMaintenance : ServiceTaskKind.Cleaning
            : ServiceTaskKind.Maintenance;

    // Maintenance is an explicit project extension using the housekeeping permission profile.
    internal static TransportActivity ServiceActivity(ServiceTaskKind kind) => kind switch
    {
        ServiceTaskKind.Assistance => TransportActivity.SecurityDuty,
        ServiceTaskKind.Recycling => TransportActivity.WasteDuty,
        ServiceTaskKind.Maintenance => TransportActivity.MaintenanceDuty,
        _ => TransportActivity.HousekeepingDuty
    };

    /// <summary>Discovery/dispatch cadence is logical time. A failed route leaves a visible unclaimed job.</summary>
    private void AssignServiceWork(long? requestedRoom = null, LiftDispatch? liftCrew = null)
    {
        _presentations?.Invalidate();
        // Direct repair commands and hotel checkouts can dispatch between minute ticks.
        liftCrew ??= AllocateLiftCrew();
        foreach (var room in World.Rooms.OrderBy(room => room.Id))
        {
            if (requestedRoom.HasValue && requestedRoom.Value != room.Id) continue;
            if (!_operations.TryGetValue(room.Id, out var op) || !NeedsCleaning(op) && !NeedsMaintenance(op)) continue;
            if (RoomCareFor(room.Id) == null) NewTask(room.Id, NeededServiceKind(op));
        }

        foreach (var task in _serviceTasks.Values.Where(task => !ServiceTaskIsTerminal(task) && !ServiceTaskIsClaimed(task)
                     && (!requestedRoom.HasValue || requestedRoom.Value == task.RoomId))
                 .OrderBy(JobPriority).ThenBy(task => task.CreatedTick).ThenBy(task => task.Id).ToArray())
        {
            var target = Room(task.RoomId);
            if (target == null || !_operations.TryGetValue(task.RoomId, out var operation))
            { FinishServiceTask(task, ServiceTaskStatus.Cancelled, "The serviced room was removed."); continue; }
            if (IsUpkeep(task.Kind) && !NeedsCleaning(operation) && !NeedsMaintenance(operation))
            { FinishServiceTask(task, ServiceTaskStatus.Cancelled, "The room no longer needs this work."); continue; }
            if (task.Kind is not (ServiceTaskKind.Assistance or ServiceTaskKind.HotelDelivery) && Rules.For(target.DefinitionId)?.Model == "Hotel"
                && (Occupancy(target.Id) > 0 || HotelBookingFor(target.Id) is { Status: HotelBookingStatus.Reserved or HotelBookingStatus.CheckedIn }))
            { BlockUnclaimedTask(task, "Waiting for the hotel guest to check out."); continue; }

            var kind = IsUpkeep(task.Kind) ? NeededServiceKind(operation) : task.Kind;
            // A dedicated repair team can restore a worn asset while the separate
            // cleaning need remains. A generalist still handles both in older towers.
            if (kind == ServiceTaskKind.CleaningAndMaintenance && _facilities.Values.Any(f =>
                    f.DefinitionId == "maintenance-shop" && !f.Paused && DepotOnShift(f.RoomId)))
                kind = ServiceTaskKind.Maintenance;
            var activity = ServiceActivity(kind);
            var depot = ChooseDepot(task, target, kind, activity, liftCrew);
            if (depot == null) continue;
            SkipReservedPassengerIds();
            if (_nextPersonId == long.MaxValue)
            {
                BlockUnclaimedTask(task, "No further worker identities are available.");
                continue;
            }
            var workerId = _nextPersonId;
            var route = Transport.RequestJourney(workerId, depot.Floor, depot.X, target.Floor, target.X, activity, 1200);
            if (!route.Success)
            {
                Transport.CancelJourney(workerId); Transport.ForgetJourney(workerId);
                BlockUnclaimedTask(task, "The service route is temporarily unavailable."); continue;
            }
            _nextPersonId = checked(workerId + 1);
            _people.Add(workerId, new PersonState(workerId, depot.Id, "Staff", PersonActivity.Arriving, 0, Tick, 100, target.Id));
            _serviceTasks[task.Id] = task with { Kind = kind, Status = ServiceTaskStatus.Assigned,
                WorkerPersonId = workerId, DepotRoomId = depot.Id, UpdatedTick = Tick, WorkDueTick = null,
                Reason = "Assigned; worker is departing the service depot." };
        }
        TrimServiceHistory();
    }

    private void BlockUnclaimedTask(ServiceTask task, string reason, bool recall = false)
    {
        if (task.Status == ServiceTaskStatus.Blocked && task.Reason == reason) return;
        if (task.Status == ServiceTaskStatus.InProgress && task.WorkDueTick is long due &&
            task.Kind is ServiceTaskKind.Cleaning or ServiceTaskKind.CleaningAndMaintenance &&
            Room(task.RoomId) is { } unit && HotelCatalog.Find(unit.DefinitionId) is { IsService: false })
            _hotelWorkLeft[task.Id] = checked((int)Math.Max(1, due - Tick));
        else if (recall && task.Status == ServiceTaskStatus.InProgress && task.WorkDueTick is long deadline)
            task = task with { PausedWorkSeconds = checked((int)Math.Max(1, deadline - Tick)) };
        _serviceTasks[task.Id] = task with { Status = ServiceTaskStatus.Blocked, WorkerPersonId = null,
            DepotRoomId = null, UpdatedTick = Tick, WorkDueTick = null, FinishedTick = null, Reason = reason };
    }

    /// <summary>Staff own ordinary transport journeys; no task completion can bypass their arrival.</summary>
    private void ResolveServiceWorkers()
    {
        foreach (var worker in _people.Values.Where(person => person.Role == "Staff" && !person.IsDisplaced).ToArray())
        {
            var journey = Transport.JourneyFor(worker.Id);
            var task = _serviceTasks.Values.FirstOrDefault(task => task.WorkerPersonId == worker.Id && ServiceTaskIsClaimed(task));
            if (task == null)
            {
                if (worker.Activity == PersonActivity.Returning && journey?.State == JourneyState.Arrived
                    && Room(worker.RoomId) is { } home && journey.DestinationFloor == home.Floor && journey.DestinationX == home.X)
                {
                    CompletedTrips++;
                    Transport.CancelJourney(worker.Id); Transport.ForgetJourney(worker.Id); _people.Remove(worker.Id);
                }
                else if (worker.Activity != PersonActivity.Stranded || Tick >= worker.ActionAt)
                    ReturnServiceWorker(worker);
                continue;
            }
            var target = Room(task.RoomId); var depot = Room(worker.RoomId);
            if (target == null || depot == null || !_operations.TryGetValue(depot.Id, out var depotOperation) || !depotOperation.Open)
            {
                FinishServiceTask(task, ServiceTaskStatus.Cancelled, "The room or service depot became unavailable.");
                ReturnServiceWorker(worker); continue;
            }
            if (Tick % 60 == 0 && !DepotOnShift(depot.Id) && task.WorkDueTick != Tick)
            {
                BlockUnclaimedTask(task, "Shift ended. Awaiting a compatible worker.");
                ReturnServiceWorker(worker); continue;
            }
            if (journey == null || TripFailed(journey))
            {
                BlockUnclaimedTask(task, "Worker could not reach the task; awaiting an available service route.");
                RecordManagementOutcome(task.RoomId, false);
                ReturnServiceWorker(worker); continue;
            }
            if (worker.Activity == PersonActivity.Working)
            {
                if (Tick % 60 == 0 && HotelCatalog.Find(target.DefinitionId) is { IsService: false } &&
                    !Transport.CanReach(target.Floor, target.X, depot.Floor, depot.X, ServiceActivity(task.Kind)))
                {
                    BlockUnclaimedTask(task, "Staff route interrupted. Work saved until access returns.");
                    ReturnServiceWorker(worker); continue;
                }
                if (Tick >= worker.ActionAt) CompleteService(worker, task);
                continue;
            }
            if (journey.State != JourneyState.Arrived)
            {
                if (task.Status == ServiceTaskStatus.Assigned)
                    _serviceTasks[task.Id] = task with { Status = ServiceTaskStatus.Traveling, UpdatedTick = Tick,
                        Reason = "Worker is traveling by the service transport network." };
                continue;
            }
            CompletedTrips++;
            Activity = Activity with { Reached = Activity.Reached + 1 };
            if (task.Kind is not (ServiceTaskKind.Assistance or ServiceTaskKind.HotelDelivery) && Rules.For(target.DefinitionId)?.Model == "Hotel"
                && (Occupancy(target.Id) > 0 || HotelBookingFor(target.Id) is { Status: HotelBookingStatus.Reserved or HotelBookingStatus.CheckedIn }))
            {
                BlockUnclaimedTask(task, "The hotel room is occupied; work must wait for checkout.");
                ReturnServiceWorker(worker); continue;
            }
            int duration = WorkDuration(depot, target, task.Kind, task.Id);
            var workDue = checked(Tick + duration);
            if (workDue > LastFinish(_facilities[depot.Id]))
            {
                BlockUnclaimedTask(task, "Not enough shift remaining for this job.");
                ReturnServiceWorker(worker); continue;
            }
            // Withdraw a kit only after the crew arrives and is cleared to work.
            // Retries keep the original ticket. Partial hotel work has already
            // been shortened, so never discount those same seconds twice.
            if (task.Kind is ServiceTaskKind.Maintenance or ServiceTaskKind.CleaningAndMaintenance
                && task.PausedWorkSeconds == 0 && !_hotelWorkLeft.ContainsKey(task.Id) && (task.KitUsed || TryUseUtilityKit(task)))
            {
                task = task with { KitUsed = true };
                workDue -= duration / 4;
            }
            _people[worker.Id] = worker with { Activity = PersonActivity.Working, ActionAt = workDue };
            _serviceTasks[task.Id] = task with { Status = ServiceTaskStatus.InProgress, UpdatedTick = Tick, PausedWorkSeconds = 0,
                WorkDueTick = workDue, Reason = task.KitUsed ? "Repair underway with a spare kit. On-site work takes 25% less time."
                    : "Worker is on site; work duration is in progress." };
        }
    }

    private void CompleteService(PersonState worker, ServiceTask task)
    {
        if (!_operations.TryGetValue(task.RoomId, out var op))
        {
            FinishServiceTask(task, ServiceTaskStatus.Cancelled, "The serviced room was removed.");
            ReturnServiceWorker(worker); return;
        }
        if (task.Kind == ServiceTaskKind.HotelDelivery) { DeliverHotelTray(worker, task); return; }
        var clean = task.Kind is ServiceTaskKind.Cleaning or ServiceTaskKind.CleaningAndMaintenance;
        var repair = task.Kind is ServiceTaskKind.Maintenance or ServiceTaskKind.CleaningAndMaintenance;
        var postings = new List<FinancialPosting>();
        if (clean && Rules.Management.CleaningCostMinor > 0)
            postings.Add(new FinancialPosting(task.RoomId, -Rules.Management.CleaningCostMinor, "Maintenance.Cleaning",
                $"Cleaning task #{task.Id} completed by worker #{worker.Id}."));
        if (repair && Rules.RepairCostMinor > 0)
            postings.Add(new FinancialPosting(task.RoomId, -Rules.RepairCostMinor, "Maintenance.Repair",
                $"Maintenance task #{task.Id} completed by worker #{worker.Id}."));
        long cost;
        try { cost = checked((clean ? Rules.Management.CleaningCostMinor : 0) + (repair ? Rules.RepairCostMinor : 0)); }
        catch (OverflowException)
        {
            BlockUnclaimedTask(task, "Combined material costs exceed the supported monetary range; room remains unserviced.");
            RecordManagementOutcome(task.RoomId, false);
            ReturnServiceWorker(worker); return;
        }
        if (cost > 0 && (World.CashMinor < cost || !PostBatch(postings.ToArray())))
        {
            BlockUnclaimedTask(task, "Insufficient funds for the completed work's materials; room remains unserviced.");
            RecordManagementOutcome(task.RoomId, false);
            ReturnServiceWorker(worker); return;
        }
        SetOp(_operations[task.RoomId] with { Cleanliness = clean ? 100 : op.Cleanliness,
            Dirty = clean ? false : op.Dirty, Condition = repair ? 100 : op.Condition });
        if (repair) CompleteUtilityRepair(task.RoomId);
        FinishWorkOrder(task, worker);
        CountService();
        FinishServiceTask(task, ServiceTaskStatus.Completed, "On-site work completed; worker is returning to the depot.");
        RecordManagementOutcome(task.RoomId, true);
        ReturnServiceWorker(worker);
    }

    private void ReturnServiceWorker(PersonState worker)
    {
        var journey = Transport.JourneyFor(worker.Id); var depot = Room(worker.RoomId);
        if (worker.Activity == PersonActivity.Returning && journey is { State: not JourneyState.Arrived } && !TripFailed(journey)) return;
        if (journey?.State == JourneyState.Riding || Transport.CrossingSkybridge(worker.Id) || journey is { State: JourneyState.Walking }
            && journey.RemainingRoute?.FirstOrDefault()?.Kind == RouteKind.Stair)
        {
            // Cancellation waits for a safe landing. The car retains ownership of its rider.
            _people[worker.Id] = worker with { Activity = PersonActivity.Stranded, ServiceTargetId = null,
                ActionAt = Tick + Rules.Management.ServiceRetrySeconds };
            return;
        }
        var floor = journey?.Floor ?? Room(worker.ServiceTargetId ?? worker.RoomId)?.Floor ?? 0;
        var x = (int)(journey?.X ?? Room(worker.ServiceTargetId ?? worker.RoomId)?.X ?? 0);
        var activity = journey?.Activity ?? TransportActivity.MaintenanceDuty;
        if (depot == null || !Transport.CanReach(floor, x, depot.Floor, depot.X, activity)
            || !Transport.CancelJourney(worker.Id).Success)
        {
            _people[worker.Id] = worker with { Activity = PersonActivity.Stranded, ServiceTargetId = null,
                ActionAt = Tick + Rules.Management.ServiceRetrySeconds };
            return;
        }
        var result = Transport.RequestJourney(worker.Id, floor, x, depot.Floor, depot.X, activity, 1200);
        _people[worker.Id] = worker with { Activity = result.Success ? PersonActivity.Returning : PersonActivity.Stranded,
            ServiceTargetId = null, ActionAt = Tick + Rules.Management.ServiceRetrySeconds };
    }

    private void FinishServiceTask(ServiceTask task, ServiceTaskStatus status, string reason)
    {
        _hotelWorkLeft.Remove(task.Id);
        if (status == ServiceTaskStatus.Completed && task.Kind is ServiceTaskKind.Cleaning or ServiceTaskKind.CleaningAndMaintenance)
            HotelCleaningDelivered(task.RoomId);
        _serviceTasks[task.Id] = task with { Status = status, UpdatedTick = Tick, FinishedTick = Tick, Reason = reason, PausedWorkSeconds = 0 };
        TrimServiceHistory();
    }

    private void CancelRoomServiceTasks(long roomId)
    {
        foreach (var order in _hotelOrders.Values.Where(o => o.Open && o.FacilityId == roomId).ToArray())
            CancelHotelBenefit(order, "Guest service removed. No charge.");
        // The committed displacement plan owns the worker's route. Do not recall that worker a second
        // time here, especially when the car has not yet reached a safe landing.
        foreach (var task in _serviceTasks.Values.Where(task => !ServiceTaskIsTerminal(task)
            && (task.RoomId == roomId || task.DepotRoomId == roomId)).ToArray())
        {
            if (task.RoomId == roomId)
                FinishServiceTask(task with { WorkDueTick = null }, ServiceTaskStatus.Cancelled, "The serviced room was demolished.");
            else
                // Keep the surviving room's need and stable task ID available to another depot.
                BlockUnclaimedTask(task, "Service depot removed. Awaiting a new assignment.");
        }
    }

    private void CancelDepotServiceTasks(long depotId)
    {
        foreach (var task in _serviceTasks.Values.Where(task => task.DepotRoomId == depotId && !ServiceTaskIsTerminal(task)).ToArray())
        {
            if (Room(depotId)?.DefinitionId == "service-room" && HotelCatalog.Find(Room(task.RoomId)?.DefinitionId ?? "") == null && IsUpkeep(task.Kind) && ServiceTaskIsClaimed(task))
                FinishServiceTask(task, ServiceTaskStatus.Cancelled, "The manager closed the service depot; worker is returning safely.");
            else BlockUnclaimedTask(task, "Depot closed. Awaiting reassignment.");
            if (task.WorkerPersonId is { } workerId && _people.TryGetValue(workerId, out var worker)) ReturnServiceWorker(worker);
        }
        TrimServiceHistory();
    }

    private void TrimServiceHistory()
    {
        var terminal = _serviceTasks.Values.Where(ServiceTaskIsTerminal).OrderBy(task => task.FinishedTick).ThenBy(task => task.Id).ToArray();
        foreach (var task in terminal.Take(Math.Max(0, terminal.Length - Rules.Management.ServiceHistoryLimit))) _serviceTasks.Remove(task.Id);
    }

    private void HourlyCondition()
    {
        foreach (var op in _operations.Values.ToArray())
        {
            // Local hotel turnover happens at checkout. Crew cannot enter during a
            // stay, so keep the room serviceable until the guests release it.
            if (op.ReservationPersonId.HasValue && Room(op.RoomId) is { } unit &&
                LocalRoomCatalog.Find(unit.DefinitionId)?.Role == "Hotel") continue;
            var condition = Math.Max(0, op.Condition - Rules.Management.HourlyConditionLoss);
            var cleaningLoss = Occupancy(op.RoomId) > 0 ? Rules.Management.OccupiedHourlyCleanlinessLoss : Rules.Management.HourlyCleanlinessLoss;
            SetOp(op with { Condition = condition, Cleanliness = Math.Max(0, op.Cleanliness - cleaningLoss) });
            if (op.Condition > 35 && condition <= 35)
                Notice($"Room {op.RoomId} needs maintenance before it reaches the closure threshold (30).", "Warning");
        }
    }
}
