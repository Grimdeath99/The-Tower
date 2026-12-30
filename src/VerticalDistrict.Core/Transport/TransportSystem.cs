using System.Collections.Immutable;
using System.Numerics;

namespace VerticalDistrict.Core.Transport;

internal enum TrafficEvent { Boarded, CompletedRide, Abandoned }
internal readonly record struct HallWait(long PersonId, int Floor, int BankId, long WaitSinceTick);

/// <summary>
/// Deterministic transport. Empty cars answer the oldest hall call; occupied cars
/// serve destinations in their current direction, collecting matching-direction calls en route.
/// Doors, boarding and alighting occupy real ticks. Route choice includes walking, stair time,
/// expected elevator door time and a transfer penalty. Rendering has no simulation side effects.
/// </summary>
public sealed partial class TransportSystem
{
    private readonly ConstructionWorld _world;
    private readonly TransportRuleset _ruleset;
    private readonly SortedDictionary<int, Bank> _banks = [];
    private readonly List<StairDefinition> _stairs = [];
    private readonly SortedDictionary<long, Journey> _journeys = [];
    private readonly Queue<int> _waitSamples = [];
    // Both inspection and simulation can discover routes. Each has a separate
    // builder over the last frozen cache. Cache entries are never edited.
    private readonly ImmutableDictionary<(int, int, int, int, TransportActivity, bool, bool, bool), RouteLeg[]?>.Builder _routes;
    private int _topologyVersion;
    private int _observedWorldVersion;
    private int _routeWorldVersion;
    private long _abandoned;
    private long _occupiedCarTicks;
    private long _availableSeatTicks;
    internal Func<int, int, int>? MachineryWearByBank { get; set; }
    // Observe the same edges as the transport counters. No event replay when
    // restoring a snapshot, nor during planning, path finding or inspection.
    internal event Action<TrafficEvent, long, int, int>? TrafficObserved;
    public long CurrentTick { get; private set; }
    public int TopologyVersion => _topologyVersion;
    public TransportRuleset Ruleset => _ruleset.DetachedCopy();
    private BankView DescribeBank(Bank b) => new(Clone(b.Definition), b.OutOfService,
        Waiting(b.Definition.Id).Count(), b.Cars.Count, b.Cars.Values.Count(car => !car.RejectingCalls && !IsUnavailable(b, car)));
    public IReadOnlyList<BankView> Banks => _banks.Values.Select(DescribeBank).ToArray();
    public IReadOnlyList<StairDefinition> Stairs => _stairs.ToArray();
    public IReadOnlyList<CarView> Cars => _banks.Values.SelectMany(b => b.Cars.Values.Select(car => new CarView(b.Definition.Id, car.State,
        car.Floor, DrawFloor(car), car.TargetFloor, car.Direction, car.Passengers.Count,
        b.Definition.Capacity, car.Passengers.ToArray(), car.Id, car.ShaftId, car.X, IsUnavailable(b, car), car.PowerLost, car.Timer)
        {
            Stops = car.PlannedStops(ActiveStandbyPeriod).ToArray(),
            ServiceSchedule = car.ServiceSchedule, ScheduledOff = car.ScheduledOff,
            RunningStops = car.Stops.ToArray(), StopSchedule = car.StopSchedule?.Detached(),
            Changing = car.Changing, Positioning = car.Positioning,
            StandbyFloor = car.StandbyFloor, StandbySchedule = car.StandbySchedule, Returning = car.Returning,
            Suspended = car.OutOfService, Slot = car.Slot
        })).ToArray();
    public IReadOnlyList<JourneyView> Journeys => _journeys.Values.Select(View).ToArray();
    public JourneyView? JourneyFor(long personId) => _journeys.TryGetValue(personId, out var journey) ? View(journey) : null;

    // Dashboard queries need neither a route copy for every person nor a second
    // scan of the entire passenger population for each elevator bank.
    // Invoke observers only on the owning lane after a route has committed.
    internal Action<long, int, int>? JourneyStarted;
    internal Action<long, int, int, bool>? JourneyFinished;
    internal Func<int, int, int, string?>? CheckPermit;
    private void ObserveOutcome(Journey j)
    {
        if (j.State is JourneyState.Arrived or JourneyState.Abandoned or JourneyState.Unreachable)
            JourneyFinished?.Invoke(j.PersonId, j.TotalWaitTicks, j.CompletedRides, j.State == JourneyState.Arrived);
    }
    internal IEnumerable<HallWait> HallWaits() => _journeys.Values.Where(j => j.State == JourneyState.Waiting)
        .Select(j => new HallWait(j.PersonId, j.Floor, j.CurrentLeg!.BankId, j.WaitSinceTick));

    internal IEnumerable<(int Id, int X, int Floor, int Riders, int Seats)> LiveBankLoads(int? floor)
    {
        foreach (var bank in _banks.Values)
        {
            var definition = bank.Definition;
            if (floor.HasValue && !bank.Cars.Values.Any(c => CarServes(c, floor.Value))) continue;
            int riders = 0, seats = 0;
            foreach (var car in bank.Cars.Values)
            {
                if (!car.NeedsDrive || IsUnavailable(bank, car) || floor.HasValue && !CarServes(car, floor.Value)) continue;
                riders += car.Passengers.Count;
                seats += definition.Capacity;
            }
            yield return (definition.Id, definition.X, floor ?? BankStops(bank).MinBy(f => Math.Abs(f)), riders, seats);
        }
    }

    public TransportMetrics Metrics
    {
        get
        {
            var samples = _waitSamples.Order().ToArray();
            var queued = _journeys.Values.Where(j => j.State == JourneyState.Waiting).ToArray();
            var overloaded = queued.GroupBy(j => (BankId: j.CurrentLeg!.BankId, j.Floor))
                .Where(g => g.Count() > (_banks.TryGetValue(g.Key.BankId, out var bank)
                    ? bank.Cars.Values.Count(car => !car.RejectingCalls && !IsUnavailable(bank, car) && CarServes(car, g.Key.Floor)) * bank.Definition.Capacity : 0))
                .Select(g => g.Key.Floor).Distinct().Order().ToArray();
            return new TransportMetrics(samples.Length == 0 ? 0 : samples.Average(),
                samples.Length == 0 ? 0 : samples[(int)Math.Ceiling(samples.Length * .95) - 1], samples.Length,
                _abandoned, _availableSeatTicks == 0 ? 0 : (double)_occupiedCarTicks / _availableSeatTicks,
                overloaded, queued.Length, _journeys.Values.Count(j => j.State == JourneyState.Riding));
        }
    }

