namespace VerticalDistrict.Core.Transport;

public sealed partial class TransportSystem
{
    /// <summary>Pure detached draft for rendering the same physical columns and landing opportunities that resize validates.</summary>
    public BankDefinition? GetResizeDefinition(int bankId, int minFloor, int maxFloor)
    {
        if (!_banks.TryGetValue(bankId, out var bank) || minFloor < ConstructionWorld.MinFloor
            || maxFloor > ConstructionWorld.MaxFloor || minFloor >= maxFloor) return null;
        return Clone(ResizedDefinition(bank.Definition, minFloor, maxFloor));
    }

    public CommandResult ValidateResizeBank(int bankId, int minFloor, int maxFloor, long unitExtensionCost)
    {
        if (!_banks.TryGetValue(bankId, out var bank)) return Fail("Bank does not exist.");
        if (unitExtensionCost < 0) return Fail("Extension price cannot be negative.");
        if (minFloor < ConstructionWorld.MinFloor || maxFloor > ConstructionWorld.MaxFloor || minFloor >= maxFloor)
            return Fail("Elevator extent must cover at least two supported floors within the building limits.");
        bool Outside(int floor) => floor < minFloor || floor > maxFloor;
        if ((!HighCapacityLift.IsLarge(bank.Definition.TypeId) && bank.Definition.Stops.Any(Outside)) ||
            bank.Cars.Values.Any(car => ReservedLandings(car).Any(Outside)))
            return Fail("Disable stops outside the proposed extent before shortening the installation.");
        var shortening = minFloor > bank.Definition.MinFloor || maxFloor < bank.Definition.MaxFloor;
        if (shortening && (bank.Cars.Values.Any(car => car.State == CarState.Traveling || car.Passengers.Count != 0
                || car.Floor < minFloor || car.Floor > maxFloor || car.TargetFloor < minFloor || car.TargetFloor > maxFloor)
            || AssignedOrWaiting(bankId).Any()))
            return Fail("Shortening requires stopped empty cars inside the retained extent and no waiting or approaching passengers.");
        var definition = ResizedDefinition(bank.Definition, minFloor, maxFloor);
        var geometry = ValidateBank(definition, bankId); if (!geometry.Success) return geometry;
        long cost;
        try
        {
            var addedFloors = Math.Max(0, bank.Definition.MinFloor - minFloor) + Math.Max(0, maxFloor - bank.Definition.MaxFloor);
            var levelCost = HighCapacityLift.Find(definition.TypeId)?.ShaftLevelMinor ?? unitExtensionCost;
            cost = checked(levelCost * addedFloors * PhysicalShafts(definition).Length);
        }
        catch (OverflowException) { return Fail("The extension price exceeds the supported accounting range."); }
        return ValidateConstructionCharge(cost, "Elevator extent is valid; existing enabled stops and car state will be retained.");
    }

    public CommandResult ResizeBank(int bankId, int minFloor, int maxFloor, long unitExtensionCost)
    {
        var valid = ValidateResizeBank(bankId, minFloor, maxFloor, unitExtensionCost); if (!valid.Success) return valid;
        var bank = _banks[bankId];
        if (bank.Definition.MinFloor == minFloor && bank.Definition.MaxFloor == maxFloor)
            return valid with { Message = "Elevator extent already matches." };
        var payment = Charge(valid.CostMinor, $"Resized elevator installation {bankId} to floors {minFloor} through {maxFloor}.");
        if (!payment.Success) return payment;
        bank.Definition = Clone(ResizedDefinition(bank.Definition, minFloor, maxFloor));
        // Only idle historical origin positions may fall outside a safely shortened extent.
        foreach (var car in bank.Cars.Values)
            if (car.State != CarState.Traveling && (car.TravelStartFloor < minFloor || car.TravelStartFloor > maxFloor)) car.TravelStartFloor = car.Floor;
        Changed();
        return new(true, "Elevator extent updated. New landing opportunities are available; enabled stops are unchanged.", valid.CostMinor, bankId);
    }

    private BankDefinition ResizedDefinition(BankDefinition original, int minFloor, int maxFloor)
    {
        bool Retained(int floor) => floor >= minFloor && floor <= maxFloor;
        var landings = LandingsFor(original).Where(Retained).ToHashSet();
        for (int floor = minFloor; floor <= maxFloor; floor++)
            if ((floor < original.MinFloor || floor > original.MaxFloor) && !CrossesLobbyVoid(original, floor))
                landings.Add(floor);

        // High-capacity cars own their routes. Keep a usable default for an empty
        // shaft refit if shortening cuts off the bank's original stops.
        var stops = original.Stops;
        if (HighCapacityLift.IsLarge(original.TypeId) && !stops.All(Retained))
        {
            stops = stops.Where(Retained).ToArray();
            if (stops.Length < 2) stops = [minFloor, maxFloor];
            landings.UnionWith(stops);
        }
        return original with { MinFloor = minFloor, MaxFloor = maxFloor, Stops = stops, Landings = landings.Order().ToArray() };
    }
}
