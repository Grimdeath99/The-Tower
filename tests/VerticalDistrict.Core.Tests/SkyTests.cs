using VerticalDistrict.Core.Persistence;

namespace VerticalDistrict.Core.Tests;

internal static partial class Program
{
    private static ConstructionWorld SkySite()
    {
        var world = World(rank: 7);
        Succeeds(world.BuildLobby(0, 144, 156, 1));
        for (int level = 1; level <= 25; level++)
        {
            Succeeds(world.BuildFloorSpan(level, 144, 168));
            Succeeds(world.BuildFloorSpan(level, 176, 200));
        }
        return world;
    }

    private static void CompleteSky(ConstructionWorld world)
    {
        int work = world.SkyStructures.Max(s => s.WorkRemaining);
        for (int i = 0; i < work; i++) world.StepSkyWork();
    }

    private static ConstructionWorld CrossedSite()
    {
        var world = SkySite();
        Succeeds(world.BuildSkyLobby(25, 160, 168, 3));
        Succeeds(world.BuildSkyLobby(25, 176, 184, 2));
        CompleteSky(world);
        Succeeds(world.BuildSkybridge(25, 180, 161));
        CompleteSky(world);
        return world;
    }

    private static ConstructionWorld ReloadSky(ConstructionWorld world)
    {
        var json = ConstructionSaveCodec.Serialize(world);
        var loaded = ConstructionSaveCodec.Deserialize(_catalog, json);
        Equal(json, ConstructionSaveCodec.Serialize(loaded), "Sky state survives a strict save round trip");
        return loaded;
    }

    private static void SkyPair()
    {
        var world = SkySite();
        var before = Snapshot(world);
        var balance = world.CashMinor;
        int ledger = world.Ledger.Count;
        var quote = world.QuoteSkyLobby(25, 160, 168, 3);
        Equal(3_600_000L, Succeeds(quote.Check).CostMinor, "Eight-bay triple height price");
        Equal(before, Snapshot(world), "Preview side effects");
        var west = Succeeds(world.BuildSkyLobby(25, 160, 168, 3)).EntityId!.Value;
        var east = Succeeds(world.BuildSkyLobby(25, 176, 184, 2)).EntityId!.Value;
        Equal(2, world.SkyStructures.Count, "One hall per drag");
        Equal(1, world.Rooms.Count, "Only the street entrance is a conventional room");
        True(!world.SkyOpen(west), "No public access during work");
        RejectedUnchanged(world, () => world.BuildFloorSpan(28, 160, 168), "The roof is unfinished");
        RejectedUnchanged(world, () => world.BuildSkybridge(25, 167, 176), "Wait for finished halls");
        world.StepSkyWork();
        world = ReloadSky(world);
        CompleteSky(world);
        var span = world.QuoteSkybridge(25, 161, 181);
        Equal(2_800_000L, Succeeds(span.Check).CostMinor, "Only the clear span plus fee");
        Equal(span, world.QuoteSkybridge(25, 181, 161), "Either drag direction snaps to the same ports");
        var id = Succeeds(world.BuildSkybridge(25, 181, 161)).EntityId!.Value;
        Equal(ledger + 3, world.Ledger.Count, "Three payments");
        Equal(balance - 8_800_000, world.CashMinor, "Example costs $88,000");
        var deck = world.SkyById(id)!;
        True(deck is { X: 168, Width: 8 } && deck.LeftLobbyId == west && deck.RightLobbyId == east,
            "The lobbies retain their landing bays");
        True(!world.HasFloor(25, 168) && !world.SkyOpen(id), "No slab or premature connection");
        world = ReloadSky(world);
        CompleteSky(world);
        Equal(ConstructionWorld.SpanMask(168, 176), world.SkyWalkMask(25), "The entire finished deck is open");
        Equal(world.SkyWalkMask(25), world.SkyBridgeMask(25), "Only the air gap is a reserved deck");
        Equal(ConstructionWorld.SpanMask(160, 168), world.LobbyVoidMask(27), "The open upper storey hosts transport");
        Equal(world.SkyVoidMask(26), world.LobbyVoidMask(26), "Sky and street halls expose the same void rules");
        True(world.SkyVoidMask(25).IsZero && world.SkyClosedMask(26).IsZero, "Hall bases stay solid and open");
        True(world.SkyBlockedMask(25).IsZero && ConstructionWorld.BayCount(world.SkyBlockedMask(26)) == 16 &&
            ConstructionWorld.BayCount(world.SkyBlockedMask(27)) == 8, "Walking floor and three atrium storeys");
        RejectedUnchanged(world, () => world.BuildSkybridge(25, 167, 176), "Duplicate");
        RejectedUnchanged(world, () => world.BuildSkybridge(26, 167, 176), "Upper atrium port");
        RejectedUnchanged(world, () => world.BuildFloorSpan(25, 168, 176), "The bridge is reserved");
        RejectedUnchanged(world, () => world.BuildFloorSpan(26, 168, 176), "The bridge cannot support another floor");
        RejectedUnchanged(world, () => world.BuildFloorSpan(26, 160, 168), "The upper hall is reserved");
        RejectedUnchanged(world, () => world.BuildRoom("office", 160, 25), "No tenant over a landing");
        RejectedUnchanged(world, () => world.DemolishRoom(world.Rooms.Single().Id), "Street entrance remains");
        Succeeds(world.BuildRoom("office", 144, 25));
        ReloadSky(world);
    }

