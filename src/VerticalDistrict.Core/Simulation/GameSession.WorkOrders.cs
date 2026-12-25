using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed record ServiceStock(long RoomId, int DirtyLinen = 0, int CleanLinen = 0, int SortedLoads = 0,
    int RecycledLoads = 0, int Assistance = 0);

public sealed partial class GameSession
{
    private readonly SortedDictionary<long, ServiceStock> _supplies = new();
    public ServiceStock? StockFor(long id) => _supplies.GetValueOrDefault(id);

    private static bool IsUpkeep(ServiceTaskKind kind) => kind is ServiceTaskKind.Cleaning or
        ServiceTaskKind.Maintenance or ServiceTaskKind.CleaningAndMaintenance;
    private static bool HasCrew(string id, ServiceTaskKind kind) => id switch
    {
        "security-room" => kind == ServiceTaskKind.Assistance,
        "service-room" or "hotel-housekeeping" => IsUpkeep(kind),
        "hotel-pantry" => kind == ServiceTaskKind.HotelDelivery,
        "maintenance-shop" => kind == ServiceTaskKind.Maintenance,
        "tower-service-center" => IsUpkeep(kind) || kind == ServiceTaskKind.Assistance,
        "central-laundry" or "hotel-laundry" => kind == ServiceTaskKind.Linen,
        "recycling-center" => kind == ServiceTaskKind.Recycling,
        _ => false
    };
    private static bool ServiceActivityMatches(string id, TransportActivity activity) => Enum.GetValues<ServiceTaskKind>().Any(k => HasCrew(id, k) && ServiceActivity(k) == activity);
    private static int JobPriority(ServiceTask t) => t.Kind switch
    {
        ServiceTaskKind.Assistance => 0,
        ServiceTaskKind.Maintenance or ServiceTaskKind.CleaningAndMaintenance => 1,
        ServiceTaskKind.Cleaning => 2,
        _ => 3
    };

    private bool DepotOnShift(long id)
    {
        var f = _facilities[id];
        var d = ServiceCatalog.Find(f.DefinitionId)!;
        var op = _operations[id];
        return op.Open && OnShift(f) && ServiceCapacity(d, op.Staff) > 0 &&
            (d.IsLegacy || HasUtilities(id) && (d.Id == "hotel-housekeeping" || op.Condition >= 30 && op.Cleanliness >= 35)) &&
            IsAccessible(id, TransportActivity.StaffCommute);
    }

    private int FreeWorkers(long id) => ServiceCapacity(ServiceCatalog.Find(_facilities[id].DefinitionId)!,
        _operations[id].Staff) - _people.Values.Count(p => p.RoomId == id && p.Role == "Staff");

    private int WorkDuration(RoomInstance depot, RoomInstance target, ServiceTaskKind kind, long taskId)
    {
        int left = _serviceTasks[taskId].PausedWorkSeconds;
        if (left > 0) return left;
        if (kind is ServiceTaskKind.Cleaning or ServiceTaskKind.CleaningAndMaintenance &&
            LocalRoomCatalog.Find(target.DefinitionId) is { Role: "Hotel" } room)
            return 60 * (30 + Math.Max(0, room.Capacity - 2) * 15);
        if (kind is ServiceTaskKind.Cleaning or ServiceTaskKind.CleaningAndMaintenance &&
            HotelCatalog.Find(target.DefinitionId) is { IsService: false } unit)
            return _hotelWorkLeft.GetValueOrDefault(taskId, 60 * unit.CleanMinutes);
        return depot.DefinitionId == "service-room" ? Rules.For(depot.DefinitionId)!.ServiceSeconds
            : 60 * ServiceCatalog.Find(depot.DefinitionId)!.VisitMinutes;
    }
    private ServiceTask NewTask(long roomId, ServiceTaskKind kind)
    {
        var id = _nextServiceTaskId;
        _nextServiceTaskId = checked(id + 1);
        var task = new ServiceTask(id, roomId, kind, ServiceTaskStatus.Pending, null, null, Tick, Tick,
            null, null, "Awaiting an available service worker.");
        _serviceTasks.Add(id, task);
        // Occupied rooms are off-limits. Their turnover clock starts on checkout.
        if (kind is ServiceTaskKind.Cleaning or ServiceTaskKind.CleaningAndMaintenance &&
            Room(roomId) is { } unit && Rules.For(unit.DefinitionId)?.Model == "Hotel" && HotelBookingFor(roomId) == null)
            ExpectHotelCleaning(roomId);
        return task;
    }

    public CommandResult RequestServiceJob(long roomId, ServiceTaskKind kind)
    {
        if (!_operations.ContainsKey(roomId) || !Enum.IsDefined(kind)) return new(false, "Select an existing target.");
        if (kind == ServiceTaskKind.HotelDelivery) return new(false,"Only an accepted guest order can dispatch a tray.");
        if (IsUpkeep(kind)) return RepairRoom(roomId);
        if (_serviceTasks.Values.Any(t => t.RoomId == roomId && t.Kind == kind && !ServiceTaskIsTerminal(t)))
            return new(false, "This request is already in the backlog.");
        BufferOrder(roomId, kind);
        AssignServiceWork();
        var job = _serviceTasks.Values.Single(t => t.RoomId == roomId && t.Kind == kind && !ServiceTaskIsTerminal(t));
        return new(true, $"Order #{job.Id} · {job.Reason}");
    }

