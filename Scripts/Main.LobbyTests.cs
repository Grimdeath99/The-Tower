using Godot;
using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    // Also playable as Scenes/LobbyPlacement.tscn. Bays 7–24 are clear on G.
    private GameSession LobbySite()
    {
        var site = new GameSession(Catalog, _rules, _locations, sandbox: true);
        static void Build(CommandResult result)
        {
            if (!result.Success) throw new InvalidOperationException(result.Message);
        }
        foreach (int level in new[] { 1, 2, 3 })
        {
            Build(site.World.BuildFloorSpan(level, 0, 6));
            Build(site.World.BuildFloorSpan(level, 24, ConstructionWorld.LegacyWidth));
        }
        Build(site.BuildRoom("cafe", 0, 0));
        Build(site.BuildRoom("studio", 0, 1));
        Build(site.BuildRoom("office", 24, 1));
        Build(site.BuildRoom("office", 24, 2));
        Build(site.BuildRoom("studio", 24, 3));
        Build(site.Transport.InstallBank(new(1, 30, 0, 3, [0, 1, 2, 3], Capacity: 1, TravelTicksPerFloor: 32),
            _rules.ElevatorCostMinor));
        return site;
    }

    private async Task VerifyLobbyDragging()
    {
        static void Check(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException("Lobby input: " + detail);
        }
        static void Build(CommandResult result) => Check(result.Success, result.Message);
        async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        async Task Fresh(int height)
        {
            Session = LobbySite();
            ResetSessionView();
            _runner.SetSpeed(0);
            ShowRoomsPalette();
            FramePlacement(15, 1);
            await Frame(); await Frame();
            await ClickPlacementControl(_lobbyTool);
            Check(IsLobbyTool && _lobbyOptions.Visible, "sidebar did not activate Lobby");
            await ClickPlacementControl(_lobbyHeights[height]);
            Check(IsLobbyTool && LobbyHeight == height && _lobbyHeights[height].ButtonPressed, $"height {height} button");
        }
        async Task Hold(int x, int end, int row = 0)
        {
            await PointerMove(x, 0);
            await PointerButton(x, 0, true);
            Check(Canvas.HasFloorDrag, "ground press failed");
            await PointerMove(end, row);
        }
        void Reload()
        {
            string snapshot = Session.Serialize();
            Session = GameSession.Deserialize(Catalog, _rules, _locations, snapshot);
            Check(snapshot == Session.Serialize(), "save/load changed lobby or route state");
        }
        RoomInstance Lobby() => World.Rooms.Single(r => r.DefinitionId == "lobby");
        // The permanent foundation is not an entrance. This gate must also apply to plans.
        Session = new GameSession(Catalog, _rules, _locations);
        ResetSessionView();
        _runner.SetSpeed(0);
        ShowRoomsPalette();
        FramePlacement(15, 1); await Frame(); await Frame();
        await ClickPlacementControl(_toolButtons["floor"]);
        string empty = Session.Serialize();
        await PointerMove(6, 1); await PointerButton(6, 1, true); await PointerMove(18, 1);
        Check(Canvas.CurrentFloorProposal().Check is { Success: false, Message: GameSession.LobbyRequired },
            "floor preview omitted the required street lobby");
        await CaptureManagementView("lobby-required");
        await PointerButton(18, 1, false);
        await PointerDrag(6, -1, 18, -1);
        Check(empty == Session.Serialize(), "built a floor or basement before a street entrance");
        BeginBlueprint();
        await PointerDrag(6, 1, 18, 1);
        Check(_draft.Count == 0 && _draftWorld!.World.Floors.Count == 1, "plan bypassed entrance requirement");
        ChooseLobbyHeight(1); await PointerDrag(8, 0, 12, 0);
        SetTool("floor"); await PointerDrag(6, 1, 18, 1);
        Check(_draft.Count == 2 && empty == Session.Serialize(), "lobby followed by floor plan");
        CommitBlueprint();
        Check(Session.HasGroundLobby && World.Covers(1, 6, 19), "plan did not unlock floor after lobby");
        SetTool("floor"); await PointerMove(9, 2); await PointerButton(9, 2, true);
        Build(Session.DemolishRoom(Lobby().Id));
        empty = Session.Serialize();
        await PointerButton(11, 2, false);
        Check(Session.Serialize() == empty, "release after removing last lobby");
        GD.Print("LOBBY_REQUIRED_PASS: no upper or basement construction before G lobby, including plans and stale releases.");

        foreach (int h in new[] { 1, 2, 3 })
        {
            await Fresh(h);
            int start = 10 - h, end = 17 + h, width = end - start + 1;
            var oldRooms = World.Rooms.ToArray();
            var before = Session.Serialize();
            long cash = World.CashMinor, price = width * Catalog.GetLobby(h).CostPerBayMinor;
            int entries = World.Ledger.Count;
            await Hold(start, start - 1, 1);
            await PointerMove(end, 2);
            var preview = Canvas.CurrentLobbyProposal();
            Check(preview.Check.Success && preview.First == start && preview.Width == width && preview.Height == h
                && preview.Floor == 0 && preview.NewCount == width && preview.Check.CostMinor == price,
                $"reversed {h}F selection drifted or quote was wrong: {preview}");
            Check(ReferenceEquals(preview, Canvas.CurrentLobbyProposal()) && before == Session.Serialize(), "preview mutated layout");
            if (h == 3)
            {
                var path = System.IO.Path.Combine(_saveDirectory, "lobby-mid-drag.json");
                Check(SaveTo(path) && GameSession.Deserialize(Catalog, _rules, _locations,
                    VerticalDistrict.Core.Persistence.SaveFileStore.Load(path)).Serialize() == before, "saved a phantom lobby");
                await CaptureManagementView("lobby-preview");
            }
            await PointerButton(end, 2, false);
            var room = Lobby();
            Check(room.X == start && room.LobbyWidth == width && room.LobbyHeight == h && room.Floor == 0 &&
                World.Ledger.Count == entries + 1 && cash - World.CashMinor == price && IsLobbyTool &&
                !Canvas.HasFloorDrag && oldRooms.SequenceEqual(World.Rooms.Take(oldRooms.Length)), "commit or adjacent rooms");
            string built = Session.Serialize();
            await Fresh(h); await PointerDrag(end, 0, start, 0);
            Check(Session.Serialize() == built, "reverse drag changed transaction");
            await PointerDrag(start, 0, end, 0);
            Check(Session.Serialize() == built, "overlap charged twice");
            SetTool("select");
            await PointerClick(start + 1, h - 1);
            Check(SelectedId == room.Id, "clicking visible upper portion selected a different object");
            await CaptureManagementView($"lobby-{h}");
            Check(Session.Transport.CanReach(0, 0, 0, 30), "street corridor disconnected");
            for (int level = 0; level < h; level++)
            {
                Check(RoomAt(start, level)?.Id == room.Id && RoomAt(end, level)?.Id == room.Id
                    && RoomAt(start - 1, level) == null, "reserved wrong footprint");
                SetTool("room", "office");
                await PointerClick(start, level);
                if (level > 0)
                {
                    Check(!World.HasFloor(level, start) && !Session.Transport.CanReach(0, start, level, start)
                        && !Session.Transport.CanReach(level, 1, level, 26), "void became a corridor");
                    SetTool("floor");
                    var denial = World.QuoteFloorSpan(level, start, end + 1);
                    Check(!denial.Check.Success && denial.Check.Message.Contains("lobby", StringComparison.OrdinalIgnoreCase),
                        "missing lobby conflict");
                    await PointerDrag(start, level, end, level);
                }
                Check(built == Session.Serialize(), "room or slab subdivided lobby");
            }
            SetTool("floor"); await PointerDrag(start, h, end, h);
            Check(World.Covers(h, start, end + 1), $"level {h} on ceiling unsupported");
            SetTool("room", "office"); await PointerClick(start, h);
            var upstairs = RoomAt(start, h);
            Check(upstairs?.DefinitionId == "office" && !Session.IsAccessible(upstairs.Id), "office above needs a route");
            SetTool("elevator");
            await PointerDrag(end - 1, 0, end - 1, h);
            var lift = Session.Transport.Banks.SingleOrDefault(b => b.Definition.Id == 2)?.Definition;
            Check(lift != null && lift.Landings!.SequenceEqual(new[] { 0, h }) && lift.Stops.SequenceEqual(new[] { 0, h })
                && Session.IsAccessible(upstairs!.Id), $"lift had false landings or missing access at {h}");
            if (h > 1)
            {
                Check(Session.Transport.ValidateStair(0, start + 1).Success, "lobby staircase rejected");
                Check(Session.Transport.ValidateEscalator(0, start + 1, 1).Success, "lobby escalator rejected");
                Check(!Session.ValidateDemolishRoom(room.Id).Success, "demolishing support was offered");
            }
            Reload();
            Check(World.RoomHeight(Lobby()) == h && World.RoomWidth(Lobby()) == width && Session.IsAccessible(upstairs!.Id)
                && Enumerable.Range(1, h - 1).All(f => !World.HasFloor(f, start)), "lost geometry or route");
            GD.Print($"LOBBY_{h}F_PASS: {width} bays. Sidebar, two directions, vertical drift, occupancy, ceiling, lift, save/load.");
        }

        // Generate physical people on the right wing before extending the main hall to the left.
        await Fresh(3);
        await PointerDrag(9, 0, 18, 0);
        for (int i = 0; i < 1600 && (Session.Transport.Metrics.Waiting == 0 || Session.Transport.Metrics.Riding == 0); i++) Session.Step();
        Check(Session.Transport.Metrics.Waiting > 0 && Session.Transport.Metrics.Riding > 0, "missing active queue and rider");
        string Activity() => JsonSerializer.Serialize(new { Session.People, Session.Operations, Session.Tenants, Session.ServiceTasks,
            Session.Transport.Banks, Session.Transport.Journeys, Neighbors = World.Rooms.Where(r => r.DefinitionId != "lobby") });
        var activity = Activity();
        long lobbyId = Lobby().Id;
        var balance = World.CashMinor;
        await Hold(14, 6);
        Check(Canvas.CurrentLobbyProposal() is { NewCount: 3, ExistingCount: 6 }, "extension quote");
        await CaptureManagementView("lobby-extension");
        await PointerButton(6, 0, false);
        Check(Activity() == activity && Lobby().Id == lobbyId && Lobby().X == 6 && Lobby().LobbyWidth == 13 &&
            balance - World.CashMinor == 3 * Catalog.GetLobby(3).CostPerBayMinor, "live extension reset activity or price");
        Reload();
        Check(Activity() == activity, "loading reset activity");
        Session.Advance(1000);
        var occupied = World.Rooms.First(r => r.X == 24 && r.Floor == 1);
        Check(Session.Occupancy(occupied.Id) > 0, "expected workers in adjacent office");
        var saved = Session.Serialize();
        await Hold(18, 26);
        Check(!Canvas.CurrentLobbyProposal().Check.Success, "allowed tall hall under occupied office");
        await CaptureManagementView("lobby-conflict");
        await PointerButton(26, 0, false);
        await PointerDrag(22, 0, 23, 0);
        Check(saved == Session.Serialize(), "conflict or disconnected extension changed the world");
        await ClickPlacementControl(_lobbyHeights[2]);
        await PointerDrag(17, 0, 21, 0);
        Check(saved == Session.Serialize(), "implicit height conversion");
        GD.Print("LOBBY_I_L_PASS: active queue, rider, stable IDs, lease, occupied upper room, gap, neighbor and mismatched extension.");

        await Fresh(2);
        saved = Session.Serialize();
        await PointerDrag(10, 1, 17, 0);
        Check(!Canvas.HasFloorDrag && Session.Serialize() == saved, "non-ground press");
        await Hold(10, 15);
        GetViewport().PushInput(new InputEventKey { Pressed = true, Keycode = Key.Escape }, true);
        await PointerButton(15, 0, false);
        SetTool("room", "lobby"); await Hold(10, 15);
        Canvas.Notification((int)NotificationApplicationFocusOut); await PointerButton(15, 0, false);
        await Hold(10, 15); SetTool("floor"); await PointerButton(15, 0, false);
        SetTool("room", "lobby"); await Hold(10, 15);
        GetViewport().PushInput(new InputEventMouseButton { Position = _lobbyTool.GetGlobalRect().GetCenter(),
            ButtonIndex = MouseButton.Left, Pressed = false }, true);
        Check(!Canvas.HasFloorDrag && Session.Serialize() == saved, "cancellation, switched tools or UI release");
        await Hold(10, 15);
        GetViewport().PushInput(new InputEventKey { Pressed = true, Keycode = Key.Key3 }, true);
        await PointerButton(15, 0, false);
        Check(!Canvas.HasFloorDrag && LobbyHeight == 3 && Session.Serialize() == saved, "height change placed stale proposal");
        await Hold(10, 15);
        Build(World.BuildFloorSpan(1, 12, 14));
        saved = Session.Serialize();
        await PointerButton(15, 0, false);
        Check(Session.Serialize() == saved, "stale geometry");
        await Fresh(3);
        await Hold(10, 15);
        Check(Canvas.CurrentLobbyProposal().Check.Success, "missing affordable preview");
        Build(World.ApplyOperatingTransaction(Catalog.GetLobby(3).CostPerBayMinor - World.CashMinor, Session.Tick,
            "Test.Expense", null, "Funds changed while held."));
        saved = Session.Serialize();
        await PointerButton(15, 0, false);
        Check(Session.Serialize() == saved, "unaffordable span was shortened or built");
        await Fresh(2);
        await Hold(8, 12);
        Canvas.ChangeZoom(1.13f); Canvas.Pan(new Vector2(57, -38)); ApplyInterfaceTextSize(20);
        await Frame(); await Frame(); await PointerMove(18, 2);
        Check(Canvas.CurrentLobbyProposal() is { First: 8, Width: 11, Height: 2, Floor: 0 }, "camera or interface shifted anchor");
        await PointerButton(18, 2, false);
        Check(Lobby() is { X: 8, LobbyWidth: 11, LobbyHeight: 2 }, "zoom release mismatch");
        ApplyInterfaceTextSize(15);
        await Fresh(1); await PointerClick(10, 0);
        Check(Lobby().LobbyWidth == 1, "minimum click");
        Build(Session.SetOpen(Lobby().Id, false)); await PointerDrag(10, 0, 15, 0);
        Check(Session.OperationFor(Lobby().Id)?.Open == false, "extension reopened closed lobby");
        await Fresh(3);
        saved = Session.Serialize();
        BeginBlueprint(); SetTool("room", "lobby"); await PointerDrag(10, 0, 15, 0);
        await PointerDrag(12, 0, 18, 0);
        SetTool("floor"); await PointerDrag(10, 3, 18, 3);
        Check(_draft.Count == 3 && _draftWorld!.World.Covers(3, 10, 19) && Session.Serialize() == saved, "draft mutated live state");
        UndoBlueprint(); CommitBlueprint();
        Check(Lobby().LobbyWidth == 9 && Lobby().LobbyHeight == 3 && !World.HasFloor(3, 10), "blueprint replay or undo");
        LobbyHeight = 1;
        GD.Print("LOBBY_DRAG_PASS: A through O, cancellation, release validation, camera, scale, closure and blueprints.");
    }
}
