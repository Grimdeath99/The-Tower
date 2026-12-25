namespace VerticalDistrict.Core.Simulation;

public sealed record DailyVisitorWindow(long RoomId, int DailyVisitors, int Opens, int Closes);
public sealed record CounterInventory(long RoomId, int Units);
public sealed record TrafficExit(long PersonId, long LobbyId);
public sealed record MemberLink(long ResidentId, long WorkerId);
public sealed record DailyTrafficSave(bool Enabled, bool LegacyTiming, long? LobbyId, long[] Excluded,
    DailyVisitorWindow[] Windows, TrafficExit[] Exits, long[] Manual, MemberLink[] Links, CounterInventory[] Stock);

public sealed partial class GameSession
{
    // One coordinator controls the existing intake streams. The host still owns all
    // leases, reservations, wallets and journeys. Disabling intake never cancels a trip.
    public const int TrafficSlotLimit = 100_000;
    public bool DailyTrafficEnabled { get; private set; } = true;
    private bool _legacyTiming;
    public bool UsesLegacyDailyTiming => _legacyTiming;
    private long? _trafficLobby;
    private SortedSet<long> _excludedTraffic = [];
    private SortedDictionary<long, DailyVisitorWindow> _visitorWindows = new();
    private SortedDictionary<long, long> _trafficExits = new();
    private SortedDictionary<long, int> _counterStock = new();
    private SortedDictionary<long, long> _residentByWorker = new();
    private Dictionary<long, long> _workerByResident = new();

    private bool IsLobby(long id) => Room(id) is { DefinitionId: "lobby", Floor: 0 };
    private RoomInstance? TrafficEntrance() => _trafficLobby is long selected
        ? OperationFor(selected)?.Open == true ? Room(selected) : null
        : World.Rooms.FirstOrDefault(r => r.DefinitionId == "lobby" && r.Floor == 0 && OperationFor(r.Id)?.Open == true);
    private RoomInstance? TrafficExitFor(long personId) => _trafficExits.TryGetValue(personId, out long lobby)
        ? OperationFor(lobby)?.Open == true ? Room(lobby) : null
        : Entrance;
    public long? DailyTrafficEntrance => _trafficLobby ?? Entrance?.Id;

    public CommandResult SetDailyTraffic(long? entranceRoomId)
    {
        if (entranceRoomId is long lobby)
        {
            if (!IsLobby(lobby)) return new(false, "Select a ground lobby for new arrivals.");
            _trafficLobby = lobby;
            _legacyTiming = false;
        }
        DailyTrafficEnabled = entranceRoomId.HasValue;
        InvalidateNetwork();
        return new(true, DailyTrafficEnabled ? "Daily arrivals enabled." : "Daily arrivals stopped. Existing trips can finish.");
    }

    public bool AutoVisits(long roomId) => DailyTrafficEnabled && !_excludedTraffic.Contains(roomId);
    public CommandResult SetAutoVisits(long roomId, bool enabled)
    {
        if (!_operations.ContainsKey(roomId)) return new(false, "Select an installed room.");
        if (enabled) _excludedTraffic.Remove(roomId); else _excludedTraffic.Add(roomId);
        return new(true, enabled ? "Automatic visits allowed." : "Automatic visits paused.");
    }

    // With no explicit inventory, the normal procurement-on-purchase system applies.
    // Finite inventory is a quantity gate on that same wallet transaction.
    public int? CounterStock(long roomId) => _counterStock.TryGetValue(roomId, out int units) ? units : null;
    public CommandResult SetCounterStock(long roomId, int? units)
    {
        if (units < 0 || Room(roomId) is not { } room || Rules.For(room.DefinitionId)?.Model is not ("Food" or "Shop"))
            return new(false, "Choose a counter and a nonnegative quantity.");
        if (units.HasValue) _counterStock[roomId] = units.Value;
        else _counterStock.Remove(roomId);
        _presentations?.OperationChanged(roomId, true);
        return new(true, units.HasValue ? "Stock updated." : "Using normal procurement.");
    }

    private bool ExternalDemand(long roomId) => AutoVisits(roomId) && !_visitorWindows.ContainsKey(roomId);
    public DailyVisitorWindow? VisitorWindow(long roomId) => _visitorWindows.GetValueOrDefault(roomId);
    public CommandResult SetDailyVisitors(long roomId, int? visitors = 8, int opens = 540, int closes = 1200)
    {
        if (!AcceptsVisitorWindow(roomId)) return new(false, "Choose a shop, restaurant, leisure venue or public service.");
        if (visitors == null) _visitorWindows.Remove(roomId);
        else
        {
            if (visitors is < 0 or > TrafficSlotLimit || opens is < 0 or >= 1440 || closes is < 0 or >= 1440 ||
                AllocatedSlots() - (VisitorWindow(roomId)?.DailyVisitors ?? 0) + visitors > TrafficSlotLimit)
                return new(false, "Use valid minutes and at most 100,000 combined member and visitor slots.");
            _visitorWindows[roomId] = new(roomId, visitors.Value, opens, closes);
        }
        return new(true, visitors == null ? "Using normal market demand." : "Daily visitor window updated.");
    }

