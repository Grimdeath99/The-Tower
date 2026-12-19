using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private bool IsSkyExample => IsInGroup("sky_fixture") || OS.GetCmdlineUserArgs().Contains("--sky-example");

    private GameSession SkySite(bool complete)
    {
        static void Build(CommandResult result)
        {
            if (!result.Success) throw new InvalidOperationException(result.Message);
        }
        var game = new GameSession(Catalog, _rules, _locations, sandbox: true);
        game.SetTowerName("Sky Exchange");
        Build(game.BuildLobby(0, 0, 8, 1));
        for (int bay = 8; bay < 24 && game.UtilityCapacity < 48; bay += 4)
            Build(game.BuildRoom("utility-room", bay, 0));
        for (int f = 1; f <= 25; f++)
        {
            Build(game.BuildFloorSpan(f, 0, 16));
            Build(game.BuildFloorSpan(f, 24, 40));
        }
        for (int f = 26; f <= 30; f++)
        {
            Build(game.BuildFloorSpan(f, 32, 40));
            Build(game.BuildFloorSpan(f, 0, 8));
        }
        Build(game.Transport.InstallBank(new(1, 2, 0, 25, [0, 25], TypeId: "express"), _rules.ElevatorCostMinor));
        Build(game.Transport.InstallBank(new(2, 35, 21, 30, [21, 22, 23, 24, 25, 26, 27, 28, 29, 30]), _rules.ElevatorCostMinor));
        Build(game.Transport.InstallBank(new(3, 6, 21, 30, [21, 22, 23, 24, 25, 26, 27, 28, 29, 30]), _rules.ElevatorCostMinor));
        for (int f = 22; f <= 23; f++)
            foreach (int bay in new[] { 0, 4, 8, 12, 24, 28, 32, 36 })
                Build(game.BuildRoom("studio", bay, f));
        // Keep both bridge approaches open. The cafés flank the lower crossing
        // so each wing has room for two full-width convenience stores on 24.
        foreach (int bay in new[] { 0, 4, 32, 36 })
            Build(game.BuildRoom("cafe", bay, 21));
        foreach (int bay in new[] { 0, 8, 24, 32 })
            Build(game.BuildRoom("shop", bay, 24));
        Build(game.BuildRoom("cafe", 0, 25));
        Build(game.BuildRoom("shop", 32, 25));
        for (int f = 26; f <= 30; f++)
        {
            Build(game.BuildRoom("studio", 0, f));
            Build(game.BuildRoom("studio", 4, f));
        }
        if (complete)
        {
            Build(game.BuildSkyLobby(25, 8, 16, 3));
            Build(game.BuildSkyLobby(25, 24, 32, 2));
            game.Advance(Catalog.SkyRates.LobbyWorkTicks);
            Build(game.BuildSkybridge(25, 15, 24));
            game.Advance(Catalog.SkyRates.BridgeWorkTicks);
            for (int f = 26; f <= 30; f++) Build(game.BuildRoom("office", 32, f));
            Build(game.BuildFloorSpan(28, 8, 16));
            Build(game.BuildFloorSpan(27, 24, 32));
            Build(game.Transport.InstallBank(new(4, 9, 24, 28, [24, 25, 28], Landings: [24, 25, 28]), _rules.ElevatorCostMinor));
            Build(game.Transport.BuildStairRun(25, 12, 3, _rules.StairCostMinor));
            Build(game.Transport.BuildStairRun(25, 26, 2, _rules.EscalatorCostMinor, 1));
        }
        return game;
    }

    private void ShowSkyExample()
    {
        ShowBuildCategory("Structure");
        Canvas.ChangeZoom(Math.Clamp((Canvas.Size.X - 660) / (31 * 27), .55f, 1.4f) / Canvas.Zoom);
        FramePlacement(19, 25);
        SelectSky(World.SkyAt(18, 25)!.Id);
        SelectView("Traffic");
        _runner.SetSpeed(1);
    }

    // Test-only tower. The player-facing tools derive their geometry from the live parcel.
    private async Task SkySmoke()
    {
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("Sky transfer check · " + detail);
        }
        static void Build(CommandResult result) => Check(result.Success, result.Message);
        async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        bool capture = OS.GetCmdlineUserArgs().Contains("--sky-capture") && DisplayServer.GetName() != "headless";
        async Task Photo(string name)
        {
            if (!capture) return;
            _statusPanel.Hide();
            for (int i = 0; i < 3; i++) await Frame();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            Check(image.SavePng($"res://artifacts/sky-{name}.png") == Error.Ok, "Capture failed");
        }
        void Reload()
        {
            string snapshot = Session.Serialize();
            Session = GameSession.Deserialize(Catalog, _rules, _locations, snapshot);
            Check(Session.Serialize() == snapshot, "Reload changed a transfer, balance or journey");
            Refresh();
        }
        async Task Hold(int first, int end, int row)
        {
            await PointerMove(first, 25);
            await PointerButton(first, 25, true);
            Check(Canvas.HasFloorDrag, "No drag on floor 25");
            await PointerMove(end, row);
        }
        Session = SkySite(false);
        ResetSessionView();
        _runner.SetSpeed(0);
        ShowSidebarHome(false);
        await Frame(); await Frame();
        await ClickPlacementControl(_sidebarChoices["Structure"].Row);
        Check(_skyTools.IsVisibleInTree(), "Missing Structure palette");
        await ClickPlacementControl(_toolButtons["sky-lobby"]);
        await ClickPlacementControl(_skyHeights[3]);
        Check(ActiveTool == "sky-lobby" && SkyHeight == 3, "Missing 3F selector");
        Canvas.ChangeZoom(.85f / Canvas.Zoom);
        FramePlacement(19, 25);
        await Frame(); await Frame();
        var original = Session.Serialize();
        var budget = World.CashMinor;
        foreach (var cancel in new[] { "escape", "focus", "switch", "right", "outside" })
        {
            SetTool("sky-lobby");
            await Hold(15, 8, 24);
            if (cancel == "escape") GetViewport().PushInput(new InputEventKey { Pressed = true, Keycode = Key.Escape }, true);
            if (cancel == "focus") Canvas.Notification((int)NotificationApplicationFocusOut);
            if (cancel == "switch") SetTool("floor");
            if (cancel == "right") GetViewport().PushInput(new InputEventMouseButton { Pressed = true, ButtonIndex = MouseButton.Right }, true);
            await PointerButton(cancel == "outside" ? -100 : 8, 25, false);
            Check(!Canvas.HasFloorDrag && original == Session.Serialize(), "Cancelled gesture changed the tower · " + cancel);
        }
        SetTool("sky-lobby");
        await PointerClick(15, 25);
        await PointerDrag(15, 25, 17, 25);
        Check(original == Session.Serialize(), "Invalid selection mutated the tower");
        await Hold(15, 8, 24);
        var quote = Canvas.CurrentSkyProposal();
        Check(quote.Check is { Success: true, CostMinor: 3_600_000 } && quote.Structure is { Floor: 25, X: 8, Width: 8, Height: 3 }
            && Session.Serialize() == original, "Leftward drag or cost · " + quote.Check.Message);
        await PointerButton(8, 24, false);
        Check(World.SkyStructures.Count == 1 && SkyHeight == 3 && World.CashMinor == budget - 3_600_000, "West hall purchase");
        long left = World.SkyStructures.Single().Id;
        await ClickPlacementControl(_skyHeights[2]);
        Canvas.ChangeZoom(1.08f / Canvas.Zoom);
        FramePlacement(23, 25);
        await PointerDrag(24, 25, 31, 26);
        Check(World.SkyStructures.Count == 2 && World.CashMinor == budget - 6_000_000, "East hall purchase");
        long right = World.SkyAt(24, 25)!.Id;
        Session.Advance(10);
        var work = World.SkyById(right)!.WorkRemaining;
        await Frame(); await Frame();
        Check(work > 0 && work == World.SkyById(right)!.WorkRemaining && !Session.QuoteSkybridge(25, 15, 24).Check.Success,
            "Pause or unfinished endpoints");
        Reload();
        Session.Advance(work);
        Check(!Session.QuoteSkybridge(26, 15, 24).Check.Success &&
            !Session.Transport.CanReach(25, 2, 26, 8) && !Session.Transport.CanReach(25, 2, 27, 8)
            && !Session.Transport.CanReach(25, 35, 26, 24), "Walkable atrium");
        await ClickPlacementControl(_toolButtons["skybridge"]);
        FramePlacement(19, 25);
        await PointerDrag(15, 25, 24, 26);
        Check(World.SkyStructures.Count == 2, "Diagonal bridge accepted");
        await Hold(24, 15, 25);
        quote = Canvas.CurrentSkyProposal();
        Check(quote.Check is { Success: true, CostMinor: 2_800_000 } && quote.Structure is { Width: 8, X: 16 },
            "Reverse bridge quote · " + quote.Check.Message);
        await Photo("quote");
        await PointerButton(15, 25, false);
        long deck = World.SkyAt(18, 25)!.Id;
        Check(World.CashMinor == budget - 8_800_000 && World.SkyStructures.Count == 3, "Expected $88,000 for three orders");
        Session.Advance(9);
        Reload();
        Session.Advance(World.SkyById(deck)!.WorkRemaining);
        SetTool("select");
        await PointerClick(12, 26);
        Check(SelectedSkyId == left && _skyResize.Visible, "Upper selection did not identify original room");
        await ClickPlacementControl(_skyResize);
        Check(ActiveTool == "sky-resize", "Inspector resize action");
        await PointerDrag(15, 25, 14, 25);
        Check(World.SkyById(left)!.End == 16, "Detached a bridge");
        await PointerDrag(8, 25, 9, 25);
        Check(World.SkyById(left) is { X: 9, Width: 7 } && World.CashMinor == budget - 8_575_000, "Partial refund");
        await ClickPlacementControl(_skyUndo);
        Check(World.SkyById(left) is { X: 8, Width: 8 } && World.CashMinor == budget - 8_800_000, "Undo resize");
        Check(!Session.RequestSkyRemoval(left).Success, "Removed attached hall");
        Check(Session.Transport.CanReach(0, 2, 30, 35) && Session.Transport.CanReach(30, 35, 0, 2), "Missing return trip");
        Build(World.SetSkyClosed(left, true));
        Check(Session.SkyStatus(deck) == "No path" && !Session.Transport.CanReach(0, 2, 30, 35), "Closed landing remained open");
        Reload();
        Build(World.SetSkyClosed(left, false));
        Build(World.SetSkyClosed(deck, true));
        long before = World.CashMinor;
        Build(Session.RequestSkyRemoval(deck));
        Check(World.SkyById(deck) == null && World.CashMinor == before + 1_400_000, "Bridge refund");
        Build(Session.UndoSky());
        Check(World.SkyById(deck) is { Closed: true } && World.CashMinor == before, "Undo lost prior closure");
        Build(World.SetSkyClosed(deck, false));
        Reload();
        // A second, independently gated crossing joins the two local banks on 21.
        Build(Session.BuildSkyLobby(21, 8, 16, 1));
        Build(Session.BuildSkyLobby(21, 24, 32, 1));
        Session.Advance(Catalog.SkyRates.LobbyWorkTicks);
        Build(Session.BuildSkybridge(21, 15, 24));
        Session.Advance(Catalog.SkyRates.BridgeWorkTicks);
        long fallback = World.SkyAt(19, 21)!.Id;
        // Real commuters use the express bank, cross the span, then take the local bank.
        for (int f = 26; f <= 30; f++) Build(Session.BuildRoom("office", 32, f));
        SetTool("select");
        SelectSky(deck);
        Canvas.ChangeZoom(1.31f / Canvas.Zoom);
        FramePlacement(19, 25);
        SelectView("Traffic");
        for (int tick = 0; tick < 3600 && Session.SkyPeople(deck) < 1; tick++) Session.Step();
        Check(Session.SkyPeople(deck) >= 1, $"No commuter. {World.Rooms.Count} rooms, {Session.UtilityCapacity} supplied, {Session.Population} people");
        for (int tick = 0; tick < 30 && !Session.Transport.Journeys.Any(j => j.Floor == 25 && j.X is > 19 and < 21); tick++)
            Session.Step();
        Refresh();
        await Photo("traffic");
        Build(Session.RequestSkyRemoval(deck));
        Check(World.SkyById(deck)!.PendingRemoval, "Busy bridge disappeared");
        Reload();
        Build(Session.CancelSkyRemoval(deck));
        Check(Session.SkyStatus(deck) == "Open", "Cancellation did not restore access");
        Build(World.SetSkyClosed(left, true));
        Check(Session.SkyStatus(deck) == "No path" && Session.SkyStatus(fallback) == "Open"
            && Session.Transport.CanReach(0, 2, 30, 35)
            && Session.Transport.DiagnoseRoute(0, 2, 30, 35).Route.Contains(new RouteLeg(RouteKind.Walk, 21, 15, 21, 24)),
            "No diversion to the second bridge");
        long count = World.SkyById(deck)!.Crossings;
        Session.Advance(60);
        Check(World.SkyById(deck)!.Crossings > count, "Committed traveller did not finish safely");
        Build(World.SetSkyClosed(left, false));
        Refresh();
        await Photo("complete");
        Check(Session.Transport.SkyRouteOpen(deck) && Session.Transport.SkyRouteOpen(fallback),
            "Reopening did not restore both decks");
        Reload();
        // Re-use the exact transport tools, camera and hit testing the player uses.
        // On 25 the west roof is 28, the east roof is 27.
        Build(Session.BuildFloorSpan(28, 8, 16));
        Build(Session.BuildFloorSpan(27, 24, 32));
        ShowSidebarHome(false);
        SelectView("None");
        Canvas.ChangeZoom(1.16f / Canvas.Zoom);
        FramePlacement(19, 25);
        await Frame(); await Frame();
        await ChooseTransportTool("elevator");
        await PointerDrag(9, 24, 9, 28);
        var lift = ElevatorAt(9, 26)?.Definition;
        Check(lift != null && lift.Stops.Contains(25) && lift.Stops.Contains(28) &&
            !lift.Stops.Contains(26) && !lift.Stops.Contains(27), "Shaft or landing mask through the 3F Sky Lobby");
        foreach (var (tool, bay, height) in new[] { ("stair", 12, 3), ("escalator", 26, 2) })
        {
            await ChooseTransportTool(tool);
            var draft = Canvas.TransportDraftAt(bay, 25);
            var price = PreviewTransportDraft(draft);
            Check(draft.MaxFloor == 25 + height && price.Success && price.CostMinor == height * FlightCost(tool),
                $"{tool} draft ended on {draft.MaxFloor} · {price.Message}");
            long cash = World.CashMinor;
            await PointerClick(bay, 25);
            Check(World.CashMinor == cash - price.CostMinor, "Flight stack payment");
            for (int i = 0; i < height; i++)
            {
                Check(ConnectionAt(bay + 2, 25 + i)?.LowerFloor == 25 + i &&
                    Canvas.VisibleStairRun(bay, 25 + i) == (25, height), $"Flight mismatch at {25+i}");
                if (tool == "escalator") Check(Canvas.UsesLobbyEscalator(bay, 25 + i, 3), "Expected lobby belt sprite");
            }
            Check(Session.Transport.CanReach(25, bay, 25 + height, bay)
                && Session.Transport.CanReach(25 + height, bay, 25, bay), $"Two-way {tool} transfer");
        }
        Check(!Session.Transport.ValidateStair(25, 18).Success && !Session.Transport.ValidateEscalator(25, 18, 1).Success,
            "The bridge deck became a vertical landing");
        await ChooseTransportTool("inspect-room");
        await PointerClick(26, 26);
        Check(SelectedSkyId == right && World.SkyAt(9, 27)?.Id == left, "Transport displaced a hall");
        SetTool("select");
        Reload();
        Check(ElevatorAt(9, 26) != null && Session.Transport.SkyRouteOpen(deck) && Canvas.VisibleStairRun(26, 26) == (25, 2),
            "Reload lost the crossing or vertical transport");
        await Photo("transport");
        GD.Print("SKY_TRANSPORT_PASS: elevator through 25F atrium, stops 24/25/28, full-height stairs and two-way escalators, bridge protected, hall selected and reloaded.");

        // Full-width lobbies can precede their 20F stops. Press and release on
        // the air side of the glass, including a failed drop in mid-span.
        Build(Session.BuildSkyLobby(20, 0, 16, 1));
        Build(Session.BuildSkyLobby(20, 24, 40, 1));
        Session.Advance(Catalog.SkyRates.LobbyWorkTicks);
        ShowBuildCategory("Structure");
        SetTool("skybridge");
        Canvas.ChangeZoom(.85f / Canvas.Zoom);
        FramePlacement(19, 20);
        await Frame(); await Frame();
        long balance = World.CashMinor;
        await PointerDrag(16, 20, 20, 20);
        Check(World.CashMinor == balance && World.SkyAt(20, 20) == null, "Floating end snapped to a distant lobby");
        await PointerMove(23, 20);
        await PointerButton(23, 20, true);
        await PointerMove(16, 20);
        var pending = Canvas.CurrentSkyProposal();
        Check(pending.Check is { Success: true, CostMinor: 2_800_000 } && pending.Structure is { X: 16, Width: 8 } span
            && Session.SkyApproachHint(span)?.Contains("both lobbies") == true, "Missing wall snap or access warning");
        await Photo("connection");
        await PointerButton(16, 20, false);
        Check(World.SkyAt(20, 20) is { IsBridge: true } && World.CashMinor == balance - 2_800_000,
            "The committed bridge did not match the preview");
        long pendingId = World.SkyAt(20, 20)!.Id;
        Session.Advance(Catalog.SkyRates.BridgeWorkTicks);
        Refresh();
        Check(Session.SkyStatus(pendingId) == "No path" && _skyTransport.IsVisibleInTree()
            && _skyNote.Text.Contains("both lobbies"), "No guidance for unserved landings");
        await Photo("access");
        await ClickPlacementControl(_skyTransport);
        await ChooseTransportTool("stair");
        await PointerClick(10, 19);
        Check(_skyNote.Text.Contains("right lobby"), "Missing second approach guidance");
        await PointerClick(27, 19);
        Check(Session.SkyStatus(pendingId) == "Open" && Session.Transport.CanReach(19, 10, 19, 27),
            "Adding the second approach did not open the crossing");
        GD.Print("SKY_CONNECTION_PASS: edge snapping, floating end rejection, full-width halls, access prompts and automatic opening.");
        GD.Print("SKY_SMOKE_PASS: 25F transfer, two zooms, both drags, five cancellations, construction, refunds, resize, closure, riders, safe removal and reload.");
    }
}
