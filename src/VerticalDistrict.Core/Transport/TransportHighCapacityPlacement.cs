namespace VerticalDistrict.Core.Transport;

public sealed partial class TransportSystem
{
    // Match ordinary shafts: a tall hall supports a sealed pass-through but no
    // door in its open volume. All lanes share the same list of usable stops.
    public BankDefinition PrepareLargeBank(BankDefinition d)
    {
        if (HighCapacityLift.Find(d.TypeId) is not { } model || d.Stops == null ||
            d.MinFloor < ConstructionWorld.MinFloor || d.MaxFloor > ConstructionWorld.MaxFloor ||
            d.MinFloor >= d.MaxFloor) return d;
        int[] stops = model.Express ? d.Stops.ToArray() :
            Enumerable.Range(d.MinFloor, d.MaxFloor - d.MinFloor + 1)
                .Where(floor => !CrossesLobbyVoid(d, floor)).ToArray();
        return d with { Stops = stops, Landings = stops.ToArray() };
    }

    // Only the equipment and lane arrangement are specific to these two
    // designs. ValidateBank owns the shared support, space and clearance rules.
    private static CommandResult? LargeEquipmentIssue(BankDefinition d, HighCapacityLift model)
    {
        if (d.ServiceOnly || d.Capacity != model.Capacity || d.DoorTicks != model.DoorTicks ||
            d.TravelTicksPerFloor != model.TravelTicksPerFloor)
            return Fail("Capacity, speed, door time and public access must match this elevator design.");
        if (d.Stops is not { Length: >= 2 } || d.Stops[0] != d.MinFloor || d.Stops[^1] != d.MaxFloor ||
            d.Landings != null && !d.Landings.SequenceEqual(d.Stops))
            return Fail("Provide both end stops and landing doors only on served levels.");
        for (int i = 1; i < d.Stops.Length; i++)
            if (d.Stops[i] <= d.Stops[i - 1]) return Fail("Choose distinct stops in ascending order.");
        if (d.AdditionalShafts is { Length: > 3 }) return Fail("Choose between one and four parallel lanes.");
        for (int i = 0; i < (d.AdditionalShafts?.Length ?? 0); i++)
            if (d.AdditionalShafts![i] is not { } lane || lane.Id != i + 2 || lane.X != d.X + (i + 1) * model.Width)
                return Fail("Place physical shafts side by side at the full model width.");
        return null;
    }
}
