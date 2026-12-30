using Godot;
using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task PointerMove(int x, int floor)
    {
        var point = Canvas.GetGlobalTransformWithCanvas() * Canvas.CellCenter(x, floor);
        GetViewport().PushInput(new InputEventMouseMotion { Position = point }, true);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }
    private async Task PointerButton(int x, int floor, bool pressed)
    {
        var point = Canvas.GetGlobalTransformWithCanvas() * Canvas.CellCenter(x, floor);
        GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = pressed, Position = point }, true);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }
    private async Task PointerClick(int x, int floor)
    { await PointerMove(x, floor); await PointerButton(x, floor, true); await PointerButton(x, floor, false); }
    private async Task PointerDrag(int startX, int startFloor, int finishX, int finishFloor)
    { await PointerMove(startX, startFloor); await PointerButton(startX, startFloor, true); await PointerMove(finishX, finishFloor); await PointerButton(finishX, finishFloor, false); }
    private void FramePlacement(int x, int floor) => Canvas.Pan(new Vector2(Canvas.Size.X * .46f, Canvas.Size.Y * .64f) - Canvas.CellCenter(x, floor));

    // Desktop mouse motion can arrive between two synthetic events. Require the
    // displayed quote to match the tested gesture in the frame that gets saved.
    private async Task CapturePlacementPreview(string name, int x, int floor)
    {
        if (!OS.GetCmdlineUserArgs().Contains("--management-captures")) return;
        var expected = Canvas.TransportDraftAt(x, floor);
        for (int attempt = 0; attempt < 5; attempt++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            var point = Canvas.GetGlobalTransformWithCanvas() * Canvas.CellCenter(x, floor);
            GetViewport().PushInput(new InputEventMouseMotion { Position = point }, true);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            if (Canvas.VisibleTransportDraft != expected) continue;
            using var image = GetViewport().GetTexture().GetImage();
            var result = image.SavePng($"res://artifacts/placement-{name}.png");
            if (result != Error.Ok) throw new Exception($"Could not capture {name} ({result}).");
            return;
        }
        throw new Exception($"The {name} capture did not show the expected draft {expected}.");
    }

    private GameSession PlacementFixture(bool splitRoof = false)
    {
        var fixture = OfficeCommuteScenario.Create(Catalog, _rules, _locations, officeCount: 1, elevatorCapacity: 8, sandbox: true);
        fixture.Advance(800);
        if (splitRoof)
        {
            static void Add(CommandResult result) { if (!result.Success) throw new Exception(result.Message); }
            Add(fixture.World.BuildFloorSpan(-1, 0, ConstructionWorld.LegacyWidth));
            for (var level = 4; level <= 5; level++)
            {
                Add(fixture.World.BuildFloorSpan(level, 0, 9));
                Add(fixture.World.BuildFloorSpan(level, 20, ConstructionWorld.LegacyWidth));
            }
            Add(fixture.BuildRoom("office", 0, 4));
            Add(fixture.BuildRoom("shop", 21, 4));
        }
        return fixture;
    }

    private async Task ClickPlacementControl(Control target)
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (_sidebarScroll.IsAncestorOf(target)) _sidebarScroll.EnsureControlVisible(target);
        else _propertyScroll.EnsureControlVisible(target);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var point = target.GetGlobalRect().GetCenter();
        GetViewport().PushInput(new InputEventMouseMotion { Position = point }, true);
        foreach (var down in new[] { true, false })
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = point }, true);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private async Task ChooseTransportTool(string tool)
    {
        var saved = Session.Serialize();
        if (!_sidebarTransport.IsVisibleInTree()) await ClickPlacementControl(_sidebarChoices["Transport"].Row);
        await ClickPlacementControl(_toolButtons[tool]);
        if (ActiveTool != tool || !_toolButtons[tool].ButtonPressed || saved != Session.Serialize())
            throw new Exception($"Choosing {tool} in the sidebar failed or leaked through to the building.");
    }

    private async Task VerifyTransportPlacement()
    {
        Session = PlacementFixture(); ResetSessionView(); _runner.SetSpeed(0);
        var office = World.Rooms.Single(room => room.DefinitionId == "office");
        var rooms = JsonSerializer.Serialize(World.Rooms); var tenant = JsonSerializer.Serialize(Session.TenantFor(office.Id));
        var people = JsonSerializer.Serialize(Session.People); var occupancy = Session.Occupancy(office.Id);
        if (occupancy == 0) throw new Exception("Placement fixture needs a genuinely occupied office.");
        await ChooseTransportTool("stair"); FramePlacement(2, 2); await PointerMove(2, 2);
        var before = Session.Serialize(); var cash = World.CashMinor; var ledger = World.Ledger.Count;
        if (!PreviewAt(2, 2).Success || before != Session.Serialize()) throw new Exception("Stair preview mutated state or rejected legal room coexistence.");
        await CapturePlacementPreview("stairs-preview", 2, 2); await PointerClick(2, 2);
        if (Session.Transport.Stairs.Count != 1 || World.CashMinor != cash - _rules.StairCostMinor || World.Ledger.Count != ledger + 1
            || ActiveTool != "stair" || rooms != JsonSerializer.Serialize(World.Rooms) || tenant != JsonSerializer.Serialize(Session.TenantFor(office.Id))
            || people != JsonSerializer.Serialize(Session.People) || occupancy != Session.Occupancy(office.Id))
            throw new Exception("One stair click did not preserve room identity, contract, occupants and one paid transaction.");
        if (!Session.Transport.CanReach(2, 2, 3, 2, TransportActivity.HousekeepingDuty))
            throw new Exception("Complete stair placement did not immediately create its duty traversal.");
        before = Session.Serialize(); await PointerClick(2, 2);
        if (before != Session.Serialize()) throw new Exception("Duplicate stair placement was not atomic.");
        await ChooseTransportTool("inspect-transport"); await PointerClick(2, 2);
        if (SelectedConnection != (2, 2) || !_inspector.Text.Contains("Lower landing")) throw new Exception("Co-located staircase cannot be selected.");
        await CaptureManagementView("placement-stairs-built");
        await ChooseTransportTool("inspect-room"); await PointerClick(2, 3);
        if (SelectedId != office.Id) throw new Exception("Room beneath transport cannot be selected independently.");
        await ChooseTransportTool("remove-transport"); await PointerClick(2, 2);
        if (Session.Transport.Stairs.Count != 0 || rooms != JsonSerializer.Serialize(World.Rooms)
            || tenant != JsonSerializer.Serialize(Session.TenantFor(office.Id))) throw new Exception("Removing transport altered its co-located room.");
        GD.Print("TRANSPORT_PLACEMENT_STAIR_PASS: real viewport click, full-unit preview, occupied-room coexistence, one charge, immediate duty route, independent selection, duplicate rejection and isolated demolition.");
        await VerifyAdditionalPlacement(office.Id);
        await VerifyTransportWings();
        await VerifyShaftThroughEntrance();
        await VerifyConfiguredPlacement();
        GD.Print("TRANSPORT_PLACEMENT_SMOKE_PASS: construction through real viewport input, shared placement validation, safe live editing and saved continuation.");
    }

    private async Task VerifyAdditionalPlacement(long occupiedOffice)
    {
        void Must(CommandResult result) { if (!result.Success) throw new Exception(result.Message); }
        SetTool("stair"); FramePlacement(2, 1); await PointerClick(2, 1); await PointerClick(2, 2);
        if (Session.Transport.Stairs.Count != 2) throw new Exception("Successive stair units could not share their landing floor.");
        await CaptureManagementView("placement-stacked");
        await ChooseTransportTool("escalator"); FramePlacement(6, 0); await PointerClick(6, 0); await PointerClick(6, 1);
        if (Session.Transport.Stairs.Count(connection => connection.X == 6 && connection.Direction == 1) != 2)
            throw new Exception("One-click complete escalators or their consecutive placement failed.");
        var connections = JsonSerializer.Serialize(Session.Transport.Stairs);
        SetTool("room", "office"); FramePlacement(6, 1); await PointerClick(6, 1);
        if (RoomAt(6, 1)?.DefinitionId != "office" || connections != JsonSerializer.Serialize(Session.Transport.Stairs))
            throw new Exception("Building a room after transport changed its connections.");
        SetTool("room", "office"); FramePlacement(6, 2); await PointerClick(6, 2);
        var roomId = RoomAt(6, 2)?.Id ?? throw new Exception("Reverse-order room fixture failed.");
        SetTool("escalator"); await PointerClick(6, 2);
        if (RoomAt(6, 2)?.Id != roomId || Session.Transport.Stairs.Count(connection => connection.X == 6) != 3)
            throw new Exception("Transport after room construction replaced the room or rejected a shared landing.");
        if (TransportPlacementWarning(Canvas.TransportDraftAt(6, 0)) != "" ||
            !Session.Transport.CanReach(3, 6, 0, 6) || !Session.Transport.CanReach(0, 6, 3, 6))
            throw new Exception("A complete escalator stack must connect in both directions.");
        await CaptureManagementView("placement-escalators");
        SetTool("stair"); await PointerMove(8, 1); var before = Session.Serialize();
        if (PreviewAt(8, 1).Success) throw new Exception("Incompatible connection overlap was accepted.");
        await CapturePlacementPreview("rejected", 8, 1); await PointerClick(8, 1);
        if (before != Session.Serialize()) throw new Exception("Rejected overlap changed authoritative state.");
        FramePlacement(20, 3); await PointerClick(20, 3);
        if (before != Session.Serialize()) throw new Exception("Missing upper landing generated a hidden floor or partial stair.");

        // The exact same pointer-to-grid path is exercised after camera and text layout changes.
        Canvas.ChangeZoom(.75f); Canvas.Pan(new Vector2(41, -27)); ApplyInterfaceTextSize(18);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        SetTool("stair"); FramePlacement(23, 0); await PointerClick(23, 0);
        if (!Session.Transport.Stairs.Any(connection => connection.X == 23 && connection.LowerFloor == 0))
            throw new Exception("Camera/text scaling changed committed placement coordinates.");
        ApplyInterfaceTextSize(15); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        await ChooseTransportTool("elevator"); FramePlacement(14, 1);
        var bankCount = Session.Transport.Banks.Count; var cash = World.CashMinor; var entries = World.Ledger.Count;
        await PointerMove(14, 0); await PointerButton(14, 0, true); await PointerMove(17, 2);
        before = Session.Serialize(); await CapturePlacementPreview("elevator-preview", 17, 2);
        if (before != Session.Serialize() || !Canvas.HasTransportDraft) throw new Exception("Elevator preview modified authoritative state.");
        await PointerButton(17, 2, false);
        var upward = Session.Transport.Banks.SingleOrDefault(bank => bank.Definition.X == 14)?.Definition;
        if (upward == null || upward.MinFloor != 0 || upward.MaxFloor != 2 || !upward.Stops.SequenceEqual(new[] { 0, 1, 2 })
            || Session.Transport.Banks.Count != bankCount + 1 || cash - World.CashMinor != _rules.ElevatorCostMinor || World.Ledger.Count != entries + 1)
            throw new Exception("Upward drag failed its fixed horizontal anchor or single installation transaction.");
        var savedLift = JsonSerializer.Serialize(ElevatorAt(14, 2));
        SetTool("room", "office"); await PointerClick(12, 2);
        if (RoomAt(14, 2)?.DefinitionId != "office" || JsonSerializer.Serialize(ElevatorAt(14, 2)) != savedLift)
            throw new Exception("Adding an office behind a shaft changed the elevator.");
        await ChooseTransportTool("elevator-express"); FramePlacement(20, 2); await PointerDrag(20, 3, 23, 1);
        var downward = Session.Transport.Banks.SingleOrDefault(bank => bank.Definition.X == 20)?.Definition;
        if (downward == null || downward.MinFloor != 1 || downward.MaxFloor != 3
            || !downward.Stops.SequenceEqual(new[] { 1, 3 }) || downward.Landings?.Length != 3 || downward.TypeId != "express")
            throw new Exception("Downward drag above ground lost extent, landing or initial express-stop policy.");
        await CaptureManagementView("placement-elevators-built");

        SetTool("elevator"); FramePlacement(17, 1); before = Session.Serialize();
        await PointerMove(17, 0); await PointerButton(17, 0, true); await PointerMove(17, 2);
        GetViewport().PushInput(new InputEventKey { Keycode = Key.Escape, Pressed = true }, true);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); await PointerButton(17, 2, false);
        if (Canvas.HasTransportDraft || ActiveTool != "select" || before != Session.Serialize())
            throw new Exception("Escape did not cancel a non-authoritative shaft preview.");
        SetTool("elevator"); await PointerMove(17, 0); await PointerButton(17, 0, true);
        OpenLiftManagement(1, 1); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await PointerClick(17, 2);
        if (before != Session.Serialize() || Canvas.HasTransportDraft) throw new Exception("A modal panel leaked a construction gesture.");
        if (!LiftManagementOpen || _lmConfiguringBank || _lmBankId != 1 || !_lmAdd.IsVisibleInTree() || _lmAdd.Disabled)
            throw new Exception("Elevator Management did not offer to add a car to the existing shaft.");
        var fleet = Session.Transport.Cars.Where(car => car.BankId == 1).ToArray();
        _lmAdd.EmitSignal(BaseButton.SignalName.Pressed);
        _lmConfirm.EmitSignal(BaseButton.SignalName.Pressed);
        _lmWindow.Hide();
        var expanded = Session.Transport.Cars.Where(car => car.BankId == 1).ToArray();
        if (fleet.Length == 0 || expanded.Length != fleet.Length + 1 || expanded.Any(car => car.X != fleet[0].X))
            throw new Exception("Adding a car failed to preserve the installation footprint.");

        var sharedLayout = Session.Serialize();
        if (GameSession.Deserialize(Catalog, _rules, _locations, sharedLayout).Serialize() != sharedLayout)
            throw new Exception("Co-located rooms and complete connections changed on load.");
        // Isolate elevator demand: the newly placed nearby stairs are otherwise a legitimate faster route.
        foreach (var connection in Session.Transport.Stairs.ToArray())
        {
            SetTool("remove-transport"); FramePlacement(connection.X, connection.LowerFloor);
            await PointerClick(connection.X, connection.LowerFloor);
        }
        foreach (var bank in Session.Transport.Banks.Where(bank => bank.Definition.Id != 1).ToArray())
            Must(Session.Transport.SetBankOutOfService(bank.Definition.Id, true));

        Must(World.BuildFloorSpan(4, 0, ConstructionWorld.LegacyWidth)); Must(World.BuildFloorSpan(-1, 0, ConstructionWorld.LegacyWidth)); Must(Session.SetOpen(occupiedOffice, false));
        for (var second = 0; second < 600 && !Session.Transport.Cars.Any(car => car.BankId == 1 && car.State == CarState.Traveling && car.PassengerCount > 0); second++) Session.Step();
        if (!Session.Transport.Cars.Any(car => car.BankId == 1 && car.State == CarState.Traveling && car.PassengerCount > 0))
            throw new Exception("Live extension fixture has no moving occupied car.");
        var cars = JsonSerializer.Serialize(Session.Transport.Cars); var journeys = JsonSerializer.Serialize(Session.Transport.Journeys);
        var oldStops = Session.Transport.Banks.Single(bank => bank.Definition.Id == 1).Definition.Stops.ToArray();
        cash = World.CashMinor; Refresh(); await ChooseTransportTool("extend-elevator"); FramePlacement(27, 3);
        await PointerMove(27, 3); await PointerButton(27, 3, true); await PointerMove(29, 4);
        before = Session.Serialize(); await CapturePlacementPreview("extension-preview", 29, 4);
        if (before != Session.Serialize()) throw new Exception("Extension preview changed passengers or money.");
        await PointerButton(29, 4, false);
        var extended = Session.Transport.Banks.Single(bank => bank.Definition.Id == 1).Definition;
        if (extended.MaxFloor != 4 || !extended.Stops.SequenceEqual(oldStops) || extended.Landings?.Contains(4) != true
            || cars != JsonSerializer.Serialize(Session.Transport.Cars) || journeys != JsonSerializer.Serialize(Session.Transport.Journeys)
            || cash - World.CashMinor != Catalog.FloorConstructionCostMinor)
            throw new Exception("Live extension reset its identity, cars, passengers, stops, or charged more than its added geometry.");
        FramePlacement(27, 0); await PointerDrag(27, 0, 25, -1);
        if (Session.Transport.Banks.Single(bank => bank.Definition.Id == 1).Definition.MinFloor != -1
            || cars != JsonSerializer.Serialize(Session.Transport.Cars)) throw new Exception("Basement extension changed live cars.");
        before = Session.Serialize(); FramePlacement(27, 3); await PointerDrag(27, 4, 27, 2);
        if (before != Session.Serialize()) throw new Exception("Unsafe shortening changed an occupied installation.");
        SetTool("remove-transport"); await PointerClick(27, 3);
        if (before != Session.Serialize()) throw new Exception("Occupied elevator removal lost authoritative passengers.");
        SetTool("inspect-transport"); await PointerClick(27, 2); await CaptureManagementView("placement-extension-built");
        await ClickPlacementControl(_landingButtons[4]);
        if (Session.Serialize() != before || _landingButtons[4].ButtonPressed || !_status.Text.Contains("unload"))
            throw new Exception("Stop editing lost an occupied car's state or failed to explain the rejection.");
        var resumed = GameSession.Deserialize(Catalog, _rules, _locations, before);
        Session.Advance(400); resumed.Advance(400);
        if (Session.Serialize() != resumed.Serialize()) throw new Exception("Saved layout/active extension did not resume exactly.");

        Must(World.BuildFloorSpan(5, 0, ConstructionWorld.LegacyWidth)); Must(World.BuildFloorSpan(6, 0, ConstructionWorld.LegacyWidth)); await ChooseTransportTool("elevator-service"); FramePlacement(22, 5);
        await PointerMove(22, 5); await PointerButton(22, 5, true); await PointerMove(22, 6);
        var draft = Canvas.TransportDraftAt(22, 6);
        if (!PreviewTransportDraft(draft).Success || !TransportPlacementWarning(draft).StartsWith("Access warning:"))
            throw new Exception("Structurally valid isolated construction was rejected or lost its access warning.");
        before = Session.Serialize(); await CapturePlacementPreview("disconnected", 22, 6);
        if (before != Session.Serialize()) throw new Exception("Access warning mutated the tower.");
        await PointerButton(22, 6, false);
        if (!Session.Transport.Banks.Any(bank => bank.Definition.X == 22 && bank.Definition.MinFloor == 5 && bank.Definition.MaxFloor == 6))
            throw new Exception("Disconnected but supported installation could not be constructed.");
        GD.Print("TRANSPORT_PLACEMENT_FULL_PASS: stacked complete units, both room orders, overlap/support rejection, pan/zoom/text scaling, upward/downward anchored drags, cancellation/UI isolation, compact car control, moving-rider two-ended extension, safe edit rejection, saved continuation and disconnected access warning.");
    }

    private async Task VerifyTransportWings()
    {
        Session = PlacementFixture(splitRoof: true);
        ResetSessionView(); _runner.SetSpeed(0);
        await ChooseTransportTool("stair"); FramePlacement(14, 3);
        var saved = Session.Serialize();
        await PointerMove(14, 3); await CapturePlacementPreview("split-roof", 14, 3);
        await PointerClick(14, 3);
        if (PreviewAt(14, 3).Success || saved != Session.Serialize())
            throw new Exception("Stairs found support across the gap between the wings.");
        FramePlacement(27, 3);
        await PointerClick(28, 3);
        if (!PreviewAt(28, 3).Message.Contains("between transport") || Session.Serialize() != saved)
            throw new Exception("The default lateral transport gap was ignored.");
        await PointerClick(29, 3);
        if (!Session.Transport.CanReach(0, 0, 4, 29) || Session.Transport.CanReach(0, 0, 4, 2))
            throw new Exception("Separate wings incorrectly shared landing access.");
        FramePlacement(2, 4);
        if (!TransportPlacementWarning(Canvas.TransportDraftAt(2, 4)).StartsWith("Access warning:"))
            throw new Exception("An isolated wing inherited another wing's access.");
        await PointerClick(2, 3);
        if (TransportPlacementWarning(Canvas.TransportDraftAt(2, 4)) != "")
            throw new Exception("Cached access ignored a new stair to the west wing.");
        await ChooseTransportTool("escalator");
        if (TransportPlacementWarning(Canvas.TransportDraftAt(6, 4)) != "")
            throw new Exception("The lower landing is a valid boarding point.");
        await PointerClick(6, 4);
        if (!Session.Transport.CanReach(5, 6, 4, 6) || !Session.Transport.CanReach(4, 6, 5, 6))
            throw new Exception("A single escalator click must supply both directions.");
        var shop = RoomAt(22, 4);
        await ChooseTransportTool("elevator"); FramePlacement(22, 4);
        if (!PreviewAt(22, 5).Success || Canvas.TransportDraftAt(22, 5).MinFloor != 4)
            throw new Exception("A valid descending roof start is blocked.");
        await PointerDrag(22, 5, 20, 3);
        var lift = ElevatorAt(22, 4)?.Definition ?? throw new Exception("Roof drag did not build through the shop.");
        if (shop == null || RoomAt(22, 4) != shop || lift.MinFloor != 3 || lift.MaxFloor != 5)
            throw new Exception("The descending lift changed the shop.");
        await ChooseTransportTool("inspect-transport"); await PointerClick(22, 4);
        if (SelectedBankId != lift.Id) throw new Exception("Cannot inspect a co-located elevator.");
        saved = Session.Serialize();
        await ClickPlacementControl(_showShaft);
        if (ShowShaft(lift.Id) || !ShowShaft(1) || saved != Session.Serialize())
            throw new Exception("Hiding a shaft affected the simulation or a different installation.");
        await CaptureManagementView("placement-behind-shaft");
        await ClickPlacementControl(_showShaft);
        await ClickPlacementControl(_landingButtons[5]);
        if (!ShowShaft(lift.Id) || !ElevatorAt(22, 4)!.Definition.Stops.SequenceEqual(new[] { 3, 4 }))
            throw new Exception("Inspector failed to skip the top landing.");
        await ClickPlacementControl(_editExtent);
        var cash = World.CashMinor;
        await PointerDrag(22, 5, 23, 4);
        if (ElevatorAt(22, 5) != null || ElevatorAt(22, 4)?.Definition.Id != lift.Id || World.CashMinor != cash)
            throw new Exception("Safe shortening of the selected elevator failed.");
        await PointerDrag(22, 4, 23, 5);
        if (ElevatorAt(22, 5)?.Definition.Id != lift.Id || _landingButtons[5].ButtonPressed
            || World.CashMinor != cash - Catalog.FloorConstructionCostMinor)
            throw new Exception("Re-extending the same elevator lost its identity, disabled stop or incremental quote.");
        await ClickPlacementControl(_landingButtons[5]);
        if (!ElevatorAt(22, 5)!.Definition.Stops.Contains(5) || !Session.Transport.CanReach(0, 0, 5, 22))
            throw new Exception("Clicking the new landing did not restore service and invalidate routes.");
        saved = Session.Serialize();
        if (GameSession.Deserialize(Catalog, _rules, _locations, saved).Serialize() != saved)
            throw new Exception("Edited elevator, room or wing coverage changed on load.");
        await ChooseTransportTool("elevator-express"); FramePlacement(22, 2);
        await PointerDrag(22, 0, 22, 2);
        var lower = ElevatorAt(22, 2)?.Definition;
        if (lower == null || lower.Id == lift.Id || lower.MaxFloor != 2 || ElevatorAt(22, 3)?.Definition.Id != lift.Id)
            throw new Exception("A new installation in the same bay merged with the one above it.");
        saved = Session.Serialize();
        await ChooseTransportTool("extend-elevator"); await PointerDrag(22, 2, 22, 3);
        if (saved != Session.Serialize()) throw new Exception("A shaft extension overwrote a neighboring installation.");
        await ChooseTransportTool("remove-transport"); await PointerClick(22, 4);
        if (SelectedBankId != null || ElevatorAt(22, 4) != null || RoomAt(22, 4) != shop || ElevatorAt(22, 2)?.Definition.Id != lower.Id)
            throw new Exception("Removing the elevator affected another object or retained a stale selection.");

        await ChooseTransportTool("elevator-service"); FramePlacement(14, 1);
        if (TransportPlacementWarning(new("elevator-service", 14, -1, 1)) != "")
            throw new Exception("Access warning missed the enabled middle stop at ground.");
        saved = Session.Serialize();
        foreach (var x in new[] { -30f, 60f, Canvas.Size.X - 100 })
        {
            await PointerMove(14, 0); await PointerButton(14, 0, true); await PointerMove(14, 2);
            if (!Canvas.HasTransportDraft) throw new Exception("Missing drag before panel release.");
            var point = Canvas.GetGlobalTransformWithCanvas() * new Vector2(x, Canvas.CellCenter(14, 2).Y);
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = point }, true);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (Canvas.HasTransportDraft || saved != Session.Serialize())
                throw new Exception("A drag released outside or over a panel committed construction.");
        }
        await PointerMove(17, 0); await PointerButton(17, 0, true); await PointerMove(17, 2);
        if (!Canvas.HasTransportDraft || !PreviewAt(17, 2).Success || !Session.Transport.BuildStair(1, 17).Success)
            throw new Exception("Failed to prepare a change of geometry during the drag.");
        saved = Session.Serialize(); await PointerButton(17, 2, false);
        if (saved != Session.Serialize() || !_status.Text.Contains("overlap"))
            throw new Exception("Release failed to revalidate a new conflicting connection.");
        await PointerMove(14, 0); await PointerButton(14, 0, true); await PointerMove(14, 2);
        if (!Canvas.HasTransportDraft || !PreviewAt(14, 2).Success) throw new Exception("Cannot start stale-quote test.");
        if (!World.ApplyOperatingTransaction(-World.CashMinor, Session.Tick, "TestFixture.Capital", null, "Funds changed during a drag.").Success)
            throw new Exception("Failed to set up stale quote.");
        saved = Session.Serialize(); await PointerButton(14, 2, false);
        if (saved != Session.Serialize() || !_status.Text.Contains("Insufficient"))
            throw new Exception("Release failed to revalidate construction funds.");
        GD.Print("TRANSPORT_WINGS_PASS: sidebar actions, missing support, one-bay spacing, isolated wings, two-way escalators, middle stops, shaft visibility, landing clicks, safe shortening, independent shafts in one bay, panel/outside cancellation and release-time geometry and funds.");
    }

    private async Task VerifyShaftThroughEntrance()
    {
        Session = new GameSession(Catalog, _rules, _locations, sandbox: true);
        ResetSessionView(); _runner.SetSpeed(0);
        if (!Session.BuildLobby(0, 6, 20, 3).Success || !World.BuildFloorSpan(3, 6, 20).Success)
            throw new Exception("Cannot prepare the tall entrance for a shaft drag.");
        Refresh(); FramePlacement(12, 1);
        await ChooseTransportTool("stair");
        var saved = Session.Serialize();
        await PointerClick(11, 0);
        for (int level = 0; level < 3; level++)
        {
            if (ConnectionAt(13, level) is not { Direction: 0, X: 11 } stair || stair.LowerFloor != level)
                throw new Exception("Stacked stairs must span all three bays inside the lobby.");
        }
        if (!Session.Transport.CanReach(0, 6, 3, 19) || !Session.Transport.CanReach(3, 19, 0, 6)
            || Session.Transport.CanReach(0, 6, 1, 14) || World.HasFloor(1, 11) || World.HasFloor(2, 13))
            throw new Exception("Lobby stairs need a two-way route without exposing the surrounding void.");
        await ChooseTransportTool("elevator");
        await PointerDrag(9, 0, 9, 3);
        await PointerDrag(15, 3, 15, 0);
        foreach (var x in new[] { 9, 15 })
        {
            var shaft = ElevatorAt(x, 1)?.Definition;
            if (shaft?.Landings == null || !shaft.Landings.SequenceEqual(new[] { 0, 3 })
                || !shaft.Stops.SequenceEqual(shaft.Landings) || World.HasFloor(1, x) || World.HasFloor(2, x))
                throw new Exception("A lobby crossing must keep its shaft but omit both intermediate landings.");
        }
        saved = Session.Serialize();
        if (GameSession.Deserialize(Catalog, _rules, _locations, saved).Serialize() != saved)
            throw new Exception("Loading introduced a floor or landing inside a lobby.");
        GD.Print("TRANSPORT_ENTRANCE_PASS: upward and downward shaft drags cross an open entrance without inventing floors or stops.");
    }

    private async Task VerifyConfiguredPlacement()
    {
        // Deliberate test value, not an assertion about reference-game units.
        var content = JsonSerializer.SerializeToNode(_rules, SimulationRules.JsonOptions)!;
        content["transport"]!["placement"]![0]!["horizontalClearanceBays"] = 2;
        content["transport"]!["escalatorIncludesReturnLane"] = true;
        var custom = SimulationRules.Load(content.ToJsonString(), Catalog);
        Session = new GameSession(Catalog, custom, _locations, sandbox: true); ResetSessionView(); _runner.SetSpeed(0);
        if (!World.BuildFloorSpan(1, 0, ConstructionWorld.LegacyWidth).Success || !Session.Transport.InstallBank(new(1, 10, 0, 1, [0, 1]), custom.ElevatorCostMinor).Success)
            throw new Exception("Configured-clearance fixture failed.");
        await ChooseTransportTool("stair"); FramePlacement(6, 0); await PointerMove(6, 0);
        var before = Session.Serialize();
        // One free bay meets the body spacing policy but fails this wider landing.
        var conflict = PreviewAt(6, 0);
        if (conflict.Success || !conflict.Message.Contains("landing clearance"))
            throw new Exception("Configured lateral landing clearance was ignored.");
        await CapturePlacementPreview("clearance", 6, 0); await PointerClick(6, 0);
        if (before != Session.Serialize()) throw new Exception("Rejected clearance overlap changed the tower.");
        await PointerClick(5, 0);
        if (!Session.Transport.Stairs.Any(connection => connection.X == 5)) throw new Exception("Separated connection still rejected valid landing clearance.");
        if (!World.BuildFloorSpan(2, 0, ConstructionWorld.LegacyWidth).Success) throw new Exception("Could not build the upper escalator landing.");
        await ChooseTransportTool("escalator"); FramePlacement(14, 1);
        var entries = World.Ledger.Count;
        await PointerClick(14, 1);
        if (_toolButtons.Keys.Count(key => key.StartsWith("escalator", StringComparison.Ordinal)) != 1 || World.Ledger.Count != entries + 1 || Session.Transport.Stairs.Count != 2
            || !Session.Transport.CanReach(1, 14, 2, 14) || !Session.Transport.CanReach(2, 14, 1, 14))
            throw new Exception("The escalator required a second purchase or lost a direction.");
        await ChooseTransportTool("stair");
        var saved = Session.Serialize();
        if (GameSession.Deserialize(Catalog, custom, _locations, saved).Serialize() != saved)
            throw new Exception("Configured placement geometry did not persist through its content fingerprint.");
        var charge = World.ApplyOperatingTransaction(-World.CashMinor, Session.Tick, "TestFixture.Capital", null,
            "Explicit insufficient-funds construction acceptance fixture.");
        if (!charge.Success) throw new Exception(charge.Message);
        Refresh();
        FramePlacement(20, 0); await PointerMove(20, 0); before = Session.Serialize();
        if (PreviewAt(20, 0).Success || !PreviewAt(20, 0).Message.Contains("Insufficient"))
            throw new Exception("Placement preview omitted insufficient funds.");
        await CapturePlacementPreview("unaffordable", 20, 0); await PointerClick(20, 0);
        if (before != Session.Serialize()) throw new Exception("Unaffordable placement changed geometry or money.");
    }
}
