using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    // F6 on Scenes/Demolition.tscn. All tenants, reservations and maintenance jobs arise
    // through ordinary commands and the game clock. No injected people or ledger entries.
    private GameSession DemolitionSite()
    {
        static long Build(CommandResult result)
        {
            if (!result.Success) throw new InvalidOperationException("Demolition fixture: " + result.Message);
            return result.EntityId ?? 0;
        }
        var game = new GameSession(Catalog, _rules, _locations, sandbox: true);
        Build(game.BuildLobby(0, 0, 6, 1));
        for (var level = 1; level <= 3; level++) Build(game.World.BuildFloorSpan(level, 0, ConstructionWorld.LegacyWidth));
        var target = Build(game.BuildRoom("office", 21, 1));
        Build(game.SetOpen(target, false));
        // Let wear accumulate before hiring the first maintenance worker.
        game.Advance(23 * 3600);
        Build(game.Transport.InstallBank(new BankDefinition(1, 13, 0, 3, [0, 1, 2, 3], 8), _rules.ElevatorCostMinor));
        Build(game.Transport.InstallBank(new BankDefinition(2, 27, 0, 3, [0, 1, 2, 3], ServiceOnly: true), _rules.ElevatorCostMinor));
        var office = Build(game.BuildRoom("office", 5, 1));
        var hotel = Build(game.BuildRoom("hotel-room", 17, 1));
        for (var i = 0; i < 16 * 3600 && game.HotelBookingFor(hotel)?.Status != HotelBookingStatus.Reserved; i++) game.Step();
        var depot = Build(game.BuildRoom("service-room", 8, 0));
        Build(game.SetStaff(depot, 1));
        Build(game.RepairRoom(target));
        Build(game.BuildRoom("atrium", 11, 1));
        Build(game.BuildRoom("shop", 14, 0));
        Build(game.BuildRoom("cafe", 22, 0));
        Build(game.BuildRoom("studio", 5, 2));
        if (game.Occupancy(office) == 0 || game.HotelBookingFor(hotel)?.Status != HotelBookingStatus.Reserved ||
            !game.People.Any(p => p.RoomId == depot && p.ServiceTargetId == target))
            throw new InvalidOperationException($"Incomplete demolition fixture at {game.Hour}: office {game.Occupancy(office)}, hotel {game.HotelBookingFor(hotel)?.Status}.");
        return game;
    }

    private async Task VerifyDemolition()
    {
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("Demolition: " + detail);
        }
        async Task Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Click(Control target)
        {
            await Frames();
            var point = target.GetGlobalTransformWithCanvas() * (target.Size / 2);
            if (target.GetViewport() is Window popup && popup != GetWindow()) point += popup.Position;
            Check(GetViewportRect().HasPoint(point), "Off-screen button " + target.Name + " at " + point);
            GetViewport().PushInput(new InputEventMouseMotion { Position = point }, true);
            foreach (var down in new[] { true, false })
                GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = point }, true);
            await Frames();
        }
        async Task Capture(string name)
        {
            if (!OS.GetCmdlineUserArgs().Contains("--management-captures")) return;
            await Frames();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            Check(image.SavePng($"res://artifacts/demolition-{name}.png") == Error.Ok, "Capture failed " + name);
        }
        async Task Aim(int x, int floor, long? id)
        {
            await PointerMove(x, floor);
            Check(Canvas.DemolitionHoverId == id, $"Expected #{id} at {x},{floor}, highlighted #{Canvas.DemolitionHoverId}.");
        }
        GameSession Reload()
        {
            var path = System.IO.Path.Combine(_saveDirectory, "demolition.json");
            Check(SaveTo(path), "Cannot save.");
            var restored = GameSession.Deserialize(Catalog, _rules, _locations, SaveFileStore.Load(path));
            Check(restored.Serialize() == Session.Serialize(), "Reload changed tower or journeys.");
            return restored;
        }

        Session = DemolitionSite();
        ResetSessionView();
        _runner.SetSpeed(0);
        FramePlacement(13, 1);
        await Frames();
        var originalSize = _interfaceTextSize;
        var startTick = Session.Tick;
        var atrium = RoomAt(11, 1)!;
        var hotel = RoomAt(17, 1)!;
        var depot = RoomAt(8, 0)!;
        var office = RoomAt(5, 1)!;
        var jobTarget = RoomAt(21, 1)!;
        var baseline = Session.Serialize();
        await PointerClick(11, 1);
        Check(SelectedId == atrium.Id, "Initial room inspection.");
        await Click(_toolButtons["demolish"]);
        Check(ActiveTool == "demolish" && _toolButtons["demolish"].ButtonPressed, "Toolbar did not latch.");
        // Put a real room underneath a live inspector tab. Pressing the tab must
        // change only the inspector, even if a world hit would otherwise succeed.
        var tabCenter = Canvas.GetGlobalTransformWithCanvas().AffineInverse() * _propertyTabs[1].GetGlobalRect().GetCenter();
        // The tall headless viewport needs more zoom to put this floor under the tab
        // without clamping to the lowest allowed camera position.
        Canvas.ChangeZoom(1.35f);
        Canvas.Pan(tabCenter - Canvas.CellCenter(13, 1));
        await Click(_propertyTabs[1]);
        var below = Canvas.Cell(tabCenter);
        Check(RoomAt(below.X, below.Floor)?.Id == atrium.Id && _propertyTab == 1 && Canvas.DemolitionHoverId == null &&
            Session.Serialize() == baseline, $"Inspector overlap check failed at {tabCenter} cell {below}, tab {_propertyTab}, hover {Canvas.DemolitionHoverId}, unchanged {Session.Serialize() == baseline}, zoom {Canvas.Zoom}.");
        await Click(_propertyTabs[0]);
        Canvas.ResetView();
        FramePlacement(13, 1);
        await Aim(11, 1, atrium.Id);
        await Aim(16, 2, atrium.Id);
        await Aim(13, 2, null); // The elevator takes priority here.
        await Aim(12, 2, atrium.Id);
        await Capture("target");
        var quote = Session.QuoteDemolition(atrium.Id);
        Check(quote.Check.Success && !quote.NeedsConfirmation && Session.Serialize() == baseline, "Hover or UI mutated the world.");
        var cash = World.CashMinor;
        var ledger = World.Ledger.Count;
        var zoom = Canvas.Zoom;
        Canvas.ChangeZoom(.75f);
        Canvas.Pan(new Vector2(38, -20));
        Check(zoom != Canvas.Zoom, "Zoom never changed.");
        await Aim(13, 1, null);
        // Shift-click explicitly removes the room behind a shaft.
        GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true,
            ShiftPressed = true, Position = Canvas.GetGlobalTransformWithCanvas() * Canvas.CellCenter(13, 1) }, true);
        await Frames();
        await PointerMove(17, 1);
        await PointerButton(17, 1, false);
        Check(!_demolitionConfirm.Visible && ActiveTool == "demolish" && SelectedId == null &&
            World.Rooms.All(r => r.Id != atrium.Id) && RoomAt(17, 1) == hotel && RoomAt(5, 1) == office &&
            Session.Transport.Occupies(13, 1) && Session.Transport.Occupies(13, 2) &&
            World.Covers(1, 0, ConstructionWorld.LegacyWidth) && World.Covers(2, 0, ConstructionWorld.LegacyWidth) && World.CashMinor == cash + quote.NetMinor &&
            World.Ledger.Count == ledger + 1 && World.Ledger.Last().Category == "Demolition.Room",
            "A held press removed the wrong room, geometry, transport, neighbor or cash.");
        var cleared = Session.Serialize();
        await Aim(16, 2, null);
        await PointerClick(12, 2);
        await PointerClick(15, 3);
        Check(Session.Serialize() == cleared, "Empty click changed the tower.");
        await Capture("cleared");
        SetTool("room", "atrium");
        await PointerClick(11, 1);
        var second = RoomAt(11, 1)!;
        SetTool("demolish");
        await Aim(16, 2, second.Id);
        await PointerClick(16, 2);
        Check(RoomAt(11, 1) == null && RoomAt(16, 2) == null && Session.Transport.Occupies(13, 1),
            "Upper corner did not remove the whole atrium.");
        SetTool("room", "office");
        await PointerClick(11, 1);
        var replacement = RoomAt(11, 1);
        Check(replacement?.DefinitionId == "office" && replacement.Id != atrium.Id, "Could not rebuild in cleared footprint.");
        var rebuilt = Session.Serialize();
        Check(!Session.DemolishRoom(atrium.Id, quote).Success && rebuilt == Session.Serialize(), "Stale ID targeted replacement.");
        SetTool("demolish");
        await Aim(15, 1, replacement!.Id);
        await PointerClick(15, 1);
        Check(RoomAt(11, 1) == null && World.Covers(1, 11, 16), "Fresh empty office was not removed.");
        GD.Print("DEMOLITION_INPUT_PASS A-E,L,M,N: full target, holding, overlap, rebuild, stale ID, paused UI and camera.");

        FramePlacement(9, 1);
        var before = Session.Serialize();
        await Aim(3, 0, RoomAt(3, 0)!.Id);
        await Capture("blocked");
        await PointerClick(3, 0);
        Check(before == Session.Serialize() && !_demolitionConfirm.Visible && !Session.QuoteDemolition(RoomAt(3, 0)!.Id).Check.Success,
            "Blocked lobby action changed the world.");
        ApplyInterfaceTextSize(20);
        await Frames();
        await PointerClick(18, 1);
        Check(_demolitionConfirm.Visible && _pendingDemolition?.Offer.RoomId == hotel.Id, "Missing hotel consent.");
        _runner.SetSpeed(4);
        await Frames(5);
        _runner.SetSpeed(0);
        await Capture("booking");
        await Click(_demolitionConfirm.GetCancelButton());
        Check(!_demolitionConfirm.Visible && _pendingDemolition == null && Session.Serialize() == before, "Cancel or dialog click mutated the tower.");
        ApplyInterfaceTextSize(originalSize);
        await Frames();
        await PointerClick(19, 1);
        await Click(_demolitionConfirm.GetOkButton());
        Check(RoomAt(17, 1) == null && Session.HotelBookingFor(hotel.Id) == null && Session.ReservedCapacity(hotel.Id) == 0,
            "Booked hotel references survived.");
        await PointerClick(9, 0);
        Check(_demolitionConfirm.Visible && _pendingDemolition?.Offer.RoomId == depot.Id, "Missing depot consent.");
        await Click(_demolitionConfirm.GetOkButton());
        Check(RoomAt(9, 0) == null && Session.People.All(p => p.RoomId != depot.Id && p.ServiceTargetId != jobTarget.Id) &&
            RoomAt(21, 1) == jobTarget && Session.Tick == startTick, "Service claim, adjacent room or clock changed incorrectly.");
        Reload();
        GetViewport().PushInput(new InputEventKey { Keycode = Key.Escape, Pressed = true }, true);
        GetViewport().PushInput(new InputEventKey { Keycode = Key.Escape, Pressed = false }, true);
        await Frames();
        Check(ActiveTool == "select" && Canvas.DemolitionHoverId == null, "Escape did not leave the tool.");
        GD.Print("DEMOLITION_OBLIGATIONS_PASS H-K,M,N: blocked lobby, cancel, hotel, depot, modal pause and disk reload.");

        Session = OfficeCommuteScenario.Create(Catalog, _rules, _locations, officeCount: 1, elevatorCapacity: 2);
        var destination = World.Rooms.Single(r => r.DefinitionId == "office");
        bool Ready() => Session.Occupancy(destination.Id) > 0 &&
            Session.Transport.Journeys.Any(j => j.State == JourneyState.Riding && j.DrawFloor % 1 != 0);
        for (int tick = 0; tick < 2400 && !Ready(); tick++) Session.Step();
        Check(Ready(), "No simultaneous inside and in-car commuters.");
        ResetSessionView();
        _runner.SetSpeed(0);
        FramePlacement(3, 3);
        SetTool("demolish");
        var ride = Session.Transport.Journeys.First(j => j.State == JourneyState.Riding && j.DrawFloor % 1 != 0);
        var workers = Session.People.Select(p => p.Id).ToArray();
        await Frames();
        await PointerClick(4, 3);
        Check(_demolitionConfirm.Visible, "Lease removal was not confirmed.");
        await Capture("confirm");
        await Click(_demolitionConfirm.GetOkButton());
        var next = Session.Transport.JourneyFor(ride.PersonId)!;
        Check(ActiveTool == "demolish" && workers.SequenceEqual(Session.People.Select(p => p.Id)) &&
            Session.People.All(p => p.DisplacedFromRoomId == destination.Id) && Session.TenantFor(destination.Id) == null &&
            next.State == JourneyState.Riding && next.DrawFloor == ride.DrawFloor && next.BankId == ride.BankId &&
            next.CarId == ride.CarId && next.NextStopFloor == ride.NextStopFloor && next.DestinationFloor == 0,
            "Lost employee, surviving lease, teleport or changed car.");
        var loaded = Reload();
        Session.Advance(1800);
        loaded.Advance(1800);
        Check(loaded.Serialize() == Session.Serialize() && loaded.People.Count == 0 &&
            loaded.World.Rooms.All(r => r.Id != destination.Id), "Reloaded employees failed to leave deterministically.");
        GD.Print("DEMOLITION_SMOKE_PASS F,G,K: in-room and approaching employees, physical ride, exit and deterministic reload.");
    }
}
