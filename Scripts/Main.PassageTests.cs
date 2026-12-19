using Godot;
using VerticalDistrict.Core.Transport;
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

        // Break the only route inside the suite. A single stack should restore both directions.
        ShowBuildCategory("Transport");
        await Layout();
        FramePlacement(stairs, 2);
        await ChooseTransportTool("remove-transport");
        await PointerClick(stairs, 3);
        Check(Session.BlockedOfficeFloor(office.Id) == 4 && !Session.Transport.CanReach(0, left, 4, left),
            "Removing one flight must isolate the floors above");
        await ChooseTransportTool("escalator");
        FramePlacement(escalator, 2);
        for (int level = 0; level < top; level++)
        {
            Check(Canvas.UsesLobbyEscalator(escalator, level, 3) == (level == 0),
                $"Front-facing escalator outside the street lobby on {level}");
            Check(PreviewAt(escalator, level).Success, $"Escalator preview on {level}");
            await PointerClick(escalator, level);
            Check(ConnectionAt(escalator, level) is { Direction: 1 } unit && unit.LowerFloor == level,
                $"Missing escalator from {level}");
        }
        Check(Session.Transport.CanReach(0, left, top, left) && Session.Transport.CanReach(top, left, 0, left)
            && Session.IsAccessible(office.Id), "Paired escalator routing");

        await ChooseTransportTool("elevator");
        FramePlacement(lift, 2);
        var cash = World.CashMinor;
        await PointerDrag(lift, 0, lift, top);
        Check(World.CashMinor == cash - _rules.ElevatorCostMinor && Session.IsAccessible(office.Id),
            "Installing the lift should preserve access");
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
        await PointerClick(stairs + 2, 3);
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
        const int local = 10, flights = 18, paired = 25;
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
            int end = level == 1 ? 34 : 30;
            Build(Session.BuildFloorSpan(level, left, end));
            Build(Session.Transport.BuildStair(level - 1, flights, _rules.StairCostMinor));
            int x = left;
            foreach (string id in rows[level - 1])
            {
                Build(Session.BuildRoom(id, x, level));
                x += Catalog.Get(id).Width;
            }
            Check(x == end, $"Mixed floor {level} has an unexpected width");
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
        FramePlacement(paired, 2);
        await ChooseTransportTool("escalator");
        for (int level = 0; level < rows.Length; level++)
        {
            Check(PreviewAt(paired, level).Success, $"Escalator preview on {level}");
            await PointerClick(paired, level);
            Check(ConnectionAt(paired, level) is { Direction: 1 } lane && lane.LowerFloor == level,
                $"Missing paired escalator from {level + 1}");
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
        await VerifyLobbyStairs();
        await VerifyLobbyEscalators();
        GD.Print("PASSAGE_SMOKE_PASS: five office levels, stacked stairs and escalators, two-way routes, local stops, single-floor venues, offices and services, separate room inspection.");
    }

    private async Task VerifyLobbyEscalators()
    {
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("Lobby escalators · " + detail);
        }
        static void Build(CommandResult result) => Check(result.Success, result.Message);
        bool capture = OS.GetCmdlineUserArgs().Contains("--escalator-capture") && DisplayServer.GetName() != "headless";
        async Task Photo(string name)
        {
            if (!capture) return;
            _statusPanel.Hide();
            for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            Check(image.SavePng($"res://artifacts/escalator-{name}.png") == Error.Ok, "Cannot save capture");
        }
        const int x = 14;
        foreach (int height in new[] { 1, 2, 3 })
        {
            Session = new GameSession(Catalog, _rules, _locations, sandbox: true);
            Build(Session.BuildLobby(0, 8, 24, height));
            Build(Session.BuildFloorSpan(height, 8, 24));
            foreach (int bay in new[] { 8, 13, 18 }) Build(Session.BuildRoom("office", bay, height));
            Build(Session.BuildRoom("cafe", 4, 0));
            Build(Session.BuildRoom("shop", 24, 0));
            ResetSessionView();
            _runner.SetSpeed(0);
            Canvas.ChangeZoom(1.8f / Canvas.Zoom);
            FramePlacement(16, 1);
            await ChooseTransportTool("escalator");
            long before = World.CashMinor;
            int entries = World.Ledger.Count;
            await PointerMove(x, 0);
            var draft = Canvas.TransportDraftAt(x, 0);
            var quote = PreviewAt(x, 0);
            Check(!Canvas.UsesLobbyEscalator(x, -1, 3) && !Canvas.UsesLobbyEscalator(x, height, 3)
                && !Canvas.UsesLobbyEscalator(22, 0, 3) && !Canvas.UsesLobbyEscalator(24, 0, 3)
                && Canvas.UsesLobbyEscalator(23, 0, 1), "Lobby art leaked into another room, floor or basement");
            Check(draft.MaxFloor == height && quote.Success && quote.CostMinor == height * _rules.EscalatorCostMinor &&
                TransportDraftFootprints(draft).Any(p => p.Channel == PlacementChannel.TransportInstallation &&
                    p.Height == height && p.Width == 3 && p.ClearanceHeight == height + 1), "Incorrect preview. " + quote.Message);
            if (height == 3) await Photo("preview");
            await PointerClick(x, 0);
            Check(World.Ledger.Count == entries + 1 && before - World.CashMinor == quote.CostMinor &&
                Session.Transport.Stairs.Count == height, "Expected one purchase for both lanes");
            for (int floor = 0; floor < height; floor++)
            {
                Check(Canvas.UsesLobbyEscalator(x, floor, 3), "Expected front-facing belts inside lobby");
                var link = ConnectionAt(x + 2, floor);
                Check(link?.X == x && link.LowerFloor == floor && link.Direction != 0 &&
                    ConnectionAt(x + 3, floor) == null, "Incorrect direction, width or height");
                if (floor > 0) Check(!World.HasFloor(floor, x) && !Session.Transport.CanReach(0, 8, floor, x - 1),
                    "Escalator created a false lobby floor");
            }
            Check(Session.Transport.CanReach(0, 8, height, 13) &&
                Session.Transport.CanReach(height, 13, 0, 8), "Both lanes must operate from a single click");
            await ChooseTransportTool("inspect-transport");
            await PointerClick(x + 2, height - 1);
            Check(SelectedConnection == (height - 1, x), "Could not select the far bay");
            await ChooseTransportTool("inspect-room");
            await PointerClick(x + 1, 0);
            Check(SelectedId == RoomAt(x, 0)?.Id, "Lobby hidden by escalator");
            SetTool("select");
            if (capture)
            {
                Canvas.ChangeZoom(2.2f / Canvas.Zoom);
                Canvas.Pan(new Vector2(Canvas.Size.X * .47f, Canvas.Size.Y * .49f) - Canvas.CellCenter(16, 1)
                    + new Vector2(0, (height - 2) * 32 * Canvas.Zoom));
                if (height == 3)
                {
                    for (int tick = 0; tick < 600; tick++)
                    {
                        Session.Step();
                        if (!Session.Transport.Journeys.Any(j => j.DrawFloor is > 1.35 and < 1.65)) continue;
                        Refresh();
                        await Photo("ride");
                        break;
                    }
                }
                Session.Advance(600 - (int)Session.Tick);
                Refresh();
                await Photo($"lobby-{height}");
            }
            await ChooseTransportTool("remove-transport");
            FramePlacement(x, height - 1);
            await PointerClick(x + 1, height - 1);
            Check(!Session.Transport.CanReach(height, 13, 0, 8) && !Session.Transport.CanReach(0, 8, height, 13),
                "Removing a flight should disconnect both directions");
            await ChooseTransportTool("escalator");
            Check(PreviewAt(x, height - 1).CostMinor == _rules.EscalatorCostMinor, "Repair quoted multiple floors");
            await PointerClick(x, height - 1);
            Check(Session.Transport.CanReach(height, 13, 0, 8) && Session.Transport.CanReach(0, 8, height, 13),
                "Repair must restore both directions");
        }
        if (capture)
        {
            // Show the transition from a lobby to a pair of opposing diagonals
            // during the morning commute. There is no alternative route here.
            Session = new GameSession(Catalog, _rules, _locations, sandbox: true);
            Build(Session.BuildLobby(0, 8, 24, 1));
            for (int level = 1; level <= 3; level++)
            {
                Build(Session.BuildFloorSpan(level, 8, 24));
                foreach (int bay in new[] { 8, 13, 18 }) Build(Session.BuildRoom("office", bay, level));
                Build(Session.Transport.BuildEscalator(level - 1, x, 1, _rules.EscalatorCostMinor));
            }
            ResetSessionView();
            _runner.SetSpeed(0);
            SetTool("select");
            Canvas.ChangeZoom(2.4f / Canvas.Zoom);
            Canvas.Pan(new Vector2(Canvas.Size.X * .52f, Canvas.Size.Y * .49f + 32 * Canvas.Zoom) - Canvas.CellCenter(15, 1));
            for (int tick = 0; tick < 3600; tick++)
            {
                Session.Step();
                if (!Session.Transport.Journeys.Any(j => j.DrawFloor is > 1.35 and < 1.65 or > 2.35 and < 2.65)) continue;
                Refresh();
                await Photo("side");
                break;
            }
        }
        GD.Print("ESCALATORS_SMOKE_PASS: paired lanes, three-bay landings, 1/2/3 storeys, total prices, room selection and repairs.");
    }

    private async Task VerifyLobbyStairs()
    {
        static void Build(CommandResult result)
        {
            if (!result.Success) throw new InvalidOperationException("Lobby stairs · " + result.Message);
        }
        bool capture = OS.GetCmdlineUserArgs().Contains("--stair-capture") && DisplayServer.GetName() != "headless";
        async Task Photo(string name)
        {
            if (!capture) return;
            _statusPanel.Hide();
            for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            if (image.SavePng($"res://artifacts/stairs-{name}.png") != Error.Ok)
                throw new InvalidOperationException("Cannot save stair capture");
        }
        const int x = 16;
        foreach (int height in new[] { 2, 3 })
        {
            Session = new GameSession(Catalog, _rules, _locations, sandbox: true);
            Build(Session.BuildLobby(0, 8, 24, height));
            Build(Session.BuildFloorSpan(height, 8, 24));
            Build(Session.BuildFloorSpan(height + 1, 8, 24));
            foreach (int floor in new[] { height, height + 1 })
                foreach (int bay in new[] { 8, 13, 18 }) Build(Session.BuildRoom("office", bay, floor));
            Build(Session.BuildRoom("cafe", 4, 0));
            Build(Session.BuildRoom("shop", 24, 0));
            ResetSessionView();
            _runner.SetSpeed(0);
            await ChooseTransportTool("stair");
            Canvas.ChangeZoom(1.75f / Canvas.Zoom);
            FramePlacement(16, 1);
            long before = World.CashMinor;
            int entries = World.Ledger.Count;
            await PointerMove(x, 0);
            var draft = Canvas.TransportDraftAt(x, 0);
            var quote = PreviewAt(x, 0);
            if (draft.MaxFloor != height || !quote.Success || quote.CostMinor != height * _rules.StairCostMinor ||
                !TransportDraftFootprints(draft).Any(p => p.Channel == PlacementChannel.TransportInstallation &&
                    p.Height == height && p.Width == 3 && p.ClearanceHeight == height + 1))
                throw new Exception($"Incorrect {height}-floor lobby stair preview. " + quote.Message);
            await Photo($"preview-{height}");
            await PointerClick(x, 0);
            if (Session.Transport.Stairs.Count != height || World.Ledger.Count != entries + 1 ||
                before - World.CashMinor != quote.CostMinor)
                throw new Exception("A full staircase should take one click and one payment.");
            await PointerClick(x, height);
            for (int floor = 0; floor <= height; floor++)
            {
                if (ConnectionAt(x + 2, floor) is not { X: x, Direction: 0 } link || link.LowerFloor != floor ||
                    ConnectionAt(x + 3, floor) != null)
                    throw new Exception("Stair click did not build the three-bay flight.");
            }
            if (before - World.CashMinor != (height + 1) * _rules.StairCostMinor ||
                !Session.Transport.CanReach(0, 8, height + 1, 13) || !Session.Transport.CanReach(height + 1, 13, 0, 8)
                || Session.Transport.CanReach(0, 8, 1, x - 1) || World.HasFloor(1, x))
                throw new Exception("Unexpected lobby route, price or supported area.");
            await ChooseTransportTool("inspect-transport");
            await PointerClick(x + 2, 1);
            if (SelectedConnection != (1, x)) throw new Exception("Far edge of stacked flight missed inspection.");
            await ChooseTransportTool("inspect-room");
            await PointerClick(x + 1, height);
            if (SelectedId != RoomAt(x + 1, height)?.Id) throw new Exception("Stair hid office selection.");
            SetTool("select");
            if (capture)
            {
                Canvas.ChangeZoom(2.15f / Canvas.Zoom);
                Canvas.Pan(new Vector2(Canvas.Size.X * .47f, Canvas.Size.Y * .52f) - Canvas.CellCenter(16, 2));
                if (height == 3)
                {
                    for (int tick = 0; tick < 600; tick++)
                    {
                        Session.Step();
                        if (!Session.Transport.Journeys.Any(j => j.DrawFloor is > 1.15 and < 1.45)) continue;
                        Refresh();
                        await Photo("commute");
                        break;
                    }
                }
                Session.Advance(600 - (int)Session.Tick);
                // Show the exact lobby height without the extra flight between offices.
                Build(Session.Transport.RemoveStair(height, x));
                SelectedId = RoomAt(x, 0)?.Id;
                Canvas.Pan(new Vector2(Canvas.Size.X * .47f, Canvas.Size.Y * .49f) - Canvas.CellCenter(16, 1)
                    + new Vector2(0, (height - 2) * 32 * Canvas.Zoom));
                Refresh();
                await Photo($"lobby-{height}");
            }
            await ChooseTransportTool("remove-transport");
            FramePlacement(x, 1);
            await PointerClick(x + 1, 1);
            if (Session.Transport.Stairs.Any(s => s.LowerFloor == 1) ||
                Session.Transport.CanReach(0, 8, height, 13) || RoomAt(x, 0)?.DefinitionId != "lobby")
                throw new Exception("Removing a middle flight damaged the lobby or left a phantom route.");
            await ChooseTransportTool("stair");
            if (Canvas.TransportDraftAt(x, 1).MaxFloor != 2 || PreviewAt(x, 1).CostMinor != _rules.StairCostMinor)
                throw new Exception("Stair repair should quote just the missing flight.");
            await PointerClick(x, 1);
            if (!Session.Transport.CanReach(0, 8, height, 13))
                throw new Exception("Filling the gap did not reconnect the lobby stairs.");
        }
        GD.Print("STAIRS_SMOKE_PASS: 3 × 1, 3 × 2 and 3 × 3 stairs, one-click pricing, lobby access, room selection and single-flight repair.");
    }
}
