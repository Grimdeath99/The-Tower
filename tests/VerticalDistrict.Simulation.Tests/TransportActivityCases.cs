using System.Text.Json;
using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class TransportActivityCases
{
    internal static void Register(List<(string Name, Action Test)> cases, ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
    {
        long Build(GameSession game, string id, int x, int floor)
        { var result = game.BuildRoom(id, x, floor); Must(result); return result.EntityId!.Value; }
        GameSession Wear(GameSession game, long room)
        {
            var snapshot = game.CaptureSnapshot();
            snapshot = snapshot with { Operations = snapshot.Operations.Select(op => op.RoomId == room
                ? op with { Condition = 50, Cleanliness = 50 } : op).ToArray() };
            return GameSession.Deserialize(catalog, rules, locations, JsonSerializer.Serialize(snapshot, SimulationRules.JsonOptions));
        }
        cases.Add(("Activity access: public-only lift blocks real duty work until a permitted connection is built", () =>
        {
            var game = new GameSession(catalog, rules, locations, sandbox: true);
            Must(game.World.BuildFloor(1)); Build(game, "lobby", 0, 0); Build(game, "service-room", 8, 0);
            var office = Build(game, "office", 0, 1); Must(game.SetOpen(office, false));
            Must(game.Transport.InstallBank(new(1, 27, 0, 1, [0, 1]), rules.ElevatorCostMinor));
            game = Wear(game, office);
            var before = game.Serialize();
            Check(game.IsAccessible(office) && game.DiagnoseServiceAccess(office).Status == RouteStatus.AccessDenied,
                "Public connectivity was incorrectly accepted as a duty route.");
            Check(game.Serialize() == before, "Permission inspection mutated the session.");
            Check(!game.RepairRoom(office).Success && game.People.All(p => p.Role != "Staff"), "Forbidden work spawned a worker.");
            var task = game.ServiceTaskForRoom(office)!;
            Check(task.Status == ServiceTaskStatus.Blocked && !game.World.Ledger.Any(e => e.Category.StartsWith("Maintenance.")),
                "Blocked work changed materials or ownership.");
            Check(game.DemandFor(office).Reasons.Contains("Maintenance cannot reach this floor."), "Missing duty route had no live complaint reason.");
            Must(game.Transport.InstallBank(new(2, 25, 0, 1, [0, 1], ServiceOnly: true), rules.ElevatorCostMinor));
            Must(game.RepairRoom(office));
            Check(game.ServiceTaskForRoom(office)!.Id == task.Id, "Recovery replaced the existing task.");
            var worker = game.ServiceTaskForRoom(office)!.WorkerPersonId!.Value;
            Check(game.Transport.JourneyFor(worker)!.Activity == TransportActivity.HousekeepingDuty
                && game.Transport.JourneyFor(worker)!.RemainingRoute!.Where(leg => leg.Kind == RouteKind.Elevator).All(leg => leg.BankId == 2),
                "Combined service acquired public-elevator permission.");
            Check(!game.DemandFor(office).Reasons.Contains("Maintenance cannot reach this floor."), "Corrected access retained a stale warning.");
            var resumed = GameSession.Deserialize(catalog, rules, locations, game.Serialize());
            for (var second = 0; second < 2400 && game.People.Any(p => p.Id == worker); second++) { game.Step(); resumed.Step(); }
            Check(game.Serialize() == resumed.Serialize() && game.People.All(p => p.Id != worker)
                && game.ServiceTasks.Single(job => job.Id == task.Id).Status == ServiceTaskStatus.Completed,
                "Duty worker did not finish and return with exact saved continuation.");
            Check(game.World.Ledger.Count(e => e.EntityId == office && e.Category == "Maintenance.Cleaning") == 1
                && game.World.Ledger.Count(e => e.EntityId == office && e.Category == "Maintenance.Repair") == 1, "Material charges were not exactly once.");
        }));
        cases.Add(("Activity access: staff commute reaches an upstairs depot before a separate duty route starts", () =>
        {
            var game = new GameSession(catalog, rules, locations, sandbox: true);
            Must(game.World.BuildFloor(1)); Must(game.World.BuildFloor(2)); Build(game, "lobby", 0, 0);
            var depot = Build(game, "service-room", 8, 1); var office = Build(game, "office", 0, 2);
            Must(game.SetOpen(office, false));
            Must(game.Transport.InstallBank(new(1, 27, 0, 1, [0, 1]), rules.ElevatorCostMinor));
            Must(game.Transport.InstallBank(new(2, 25, 1, 2, [1, 2], ServiceOnly: true), rules.ElevatorCostMinor));
            game = Wear(game, office);
            Check(game.IsAccessible(depot, TransportActivity.StaffCommute) && !game.IsAccessible(depot, TransportActivity.HousekeepingDuty),
                "Commute and duty access were conflated.");
            Check(!game.IsAccessible(office, true) && game.DiagnoseServiceAccess(office).Status == RouteStatus.Reachable
                && game.StaffSummaries.Single().Available > 0, "Duty coverage incorrectly required a duty route from the street.");
            Must(game.RepairRoom(office));
            var task = game.ServiceTaskForRoom(office)!; var worker = task.WorkerPersonId!.Value;
            Check(game.Transport.JourneyFor(worker)!.Floor == 1 && game.Transport.JourneyFor(worker)!.Activity == TransportActivity.HousekeepingDuty,
                "Dispatched worker did not start their actual duty at the depot.");
            for (var second = 0; second < 2400 && game.People.Any(p => p.Id == worker); second++) game.Step();
            Check(game.ServiceTasks.Single(job => job.Id == task.Id).Status == ServiceTaskStatus.Completed
                && game.People.All(p => p.Id != worker), "Valid duty-only upstairs service failed to return to its depot.");
        }));
        cases.Add(("Activity profile: content requires explicit valid transport definitions", () =>
        {
            var current = JsonSerializer.Serialize(rules, SimulationRules.JsonOptions);
            foreach (var change in new Action<JsonNode>[] {
                node => node.AsObject().Remove("transport"),
                node => node["transport"]!["stairTravelTicks"] = 0,
                node => node["transport"]!["access"]![0]!["family"] = "InvisibleLift",
                node => node["transport"]!["access"]![0]!["activities"] = new JsonArray("Public", "Public") })
            {
                var node = JsonNode.Parse(current)!; change(node);
                try { SimulationRules.Load(node.ToJsonString(), catalog); }
                catch (ContentValidationException) { continue; }
                throw new Exception("Malformed transport profile was silently accepted.");
            }
        }));
    }
    private static void Must(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool value, string message) { if (!value) throw new Exception(message); }
}