    // One outstanding ticket per material and source. Further batches remain in the
    // requesting room's inventory until the previous load returns. Never pay for them.
    private void BufferOrder(long id, ServiceTaskKind kind)
    {
        var stock = StockFor(id) ?? new(id);
        _supplies[id] = kind switch
        {
            ServiceTaskKind.Linen => stock with { DirtyLinen = stock.DirtyLinen + 1 },
            ServiceTaskKind.Recycling => stock with { SortedLoads = stock.SortedLoads + 1 },
            _ => stock
        };
        if (!_serviceTasks.Values.Any(t => t.RoomId == id && t.Kind == kind && !ServiceTaskIsTerminal(t)))
            NewTask(id, kind);
    }

    private void FinishWorkOrder(ServiceTask task, PersonState worker)
    {
        bool batch = task.Kind is ServiceTaskKind.Linen or ServiceTaskKind.Recycling;
        ServiceResult(worker.RoomId, worker.CreatedAt - task.CreatedTick, task.UpdatedTick - worker.CreatedAt, batch);
        if (IsUpkeep(task.Kind) || task.Kind == ServiceTaskKind.HotelDelivery) return;
        bool hotelLaundry = Room(worker.RoomId)?.DefinitionId == "hotel-laundry";
        if (hotelLaundry && _facilities[worker.RoomId].Stock > 40)
            _facilities[worker.RoomId] = _facilities[worker.RoomId] with { Stock = 40 };
        var s = _supplies[task.RoomId];
        _supplies[task.RoomId] = task.Kind switch
        {
            ServiceTaskKind.Linen => s with { DirtyLinen = s.DirtyLinen - 1, CleanLinen = s.CleanLinen + (hotelLaundry ? 0 : 1) },
            ServiceTaskKind.Recycling => s with { SortedLoads = s.SortedLoads - 1, RecycledLoads = s.RecycledLoads + 1 },
            _ => s with { Assistance = s.Assistance + 1 }
        };
        if (task.Kind == ServiceTaskKind.Linen && s.DirtyLinen > 1 || task.Kind == ServiceTaskKind.Recycling && s.SortedLoads > 1)
            NewTask(task.RoomId, task.Kind);
    }

    private RoomInstance? ChooseDepot(ServiceTask task, RoomInstance target, ServiceTaskKind kind, TransportActivity activity, LiftDispatch liftCrew)
    {
        var staffed = World.Rooms.Where(r => HasCrew(r.DefinitionId, kind) && DepotOnShift(r.Id) &&
            (kind != ServiceTaskKind.HotelDelivery || TrayOrder(task.Id)?.FacilityId == r.Id) &&
            (r.DefinitionId != "hotel-laundry" || _facilities[r.Id].Stock < 40) &&
            (!_facilities[r.Id].Paused || task.DepotRoomId == r.Id) && Tick + WorkDuration(r, target, kind, task.Id) <= LastFinish(_facilities[r.Id]))
            .OrderBy(r => kind == ServiceTaskKind.Maintenance && r.DefinitionId == "service-room")
            .ThenBy(r => Math.Abs(r.Floor - target.Floor) * 20 + Math.Abs(r.X - target.X)).ThenBy(r => r.Id).ToArray();
        RoomInstance? line = null;
        bool route = false;
        foreach (var depot in staffed)
        {
            if (!Transport.CanReach(depot.Floor, depot.X, target.Floor, target.X, activity) ||
                !Transport.CanReach(target.Floor, target.X, depot.Floor, depot.X, activity)) continue;
            route = true;
            if (FreeWorkers(depot.Id) > liftCrew.ByDepot.GetValueOrDefault(depot.Id)) return depot;
            if (line != null || _serviceTasks.Values.Count(t => t.Id != task.Id && t.DepotRoomId == depot.Id &&
                !ServiceTaskIsTerminal(t) && !ServiceTaskIsClaimed(t)) >= ServiceCatalog.Find(depot.DefinitionId)!.QueueLimit) continue;
            line = depot;
        }
        if (line != null)
        {
            var status = line.DefinitionId == "service-room" || task.KitUsed ? ServiceTaskStatus.Blocked : ServiceTaskStatus.Pending;
            string waiting = liftCrew.ByDepot.ContainsKey(line.Id) ? "Elevator maintenance has priority."
                : "Waiting for a busy worker to return.";
            if (task.DepotRoomId != line.Id || task.Status != status || task.Reason != waiting)
                _serviceTasks[task.Id] = task with { Status = status, DepotRoomId = line.Id,
                    UpdatedTick = Tick, Reason = waiting };
        }
        else
        {
            string reason = staffed.Length == 0 ? $"No {kind} crew available. Check depot staffing, opening hours and access."
                : route ? QueueFull : $"No {kind} duty route. Connect a permitted round trip.";
            if (staffed.Length > 0 && task.Reason != reason)
                ServiceRefusal(staffed[0].Id, route ? QueueFull : RouteLost);
            BlockUnclaimedTask(task, reason);
        }
        return null;
    }
}
