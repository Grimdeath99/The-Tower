using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task VerifyElevatorCars()
    {
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("Elevator cars · " + detail);
        }
        StartDistrict(new(DistrictScenario.RiverGate));
        _runner.SetSpeed(0);
        for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Check(Session.TowerName == "River Gate" && Session is { Hour: 7, Minute: 55, LocationId: "tokyo" }
            && SelectedBankId == 1 && _shaftCarButtons.Count == 2, "River Gate opening or two-car selection");
        var transport = Session.Transport;
        var bank = transport.Banks.First().Definition;
        Check(bank.X == 16 && bank.Capacity == 24 && transport.Cars.Count(c => c.BankId == bank.Id) == 2
            && transport.Stairs.Any(f => f.Direction != 0 && f.LowerFloor == 0 && f.X < bank.X), "Bay 17 installation");
        Check(transport.CanReach(0, 20, 7, 20, TransportActivity.SecurityDuty)
            && transport.CanReach(0, 20, 7, 20, TransportActivity.StaffCommute), "Freight access");
        Check(TowerCanvas.QueueTint(0) == Colors.White && TowerCanvas.QueueTint(720).IsEqualApprox(new Color("ff9cbd"))
            && TowerCanvas.QueueTint(1800).IsEqualApprox(new Color("ff3838")) &&
            TowerCanvas.QueueTint(3600) == TowerCanvas.QueueTint(1800), "Queue age colors");
        var expected = new[] { ("elevator", 12), ("elevator-deluxe", 16), ("elevator-express", 20),
            ("elevator-service", 10), (HighCapacityLift.LargeId, 24), (HighCapacityLift.ExpressLargeId, 32) };
        foreach (var (tool, seats) in expected)
        {
            var draft = DraftBank(new(tool, 6, 0, 8));
            Check(_toolButtons.ContainsKey(tool) && draft.Capacity == seats && transport.ValidateInstallBank(draft).Success,
                $"Build choice {tool} · {draft.Capacity} seats");
        }
        _transportPanel.OpenFor(Session);
        var newSeats = (Label)_transportPanel.FindChild("NewBankSeats", true, false);
        var freight = (CheckBox)_transportPanel.FindChild("NewBankFreight", true, false);
        Check(newSeats.Text == "12" && newSeats.FocusMode == FocusModeEnum.None, "Fixed new local seats");
        freight.ButtonPressed = true;
        Check(newSeats.Text == "10", "Fixed new freight seats");
        _transportPanel.Hide();
        var before = Session.Serialize();
        var comparison = GameSession.Deserialize(Catalog, _rules, _locations, before);
        Check(comparison.Serialize() == before, "Pre-rush save");
        var stops = Enumerable.Range(0, 9).ToArray();
        Check(comparison.Transport.ConfigureBank(bank with { Stops = stops }).Success &&
            comparison.ConfigureCar(bank.Id, transport.Cars.First().CarId, stops, null,
                new StandbySchedule(0, 1, 7, null)).Success, "Enable G and try a morning standby there");
        int peak = 0, oldest = 0;
        bool split = false, captured = false;
        for (int i = 0; i < 700; i++)
        {
            Session.Step();
            var cars = transport.Cars.Where(c => c.BankId == 1).ToArray();
            var queue = transport.ElevatorQueue().Where(q => q.BankId == 1).ToArray();
            peak = Math.Max(peak, queue.Length);
            if (queue.Length != 0) oldest = Math.Max(oldest, (int)queue.Max(q => q.Seconds));
            split |= cars[0].Floor != cars[1].Floor;
            if (captured || queue.Length < 20 || Math.Abs(cars[0].DrawFloor - cars[1].DrawFloor) < 1.5 ||
                !cars.All(c => c.PassengerCount > 0) || !cars.Any(c => c.State == CarState.Traveling)) continue;
            Canvas.VerifyElevatorQueues();
            var view = Session.InspectShaft(1, cars[0].CarId)!;
            Check(view.HallCalls.Sum(c => c.WaitingCount) == queue.Length &&
                queue.All(q => q.X == RiverGateScenario.LiftX && q.Direction == Math.Sign(transport.JourneyFor(q.PersonId)!.NextStopFloor!.Value - q.Floor)),
                "Directional hall calls disagree with actual journeys");
            string save = Session.Serialize();
            var copy = GameSession.Deserialize(Catalog, _rules, _locations, save);
            Check(copy.Serialize() == save, "Occupied save");
            Refresh();
            Check(_shaftOldest.Text.Contains("Oldest call") && _shaftLoad.Text.Contains("/ 48")
                && _shaftWaiting.Text.EndsWith(queue.Length.ToString()) && _shaftCarButtons.Values.Any(b => b.Text.Contains("Drop-off")),
                "Shaft dashboard totals");
            if (DisplayServer.GetName() != "headless" && OS.GetCmdlineUserArgs().Contains("--elevator-cars-captures"))
            {
                _statusPanel.Hide();
                for (int frame = 0; frame < 5; frame++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                using var image = GetViewport().GetTexture().GetImage();
                DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath("res://artifacts"));
                Check(image.SavePng("res://artifacts/elevator-cars.png") == Error.Ok, "Capture");
            }
            _shaftCarButtons[cars[1].CarId].EmitSignal(BaseButton.SignalName.Pressed);
            Check(LiftManagementOpen && _lmCarId == cars[1].CarId && !_lmConfiguringBank, "Second car settings");
            _lmWindow.Hide();
            Check(Session.Serialize() == save, "Inspection changed a ride");
            captured = true;
        }
        Check(captured && split && oldest > 0 && Session.CompletedTrips > 0,
            $"Rush did not serve a real queue · peak {peak}, oldest {oldest}s, split {split}, trips {Session.CompletedTrips}");
        GD.Print($"ELEVATOR_CARS_PASS: six models, Bay 17, two cars, peak {peak} waiting, oldest {oldest}s, {Session.CompletedTrips} trips, occupied reload.");
    }

    private async Task VerifyHighLifts()
    {
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("High-capacity elevators · " + detail);
        }
        static void Build(CommandResult result) => Check(result.Success, result.Message);
        async Task Layout()
        {
            for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Press(Key key, bool ctrl = false)
        {
            foreach (bool down in new[] { true, false })
                GetViewport().PushInput(new InputEventKey { Pressed = down, Keycode = key, PhysicalKeycode = key, CtrlPressed = ctrl }, true);
            await Layout();
        }
        async Task Click(Button target)
        {
            await Layout();
            var center = target.GetGlobalTransformWithCanvas() * (target.Size * .5f) + _liftPicker.Position;
            Check(target.IsVisibleInTree() && !target.Disabled && GetViewportRect().HasPoint(center), $"Hidden control {target.Name} at {center}");
            GetViewport().PushInput(new InputEventMouseMotion { Position = center }, true);
            foreach (var down in new[] { true, false })
                GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = center }, true);
            await Layout();
        }
        async Task Capture(string name)
        {
            if (!OS.GetCmdlineUserArgs().Contains("--high-lift-captures") || DisplayServer.GetName() == "headless") return;
            await Layout();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath("res://artifacts"));
            Check(image.SavePng($"res://artifacts/high-lift-{name}.png") == Error.Ok, "Capture failed " + name);
        }
        static void Set(LineEdit field, string input)
        {
            field.Text = input;
            field.EmitSignal(LineEdit.SignalName.TextChanged, input);
        }

        void CheckMachinery(int id, int first, int width, int top)
        {
            for (int x = first; x < first + width; x++)
                Check(ElevatorAt(x, top)?.Definition.Id == id && ElevatorAt(x, top + 1) is null
                    && Session.Transport.MachineryAt(x, top + 1)?.Definition.Id == id
                    && Session.Transport.MachineryAt(x, top) is null && Session.Transport.MachineryAt(x, top + 2) is null,
                    $"Machinery outside the single level above bank {id}, bay {x}");
            Check(Session.Transport.MachineryAt(first + width, top + 1) is null, $"Machinery exceeds bank {id} width");
        }

        DistrictInput.Apply("");
        Session = new GameSession(Catalog, _rules, _locations);
        ResetSessionView();
        _runner.SetSpeed(0);
        await Press(Key.F9);
        Check(LiftPickerOpen && _liftPlace.Disabled && _liftWarning.Text.Contains("Rank 3"), "Permit lock");
        Check(_liftLanes.Text == "1" && _liftCarsPerShaft.Text == "1", "Expected one shaft with one car by default");
        _liftBottom.GrabFocus();
        await Press(Key.Escape);
        Check(!LiftPickerOpen && ActiveTool == "select", "Escape in numeric field");

        Session = new GameSession(Catalog, _rules, _locations, sandbox: true);
        Build(Session.BuildLobby(0, 0, 10, 1));
        Build(Session.BuildRoom("shop", 17, 0));
        Build(Session.BuildFloorSpan(-1, 0, 32));
        Build(Session.Transport.BuildStair(-1, 0, _rules.StairCostMinor));
        for (int x = 0; x < 32; x += 4) Build(Session.BuildRoom("utility-room", x, -1));
        for (int f = 1; f <= 11; f++)
        {
            Build(Session.BuildFloorSpan(f, 0, 32));
            Build(Session.Transport.BuildStair(f - 1, 0, _rules.StairCostMinor));
            foreach (var x in new[] { 0, 16 })
            {
                if (f <= 4)
                {
                    Build(Session.BuildRoom("office", x, f));
                    Build(Session.BuildRoom("office", x + 5, f));
                }
                else if (f is 5 or 11)
                {
                    Build(Session.BuildRoom("cafe", x, f));
                    Build(Session.BuildRoom("cafe", x + 5, f));
                }
                else if (f <= 8)
                {
                    Build(Session.BuildRoom("studio", x, f));
                    Build(Session.BuildRoom("studio", x + 5, f));
                }
                else
                    for (int i = 0; i < 3; i++) Build(Session.BuildRoom("hotel-room", x + 3 * i, f));
            }
        }
        Session.Advance(600);
        ResetSessionView();
        _runner.SetSpeed(0);
        await Layout();
        Canvas.ChangeZoom(.91f / Canvas.Zoom);
        FramePlacement(15, 4);
        ShowBuildCategory("Transport");
        _sidebarScroll.ScrollVertical = 0;
        GetViewport().PushInput(new InputEventMouseMotion { Position = new Vector2(4, 4) }, true);
        await Layout();
        foreach (var id in new[] { "elevator", "elevator-deluxe", "elevator-express", "elevator-service", HighCapacityLift.LargeId, HighCapacityLift.ExpressLargeId })
        {
            var choice = _toolButtons[id];
            Check(_sidebarTransport.IsAncestorOf(choice) && choice.IsVisibleInTree() && !choice.Disabled
                && !string.IsNullOrWhiteSpace(choice.Text), "Missing Transport choice " + id);
        }
        await Capture("transport");
        var save = Session.Serialize();
        // All six sidebar tools start a drag immediately. Only F9 opens the planner.
        await ChooseTransportTool(HighCapacityLift.LargeId);
        Check(!LiftPickerOpen && !PlacingLargeBank && PlacementWidth(ActiveTool) == 2, "All-stop drag tool");
        long balance = World.CashMinor;
        Canvas.ChangeZoom(.8f / Canvas.Zoom);
        Canvas.Pan(Canvas.Size * .5f - Canvas.CellCenter(15, 5));
        var office = RoomAt(5, 2);
        var roof = RoomAt(5, 11);
        await PointerDrag(5, 11, 5, -1);
        Check(ActiveTool == HighCapacityLift.LargeId && !LiftPickerOpen && !PlacingLargeBank
            && Session.InspectLargeBank(1) is { Lanes: 1, Seats: 24 }
            && ElevatorAt(6, -1)?.Definition.Stops.SequenceEqual(Enumerable.Range(-1, 13)) == true
            && ElevatorAt(5, 11) != null && ElevatorAt(5, 12) is null && ElevatorAt(7, 0) is null
            && office != null && RoomAt(5, 2) == office && roof != null && RoomAt(5, 11) == roof
            && balance - World.CashMinor == HighCapacityLift.Large.CostMinor(-1, 11, 1), "Roof to basement drag " + _status.Text);
        CheckMachinery(1, 5, 2, 11);
        Check(!World.HasFloor(12, 5) && RoomAt(5, 12) == null, "Drive created a floor or tenant room above the roof");
        await Press(Key.Escape);
        Check(ActiveTool == "select", "Cancel all-stop tool");
        await ChooseTransportTool(HighCapacityLift.ExpressLargeId);
        Check(!LiftPickerOpen && !PlacingLargeBank && PlacementWidth(ActiveTool) == 3, "Express drag tool");
        balance = World.CashMinor;
        await PointerDrag(17, 9, 17, 11);
        Check(ActiveTool == HighCapacityLift.ExpressLargeId && !LiftPickerOpen && !PlacingLargeBank
            && Session.InspectLargeBank(2) is { Lanes: 1, Seats: 32 }
            && ElevatorAt(19, 11)?.Definition.Stops.SequenceEqual([9,11]) == true && ElevatorAt(20, 10) is null
            && balance - World.CashMinor == HighCapacityLift.ExpressLarge.CostMinor(9, 11, 1), "Short express drag " + _status.Text);
        CheckMachinery(2, 17, 3, 11);
        await Press(Key.Escape);
        Check(ActiveTool == "select", "Cancel express tool");
        await ChooseTransportTool("elevator-express");
        await PointerDrag(23, 0, 23, 11);
        CheckMachinery(3, 23, PlacementWidth(ActiveTool), 11);
        Check(!World.HasFloor(12, 23), "Express drive created a roof floor");
        await Press(Key.Escape);

        Session = new GameSession(Catalog, _rules, _locations, sandbox: true);
        Build(Session.BuildLobby(0, 6, 20, 3));
        Build(Session.BuildFloorSpan(3, 6, 20));
        ResetSessionView();
        _runner.SetSpeed(0);
        await ChooseTransportTool(HighCapacityLift.LargeId);
        FramePlacement(12, 1);
        await PointerDrag(12, 0, 12, 3);
        var crossing = ElevatorAt(12, 1)?.Definition;
        Check(crossing?.Landings != null && crossing.Landings.SequenceEqual([0, 3])
            && crossing.Stops.SequenceEqual([0, 3]) && !World.HasFloor(1, 12) && !World.HasFloor(2, 13),
            "Atrium gained false landings " + _status.Text);
        await Press(Key.Escape);

        Session = GameSession.Deserialize(Catalog, _rules, _locations, save);
        ResetSessionView();
        _runner.SetSpeed(0);
        await Layout();
        Canvas.ChangeZoom(.91f / Canvas.Zoom);
        FramePlacement(15, 4);
        ShowBuildCategory("Transport");
        await Press(Key.F9);
        Check(LiftPickerOpen && ClockHeld && BlocksWorldInput, "F9 picker or pause");
        if (!_liftLocalCard.ButtonPressed) await Click(_liftLocalCard);
        Set(_liftBottom, "-1");
        Set(_liftTop, ConstructionWorld.MaxFloor.ToString());
        Check(!_liftPlace.Disabled, "Basement or maximum floor rejected " + _liftWarning.Text);
        Set(_liftBottom, "0");
        Set(_liftTop, "25");
        Check(!_liftPlace.Disabled && _liftCost.Text == Money(HighCapacityLift.Large.CostMinor(0, 25, 1)), "Large quote " + _liftWarning.Text);
        foreach (var invalid in new[] { "", "0", "9", "2.5", "-1" })
        {
            Set(_liftCarsPerShaft, invalid);
            Check(_liftPlace.Disabled && _liftWarning.Text.Contains("1 to 8") && _liftCost.Text == "—",
                "Invalid cars per shaft accepted " + invalid);
        }
        Set(_liftCarsPerShaft, "7");
        var plusCar = (Button)_liftPicker.FindChild("IncreaseCarsPerShaft", true, false);
        await Click(plusCar);
        Check(plusCar.Disabled && !_liftPlace.Disabled && _liftCost.Text == Money(45_440_000)
            && _liftSummary.Text.Contains("8 cars") && _liftSummary.Text.Contains("192 seats")
            && _liftSummary.Text.Contains("2 bays × 26 levels") && _liftCostDetail.Text.Contains("192 kW")
            && _liftCostDetail.Text.Contains("$2,880/day"), "Eight-car local quote " + _liftCostDetail.Text);
        await Capture("eight-cars");
        Set(_liftCarsPerShaft, "1");
        await Click(_liftExpressCard);
        Check(_liftExpressCard.ButtonPressed && !_liftLocalCard.ButtonPressed, "Express card");
        Set(_liftStops, "10, 20");
        Check(!_liftPlace.Disabled && _liftCost.Text == Money(HighCapacityLift.ExpressLarge.CostMinor(0, 25, 1)), "Express quote " + _liftCost.Text);
        Set(_liftCarsPerShaft, "8");
        Check(!_liftPlace.Disabled && _liftCost.Text == Money(77_440_000)
            && _liftSummary.Text.Contains("256 seats") && _liftSummary.Text.Contains("3 bays × 26 levels")
            && _liftCostDetail.Text.Contains("304 kW") && _liftCostDetail.Text.Contains("$5,120/day"),
            "Eight-car express quote " + _liftCostDetail.Text);
        Set(_liftLanes, "4");
        Check(!_liftPlace.Disabled && _liftCost.Text == Money(309_760_000) && _liftSummary.Text.Contains("32 cars")
            && _liftSummary.Text.Contains("1024 seats") && _liftSummary.Text.Contains("12 bays × 26 levels"),
            "Four full express shafts");
        Set(_liftLanes, "1");
        Set(_liftCarsPerShaft, "1");
        Set(_liftStops, "2, 20");
        Check(!_liftPlace.Disabled, "Short spacing rejected");
        Set(_liftStops, "10, 10");
        Check(_liftPlace.Disabled, "Duplicate stop accepted");
        Set(_liftStops, "10, 26");
        Check(_liftPlace.Disabled, "Out-of-range stop accepted");
        Set(_liftStops, "10,,20");
        Check(_liftPlace.Disabled, "Malformed stops accepted");
        Set(_liftTop, "10");
        Set(_liftStops, "5");
        Set(_liftLanes, "2");
        Check(!_liftPlace.Disabled && _liftSummary.Text.Contains("64 seats") && _liftSummary.Text.Contains("6 bays × 11 levels"), "Two lane total");
        await Capture("picker");
        _liftStops.GrabFocus();
        await Press(Key.Enter, true);
        Check(PlacingLargeBank && !LiftPickerOpen && Session.Serialize() == save, "Preview command");
        await Press(Key.Escape);
        Check(ActiveTool == "select" && Session.Serialize() == save, "Cancel preview");

        await Press(Key.F9);
        await Click(_liftPlace);
        Check(PlacingLargeBank, "Place button");
        await PointerClick(1, 4);
        Check(PlacingLargeBank && Session.Serialize() == save, "Stair overlap");
        await PointerDrag(10, 4, 10, 0);
        Check(PlacingLargeBank && Session.Serialize() == save, "Drag invalidated stops");
        await PointerMove(11, 4);
        await Press(Key.Left);
        Check(Canvas.TransportDraftAt(10, 4) is { MinFloor: 0, MaxFloor: 10 }
            && Canvas.VisibleTransportDraft?.X == 10, "Keyboard column " + Canvas.VisibleTransportDraft);
        var cash = World.CashMinor;
        await Press(Key.Enter);
        Check(World.CashMinor == cash - HighCapacityLift.ExpressLarge.CostMinor(0, 10, 2)
            && Session.InspectLargeBank(1) is { Lanes: 2, Seats: 64 }
            && ElevatorAt(15, 10)?.Definition.Stops.SequenceEqual([0,5,10]) == true
            && ElevatorAt(15, 11) is null && ElevatorAt(16, 10) is null, "Keyboard purchase " + _status.Text);

        await Press(Key.F9);
        await Click(_liftLocalCard);
        Set(_liftTop, "8");
        Check(_liftSummary.Text.Contains("4 bays × 9 levels"), "All-stop shaft width");
        await Click(_liftPlace);
        var first = Session.Serialize();
        await PointerClick(10, 3);
        Check(PlacingLargeBank && first == Session.Serialize(), "Existing bank overlap");
        Canvas.ChangeZoom(1.13f);
        FramePlacement(29, 4);
        await PointerDrag(27, 8, 28, 0);
        Check(Session.InspectLargeBank(2) is { Lanes: 2, Seats: 48 }
            && ElevatorAt(30, 3)?.Definition.Stops.Length == 9 && ElevatorAt(31, 3) is null && ElevatorAt(30, 9) is null, "Reverse drag " + _status.Text);
        CheckMachinery(1, 10, 6, 10);
        CheckMachinery(2, 27, 4, 8);

        var saved = Session.Serialize();
        Check(GameSession.Deserialize(Catalog, _rules, _locations, saved).Serialize() == saved, "Reloaded grid changed");
        await Press(Key.F9);
        await Click(_liftPlace);
        OpenPauseMenu();
        await Layout();
        Check(!PlacingLargeBank && Session.Serialize() == saved, "Menu cancellation");
        _menu.Hide();
        // Send two staggered groups through the installed bank for the guide.
        ShowSidebarHome(false);
        for (int i = 0; i < 18; i++) Build(Session.Transport.RequestJourney(100000 + i, 0, 10, 10, 10, stepFree: true));
        Session.Advance(10);
        for (int i = 0; i < 26; i++) Build(Session.Transport.RequestJourney(200000 + i, 0, 13, 5, 13, stepFree: true));
        Session.Advance(10);
        // Ordinary shafts share the same machinery layer, even over occupied rooms.
        Canvas.ChangeZoom(.94f / Canvas.Zoom);
        Canvas.Pan(new Vector2(Canvas.Size.X * .46f, Canvas.Size.Y * .49f) - Canvas.CellCenter(15, 5));
        var home = RoomAt(5, 7);
        var cafe = RoomAt(21, 5);
        await ChooseTransportTool("elevator");
        await PointerDrag(5, 0, 5, 6);
        CheckMachinery(3, 5, PlacementWidth(ActiveTool), 6);
        await ChooseTransportTool("elevator-service");
        await PointerDrag(21, 0, 21, 4);
        CheckMachinery(4, 21, PlacementWidth(ActiveTool), 4);
        Check(home != null && RoomAt(5, 7) == home && cafe != null && RoomAt(21, 5) == cafe,
            "Elevator machinery replaced an existing room");
        await Press(Key.Escape);
        ShowSidebarHome(false);
        Check(InspectTransportAt(5, 7) && SelectedBankId == 3, "Local machinery inspection over a home");
        Check(InspectTransportAt(15, 11) && SelectedBankId == 1 && SelectedCarId == 2, "Express machinery lane inspection");
        Check(InspectTransportAt(15, 5) && SelectedBankId == 1 && SelectedCarId == 2, "Second lane inspection");
        Check(Session.InspectLargeBank(1) is { EnabledPower: 76, Onboard: > 0 }, "Powered express lanes with riders " + Session.InspectLargeBank(1));
        await Layout();
        await Capture("bank");
        // Use the last supported bays. Changing car count must never require
        // another slab or widen the outline, even at the edge of the tower.
        foreach (var model in new[] { HighCapacityLift.Large, HighCapacityLift.ExpressLarge })
        {
            Session = GameSession.Deserialize(Catalog, _rules, _locations, save);
            ResetSessionView();
            _runner.SetSpeed(0);
            await Layout();
            Canvas.ChangeZoom(.91f / Canvas.Zoom);
            int shafts = model.Express ? 2 : 1;
            int width = shafts * model.Width;
            int x = 32 - width;
            FramePlacement(25, 4);
            await Press(Key.F9);
            if (_liftType != model) await Click(model.Express ? _liftExpressCard : _liftLocalCard);
            Set(_liftLanes, shafts.ToString());
            Set(_liftTop, "10");
            Set(_liftStops, model.Express ? "5" : "");
            Set(_liftCarsPerShaft, "8");
            await Click(_liftPlace);
            await PointerMove(x, 4);
            var draft = Canvas.TransportDraftAt(x, 4);
            var estimate = PreviewTransportDraft(draft);
            var bank = DraftBank(draft);
            Check(PlacingLargeBank && bank.CarsPerShaft == 8 && PlacementWidth(draft.Tool) == width
                && estimate.Success && estimate.CostMinor == model.CostMinor(0, 10, shafts, 8)
                && TransportDraftFootprints(draft).SequenceEqual(Session.Transport.FootprintsFor(bank with { CarsPerShaft = 1 })),
                "Changing the number of cars changed the shaft outline or quote " + estimate.Message);
            if (!model.Express) await Capture("eight-shaft");
            long before = World.CashMinor;
            await PointerClick(x, 4);
            Check(!PlacingLargeBank && before - World.CashMinor == estimate.CostMinor
                && Session.Transport.Cars.Count == 8 * shafts && Session.Transport.Cars.GroupBy(c => c.X).Count() == shafts
                && Session.Transport.Cars.GroupBy(c => c.X).All(lane => lane.Count() == 8)
                && ElevatorAt(31, 10)?.Definition.Id == 1 && ElevatorAt(32, 10) == null,
                "Eight-car edge purchase " + _status.Text);
            CheckMachinery(1, x, width, 10);

            // A shared route follows a single floor click across all shafts.
            Check(InspectTransportAt(31, 10) && SelectedCarId == shafts && !_editExtent.Disabled, "Edit extent unavailable");
            await ClickPlacementControl(_editExtent);
            Check(ActiveTool == "extend-elevator", "Inspector did not start shaft editing");
            FramePlacement(30, 10);
            before = World.CashMinor;
            await PointerDrag(31, 10, 30, 11);
            CheckMachinery(1, x, width, 11);
            Check(before - World.CashMinor == shafts * model.ShaftLevelMinor
                && _landingButtons[11] is { Disabled: false, ButtonPressed: false }, "New top landing " + _status.Text);
            await ClickPlacementControl(_landingButtons[11]);
            Check(_landingButtons[11].ButtonPressed && Session.Transport.Cars.All(c => c.Stops.Contains(11))
                && !Session.Transport.HasCustomStops(1), "Top stop did not apply to the whole bank " + _status.Text);
            if (model.Express)
            {
                await ClickPlacementControl(_landingButtons[6]);
                Check(Session.Transport.Cars.All(c => c.Stops.Contains(6)), "Shared intermediate express stop " + _status.Text);
            }
            OpenLiftManagement(1, shafts, configureBank: true);
            Check(_lmConfiguringBank && _lmShaftId == shafts && _lmCapacity.Text == model.Capacity.ToString() &&
                !_lmTravel.Editable && !_lmDoors.Editable && _lmAccess.Disabled &&
                !_lmAll.Disabled && _lmFloors.Count == 12, "Shared stop editor or fixed model settings");
            _lmAll.EmitSignal(BaseButton.SignalName.Pressed);
            if (!_lmApply.Disabled) _lmApply.EmitSignal(BaseButton.SignalName.Pressed);
            Check(Session.Transport.Cars.All(c => c.Stops.SequenceEqual(Enumerable.Range(0, 12))),
                "All floors did not update every shaft " + _lmNotice.Text);
            _lmWindow.Hide();

            var trip = GameSession.Deserialize(Catalog, _rules, _locations, Session.Serialize());
            Build(trip.Transport.RequestJourney(300000, 0, x, 11, x, stepFree: true));
            trip.Advance(10);
            Check(trip.Transport.Cars.Any(c => c.PassengerIds.Contains(300000)
                && c.State == CarState.Traveling && c.TargetFloor == c.Floor + 1
                && trip.Transport.NextPassengerStop(c.BankId, c.CarId) is { Floor: 11, DropOff: true }),
                "No direct ride to the added floor");
            trip.Advance(30);
            Check(trip.Transport.JourneyFor(300000) is { State: JourneyState.Arrived, Floor: 11 }, "Added floor was unreachable");

            var timetable = new StopSchedule([0, 5], [0, 5], [0, 5], [0, 5]);
            Build(Session.ConfigureCar(1, shafts, [0, 5], 5, stopSchedule: timetable));
            await ChooseTransportTool("extend-elevator");
            FramePlacement(30, 0);
            await PointerDrag(31, 0, 31, -1);
            Check(ElevatorAt(x, -1)?.Definition.Id == 1 && !_landingButtons[-1].ButtonPressed, "New bottom landing " + _status.Text);
            await ClickPlacementControl(_landingButtons[-1]);
            var edited = Session.Transport.Cars.Single(c => c.CarId == shafts);
            Check(edited.StandbyFloor == 5 && edited.Stops.SequenceEqual([-1, 0, 5])
                && Session.Transport.Cars.Where(c => c.CarId != shafts).All(c => !c.Stops.Contains(-1) && c.Stops.Contains(11))
                && Enum.GetValues<StandbyPeriod>().Where(p => p != Session.Transport.ActiveStandbyPeriod)
                    .All(p => edited.StopSchedule!.For(p).SequenceEqual([0, 5])), "Timed floor edit " + _status.Text);
            var extended = Session.Serialize();
            Check(GameSession.Deserialize(Catalog, _rules, _locations, extended).Serialize() == extended, "Edited shaft reload");
            await Press(Key.Escape);
        }
        await Press(Key.F9);
        var zoom = Canvas.Zoom;
        PreviewSizing(new InterfaceChoice(175, 130));
        await Layout();
        Check(_liftPicker.Size.X <= GetViewportRect().Size.X && _liftPicker.Size.Y <= GetViewportRect().Size.Y
            && _liftPlace.IsVisibleInTree() && Canvas.Zoom == zoom, "Compact inspector or camera drift");
        await Press(Key.Escape);
        PreviewSizing(_appliedSizing);
    }
}
