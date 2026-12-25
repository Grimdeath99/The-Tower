namespace VerticalDistrict.Core.Transport;

public sealed partial class TransportSystem
{
    // A car stays connected to the same feeder through the whole trip. An
    // escalator's physical key is its lower landing. Banks have positive IDs.
    internal readonly record struct Drive(int Bank, int Car, int Floor, int X, int Kilowatts = 4);
    internal bool HasLargeBanks => _banks.Values.Any(b => HighCapacityLift.IsLarge(b.Definition.TypeId));
    private static Drive Feed(Bank bank, Car car) =>
        new(bank.Definition.Id, car.Id, bank.Definition.Stops[0], car.X, HighCapacityLift.Find(bank.Definition.TypeId)?.Power ?? 4);
    private static Drive Feed(StairDefinition link) => new(0, 0, link.LowerFloor, link.X);

    internal IEnumerable<Drive> Drives()
    {
        foreach (var bank in _banks.Values)
        {
            if (bank.OutOfService) continue;
            foreach (var car in bank.Cars.Values)
                if (!car.OutOfService && car.NeedsDrive) yield return Feed(bank, car);
        }
        foreach (var link in _stairs.Where(link => link.Direction != 0).OrderBy(link => link.LowerFloor).ThenBy(link => link.X))
            yield return Feed(link);
    }

    internal void ApplyPower(IReadOnlySet<Drive> outages)
    {
        bool changed = false;
        List<(Bank, Car)>? changes = null;
        foreach (var bank in _banks.Values)
        foreach (var car in bank.Cars.Values)
        {
            bool lost = outages.Contains(Feed(bank, car));
            if (car.PowerLost == lost) continue;
            car.PowerLost = lost;
            (changes ??= []).Add((bank, car));
            changed = true;
        }
        for (int i = 0; i < _stairs.Count; i++)
        {
            var link = _stairs[i];
            if (link.Direction == 0) continue;
            bool lost = outages.Contains(Feed(link));
            if (link.PowerLost == lost) continue;
            _stairs[i] = link with { PowerLost = lost };
            changed = true;
        }
        if (changed) Changed();
        // Replanning a boarding rider must see the final state of every drive.
        if (changes == null) return;
        foreach (var (bank, car) in changes) ApplyCarAvailability(bank, car);
        foreach (var bank in changes.Where(p => !IsUnavailable(p.Item1, p.Item2)).Select(p => p.Item1).Distinct())
            ReleaseWaitingAssignments(bank);
    }
}
