using System.Text;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

/// <summary>Owns the stable simulation boundary; domain updates run in a fixed deterministic order.</summary>
public sealed partial class GameSession
{
    private readonly SortedDictionary<long, RoomOperation> _operations = new();
    private readonly SortedDictionary<long, PersonState> _people = new();
    private readonly List<DailyReport> _reports = new();
    private readonly List<GameNotice> _notices = new();
    private long _nextPersonId = 1;
    private uint _randomState = 20260930;
    private long _todayRevenue, _todayExpenses;
    private int _todayArrivals, _todayDepartures, _todayAbandoned;
    public ConstructionWorld World { get; private set; }
    public TransportSystem Transport { get; private set; }
    public SimulationRules Rules { get; }
    public LocationCatalog Locations { get; }
    public string LocationId { get; }
    public string SiteId { get; }
    public const int MaxTowerNameLength = 32;
    public string? TowerName { get; private set; }
    public bool Sandbox { get; }
    public long Tick { get; private set; }
    // Sampled once per publication. Traffic is counted in the existing passenger pass.
    public double SchedulingWorkUnits => Transport.TrafficWork + _operations.Count / 12d +
        Math.Max(0, _operations.Count - _plant.Count) / 20d;
    internal const int LegacyClockOrigin = 7 * 3600 + 55 * 60;
    public bool IsCivicCenter => LocationId == LocationCatalog.CivicCenterId;
    private static int ClockOriginFor(string locationId) => locationId == LocationCatalog.CivicCenterId ? 6 * 3600 : LegacyClockOrigin;
    public int ClockOriginSeconds => ClockOriginFor(LocationId);
    public long Day => (Tick + ClockOriginSeconds) / 86400 + 1;
    public int Hour => (int)((Tick + ClockOriginSeconds) / 3600 % 24);
    public int Minute => (int)((Tick + ClockOriginSeconds) / 60 % 60);
    public int Reputation { get; private set; } = 75;
    public int CompletedTrips { get; private set; }
    public int PeakPopulation { get; private set; }
    public int Population => _people.Values.Count(p => p.Role != "Staff");
    public int PhysicalPopulation => _people.Count;
    public int Satisfaction => Reputation;
    public int Cleanliness => _operations.Count == 0 ? 100 : (int)_operations.Values.Average(r => r.Cleanliness);
    public bool Insolvent => World.CashMinor < -10_000_000;
    public IReadOnlyList<RoomOperation> Operations => _operations.Values.ToArray();
    public IReadOnlyList<PersonState> People => _people.Values.ToArray();
    public IReadOnlyList<DailyReport> Reports => _reports.AsReadOnly();
    public IReadOnlyList<GameNotice> Notices => _notices.Select(DisplayNotice).ToArray();
    public long TodayProfitMinor => _todayRevenue - _todayExpenses;
    public string ClockText => $"Day {Day}  {Hour:00}:{Minute:00}";

    public GameSession(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations,
        string locationId = "tokyo", string siteId = "central", bool sandbox = false, CareerSite? careerSite = null)
    {
        if (careerSite is { Valid: false }) throw new ArgumentOutOfRangeException(nameof(careerSite));
        if (careerSite != null) _prestige.Site = careerSite;
        var site = locations.Get(locationId).GetSite(siteId);
        Rules = rules; Locations = locations; LocationId = locationId; SiteId = siteId; Sandbox = sandbox;
        CompanySite = IsCivicCenter ? "" : locationId;
        var budget = IsCivicCenter ? 35_000_000 : 250_000_000;
        World = new ConstructionWorld(catalog, sandbox ? 2_500_000_000 : budget, sandbox ? 7 : 1, site.BuildableBays);
        _billing = new(0, 0, FirstBillingTick);
        World.SetSimulationClock(Tick);
        Transport = new TransportSystem(World, rules.Transport, ClockOriginSeconds);
        Transport.MachineryWearByBank=AdjustLiftWear;
        AttachTraffic();
        Notice("Welcome. Build a ground lobby, connect upper floors, and keep facilities staffed and clean.", "Tutorial");
    }