    public TransportSystem(ConstructionWorld world, TransportRuleset? ruleset = null,
        int clockOriginSeconds = 0, int ticksPerDay = SecondsPerDay)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ticksPerDay);
        if (clockOriginSeconds is < 0 or >= SecondsPerDay) throw new ArgumentOutOfRangeException(nameof(clockOriginSeconds));
        _clockOriginSeconds = clockOriginSeconds;
        _ticksPerDay = ticksPerDay;
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _ruleset = (ruleset ?? new TransportRuleset()).DetachedCopy();
        _routes = ImmutableDictionary.CreateBuilder<(int, int, int, int, TransportActivity, bool, bool, bool), RouteLeg[]?>();
        _observedWorldVersion = world.TopologyVersion;
        _routeWorldVersion = world.TopologyVersion;
    }

    // The new GameSession binds its own traffic, wear and decor callbacks.
    // Do not observe a pending topology change early: the next Step must see it.
    internal TransportSystem ForkForSimulation(ConstructionWorld world) => new(this, world);

    private TransportSystem(TransportSystem source, ConstructionWorld world, bool routesOnly = false)
    {
        _world = world;
        _ruleset = source._ruleset;
        _clockOriginSeconds = source._clockOriginSeconds;
        _ticksPerDay = source._ticksPerDay;
        CurrentTick = source.CurrentTick;
        TrafficWork = source.TrafficWork;
        _topologyVersion = source._topologyVersion;
        _observedWorldVersion = source._observedWorldVersion;
        _routeWorldVersion = source._routeWorldVersion;
        _abandoned = source._abandoned;
        _occupiedCarTicks = source._occupiedCarTicks;
        _availableSeatTicks = source._availableSeatTicks;
        if (routesOnly)
        {
            // Borrowed only during a read phase. No car, bank or stair can
            // change before all the route readers have returned.
            _banks = source._banks;
            _stairs = source._stairs;
        }
        else
        {
            _waitSamples = new(source._waitSamples);
            _stairs.AddRange(source._stairs);
            foreach (var (id, bank) in source._banks) _banks.Add(id, new Bank(bank));
            foreach (var (id, journey) in source._journeys) _journeys.Add(id, journey.Fork());
        }

        _routes = source._routes.ToImmutable().ToBuilder();
        _lobbyWalkways = new(source._lobbyWalkways);
        _walkwayVersion = source._walkwayVersion;
        _skyDecks = new(source._skyDecks);
        _skyPorts = new(source._skyPorts);
        _skyVersion = source._skyVersion;
        // Placement preview and demolition access caches are lazy, not tick inputs.
    }

    public CommandResult ValidateBank(BankDefinition definition, int? replacingId = null)
    {
        if (definition is null || definition.Id <= 0 || definition.X < 0 || definition.X >= _world.SiteWidth)
            return Fail("A bank needs a positive ID and a shaft inside the building.");
        if (definition.MinFloor < ConstructionWorld.MinFloor || definition.MaxFloor > ConstructionWorld.MaxFloor
            || definition.MinFloor >= definition.MaxFloor) return Fail("A shaft must span at least two supported floors.");
        var large = HighCapacityLift.Find(definition.TypeId);
        if (definition.CarsPerShaft is < 1 or > MaxCarsPerShaft || large == null && definition.CarsPerShaft != 1)
            return Fail("Choose between one and eight cars per high-capacity shaft.");
        if (definition.LegacyCarCents < 0 || large != null && definition.LegacyCarCents != 0)
            return Fail("Invalid elevator car price.");
        int required = large != null || definition.TypeId == "express" ? 3 : definition.ServiceOnly ? 2 : 1;
        bool retained = replacingId is int oldId && _banks.TryGetValue(oldId, out var existing)
            && definition.TypeId == existing.Definition.TypeId && definition.MinFloor >= existing.Definition.MinFloor
            && definition.MaxFloor <= existing.Definition.MaxFloor && definition.X == existing.Definition.X;
        if (!retained && CheckPermit?.Invoke(required, definition.MinFloor, definition.MaxFloor) is { } issue)
            return Fail(issue);
        if (large != null && LargeEquipmentIssue(definition, large) is { } mismatch) return mismatch;
        if (definition.Capacity is < 1 or > 256 || definition.TravelTicksPerFloor is < 1 or > 120
            || definition.DoorTicks is < 1 or > 120) return Fail("Invalid elevator capacity or timing.");
        if (definition.Stops is not { Length: >= 2 } || definition.Stops.Distinct().Count() != definition.Stops.Length
            || definition.Stops.Any(s => s < definition.MinFloor || s > definition.MaxFloor))
            return Fail("Select at least two unique stops within the shaft.");
        if (large == null && definition.TypeId is not ("local" or "express" or "service" or "deluxe")
            || definition.TypeId == "service" && !definition.ServiceOnly || definition.TypeId == "express" && definition.ServiceOnly)
            return Fail("Elevator type must be local, express, or service with a matching access policy.");
        var landings = LandingsFor(definition);
        if (landings.Length < 2 || landings.Distinct().Count() != landings.Length
            || landings.Any(floor => floor < definition.MinFloor || floor > definition.MaxFloor)
            || definition.Stops.Any(stop => !landings.Contains(stop)))
            return Fail("Enabled stops must be existing landing opportunities within the physical extent.");
        if (_banks.ContainsKey(definition.Id) && replacingId != definition.Id) return Fail("Bank ID already exists.");
        var shafts = ShaftDefinitions(definition);
        if (shafts.Length > _world.SiteWidth || shafts.Any(s => s == null || s.Id <= 0 || s.X < 0 || s.X >= _world.SiteWidth)
            || shafts.Select(s => s.Id).Distinct().Count() != shafts.Length)
            return Fail("Each coordinated car needs a unique positive lane ID; ID 1 is the primary car. Cars may share one installation bay.");
        if (shafts.GroupBy(s => s.X).Any(g => g.Count() > MaxCarsPerShaft))
            return Fail("A shaft supports at most eight cars.");
        var physicalXs = shafts.Select(lane => lane.X).Distinct().Order().ToArray();
        var width = LaneWidth(definition);
        if (physicalXs.Zip(physicalXs.Skip(1)).Any(pair => pair.Second - pair.First < width))
            return Fail("Distinct physical shaft footprints may not partially overlap; use the same X for compact car lanes.");
        var footprint = FootprintsFor(definition);
        var support = ValidateSupport(footprint, _ruleset.PlacementFor(Family(definition)).AllowsRooms, shaft: true);
        if (!support.Success) return support;
        foreach (var other in _banks.Values.Where(bank => bank.Definition.Id != replacingId))
        {
            if (PlacementConflict(footprint, FootprintsFor(other.Definition), "another elevator") is { } conflict) return conflict;
        }
        foreach (var stair in _stairs)
            if (PlacementConflict(footprint, FootprintsFor(stair), "a stair or escalator") is { } conflict) return conflict;
        return Ok("Elevator bank is valid.");
    }

    public CommandResult InstallBank(BankDefinition definition, long costMinor = 0)
    {
        var valid = ValidateInstallBank(definition, costMinor);
        if (!valid.Success) return valid;
        var payment = Charge(valid.CostMinor, HighCapacityLift.Find(definition.TypeId) is { } large
            ? $"Installed {large.Name} bank #{definition.Id} with {(definition.AdditionalShafts?.Length ?? 0) + 1} shaft(s) and {definition.CarsPerShaft} car(s) per shaft."
            : "Installed elevator bank.");
        if (!payment.Success) return payment;
        var copied = Clone(WithElevatorTiming(definition));
        _banks.Add(copied.Id, new Bank(copied));
        Changed();
        return new CommandResult(true, "Elevator bank installed.", valid.CostMinor, definition.Id);
    }

    public CommandResult PreviewBankConfiguration(BankDefinition definition) =>
        ChangeBankConfiguration(definition, commit: false);

    public CommandResult ConfigureBank(BankDefinition definition) =>
        ChangeBankConfiguration(definition, commit: true);

    private CommandResult ChangeBankConfiguration(BankDefinition definition, bool commit)
    {
        if (definition is null) return Fail("An elevator definition is required.");
        if (!_banks.TryGetValue(definition.Id, out var bank)) return Fail("Bank does not exist.");
        var installed = bank.Definition;
        if (HighCapacityLift.IsLarge(installed.TypeId) || HighCapacityLift.IsLarge(definition.TypeId))
        {
            if (definition.TypeId != installed.TypeId || definition.Capacity != installed.Capacity
                || definition.TravelTicksPerFloor != installed.TravelTicksPerFloor || definition.DoorTicks != installed.DoorTicks
                || definition.ServiceOnly != installed.ServiceOnly || definition.CarsPerShaft != installed.CarsPerShaft)
                return Fail("Keep the installed elevator model, equipment and access policy.");
            if (HasCustomStops(definition.Id))
                return Fail("Edit individual car routes and schedules in Elevator Management.");
            if (definition.Stops is not { Length: >= 2 }) return Fail("Choose at least two stops.");
            if (definition.Stops.Except(AvailableBankLandings(definition.Id)).Any())
                return Fail("Each bank stop needs a supported landing in every shaft.");
            // Preserve paid landings and open new doors at supported express bypasses.
            definition = definition with { Stops = definition.Stops.Order().ToArray(),
                Landings = LandingsFor(installed).Union(definition.Stops).Order().ToArray() };
        }
        var valid = ValidateBank(definition, definition.Id);
        if (!valid.Success) return valid;
        if (bank.Cars.Values.Any(car => car.Passengers.Count != 0 || car.State == CarState.Traveling))
            return Fail("Wait for every car in the bank to stop and unload before changing its configuration.");
        if (definition.X != bank.Definition.X || definition.MinFloor != bank.Definition.MinFloor
            || definition.MaxFloor != bank.Definition.MaxFloor || !ShaftDefinitions(definition).OrderBy(s => s.Id).SequenceEqual(ShaftDefinitions(bank.Definition).OrderBy(s => s.Id)))
            return Fail("Use Edit shaft extent for height changes and the car controls for fleet changes. The primary bay is fixed.");
        var topology = ValidateTopologyChange("Elevator configuration is valid."); if (!topology.Success) return topology;
        definition = definition with { LegacyCarCents = bank.Definition.LegacyCarCents };
        bool replaceStops = !bank.Definition.Stops.SequenceEqual(definition.Stops.Order());
        if (replaceStops && bank.Cars.Values.Any(c => c.StopSchedule != null || c.PendingStops != null))
            return Fail("Edit individual scheduled stops in Elevator Management first.");
        if (!replaceStops && bank.Cars.Values.Any(c => c.Stops.Except(LandingsFor(definition)).Any()))
            return Fail("A car serves a landing that would be removed.");
        if (!commit) return topology;
        bank.Definition = Clone(definition);
        if (replaceStops)
            foreach (var car in bank.Cars.Values)
            {
                if (car.Stops.Except(bank.Definition.Stops).Any())
                    ReleaseCarCalls(bank, car, bank.Definition.Stops);
                car.Stops = bank.Definition.Stops;
                car.StandbySchedule = car.StandbySchedule?.RetainStops(car.Stops);
                if (car.StandbyFloor is int standby && !car.Stops.Contains(standby)) car.StandbyFloor = null;
            }
        Changed();
        return Ok("Elevator stops and service policy updated.");
    }

    public CommandResult RemoveBank(int bankId, bool recover = false)
    {
        var valid = ValidateRemoveBank(bankId, recover); if (!valid.Success) return valid;
        var bank = _banks[bankId];
        foreach (var car in bank.Cars.Values) Evacuate(bank, car);
        _banks.Remove(bankId);
        Changed();
        return Ok("Elevator bank removed; affected passengers will find another route.");
    }

    public CommandResult BuildStair(int lowerFloor, int x, long costMinor = 0)
        => BuildVerticalConnection(lowerFloor, x, 0, costMinor);

    public CommandResult BuildEscalator(int lowerFloor, int x, int direction, long costMinor = 0)
        => direction is not (-1 or 1) ? Fail("An escalator direction must be +1 (up) or -1 (down).")
            : BuildVerticalConnection(lowerFloor, x, direction, costMinor);

    private CommandResult BuildVerticalConnection(int lowerFloor, int x, int direction, long costMinor)
    {
        var valid = ValidateVerticalConnection(new(lowerFloor, x, direction), costMinor);
        if (!valid.Success) return valid;
        var description = $"Built {ConnectionName(direction)}.";
        var payment = Charge(costMinor, description);
        if (!payment.Success) return payment;
        _stairs.Add(new StairDefinition(lowerFloor, x, direction));
        Changed();
        return new CommandResult(true, description, costMinor);
    }

    private static string ConnectionName(int direction) => direction == 0 ? "staircase" : "two-way escalator";

    public CommandResult RemoveStair(int lowerFloor, int x)
    {
        var valid = ValidateRemoveStair(lowerFloor, x); if (!valid.Success) return valid;
        var stair = _stairs.Single(s => s.LowerFloor == lowerFloor && s.X == x);
        _stairs.Remove(stair);
        Changed();
        return Ok(stair.Direction == 0 ? "Staircase removed." : "Escalator removed.");
    }

    public bool Occupies(int x, int floor) => _banks.Values.Any(b => BankOccupies(b, x, floor))
        || _stairs.Any(s => (floor == s.LowerFloor || floor == s.LowerFloor + 1)
            && x >= s.X && x < s.X + ConnectionWidth(s));

    public bool CanReach(int fromFloor, int fromX, int toFloor, int toX, bool service = false)
        => CanReach(fromFloor, fromX, toFloor, toX, service ? TransportActivity.MaintenanceDuty : TransportActivity.Public);

    public bool CanReach(int fromFloor, int fromX, int toFloor, int toX, TransportActivity activity)
    {
        return Enum.IsDefined(activity) && EndpointsValid(fromFloor, fromX, toFloor, toX)
            && FindRoute(fromFloor, fromX, toFloor, toX, activity) is not null;
    }

    public RouteDiagnostic DiagnoseRoute(int fromFloor, int fromX, int toFloor, int toX, bool service = false)
        => DiagnoseRoute(fromFloor, fromX, toFloor, toX, service ? TransportActivity.MaintenanceDuty : TransportActivity.Public);

    public RouteDiagnostic DiagnoseRoute(int fromFloor, int fromX, int toFloor, int toX, TransportActivity activity)
    {
        if (!Enum.IsDefined(activity)) return new(RouteStatus.AccessDenied, "The journey activity is unknown.", []);
        if (FindRoute(fromFloor, fromX, toFloor, toX, activity) is { } route)
            return new(RouteStatus.Reachable, "A permitted operational route is connected; actual queues and capacity still apply.", route.ToArray());
        if (FindRoute(fromFloor, fromX, toFloor, toX, activity, ignoreAvailability: true) != null)
            return new(RouteStatus.TemporarilyUnavailable, "The permitted route requires a bank whose cars are currently unavailable.", []);
        if (FindRoute(fromFloor, fromX, toFloor, toX, activity, ignoreAvailability: true, ignorePermissions: true) != null)
            return new(RouteStatus.AccessDenied, "A physical route exists, but its transport does not permit this journey activity.", []);
        return new(RouteStatus.Disconnected, "No connected route joins these endpoints through the configured stops and supported corridors.", []);
    }

    public bool CanTravelStepFree(int startFloor, int startX, int targetFloor, int targetX)
        => FindRoute(startFloor, startX, targetFloor, targetX, TransportActivity.Public, stepFree: true) != null;

    public CommandResult RequestJourney(long personId, int fromFloor, int fromX, int toFloor, int toX,
        bool service = false, int patienceTicks = 300, bool stepFree = false)
        => RequestJourney(personId, fromFloor, fromX, toFloor, toX,
            service ? TransportActivity.MaintenanceDuty : TransportActivity.Public, patienceTicks, stepFree);

    public CommandResult RequestJourney(long personId, int fromFloor, int fromX, int toFloor, int toX,
        TransportActivity activity, int patienceTicks = 300, bool stepFree = false)
    {
        if (personId <= 0 || patienceTicks is < 1 or > 86400 || !Enum.IsDefined(activity)) return Fail("Invalid person ID, activity, or patience.");
        if (!EndpointsValid(fromFloor, fromX, toFloor, toX)) return Fail("Both journey endpoints need a supported floor bay.");
        if (_journeys.TryGetValue(personId, out var previous) && previous.State is not (JourneyState.Arrived or JourneyState.Abandoned or JourneyState.Unreachable))
            return Fail("This person already owns an active journey.");
        ObserveWorld();
        var journey = new Journey(personId, fromFloor, fromX, toFloor, toX, activity, patienceTicks) { StepFree = stepFree };
        _journeys[personId] = journey;
        JourneyStarted?.Invoke(personId, 0, 0);
        Replan(journey);
        ObserveOutcome(journey);
        return new CommandResult(true, journey.State == JourneyState.Unreachable ? "Destination is unreachable." : "Journey requested.", EntityId: personId);
    }

    public CommandResult CancelJourney(long personId)
    {
        if (!_journeys.TryGetValue(personId, out var journey)) return Fail("Journey does not exist.");
        if (journey.State is JourneyState.Arrived or JourneyState.Abandoned) return Ok("Journey already ended.");
        // A riding cancellation waits for a safe stop: immediate deletion would teleport a passenger.
        if (journey.State == JourneyState.Riding) return Fail("A riding passenger may cancel after reaching a floor.");
        if (journey.State == JourneyState.Walking && journey.CurrentLeg is { Kind: RouteKind.Stair })
            return Fail("A person on stairs or an escalator may cancel after reaching the next floor.");
        if (CrossingSkybridge(personId)) return Fail("A person on a skybridge may cancel after reaching the opposite landing.");
        if (journey.State == JourneyState.Walking && journey.CurrentLeg is { } walk)
            journey.X = walk.FromX + Math.Sign(walk.ToX - walk.FromX)
                * (Math.Abs(walk.ToX - walk.FromX) * (journey.LegDuration - journey.RemainingTicks) / journey.LegDuration);
        journey.State = JourneyState.Abandoned;
        journey.HeldAtVersion = null;
        journey.ResumedAtTick = null;
        journey.RejoiningQueue = false;
        ObserveOutcome(journey);
        journey.AssignedCarId = null;
        _abandoned++;
        TrafficObserved?.Invoke(TrafficEvent.Abandoned, journey.PersonId, journey.Floor, 0);
        return Ok("Journey cancelled.");
    }

    /// <summary>Removes finished journey history when its owner leaves the population.</summary>
    public CommandResult ForgetJourney(long personId)
    {
        if (!_journeys.TryGetValue(personId, out var journey)) return Ok("Journey already removed.");
        if (journey.State is JourneyState.Walking or JourneyState.Waiting or JourneyState.Riding)
            return Fail("Finish or cancel an active journey before removing it.");
        _journeys.Remove(personId);
        return Ok("Journey history removed.");
    }

    public CommandResult SetBankOutOfService(int bankId, bool outOfService)
    {
        if (!_banks.TryGetValue(bankId, out var bank)) return Fail("Bank does not exist.");
        if (!outOfService && bank.Maintenance.Faulted) return Fail("The maintenance crew must finish repairing this bank first.");
        if (bank.OutOfService == outOfService) return Ok("Service state already matches.");
        bank.OutOfService = outOfService;
        Changed();
        foreach (var car in bank.Cars.Values) ApplyCarAvailability(bank, car);
        if (!outOfService && bank.Cars.Values.Any(car => !IsUnavailable(bank, car))) ReleaseWaitingAssignments(bank);
        return Ok(outOfService ? "Bank disabled; moving car will unload safely at its next stop." : "Bank repaired and available.");
    }

    public void Step(long tick) => Step(tick, null);

    internal void Step(long tick, Action? applyPower)
    {
        if (tick != checked(CurrentTick + 1)) throw new ArgumentOutOfRangeException(nameof(tick), "Transport requires each logical second exactly once.");
        var previousPeriod = ActiveStandbyPeriod;
        CurrentTick = tick;
        var period = ActiveStandbyPeriod;
        ObserveWorld();
        // Newly enabled drives must be metered before they can accept a request.
        if (previousPeriod != period)
            foreach (var bank in _banks.Values)
            foreach (var car in bank.Cars.Values)
                if (car.ServiceSchedule != null && UpdateServiceHours(bank, car, period)) Changed();
        applyPower?.Invoke();
        // Resolve all changes before any route reader or hall-call scorer can see this tick.
        foreach (var bank in _banks.Values)
        foreach (var car in bank.Cars.Values)
        {
            if (car.StandbySchedule is { } standbyPlan) car.StandbyFloor = standbyPlan.For(period);
            bool switching = car.StopSchedule != null && previousPeriod != period ||
                car.Changing && car.State == CarState.Idle && !car.ScheduledOff;
            if (switching && ReconcileService(bank, car, car.PlannedStops(period))) Changed();
        }
        int calls = AdvanceJourneys();
        AssignHallCalls(calls);
        List<(Bank Bank, Car Car, bool TickAvailable)>? standby = null;
        foreach (var bank in _banks.Values)
        {
            foreach (var car in bank.Cars.Values)
            {
                bool idle = car.State == CarState.Idle;
                bool finishing = car.ScheduledOff && car.NeedsDrive;
                if (car.RejectingCalls) TickChangingCar(bank, car, period);
                else TickCar(bank, car);
                if (finishing && !car.NeedsDrive) Changed();
                if (car.NeedsDrive && !IsUnavailable(bank, car))
                {
                    if (!car.RejectingCalls && car.State == CarState.Idle && car.StandbyFloor is int home && home != car.Floor)
                        (standby ??= []).Add((bank, car, idle));
                    _occupiedCarTicks = checked(_occupiedCarTicks + car.Passengers.Count);
                    _availableSeatTicks = checked(_availableSeatTicks + bank.Definition.Capacity);
                }
            }
        }
        // Alighting in a later lane can create an unassigned transfer for an
        // earlier lane. Check those calls before sending any empty car home.
        if (standby != null)
            foreach (var (bank, car, tickAvailable) in standby) ReturnToStandby(bank, car, tickAvailable);
    }

    private void ReturnToStandby(Bank bank, Car car, bool tickAvailable)
    {
        if (car.Passengers.Count != 0 || car.StandbyFloor is not int home) return;
        foreach (var journey in AssignedOrWaiting(bank.Definition.Id))
        {
            if (journey.AssignedCarId == car.Id) return;
            if (journey.AssignedCarId == null && journey.CurrentLeg is { } leg
                && ServesHall(car, leg.FromX, leg.FromFloor, leg.ToFloor)) return;
        }

        // Commit just one segment, even on a legacy express car. A new call,
        // outage, or changed standby destination takes effect at that landing.
        while (car.Floor != home)
        {
            car.Direction = Math.Sign(home - car.Floor);
            int index = Array.BinarySearch(car.Stops, car.Floor);
            // Legacy bank-wide edits may have bypassed the parked floor.
            int next = index >= 0 ? index + car.Direction : car.Direction > 0 ? ~index : ~index - 1;
            car.TravelStartFloor = car.Floor;
            car.TargetFloor = car.Stops[next];
            car.Returning = true;
            Phase(car, CarState.Traveling, Math.Abs(car.TargetFloor - car.Floor) * bank.Definition.TravelTicksPerFloor);
            if (!tickAvailable || --car.Timer > 0) return;
            // A one-tick legacy segment can finish on the dispatch tick.
            tickAvailable = false;
            FinishSegment(bank, car);
            ParkCar(car, CarState.Idle);
        }
    }

    private void FinishSegment(Bank bank, Car car)
    {
        RecordLiftTravel(bank, Math.Abs(car.TargetFloor - car.TravelStartFloor));
        car.Floor = car.TargetFloor;
        car.Returning = false;
    }

    private static void ParkCar(Car car, CarState state)
    {
        car.TargetFloor = car.TravelStartFloor = car.Floor;
        car.Direction = 0;
        Phase(car, state, 0);
    }

    private void TickCar(Bank bank, Car car)
    {
        if (car.Timer > 0 && --car.Timer > 0) return;
        switch (car.State)
        {
            case CarState.Idle: Dispatch(bank, car); break;
            case CarState.Traveling:
                bool returning = car.Returning;
                FinishSegment(bank, car);
                if (IsUnavailable(bank, car)) { Evacuate(bank, car); ParkCar(car, CarState.OutOfService); }
                else if (returning) { ParkCar(car, CarState.Idle); Dispatch(bank, car); }
                else Phase(car, CarState.Opening, bank.Definition.DoorTicks);
                break;
            case CarState.Opening: Phase(car, CarState.Unloading, 1); break;
            case CarState.Unloading:
                UnloadRiders(car);
                Phase(car, CarState.Boarding, 1);
                break;
            case CarState.Boarding:
                BoardWaiting(bank, car);
                Phase(car, CarState.Closing, bank.Definition.DoorTicks);
                break;
            case CarState.Closing: car.State = CarState.Idle; Dispatch(bank, car); break;
            case CarState.OutOfService: break;
        }
    }

    private void UnloadRiders(Car car)
    {
        foreach (var id in car.Passengers.ToArray())
        {
            var journey = _journeys[id];
            if (journey.CurrentLeg!.ToFloor != car.Floor) continue;
            TrafficObserved?.Invoke(TrafficEvent.CompletedRide, id, journey.CurrentLeg.FromFloor, 0);
            car.Passengers.Remove(id);
            journey.Floor = car.Floor;
            journey.X = car.X;
            journey.LegIndex++;
            journey.AssignedCarId = null;
            journey.LegacyTraversalAdmission = false;
            journey.CompletedRides = checked(journey.CompletedRides + 1);
            if (journey.RouteVersion != _topologyVersion) Replan(journey); else BeginLeg(journey);
            ObserveOutcome(journey);
        }
    }

    private void BoardWaiting(Bank bank, Car car)
    {
        if (car.RejectingCalls) return;
        var queue = Waiting(bank.Definition.Id, car.Id).Where(j => j.Floor == car.Floor && j.X == car.X
            && CanEnterElevator(j, j.CurrentLeg!, bank))
            .OrderBy(j => j.WaitSinceTick).ThenBy(j => j.PersonId).ToArray();
        // Recheck oldest-call ownership after alighting. A continuous stream at terminal
        // floors must not refill an empty car forever while an older intermediate call waits.
        if (car.Passengers.Count == 0 && Waiting(bank.Definition.Id, car.Id)
            .OrderBy(j => j.WaitSinceTick).ThenBy(j => j.PersonId).FirstOrDefault() is { } oldest
            && oldest.Floor != car.Floor) queue = [];
        if (car.Passengers.Count == 0 && queue.Length > 0)
            car.Direction = Math.Sign(queue[0].CurrentLeg!.ToFloor - car.Floor);
        foreach (var journey in queue)
        {
            if (car.Passengers.Count >= bank.Definition.Capacity) break;
            if (Math.Sign(journey.CurrentLeg!.ToFloor - car.Floor) != car.Direction) continue;
            var wait = checked((int)(CurrentTick - journey.WaitSinceTick));
            journey.TotalWaitTicks += wait;
            _waitSamples.Enqueue(wait);
            TrafficObserved?.Invoke(TrafficEvent.Boarded, journey.PersonId, journey.Floor, wait);
            if (_waitSamples.Count > 2048) _waitSamples.Dequeue();
            journey.State = JourneyState.Riding;
            journey.ResumedAtTick = null;
            car.Passengers.Add(journey.PersonId);
        }
    }

    private void Dispatch(Bank bank, Car car)
    {
        if (IsUnavailable(bank, car)) { car.State = CarState.OutOfService; return; }
        int target;
        if (car.Passengers.Count != 0)
        {
            target = car.Passengers.Select(id => _journeys[id].CurrentLeg!.ToFloor)
                .OrderBy(f => Math.Abs(f - car.Floor)).ThenBy(f => f).First();
            car.Direction = Math.Sign(target - car.Floor);
            if (car.Passengers.Count < bank.Definition.Capacity)
            {
                var pickup = Waiting(bank.Definition.Id, car.Id).Where(j => j.Floor != car.Floor
                    && Math.Sign(j.Floor - car.Floor) == car.Direction && Math.Abs(j.Floor - car.Floor) < Math.Abs(target - car.Floor)
                    && Math.Sign(j.CurrentLeg!.ToFloor - j.Floor) == car.Direction)
                    .OrderBy(j => Math.Abs(j.Floor - car.Floor)).ThenBy(j => j.PersonId).FirstOrDefault();
                if (pickup is not null) target = pickup.Floor;
            }
        }
        else
        {
            var oldest = AssignedOrWaiting(bank.Definition.Id).Where(j => j.AssignedCarId == car.Id)
                .OrderBy(j => j.WaitSinceTick).ThenBy(j => j.PersonId).FirstOrDefault();
            if (oldest is null) { car.Direction = 0; return; }
            target = oldest.Floor;
            car.Direction = target == car.Floor ? Math.Sign(HallJourneyLeg(oldest)!.ToFloor - car.Floor) : Math.Sign(target - car.Floor);
            if (target == car.Floor && oldest.State != JourneyState.Waiting) return;
        }
        car.TargetFloor = target;
        if (target == car.Floor) Phase(car, CarState.Opening, bank.Definition.DoorTicks);
        else
        {
            car.TravelStartFloor = car.Floor;
            Phase(car, CarState.Traveling, Math.Abs(target - car.Floor) * bank.Definition.TravelTicksPerFloor);
        }
    }

    private void Evacuate(Bank bank, Car car)
    {
        foreach (var id in car.Passengers.ToArray())
        {
            var journey = _journeys[id];
            journey.Floor = car.Floor;
            journey.X = car.X;
            journey.State = JourneyState.Unreachable;
            ObserveOutcome(journey);
            journey.AssignedCarId = null;
            journey.LegacyTraversalAdmission = false;
            journey.RouteVersion = -1;
        }
        car.Passengers.Clear();
    }

    private bool CanWaitForService(Journey journey, RouteLeg hall) =>
        _banks.TryGetValue(hall.BankId, out var bank) && Allows(journey.Activity, bank)
        && hall.FromX == journey.X && hall.FromFloor == journey.Floor
        && EndpointsValid(journey.Floor, journey.X, journey.DestinationFloor, journey.DestinationX)
        && !ClosedSkyLanding(hall.FromFloor, hall.FromX) && !ClosedSkyLanding(hall.ToFloor, hall.ToX)
        && bank.Cars.Values.Any(c => c.X == hall.FromX && !IsUnavailable(bank, c)
            // A timetable or an individual route may withdraw an existing
            // call. Rebuilding the bank itself invalidates the old route.
            && (c.RejectingCalls || c.StopSchedule != null || !c.Stops.AsSpan().SequenceEqual(bank.Definition.Stops)))
        && !HasServingCar(bank, hall.FromX, hall.FromFloor, hall.ToFloor);

    private void Replan(Journey journey)
    {
        var previousWait = journey.State == JourneyState.Waiting || journey.RejoiningQueue ? journey.WaitSinceTick : -1;
        var previousLeg = journey.RejoiningQueue
            ? journey.Route.Skip(journey.LegIndex).FirstOrDefault(l => l.Kind != RouteKind.Walk)
            : journey.State == JourneyState.Waiting ? journey.CurrentLeg : null;
        // Keep priority tied to the original request. After a scheduled closure,
        // allow a fresh pickup window so the call cannot time out on reopening.
        long? resumed = journey.HeldAtVersion.HasValue ? CurrentTick : journey.ResumedAtTick;
        journey.HeldAtVersion = null;
        journey.ResumedAtTick = null;
        journey.RejoiningQueue = false;
        if (LeaveClosedSkyLobby(journey))
        {
            if (previousWait >= 0) journey.TotalWaitTicks += checked((int)(CurrentTick - previousWait));
            return;
        }
        // Keep a still-valid hall assignment and its original queue age across unrelated
        // construction. Only the onward route is refreshed, so inspection or congestion
        // cannot send a waiting person oscillating between shafts.
        if (journey.State == JourneyState.Waiting && previousLeg is { Kind: RouteKind.Elevator } queuedLeg
            && _banks.TryGetValue(queuedLeg.BankId, out var queuedBank)
            && CanEnterElevator(journey, queuedLeg, queuedBank)
            && FindRoute(queuedLeg.ToFloor, queuedLeg.ToX, journey.DestinationFloor, journey.DestinationX, journey.Activity, stepFree: journey.StepFree) is { } onward)
        {
            if (journey.AssignedCarId is { } assigned && (!queuedBank.Cars.TryGetValue(assigned, out var queuedCar)
                || queuedCar.RejectingCalls || IsUnavailable(queuedBank, queuedCar) || queuedCar.X != queuedLeg.FromX
                || !ServesHall(queuedCar, queuedLeg.FromX, queuedLeg.FromFloor, queuedLeg.ToFloor)))
            { journey.AssignedCarId = null; queuedLeg = queuedLeg with { CarId = 0 }; }
            journey.ResumedAtTick = resumed;
            journey.Route = [queuedLeg, .. onward]; journey.LegIndex = 0; journey.RouteVersion = _topologyVersion;
            return;
        }
        journey.AssignedCarId = null;
        var route = FindRoute(journey.Floor, journey.X, journey.DestinationFloor, journey.DestinationX, journey.Activity, stepFree: journey.StepFree);
        if (route == null && previousWait >= 0 && journey.CurrentLeg is { Kind: RouteKind.Elevator } hall
            && journey.RouteVersion < _topologyVersion && CanWaitForService(journey, hall))
        {
            // Keep the old trip as a request only. An unavailable route is never
            // offered to dispatch. Retry once when the network next changes.
            journey.Route = journey.Route.SetItem(journey.LegIndex, hall with { CarId = 0 });
            journey.State = JourneyState.Waiting;
            journey.RemainingTicks = 0;
            journey.HeldAtVersion = _topologyVersion;
            return;
        }
        journey.Route = route == null ? [] : [.. route];
        journey.LegIndex = 0;
        journey.RouteVersion = _topologyVersion;
        if (route is null)
        {
            if (previousWait >= 0) journey.TotalWaitTicks += checked((int)(CurrentTick - previousWait));
            journey.State = JourneyState.Unreachable;
            return;
        }
        BeginLeg(journey);
        if (previousWait >= 0)
        {
            // A replacement may be a short walk along the same hall. Preserve the
            // original request until boarding, without counting the old wait twice.
            var replacement = journey.Route.Skip(journey.LegIndex).FirstOrDefault(l => l.Kind != RouteKind.Walk);
            if (previousLeg != null && replacement is { Kind: RouteKind.Elevator } &&
                replacement.FromFloor == previousLeg.FromFloor && replacement.ToFloor == previousLeg.ToFloor)
            {
                journey.WaitSinceTick = previousWait;
                journey.ResumedAtTick = resumed;
                journey.RejoiningQueue = journey.State == JourneyState.Walking;
            }
            else journey.TotalWaitTicks += checked((int)(CurrentTick - previousWait));
        }
    }

    private void BeginLeg(Journey journey)
    {
        if (journey.LegIndex >= journey.Route.Length) { journey.State = JourneyState.Arrived; journey.AssignedCarId = null; return; }
        var leg = journey.CurrentLeg!;
        if (leg.Kind == RouteKind.Walk && !CanWalk(leg)
            || leg.Kind == RouteKind.Elevator && (!_banks.TryGetValue(leg.BankId, out var bank) || !CanEnterElevator(journey, leg, bank))
            || leg.Kind == RouteKind.Stair && (ConnectionFor(leg) is not { } connection || connection.PowerLost || !Allows(journey.Activity, connection)))
        {
            Replan(journey);
            return;
        }
        if (leg.Kind == RouteKind.Elevator)
        {
            journey.State = JourneyState.Waiting;
            if (journey.AssignedCarId == null && !journey.RejoiningQueue) journey.WaitSinceTick = CurrentTick;
            journey.RejoiningQueue = false;
            journey.RemainingTicks = 0;
        }
        else
        {
            journey.State = JourneyState.Walking;
            journey.RemainingTicks = leg.Kind == RouteKind.Stair ? ConnectionTravelTicks(ConnectionFor(leg)!)
                : Math.Max(1, Math.Abs(leg.ToX - leg.FromX) * _ruleset.WalkTicksPerBay);
            journey.LegDuration = journey.RemainingTicks;
        }
    }

    // Quotes use the same path and expected waits as the public route planner.
    public int? PublicTripSeconds(int fromFloor, int fromX, int toFloor, int toX)
    {
        var route = FindRoute(fromFloor, fromX, toFloor, toX, TransportActivity.Public);
        return route?.Sum(leg => leg.Kind switch
        {
            RouteKind.Walk => Math.Abs(leg.ToX - leg.FromX) * _ruleset.WalkTicksPerBay,
            RouteKind.Stair => ConnectionTravelTicks(ConnectionFor(leg)!),
            _ => RideCost(_banks[leg.BankId], leg.FromX, leg.FromFloor, leg.ToFloor)!.Value
        });
    }

    private RouteLeg[]? FindRoute(int fromFloor, int fromX, int toFloor, int toX, TransportActivity activity,
        bool ignoreAvailability = false, bool ignorePermissions = false, bool stepFree = false)
    {
        // Inspection uses current construction without advancing the serialized simulation
        // topology. Only this derived cache may change until a command or Step observes it.
        if (_routeWorldVersion != _world.TopologyVersion)
        {
            _routeWorldVersion = _world.TopologyVersion;
            _routes.Clear();
        }
        var key = (fromFloor, fromX, toFloor, toX, activity, ignoreAvailability, ignorePermissions, stepFree);
        if (_routes.TryGetValue(key, out var cached)) return cached;
        if (!EndpointsValid(fromFloor, fromX, toFloor, toX)) return null;
        var start = (Floor: fromFloor, X: fromX);
        var goal = (Floor: toFloor, X: toX);
        var previous = SearchRoutes(start, goal, activity, ignoreAvailability, ignorePermissions, stepFree: stepFree);
        RouteLeg[]? result = null;
        if (start == goal || previous.ContainsKey(goal))
        {
            var path = new List<RouteLeg>();
            var current = goal;
            while (current != start) { var leg = previous[current]; path.Add(leg); current = (leg.FromFloor, leg.FromX); }
            path.Reverse();
            result = path.ToArray();
        }
        // Topology changes clear this bounded cache; endpoint combinations never grow without limit.
        if (_routes.Count >= 32_768) _routes.Clear();
        _routes[key] = result;
        return result;
    }

    // A preview can cross hundreds of potential stops. Explore from the lobby once, using
    // the same edges as a passenger, then look up only the accessible horizontal spans.
    private (int Floor, int X, TransportActivity Activity, int Structure, int Transport)? _accessKey;
    private readonly Dictionary<int, BigInteger> _reachableBays = [];
    public bool CanAccessAny(int fromFloor, int fromX, int targetX, IEnumerable<int> targetFloors, TransportActivity activity)
    {
        if (!Enum.IsDefined(activity) || !CanStand(fromFloor, fromX) || targetX < 0 || targetX >= _world.SiteWidth)
            return false;
        var key = (fromFloor, fromX, activity, _world.TopologyVersion, _topologyVersion);
        if (_accessKey != key)
        {
            _reachableBays.Clear();
            var routes = SearchRoutes((fromFloor, fromX), null, activity, false, false);
            foreach (var (floor, x) in routes.Keys.Append((fromFloor, fromX)))
            {
                if ((_reachableBays.GetValueOrDefault(floor) & (BigInteger.One << x)) != 0) continue;
                foreach (var (first, end) in ConstructionWorld.Runs(WalkableMask(floor)))
                    if (first <= x && x < end)
                        _reachableBays[floor] = _reachableBays.GetValueOrDefault(floor) | ConstructionWorld.SpanMask(first, end);
            }
            _accessKey = key;
        }
        var target = BigInteger.One << targetX;
        return targetFloors.Any(f => (_reachableBays.GetValueOrDefault(f) & target) != 0);
    }

    private Dictionary<(int Floor, int X), RouteLeg> SearchRoutes((int Floor, int X) start, (int Floor, int X)? goal,
        TransportActivity activity, bool ignoreAvailability, bool ignorePermissions,
        int excludedBankId = 0, StairDefinition? excludedConnection = null, bool stepFree = false)
    {
        var points = new HashSet<(int Floor, int X)> { start };
        if (goal.HasValue) points.Add(goal.Value);
        RefreshSkyPorts();
        foreach (var port in _skyPorts.Keys) points.Add(port);
        var usable = _banks.Values.Where(b => b.Definition.Id != excludedBankId
            && (ignoreAvailability || b.Cars.Values.Any(car => !car.RejectingCalls && !IsUnavailable(b, car)))
            && (ignorePermissions || Allows(activity, b))).ToArray();
        var halls = usable.SelectMany(bank =>
        {
            var stops = BankStops(bank);
            return HallBays(bank, stops).Select(x => (Bank: bank, X: x, Stops: stops));
        }).ToArray();
        var connections = _stairs.Where(s => !stepFree && s != excludedConnection && StairOpen(s, ignoreAvailability)
            && (ignorePermissions || Allows(activity, s))).ToArray();
        foreach (var hall in halls) foreach (var floor in hall.Stops) points.Add((floor, hall.X));
        foreach (var stair in connections) { points.Add((stair.LowerFloor, stair.X)); points.Add((stair.LowerFloor + 1, stair.X)); }
        var byFloor = points.GroupBy(p => p.Floor).ToDictionary(g => g.Key, g => g.OrderBy(p => p.X).ToArray());
        var distance = new Dictionary<(int Floor, int X), int> { [start] = 0 };
        var previous = new Dictionary<(int Floor, int X), RouteLeg>();
        var pending = new PriorityQueue<(int Floor, int X), (int Cost, int Floor, int X)>();
        pending.Enqueue(start, (0, start.Floor, start.X));
        while (pending.TryDequeue(out var here, out var priority))
        {
            if (priority.Cost != distance[here]) continue;
            if (here == goal) break;
            if (_skyPorts.TryGetValue(here, out int opposite))
                Relax(new RouteLeg(RouteKind.Walk, here.Floor, here.X, here.Floor, opposite),
                    Math.Abs(opposite - here.X) * _ruleset.WalkTicksPerBay);
            foreach (var point in byFloor[here.Floor])
                if (point != here && HasCorridor(here.Floor, here.X, point.X, excludedConnection))
                    Relax(new RouteLeg(RouteKind.Walk, here.Floor, here.X, point.Floor, point.X), Math.Abs(point.X - here.X) * _ruleset.WalkTicksPerBay);
            foreach (var stair in connections.Where(s => s.X == here.X && (s.LowerFloor == here.Floor || s.LowerFloor + 1 == here.Floor)
                && _ruleset.CanTraverse(s, here.Floor == s.LowerFloor ? 1 : -1)))
                Relax(new RouteLeg(RouteKind.Stair, here.Floor, here.X,
                    here.Floor == stair.LowerFloor ? here.Floor + 1 : here.Floor - 1, here.X), ConnectionTravelTicks(stair));
            foreach (var (bank, _, stops) in halls.Where(h => h.X == here.X && Array.BinarySearch(h.Stops, here.Floor) >= 0))
                foreach (var floor in stops)
                    if (floor != here.Floor && RideCost(bank, here.X, here.Floor, floor, ignoreAvailability) is int cost)
                        Relax(new RouteLeg(RouteKind.Elevator, here.Floor, here.X, floor, here.X, bank.Definition.Id), cost);

            void Relax(RouteLeg leg, int cost)
            {
                var there = (Floor: leg.ToFloor, X: leg.ToX);
                var candidate = distance[here] + cost;
                if (distance.TryGetValue(there, out var old) && old <= candidate) return;
                distance[there] = candidate;
                previous[there] = leg;
                pending.Enqueue(there, (candidate, there.Floor, there.X));
            }
        }
        return previous;
    }

    // The room index needs only a physical walking surface, never a cloned remaining route.
    internal bool TryGetCorridorBay(long personId, out (int Floor, int Bay) bay)
    {
        bay = default;
        if (!_journeys.TryGetValue(personId, out var journey)
            || journey.State is not (JourneyState.Walking or JourneyState.Waiting)) return false;
        var (floor, x) = FootPosition(journey);
        if (floor != journey.Floor) return false;
        bay = (journey.Floor, (int)(x + .5));
        return true;
    }

    private static (double Floor, double X) FootPosition(Journey journey)
    {
        double floor = journey.Floor, x = journey.X;
        if (journey.State == JourneyState.Walking && journey.CurrentLeg is { } walk)
        {
            var progress = 1d - (double)journey.RemainingTicks / Math.Max(1, journey.LegDuration);
            floor += (walk.ToFloor - walk.FromFloor) * progress;
            x += (walk.ToX - walk.FromX) * progress;
        }
        return (floor, x);
    }

    private JourneyView View(Journey journey)
    {
        var (floor, x) = FootPosition(journey);
        int? bankId = null;
        if (journey.State == JourneyState.Riding && journey.CurrentLeg is { } ride && _banks.TryGetValue(ride.BankId, out var bank)
            && journey.AssignedCarId is { } carId && bank.Cars.TryGetValue(carId, out var car))
        { floor = DrawFloor(car); x = car.X; bankId = ride.BankId; }
        if (journey.State == JourneyState.Waiting || journey.AssignedCarId != null && journey.State == JourneyState.Walking) bankId = HallJourneyLeg(journey)?.BankId;
        var queuedOrRiding = journey.State is JourneyState.Waiting or JourneyState.Riding;
        return new JourneyView(journey.PersonId, journey.State, journey.Floor, floor, x,
            journey.DestinationFloor, journey.DestinationX, bankId,
            journey.State == JourneyState.Waiting ? journey.WaitSinceTick : 0, journey.TotalWaitTicks, journey.Service,
            queuedOrRiding ? journey.CurrentLeg?.ToFloor : null, journey.PatienceTicks, journey.AssignedCarId,
            Math.Max(0, journey.CompletedRides - 1), journey.Route.Skip(journey.LegIndex).ToArray(), journey.Activity, journey.LegacyTraversalAdmission);
    }

    private IEnumerable<Journey> Waiting(int bankId, int? carId = null) => _journeys.Values.Where(j => j.State == JourneyState.Waiting
        && j.CurrentLeg?.BankId == bankId && (!carId.HasValue || j.AssignedCarId == carId));
    private bool EndpointsValid(int ff, int fx, int tf, int tx) => CanStand(ff, fx) && CanStand(tf, tx);
    private bool CanStand(int floor, int x) => (uint)x < _world.SiteWidth && ((WalkableMask(floor) >> x) & 1) != 0;

    // Lobby landings are a removable walking surface. They never enter the
    // construction ledger or make the rest of the open hall walkable.
    private readonly Dictionary<int, BigInteger> _lobbyWalkways = [];
    private (int Structure, int Transport, int Stairs, StairDefinition? Excluded) _walkwayVersion;
    private BigInteger WalkableMask(int floor, StairDefinition? excluded = null)
    {
        var version = (_world.TopologyVersion, _topologyVersion, _stairs.Count, excluded);
        if (_walkwayVersion != version)
        {
            _walkwayVersion = version;
            _lobbyWalkways.Clear();
        }
        if (_lobbyWalkways.TryGetValue(floor, out var cached)) return cached;
        var slabs = _world.FloorMask(floor) & ~_world.SuiteVoidMask(floor) & ~_world.SkyBlockedMask(floor);
        var lobby = _world.LobbyVoidMask(floor) & ~_world.SkyClosedMask(floor);
        if (!lobby.IsZero)
            foreach (var stair in _stairs)
                if (!stair.LegacyNarrow && stair != excluded && (floor == stair.LowerFloor || floor == stair.LowerFloor + 1))
                    slabs |= lobby & ConstructionWorld.SpanMask(stair.X, stair.X + ConnectionWidth(stair));
        _lobbyWalkways[floor] = slabs;
        return slabs;
    }

    private bool HasCorridor(int floor, int firstX, int secondX, StairDefinition? excluded = null)
    {
        var needed = ConstructionWorld.SpanMask(Math.Min(firstX, secondX), Math.Max(firstX, secondX) + 1);
        return !needed.IsZero && (WalkableMask(floor, excluded) & needed) == needed;
    }
    private bool HasRoom(int x, int floor) => _world.Rooms.Any(r => x >= r.X && x < r.X + _world.RoomWidth(r)
        && floor >= r.Floor && floor < r.Floor + _world.RoomHeight(r));
    private CommandResult Charge(long cost, string description)
    {
        if (cost < 0) return Fail("Construction cost cannot be negative.");
        if (cost > 0 && cost > _world.CashMinor) return Fail("Insufficient construction funds.");
        return cost == 0 ? Ok(description)
            : _world.ApplyOperatingTransaction(-cost, CurrentTick, "Transport.Construction", null, description);
    }
    private void ObserveWorld() { if (_observedWorldVersion != _world.TopologyVersion) { _observedWorldVersion = _world.TopologyVersion; Changed(); } }
    private void Changed()
    {
        _topologyVersion = checked(_topologyVersion + 1);
        _routes.Clear();
        _scheduledNetworks = null;
    }
    private static void Phase(Car car, CarState state, int ticks) { car.State = state; car.Timer = ticks; car.Duration = ticks; }
    private static double DrawFloor(Car car) => car.State == CarState.Traveling
        ? car.TravelStartFloor + (car.TargetFloor - car.TravelStartFloor) * (1d - (double)car.Timer / car.Duration) : car.Floor;
    private BankDefinition Clone(BankDefinition bank) => bank with { Stops = bank.Stops.Order().ToArray(),
        AdditionalShafts = (bank.AdditionalShafts ?? []).OrderBy(s => s.Id).ToArray(), Landings = LandingsFor(bank).Order().ToArray(),
        TypeId = bank.ServiceOnly && bank.TypeId == "local" ? "service" : bank.TypeId };
    private static CommandResult Ok(string message) => new(true, message);
    private static CommandResult Fail(string message) => new(false, message);

    private sealed class Bank
    {
        public LiftMaintenance Maintenance = LiftMaintenance.New;
        public BankDefinition Definition;
        public bool OutOfService;
        public readonly SortedDictionary<int, Car> Cars = [];
        public Car Car => Cars.Values.First();

        public Bank(BankDefinition definition)
        {
            // Old compact elevators stored extra cars as coincident shaft records.
            // Normalize only those duplicates, retaining every original car handle.
            var groups = ShaftDefinitions(definition).OrderBy(s => s.Id).GroupBy(s => s.X).ToArray();
            Definition = definition with { CarsPerShaft = 1, AdditionalShafts = groups.Skip(1).Select(g => g.First()).ToArray() };
            foreach (var group in groups)
            {
                var shaft = group.First();
                int slot = 1;
                foreach (var old in group)
                    Cars.Add(old.Id, new Car(old.Id, shaft.X, definition.Stops[0], shaft.Id, slot++) { Stops = definition.Stops });
                for (; slot <= definition.CarsPerShaft; slot++)
                {
                    int id = HighCarHandle(shaft.Id, slot);
                    Cars.Add(id, new Car(id, shaft.X, definition.Stops[0], shaft.Id, slot) { Stops = definition.Stops });
                }
            }
        }

        public Bank(Bank source)
        {
            // Definitions are cloned at the public boundary and replaced as a
            // whole on edits. Stops and landing arrays are never written in place.
            Definition = source.Definition;
            OutOfService = source.OutOfService;
            Maintenance = source.Maintenance;
            foreach (var (id, car) in source.Cars) Cars.Add(id, new Car(car));
        }
    }
    private sealed class Car(int id, int x, int floor, int shaftId, int slot)
    {
        public readonly int Id = id, X = x, ShaftId = shaftId, Slot = slot;
        public bool OutOfService, PowerLost, Returning, Changing, Positioning;
        public StopSchedule? StopSchedule;
        public ServiceSchedule? ServiceSchedule;
        public int[]? PendingStops;
        public bool ScheduledOff;
        public bool RejectingCalls => Changing || ScheduledOff;
        public bool NeedsDrive => !ScheduledOff || Passengers.Count > 0 || State == CarState.Traveling;
        public int[] PlannedStops(StandbyPeriod period) => StopSchedule?.For(period) ?? PendingStops ?? Stops;
        public int[] Stops = [];
        public int? StandbyFloor;
        public StandbySchedule? StandbySchedule;
        public CarState State;
        public int Floor = floor, TargetFloor = floor, TravelStartFloor = floor, Direction, Timer, Duration;
        public readonly List<long> Passengers = [];

        public Car(Car source) : this(source.Id, source.X, source.Floor, source.ShaftId, source.Slot)
        {
            OutOfService = source.OutOfService;
            PowerLost = source.PowerLost;
            Stops = source.Stops;
            StopSchedule = source.StopSchedule;
            ServiceSchedule = source.ServiceSchedule;
            PendingStops = source.PendingStops;
            ScheduledOff = source.ScheduledOff;
            Changing = source.Changing;
            Positioning = source.Positioning;
            StandbyFloor = source.StandbyFloor;
            StandbySchedule = source.StandbySchedule;
            Returning = source.Returning;
            State = source.State;
            TargetFloor = source.TargetFloor;
            TravelStartFloor = source.TravelStartFloor;
            Direction = source.Direction;
            Timer = source.Timer;
            Duration = source.Duration;
            Passengers.AddRange(source.Passengers);
        }
    }
    private sealed class Journey(long personId, int floor, int x, int destinationFloor, int destinationX, TransportActivity activity, int patienceTicks)
    {
        public readonly long PersonId = personId;
        public readonly int DestinationFloor = destinationFloor, DestinationX = destinationX, PatienceTicks = patienceTicks;
        public bool StepFree { get; init; }
        public readonly TransportActivity Activity = activity;
        public bool Service => TransportRuleset.IsDuty(Activity);
        public bool LegacyTraversalAdmission;
        public JourneyState State;
        public int Floor = floor, X = x, LegIndex, RemainingTicks, LegDuration, TotalWaitTicks, RouteVersion;
        public long WaitSinceTick;
        public bool RejoiningQueue;
        public int? HeldAtVersion;
        public long? ResumedAtTick;
        public int? AssignedCarId;
        public int CompletedRides;
        public ImmutableArray<RouteLeg> Route = [];
        // All remaining fields are values. A changed assignment replaces its route.
        public Journey Fork() => (Journey)MemberwiseClone();
        public RouteLeg? CurrentLeg => LegIndex < Route.Length ? Route[LegIndex] : null;
    }
}
