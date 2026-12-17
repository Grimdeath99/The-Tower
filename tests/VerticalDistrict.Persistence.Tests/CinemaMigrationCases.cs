using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Persistence.Tests;

internal sealed class CinemaMigrationCases(ContentCatalog current, SimulationRules rules,
    LocationCatalog locations, string catalogueJson, string rulesJson)
{
    private const string Cinema = "multiplex-cinema";

    internal (string Name, Action Test)[] Cases() =>
    [
        ("Cinema upgrade keeps the compact footprint, neighbour, paid audience and release clock", ActiveShow),
        ("Cinema seats expand in place with live holds, paid seats and cleaning in a 16-by-3 tower", SeatingUpgrade),
        ("Cinema replay distinguishes compact and full purchases after demolition", DemolishedShow)
    ];

    private static void Check(bool success, string detail)
    {
        if (!success) throw new InvalidOperationException(detail);
    }

    private static void Must(CommandResult result) => Check(result.Success, result.Message);

    private ContentCatalog Previous()
    {
        var root = JsonNode.Parse(catalogueJson)!.AsObject();
        Check(root.Remove("includeSmallDecorRooms"), "Missing small Decor revision.");
        Check(root.Remove("includeCinemaSeating") && root.Remove("includeExpandedCinema"), "Missing Cinema catalogue revision.");
        var old = ContentCatalog.Load(root.ToJsonString());
        Check(old.Get(Cinema) is { Width: 6, Height: 2 } && current.Get(Cinema) is { Width: 16, Height: 3 },
            "Missing auditorium sizes.");
        Check(ContentFingerprint.ForCatalog(old) == ContentFingerprint.ForCatalog(current, beforeCinemaExpansion: true)
            && ContentFingerprint.ForLobbyCatalog(old) == ContentFingerprint.ForLobbyCatalog(current, beforeCinemaExpansion: true),
            "Cinema compatibility fingerprints differ from the original catalogue.");
        return old;
    }

    private GameSession Read(string json) => GameSession.Deserialize(current, rules, locations, json);

    private void Reject(string json, Action<JsonNode> change)
    {
        var copy = JsonNode.Parse(json)!;
        change(copy["world"]!);
        try { Read(copy.ToJsonString()); }
        catch (SaveValidationException) { return; }
        throw new InvalidOperationException("Accepted inconsistent Cinema purchase.");
    }

    private void ActiveShow()
    {
        var prior = Previous();
        var oldRules = SimulationRules.Load(rulesJson, prior);
        var game = new GameSession(prior, oldRules, locations, sandbox: true);
        Must(game.BuildLobby(0, 0, 8, 1));
        Must(game.BuildFloorSpan(1, 9, 15));
        Must(game.BuildRoom(Cinema, 9, 0));
        Must(game.BuildRoom("public-restroom", 15, 0));
        long id = game.World.Rooms.Single(r => r.DefinitionId == Cinema).Id;
        game.Advance(checked((int)game.LeisureFor(id)!.NextStartTick!.Value));
        var tickets = game.LeisureVisits.Where(t => t.RoomId == id).ToArray();
        Check(tickets.Length > 0 && tickets.All(t => t.Receipt.HasValue), "No paying guests at the old screening.");
        Must(game.SetPrice(id, 2300));
        var old = game.Serialize();
        Check(GameSession.Deserialize(prior, oldRules, locations, old).Serialize() == old, "Compact source cannot resume.");
        var resumed = Read(old);
        var cinema = resumed.World.Rooms.Single(r => r.Id == id);
        Check(cinema.LegacyCinema && resumed.World.RoomWidth(cinema) == 6 && resumed.World.RoomHeight(cinema) == 2
            && resumed.World.Rooms.Last() == game.World.Rooms.Last() && resumed.World.Floors.SequenceEqual(game.World.Floors),
            "Expanded an old Cinema, moved the neighbour or added a floor.");
        Check(resumed.OperationFor(id)!.PriceMinor == 2300 && resumed.World.Ledger.SequenceEqual(game.World.Ledger)
            && resumed.LeisureVisits.SequenceEqual(game.LeisureVisits), "Lost the listing, tickets or receipts.");
        var upgraded = resumed.Serialize();
        Check(Read(upgraded).Serialize() == upgraded, "Compact Cinema failed to round-trip.");
        Reject(upgraded, world => world["rooms"]![1]!["legacyCinema"] = false);
        Reject(upgraded, world => world["rooms"]![2]!["legacyCinema"] = true);
        int elapsed = checked((int)(tickets[0].EndsAt!.Value - game.Tick));
        game.Advance(elapsed);
        resumed.Advance(elapsed);
        Check(resumed.LeisureFor(id) is { Capacity: 230, Cleaning: 230, Occupied: 0 } show && show.LastExitSize == tickets.Length &&
            resumed.World.Ledger.SequenceEqual(game.World.Ledger), "A release or receipt changed after migration.");

        Must(resumed.BuildFloorSpan(1, 20, 36));
        Must(resumed.BuildFloorSpan(2, 20, 36));
        Must(resumed.BuildRoom(Cinema, 20, 0));
        var modern = resumed.World.Rooms.Last();
        Check(!modern.LegacyCinema && resumed.World.RoomWidth(modern) == 16 && resumed.World.RoomHeight(modern) == 3,
            "New auditorium used the old dimensions.");
        string mixed = resumed.Serialize();
        Check(Read(mixed).Serialize() == mixed, "Two Cinema sizes cannot coexist.");
        Reject(mixed, world => world["rooms"]![3]!["legacyCinema"] = true);
        Reject(mixed, world => world["ledger"]!.AsArray().Last()!["expandedCinema"] = false);
        Reject(mixed, world => world["contentFingerprint"] = ContentFingerprint.ForLobbyCatalog(prior));
    }

    private void SeatingUpgrade()
    {
        var root = JsonNode.Parse(catalogueJson)!.AsObject();
        Check(root.Remove("includeSmallDecorRooms"), "Missing small Decor revision.");
        Check(root.Remove("includeCinemaSeating"), "Missing Cinema seating revision.");
        var prior = ContentCatalog.Load(root.ToJsonString());
        var oldRules = SimulationRules.Load(rulesJson, prior);
        Check(prior.Get(Cinema) is { Width: 16, Height: 3, Leisure.Capacity: 10 } &&
            oldRules.For(Cinema)!.Capacity == 10 && rules.For(Cinema)!.Capacity == 230 &&
            ContentFingerprint.ForCatalog(prior) == ContentFingerprint.ForCatalog(current, beforeCinemaSeating: true) &&
            ContentFingerprint.ForLobbyCatalog(prior) == ContentFingerprint.ForLobbyCatalog(current, beforeCinemaSeating: true),
            "The 16-by-3 ten-seat venue was not recreated.");
        var old = new GameSession(prior, oldRules, locations, sandbox: true);
        Must(old.BuildLobby(0, 0, 8, 1));
        Must(old.BuildFloorSpan(1, 9, 25));
        Must(old.BuildFloorSpan(2, 9, 25));
        Must(old.BuildRoom(Cinema, 9, 0));
        long id = old.World.Rooms.Last().Id;
        long starts = old.LeisureFor(id)!.NextStartTick!.Value;
        old.Advance(checked((int)(starts - 60)));
        Check(old.LeisureVisits.Count > 0 && old.LeisureVisits.All(v => v.Receipt == null), "No old ticket holds.");
        var holds = old.Serialize();
        var upgraded = Read(holds);
        Check(upgraded.World.Rooms.Last() == old.World.Rooms.Last() && !upgraded.World.Rooms.Last().LegacyCinema &&
            upgraded.LeisureFor(id)!.Capacity == 230 && upgraded.LeisureVisits.SequenceEqual(old.LeisureVisits),
            "The seating upgrade altered a hold or auditorium footprint.");

        // New slots cannot be used to legitimise a forged old ticket.
        var forged = JsonNode.Parse(holds)!;
        forged["leisure"]!["visits"]![0]!["slot"] = 10;
        try { Read(forged.ToJsonString()); throw new InvalidOperationException("Accepted a fabricated old seat."); }
        catch (SaveValidationException) { }
        old.Advance(60);
        upgraded.Advance(60);
        Check(old.LeisureVisits.All(v => v.Receipt.HasValue) && old.LeisureVisits.SequenceEqual(upgraded.LeisureVisits)
            && old.World.Ledger.SequenceEqual(upgraded.World.Ledger), "Existing ticket holds settled incorrectly.");
        var paid = Read(old.Serialize());
        Check(paid.LeisureVisits.SequenceEqual(old.LeisureVisits) && paid.World.Ledger.SequenceEqual(old.World.Ledger),
            "Posted admissions replayed or moved.");
        old.Advance(6000);
        var cleaning = Read(old.Serialize());
        Check(old.LeisureFor(id)!.Cleaning == 10 && cleaning.LeisureFor(id)!.Cleaning == 230 &&
            cleaning.World.Ledger.SequenceEqual(old.World.Ledger), "Cinema reset did not carry over to the new seats.");
        var saved = cleaning.Serialize();
        Check(Read(saved).Serialize() == saved, "A new Cinema save did not round-trip.");
    }

    private void DemolishedShow()
    {
        var previous = new ConstructionWorld(Previous(), rank: 3);
        Must(previous.BuildFloorSpan(1, 250, 256));
        Must(previous.BuildRoom(Cinema, 250, 0));
        Must(previous.DemolishRoom(1));
        var migrated = ConstructionWorld.FromSnapshot(current, previous.CaptureSnapshot());
        Must(migrated.BuildFloorSpan(1, 240, 256));
        Must(migrated.BuildFloorSpan(2, 240, 256));
        Must(migrated.BuildRoom(Cinema, 240, 0));
        Must(migrated.DemolishRoom(2));
        var reloaded = ConstructionWorld.FromSnapshot(current, migrated.CaptureSnapshot());
        Check(migrated.CashMinor == reloaded.CashMinor && migrated.Ledger.SequenceEqual(reloaded.Ledger)
            && reloaded.Ledger.Count(e => e.ExpandedCinema) == 1, "The compact purchase or full-size salvage changed.");
    }
}
