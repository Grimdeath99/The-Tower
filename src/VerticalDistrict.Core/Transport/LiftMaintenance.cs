namespace VerticalDistrict.Core.Transport;

public sealed record LiftMaintenance(int Wear, int WorkRemaining, long? WarnedAt, bool Faulted)
{
    public const int WarningWear = 60, ServiceMinutes = 10, RepairMinutes = 30;
    internal static readonly LiftMaintenance New = new(0, 0, null, false);
}

public sealed partial class TransportSystem
{
    public LiftMaintenance? MaintenanceFor(int id) => _banks.GetValueOrDefault(id)?.Maintenance;

    internal IEnumerable<BankDefinition> BanksNeedingMaintenance() => _banks.Values
        .Where(b => b.Maintenance.WorkRemaining > 0 || b.Maintenance.Wear >= LiftMaintenance.WarningWear)
        .OrderByDescending(b => b.Maintenance.Faulted).ThenBy(b => b.Definition.Id).Select(b => b.Definition);

    internal CommandResult RequestMaintenance(int id)
    {
        if (!_banks.TryGetValue(id, out var bank)) return Fail("Select an installed elevator bank.");
        if (bank.Maintenance.WorkRemaining > 0) return Fail("This bank already has a maintenance order.");
        if (bank.Maintenance.Wear == 0) return Fail("The equipment is in new condition.");
        bank.Maintenance = bank.Maintenance with { WorkRemaining = LiftMaintenance.ServiceMinutes };
        return Ok("Preventive service ordered. An available depot crew needs a maintenance route to the lowest shaft landing.");
    }

    internal string? CheckEquipment(int id)
    {
        var bank = _banks[id];
        var state = bank.Maintenance;
        if (state.Wear < LiftMaintenance.WarningWear || state.Faulted) return null;
        if (state.WarnedAt == null)
        {
            bank.Maintenance = state with { WarnedAt = CurrentTick,
                WorkRemaining = state.WorkRemaining > 0 ? state.WorkRemaining : LiftMaintenance.ServiceMinutes };
            return $"Bank {id} needs preventive service. Open Transport and provide a free depot worker with access to floor {bank.Definition.MinFloor}.";
        }
        // A busy bank always gives at least an hour of warning before an equipment fault.
        if (bank.OutOfService || state.Wear < 100 || CurrentTick - state.WarnedAt.Value < 3600) return null;
        bank.Maintenance = state with { Faulted = true, WorkRemaining = LiftMaintenance.RepairMinutes };
        SetBankOutOfService(id, true);
        return $"Equipment fault at bank {id}. Cars land safely. A depot crew needs {LiftMaintenance.RepairMinutes} worker-minutes to restore service.";
    }

    internal void ApplyMaintenance(int id, int minutes)
    {
        var bank = _banks[id];
        var state = bank.Maintenance;
        int remaining = state.WorkRemaining - minutes;
        if (remaining > 0) bank.Maintenance = state with { WorkRemaining = remaining };
        else
        {
            bank.Maintenance = LiftMaintenance.New;
            if (state.Faulted) SetBankOutOfService(id, false);
        }
    }
}
