using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Persistence.Tests;

internal sealed class ActivityPersistenceCases(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
{
    public (string Name, Action Test)[] Cases() =>
    [
        ("Genuine old housekeeping queue adopts duty access without boarding a public car", MigrateWaiting),
        ("Genuine old public-car duty rider keeps its exact physical ride until the safe stop", MigrateRiding),
        ("Genuine combined cleaning and maintenance journey maps to housekeeping without changing its work", MigrateCombined),
        ("Genuine old duty escalator traversal drains only its current leg before access replanning", MigrateEscalator),
        ("Legacy escalator cancellation retains its physical traversal and exact continuation", CancelLegacyTraversal),
        ("Corrected service-bank activity resumes exactly and rejects forged activity/admission", CurrentActivity),
        ("Activity schema boundaries and transport-inclusive rule fingerprints are strict", ProfileBoundary),
        ("Invalid activity candidates preserve both last-good saves and the live session", LastGoodActivity)
    ];

    private GameSession Read(string json, SimulationRules? profile = null) => GameSession.Deserialize(catalog, profile ?? rules, locations, json);
    private static JsonObject Node(string json) => JsonNode.Parse(json)!.AsObject();
    private static string Fixture(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name + ".json"));
    private static JsonObject Journey(JsonObject root, long id = 9) => root["transport"]!["journeys"]!.AsArray()
        .OfType<JsonObject>().Single(j => j["personId"]!.GetValue<long>() == id);
    private static JourneySnapshot Worker(GameSession game, long id = 9) => game.Transport.CaptureSnapshot().Journeys.Single(j => j.PersonId == id);

    private GameSession Import(string name, bool admitted)
    {
        var original = Fixture(name); var old = Node(original); Equal(7, old["schemaVersion"]!.GetValue<int>());
        var game = Read(original); var current = Node(game.Serialize());
        CatalogueMigration.ExpectExpandedCatalogue(old, catalog);
        Equal(10, game.CaptureSnapshot().SchemaVersion); Equal(4, game.Transport.CaptureSnapshot().SchemaVersion);
        foreach (var property in new[] { "world", "people", "operations", "management", "finance", "tick", "randomState", "nextPersonId" })
            Check(JsonNode.DeepEquals(old[property], current[property]), "Activity migration changed existing state " + property);
        var migratedTransport = current["transport"]!.DeepClone().AsObject(); migratedTransport["schemaVersion"] = 2;
        foreach (var connection in migratedTransport["stairs"]!.AsArray().OfType<JsonObject>())
        {
            Check(connection["legacyNarrow"]!.GetValue<bool>(), "The historical flight was widened.");
            connection.Remove("legacyNarrow");
        }
        foreach (var bank in migratedTransport["banks"]!.AsArray().OfType<JsonObject>())
        {
            bank["definition"]!.AsObject().Remove("landings");
            bank["definition"]!.AsObject().Remove("typeId");
        }
        foreach (var journey in migratedTransport["journeys"]!.AsArray().OfType<JsonObject>())
        {
            var oldJourney = Journey(old, journey["personId"]!.GetValue<long>());
            journey.Remove("activity"); journey.Remove("legacyTraversalAdmission");
            journey["routeVersion"] = oldJourney["routeVersion"]!.DeepClone();
        }
        Check(JsonNode.DeepEquals(old["transport"], migratedTransport), "Migration moved a person, car, route, timer or queue.");
        Equal(TransportActivity.HousekeepingDuty, Worker(game).Activity); Equal(admitted, Worker(game).LegacyTraversalAdmission);
        Equal(-1, Worker(game).RouteVersion);
        Equal(game.Serialize(), Read(game.Serialize()).Serialize());
        return game;
    }

    private void MigrateWaiting()
    {
        var game = Import("schema7-housekeeping-public-queue", false); Equal(JourneyState.Waiting, Worker(game).State);
        var resumed = Read(game.Serialize()); game.Step(); resumed.Step(); Equal(game.Serialize(), resumed.Serialize());
        Check(game.Transport.Cars.All(car => !car.PassengerIds.Contains(9)), "Unboarded legacy duty gained public elevator admission.");
        Check(game.Transport.JourneyFor(9)?.State != JourneyState.Riding, "Denied queue silently boarded.");
        Check(!game.Transport.CanReach(0, 8, 2, 0, TransportActivity.HousekeepingDuty), "Public elevator counts as a corrected duty route.");
        game.Advance(300); resumed.Advance(300); Equal(game.Serialize(), resumed.Serialize());
        Check(game.ServiceTasks.Any(task => task.Status == ServiceTaskStatus.Blocked), "Denied service job did not become visible as blocked.");
    }

    private void MigrateRiding() => ContinueRide(Import("schema7-housekeeping-public-rider", true));
    private void MigrateCombined()
    {
        var game = Import("schema7-maintenance-public-rider", true);
        Equal(ServiceTaskKind.CleaningAndMaintenance, game.ServiceTasks.Single(t => t.WorkerPersonId == 9).Kind);
        ContinueRide(game);
    }
    private void ContinueRide(GameSession game)
    {
        var restored = Read(game.Serialize()); var destination = Worker(game).Route[Worker(game).LegIndex].ToFloor;
        var previous = game.Transport.JourneyFor(9)!.DrawFloor;
        for (var tick = 0; tick < 100 && game.Transport.JourneyFor(9)!.State == JourneyState.Riding; tick++)
        {
            game.Step(); restored.Step(); Equal(game.Serialize(), restored.Serialize());
            var view = game.Transport.JourneyFor(9)!;
            Check(view.DrawFloor >= previous && view.DrawFloor <= destination, "Imported rider teleported backwards or beyond its stop.");
            previous = view.DrawFloor;
            if (tick % 4 == 0) restored = Read(restored.Serialize());
        }
        Equal(destination, game.Transport.JourneyFor(9)!.Floor);
        Check(!Worker(game).LegacyTraversalAdmission, "Admission survived its completed elevator leg.");
        game.Advance(500); restored.Advance(500); Equal(game.Serialize(), restored.Serialize());
        Check(!game.Transport.CanReach(2, 0, 0, 8, TransportActivity.HousekeepingDuty), "Legacy rider received permanent public access.");
    }

    private void MigrateEscalator()
    {
        var game = Import("schema7-housekeeping-escalator", true); var saved = Worker(game);
        var destination = saved.Route[saved.LegIndex].ToFloor; Equal(7, saved.RemainingTicks);
        var resumed = Read(game.Serialize());
        game.Advance(saved.RemainingTicks - 1); resumed.Advance(saved.RemainingTicks - 1); Equal(game.Serialize(), resumed.Serialize());
        Check(Worker(game).LegacyTraversalAdmission && Worker(game).State == JourneyState.Walking, "Escalator rider was removed before its exit.");
        Equal(game.Serialize(), Read(game.Serialize()).Serialize());
        game.Step(); resumed.Step(); Equal(game.Serialize(), resumed.Serialize());
        Equal(destination, game.Transport.JourneyFor(9)!.Floor); Check(!Worker(game).LegacyTraversalAdmission, "Legacy escalator access extended to a second flight.");
        game.Advance(120); resumed.Advance(120); Equal(game.Serialize(), resumed.Serialize());
        Equal(destination, game.Transport.JourneyFor(9)!.Floor);
        for (var floor = 0; floor < 2; floor++) { Must(game.Transport.BuildStair(floor, 25)); Must(resumed.Transport.BuildStair(floor, 25)); }
        game.Advance(500); resumed.Advance(500); Equal(game.Serialize(), resumed.Serialize());
    }

    private void CancelLegacyTraversal()
    {
        var game = Import("schema7-housekeeping-escalator", true); var before = game.Serialize();
        Check(!game.Transport.CancelJourney(9).Success, "Mid-escalator cancellation was accepted."); Equal(before, game.Serialize());
        var worker = game.People.Single(person => person.Id == 9); Must(game.SetOpen(worker.RoomId, false));
        var resumed = Read(game.Serialize());
        game.Advance(6); resumed.Advance(6); Equal(game.Serialize(), resumed.Serialize());
        Check(Worker(game).LegacyTraversalAdmission && game.Transport.JourneyFor(9)!.DrawFloor is > 0 and < 1, "Depot closure moved an admitted escalator rider.");
        game.Step(); resumed.Step(); Equal(game.Serialize(), resumed.Serialize());
        Equal(1, game.Transport.JourneyFor(9)!.Floor); Check(!Worker(game).LegacyTraversalAdmission, "Shutdown retained spent admission.");
    }

    private void CurrentActivity()
    {
        var game = Read(Fixture("schema7-housekeeping-public-queue"));
        Must(game.Transport.InstallBank(new BankDefinition(2, 30, 0, 2, [0, 1, 2], ServiceOnly: true)));
        Until(game, () => game.Transport.Journeys.Any(j => j.State == JourneyState.Riding && j.BankId == 2), 1600);
        var worker = game.Transport.Journeys.Single(j => j.State == JourneyState.Riding && j.BankId == 2);
        Equal(TransportActivity.HousekeepingDuty, worker.Activity); Check(!worker.LegacyTraversalAdmission, "New service entry acquired migration admission.");
        var json = game.Serialize(); var resumed = Read(json); game.Advance(600); resumed.Advance(600); Equal(game.Serialize(), resumed.Serialize());
        foreach (Action<JsonObject> corrupt in new Action<JsonObject>[]
        {
            r => Journey(r, worker.PersonId)["activity"] = "StaffCommute",
            r => Journey(r, worker.PersonId)["activity"] = "MaintenanceDuty",
            r => Journey(r, worker.PersonId)["service"] = false,
            r => Journey(r, worker.PersonId)["legacyTraversalAdmission"] = true,
            r => Journey(r, worker.PersonId).Remove("activity"),
            r => Journey(r, worker.PersonId).Remove("legacyTraversalAdmission")
        }) Reject(json, corrupt);
        var oldRider = Read(Fixture("schema7-housekeeping-public-rider")).Serialize();
        Reject(oldRider, r => Journey(r)["legacyTraversalAdmission"] = false);
        Reject(oldRider, r => Journey(r)["routeVersion"] = r["transport"]!["topologyVersion"]!.DeepClone());
        var oldWaiting = Read(Fixture("schema7-housekeeping-public-queue")).Serialize();
        Reject(oldWaiting, r => Journey(r)["legacyTraversalAdmission"] = true);
    }

    private void ProfileBoundary()
    {
        var old = Fixture("schema7-housekeeping-public-rider"); var current = Read(old).Serialize();
        var projected = JsonSerializer.SerializeToNode(rules, SimulationRules.JsonOptions)!.AsObject(); projected.Remove("transport");
        CatalogueMigration.BeforeShops(projected);
        var businesses = projected["businesses"]!.AsArray();
        businesses.Remove(businesses.Single(b => (string?)b?["id"] == "public-restroom"));
        var oldHash = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(projected, SimulationRules.JsonOptions)));
        Equal(Node(old)["rulesFingerprint"]!.GetValue<string>(), oldHash);
        Reject(current, r => r["rulesFingerprint"] = oldHash);
        Reject(current, r => r["schemaVersion"] = 7);
        Reject(current, r => r["transport"]!["schemaVersion"] = 2);
        Reject(old, r => r["rulesFingerprint"] = Node(current)["rulesFingerprint"]!.DeepClone());
        var profileJson = JsonSerializer.SerializeToNode(rules, SimulationRules.JsonOptions)!.AsObject();
        profileJson["transport"]!["stairTravelTicks"] = rules.Transport.StairTravelTicks + 1;
        var changed = SimulationRules.Load(profileJson.ToJsonString(), catalog);
        Rejected(() => Read(current, changed));
        Check(Read(old, changed).Transport.JourneyFor(9)!.LegacyTraversalAdmission, "Legacy import rejected the explicitly added profile instead of preserving current transit.");
        profileJson.Remove("transport");
        try { SimulationRules.Load(profileJson.ToJsonString(), catalog); throw new InvalidOperationException("Missing profile accepted."); }
        catch (ContentValidationException) { }
    }

    private void LastGoodActivity()
    {
        var game = Read(Fixture("schema7-housekeeping-public-rider")); var first = game.Serialize(); game.Step(); var second = game.Serialize();
        var directory = Path.Combine(Path.GetTempPath(), "vd-activity-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "tower.json");
        bool Valid(string json) { try { Read(json); return true; } catch (SaveValidationException) { return false; } }
        try
        {
            SaveFileStore.Save(path, first, Valid); SaveFileStore.Save(path, second, Valid);
            var bad = Node(second); Journey(bad)["legacyTraversalAdmission"] = false;
            Rejected(() => SaveFileStore.Save(path, bad.ToJsonString(), Valid));
            Equal(second, SaveFileStore.Load(path)); Equal(first, SaveFileStore.LoadBackup(path)); Equal(second, game.Serialize());
        }
        finally { foreach (var file in Directory.EnumerateFiles(directory)) File.Delete(file); Directory.Delete(directory); }
    }

    private void Reject(string json, Action<JsonObject> corrupt) { var node = Node(json); corrupt(node); Rejected(() => Read(node.ToJsonString())); }
    private static void Rejected(Action action)
    { try { action(); } catch (SaveValidationException) { return; } throw new InvalidOperationException("Corrupt activity state was accepted."); }
    private static void Until(GameSession game, Func<bool> condition, int ticks)
    { for (var tick = 0; tick < ticks && !condition(); tick++) game.Step(); Check(condition(), "Activity fixture did not reach required state."); }
    private static void Must(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    private static void Equal<T>(T expected, T actual) => Check(EqualityComparer<T>.Default.Equals(expected, actual), $"Expected {expected}, got {actual}.");
}
