using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    public CommandResult RequestLiftService(int bankId) => Transport.RequestMaintenance(bankId);

    public long LiftServicePrice(bool faulted) => faulted ? Rules.RepairCostMinor : Rules.RepairCostMinor / 2;

    public int AvailableLiftCrew(BankDefinition bank) => StaffSummaries
        .Where(d => d.Available > 0 && DepotCanServiceBank(d.DepotRoomId, bank)).Sum(d => d.Available);

    private bool DepotCanServiceBank(long depotId, BankDefinition bank)
    {
        var room = Room(depotId);
        return room != null && HasCrew(room.DefinitionId, ServiceTaskKind.Maintenance) && !_facilities[room.Id].Paused
            && Transport.CanReach(room.Floor, room.X, bank.MinFloor, bank.X, TransportActivity.MaintenanceDuty);
    }

    // The prototype uses pooled minute allocations for lift equipment. Room work has already
    // claimed its personnel; each remaining worker can spend at most one minute per minute.
    private void ServiceElevators()
    {
        Dictionary<long, int>? pool = null;
        foreach (var bank in Transport.BanksNeedingMaintenance())
        {
            if (Transport.CheckEquipment(bank.Id) is { } warning) Notice(warning, "Warning");
            var state = Transport.MaintenanceFor(bank.Id)!;
            if (state.WorkRemaining == 0) continue;
            pool ??= StaffSummaries.Where(d => d.Available > 0).ToDictionary(d => d.DepotRoomId, d => d.Available);
            foreach (var depot in pool.Keys)
            {
                if (pool[depot] == 0 || !DepotCanServiceBank(depot, bank)) continue;
                int minutes = Math.Min(pool[depot], state.WorkRemaining);
                bool finishing = minutes == state.WorkRemaining;
                if (finishing)
                {
                    long parts = LiftServicePrice(state.Faulted);
                    if (parts > 0 && (World.CashMinor < parts
                        || !Post(depot, -parts, "Maintenance.Repair", $"Bank {bank.Id} elevator parts and service."))) continue;
                }
                Transport.ApplyMaintenance(bank.Id, minutes);
                pool[depot] -= minutes;
                if (finishing)
                {
                    Notice(state.Faulted ? $"Bank {bank.Id} repaired. Elevator service has resumed."
                        : $"Bank {bank.Id} preventive service complete.");
                    break;
                }
                state = Transport.MaintenanceFor(bank.Id)!;
            }
        }
    }

    public string LiftServiceStatus(int id)
    {
        var state = Transport.MaintenanceFor(id);
        if (state == null) return "Choose an installed bank to inspect equipment.";
        string condition = $"Equipment condition {100 - state.Wear}%.";
        if (state.WorkRemaining == 0) return condition + " Travel wears the equipment. A preventive order opens automatically at 40% condition.";
        var bank = Transport.Banks.First(b => b.Definition.Id == id).Definition;
        int crew = AvailableLiftCrew(bank);
        string title = state.Faulted ? "Equipment fault" : "Preventive service";
        string people = crew == 0 ? $"A free depot worker needs a maintenance route to floor {bank.MinFloor}, bay {bank.X + 1}."
            : $"{crew} reachable depot worker(s) available.";
        return $"{condition} {title} · {state.WorkRemaining} worker-minutes left. {people}"
            + (World.CashMinor < LiftServicePrice(state.Faulted) ? " Insufficient cash for parts." : "");
    }
}