    private static void SkyRejections()
    {
        var world = SkySite();
        foreach (var (floor, x, end, height) in new[] { (0, 150, 155, 1), (25, 155, 156, 2), (25, 167, 179, 2),
                     (25, 155, 165, 4), (25, -1, 150, 1), (25, 140, int.MaxValue, 1), (int.MaxValue, 150, 165, 3) })
            RejectedUnchanged(world, () => world.BuildSkyLobby(floor, x, end, height), "Invalid lobby dimensions");
        Succeeds(world.BuildRoom("office", 178, 25));
        RejectedUnchanged(world, () => world.BuildSkyLobby(25, 176, 184, 1), "Existing room");
        Succeeds(world.BuildSkyLobby(25, 144, 148, 1));
        Succeeds(world.BuildSkyLobby(25, 161, 166, 2));
        CompleteSky(world);
        RejectedUnchanged(world, () => world.BuildSkybridge(25, 145, 164), "No open gap");
        RejectedUnchanged(world, () => world.BuildSkybridge(25, 145, 178), "Missing opposite hall");
        var low = World(cash: 400_000, rank: 1);
        Succeeds(low.BuildFloorSpan(1, 0, 5));
        Succeeds(low.QuoteSkyLobby(1, 0, 2, 1).Check);
        Succeeds(low.ApplyOperatingTransaction(-100_000, 1, "Expense", null, "Spent after quote"));
        RejectedUnchanged(low, () => low.BuildSkyLobby(1, 0, 2, 1), "Recheck cash on release");
        RejectCatalog(root => root["skyRates"]!["refundPercent"] = 110, "Excessive salvage");
        RejectCatalog(root => root["skyRates"]!["bridgeBayMinor"] = long.MaxValue, "Unsafe price");
    }

    private static void SkyResize()
    {
        var world = CrossedSite();
        var west = world.SkyAt(167, 25)!;
        var deck = world.SkyAt(168, 25)!;
        RejectedUnchanged(world, () => world.BuildSkyLobby(25, 160, 167, 3, west.Id), "Keep the attached end");
        RejectedUnchanged(world, () => world.RemoveSky(west.Id), "Remove the deck first");
        long cash = world.CashMinor;
        var extension = Succeeds(world.BuildSkyLobby(25, 158, 168, 3, west.Id));
        Equal(900_000L, extension.CostMinor, "Price for two new bays");
        Equal(west.Id, extension.EntityId!.Value, "Lobby identity");
        True(world.SkyOpen(deck.Id), "Attached deck still open");
        world = ReloadSky(world);
        Succeeds(world.UndoSky());
        Equal(cash, world.CashMinor, "Inverse payment");
        Equal(west, world.SkyById(west.Id)!, "Undo restored full shape");
        var reduction = Succeeds(world.BuildSkyLobby(25, 162, 168, 3, west.Id));
        Equal(-450_000L, reduction.CostMinor, "Half value recovered");
        Succeeds(world.BuildFloorSpan(28, 162, 167));
        RejectedUnchanged(world, () => world.BuildSkyLobby(25, 163, 168, 3, west.Id), "Roof support");
        True(!world.CanUndoSky, "Subsequent structural commands protect their support");
        ReloadSky(world);
    }

