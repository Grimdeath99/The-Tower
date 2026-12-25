using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class LiftPriorityCases
{
    public static void Register(List<(string Name, Action Test)> cases, ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
    {
        (GameSession Game, long Room) Tower(string crew, int wear, bool upstairs = false)
        {
            var g = new GameSession(catalog, rules, locations, sandbox: true);
            Pass(g.World.BuildFloor(1));
            Pass(g.BuildRoom("lobby", 0, 0));
            Pass(g.Transport.InstallBank(new(1, 28, 0, 1, [0, 1]), rules.ElevatorCostMinor));
            for (int floor = 0; floor <= (upstairs ? 1 : 0); floor++)
            {
                var depot = g.BuildRoom(crew, 8, floor);
                Pass(depot);
                Pass(g.SetStaff(depot.EntityId!.Value, 1));
            }
            var office = g.BuildRoom("office", 20, upstairs ? 1 : 0);
            Pass(office);
            long room = office.EntityId!.Value;
            Pass(g.SetOpen(room, false));
            g.Advance(20); // Fit out the shop before the first dispatch.

            var snapshot = g.CaptureSnapshot();
            var bank = snapshot.Transport.Banks.Single();
            snapshot.Transport.Banks[0] = bank with { LiftMaintenance = new(wear, 0, null, false) };
            int index = Array.FindIndex(snapshot.Operations, op => op.RoomId == room);
            var operation = snapshot.Operations[index];
            snapshot.Operations[index] = crew == "service-room"
                ? operation with { Cleanliness = 50 } : operation with { Condition = 50 };
            return (GameSession.Deserialize(catalog, rules, locations,
                JsonSerializer.Serialize(snapshot, SimulationRules.JsonOptions)), room);
        }

        foreach (var crew in new[] { "service-room", "maintenance-shop" })
        {
            cases.Add(($"Lift priority: {crew} serves the bank before competing room work", () =>
            {
                bool manual = crew == "service-room";
                var (g, room) = Tower(crew, manual ? 20 : LiftMaintenance.WarningWear);
                if (manual)
                {
                    Pass(g.RequestLiftService(1));
                    Check(!g.RepairRoom(room).Success && g.ServiceTaskForRoom(room) is { WorkerPersonId: null },
                        "A room command bypassed elevator priority between dispatch ticks.");
                }
                for (int minute = 1; minute < LiftMaintenance.ServiceMinutes; minute++)
                {
                    g.Advance((int)(minute * 60 - g.Tick));
                    Check(g.Transport.MaintenanceFor(1)!.WorkRemaining == LiftMaintenance.ServiceMinutes - minute,
                        $"A competing room job took the elevator worker in minute {minute}.");
                    Check(g.ServiceTaskForRoom(room) is { WorkerPersonId: null } && !g.People.Any(p => p.Role == "Staff"),
                        "A worker was dispatched to a room while still servicing a bank.");
                }
                g.Advance(120);
                Check(g.Transport.MaintenanceFor(1) is { Wear: 0, WorkRemaining: 0 }
                    && g.ServiceTaskForRoom(room)?.WorkerPersonId != null, "Room work failed to resume after lift service.");
            }));
        }

        cases.Add(("Lift priority: a fault takes the sole crew before preventive work and cleaning", () =>
        {
            var (g, room) = Tower("service-room", 20);
            Pass(g.RequestLiftService(1));
            Pass(g.Transport.InstallBank(new(2, 34, 0, 1, [0, 1]), rules.ElevatorCostMinor));
            Pass(g.Transport.SetBankOutOfService(2, true));
            var snapshot = g.CaptureSnapshot();
            snapshot.Transport.Banks[1] = snapshot.Transport.Banks[1] with
            {
                LiftMaintenance = new(100, LiftMaintenance.RepairMinutes, g.Tick, true)
            };
            g = GameSession.Deserialize(catalog, rules, locations, JsonSerializer.Serialize(snapshot, SimulationRules.JsonOptions));
            var before = g.Serialize();
            Check(g.StaffSummaries.Single() is { Available: 0, Working: 1, ElevatorCrew: 1 }
                && g.LiftServiceStatus(2).Contains("1 assigned") && before == g.Serialize(), "Incorrect crew preview or preview side effect.");
            g.Advance(60 - (int)(g.Tick % 60));
            Check(g.Transport.MaintenanceFor(2)!.WorkRemaining == LiftMaintenance.RepairMinutes - 1
                && g.Transport.MaintenanceFor(1)!.WorkRemaining == LiftMaintenance.ServiceMinutes
                && g.ServiceTaskForRoom(room) is { WorkerPersonId: null }, "The sole worker was double-booked or skipped a fault.");
        }));

        cases.Add(("Lift priority: a new bank order recalls a busy janitor and preserves the room job", () =>
        {
            var (g, room) = Tower("service-room", 20);
            Pass(g.RepairRoom(room));
            var original = g.ServiceTaskForRoom(room)!;
            g.Advance(2);
            Check(original.WorkerPersonId is long worker && g.Transport.JourneyFor(worker)?.State == JourneyState.Walking,
                "The janitor should be walking to a room before ordering lift service.");
            Pass(g.RequestLiftService(1));
            g.Advance(98);
            Check(g.Transport.MaintenanceFor(1)!.WorkRemaining < LiftMaintenance.ServiceMinutes
                && g.ServiceTaskForRoom(room) is { WorkerPersonId: null } waiting && waiting.Id == original.Id,
                "The busy janitor did not give the elevator priority or lost the original ticket.");
            var resumed = GameSession.Deserialize(catalog, rules, locations, g.Serialize());
            resumed.Advance(1200);
            Check(resumed.Transport.MaintenanceFor(1)!.WorkRemaining == 0
                && resumed.ServiceTasks.Single(t => t.Id == original.Id).Status == ServiceTaskStatus.Completed,
                "The recalled janitor did not complete both orders across save/load.");
        }));

        cases.Add(("Lift priority: a maintenance crew resumes only the unfinished repair time after reload", () =>
        {
            var (g, room) = Tower("maintenance-shop", 20);
            Pass(g.RepairRoom(room));
            g.Advance(120);
            var active = g.ServiceTaskForRoom(room)!;
            Check(active.Status == ServiceTaskStatus.InProgress, "Expected a crew repairing the room on site.");
            Pass(g.RequestLiftService(1));
            g.Advance(60 - (int)(g.Tick % 60));
            var paused = g.ServiceTaskForRoom(room)!;
            Check(paused.WorkerPersonId == null && paused.PausedWorkSeconds > 0
                && paused.PausedWorkSeconds == active.WorkDueTick - g.Tick, "Recall lost the remaining repair time.");
            var resumed = GameSession.Deserialize(catalog, rules, locations, g.Serialize());
            for (int i = 0; i < 1200 && !resumed.IsRoomBeingServiced(room); i++) resumed.Step();
            var job = resumed.ServiceTaskForRoom(room)!;
            Check(resumed.Transport.MaintenanceFor(1)!.WorkRemaining == 0 && job.Id == active.Id
                && job.WorkDueTick - resumed.Tick == paused.PausedWorkSeconds, "An interrupted repair restarted from scratch.");
        }));

        cases.Add(("Lift priority: an upstairs crew without a maintenance route can still clean its own floor", () =>
        {
            var (g, room) = Tower("service-room", 20, upstairs: true);
            Pass(g.RequestLiftService(1));
            g.Advance(40);
            var upstairs = g.World.Rooms.Single(r => r.DefinitionId == "service-room" && r.Floor == 1);
            Check(g.Transport.MaintenanceFor(1)!.WorkRemaining == LiftMaintenance.ServiceMinutes - 1
                && g.ServiceTaskForRoom(room) is { WorkerPersonId: not null } job && job.DepotRoomId == upstairs.Id,
                "The lift reserved a janitor who could not reach its lowest landing.");
        }));

        cases.Add(("Lift priority: only one of two workers is reserved for the last minute of service", () =>
        {
            var (g, room) = Tower("service-room", 20);
            Pass(g.RequestLiftService(1));
            g.Advance(60 * (LiftMaintenance.ServiceMinutes - 1) - (int)g.Tick);
            Check(g.Transport.MaintenanceFor(1)!.WorkRemaining == 1, "Expected one worker-minute remaining.");
            Pass(g.SetStaff(g.StaffSummaries.Single().DepotRoomId, 2));
            Pass(g.RepairRoom(room));
            g.Advance(60);
            Check(g.Transport.MaintenanceFor(1)!.WorkRemaining == 0 && g.ServiceTaskForRoom(room)?.WorkerPersonId != null,
                "A spare janitor should clean while the first finishes servicing the elevator.");
        }));
    }

    private static void Pass(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool success, string message) { if (!success) throw new Exception(message); }
}
