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

    private async Task VerifyTransportPlacement()
    {
        Session = OfficeCommuteScenario.Create(Catalog, _rules, _locations, officeCount: 1, elevatorCapacity: 8);
        Session.Advance(800); ResetSessionView(); _runner.SetSpeed(0);
        var office = World.Rooms.Single(room => room.DefinitionId == "office");
        var rooms = JsonSerializer.Serialize(World.Rooms); var tenant = JsonSerializer.Serialize(Session.TenantFor(office.Id));
        var people = JsonSerializer.Serialize(Session.People); var occupancy = Session.Occupancy(office.Id);
        if (occupancy == 0) throw new Exception("Placement fixture needs a genuinely occupied office.");
        SetTool("stair"); FramePlacement(2, 2); await PointerMove(2, 2);
        var before = Session.Serialize(); var cash = World.CashMinor; var ledger = World.Ledger.Count;
        if (!PreviewAt(2, 2).Success || before != Session.Serialize()) throw new Exception("Stair preview mutated state or rejected legal room coexistence.");
        await CaptureManagementView("placement-stairs-preview"); await PointerClick(2, 2);
        if (Session.Transport.Stairs.Count != 1 || World.CashMinor != cash - _rules.StairCostMinor || World.Ledger.Count != ledger + 1
            || ActiveTool != "stair" || rooms != JsonSerializer.Serialize(World.Rooms) || tenant != JsonSerializer.Serialize(Session.TenantFor(office.Id))
            || people != JsonSerializer.Serialize(Session.People) || occupancy != Session.Occupancy(office.Id))
            throw new Exception("One stair click did not preserve room identity, contract, occupants and one paid transaction.");
        if (!Session.Transport.CanReach(2, 2, 3, 2, TransportActivity.HousekeepingDuty))
            throw new Exception("Complete stair placement did not immediately create its duty traversal.");
        before = Session.Serialize(); await PointerClick(2, 2);
        if (before != Session.Serialize()) throw new Exception("Duplicate stair placement was not atomic.");
        SetTool("inspect-transport"); await PointerClick(2, 2);
        if (SelectedConnection != (2, 2) || !_inspector.Text.Contains("Lower landing")) throw new Exception("Co-located staircase cannot be selected.");
        await CaptureManagementView("placement-stairs-built");
        SetTool("inspect-room"); await PointerClick(2, 3);
        if (SelectedId != office.Id) throw new Exception("Room beneath transport cannot be selected independently.");
        SetTool("remove-transport"); await PointerClick(2, 2);
        if (Session.Transport.Stairs.Count != 0 || rooms != JsonSerializer.Serialize(World.Rooms)
            || tenant != JsonSerializer.Serialize(Session.TenantFor(office.Id))) throw new Exception("Removing transport altered its co-located room.");
        GD.Print("TRANSPORT_PLACEMENT_STAIR_PASS: real viewport click, full-unit preview, occupied-room coexistence, one charge, immediate duty route, independent selection, duplicate rejection and isolated demolition.");
        await VerifyAdditionalPlacement(office.Id);
        await VerifyConfiguredPlacement();
        GD.Print("TRANSPORT_PLACEMENT_SMOKE_PASS: construction through real viewport input, shared placement validation, safe live editing and saved continuation.");
    }

    private async Task VerifyAdditionalPlacement(long occupiedOffice)
    {
        void Must(CommandResult result) { if (!result.Success) throw new Exception(result.Message); }
        SetTool("stair"); FramePlacement(2, 1); await PointerClick(2, 1); await PointerClick(2, 2);
        if (Session.Transport.Stairs.Count != 2) throw new Exception("Successive stair units could not share their landing floor.");
        await CaptureManagementView("placement-stacked");
        SetTool("escalator-up"); FramePlacement(8, 0); await PointerClick(8, 0); await PointerClick(8, 1);
        if (Session.Transport.Stairs.Count(connection => connection.X == 8 && connection.Direction == 1) != 2)
            throw new Exception("One-click complete escalators or their consecutive placement failed.");
        var connections = JsonSerializer.Serialize(Session.Transport.Stairs);
        SetTool("room", "office"); FramePlacement(6, 1); await PointerClick(6, 1);
        if (RoomAt(8, 1)?.DefinitionId != "office" || connections != JsonSerializer.Serialize(Session.Transport.Stairs))
            throw new Exception("Building a room after transport changed its connections.");
        SetTool("room", "office"); FramePlacement(6, 2); await PointerClick(6, 2);
        var roomId = RoomAt(8, 2)?.Id ?? throw new Exception("Reverse-order room fixture failed.");
        SetTool("escalator-up"); await PointerClick(8, 2);
        if (RoomAt(8, 2)?.Id != roomId || Session.Transport.Stairs.Count(connection => connection.X == 8) != 3)
            throw new Exception("Transport after room construction replaced the room or rejected a shared landing.");
        SetTool("escalator-down"); FramePlacement(10, 0); await PointerClick(10, 0);
        if (!Session.Transport.Stairs.Any(connection => connection.X == 10 && connection.Direction == -1))
            throw new Exception("Downward complete escalator placement failed.");
        await CaptureManagementView("placement-escalators");
        SetTool("stair"); await PointerMove(8, 1); var before = Session.Serialize();
        if (PreviewAt(8, 1).Success) throw new Exception("Incompatible connection overlap was accepted.");
        await CaptureManagementView("placement-rejected"); await PointerClick(8, 1);
        if (before != Session.Serialize()) throw new Exception("Rejected overlap changed authoritative state.");
        FramePlacement(20, 3); await PointerClick(20, 3);
        if (before != Session.Serialize()) throw new Exception("Missing upper landing generated a hidden floor or partial stair.");

        // The exact same pointer-to-grid path is exercised after camera and text layout changes.
        Canvas.ChangeZoom(.75f); Canvas.Pan(new Vector2(41, -27)); ApplyInterfaceTextSize(18);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        SetTool("stair"); FramePlacement(24, 0); await PointerClick(24, 0);
        if (!Session.Transport.Stairs.Any(connection => connection.X == 24 && connection.LowerFloor == 0))
            throw new Exception("Camera/text scaling changed committed placement coordinates.");
        ApplyInterfaceTextSize(15); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        SetTool("elevator"); FramePlacement(14, 1);
        var bankCount = Session.Transport.Banks.Count; var cash = World.CashMinor; var entries = World.Ledger.Count;
        await PointerMove(14, 0); await PointerButton(14, 0, true); await PointerMove(17, 2);
        before = Session.Serialize(); await CaptureManagementView("placement-elevator-preview");
        if (before != Session.Serialize() || !Canvas.HasTransportDraft) throw new Exception("Elevator preview modified authoritative state.");
        await PointerButton(17, 2, false);
        var upward = Session.Transport.Banks.SingleOrDefault(bank => bank.Definition.X == 14)?.Definition;
        if (upward == null || upward.MinFloor != 0 || upward.MaxFloor != 2 || !upward.Stops.SequenceEqual(new[] { 0, 1, 2 })
            || Session.Transport.Banks.Count != bankCount + 1 || cash - World.CashMinor != _rules.ElevatorCostMinor || World.Ledger.Count != entries + 1)
            throw new Exception("Upward drag failed its fixed horizontal anchor or single installation transaction.");
        SetTool("elevator-express"); FramePlacement(20, 2); await PointerDrag(20, 3, 23, 1);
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
        _transportPanel.OpenFor(Session, 1); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await PointerClick(17, 2);
        if (before != Session.Serialize() || Canvas.HasTransportDraft) throw new Exception("A modal panel leaked a construction gesture.");
        _transportPanel.VerifyCompactCarControl(1); _transportPanel.Hide();
        var columns = Session.Transport.Cars.Where(car => car.BankId == 1).Select(car => car.X).Distinct().ToArray();
        if (columns.Length != 1) throw new Exception("Adding a car widened the installation.");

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

        Must(World.BuildFloor(4)); Must(World.BuildFloor(-1)); Must(Session.SetOpen(occupiedOffice, false));
        for (var second = 0; second < 600 && !Session.Transport.Cars.Any(car => car.BankId == 1 && car.State == CarState.Traveling && car.PassengerCount > 0); second++) Session.Step();
        if (!Session.Transport.Cars.Any(car => car.BankId == 1 && car.State == CarState.Traveling && car.PassengerCount > 0))
            throw new Exception("Live extension fixture has no moving occupied car.");
        var cars = JsonSerializer.Serialize(Session.Transport.Cars); var journeys = JsonSerializer.Serialize(Session.Transport.Journeys);
        var oldStops = Session.Transport.Banks.Single(bank => bank.Definition.Id == 1).Definition.Stops.ToArray();
        cash = World.CashMinor; Refresh(); SetTool("extend-elevator"); FramePlacement(27, 3);
        await PointerMove(27, 3); await PointerButton(27, 3, true); await PointerMove(29, 4);
        before = Session.Serialize(); await CaptureManagementView("placement-extension-preview");
        if (before != Session.Serialize()) throw new Exception("Extension preview changed passengers or money.");
        await PointerButton(29, 4, false);
        var extended = Session.Transport.Banks.Single(bank => bank.Definition.Id == 1).Definition;
        if (extended.MaxFloor != 4 || !extended.Stops.SequenceEqual(oldStops) || extended.Landings?.Contains(4) != true
            || cars != JsonSerializer.Serialize(Session.Transport.Cars) || journeys != JsonSerializer.Serialize(Session.Transport.Journeys)
            || cash - World.CashMinor != World.FloorCostMinor)
            throw new Exception("Live extension reset its identity, cars, passengers, stops, or charged more than its added geometry.");
        FramePlacement(27, 0); await PointerDrag(27, 0, 25, -1);
        if (Session.Transport.Banks.Single(bank => bank.Definition.Id == 1).Definition.MinFloor != -1
            || cars != JsonSerializer.Serialize(Session.Transport.Cars)) throw new Exception("Basement extension changed live cars.");
        before = Session.Serialize(); FramePlacement(27, 3); await PointerDrag(27, 4, 27, 2);
        if (before != Session.Serialize()) throw new Exception("Unsafe shortening changed an occupied installation.");
        SetTool("remove-transport"); await PointerClick(27, 3);
        if (before != Session.Serialize()) throw new Exception("Occupied elevator removal lost authoritative passengers.");
        SetTool("inspect-transport"); await PointerClick(27, 2); await CaptureManagementView("placement-extension-built");
        var resumed = GameSession.Deserialize(Catalog, _rules, _locations, before);
        Session.Advance(400); resumed.Advance(400);
        if (Session.Serialize() != resumed.Serialize()) throw new Exception("Saved layout/active extension did not resume exactly.");

        Must(World.BuildFloor(5)); Must(World.BuildFloor(6)); SetTool("elevator-service"); FramePlacement(22, 5);
        await PointerMove(22, 5); await PointerButton(22, 5, true); await PointerMove(22, 6);
        var draft = Canvas.TransportDraftAt(22, 6);
        if (!PreviewTransportDraft(draft).Success || !TransportPlacementWarning(draft).StartsWith("Access warning:"))
            throw new Exception("Structurally valid isolated construction was rejected or lost its access warning.");
        before = Session.Serialize(); await CaptureManagementView("placement-disconnected");
        if (before != Session.Serialize()) throw new Exception("Access warning mutated the tower.");
        await PointerButton(22, 6, false);
        if (!Session.Transport.Banks.Any(bank => bank.Definition.X == 22 && bank.Definition.MinFloor == 5 && bank.Definition.MaxFloor == 6))
            throw new Exception("Disconnected but supported installation could not be constructed.");
        GD.Print("TRANSPORT_PLACEMENT_FULL_PASS: stacked complete units, both room orders, overlap/support rejection, pan/zoom/text scaling, upward/downward anchored drags, cancellation/UI isolation, compact car control, moving-rider two-ended extension, safe edit rejection, saved continuation and disconnected access warning.");
    }

    private async Task VerifyConfiguredPlacement()
    {
        // Deliberate test value, not an assertion about reference-game units.
        var content = JsonSerializer.SerializeToNode(_rules, SimulationRules.JsonOptions)!;
        content["transport"]!["placement"]![0]!["horizontalClearanceBays"] = 1;
        var custom = SimulationRules.Load(content.ToJsonString(), Catalog);
        Session = new GameSession(Catalog, custom, _locations); ResetSessionView(); _runner.SetSpeed(0);
        if (!World.BuildFloor(1).Success || !Session.Transport.InstallBank(new(1, 8, 0, 1, [0, 1]), custom.ElevatorCostMinor).Success)
            throw new Exception("Configured-clearance fixture failed.");
        SetTool("stair"); FramePlacement(7, 0); await PointerMove(7, 0);
        var before = Session.Serialize();
        if (PreviewAt(7, 0).Success) throw new Exception("Configured lateral landing clearance was ignored.");
        await CaptureManagementView("placement-clearance"); await PointerClick(7, 0);
        if (before != Session.Serialize()) throw new Exception("Rejected clearance overlap changed the tower.");
        await PointerClick(5, 0);
        if (!Session.Transport.Stairs.Any(connection => connection.X == 5)) throw new Exception("Separated connection still rejected valid landing clearance.");
        var saved = Session.Serialize();
        if (GameSession.Deserialize(Catalog, custom, _locations, saved).Serialize() != saved)
            throw new Exception("Configured placement geometry did not persist through its content fingerprint.");
        var charge = World.ApplyOperatingTransaction(-World.CashMinor, Session.Tick, "TestFixture.Capital", null,
            "Explicit insufficient-funds construction acceptance fixture.");
        if (!charge.Success) throw new Exception(charge.Message);
        Refresh();
        FramePlacement(12, 0); await PointerMove(12, 0); before = Session.Serialize();
        if (PreviewAt(12, 0).Success || !PreviewAt(12, 0).Message.Contains("Insufficient"))
            throw new Exception("Placement preview omitted insufficient funds.");
        await CaptureManagementView("placement-unaffordable"); await PointerClick(12, 0);
        if (before != Session.Serialize()) throw new Exception("Unaffordable placement changed geometry or money.");
    }
}