    // Display metadata only. File names stay within the established save slots.
    public void SetTowerName(string? name)
    {
        var trimmed = name?.Trim();
        if (string.IsNullOrEmpty(trimmed)) { TowerName = null; return; }
        if (!ValidTowerName(trimmed))
            throw new ArgumentException($"Use a single line of up to {MaxTowerNameLength} characters.", nameof(name));
        TowerName = trimmed;
    }

    private static bool ValidTowerName(string name) =>
        name.Length > 0 && name == name.Trim() && name.EnumerateRunes().Count() <= MaxTowerNameLength
        && !name.Any(c => char.IsControl(c) || c is '\u2028' or '\u2029');

    public RoomOperation? OperationFor(long id) => _operations.GetValueOrDefault(id);
    public int Occupancy(long roomId) => _people.Values.Count(p => p.RoomId == roomId && p.Role != "Staff" && p.Activity is PersonActivity.Visiting or PersonActivity.WaitingForService or PersonActivity.BeingServed);
    public int ReservedCapacity(long roomId) => _facilities.ContainsKey(roomId)
        ? _serviceVisits.Values.Count(v => v.RoomId == roomId && v.Slot.HasValue)
        : _leisure.ContainsKey(roomId)
        ? _visits.Values.Where(t => t.RoomId == roomId).Select(t => t.Slot).Distinct().Count()
        : _people.Values.Count(p => p.RoomId == roomId && p.Role != "Staff"
        && p.Activity is not (PersonActivity.Leaving or PersonActivity.Stranded)
        // A rider may still be completing a leg after a seat has already been removed.
        && (p.Activity != PersonActivity.Arriving || OutingFor(p.Id) is not { Purpose: "Decor", Returning: false, Decor: null }))
        + _outings.Values.Count(o => o.OriginRoomId == roomId && (!o.Returning || _people[o.PersonId].Activity == PersonActivity.Stranded));
    private RoomInstance? Room(long id) => World.Rooms.FirstOrDefault(r => r.Id == id);
    private RoomInstance? Entrance => TrafficEntrance();
    // Every occupied level has its own public door at the suite's leftmost bay.
    // The floors share one lease but never create a public vertical connection.
    public int? BlockedOfficeFloor(long roomId)
        => Room(roomId) is { } room && OfficeCatalog.Find(room.DefinitionId) is { } office
            ? BlockedOfficeFloor(Entrance, room.X, room.Floor, office.Height) : null;

    private int? BlockedOfficeFloor(RoomInstance? entrance, int x, int floor, int height)
    {
        for (int level = floor; level < floor + height; level++)
            if (entrance == null || !Transport.CanReach(entrance.Floor, entrance.X, level, x)
                || !Transport.CanReach(level, x, entrance.Floor, entrance.X)) return level;
        return null;
    }

    private static string OfficeAccessWarning(int floor, int x) =>
        $"Floor {floor}, bay {x + 1} needs a two-way public route to an open ground lobby.";