    private bool AcceptsVisitorWindow(long id) => Room(id) is { } room &&
        (Rules.For(room.DefinitionId)?.Model is "Shop" or "Food" or "Leisure" ||
            LocalRoomCatalog.Find(room.DefinitionId) is { HasVisitors: true } ||
            ServiceCatalog.Find(room.DefinitionId) is { IsOperations: false } && room.DefinitionId != "daycare");
    // Count each reserved slot even when a resident and an employee share a member.
    private long AllocatedSlots() => RegisteredPopulation + _residentByWorker.Count +
        _ownerships.Values.Where(o => o.Status == CondoOwnershipStatus.PendingSale).Sum(o => (long)o.ResidentIds.Length) +
        _visitorWindows.Values.Sum(w => (long)w.DailyVisitors);

    // Advance on the tower's minute boundary, using the difference between adjacent
    // cumulative totals. A reload, closure or late opening cannot replay a missed slot.
    private void ScheduleVisitorWindows()
    {
        if (Entrance is not { } entry) return;
        foreach (var w in _visitorWindows.Values)
        {
            if (w.DailyVisitors == 0 || !AutoVisits(w.RoomId)) continue;
            int span = (w.Closes - w.Opens + 1440) % 1440;
            if (span == 0) span = 1440;
            int minute = (Hour * 60 + Minute - w.Opens + 1440) % 1440;
            if (minute >= span) continue;
            int count = ((minute + 1) * w.DailyVisitors + span - 1) / span - (minute * w.DailyVisitors + span - 1) / span;
            if (count == 0) continue;
            var room = Room(w.RoomId)!;
            var rule = Rules.For(room.DefinitionId)!;
            if (!Ready(room, _operations[room.Id], rule)) continue;
            for (int i = 0; i < count; i++)
            {
                if (LocalRoomCatalog.Find(room.DefinitionId) != null)
                {
                    if (!ScheduleLocalVisit(room, rule, entry)) break;
                }
                else if (rule.Model == "PublicService")
                {
                    if (!ServiceArrival(room.DefinitionId, requestedRoom: room.Id)) break;
                }
                else if (rule.Model == "Leisure")
                {
                    long id = _nextPersonId;
                    var plan = PlanVisit(id, entry, entry, room, Tick + 3 * 3600, out _);
                    if (plan == null) break;
                    CountCandidate();
                    if (Spawn(room, "Customer", 0) != id) break;
                    _visits.Add(id, plan);
                }
                else
                {
                    CountCandidate();
                    if (ReservedCapacity(room.Id) >= rule.Capacity ||
                        rule.Model == "Food" && FoodFit(room, _nextPersonId, "Customer", entry, 3 * 3600, null) <= 0 ||
                        rule.Model == "Shop" && ShoppingScore(room, _nextPersonId, "Customer", entry.X, entry.Floor) <= 0 ||
                        !Spawn(room, "Customer", rule.VisitSeconds).HasValue) break;
                }
            }
        }
    }

    // Agreements retain their distinct host handles so rent, wages and occupancy
    // still reference the signed roster. The two roles share one physical identity.
    public long MemberIdentity(long personId) => _residentByWorker.GetValueOrDefault(personId, personId);
    private bool LinkedRoleBusy(long personId) =>
        (_residentByWorker.TryGetValue(personId, out long peer) || _workerByResident.TryGetValue(personId, out peer))
        && Transport.JourneyFor(peer) != null;

    public CommandResult SetMemberLink(long residentId, long? workerId)
    {
        if (workerId is long worker)
        {
            if (TenantForPerson(worker) is not { Kind: "Office", Status: TenancyStatus.Active or TenancyStatus.Notice } ||
                TenantForPerson(residentId) is not { Kind: "Home", Status: TenancyStatus.Active or TenancyStatus.Notice } &&
                OwnershipForResident(residentId)?.Status != CondoOwnershipStatus.Owned)
                return new(false, "Select a resident and an employed office member.");
            if (_residentByWorker.TryGetValue(worker, out long prior) && prior != residentId ||
                _workerByResident.TryGetValue(residentId, out var employee) && employee != worker ||
                Transport.JourneyFor(residentId) != null && Transport.JourneyFor(worker) != null)
                return new(false, "A linked member can have only one home, workplace and active trip.");
            _residentByWorker[worker] = residentId;
            _workerByResident[residentId] = worker;
        }
        else ClearRoleLink(residentId);
        return new(true, workerId.HasValue ? "Linked the resident and employee." : "Removed role link.");
    }

    private void ClearRoleLink(long id)
    {
        if (_workerByResident.Remove(id, out var worker)) _residentByWorker.Remove(worker);
        if (_residentByWorker.Remove(id, out var resident)) _workerByResident.Remove(resident);
    }

