namespace VerticalDistrict.Core.Transport;

public sealed partial class TransportSystem
{
    // Give older dispatchers only saves they can run without dropping service preferences.
    private int SnapshotVersion => _journeys.Values.Any(j => j.HeldAtVersion.HasValue || j.ResumedAtTick.HasValue) ? 7
        : _banks.Values.Any(b => b.Cars.Values.Any(c => c.ServiceSchedule != null || c.PendingStops != null)) ? 6
        : _banks.Values.Any(b => b.Cars.Values.Any(c => c.StopSchedule != null))
        || _journeys.Values.Any(j => j.RejoiningQueue) ? 5 : 4;

    public TransportSnapshot CaptureSnapshot() => new(SnapshotVersion, CurrentTick, _topologyVersion, _observedWorldVersion,
        _banks.Values.Select(b => new BankSnapshot(Clone(b.Definition), b.OutOfService,
            CaptureCar(b, b.Car), b.Cars.Values.Skip(1).Select(c => CaptureCar(b, c)).ToArray())
            {
                LiftMaintenance = b.Maintenance == LiftMaintenance.New ? null : b.Maintenance,
                // Legacy empty-lane records describe missing front cars. Other
                // slots can still be occupied when the front car was removed.
                EmptyLanes = ShaftDefinitions(b.Definition).Where(s => !b.Cars.ContainsKey(s.Id))
                    .Select(s => s.Id).ToArray() is { Length: > 0 } missing ? missing : null
            }).ToArray(),
        _stairs.OrderBy(s => s.LowerFloor).ThenBy(s => s.X).ToArray(),
        _journeys.Values.Select(j => new JourneySnapshot(j.PersonId, j.State, j.Floor, j.X,
            j.DestinationFloor, j.DestinationX, j.Service, j.PatienceTicks, j.Route.ToArray(), j.LegIndex,
            j.RemainingTicks, j.LegDuration, j.WaitSinceTick, j.TotalWaitTicks, j.RouteVersion,
            j.AssignedCarId, j.CompletedRides, j.Activity, j.LegacyTraversalAdmission) {
                StepFree = j.StepFree, RejoiningQueue = j.RejoiningQueue,
                HeldAtVersion = j.HeldAtVersion, ResumedAtTick = j.ResumedAtTick
            }).ToArray(),
        _waitSamples.ToArray(), _abandoned, _occupiedCarTicks, _availableSeatTicks);

    private CarSnapshot CaptureCar(Bank bank, Car car)
    {
        var snapshot = new CarSnapshot(bank.Definition.Id, car.State, car.Floor,
            car.TargetFloor, car.TravelStartFloor, car.Direction, car.Timer, car.Duration, car.Passengers.ToArray(), car.Id, car.OutOfService)
        {
            ShaftId = car.Slot == 1 ? 0 : car.ShaftId, Slot = car.Slot == 1 ? 0 : car.Slot,
            PowerLost = car.PowerLost, StandbyFloor = car.StandbyFloor, Returning = car.Returning,
            Changing = car.Changing, Positioning = car.Positioning,
            Stops = car.Stops.SequenceEqual(bank.Definition.Stops) ? null : car.Stops.ToArray()
        };
        if (car.StopSchedule is { } plan)
            snapshot = snapshot with { StopSchedule = plan.Detached(), PlannedStops = plan.For(ActiveStandbyPeriod).ToArray() };
        if (car.ServiceSchedule is { } service) snapshot = snapshot with { ServiceSchedule = service };
        if (car.PendingStops is { } pending) snapshot = snapshot with { PendingStops = pending.ToArray() };
        return car.StandbySchedule is { } schedule ? snapshot with { StandbySchedule = schedule } : snapshot;
    }

    /// <summary>Builds a new system, so rejected snapshots cannot partially mutate the live game.</summary>
    public static TransportSystem RestoreSnapshot(ConstructionWorld world, TransportSnapshot snapshot, TransportRuleset? ruleset = null,
        int clockOriginSeconds = 0, int ticksPerDay = SecondsPerDay)
        => RestoreSnapshot(world, snapshot, ruleset, narrowStairs: false, narrowEscalators: false, addedReturns: false,
            clockOriginSeconds, ticksPerDay);

