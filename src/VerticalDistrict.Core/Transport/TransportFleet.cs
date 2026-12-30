namespace VerticalDistrict.Core.Transport;

public sealed partial class TransportSystem
{
    // Test the actual lane, not the bank's original stop list. An express
    // bypass can acquire a door if its slab, corridor and clearance allow it.
    private PlacementFootprint[] NearbyInstallations(BankDefinition d, int x)
    {
        // With no side clearance, the already validated shaft occupies the entire door.
        int margin = _ruleset.PlacementFor(Family(d)).HorizontalClearanceBays;
        if (margin == 0) return [];
        int left = x - margin, right = x + LaneWidth(d) + margin;
        return _banks.Values.Where(b => b.Definition.Id != d.Id).SelectMany(b => FootprintsFor(b.Definition))
            .Concat(_stairs.SelectMany(s => FootprintsFor(s)))
            .Where(p => p.X < right && p.X + p.Width > left).ToArray();
    }

    private bool LandingFits(BankDefinition d, int x, int floor, PlacementFootprint[] others)
    {
        if (floor < d.MinFloor || floor > d.MaxFloor) return false;
        var family = Family(d);
        var rule = _ruleset.PlacementFor(family);
        int width = LaneWidth(d);
        if (CrossesLobbyVoid(x, floor, family, width)) return false;
        PlacementFootprint[] door = [new(PlacementChannel.Landing, x - rule.HorizontalClearanceBays,
            floor, width + 2 * rule.HorizontalClearanceBays, 1)];
        return ValidateSupport(door, rule.AllowsRooms, shaft: true).Success
            && PlacementConflict(door, others, "another installation") == null;
    }

    // A temporary closure must not make an otherwise valid save unloadable.
    private bool StoredCarLandingsValid(Bank bank, Car car)
    {
        var others = NearbyInstallations(bank.Definition, car.X);
        var extras = ReservedLandings(car).Except(LandingsFor(bank.Definition));
        return extras.All(f => HighCapacityLift.IsLarge(bank.Definition.TypeId) && LandingFits(bank.Definition, car.X, f, others));
    }

    public int[] AvailableCarLandings(int bankId, int carId)
    {
        if (!_banks.TryGetValue(bankId, out var bank) || !bank.Cars.TryGetValue(carId, out var car)) return [];
        var d = bank.Definition;
        var others = NearbyInstallations(d, car.X);
        int edge = car.X + LaneWidth(d) - 1;
        var candidates = HighCapacityLift.IsLarge(d.TypeId)
            ? Enumerable.Range(d.MinFloor, d.MaxFloor - d.MinFloor + 1) : LandingsFor(d);
        return candidates.Where(f => (CarServes(car, f) || SharesHall(f, car.X, edge)) && LandingFits(d, car.X, f, others))
            .ToArray();
    }

    // Bank stops also become the default route when an empty shaft is refitted.
    // A bypass can therefore gain a shared landing only if every shaft can use it.
    public int[] AvailableBankLandings(int bankId)
    {
        if (!_banks.TryGetValue(bankId, out var bank)) return [];
        var d = bank.Definition;
        if (!HighCapacityLift.IsLarge(d.TypeId)) return LandingsFor(d).ToArray();
        int width = LaneWidth(d);
        var shafts = PhysicalShafts(d).Select(s => (s.X, Others: NearbyInstallations(d, s.X))).ToArray();
        return Enumerable.Range(d.MinFloor, d.MaxFloor - d.MinFloor + 1)
            .Where(f => Array.BinarySearch(d.Stops, f) >= 0 || shafts.All(s =>
                SharesHall(f, s.X, s.X + width - 1) && LandingFits(d, s.X, f, s.Others)))
            .ToArray();
    }

    public CommandResult PreviewCarAddition(int bankId, int sourceCarId) =>
        BuyCar(bankId, sourceCarId, commit: false);

    public CommandResult AddManagedCar(int bankId, int sourceCarId) =>
        BuyCar(bankId, sourceCarId, commit: true);

    public const int MaxCarsPerShaft = 8;

    // Handles 1..4 belong to the original front cars. Each additional depth
    // row uses four more handles so adding a shaft never renumbers a car.
    private static int HighCarHandle(int shaftId, int slot) => shaftId + 4 * (slot - 1);

    public ShaftDefinition[] PhysicalShafts(BankDefinition definition) =>
        ShaftDefinitions(definition).OrderBy(s => s.Id).DistinctBy(s => s.X).ToArray();

