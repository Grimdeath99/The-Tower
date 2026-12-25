namespace VerticalDistrict.Core.Transport;

public sealed partial class TransportSystem
{
    public static ShaftDefinition[] ShaftDefinitions(BankDefinition definition)
        => [new(1, definition.X), .. definition.AdditionalShafts ?? []];
    private static bool IsUnavailable(Bank bank, Car car) => bank.OutOfService || car.OutOfService || car.PowerLost;

    // Cars share permanent halls only. Removing a temporary stair landing
    // across a tall lobby must never split a bank or orphan a car assignment.
    private bool SharesHall(int floor, int a, int b)
    {
        var span = ConstructionWorld.SpanMask(Math.Min(a, b), Math.Max(a, b) + 1);
        return !span.IsZero && (_world.FloorMask(floor) & ~_world.SuiteVoidMask(floor) & ~_world.SkyBlockedMask(floor) & span) == span;
    }

    // The construction plan is immutable. Only installed cars create service.
    // Keep distinct wings separate when no permanent corridor links their bays.
    private static int[] BankStops(Bank bank)
    {
        if (bank.Cars.Count == 1) return bank.Cars.Values.First().Stops;
        return bank.Cars.Values.SelectMany(c => c.Stops).Distinct().Order().ToArray();
    }

    private static bool CarServes(Car car, int floor) => Array.BinarySearch(car.Stops, floor) >= 0;

    // Cars that share corridors at every stop use the original common hall. Separate
    // wings can still reach a coordinated bank through their own physically distinct shaft.
    private IEnumerable<int> HallBays(Bank bank, int[] stops)
    {
        var halls = new List<int>();
        foreach (var x in bank.Cars.Values.Select(car => car.X).Distinct())
            if (!halls.Any(hall => stops.All(floor => SharesHall(floor, hall, x))))
                halls.Add(x);
        return halls;
    }

    private bool ServesHall(Car car, int hallX, int fromFloor, int toFloor) =>
        !car.RejectingCalls && CarServes(car, fromFloor) && CarServes(car, toFloor)
        && (car.X == hallX || SharesHall(fromFloor, hallX, car.X) && SharesHall(toFloor, car.X, hallX));

    private bool HasServingCar(Bank bank, int hallX, int fromFloor, int toFloor, bool ignoreAvailability = false)
        => !ClosedSkyLanding(fromFloor, hallX) && !ClosedSkyLanding(toFloor, hallX)
            && bank.Cars.Values.Any(car => (ignoreAvailability || !IsUnavailable(bank, car)) && ServesHall(car, hallX, fromFloor, toFloor));

    /// <summary>Adds an independent logical lane inside the existing visible installation.</summary>
    public CommandResult AddCar(int bankId, int carId, long costMinor = 0)
        => _banks.TryGetValue(bankId, out var bank) ? AddCar(bankId, carId, bank.Definition.X, costMinor) : Fail("Bank does not exist.");

    public CommandResult AddCar(int bankId, int carId, int x, long costMinor = 0)
    {
        if (!_banks.TryGetValue(bankId, out var bank)) return Fail("Bank does not exist.");
        if (HighCapacityLift.IsLarge(bank.Definition.TypeId))
            return Fail("Open Elevator Management to buy a car or refit an empty shaft.");
        if (carId <= 1 || bank.Cars.ContainsKey(carId)) return Fail("Choose an unused car lane ID greater than 1; ID 1 is the primary car.");
        var shaft = ShaftDefinitions(bank.Definition).FirstOrDefault(s => s.X == x);
        int slot = shaft == null ? 1 : FreeSlot(bank, shaft.Id);
        if (slot == 0) return Fail("All eight car slots in this shaft are occupied.");
        var definition = shaft != null ? bank.Definition :
            bank.Definition with { AdditionalShafts = [.. bank.Definition.AdditionalShafts ?? [], new(carId, x)] };
        var valid = ValidateBank(definition, bankId); if (!valid.Success) return valid;
        valid = ValidateConstructionCharge(costMinor, "Additional car lane is valid."); if (!valid.Success) return valid;
        var payment = Charge(costMinor, $"Installed car lane {carId} in elevator installation {bankId}.");
        if (!payment.Success) return payment;
        bank.Definition = Clone(definition);
        InstallFleetCar(bank, carId, shaft ?? new(carId, x), slot, definition.Stops);
        return new(true, x == definition.X ? "Coordinated car installed in a compact logical lane." : "Coordinated car installed in a separate legacy shaft bay.", costMinor, carId);
    }