    public bool IsAccessible(long roomId, bool service = false)
        => IsAccessible(roomId, service ? TransportActivity.MaintenanceDuty : TransportActivity.Public);
    public bool IsAccessible(long roomId, TransportActivity activity)
    {
        var room = Room(roomId); var entrance = Entrance;
        if (activity == TransportActivity.Public && room != null && OfficeCatalog.Find(room.DefinitionId) is { } office)
            return BlockedOfficeFloor(entrance, room.X, room.Floor, office.Height) == null;
        return room != null && entrance != null && Transport.CanReach(entrance.Floor, entrance.X, room.Floor, room.X, activity)
            && (activity != TransportActivity.Public || !World.Catalog.Get(room.DefinitionId).RequiresReturnRoute(room)
                || Transport.CanReach(room.Floor, room.X, entrance.Floor, entrance.X));
    }
    public bool HasUtilities(long roomId)
    {
        if (Metered) return SuppliedByGrid(roomId);
        // A provisional municipal connection supports the first 16 rooms; staffed plants extend capacity.
        var capacity = UtilityCapacity;
        return World.Rooms.OrderBy(r => r.Id).Take(capacity).Any(r => r.Id == roomId);
    }
    public string OperatingWarning(long id)
    {
        var op = OperationFor(id); var room = Room(id);
        if (op == null || room == null) return "Not commissioned";
        var rule = Rules.For(room.DefinitionId)!;
        if (!op.Open) return "Closed by manager";
        if (_plant.ContainsKey(id)) return UtilityInfo(id)?.Status ?? "Not commissioned";
        if (FittingDecor(id)) return "Under construction";
        if (FittingVenue(id) || FittingService(id)) return "Installing equipment";
        if (OfficeCatalog.Find(rule.Id) is { } office)
        {
            if (OfficeFitting(id)) return "Under construction";
            if (BlockedOfficeFloor(Entrance, room.X, room.Floor, office.Height) is int floor)
                return OfficeAccessWarning(floor, room.X);
        }
        else if (!IsAccessible(id)) return "No route from a ground lobby";
        return OperationIssue(op, rule, HasUtilities(id), checkHours: true) ?? "Operating";
    }
    private string? OperationIssue(RoomOperation op, BusinessRule rule, bool supplied, bool checkHours)
    {
        if (!supplied) return Metered ? UtilityInfo(op.RoomId)?.Status ?? "Disconnected" : "Utility capacity exceeded";
        if (CounterStock(op.RoomId) == 0) return "Out of stock";
        if (ServiceCatalog.Find(rule.Id) is { } d)
        {
            if (FittingService(op.RoomId)) return "Installing equipment";
            if (ServiceCapacity(d, op.Staff) == 0) return "Understaffed";
            if (checkHours && !OnShift(_facilities[op.RoomId])) return "Outside opening hours";
            checkHours = false;
        }
        else if (op.Staff < rule.Staff) return "Understaffed";
        if (op.Condition < 30) return "Maintenance required";
        if (op.Cleanliness < 35 || op.Dirty) return "Cleaning required";
        if (checkHours && OfficeCatalog.Find(rule.Id) is { } office && !office.WorksOn(Day)) return "Outside working week";
        if (checkHours && (Hour < rule.OpenHour || Hour >= ClosingHour(op, rule))) return "Outside opening hours";
        return null;
    }
    private bool Ready(RoomInstance room, RoomOperation op, BusinessRule rule, bool hours = true)
        => rule.Model == "PublicService" ? OperatingWarning(room.Id) == "Operating"
           : op.Open && CounterStock(room.Id) != 0 && !FittingDecor(room.Id) && op.Staff >= rule.Staff && op.Condition >= 30 && op.Cleanliness >= 35
           && IsAccessible(room.Id) && HasUtilities(room.Id) && (!hours || Hour >= rule.OpenHour && Hour < ClosingHour(op, rule));
    public void SynchronizeConstruction()
    {
        int previousCount = _operations.Count;
        foreach (var room in World.Rooms)
            if (!_operations.ContainsKey(room.Id) && Rules.For(room.DefinitionId) is { } rule)
            {
                if (UtilityCatalog.Find(room.DefinitionId) is { } plant) AddUtility(room,plant);
                if (OfficeCatalog.Find(room.DefinitionId) is { } office) AddOffice(room, office);
                if (ServiceCatalog.Find(room.DefinitionId) is { } service) AddService(room, service);
                if (World.Catalog.Get(room.DefinitionId).Leisure is { } v) AddVenue(room, v);
                if (DecorCatalog.IsSmallRoom(room.DefinitionId))
                    TrackDecorConstruction(World.Ledger.Last(e => e.Category == "Construction.Room" && e.EntityId == room.Id));
                _operations.Add(room.Id, new RoomOperation(room.Id, World.Catalog.Get(room.DefinitionId).Dining == null
                    ? rule.PriceMinor : Rules.DefaultProductForFacility(room.DefinitionId)!.PriceFor(rule), true, rule.Staff, 100, 100,
                    false, null, false, -1, -86400, false, 0, 0, 0, false, 0, 0));
            }
        foreach (var id in _operations.Keys.Where(id => Room(id) == null).ToArray())
        {
            _operations.Remove(id);
            ForgetUtility(id);
            _offices.Remove(id);
            _leisure.Remove(id);
            RemoveService(id);
            ForgetDecorVisits(id);
            ForgetTrafficRoom(id);
        }
        if (previousCount != _operations.Count) InvalidateNetwork();
        SynchronizeSatisfaction();
    }
    public void Step()
    {
        if (CareerEnded) return;
        Tick = checked(Tick + 1);
        BeginActivityTick();
        World.SetSimulationClock(Tick);
        AdvanceSkyStructures();
        if (_plant.Count>0 && _plant.Values.Any(a=>a.Ready==Tick)) ResetGrid();
        Transport.Step(Tick, ApplyTransportPower);
        RecordQueuePeak(Transport.QueueAtDispatch);
        if ((Tick + ClockOriginSeconds) % 86400 == 0) { CloseHotelNight(); StartServiceDay(); }
        AdvanceOffices();
        ResolveServiceWorkers();
        UpdateCommerce();
        UpdateHotelServices();
        UpdateLeisure();
        TickPrestigeEvents();
        UpdateServiceVisits();
        ResolvePeople();
        if (Tick % 60 == 0)
        {
            SynchronizeConstruction();
            AdvanceUtilities();
            UpdateWallets();
            UpdateBusinesses();
            ScheduleServices();
            ScheduleOutings();
            ScheduleLeisureBreaks();
            var liftCrew = AllocateLiftCrew(advance: true);
            AssignServiceWork(liftCrew: liftCrew);
            PeakPopulation = Math.Max(PeakPopulation, Population);
        }
        if ((Tick + ClockOriginSeconds) % 3600 == 0) HourlyCondition();
        if (Tick % 60 == 0) UpdateSatisfaction();
        TickPrestigeHotel();
        if (Tick % 3600 == 0) SamplePrestigeRatings();
        if (Tick >= _billing.NextDueTick) CloseDay();
        if (Tick % 60 == 0) TrackConditions();
    }
    public void Advance(int seconds) { if (seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds)); for (var i = 0; i < seconds; i++) Step(); }
    private uint RandomValue()
    {
        var x = _randomState; x ^= x << 13; x ^= x >> 17; x ^= x << 5;
        return _randomState = x;
    }
    private void Notice(string text, string kind = "Info", long companyId = 0)
    {
        _notices.Add(new GameNotice(Tick, text, kind) { CompanyId = companyId });
        if (_notices.Count > 60) _notices.RemoveAt(0);
    }
    private bool Post(long roomId, long amount, string category, string description)
        => PostBatch([new FinancialPosting(roomId, amount, category, description)]);
    private void SetOp(RoomOperation operation)
    {
        var old = OperationFor(operation.RoomId);
        bool availabilityChanged = old?.Open != operation.Open || old.Staff != operation.Staff;
        if (Metered && old != null && (availabilityChanged || old.Condition != operation.Condition)) ResetGrid();
        else if (availabilityChanged && Room(operation.RoomId)?.DefinitionId is "lobby" or "utility-room") InvalidateNetwork();
        _presentations?.OperationChanged(operation.RoomId, availabilityChanged);
        _operations[operation.RoomId] = operation;
    }
}