    private static int FreeSlot(Bank bank, int shaftId)
    {
        int occupied = 0;
        foreach (var car in bank.Cars.Values)
            if (car.ShaftId == shaftId) occupied |= 1 << car.Slot;
        for (int slot = 1; slot <= MaxCarsPerShaft; slot++)
            if ((occupied & (1 << slot)) == 0) return slot;
        return 0;
    }

    private static long LegacyCarPrice(BankDefinition d) => d.LegacyCarCents > 0 ? d.LegacyCarCents : d.TypeId switch
    {
        "express" => 4_000_000, "deluxe" => 3_200_000, "service" or "freight" => 2_500_000, _ => 2_000_000
    };

    private CommandResult BuyCar(int bankId, int sourceCarId, bool commit)
    {
        if (!_banks.TryGetValue(bankId, out var bank)) return Fail("Choose an existing shaft.");
        var d = bank.Definition;
        var model = HighCapacityLift.Find(d.TypeId);
        bank.Cars.TryGetValue(sourceCarId, out var source);
        var shaft = ShaftDefinitions(d).FirstOrDefault(s => s.Id == (source?.ShaftId ?? sourceCarId));
        // A saved empty shaft has no car card. Its original shaft ID is its
        // refit target only while there are no installed cars at that X.
        if (shaft == null || source == null && (model == null || bank.Cars.Values.Any(c => c.ShaftId == shaft.Id)))
            return Fail("Select an installed car or an empty shaft.");
        int slot = FreeSlot(bank, shaft.Id);
        if (slot == 0) return Fail("All eight car slots in this shaft are occupied.");
        int rank = model != null || d.TypeId == "express" ? 3 : d.ServiceOnly ? 2 : 1;
        if (CheckPermit?.Invoke(rank, d.MinFloor, d.MaxFloor) is { } issue) return Fail(issue);
        if (CheckPermit == null && _world.Rank < rank) return Fail($"Reach rank {rank} to install this car.");

        int id = HighCarHandle(shaft.Id, slot);
        if (model == null)
        {
            // Historical compact and parallel elevators may have arbitrary IDs.
            id = 1;
            while (bank.Cars.ContainsKey(id)) id++;
        }
        if (bank.Cars.ContainsKey(id)) return Fail("The selected car slot is already occupied.");
        long price = model?.CarMinor ?? LegacyCarPrice(d);
        string description = $"Install car {slot} in shaft {shaft.Id} at bay {shaft.X + 1}.";
        var quote = ValidateConstructionCharge(price, description) with { EntityId = id };
        if (!quote.Success || !commit) return quote;
        var payment = Charge(price, description);
        if (!payment.Success) return payment;
        var timetable = source?.StopSchedule?.Detached();
        InstallFleetCar(bank, id, shaft, slot, source?.PlannedStops(ActiveStandbyPeriod) ?? d.Stops, timetable);
        return quote;
    }

    private void InstallFleetCar(Bank bank, int id, ShaftDefinition shaft, int slot, int[] stops, StopSchedule? timetable = null)
    {
        var car = new Car(id, shaft.X, stops[0], shaft.Id, slot) { Stops = stops.ToArray(), StopSchedule = timetable };
        bank.Cars.Add(id, car);
        ApplyCarAvailability(bank, car);
        if (!IsUnavailable(bank, car)) ReleaseWaitingAssignments(bank);
        Changed();
    }

    public CommandResult PreviewCarRemoval(int bankId, int carId)
    {
        if (!_banks.TryGetValue(bankId, out var bank) || !bank.Cars.TryGetValue(carId, out var car))
            return Fail("Select an installed car.");
        if (bank.Cars.Count <= 1) return Fail("Keep at least one car. Demolish the bank to remove it entirely.");
        if (!HighCapacityLift.IsLarge(bank.Definition.TypeId) && car.Slot == 1)
            return Fail("Keep the original car in this shaft.");
        if (car.State == CarState.Traveling || car.Passengers.Count > 0
            || AssignedOrWaiting(bankId).Any(j => j.AssignedCarId == carId))
            return Fail("Stop and unload the car and clear its assigned queue before removal.");
        return ValidateTopologyChange($"Remove car {car.Slot} without a refund. Keep the shaft and reuse this slot later.");
    }

    public CommandResult RemoveManagedCar(int bankId, int carId)
    {
        var result = PreviewCarRemoval(bankId, carId);
        if (!result.Success) return result;
        _banks[bankId].Cars.Remove(carId);
        Changed();
        return result with { EntityId = carId };
    }
}
