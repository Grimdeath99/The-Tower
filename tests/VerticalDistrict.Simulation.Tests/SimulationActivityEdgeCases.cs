using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class SimulationActivityEdgeCases
{
    internal static void Register(List<(string Name, Action Test)> cases, ContentCatalog catalog,
        SimulationRules rules, LocationCatalog locations)
    {
        cases.Add(("Activity edge: mutable profile inputs and projections cannot split saved rules from active transport", () =>
        {
            var incoming = new TransportRuleset().Access;
            var owned = new TransportRuleset { Access = incoming };
            incoming.Single(rule => rule.Family == TransportFamily.PublicElevator).Activities[0] = TransportActivity.WasteDuty;
            incoming[0] = new(TransportFamily.Stair, []);
            Check(owned.Allows(TransportActivity.Public, TransportFamily.PublicElevator)
                && owned.Allows(TransportActivity.Public, TransportFamily.Stair), "Profile retained caller-owned arrays.");
            var custom = owned with { Access = owned.Access.Select(rule => rule.Family == TransportFamily.PublicElevator
                ? rule with { Activities = rule.Activities.Where(activity => activity != TransportActivity.StaffCommute).ToArray() }
                : rule).ToArray() };
            custom.Validate();
            var customRestored = JsonSerializer.Deserialize<TransportRuleset>(JsonSerializer.Serialize(custom, SimulationRules.JsonOptions),
                SimulationRules.JsonOptions)!;
            customRestored.Validate();
            Check(!customRestored.Allows(TransportActivity.StaffCommute, TransportFamily.PublicElevator)
                && customRestored.Allows(TransportActivity.Public, TransportFamily.PublicElevator)
                && owned.Allows(TransportActivity.StaffCommute, TransportFamily.PublicElevator),
                "Defensive ownership prevented explicit with/new profile configuration or JSON restoration.");

            var suppliedRules = SimulationRules.Load(JsonSerializer.Serialize(rules, SimulationRules.JsonOptions), catalog);
            var game = OfficeCommuteScenario.Create(catalog, suppliedRules, locations, officeCount: 1, elevatorCapacity: 8);
            Until(game, () => game.Transport.Journeys.Any(journey => journey.State == JourneyState.Riding), 1200);
            var before = game.Serialize();
            var exposed = suppliedRules.Transport.Access;
            exposed.Single(rule => rule.Family == TransportFamily.PublicElevator).Activities[0] = TransportActivity.WasteDuty;
            game.Rules.Transport.Access[0] = new(TransportFamily.Stair, []);
            var view = game.Transport.Ruleset.Access;
            view.Single(rule => rule.Family == TransportFamily.PublicElevator).Activities[0] = TransportActivity.WasteDuty;
            Check(before == game.Serialize() && game.Transport.CanReach(0, 27, 1, 27, TransportActivity.Public),
                "Changing a profile projection altered the save fingerprint or authoritative access.");
            var resumed = GameSession.Deserialize(catalog, suppliedRules, locations, before);
            game.Advance(900); resumed.Advance(900);
            Check(game.Serialize() == resumed.Serialize(), "A moving session resumed with a different activity table.");
        }));

        cases.Add(("Activity edge: busy reachable depot explains blocked work while an unreachable depot remains free", () =>
        {
            var game = new GameSession(catalog, rules, locations);
            Must(game.World.BuildFloor(1)); Build(game, "lobby", 0, 0);
            var freeDepot = Build(game, "service-room", 8, 0);
            var reachableDepot = Build(game, "service-room", 16, 1);
            Must(game.SetStaff(freeDepot, 1)); Must(game.SetStaff(reachableDepot, 1));
            var first = Build(game, "office", 0, 1); var second = Build(game, "office", 6, 1);
            Must(game.SetOpen(first, false)); Must(game.SetOpen(second, false));
            Must(game.Transport.InstallBank(new(1, 27, 0, 1, [0, 1]), rules.ElevatorCostMinor));
            var worn = game.CaptureSnapshot();
            worn = worn with { Operations = worn.Operations.Select(operation => operation.RoomId == first || operation.RoomId == second
                ? operation with { Condition = 50 } : operation).ToArray() };
            game = GameSession.Deserialize(catalog, rules, locations, JsonSerializer.Serialize(worn, SimulationRules.JsonOptions));
            Must(game.RepairRoom(first));
            var firstTask = game.ServiceTaskForRoom(first)!;
            Check(firstTask.DepotRoomId == reachableDepot && game.StaffSummaries.Single(depot => depot.DepotRoomId == freeDepot).Available == 1,
                "Fixture must keep a free but duty-disconnected depot alongside a busy reachable depot.");
            Check(game.DiagnoseServiceAccess(second, TransportActivity.MaintenanceDuty).Status == RouteStatus.Reachable,
                "Physical duty diagnostics must remain separate from temporary worker allocation.");
            Check(!game.RepairRoom(second).Success, "Busy depot accepted a second simultaneous worker.");
            var blocked = game.ServiceTaskForRoom(second)!;
            Check(blocked.Status == ServiceTaskStatus.Blocked && blocked.WorkerPersonId == null
                && blocked.Reason.Contains("busy", StringComparison.OrdinalIgnoreCase)
                && !blocked.Reason.Contains("operational route is connected", StringComparison.OrdinalIgnoreCase),
                "Blocked work displayed a positive connectivity reason instead of the unavailable worker.");
            Check(game.World.Ledger.All(entry => entry.Category != "Maintenance.Repair") && game.OperationFor(second)!.Condition == 50,
                "Waiting work charged materials or repaired remotely.");
            var resumed = GameSession.Deserialize(catalog, rules, locations, game.Serialize());
            for (var tick = 0; tick < 2400 && game.ServiceTasks.Single(task => task.Id == blocked.Id).Status != ServiceTaskStatus.Completed; tick++)
            { game.Step(); resumed.Step(); }
            var completed = game.ServiceTasks.Single(task => task.Id == blocked.Id);
            Check(game.Serialize() == resumed.Serialize() && completed.Status == ServiceTaskStatus.Completed
                && completed.DepotRoomId == reachableDepot && completed.Id == blocked.Id,
                "Released worker did not recover the original blocked task through its actual depot.");
            Check(game.World.Ledger.Count(entry => entry.Category == "Maintenance.Repair" && entry.EntityId == second) == 1,
                "Recovered work charged repair materials zero or multiple times.");
        }));

        long Build(GameSession game, string id, int x, int floor)
        { var result = game.BuildRoom(id, x, floor); Must(result); return result.EntityId!.Value; }
    }
    private static void Until(GameSession game, Func<bool> done, int maximum)
    {
        for (var i = 0; i < maximum && !done(); i++) game.Step();
        Check(done(), "Activity fixture did not reach its expected state.");
    }
    private static void Must(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool value, string message)
    { if (!value) throw new InvalidOperationException(message); }
}
