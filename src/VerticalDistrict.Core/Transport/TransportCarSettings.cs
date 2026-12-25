namespace VerticalDistrict.Core.Transport;

public sealed partial class TransportSystem
{
    // Public reports should measure actual service, even when a car bypasses
    // an original stop or opens a new door on an express route.
    internal bool HasActiveCar(bool serviceOnly, Func<int[], bool> matches) =>
        _banks.Values.Any(b => b.Definition.ServiceOnly == serviceOnly &&
            b.Cars.Values.Any(c => !IsUnavailable(b, c) && matches(c.Stops)));

    public bool HasCustomStops(int bankId) => _banks.TryGetValue(bankId, out var bank)
        && bank.Cars.Values.Any(c => !c.Stops.SequenceEqual(bank.Definition.Stops));

    // Only the paused fleet report needs the cost of counting passengers still approaching a car.
    public IReadOnlyList<CarView> ManagedCars
    {
        get
        {
            var assigned = _journeys.Values.Where(j => j.State is JourneyState.Waiting or JourneyState.Walking &&
                    j.AssignedCarId.HasValue && HallJourneyLeg(j) != null)
                .ToLookup(j => (HallJourneyLeg(j)!.BankId, j.AssignedCarId!.Value));
            return Cars.Select(c => c with { AssignedCount = assigned[(c.BankId, c.CarId)].Count() }).ToArray();
        }
    }

    public CommandResult PreviewCarConfiguration(int bankId, int carId, int[] stops, int? standbyFloor, StandbySchedule? schedule = null)
    {
        if (!_banks.TryGetValue(bankId, out var bank) || !bank.Cars.TryGetValue(carId, out var car))
            return Fail("Select an installed car.");
        var d = bank.Definition;
        if (stops == null || stops.Length < 2 || stops.Length > d.MaxFloor - d.MinFloor + 1 ||
            stops.Distinct().Count() != stops.Length)
            return Fail("Choose at least two distinct stops inside the shaft.");
        if (standbyFloor.HasValue && !stops.Contains(standbyFloor.Value))
            return Fail("Choose a served standby floor or Hold position.");
        if (schedule != null && (standbyFloor.HasValue || !schedule.UsesOnly(stops)))
            return Fail("Choose a served floor or Hold for each period, without an all-day destination.");
        var ordered = stops.Order().ToArray();
        // A standby edit never changes a current trip, queue assignment or route version.
        if (ordered.SequenceEqual(car.Stops)) return Ok("Standby setting is valid.");
        if (car.State is not (CarState.Idle or CarState.OutOfService) || car.Passengers.Count > 0 ||
            AssignedOrWaiting(bankId).Any(j => j.AssignedCarId == carId))
            return Fail("Wait for this car to stop and clear its riders and assigned calls before editing stops.");
        if (!ordered.Contains(car.Floor))
            return Fail("Keep the current landing. First send this car to another standby floor.");
        if (ordered.Except(AvailableCarLandings(bankId, carId)).Any())
            return Fail("Each stop needs a supported landing with access to the shaft.");
        if (d.TypeId == HighCapacityLift.ExpressLargeId && !ValidExpressSpacing(ordered))
            return Fail("Leave at least five floors between express stops.");
        return ValidateTopologyChange("Stop and standby settings are valid.");
    }

    private static bool ValidExpressSpacing(int[] stops) =>
        stops.Zip(stops.Skip(1)).All(pair => (long)pair.Second - pair.First >= 5);

    // Route-only edits preserve the existing mode. Passing an explicit null floor selects all-day Hold.
    public CommandResult ConfigureCar(int bankId, int carId, int[] stops)
    {
        if (!_banks.TryGetValue(bankId, out var bank) || !bank.Cars.TryGetValue(carId, out var car))
            return Fail("Select an installed car.");
        return ConfigureCar(bankId, carId, stops, car.StandbySchedule == null ? car.StandbyFloor : null, car.StandbySchedule);
    }

    public CommandResult ConfigureCar(int bankId, int carId, int[] stops, int? standbyFloor, StandbySchedule? schedule = null)
    {
        var result = PreviewCarConfiguration(bankId, carId, stops, standbyFloor, schedule);
        if (!result.Success) return result;
        var car = _banks[bankId].Cars[carId];
        car.StandbySchedule = schedule;
        car.StandbyFloor = schedule == null ? standbyFloor : schedule.For(ActiveStandbyPeriod);
        var ordered = stops.Order().ToArray();
        if (!ordered.SequenceEqual(car.Stops))
        {
            car.Stops = ordered;
            car.TravelStartFloor = car.TargetFloor = car.Floor;
            car.Direction = 0;
            Changed();
        }
        return Ok($"Car {car.Slot} settings saved.");
    }
}