    internal static TransportSystem RestoreSnapshot(ConstructionWorld world, TransportSnapshot snapshot,
        TransportRuleset? ruleset, bool narrowStairs, bool narrowEscalators, bool addedReturns,
        int clockOriginSeconds = 0, int ticksPerDay = SecondsPerDay)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(snapshot);
        var profile = (ruleset ?? new TransportRuleset()).DetachedCopy();
        narrowStairs |= snapshot.SchemaVersion < 4;
        narrowEscalators |= snapshot.SchemaVersion < 4;
        addedReturns |= snapshot.SchemaVersion < 4;
        if (snapshot.SchemaVersion == 1) snapshot = UpgradeLegacySnapshot(snapshot);
        if (snapshot.SchemaVersion == 2) snapshot = UpgradeLegacyActivities(snapshot, profile);
        if (snapshot.SchemaVersion == 3) snapshot = UpgradeLegacyPlacement(snapshot);
        Require(snapshot.SchemaVersion is 4 or 5 or 6 or 7, "Unsupported transport schema.");
        Require(snapshot.CurrentTick >= 0 && snapshot.TopologyVersion >= 0 && snapshot.ObservedWorldTopologyVersion >= 0
            && snapshot.ObservedWorldTopologyVersion <= world.TopologyVersion, "Invalid transport clock or topology.");
        bool CoordinatesValid(int floor, int x) => floor is >= ConstructionWorld.MinFloor and <= ConstructionWorld.MaxFloor
            && x >= 0 && x < world.SiteWidth;
        var siteCells = world.SiteWidth * (ConstructionWorld.MaxFloor - ConstructionWorld.MinFloor + 1);
        // A single horizontal leg can now take longer than the longest allowed stair flight.
        var maxLegDuration = Math.Max(3600, (world.SiteWidth - 1) * profile.WalkTicksPerBay);
        Require(snapshot.Banks != null && snapshot.Banks.Length <= siteCells
            && snapshot.Stairs != null && snapshot.Stairs.Length <= siteCells
            && snapshot.Journeys is { Length: <= 100000 } && snapshot.WaitSamples is { Length: <= 2048 }, "Invalid transport collections.");
        Require(snapshot.AbandonedTrips >= 0 && snapshot.OccupiedCarTicks >= 0 && snapshot.AvailableSeatTicks >= snapshot.OccupiedCarTicks,
            "Invalid transport counters.");
        var result = new TransportSystem(world, profile, clockOriginSeconds, ticksPerDay) { CurrentTick = snapshot.CurrentTick };
        var period = result.ActiveStandbyPeriod;
        foreach (var state in snapshot.Banks!)
        {
            Require(state is not null && state.Definition is not null && state.Car is not null && state.AdditionalCars is not null,
                "Missing bank data.");
            var definition = state!.Definition!;
            // Saves from the old all-stop dispatcher have distinctive equipment
            // timings. Finish the active leg on the new clock without reboarding.
            bool legacyTiming = (definition.TypeId, definition.TravelTicksPerFloor, definition.DoorTicks) is
                (HighCapacityLift.LargeId, 60, 120) or (HighCapacityLift.ExpressLargeId, 20, 180);
            bool profileTiming = definition.TravelTicksPerFloor == profile.DefaultTravelTicksPerFloor
                && definition.DoorTicks == profile.DefaultDoorTicks;
            if (legacyTiming && !profileTiming)
                definition = definition with { TravelTicksPerFloor = profile.DefaultTravelTicksPerFloor,
                    DoorTicks = profile.DefaultDoorTicks };
            else Require(profileTiming || !HighCapacityLift.IsLarge(definition.TypeId), "Invalid high-capacity elevator timing.");
            Require(definition.CarsPerShaft == 1 && definition.Landings != null && (definition.TypeId is "local" or "express" or "service" or "deluxe"
                || HighCapacityLift.IsLarge(definition.TypeId))
                && definition.ServiceOnly == (definition.TypeId == "service"), "Missing or inconsistent installation type and landings.");
            var valid = result.ValidateBank(definition);
            Require(valid.Success, valid.Message);
            var copied = result.Clone(definition);
            var bank = new Bank(copied) { OutOfService = state.IsOutOfService };
            if (state.LiftMaintenance is { } maintenance)
            {
                Require(maintenance.Wear is >= 0 and <= 100 && maintenance.WorkRemaining >= 0
                    && maintenance.WearUnits is >= 0 and < LiftMaintenance.UnitsPerPoint
                    && (maintenance.Wear < 100 || maintenance.WearUnits == 0)
                    && maintenance.WindowUsed is >= 0 and <= LiftMaintenance.UnitsPerPoint
                    && (maintenance.WindowUsed == 0
                        ? maintenance.WindowStart == 0 && maintenance.WearUnits == 0
                        : maintenance.WindowStart > 0 && maintenance.WindowStart <= snapshot.CurrentTick)
                    && maintenance.WorkRemaining <= (maintenance.Faulted ? LiftMaintenance.RepairMinutes : LiftMaintenance.ServiceMinutes)
                    && (maintenance.WorkRemaining == 0 || maintenance.Wear > 0)
                    && (maintenance.WarnedAt == null || maintenance.Wear >= LiftMaintenance.WarningWear && maintenance.WarnedAt >= 0 && maintenance.WarnedAt <= snapshot.CurrentTick)
                    && (!maintenance.Faulted || state.IsOutOfService && maintenance.Wear == 100 && maintenance.WarnedAt != null && maintenance.WorkRemaining > 0),
                    "Invalid lift maintenance condition, warning, or remaining work.");
                bank.Maintenance = maintenance;
            }
            if (state.EmptyLanes is { } empty)
            {
                Require(HighCapacityLift.IsLarge(definition.TypeId) && empty.Length > 0 && empty.Length <= bank.Cars.Count,
                    "Only high-capacity banks can retain empty shafts, with at least one car remaining.");
                foreach (int id in empty)
                    Require(bank.Cars.Remove(id), "Invalid or duplicate empty elevator lane.");
            }
            var shafts = ShaftDefinitions(bank.Definition).ToDictionary(s => s.Id);
            Require(state.AdditionalCars!.Length < MaxCarsPerShaft * shafts.Count, "Too many cars for these shafts.");
            var restoredCars = new HashSet<int>();
            var slots = bank.Cars.Values.Select(c => (c.ShaftId, c.Slot)).ToHashSet();
            foreach (var car in new[] { state.Car! }.Concat(state.AdditionalCars))
            {
                Require(car != null && car.CarId > 0 && restoredCars.Add(car.CarId), "Invalid or duplicate car ID.");
                if (car!.Slot != 0 || car.ShaftId != 0)
                {
                    Require(car.Slot is >= 2 and <= MaxCarsPerShaft && shafts.ContainsKey(car.ShaftId)
                        && !shafts.ContainsKey(car.CarId) && !bank.Cars.ContainsKey(car.CarId)
                        && slots.Add((car.ShaftId, car.Slot))
                        && (!HighCapacityLift.IsLarge(definition.TypeId) || car.CarId == HighCarHandle(car.ShaftId, car.Slot)),
                        "Invalid elevator shaft, car handle or slot.");
                    var shaft = shafts[car.ShaftId];
                    bank.Cars.Add(car.CarId, new Car(car.CarId, shaft.X, car.Floor, shaft.Id, car.Slot));
                }
                Require(bank.Cars.ContainsKey(car.CarId), "Unknown car ID.");
                Require(snapshot.SchemaVersion >= 6 || (car.ServiceSchedule == null && car.PendingStops == null),
                    "Service hours and pending fixed routes need a current transport save.");
                Require(snapshot.SchemaVersion >= 5 || car.StopSchedule == null, "Timed routes need a current transport save.");
                // A custom clock can match the old model exactly. In that case
                // only the long boarding phase needs converting.
                bool migrate = legacyTiming && (!profileTiming || car is { State: CarState.Boarding, Duration: > 1 });
                RestoreCar(bank, bank.Cars[car.CarId], car, period, migrate ? state.Definition : null);
            }
            Require(state.Car!.CarId == bank.Car.Id && restoredCars.Count == bank.Cars.Count,
                "Missing or inconsistent installed elevator cars.");
            result._banks.Add(definition.Id, bank);
        }
        foreach (var saved in snapshot.Stairs!)
        {
            Require(saved is not null, "Missing vertical connection.");
            Require(!saved.PowerLost || saved.Direction != 0, "Stairs cannot lose power.");
            bool narrow = saved.Direction == 0 ? narrowStairs : narrowEscalators;
            int width = profile.PlacementFor(Family(saved)).WidthBays;
            Require(!saved.LegacyNarrow || !narrow && width == 3, "Invalid legacy connection footprint.");
            var stair = narrow && width == 3 ? saved with { LegacyNarrow = true } : saved;
            var valid = result.ValidateVerticalConnection(stair);
            Require(valid.Success, valid.Message);
            result._stairs.Add(stair);
        }
        foreach (var bank in result._banks.Values)
        foreach (var car in bank.Cars.Values)
            if (car.StopSchedule != null || car.PendingStops != null || !car.Stops.SequenceEqual(bank.Definition.Stops))
                Require(result.StoredCarLandingsValid(bank, car), "A saved car door has no supported landing.");
        foreach (var hall in world.SkyStructures)
            Require(!hall.PendingRemoval || !result.SkySupportRequired(hall),
                "A pending Sky Lobby removal would leave transport in open air.");
        bool retryBlocked = addedReturns && result._stairs.Any(s => s.Direction != 0);
        foreach (var state in snapshot.Journeys!)
        {
            Require(state is not null && state.PersonId > 0 && Enum.IsDefined(state.State)
                && !result._journeys.ContainsKey(state.PersonId), "Invalid or duplicate journey ID.");
            Require(CoordinatesValid(state!.Floor, state.X) && CoordinatesValid(state.DestinationFloor, state.DestinationX), "Journey endpoint is invalid.");
            Require(state.PatienceTicks is >= 1 and <= 86400 && state.Route is { Length: <= 10000 }
                && state.LegIndex >= 0 && state.LegIndex <= state.Route.Length && state.RemainingTicks >= 0
                && state.LegDuration >= state.RemainingTicks && state.LegDuration <= maxLegDuration
                && state.WaitSinceTick >= 0 && state.WaitSinceTick <= snapshot.CurrentTick && state.TotalWaitTicks >= 0
                && state.RouteVersion >= -1 && state.RouteVersion <= snapshot.TopologyVersion
                && state.AssignedCarId is null or > 0 && state.CompletedRides >= 0 && state.CompletedRides <= snapshot.CurrentTick,
                "Invalid journey timer, car assignment, or route.");
            Require(Enum.IsDefined(state.Activity) && state.Service == TransportRuleset.IsDuty(state.Activity),
                "Journey activity and compatibility access flag disagree.");
            for (var index = 0; index < state.Route!.Length; index++)
            {
                var leg = state.Route[index];
                Require(leg is not null && Enum.IsDefined(leg.Kind)
                    && CoordinatesValid(leg.FromFloor, leg.FromX) && CoordinatesValid(leg.ToFloor, leg.ToX), "Invalid route leg.");
                Require(index == 0 || (state.Route[index - 1].ToFloor == leg!.FromFloor
                    && state.Route[index - 1].ToX == leg.FromX), "Disconnected route legs.");
                if (leg!.Kind == RouteKind.Walk)
                {
                    Require(leg.FromFloor == leg.ToFloor && leg.FromX != leg.ToX && leg.BankId == 0 && leg.CarId == 0, "Invalid horizontal route.");
                    bool inProgress = index == state.LegIndex && state.State == JourneyState.Walking;
                    bool currentPlan = index >= state.LegIndex && state.State is (JourneyState.Walking or JourneyState.Waiting or JourneyState.Riding)
                        && state.RouteVersion == snapshot.TopologyVersion && snapshot.ObservedWorldTopologyVersion == world.TopologyVersion;
                    if (inProgress || currentPlan)
                        Require(result.CanWalk(leg, committed: inProgress && !currentPlan), "A walking route crosses missing floor coverage.");
                    if (inProgress && result.DeckFor(leg).HasValue)
                        Require(state.LegDuration == Math.Abs(leg.ToX - leg.FromX) * profile.WalkTicksPerBay,
                            "Invalid Skybridge traversal duration.");
                }
                if (leg.Kind == RouteKind.Stair) Require(!state.StepFree && Math.Abs(leg.FromFloor - leg.ToFloor) == 1 && leg.FromX == leg.ToX && leg.BankId == 0 && leg.CarId == 0, "Invalid stair route.");
                if (leg.Kind == RouteKind.Elevator) Require(leg.FromFloor != leg.ToFloor && leg.FromX == leg.ToX && leg.BankId > 0 && leg.CarId >= 0, "Invalid elevator route.");
                if (index >= state.LegIndex && leg.Kind == RouteKind.Stair
                    && state.State is JourneyState.Walking or JourneyState.Waiting or JourneyState.Riding
                    && state.RouteVersion == snapshot.TopologyVersion && snapshot.ObservedWorldTopologyVersion == world.TopologyVersion)
                    Require(result.ConnectionFor(leg) is { } routeConnection && result.Allows(state.Activity, routeConnection),
                        "Current route references an unavailable or denied floor connection.");
                if (index >= state.LegIndex && leg.Kind == RouteKind.Elevator && state.State is JourneyState.Walking or JourneyState.Waiting or JourneyState.Riding)
                {
                    var assignedIndex = state.State == JourneyState.Walking ? state.LegIndex + 1 : state.LegIndex;
                    Require(leg.CarId == 0 || index == assignedIndex && state.AssignedCarId == leg.CarId,
                        "Future route contains an orphaned car assignment.");
                    if (state.RouteVersion == snapshot.TopologyVersion && snapshot.ObservedWorldTopologyVersion == world.TopologyVersion)
                        Require(result._banks.TryGetValue(leg.BankId, out var routeBank)
                            && result.Allows(state.Activity, routeBank)
                            && (leg.CarId == 0 ? routeBank.Cars.Values.Any(c => c.X == leg.FromX)
                                && result.HasServingCar(routeBank, leg.FromX, leg.FromFloor, leg.ToFloor)
                                : routeBank.Cars.TryGetValue(leg.CarId, out var routeCar) && routeCar.X == leg.FromX
                                    && (!routeCar.RejectingCalls || state.State == JourneyState.Riding && index == state.LegIndex)
                                    && routeCar.Stops.Contains(leg.FromFloor) && routeCar.Stops.Contains(leg.ToFloor)),
                            "Current route references an unknown stop, shaft, or denied service segment.");
                }
            }
            Require(state.CompletedRides >= state.Route.Take(state.LegIndex).Count(leg => leg.Kind == RouteKind.Elevator),
                "Completed ride count disagrees with physical route progress.");
            if (state.Route.Length > 0 && !result.IsSkyExit(state))
                Require(state.Route[^1].ToFloor == state.DestinationFloor && state.Route[^1].ToX == state.DestinationX, "Route does not reach its destination.");
            var journey = new Journey(state.PersonId, state.Floor, state.X, state.DestinationFloor,
                state.DestinationX, state.Activity, state.PatienceTicks)
            {
                StepFree = state.StepFree, RejoiningQueue = state.RejoiningQueue,
                HeldAtVersion = state.HeldAtVersion, ResumedAtTick = state.ResumedAtTick,
                State = state.State, Route = [.. state.Route], LegIndex = state.LegIndex,
                RemainingTicks = state.RemainingTicks, LegDuration = state.LegDuration,
                WaitSinceTick = state.WaitSinceTick, TotalWaitTicks = state.TotalWaitTicks, RouteVersion = state.RouteVersion,
                AssignedCarId = state.AssignedCarId, CompletedRides = state.CompletedRides,
                LegacyTraversalAdmission = state.LegacyTraversalAdmission
            };
            // Retry failed one-way routes on the next tick without interrupting
            // anyone already on a flight, standing in a queue or riding a lift.
            if (retryBlocked && state.State == JourneyState.Unreachable) journey.RouteVersion = -1;
            if (state.State is JourneyState.Walking or JourneyState.Waiting or JourneyState.Riding)
            {
                Require(journey.CurrentLeg is { } active && active.FromFloor == state.Floor && active.FromX == state.X,
                    "Active journey is not at its current route origin.");
                var leg = journey.CurrentLeg!;
                Require(result.CanStand(state.Floor, state.X) ||
                    (state.RouteVersion != snapshot.TopologyVersion || snapshot.ObservedWorldTopologyVersion != world.TopologyVersion)
                    && result.ClosedSkyLanding(state.Floor, state.X)
                    && (world.HasFloor(state.Floor, state.X) || leg.Kind == RouteKind.Stair && result.ConnectionFor(leg) != null),
                    "Active journey stands on a missing floor or landing.");
                Require(state.State != JourneyState.Walking || (leg.Kind != RouteKind.Elevator && state.RemainingTicks > 0), "Invalid walking phase.");
                Require(state.State == JourneyState.Walking || leg.Kind == RouteKind.Elevator, "Queue and car ownership require an elevator leg.");
                if (state.State == JourneyState.Riding)
                    Require(result._banks.TryGetValue(leg.BankId, out var bank) && bank.Cars.TryGetValue(leg.CarId, out var car)
                        && car.Passengers.Contains(state.PersonId) && car.X == leg.FromX && car.Stops.Contains(leg.ToFloor)
                        && (!HighCapacityLift.IsLarge(bank.Definition.TypeId) || car.Stops.Contains(leg.FromFloor)
                            && car.Direction == Math.Sign(leg.ToFloor - leg.FromFloor)
                            && (car.Floor - leg.FromFloor) * car.Direction >= 0
                            && ((leg.ToFloor - car.Floor) * car.Direction > 0
                                || car.Floor == leg.ToFloor && car.State is CarState.Opening or CarState.Unloading))
                        && (result.Allows(state.Activity, bank) || state.LegacyTraversalAdmission), "Riding person is missing their car or access rights.");
                if (state.RouteVersion == snapshot.TopologyVersion && snapshot.ObservedWorldTopologyVersion == world.TopologyVersion)
                {
                    if (state.State == JourneyState.Waiting)
                        Require(result._banks.TryGetValue(leg.BankId, out var bank)
                            && (leg.CarId == 0 ? result.HasServingCar(bank, leg.FromX, leg.FromFloor, leg.ToFloor) && bank.Cars.Values.Any(c => c.X == leg.FromX)
                                : bank.Cars.TryGetValue(leg.CarId, out var car) && !car.RejectingCalls && !IsUnavailable(bank, car) && car.X == leg.FromX
                                && car.Stops.Contains(leg.FromFloor) && car.Stops.Contains(leg.ToFloor))
                            && result.Allows(state.Activity, bank),
                            "Waiting person references an unavailable bank.");
                    if (state.State == JourneyState.Walking && leg.Kind == RouteKind.Stair)
                        Require(result.ConnectionFor(leg) is { } occupied && result.Allows(state.Activity, occupied),
                            "Walking person references an unavailable staircase.");
                }
            }
            if (state.State == JourneyState.Arrived)
                Require(state.Floor == state.DestinationFloor && state.X == state.DestinationX && state.LegIndex == state.Route.Length, "Arrival position is inconsistent.");
            if (state.State == JourneyState.Walking && journey.CurrentLeg is { Kind: RouteKind.Stair } traversed)
                Require(result.ConnectionFor(traversed) is { } connection
                    && (result.Allows(state.Activity, connection) || state.LegacyTraversalAdmission),
                    "An occupied floor connection lacks activity permission or a valid legacy traversal.");
            if (state.LegacyTraversalAdmission)
            {
                var leg = journey.CurrentLeg;
                Require(TransportRuleset.IsDuty(state.Activity) && state.RouteVersion < snapshot.TopologyVersion && leg != null
                    && (state.State == JourneyState.Riding && leg.Kind == RouteKind.Elevator
                        && result._banks.TryGetValue(leg.BankId, out var oldBank) && !result.Allows(state.Activity, oldBank)
                        || state.State == JourneyState.Walking && leg.Kind == RouteKind.Stair
                        && result.ConnectionFor(leg) is { } oldConnection && !result.Allows(state.Activity, oldConnection)),
                    "Legacy admission must belong only to a currently occupied, newly forbidden transport leg.");
            }
            if (state.State == JourneyState.Riding)
                Require(state.AssignedCarId.HasValue && journey.CurrentLeg!.CarId == state.AssignedCarId.Value,
                    "A riding passenger must belong to exactly one assigned car.");
            if (state.State == JourneyState.Waiting)
                Require(journey.CurrentLeg!.CarId == (state.AssignedCarId ?? 0), "Queue assignment disagrees with its elevator route.");
            if (state.AssignedCarId.HasValue)
            {
                var assignedLeg = HallJourneyLeg(journey);
                Require(state.State is JourneyState.Walking or JourneyState.Waiting or JourneyState.Riding
                    && assignedLeg is not null && assignedLeg.CarId == state.AssignedCarId
                    && (state.State != JourneyState.Walking || journey.CurrentLeg?.Kind == RouteKind.Walk)
                    && (state.State != JourneyState.Riding && state.RouteVersion != snapshot.TopologyVersion
                        || result._banks.TryGetValue(assignedLeg.BankId, out var bank)
                        && bank.Cars.TryGetValue(assignedLeg.CarId, out var car) && car.X == assignedLeg.FromX),
                    "Car assignment does not match the current physical approach or ride.");
            }
            if (state.HeldAtVersion is int held)
                Require(state.State == JourneyState.Waiting && state.AssignedCarId == null && state.ResumedAtTick == null
                    && state.RouteVersion < held && held <= snapshot.TopologyVersion
                    && (held < snapshot.TopologyVersion || snapshot.ObservedWorldTopologyVersion != world.TopologyVersion
                        || result.CanWaitForService(journey, journey.CurrentLeg!)), "Invalid held hall call.");
            if (state.ResumedAtTick is long resumed)
                Require(resumed >= state.WaitSinceTick && resumed <= snapshot.CurrentTick
                    && (state.State == JourneyState.Waiting || state.State == JourneyState.Walking
                        && (state.AssignedCarId.HasValue || state.RejoiningQueue)), "Invalid hall call resume tick.");
            if (state.RejoiningQueue)
                Require(state.State == JourneyState.Walking && state.AssignedCarId == null &&
                    journey.CurrentLeg?.Kind == RouteKind.Walk &&
                    state.Route.Skip(state.LegIndex).FirstOrDefault(l => l.Kind != RouteKind.Walk)?.Kind == RouteKind.Elevator,
                    "Invalid replacement elevator approach.");
            result._journeys.Add(state.PersonId, journey);
        }
        Require(snapshot.SchemaVersion == result.SnapshotVersion, "Transport version does not match the saved timetables.");
        var ownership = new HashSet<long>();
        foreach (var bank in result._banks.Values)
            foreach (var car in bank.Cars.Values)
            foreach (var id in car.Passengers)
                Require(ownership.Add(id) && result._journeys.TryGetValue(id, out var journey)
                    && journey.State == JourneyState.Riding && journey.CurrentLeg?.BankId == bank.Definition.Id
                    && journey.CurrentLeg.CarId == car.Id && journey.AssignedCarId == car.Id,
                    "Passenger is missing, duplicated, or owned by a different car.");
        foreach (var sample in snapshot.WaitSamples!) { Require(sample >= 0 && sample <= Math.Max(86400, snapshot.CurrentTick), "Invalid wait sample."); result._waitSamples.Enqueue(sample); }
        result._topologyVersion = snapshot.TopologyVersion;
        result._observedWorldVersion = snapshot.ObservedWorldTopologyVersion;
        result._abandoned = snapshot.AbandonedTrips;
        result._occupiedCarTicks = snapshot.OccupiedCarTicks;
        result._availableSeatTicks = snapshot.AvailableSeatTicks;
        return result;
    }

    private static void RestoreCar(Bank bank, Car target, CarSnapshot car, StandbyPeriod period, BankDefinition? legacy)
    {
        var definition = bank.Definition;
        var stops = car.Stops ?? definition.Stops;
        Require(stops.Length >= 2 && stops.Length <= definition.MaxFloor - definition.MinFloor + 1
            && stops[0] >= definition.MinFloor && stops[^1] <= definition.MaxFloor
            && stops.Zip(stops.Skip(1)).All(pair => pair.First < pair.Second), "Invalid car stops or standby floor.");
        Require(car.StandbySchedule == null || car.StandbySchedule.For(period) == car.StandbyFloor,
            "Saved standby schedule does not match tower time.");
        if (car.StopSchedule is { } plan)
        {
            foreach (var band in Periods)
            {
                var standby = car.StandbySchedule == null ? car.StandbyFloor : car.StandbySchedule.For(band);
                Require(RouteIssue(definition, plan.For(band), standby) == null, $"Invalid {band} stops or standby.");
            }
            Require(car.PendingStops == null && car.PlannedStops != null && car.PlannedStops.SequenceEqual(plan.For(period))
                && (car.Changing || stops.SequenceEqual(car.PlannedStops)), "The planned stops do not match tower time.");
            target.StopSchedule = plan.Detached();
        }
        else
        {
            var intended = car.PendingStops ?? stops;
            Require(car.PlannedStops == null && car.Changing == (car.PendingStops != null)
                && (!car.Positioning || car.Changing) && (car.PendingStops == null || RouteIssue(definition, intended, null) == null)
                && (car.StandbyFloor == null || intended.Contains(car.StandbyFloor.Value))
                && (car.StandbySchedule == null || car.StandbySchedule.UsesOnly(intended)), "Invalid all-day route or standby.");
            target.PendingStops = car.PendingStops?.ToArray();
        }
        target.ServiceSchedule = car.ServiceSchedule;
        target.ScheduledOff = car.ServiceSchedule?.For(period) == false;
        target.Changing = car.Changing;
        target.Positioning = car.Positioning;
        target.StandbySchedule = car.StandbySchedule;
        target.Stops = stops.ToArray();
        target.StandbyFloor = car.StandbyFloor;
        target.Returning = car.Returning;
        Require(car.BankId == definition.Id && Enum.IsDefined(car.State), "Car has invalid bank or state.");
        Require(car.Floor >= definition.MinFloor && car.Floor <= definition.MaxFloor
            && car.TargetFloor >= definition.MinFloor && car.TargetFloor <= definition.MaxFloor
            && car.TravelStartFloor >= definition.MinFloor && car.TravelStartFloor <= definition.MaxFloor,
            "Car position is outside its shaft.");
        Require(car.Direction is >= -1 and <= 1 && car.Timer >= 0 && car.Duration >= car.Timer
            && car.Duration <= 260 * 120, "Invalid car direction or timer.");
        Require(car.Passengers is not null && car.Passengers.Length <= definition.Capacity
            && car.Passengers.All(id => id > 0) && car.Passengers.Distinct().Count() == car.Passengers.Length,
            "Car capacity or duplicate ownership is invalid.");
        Require(car.State != CarState.Traveling || (car.Timer > 0 && car.Floor == car.TravelStartFloor
            && car.Floor != car.TargetFloor && car.Direction == Math.Sign(car.TargetFloor - car.Floor)
            && car.Duration == Math.Abs(car.TargetFloor - car.Floor) * (legacy ?? definition).TravelTicksPerFloor
            && stops.Contains(car.TargetFloor)), "Invalid traveling car.");
        if (car.Positioning)
            Require(car.Changing && !car.Returning && car.Passengers!.Length == 0 && car.State == CarState.Traveling
                && car.TargetFloor == ClosestStop(stops, car.Floor), "Invalid closed-door transfer.");
        if (car.Changing && car.Passengers!.Length == 0 && car.State != CarState.Traveling)
            Require(car.State is CarState.Opening or CarState.Unloading or CarState.Boarding or CarState.Closing ||
                car.State is CarState.OutOfService or CarState.Idle && !(car.PlannedStops ?? car.PendingStops)!.Contains(car.Floor), "Invalid pending route change.");
        if (car.Returning)
        {
            // A legacy bank can disable the floor under an idle car.
            int start = Array.BinarySearch(stops, car.Floor);
            int next = start >= 0 ? start + car.Direction : car.Direction > 0 ? ~start : ~start - 1;
            Require(car.State == CarState.Traveling && car.Passengers!.Length == 0
                && Array.BinarySearch(stops, car.TargetFloor) == next, "Invalid empty return to standby.");
        }
        Require(car.State is not (CarState.Opening or CarState.Unloading or CarState.Boarding or CarState.Closing) || car.Timer > 0,
            "Active door phase requires a timer.");
        if (legacy != null && !car.Positioning)
        {
            int stop = Array.BinarySearch(stops, car.Floor);
            Require(stop >= 0 && stops.Contains(car.TravelStartFloor),
                "A high-capacity car must be at a served landing.");
            if (car.State is CarState.Traveling or CarState.Boarding)
            {
                Require(car.Direction != 0 && stop + car.Direction >= 0 && stop + car.Direction < stops.Length
                    && car.TargetFloor == stops[stop + car.Direction],
                    "A high-capacity segment must end at the next served landing.");
                Require(car.State != CarState.Boarding || car.Duration == legacy.DoorTicks,
                    "Invalid high-capacity departure dwell.");
            }
            else Require(car.State is CarState.Idle or CarState.OutOfService
                && car.Direction == 0 && car.Timer == 0 && car.Duration == 0 && car.TargetFloor == car.Floor
                && car.TravelStartFloor == car.Floor && car.Passengers!.Length == 0,
                "Invalid parked high-capacity car.");
        }
        if (legacy != null && car.State is CarState.Traveling or CarState.Boarding)
        {
            bool traveling = car.State == CarState.Traveling;
            int duration = traveling ? Math.Abs(car.TargetFloor - car.Floor) * definition.TravelTicksPerFloor
                : definition.DoorTicks;
            int remaining = (car.Timer * duration + car.Duration - 1) / car.Duration;
            // The old boarding phase began after riders entered the car.
            car = car with { State = traveling ? CarState.Traveling : CarState.Closing,
                Timer = remaining, Duration = duration };
        }
        if (HighCapacityLift.IsLarge(definition.TypeId))
        {
            if (car.State is CarState.Opening or CarState.Closing)
                Require(car.Duration == definition.DoorTicks, "Invalid door timer.");
            if (car.State is CarState.Boarding or CarState.Unloading)
                Require(car.Duration == 1, "Invalid passenger exchange timer.");
        }
        var disabled = bank.OutOfService || car.IsOutOfService || car.PowerLost;
        Require(!disabled || car.State is CarState.Traveling or CarState.OutOfService, "Disabled car has an invalid state.");
        Require(car.State != CarState.OutOfService || (disabled && car.Passengers!.Length == 0), "Out-of-service car cannot retain passengers.");
        target.OutOfService = car.IsOutOfService;
        target.PowerLost = car.PowerLost;
        target.State = car.State; target.Floor = car.Floor; target.TargetFloor = car.TargetFloor;
        target.TravelStartFloor = car.TravelStartFloor; target.Direction = car.Direction;
        target.Timer = car.Timer; target.Duration = car.Duration;
        target.Passengers.AddRange(car.Passengers!);
    }

    // Direct .NET callers can restore original transport DTOs independently of a session. JSON
    // session hydration additionally rejects every newer property under a historical schema.
    private static TransportSnapshot UpgradeLegacySnapshot(TransportSnapshot snapshot)
    {
        Require(snapshot.Banks is not null && snapshot.Journeys is not null, "Missing legacy transport collections.");
        var banks = snapshot.Banks!.Select(bank =>
        {
            Require(bank is not null && bank.Definition is not null && bank.Car is not null, "Missing legacy bank data.");
            Require(bank!.Definition.AdditionalShafts is null or { Length: 0 } && bank.AdditionalCars is null or { Length: 0 }
                && bank.Car.CarId == 1 && !bank.Car.IsOutOfService, "Legacy bank contains newer car state.");
            return bank with { AdditionalCars = [] };
        }).ToArray();
        var journeys = snapshot.Journeys!.Select(journey =>
        {
            Require(journey is not null && journey.Route is not null && journey.LegIndex >= 0 && journey.LegIndex <= journey.Route.Length,
                "Invalid legacy route.");
            Require(journey!.AssignedCarId is null && journey.CompletedRides == 0 && journey.Route.All(leg => leg is not null && leg.CarId == 0),
                "Legacy journey contains newer dispatch state.");
            var assigned = journey.State is JourneyState.Waiting or JourneyState.Riding;
            return journey with
            {
                AssignedCarId = assigned ? 1 : null,
                CompletedRides = journey.Route.Take(journey.LegIndex).Count(leg => leg.Kind == RouteKind.Elevator),
                Route = journey.Route.Select((leg, index) => leg.Kind == RouteKind.Elevator && (index < journey.LegIndex || index == journey.LegIndex && assigned)
                    ? leg with { CarId = 1 } : leg).ToArray()
            };
        }).ToArray();
        return snapshot with { SchemaVersion = 2, Banks = banks, Journeys = journeys };
    }

    private static TransportSnapshot UpgradeLegacyActivities(TransportSnapshot snapshot, TransportRuleset profile)
    {
        Require(snapshot.Journeys != null && snapshot.Banks != null && snapshot.Stairs != null, "Missing legacy activity state.");
        var journeys = snapshot.Journeys.Select(journey =>
        {
            Require(journey != null && journey.Activity == TransportActivity.Public && !journey.LegacyTraversalAdmission
                && journey.Route != null && journey.LegIndex >= 0 && journey.LegIndex <= journey.Route.Length,
                "Legacy transport contains newer activity state or an invalid route.");
            var activity = journey.Service ? TransportActivity.MaintenanceDuty : TransportActivity.Public;
            var admission = false;
            var leg = journey.LegIndex < journey.Route.Length ? journey.Route[journey.LegIndex] : null;
            if (journey.Service && journey.State == JourneyState.Riding && leg?.Kind == RouteKind.Elevator)
            {
                var bank = snapshot.Banks.FirstOrDefault(b => b?.Definition?.Id == leg.BankId);
                Require(bank != null, "Legacy rider has no bank.");
                admission = !profile.Allows(activity, bank.Definition.ServiceOnly ? TransportFamily.ServiceElevator : TransportFamily.PublicElevator);
            }
            if (journey.Service && journey.State == JourneyState.Walking && leg?.Kind == RouteKind.Stair)
            {
                var connection = snapshot.Stairs.FirstOrDefault(s => s != null && s.X == leg.FromX
                    && s.LowerFloor == Math.Min(leg.FromFloor, leg.ToFloor));
                Require(connection != null, "Legacy traversal has no physical connection.");
                admission = !profile.Allows(activity, connection.Direction == 0 ? TransportFamily.Stair : TransportFamily.Escalator);
            }
            return journey with { Activity = activity, LegacyTraversalAdmission = admission,
                RouteVersion = journey.Service && journey.State is JourneyState.Walking or JourneyState.Waiting or JourneyState.Riding or JourneyState.Unreachable
                    ? -1 : journey.RouteVersion };
        }).ToArray();
        return snapshot with { SchemaVersion = 3, Journeys = journeys };
    }

    private static TransportSnapshot UpgradeLegacyPlacement(TransportSnapshot snapshot)
    {
        Require(snapshot.Banks != null, "Missing legacy banks.");
        var banks = snapshot.Banks.Select(bank =>
        {
            Require(bank?.Definition != null, "Missing legacy bank definition.");
            var definition = bank.Definition;
            Require(definition.Landings == null && definition.TypeId == "local",
                "Legacy bank contains newer placement metadata.");
            Require(definition.MinFloor >= ConstructionWorld.MinFloor && definition.MaxFloor <= ConstructionWorld.MaxFloor
                && definition.MinFloor < definition.MaxFloor, "Invalid legacy bank extent.");
            return bank with { Definition = definition with
            {
                Landings = Enumerable.Range(definition.MinFloor, definition.MaxFloor - definition.MinFloor + 1).ToArray(),
                TypeId = definition.ServiceOnly ? "service" : "local"
            } };
        }).ToArray();
        return snapshot with { SchemaVersion = 4, Banks = banks };
    }

    private static void Require([System.Diagnostics.CodeAnalysis.DoesNotReturnIf(false)] bool condition, string message)
    {
        if (!condition) throw new ArgumentException($"Invalid transport save: {message}");
    }
}
