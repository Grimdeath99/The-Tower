using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    public CommandResult RequestLiftService(int bankId) => Transport.RequestMaintenance(bankId);

    public long LiftServicePrice(bool faulted) => faulted ? Rules.RepairCostMinor : Rules.RepairCostMinor / 2;

    public int AvailableLiftCrew(BankDefinition bank) => AllocateLiftCrew().ByBank.GetValueOrDefault(bank.Id);

    // Equipment work is pooled in worker-minutes. Reserve only the workers the
    // bank can use, so an unrelated depot and any spare staff can still dispatch.
    private sealed class LiftDispatch
    {
        public readonly Dictionary<long, int> ByDepot = new();
        public readonly Dictionary<int, int> ByBank = new();
    }

    private LiftDispatch AllocateLiftCrew(bool advance = false)
    {
        var assigned = new LiftDispatch();
        if (advance)
        {
            // Discover all new faults before sorting, even when a preventive job
            // on a lower-numbered bank was already waiting.
            foreach (var bank in Transport.BanksNeedingMaintenance())
                if (Transport.CheckEquipment(bank.Id) is { } warning) Notice(warning, "Warning");
        }

        RoomInstance[]? depots = null;
        long budget = World.CashMinor;
        foreach (var bank in Transport.BanksNeedingMaintenance())
        {
            var state = Transport.MaintenanceFor(bank.Id)!;
            int remaining = state.WorkRemaining;
            if (remaining == 0) remaining = LiftMaintenance.ServiceMinutes; // Warning due at the next dispatch.
            long parts = LiftServicePrice(state.Faulted);
            // If parts are unaffordable, keep the last minute outstanding and
            // let workers take other jobs rather than tying them up indefinitely.
            int needed = remaining - (budget < parts ? 1 : 0);
            if (needed <= 0) continue;
            depots ??= World.Rooms.Where(r => HasCrew(r.DefinitionId, ServiceTaskKind.Maintenance)
                    && !_facilities[r.Id].Paused && DepotOnShift(r.Id))
                .OrderBy(r => r.DefinitionId != "maintenance-shop").ThenBy(r => r.Id).ToArray();
            foreach (var depot in depots)
            {
                int reserved = assigned.ByDepot.GetValueOrDefault(depot.Id);
                int minutes = Math.Min(needed, FreeWorkers(depot.Id) - reserved);
                if (minutes <= 0 || !CanMaintainLift(depot, bank)) continue;
                bool finishing = minutes == remaining;
                if (finishing && parts > 0)
                {
                    if (advance && !Post(depot.Id, -parts, "Maintenance.Repair",
                        $"Bank {bank.Id} elevator parts and service.")) continue;
                    budget -= parts;
                }
                assigned.ByDepot[depot.Id] = reserved + minutes;
                assigned.ByBank[bank.Id] = assigned.ByBank.GetValueOrDefault(bank.Id) + minutes;
                if (advance)
                {
                    Transport.ApplyMaintenance(bank.Id, minutes);
                    if (finishing) Notice(state.Faulted ? $"Bank {bank.Id} repaired. Elevator service has resumed."
                        : $"Bank {bank.Id} preventive service complete.");
                }
                remaining -= minutes;
                needed -= minutes;
                if (needed == 0) break;
            }
            if (advance && !assigned.ByBank.ContainsKey(bank.Id)) RecallLiftWorker(bank, depots);
        }
        return assigned;
    }

    private bool CanMaintainLift(RoomInstance depot, BankDefinition bank) =>
        Transport.CanReach(depot.Floor, depot.X, bank.MinFloor, bank.X, TransportActivity.MaintenanceDuty);

    private void RecallLiftWorker(BankDefinition bank, RoomInstance[] depots)
    {
        // Recall one worker only when no eligible crew could start. A worker
        // already on the way home will be available first. Never teleport a rider.
        var eligible = depots.Where(d => CanMaintainLift(d, bank)).Select(d => d.Id).ToHashSet();
        if (eligible.Count == 0 || _people.Values.Any(p => p.Role == "Staff" && !p.IsDisplaced
            && eligible.Contains(p.RoomId) && p.Activity == PersonActivity.Returning)) return;
        var job = _serviceTasks.Values.Where(t => ServiceTaskIsClaimed(t) && t.DepotRoomId is long depot
                && eligible.Contains(depot) && t.WorkerPersonId is long id && !_people[id].IsDisplaced)
            .OrderBy(t => t.Status == ServiceTaskStatus.InProgress)
            .ThenByDescending(JobPriority).ThenByDescending(t => t.Id).FirstOrDefault();
        if (job == null) return;
        var worker = _people[job.WorkerPersonId!.Value];
        BlockUnclaimedTask(job, "Recalled for priority elevator maintenance.", recall: true);
        ReturnServiceWorker(worker);
    }

    public string LiftServiceStatus(int id)
    {
        var state = Transport.MaintenanceFor(id);
        if (state == null) return "Choose an installed bank to inspect equipment.";
        string condition = $"Equipment condition {100 - state.Wear}%.";
        if (state.WorkRemaining == 0) return condition + " Travel costs at most 1% condition per two game hours. Priority service starts at 40% condition.";
        var bank = Transport.Banks.First(b => b.Definition.Id == id).Definition;
        int crew = AvailableLiftCrew(bank);
        string title = state.Faulted ? "Priority repair" : "Priority maintenance";
        string people = crew > 0 ? $"{crew} assigned to elevator duty."
            : World.CashMinor < LiftServicePrice(state.Faulted) ? "" :
                $"Waiting for a crew with access to floor {bank.MinFloor}, bay {bank.X + 1}.";
        return $"{condition} {title} · {state.WorkRemaining} worker-minutes left. {people}"
            + (World.CashMinor < LiftServicePrice(state.Faulted) ? " Insufficient cash for parts." : "");
    }
}