    public CommandResult RemoveCar(int bankId, int carId)
    {
        if (!_banks.TryGetValue(bankId, out var bank) || !bank.Cars.ContainsKey(carId)) return Fail("Car does not exist.");
        if (HighCapacityLift.IsLarge(bank.Definition.TypeId))
            return Fail("Open Elevator Management to remove a car and keep its shaft.");
        if (carId == 1) return Fail("The primary car defines this bank. Remove the entire installation to remove it.");
        var car = bank.Cars[carId];
        if (car.Slot != 1) return RemoveManagedCar(bankId, carId);
        // Keep the older explicit separate-shaft construction API symmetric.
        // Player-facing car removal never demolishes a physical shaft.
        if (bank.Cars.Values.Any(c => c.ShaftId == car.ShaftId && c.Id != carId)
            || car.State == CarState.Traveling || car.Passengers.Count > 0 ||
            AssignedOrWaiting(bankId).Any(j => j.AssignedCarId == carId))
            return Fail("This shaft is still in use.");
        var valid = ValidateTopologyChange("Removed the separate shaft.");
        if (!valid.Success) return valid;
        bank.Cars.Remove(carId);
        bank.Definition = bank.Definition with
        {
            AdditionalShafts = (bank.Definition.AdditionalShafts ?? []).Where(s => s.Id != carId).ToArray()
        };
        Changed();
        return valid;
    }

    public CommandResult SetCarOutOfService(int bankId, int carId, bool outOfService)
    {
        if (!_banks.TryGetValue(bankId, out var bank) || !bank.Cars.TryGetValue(carId, out var car)) return Fail("Car does not exist.");
        if (car.OutOfService == outOfService) return Ok("Car service state already matches.");
        car.OutOfService = outOfService;
        Changed();
        ApplyCarAvailability(bank, car);
        if (!IsUnavailable(bank, car)) ReleaseWaitingAssignments(bank);
        return Ok(outOfService ? "Car disabled; a moving car will land and unload safely before stopping. Waiting people can use another car."
            : bank.OutOfService ? "Car restored, but the whole bank remains disabled." : "Car restored and available for coordinated calls.");
    }

    private void ApplyCarAvailability(Bank bank, Car car)
    {
        if (IsUnavailable(bank, car) && car.State != CarState.Traveling)
        {
            if (HighCapacityLift.IsLarge(bank.Definition.TypeId)) ReleaseLargeCar(car);
            else { Evacuate(bank, car); car.State = CarState.OutOfService; car.Timer = 0; }
            // An outage can end a pending door cycle on a shared landing.
            if (car.Changing && ReconcileService(bank, car, car.PlannedStops(ActiveStandbyPeriod))) Changed();
        }
        else if (!IsUnavailable(bank, car) && car.State == CarState.OutOfService) car.State = CarState.Idle;
    }

    // A deliberate increase in fleet capacity can help the existing backlog. Preserve
    // queue ages and physical positions; already walking approaches remain committed.
    private void ReleaseWaitingAssignments(Bank bank)
    {
        foreach (var journey in Waiting(bank.Definition.Id).Where(j => j.AssignedCarId != null))
        {
            journey.AssignedCarId = null;
            journey.Route = journey.Route.SetItem(journey.LegIndex, journey.CurrentLeg! with { CarId = 0 });
        }
    }

