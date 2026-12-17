using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Persistence.Tests;

internal sealed class HotelExpansionCases(ContentCatalog current, SimulationRules rules,
    LocationCatalog locations, string catalogueJson, string rulesJson)
{
    internal (string Name,Action Test)[] Cases() =>
    [
        ("Pricing-era Double and Twin keep a paid guest, reservation, original prices and turns after expansion", UpgradeActiveStays),
        ("Hotel calendar rejects overlapping nights, changed identities and impossible party sizes", InvalidCalendar)
    ];

    private static void Check(bool ok,string detail)
    {
        if (!ok) throw new InvalidOperationException(detail);
    }

    private static long Place(GameSession game,string id,int x)
    {
        var result = game.BuildRoom(id,x,0);
        Check(result.Success, result.Message);
        return result.EntityId!.Value;
    }

    private static void Until(GameSession game,Func<bool> done,int seconds)
    {
        while (!done() && seconds-- > 0) game.Step();
        Check(done(),"A hotel arrival did not complete.");
    }

    private GameSession Read(string json) => GameSession.Deserialize(current,rules,locations,json);
    private void Reject(string json,Action<JsonObject> change)
    {
        var root = JsonNode.Parse(json)!.AsObject();
        change(root);
        try { Read(root.ToJsonString()); }
        catch (SaveValidationException) { return; }
        throw new InvalidOperationException("Accepted inconsistent hotel data.");
    }

    private void UpgradeActiveStays()
    {
        // Construct the previous catalogue independently of the compatibility
        // fingerprint projection, then play it to produce a real paid receipt.
        var data = JsonNode.Parse(catalogueJson)!.AsObject();
        Check(data.Remove("includeSmallDecorRooms"), "Missing small Decor revision.");
        Check(data.Remove("includeCinemaSeating") && data.Remove("includeExpandedCinema"), "Missing cinema revision.");
        Check(data.Remove("includeHotelExpansion") && (bool)data["includeHotelTypes"]!, "Missing catalogue revisions.");
        var prior = ContentCatalog.Load(data.ToJsonString());
        var oldRules = SimulationRules.Load(rulesJson,prior);
        Check(prior.Definitions.Count == 208 && !prior.TryGet(HotelCatalog.Sky,out _) &&
            oldRules.For(HotelRoomTypes.Twin)!.Capacity == 1 && oldRules.For(HotelRoomTypes.Double)!.Capacity == 1 &&
            rules.For(HotelRoomTypes.Twin)!.Capacity == 2 && rules.For(HotelRoomTypes.Double)!.Capacity == 2,
            "The original single-guest rooms were not reproduced.");
        Check(ContentFingerprint.ForCatalog(prior) == ContentFingerprint.ForCatalog(current,beforeHotelExpansion:true) &&
            ContentFingerprint.ForLobbyCatalog(prior) == ContentFingerprint.ForLobbyCatalog(current,beforeHotelExpansion:true),
            "The historical catalogue fingerprint differs from the original.");
        var source = new GameSession(prior,oldRules,locations,sandbox:true);
        Check(source.BuildLobby(0,0,6,1).Success,"Lobby.");
        Place(source,"service-room",7);
        long first = Place(source,HotelRoomTypes.Double,13);
        Check(source.SetPrice(first,18_501).Success,"Double rate.");
        Until(source,() => source.HotelBookingFor(first)?.Status == HotelBookingStatus.CheckedIn,16*3600);
        long second = Place(source,HotelRoomTypes.Twin,19);
        Until(source,() => source.HotelBookingFor(second)?.Status == HotelBookingStatus.Reserved,6*3600);
        Check(source.SetPrice(first,21_599).Success && source.SetPrice(second,22_399).Success,"Updated listings.");
        var oldStay = source.HotelBookingFor(first)!;
        var oldReservation = source.HotelBookingFor(second)!;
        Check(oldStay is { Plan: null, ChargedMinor: 37_002 } && oldReservation is
            { Plan: null, AgreedNightlyPriceMinor: 20_000 }, "The older catalogue used modern pricing or parties.");
        var saved = source.Serialize();
        Check(GameSession.Deserialize(prior,oldRules,locations,saved).Serialize() == saved,"Previous version cannot read its own save.");
        var upgraded = Read(saved);
        var original = JsonNode.Parse(saved)!.AsObject();
        var migrated = JsonNode.Parse(upgraded.Serialize())!.AsObject();
        var priorRules = (string)original["rulesFingerprint"]!;
        var priorCatalogue = (string)original["world"]!["contentFingerprint"]!;
        Check(priorRules != (string)migrated["rulesFingerprint"]! && priorCatalogue != (string)migrated["world"]!["contentFingerprint"]!,
            "No new fingerprint for expanded hotel assets and rules.");
        original["rulesFingerprint"] = migrated["rulesFingerprint"]!.DeepClone();
        original["world"]!["contentFingerprint"] = migrated["world"]!["contentFingerprint"]!.DeepClone();
        Check(JsonNode.DeepEquals(original,migrated), "Migration changed more than catalogue and rules fingerprints.");
        Check(upgraded.HotelBookingFor(first) == oldStay && upgraded.HotelBookingFor(second) == oldReservation &&
            upgraded.OperationFor(first)!.PriceMinor == 21_599 && upgraded.OperationFor(second)!.PriceMinor == 22_399,
            "Old contracted amounts and listings were merged.");
        Reject(upgraded.Serialize(),g => g["rulesFingerprint"] = priorRules);
        Reject(saved,g => g["rulesFingerprint"] = migrated["rulesFingerprint"]!.DeepClone());
        var replay = Read(upgraded.Serialize());
        Until(upgraded,() => upgraded.HotelBookingFor(second)?.Status == HotelBookingStatus.CheckedIn,1200);
        replay.Advance(checked((int)(upgraded.Tick - replay.Tick)));
        Check(upgraded.Serialize() == replay.Serialize() && upgraded.HotelBookingFor(second) is { ChargedMinor: 40_000 } paid &&
            paid.Id == oldReservation.Id && paid.PersonId == oldReservation.PersonId && upgraded.HotelBookingFor(first) == oldStay &&
            upgraded.World.Ledger.Count(e => e.Category == "Sales.Hotel") == 2,
            "Restored check-in lost an identity, rerolled the guest, or posted a duplicate payment.");
        Place(upgraded,"hotel-reception",24);
        Place(upgraded,"hotel-housekeeping",29);
        Check(Read(upgraded.Serialize()).Serialize() == upgraded.Serialize(), "Expanded facilities cannot coexist with an older hotel.");
        Reject(upgraded.Serialize(),g =>
        {
            g["world"]!["contentFingerprint"] = priorCatalogue;
            g["rulesFingerprint"] = priorRules;
        });
    }

    private void InvalidCalendar()
    {
        var game = new GameSession(current,rules,locations,sandbox:true);
        Check(game.BuildLobby(0,0,4,1).Success,"Lobby.");
        long room = Place(game,HotelRoomTypes.Twin,8);
        Check(game.ReserveHotel(room,8,3,2,true).Success && game.ReserveHotel(room,11,2,2,true).Success,"Contiguous stays.");
        var saved = game.Serialize();
        Check(Read(saved).Serialize() == saved,"Valid calendar failed to load unchanged.");
        static JsonArray Stays(JsonObject root) => root["management"]!["businesses"]!["hotelBookings"]!.AsArray();
        Reject(saved,g => Stays(g)[1]!["plan"]!["arrivalDay"] = 10);
        Reject(saved,g => Stays(g)[0]!["plan"]!["partySize"] = 3);
        Reject(saved,g => Stays(g)[1]!["personId"] = Stays(g)[0]!["personId"]!.GetValue<long>() + 1);
        Reject(saved,g => Stays(g)[0]!["chargedMinor"] = 40_000);
    }
}
