using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task PassageSmoke()
    {
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("Room transport: " + detail);
        }
        static void Build(CommandResult result) => Check(result.Success, result.Message);
        async Task Layout()
        {
            for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        const int left = 6, lift = 11, stairs = 17, escalator = 23, top = 5;
        if (DisplayServer.GetName() == "headless") GetWindow().Size = new(1672, 940);
        Session = new GameSession(Catalog, _rules, _locations, sandbox: true);
        Build(Session.BuildLobby(0, left, 30, 1));
        for (int level = 1; level <= top; level++)
        {
            Build(Session.BuildFloorSpan(level, left, 30));
            Build(Session.Transport.BuildStair(level - 1, stairs, _rules.StairCostMinor));
        }
        ResetSessionView();
        SetTool("room", "office-global-hq");
        FramePlacement(12, 2);
        await Layout();
        Check(PreviewAt(left, 1).Success, "Office preview over stairs");
        await PointerClick(left, 1);
        var office = RoomAt(left, 1) ?? throw new InvalidOperationException("Missing headquarters");
        Check(office.DefinitionId == "office-global-hq" && Session.IsAccessible(office.Id), "Stairs to all levels");

        // Break the only route inside the suite. An up escalator can restore
        // arrivals but cannot carry anyone from the two upper floors back to G.
        ShowBuildCategory("Transport");
        await Layout();
        FramePlacement(stairs, 2);
        await ChooseTransportTool("remove-transport");
        await PointerClick(stairs, 3);
        Check(Session.BlockedOfficeFloor(office.Id) == 4 && !Session.Transport.CanReach(0, left, 4, left),
            "Removing one flight must isolate the floors above");
        await ChooseTransportTool("escalator-up");
        FramePlacement(escalator, 2);
        for (int level = 0; level < top; level++)
        {
            Check(PreviewAt(escalator, level).Success, $"Escalator preview on {level}");
            await PointerClick(escalator, level);
            Check(ConnectionAt(escalator, level) is { Direction: 1 } unit && unit.LowerFloor == level,
                $"Missing escalator from {level}");
        }
        Check(Session.Transport.CanReach(0, left, top, left) && !Session.Transport.CanReach(top, left, 0, left)
            && Session.BlockedOfficeFloor(office.Id) == 4, "One-way escalator routing");

        await ChooseTransportTool("elevator");
        FramePlacement(lift, 2);
        var cash = World.CashMinor;
        await PointerDrag(lift, 0, lift, top);
        Check(World.CashMinor == cash - _rules.ElevatorCostMinor && Session.IsAccessible(office.Id),
            "One lift should restore all return routes");
        await ChooseTransportTool("inspect-transport");
        await PointerClick(lift, 3);
        Check(SelectedBankId != null && _landingButtons.Count == top + 1, "Middle-floor lift inspection");
        for (int level = 1; level <= top; level++)
            Check(RoomAt(lift, level) == office && RoomAt(escalator, level) == office && RoomAt(stairs, level) == office
                && _landingButtons[level].ButtonPressed && Session.Transport.CanReach(level, left, 0, left),
                $"Shared room, stop and return route on {level}");
        await ClickPlacementControl(_landingButtons[3]);
        Check(ElevatorAt(lift, 3)!.Definition.Stops.SequenceEqual(new[] { 0, 1, 2, 4, 5 }),
            "Skipping one interior stop changed another floor");
        await ClickPlacementControl(_landingButtons[3]);
        Check(ElevatorAt(lift, 3)!.Definition.Stops.Contains(3), "Could not reopen the middle stop");
        await ChooseTransportTool("inspect-room");
        await PointerClick(lift, 3);
        Check(SelectedId == office.Id, "Room inspection behind the middle stop");
        await ChooseTransportTool("stair");
        FramePlacement(stairs, 2);
        Check(PreviewAt(stairs, 3).Success, "Stair preview between two existing flights");
        await PointerClick(stairs, 3);
        await ChooseTransportTool("inspect-transport");
        await PointerClick(stairs, 3);
        Check(SelectedConnection == (3, stairs) && Session.Transport.Stairs.Count == top * 2,
            "Rebuilt stair flight or selection at a shared landing");

        bool capture = OS.GetCmdlineUserArgs().Contains("--passage-capture") && DisplayServer.GetName() != "headless";
        async Task Capture(string name)
        {
            Canvas.ChangeZoom(1.36f / Canvas.Zoom);
            Canvas.Pan(new Vector2(Canvas.Size.X * .45f, Canvas.Size.Y * .55f) - Canvas.CellCenter(18, 3));
            _statusPanel.Hide();
            await Layout();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            Check(image.SavePng($"res://artifacts/{name}-game.png") == Error.Ok, name + " capture");
        }
        if (capture)
        {
            Build(Session.SetOfficeAsk(office.Id, 80));
            // Catch the first morning commute, with a loaded car passing an interior floor.
            Session.Advance(86400 + 8 * 3600 + 11 * 60 - Session.ClockOriginSeconds);
            for (int tick = 0; tick < 5 * 60; tick++)
            {
                Session.Step();
                if (Session.Transport.Cars.Single() is { PassengerCount: >= 2, DrawFloor: >= 2 and <= 3.5 }) break;
            }
            SelectBank(ElevatorAt(lift, 3)!.Definition.Id);
            await Capture("passage");
        }

        // On floors 2–4 each column passes through one office, one leisure venue
        // and one service. Build those rooms over stairs, then add the other lanes.
        const int local = 10, flights = 18, down = 25;
        string[][] rows = [
            ["cafe", "shop", "board-game-room", "studio", "yoga-studio", "tutoring-room"],
            ["office-open-plan", "rhythm-arcade", "art-school", "daycare"],
            ["post-office", "family-clinic", "office-accounting", "bowling-club"],
            ["service-room", "cycling-studio", "bank-branch", "office-software"],
            ["video-arcade", "office-newsroom", "strength-gym", "language-school"],
            ["office-design", "office-architecture", "public-restroom"]
        ];
        Session = new GameSession(Catalog, _rules, _locations, sandbox: true);
        Build(Session.BuildLobby(0, 11, 26, 1));
        Build(Session.BuildRoom("utility-room", 26, 0));
        Build(Session.BuildRoom("maintenance-shop", left, 0));
        for (int level = 1; level <= rows.Length; level++)
        {
            Build(Session.BuildFloorSpan(level, left, 30));
            Build(Session.Transport.BuildStair(level - 1, flights, _rules.StairCostMinor));
            int x = left;
            foreach (string id in rows[level - 1])
            {
                Build(Session.BuildRoom(id, x, level));
                x += Catalog.Get(id).Width;
            }
            Check(x == 30, $"Mixed floor {level} has an unexpected width");
        }
        var originalRooms = World.Rooms.ToArray();
        ResetSessionView();
        ShowBuildCategory("Transport");
        await Layout();
        FramePlacement(local, 2);
        await ChooseTransportTool("elevator");
        await PointerDrag(local, rows.Length, local, 0);
        Check(ElevatorAt(local, 2)?.Definition.Stops.SequenceEqual(Enumerable.Range(0, rows.Length + 1)) == true,
            "Descending drag through single-floor rooms missed a stop");
        FramePlacement(down, 2);
        await ChooseTransportTool("escalator-down");
        for (int level = 0; level < rows.Length; level++)
        {
            Check(PreviewAt(down, level).Success, $"Down escalator preview on {level}");
            await PointerClick(down, level);
            Check(ConnectionAt(down, level) is { Direction: -1 } lane && lane.LowerFloor == level,
                $"Missing down escalator from {level + 1}");
        }
        FramePlacement(flights, 3);
        await ChooseTransportTool("remove-transport");
        await PointerClick(flights, 2);
        Check(!Session.Transport.Stairs.Any(s => s.X == flights && s.LowerFloor == 2), "Remove stair inside venue");
        await ChooseTransportTool("stair");
        await PointerClick(flights, 2);
        Check(ConnectionAt(flights, 2)?.LowerFloor == 2 && originalRooms.SequenceEqual(World.Rooms)
            && originalRooms.All(room => Session.IsAccessible(room.Id)), "Stair through arcade and office changed rooms or access");
        await ChooseTransportTool("inspect-room");
        await PointerClick(flights, 2);
        Check(SelectedId == RoomAt(flights, 2)?.Id && RoomAt(flights, 2)?.DefinitionId == "rhythm-arcade",
            "Could not inspect the arcade under a stair");
        if (capture)
        {
            Session.Advance(86400 + 10 * 3600 + 51 * 60 - Session.ClockOriginSeconds);
            SetTool("select");
            ClickAt(8, 6);
            await Capture("all-rooms");
        }
        GD.Print("PASSAGE_SMOKE_PASS: five office levels, stacked stairs and escalators, one-way routes, local stops, single-floor venues, offices and services, separate room inspection.");
    }
}
