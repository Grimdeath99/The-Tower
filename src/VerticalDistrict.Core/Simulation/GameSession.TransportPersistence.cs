using System.Text.Json.Nodes;
using System.Text.Json;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    private static string LegacyPlacementRulesFingerprint(SimulationRules rules)
    {
        var legacy = JsonSerializer.SerializeToNode(rules, SimulationRules.JsonOptions)!.AsObject();
        legacy["transport"]!.AsObject().Remove("placement");
        legacy["transport"]!.AsObject().Remove("localStopsAtEveryFloor");
        legacy["transport"]!.AsObject().Remove("expressStopsAtEveryFloor");
        legacy["transport"]!.AsObject().Remove("escalatorIncludesReturnLane");
        return Fingerprint(legacy);
    }

    private static void UpgradeLegacyPlacementJson(JsonObject root)
    {
        Require(root["transport"] is JsonObject, "Missing legacy transport placement state.");
        var transport = root["transport"]!.AsObject();
        Require(transport["schemaVersion"]?.GetValue<int>() == 3 && transport["banks"] is JsonArray,
            "Legacy placement requires its original transport schema.");
        foreach (var node in transport["banks"]!.AsArray())
        {
            Require(node is JsonObject && node["definition"] is JsonObject, "Missing legacy bank definition.");
            var definition = node!["definition"]!.AsObject();
            Require(!definition.ContainsKey("landings") && !definition.ContainsKey("typeId"),
                "A historical bank cannot contain newer installation placement state.");
            Require(definition["minFloor"] is JsonValue minimumNode && minimumNode.TryGetValue<int>(out _)
                && definition["maxFloor"] is JsonValue maximumNode && maximumNode.TryGetValue<int>(out _)
                && definition["serviceOnly"] is JsonValue serviceNode && serviceNode.TryGetValue<bool>(out _),
                "Missing or invalid legacy bank extent and access fields.");
            var minimum = definition["minFloor"]!.GetValue<int>();
            var maximum = definition["maxFloor"]!.GetValue<int>();
            Require(minimum >= ConstructionWorld.MinFloor && maximum <= ConstructionWorld.MaxFloor && minimum < maximum,
                "Invalid legacy bank extent.");
            definition["landings"] = JsonSerializer.SerializeToNode(Enumerable.Range(minimum, maximum - minimum + 1).ToArray());
            definition["typeId"] = definition["serviceOnly"]!.GetValue<bool>() ? "service" : "local";
        }
        transport["schemaVersion"] = 4;
    }

    private static string LegacyTransportRulesFingerprint(SimulationRules rules)
    {
        var legacy = JsonSerializer.SerializeToNode(rules, SimulationRules.JsonOptions)!.AsObject();
        legacy.Remove("transport");
        return Fingerprint(legacy);
    }

    private static void UpgradeLegacyActivityJson(JsonObject root, TransportRuleset profile, bool legacyManagement)
    {
        Require(root["transport"] is JsonObject && root["people"] is JsonArray, "Missing legacy activity owners.");
        var transport = root["transport"]!.AsObject();
        Require(transport["schemaVersion"]?.GetValue<int>() == 2 && transport["journeys"] is JsonArray
            && transport["banks"] is JsonArray && transport["stairs"] is JsonArray, "Legacy activity requires original transport state.");
        var people = root["people"]!.AsArray().OfType<JsonObject>().ToArray();
        var tasks = root["management"]?["services"]?["tasks"]?.AsArray().OfType<JsonObject>().ToArray() ?? [];
        foreach (var node in transport["journeys"]!.AsArray())
        {
            Require(node is JsonObject, "Missing legacy activity journey.");
            var journey = node!.AsObject();
            Require(!journey.ContainsKey("activity") && !journey.ContainsKey("legacyTraversalAdmission"),
                "A historical journey cannot contain newer activity admission state.");
            var personId = journey["personId"]?.GetValue<long>() ?? 0;
            var person = people.FirstOrDefault(p => p["id"]?.GetValue<long>() == personId);
            Require(person != null, "A legacy journey has no person.");
            var staff = person["role"]?.GetValue<string>() == "Staff";
            Require(journey["service"]?.GetValue<bool>() == staff, "Legacy transport access disagrees with its owner.");
            var activity = TransportActivity.Public;
            if (staff)
            {
                var task = tasks.Where(t => t["workerPersonId"]?.GetValue<long>() == personId)
                    .OrderByDescending(t => t["updatedTick"]?.GetValue<long>() ?? 0)
                    .ThenByDescending(t => t["id"]?.GetValue<long>() ?? 0).FirstOrDefault();
                var cleaning = task?["kind"]?.GetValue<string>() is "Cleaning" or "CleaningAndMaintenance"
                    || legacyManagement && person["activity"]?.GetValue<string>() is "Arriving" or "Working";
                activity = cleaning ? TransportActivity.HousekeepingDuty : TransportActivity.MaintenanceDuty;
            }
            journey["activity"] = activity.ToString();
            journey["legacyTraversalAdmission"] = false;
            var state = journey["state"]?.GetValue<string>();
            if (!staff || state is not ("Walking" or "Waiting" or "Riding" or "Unreachable")) continue;
            journey["routeVersion"] = -1;
            var route = journey["route"] as JsonArray;
            var index = journey["legIndex"]?.GetValue<int>() ?? -1;
            Require(route != null && index >= 0 && index <= route.Count, "Invalid legacy activity route.");
            if (index == route.Count) continue;
            var leg = route[index]!.AsObject();
            if (state == "Riding" && leg["kind"]?.GetValue<string>() == "Elevator")
            {
                var bankId = leg["bankId"]?.GetValue<int>();
                var bank = transport["banks"]!.AsArray().OfType<JsonObject>()
                    .FirstOrDefault(b => b["definition"]?["id"]?.GetValue<int>() == bankId);
                Require(bank != null, "Legacy rider has no bank.");
                var family = bank["definition"]!["serviceOnly"]!.GetValue<bool>() ? TransportFamily.ServiceElevator : TransportFamily.PublicElevator;
                journey["legacyTraversalAdmission"] = !profile.Allows(activity, family);
            }
            if (state == "Walking" && leg["kind"]?.GetValue<string>() == "Stair")
            {
                var lower = Math.Min(leg["fromFloor"]!.GetValue<int>(), leg["toFloor"]!.GetValue<int>());
                var x = leg["fromX"]!.GetValue<int>();
                var stair = transport["stairs"]!.AsArray().OfType<JsonObject>()
                    .FirstOrDefault(s => s["lowerFloor"]?.GetValue<int>() == lower && s["x"]?.GetValue<int>() == x);
                Require(stair != null, "Legacy traversal has no physical connection.");
                var family = stair["direction"]!.GetValue<int>() == 0 ? TransportFamily.Stair : TransportFamily.Escalator;
                journey["legacyTraversalAdmission"] = !profile.Allows(activity, family);
            }
        }
        transport["schemaVersion"] = 3;
    }

    // Historical sessions contain exactly one car per bank. Hydration is deliberately limited to
    // absent new fields: relabeling a current multi-car save as an old version is not a migration.
    private static void UpgradeLegacyTransportJson(JsonObject transport)
    {
        Require(transport["schemaVersion"]?.GetValue<int>() == 1, "Legacy sessions require their original transport schema.");
        Require(transport["banks"] is JsonArray && transport["journeys"] is JsonArray, "Missing legacy transport collections.");
        foreach (var node in transport["banks"]!.AsArray())
        {
            Require(node is JsonObject, "Missing legacy bank.");
            var bank = node!.AsObject();
            Require(bank["definition"] is JsonObject && bank["car"] is JsonObject && !bank.ContainsKey("additionalCars"), "Invalid legacy bank state.");
            var definition = bank["definition"]!.AsObject();
            var car = bank["car"]!.AsObject();
            Require(!definition.ContainsKey("additionalShafts") && !car.ContainsKey("carId") && !car.ContainsKey("isOutOfService"),
                "Legacy banks cannot contain newer car or shaft state.");
            definition["additionalShafts"] = null;
            car["carId"] = 1;
            car["isOutOfService"] = false;
            bank["additionalCars"] = new JsonArray();
        }
        foreach (var node in transport["journeys"]!.AsArray())
        {
            Require(node is JsonObject, "Missing legacy journey.");
            var journey = node!.AsObject();
            Require(!journey.ContainsKey("assignedCarId") && !journey.ContainsKey("completedRides") && journey["route"] is JsonArray,
                "Legacy journeys cannot contain newer dispatch state.");
            var index = journey["legIndex"]?.GetValue<int>() ?? -1;
            var route = journey["route"]!.AsArray();
            Require(index >= 0 && index <= route.Count, "Invalid legacy route progress.");
            var assigned = journey["state"]?.GetValue<string>() is "Waiting" or "Riding";
            var completed = 0;
            for (var legIndex = 0; legIndex < route.Count; legIndex++)
            {
                Require(route[legIndex] is JsonObject, "Missing legacy route leg.");
                var leg = route[legIndex]!.AsObject();
                Require(!leg.ContainsKey("carId"), "Legacy routes cannot contain newer car assignments.");
                var elevator = leg["kind"]?.GetValue<string>() == "Elevator";
                // Previous legs are historical receipts of a completed ride, not live assignments.
                leg["carId"] = elevator && (legIndex < index || legIndex == index && assigned) ? 1 : 0;
                if (elevator && legIndex < index) completed++;
            }
            journey["assignedCarId"] = assigned ? JsonValue.Create(1) : null;
            journey["completedRides"] = completed;
        }
        transport["schemaVersion"] = 2;
    }
}