    // An assigned approach remains a physical Walk leg immediately before its elevator leg.
    // This is a derived projection over ordinary journeys, not a second passenger queue.
    private static RouteLeg? HallJourneyLeg(Journey journey)
    {
        if (journey.CurrentLeg is { Kind: RouteKind.Elevator } elevator) return elevator;
        return journey.AssignedCarId != null && journey.State == JourneyState.Walking
            && journey.LegIndex + 1 < journey.Route.Length && journey.Route[journey.LegIndex + 1].Kind == RouteKind.Elevator
            ? journey.Route[journey.LegIndex + 1] : null;
    }
    private IEnumerable<Journey> AssignedOrWaiting(int bankId) => _journeys.Values.Where(j =>
        (j.State == JourneyState.Waiting || j.State == JourneyState.Walking && j.AssignedCarId != null)
        && HallJourneyLeg(j)?.BankId == bankId);

    private void AssignHallCalls(Bank bank)
    {
        if (HighCapacityLift.IsLarge(bank.Definition.TypeId))
        {
            if (!Waiting(bank.Definition.Id).Any(j => j.AssignedCarId == null)) return;
            // Reserve a lane as each call is scored, just as on the parallel dispatch path.
            foreach (var (journey, car) in ScoreBank(bank, this)) CommitHallCall(journey, car);
            return;
        }
        var available = bank.Cars.Values.Where(car => !car.RejectingCalls && !IsUnavailable(bank, car)).ToArray();
        if (available.Length == 0) return;
        foreach (var journey in Waiting(bank.Definition.Id).Where(j => !j.HeldAtVersion.HasValue && j.AssignedCarId == null && CanEnterElevator(j, j.CurrentLeg!, bank))
            .OrderBy(j => j.WaitSinceTick).ThenBy(j => j.PersonId).ToArray())
        {
            // Commit once. Current queues never reshuffle merely because a nearer car appears.
            // Existing load, capacity and destinations influence the next unassigned call.
            var leg = journey.CurrentLeg!;
            var car = available.Where(candidate => ServesHall(candidate, leg.FromX, leg.FromFloor, leg.ToFloor))
                .OrderBy(candidate => PickupEstimate(bank, candidate, journey)).ThenBy(candidate => candidate.Id).First();
            CommitHallCall(journey, car);
        }
    }

    private void CommitHallCall(Journey journey, Car car)
    {
        var leg = journey.CurrentLeg!;
        var route = journey.Route.ToList();
        route[journey.LegIndex] = leg with { FromX = car.X, ToX = car.X, CarId = car.Id };
        if (car.X != leg.ToX)
            route.Insert(journey.LegIndex + 1, new(RouteKind.Walk, leg.ToFloor, car.X, leg.ToFloor, leg.ToX));
        if (car.X != leg.FromX)
            route.Insert(journey.LegIndex, new(RouteKind.Walk, leg.FromFloor, leg.FromX, leg.FromFloor, car.X));
        journey.Route = [.. route]; journey.AssignedCarId = car.Id;
        BeginLeg(journey);
    }

    private long PickupEstimate(Bank bank, Car car, Journey journey, int? reserved = null)
    {
        var definition = bank.Definition;
        var committed = (reserved ?? AssignedOrWaiting(definition.Id).Count(j => j.AssignedCarId == car.Id)) + car.Passengers.Count;
        if (HighCapacityLift.IsLarge(definition.TypeId)) return LargePickupEstimate(definition, car, journey, committed);
        var cycles = committed / definition.Capacity;
        var floor = car.State == CarState.Traveling ? car.TargetFloor : car.Floor;
        var estimate = (long)car.Timer + Math.Abs(floor - journey.Floor) * definition.TravelTicksPerFloor
            + (long)cycles * ((car.Stops[^1] - car.Stops[0]) * definition.TravelTicksPerFloor * 2 + definition.DoorTicks * 4 + 4);
        if (car.Passengers.Count > 0)
        {
            var destination = car.Passengers.Select(id => _journeys[id].CurrentLeg!.ToFloor).OrderBy(f => Math.Abs(f - floor)).ThenBy(f => f).First();
            var direction = Math.Sign(destination - floor);
            if (Math.Sign(journey.CurrentLeg!.ToFloor - journey.Floor) != direction || Math.Sign(journey.Floor - floor) != direction)
                estimate += Math.Abs(destination - floor) * definition.TravelTicksPerFloor + definition.DoorTicks * 2 + 2;
        }
        return estimate;
    }
}