    private void ForgetTrafficRoom(long id)
    {
        _excludedTraffic.Remove(id);
        _visitorWindows.Remove(id);
        _counterStock.Remove(id);
        if (_trafficLobby == id) _trafficLobby = null;
        if (_trafficExits.ContainsValue(id))
            foreach (var person in _trafficExits.Where(p => p.Value == id).Select(p => p.Key).ToArray()) _trafficExits.Remove(person);
    }

    private void ForkDailyTraffic(GameSession source)
    {
        DailyTrafficEnabled = source.DailyTrafficEnabled;
        _legacyTiming = source._legacyTiming;
        _trafficLobby = source._trafficLobby;
        _excludedTraffic = new(source._excludedTraffic);
        _visitorWindows = new(source._visitorWindows);
        _counterStock = new(source._counterStock);
        _trafficExits = new(source._trafficExits);
        _residentByWorker = new(source._residentByWorker);
        _workerByResident = new(source._workerByResident);
    }

    private void SkipReservedPassengerIds()
    {
        while (_nextPersonId < long.MaxValue && Transport.JourneyFor(_nextPersonId) != null) _nextPersonId++;
    }

    private long[] ManualPassengers() => Transport.Journeys.Where(j => !_people.ContainsKey(j.PersonId))
        .Select(j => j.PersonId).Order().ToArray();
    private DailyTrafficSave? CaptureDailyTraffic()
    {
        var manual = ManualPassengers();
        // Inspecting a historical checkpoint must not add traffic data before
        // its first tick. Explicit changes made while paused still need saving.
        if (_liveDay == null && _legacyTiming && DailyTrafficEnabled && _trafficLobby == null &&
            _excludedTraffic.Count == 0 && _visitorWindows.Count == 0 && _residentByWorker.Count == 0 &&
            _counterStock.Count == 0 && manual.Length == 0 && _trafficExits.Values.All(id => id == Entrance?.Id))
            return null;
        return new(DailyTrafficEnabled, _legacyTiming, _trafficLobby, [.. _excludedTraffic], [.. _visitorWindows.Values],
            _trafficExits.Select(e => new TrafficExit(e.Key, e.Value)).ToArray(), manual,
            _residentByWorker.Select(e => new MemberLink(e.Value, e.Key)).ToArray(),
            _counterStock.Select(e => new CounterInventory(e.Key, e.Value)).ToArray());
    }

    private void ValidateTrafficOwners(DailyTrafficSave? saved) =>
        Require(ManualPassengers().SequenceEqual(saved?.Manual ?? []), "Orphaned transport passenger.");

    private void RestoreDailyTraffic(DailyTrafficSave? saved)
    {
        if (saved == null)
        {
            // Previous versions always returned to the default open lobby. Preserve that
            // exit for actors already inside if the player subsequently switches doors.
            _legacyTiming = true;
            if (Entrance is { } lobby)
                foreach (var actor in _people.Values)
                    if (actor.Role != "Staff") _trafficExits[actor.Id] = lobby.Id;
            return;
        }
        Require(saved.LobbyId is not long id || IsLobby(id), "Invalid daily entrance.");
        Require(saved.Excluded != null && saved.Windows != null && saved.Exits != null && saved.Links != null &&
            saved.Manual != null && saved.Stock != null, "Missing visitor data.");
        DailyTrafficEnabled = saved.Enabled;
        _legacyTiming = saved.LegacyTiming;
        _trafficLobby = saved.LobbyId;
        foreach (long room in saved.Excluded)
            Require(_operations.ContainsKey(room) && _excludedTraffic.Add(room), "Unknown or duplicate visitor exclusion.");
        foreach (var w in saved.Windows)
            Require(w != null && AcceptsVisitorWindow(w.RoomId) && w.DailyVisitors is >= 0 and <= TrafficSlotLimit &&
                w.Opens is >= 0 and < 1440 && w.Closes is >= 0 and < 1440 && _visitorWindows.TryAdd(w.RoomId, w),
                "Invalid visitor window.");
        foreach (var stock in saved.Stock)
            Require(stock != null && !_counterStock.ContainsKey(stock.RoomId) && SetCounterStock(stock.RoomId, stock.Units).Success,
                "Invalid counter stock.");
        foreach (var e in saved.Exits)
            Require(e != null && _people.TryGetValue(e.PersonId, out var p) && p.Role != "Staff" && IsLobby(e.LobbyId) &&
                _trafficExits.TryAdd(e.PersonId, e.LobbyId), "Invalid visitor exit.");
    }

    private void RestoreTrafficLinks(DailyTrafficSave? saved)
    {
        if (saved == null) return;
        foreach (var link in saved.Links)
            Require(link != null && !_residentByWorker.ContainsKey(link.WorkerId) &&
                SetMemberLink(link.ResidentId, link.WorkerId).Success, "Invalid resident and employee link.");
        Require(AllocatedSlots() <= TrafficSlotLimit, "Too many visitor slots.");
    }
}
