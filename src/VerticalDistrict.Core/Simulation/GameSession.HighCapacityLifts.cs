using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed record LargeBankReport(HighCapacityLift Spec, int Lanes, int Seats, int Onboard, int Waiting,
    long OldestWaitTicks, int EnabledPower, long ConstructionMinor, long DailyUpkeepMinor,
    IReadOnlyList<CarView> Cars);

public sealed partial class GameSession
{
    public bool LargeBanksUnlocked => World.Rank >= 3 && !ExpansionRestricted && !CareerEnded;

    public CommandResult PreviewLargeBank(BankDefinition bank)
    {
        if (!HighCapacityLift.IsLarge(bank.TypeId)) return new(false, "Choose a high-capacity elevator.");
        return Transport.ValidateInstallBank(Transport.PrepareLargeBank(bank));
    }

    public CommandResult BuildLargeBank(BankDefinition bank)
    {
        if (!HighCapacityLift.IsLarge(bank.TypeId)) return new(false, "Choose a high-capacity elevator.");
        var result = Transport.InstallBank(Transport.PrepareLargeBank(bank));
        if (result.Success) ResetGrid();
        return result;
    }

    public LargeBankReport? InspectLargeBank(int bankId)
    {
        if (InspectBank(bankId) is not { } view ||
            HighCapacityLift.Find(view.Bank.Definition.TypeId) is not { } spec) return null;
        var d = view.Bank.Definition;
        int lanes = 1 + (d.AdditionalShafts?.Length ?? 0);
        int installed = view.Cars.Count;
        int enabled = view.Bank.IsOutOfService ? 0 : view.Cars.Count(c => !c.IsOutOfService);
        return new(spec, lanes, installed * spec.Capacity, view.Cars.Sum(c => c.PassengerCount), view.Bank.WaitingCount,
            view.HallCalls.Select(q => (long)q.OldestWaitTicks).DefaultIfEmpty().Max(), enabled * spec.Power,
            spec.CostMinor(d.MinFloor, d.MaxFloor, lanes, 0) + installed * spec.CarMinor, installed * spec.DailyUpkeepMinor, view.Cars);
    }
}
