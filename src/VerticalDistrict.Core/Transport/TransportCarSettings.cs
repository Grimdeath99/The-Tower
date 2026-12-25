namespace VerticalDistrict.Core.Transport;

public sealed partial class TransportSystem
{
    // Public reports should measure actual service, even when a car bypasses
    // an original stop or opens a new door on an express route.
    internal bool HasActiveCar(bool serviceOnly, Func<int[], bool> matches) =>
        _banks.Values.Any(b => b.Definition.ServiceOnly == serviceOnly &&
            b.Cars.Values.Any(c => !c.RejectingCalls && !IsUnavailable(b, c) && matches(c.Stops)));

    public bool HasCustomStops(int bankId) => _banks.TryGetValue(bankId, out var bank)
        && bank.Cars.Values.Any(c => c.StopSchedule != null || c.PendingStops != null || !c.Stops.SequenceEqual(bank.Definition.Stops));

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

    private static string? RouteIssue(BankDefinition d, int[]? stops, int? standby, HashSet<int>? allowed = null)
    {
        if (stops == null || stops.Length < 2 || stops.Length > d.MaxFloor - d.MinFloor + 1 ||
            stops[0] < d.MinFloor || stops[^1] > d.MaxFloor || !stops.Zip(stops.Skip(1)).All(p => p.First < p.Second))
            return "Choose at least two distinct stops inside the shaft.";
        if (standby.HasValue && !stops.Contains(standby.Value))
            return "Choose a served standby floor or Hold position.";
        if (allowed != null && stops.Any(f => !allowed.Contains(f)))
            return "Each stop needs a supported landing with access to the shaft.";
        return null;
    }

    public CommandResult PreviewCarConfiguration(int bankId, int carId, int[] stops, int? standbyFloor,
        StandbySchedule? schedule = null, StopSchedule? stopSchedule = null, bool allDayStops = false,
        ServiceSchedule? serviceSchedule = null, bool allDayService = false)
    {
        if (!_banks.TryGetValue(bankId, out var bank) || !bank.Cars.TryGetValue(carId, out var car))
            return Fail("Select an installed car.");
        var d = bank.Definition;
        if (allDayService && serviceSchedule != null) return Fail("Choose either all-day or timed service.");
        if (allDayStops && stopSchedule != null) return Fail("Choose either all-day or timed stops.");
        if (schedule != null && standbyFloor.HasValue) return Fail("Choose either all-day or timed standby.");
        var plan = allDayStops ? null : stopSchedule ?? car.StopSchedule;
        if (plan != null)
        {
            var allowed = AvailableCarLandings(bankId, carId).ToHashSet();
            foreach (var period in Periods)
            {
                var route = plan.For(period);
                if (route == null || route.Length > d.MaxFloor - d.MinFloor + 1)
                    return Fail($"{period} · Choose valid stops inside the shaft.");
                var orderedRoute = route.Order().ToArray();
                var issue = RouteIssue(d, orderedRoute, schedule?.For(period) ?? standbyFloor, allowed);
                if (issue != null) return Fail($"{period} · {issue}");
                if (period == ActiveStandbyPeriod && (stops == null || stops.Length != route.Length ||
                    !orderedRoute.SequenceEqual(stops.Order())))
                    return Fail($"{period} · Supply the current period's stops.");
            }
            return ValidateTopologyChange("Daily stops and standby settings are valid.");
        }
        if (stops == null || stops.Length < 2 || stops.Length > d.MaxFloor - d.MinFloor + 1 ||
            stops.Distinct().Count() != stops.Length)
            return Fail("Choose at least two distinct stops inside the shaft.");
        if (standbyFloor.HasValue && !stops.Contains(standbyFloor.Value))
            return Fail("Choose a served standby floor or Hold position.");
        if (schedule != null && (standbyFloor.HasValue || !schedule.UsesOnly(stops)))
            return Fail("Choose a served floor or Hold for each period, without an all-day destination.");
        var ordered = stops.Order().ToArray();
        // A standby edit never changes a current trip, queue assignment or route version.
        if (ordered.SequenceEqual(car.PendingStops ?? car.Stops) && (!car.Changing || car.PendingStops != null)) return Ok("Standby setting is valid.");
        if (car.State is not (CarState.Idle or CarState.OutOfService) || car.Passengers.Count > 0 ||
            AssignedOrWaiting(bankId).Any(j => j.AssignedCarId == carId))
            return Fail("Wait for this car to stop and clear its riders and assigned calls before editing stops.");
        if (!ordered.Contains(car.Floor))
            return Fail("Keep the current landing. First send this car to another standby floor.");
        if (ordered.Except(AvailableCarLandings(bankId, carId)).Any())
            return Fail("Each stop needs a supported landing with access to the shaft.");
        return ValidateTopologyChange("Stop and standby settings are valid.");
    }

    // Route-only edits preserve the existing mode. Passing an explicit null floor selects all-day Hold.
    public CommandResult ConfigureCar(int bankId, int carId, int[] stops)
    {
        if (!_banks.TryGetValue(bankId, out var bank) || !bank.Cars.TryGetValue(carId, out var car))
            return Fail("Select an installed car.");
        return ConfigureCar(bankId, carId, stops, car.StandbySchedule == null ? car.StandbyFloor : null, car.StandbySchedule);
    }

    public CommandResult ConfigureCar(int bankId, int carId, int[] stops, int? standbyFloor,
        StandbySchedule? schedule = null, StopSchedule? stopSchedule = null, bool allDayStops = false,
        ServiceSchedule? serviceSchedule = null, bool allDayService = false)
    {
        var result = PreviewCarConfiguration(bankId, carId, stops, standbyFloor, schedule, stopSchedule, allDayStops,
            serviceSchedule, allDayService);
        if (!result.Success) return result;
        var bank = _banks[bankId];
        var car = bank.Cars[carId];
        var routes = allDayStops ? null : stopSchedule?.Sorted() ?? car.StopSchedule;
        var service = allDayService ? null : serviceSchedule ?? car.ServiceSchedule;
        if (ApplyPreferences(bank, car, new(stops.Order().ToArray(), routes, standbyFloor, schedule, service))) Changed();
        return Ok($"Car {car.Slot} settings saved.");
    }
}