    private static void SkySave()
    {
        var world = CrossedSite();
        long left = world.SkyAt(167, 25)!.Id, deck = world.SkyAt(168, 25)!.Id;
        world.RecordSkyCrossing(deck);
        world.ResetSkyDaily();
        Succeeds(world.SetSkyClosed(left, true));
        True(!world.SkyOpen(deck) && world.SkyWalkMask(25).IsZero, "Closure disables the span");
        Equal(ConstructionWorld.SpanMask(160, 168), world.SkyClosedMask(25), "Only the closed landing is blocked");
        Equal(world.SkyClosedMask(25), world.SkyClosedMask(27), "Closure includes upper transit landings");
        Equal(ConstructionWorld.SpanMask(168, 176), world.SkyBridgeMask(25), "No construction on a closed bridge");
        world.RecordSkyCrossing(deck);
        world = ReloadSky(world);
        True(world.SkyById(deck) is { Crossings: 2, CrossingsToday: 1 }, "Committed passengers still count");
        Succeeds(world.SetSkyClosed(left, false));
        Succeeds(world.SetSkyClosed(deck, true));
        Succeeds(world.SetSkyPending(deck, true));
        world = ReloadSky(world);
        Succeeds(world.SetSkyPending(deck, false));
        True(!world.SkyOpen(deck), "Cancellation preserves manual closure");
        Succeeds(world.SetSkyPending(deck, true));
        long cash = world.CashMinor;
        Equal(-1_400_000L, Succeeds(world.RemoveSky(deck)).CostMinor, "Only half recovered");
        RejectedUnchanged(world, () => world.RemoveSky(deck), "No double salvage");
        Succeeds(world.SetSkyPending(left, true));
        RejectedUnchanged(world, () => world.UndoSky(), "Cannot restore the bridge to a pending hall");
        RejectedUnchanged(world, () => world.BuildFloorSpan(28, 160, 168), "Cannot put a floor on a pending hall");
        Succeeds(world.SetSkyPending(left, false));
        Succeeds(world.ApplyOperatingTransaction(100, 1, "Sales", null, "Daily receipt"));
        world = ReloadSky(world);
        Succeeds(world.UndoSky());
        Equal(cash + 100, world.CashMinor, "Undo preserves unrelated receipts");
        True(world.SkyById(deck) is { PendingRemoval: false, Closed: true, Crossings: 2 }, "No phantom pending removal");
        RejectedUnchanged(world, () => world.UndoSky(), "Only one reversal");
        ReloadSky(world);
    }

    private static void SkyReplay()
    {
        var world = CrossedSite();
        var snapshot = world.CaptureSnapshot();
        var deck = snapshot.SkyStructures!.Last();
        foreach (var invalid in new[] { deck with { WingId = -1 }, deck with { LeftLobbyId = deck.RightLobbyId },
                     deck with { Width = 3 }, deck with { WorkRemaining = -1 }, deck with { CrossingsToday = 1 } })
        {
            var tampered = snapshot with { SkyStructures = [..snapshot.SkyStructures!.SkipLast(1), invalid] };
            Throws<SaveValidationException>(() => ConstructionWorld.FromSnapshot(_catalog, tampered), "Forged bridge");
        }
        var corrupt = snapshot.Ledger.Last() with { Sky = new(null, deck with { Width = 7 }) };
        Throws<SaveValidationException>(() => ConstructionWorld.FromSnapshot(_catalog,
            snapshot with { Ledger = [..snapshot.Ledger.SkipLast(1), corrupt] }), "Forged transaction");
        var altered = AlterCatalog(root => root["skyRates"]!["connectionMinor"] = 123);
        Throws<SaveValidationException>(() => ConstructionWorld.FromSnapshot(altered, snapshot), "Different sky rates");
        ConstructionWorld.FromSnapshot(altered, SkySite().CaptureSnapshot());
    }

    private static void SkyHeight()
    {
        var world = World(rank: 7);
        foreach (int x in new[] { 0, 80, 212 })
            for (int level = 1; level <= 247; level++)
                Succeeds(world.BuildFloorSpan(level, x, x + 24));
        foreach (int x in new[] { 0, 80, 212 })
            Succeeds(world.BuildSkyLobby(247, x, x + 24, 3));
        CompleteSky(world);
        Succeeds(world.BuildSkybridge(247, 0, 80));
        Succeeds(world.BuildSkybridge(247, 103, 212));
        CompleteSky(world);
        RejectedUnchanged(world, () => world.BuildSkybridge(247, 0, 212), "Intermediate wing");
        ReloadSky(world);
        var cap = World(rank: 1, catalog: AlterCatalog(root => root["ranks"]![0]!["aboveGroundFloorCap"] = 3));
        Succeeds(cap.BuildFloorSpan(1, 0, 4));
        RejectedUnchanged(cap, () => cap.BuildSkyLobby(1, 0, 4, 3), "Rank cap includes all storeys");
    }
}
