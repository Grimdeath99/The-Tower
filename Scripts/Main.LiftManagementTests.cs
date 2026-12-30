using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task RunLiftManagementSmoke()
    {
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("Elevator Management · " + detail);
        }
        static void Build(CommandResult result) => Check(result.Success, result.Message);
        async Task Layout()
        {
            for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Press(Key key, bool ctrl = false, bool shift = false)
        {
            foreach (bool down in new[] { true, false })
                GetViewport().PushInput(new InputEventKey
                { Pressed = down, Keycode = key, PhysicalKeycode = key, CtrlPressed = ctrl, ShiftPressed = shift }, true);
            await Layout();
        }
        async Task Click(Button button)
        {
            await Layout();
            var win = button.GetWindow();
            var pos = (button.GetGlobalTransformWithCanvas() * (button.Size * .5f)) * win.ContentScaleFactor + win.Position;
            Check(button.IsVisibleInTree() && !button.Disabled && GetViewportRect().HasPoint(pos), $"Hidden {button.Name} at {pos}");
            GetViewport().PushInput(new InputEventMouseMotion { Position = pos }, true);
            foreach (var down in new[] { true, false })
                GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = pos }, true);
            await Layout();
        }
        async Task Capture(string suffix)
        {
            if (!OS.GetCmdlineUserArgs().Contains("--lift-management-captures") || DisplayServer.GetName() == "headless") return;
            GetViewport().PushInput(new InputEventMouseMotion { Position = _lmWindow.Position + new Vector2(16, 16) }, true);
            await Layout();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath("res://artifacts"));
            Check(image.SavePng($"res://artifacts/lift-management{suffix}.png") == Error.Ok, "Capture failed " + suffix);
        }
        static void Pick(OptionButton option, int index)
        {
            Check(!option.Disabled && index >= 0 && index < option.ItemCount, $"Missing {option.Name} option {index}");
            option.Select(index);
            option.EmitSignal(OptionButton.SignalName.ItemSelected, index);
        }
        static void Activate(Button button)
        {
            Check(!button.Disabled, "Disabled " + button.Name);
            button.EmitSignal(BaseButton.SignalName.Pressed);
        }
        // Each car has its own stops and standby. The adjacent shaft retains
        // all stops to prove the warning below is local to the selected shaft.
        int[][] routes =
        [
            [0, 1, 2, 3, 6, 12, 18, 24, 27], [0, 3, 4, 5, 6, 12, 18, 24, 27],
            [0, 6, 7, 8, 9, 12, 18, 24, 27], [0, 6, 9, 10, 11, 12, 18, 24, 27],
            [0, 6, 12, 13, 14, 15, 18, 24, 27], [0, 6, 12, 15, 16, 17, 18, 19, 20, 21, 24, 27],
            [0, 6, 12, 18, 21, 22, 23, 24, 27], [0, 6, 12, 18, 24, 25, 26, 27]
        ];
        int[] standby = [0, 3, 6, 9, 12, 18, 21, 24];
        CarView Car(int slot, int shaft = 1) => Session.Transport.ManagedCars
            .Single(c => c.BankId == 1 && c.ShaftId == shaft && c.Slot == slot);
        void Zone(int slot)
        {
            Activate(_lmCars[Car(slot).CarId]);
            Activate(_lmEnds);
            foreach (int f in routes[slot - 1])
                if (!_lmFloors[f].ButtonPressed) Activate(_lmFloors[f]);
            Pick(_lmStandby, Array.IndexOf(_lmStops.ToArray(), standby[slot - 1]) + 1);
            Check(_lmHold == standby[slot - 1] && !_lmApply.Disabled, "Invalid stop draft " + _lmNotice.Text);
        }

        var lunchExample = new StandbySchedule(0, 18, 24, null);
        StandbySchedule[] plans =
        [
            new(0, 3, 6, 0), new(0, 6, 12, null), new(0, 9, 12, 6), new(0, 12, 18, null),
            new(6, 15, 18, 12), lunchExample, new(12, 21, 24, null), new(18, 24, 27, 24)
        ];
        var service = new StopSchedule([0, 6, 12, 18, 24, 27], routes[5],
            [0, 12, 18, 21, 22, 23, 24, 25, 26, 27], [0, 12, 24, 27]);

        DistrictInput.Apply("");
        if (OS.GetCmdlineUserArgs().Contains("--multi-shaft-only"))
        {
            await CheckMultiShaftReview();
            return;
        }
        Session = new GameSession(Catalog, _rules, _locations, sandbox: true);
        ResetSessionView();
        _runner.SetSpeed(0);
        await Press(Key.F10);
        Check(LiftManagementOpen && _lmEmpty.IsVisibleInTree(), "Empty tower");
        await Press(Key.Escape);
        Check(!LiftManagementOpen && _runner.Speed == 0, "Restoring paused speed");

        // Reach the guide's lunch example using the actual world clock before installing any cars.
        Session.Advance(12 * 3600 + 30 * 60 - Session.ClockOriginSeconds);
        Build(Session.BuildLobby(0, 0, 10, 1));
        Build(Session.BuildFloorSpan(-1, 0, 32));
        Build(Session.Transport.BuildStair(-1, 0, _rules.StairCostMinor));
        for (int x = 0; x < 32; x += 4) Build(Session.BuildRoom("utility-room", x, -1));
        for (int f = 1; f <= 27; f++)
        {
            Build(Session.BuildFloorSpan(f, 0, 32));
            Build(Session.Transport.BuildStair(f - 1, 0, _rules.StairCostMinor));
            foreach (int x in new[] { 0, 5, 18, 23 })
                Build(Session.BuildRoom(f % 4 == 0 ? "cafe" : f < 14 ? "office" : "studio", x, f));
        }
        Build(Session.BuildLargeBank(HighCapacityLift.Large.Definition(1, 10, 0, 27, 2, [], carsPerShaft: 8)));
        var legacyBank = new BankDefinition(2, 29, 0, 6, [0, 1, 2, 3, 4, 5, 6]);
        Build(Session.Transport.InstallBank(legacyBank, _rules.ElevatorCostMinor));
        ResetSessionView();
        _runner.SetSpeed(0);
        await Layout();
        Canvas.ChangeZoom(.65f / Canvas.Zoom);
        FramePlacement(15, 8);
        SelectBank(1, 2);
        ShowBuildCategory("Transport");
        await Layout();
        var previous = _toolButtons["elevator"];
        previous.GrabFocus();
        _runner.SetSpeed(2);
        long tick = Session.Tick;
        await Press(Key.F10);
        Check(LiftManagementOpen && BlocksWorldInput && ClockHeld && SimulationPaused && Session.Tick == tick
            && _lmBankId == 1 && _lmShaftId == 2 && _lmCarId == 2, "F10 selection or pause");
        // Stop the live runner before the next process frame, so the cars stay idle for editing.
        var close = Press(Key.Escape);
        Check(!LiftManagementOpen && _runner.Speed == 2, "Restoring live speed");
        _runner.SetSpeed(0);
        await close;
        Check(previous.HasFocus(), "Restoring keyboard focus");

        await Press(Key.F9);
        Check(LiftPickerOpen, "F9 picker");
        await Click((Button)_liftPicker.FindChild("LiftPickerManage", true, false));
        Check(!LiftPickerOpen && LiftManagementOpen && _lmBanks.ItemCount == 3, "Manage from F9");
        Pick(_lmBanks, 2);
        Check(_lmCarId == 1 && _lmBankId == 2 && _lmService.Visible && _lmRemove.Disabled, "Legacy bank controls");
        await Click(_lmBankTab);
        Check(_lmConfiguringBank && _lmBankPicker.ItemCount == 2 && _lmBankPicker.GetSelectedId() == 2
            && _lmBankPanel.IsVisibleInTree() && !_lmCopy.Visible && !_lmCoveragePanel.Visible
            && _lmCapacity.Text == legacyBank.Capacity.ToString() && _lmCapacity.FocusMode == FocusModeEnum.None
            && _lmTravel.Editable && _lmDoors.Editable && !_lmAccess.Disabled && _lmMaintain.Disabled, "Bank editor from Cars");
        await Capture("-bank");
        string bankStart = Session.Serialize();
        void SetNumber(LineEdit field, int n)
        {
            field.Text = n.ToString();
            field.EmitSignal(LineEdit.SignalName.TextChanged, field.Text);
        }
        Pick(_lmAccess, 2);
        var freight = BankDraft();
        Check(freight is { TypeId: "freight", ServiceOnly: true } && freight.Capacity == legacyBank.Capacity
            && _lmAccessInfo.Text.Contains("Staff commute") && _lmAccessInfo.Text.Contains("Security duty")
            && !_lmAccessInfo.Text.Contains("Public travel"), "Freight access must keep the installed seats");
        SetNumber(_lmTravel, 121);
        Check(_lmApply.Disabled && !_lmReset.Disabled && _lmBankPicker.Disabled && _lmCarsTab.Disabled &&
            _lmBankService.Disabled && _lmRemoveBank.Disabled, "Invalid bank draft should lock unrelated actions");
        SetNumber(_lmTravel, 4);
        Check(!_lmApply.Disabled, "Correcting travel time should allow Apply");
        SetNumber(_lmDoors, 0);
        Check(_lmApply.Disabled, "Zero door time should block Apply");
        await Click(_lmReset);
        Check(!FleetDirty && !_lmBankPicker.Disabled && _lmAccess.Selected == 0
            && BankNumber(_lmTravel) == legacyBank.TravelTicksPerFloor && BankNumber(_lmDoors) == legacyBank.DoorTicks
            && Session.Serialize() == bankStart, "Reset bank settings");
        _lmBankService.GrabFocus();
        await Press(Key.Tab);
        Check(_lmTravel.HasFocus(), "Tab should skip the fixed seat count");
        await Press(Key.End);
        Check(_lmTravel.HasFocus(), "Bank text field lost focus to floor grid");
        await Press(Key.Tab);
        Check(_lmDoors.HasFocus(), "Bank field tab order");
        SetNumber(_lmTravel, 4);
        SetNumber(_lmDoors, 5);
        await Click(_lmEnds);
        Activate(_lmFloors[0]);
        Check(_lmApply.Disabled && Session.Serialize() == bankStart, "Missing shared stop must block Apply");
        Activate(_lmFloors[0]);
        await Press(Key.Enter, ctrl: true);
        Check(_lmConfirm.Visible && !_lmTravel.Editable && !_lmDoors.Editable
            && Session.Serialize() == bankStart, "Shared service reduction warning");
        await Press(Key.Escape);
        Check(_lmConfiguringBank && FleetDirty && !_lmConfirm.Visible, "Cancel retains bank draft");
        await Click(_lmApply);
        await Click(_lmConfirm);
        Check(!FleetDirty && _lmBank.Definition is { TravelTicksPerFloor: 4, DoorTicks: 5 }
            && _lmBank.Definition.Capacity == legacyBank.Capacity
            && _lmCurrent.Stops.SequenceEqual([0, 6]), "Shared settings commit " + _lmNotice.Text);
        Activate(_lmCarsTab);
        Activate(_lmFloors[1]);
        Pick(_lmStandby, 2);
        Activate(_lmFloors[1]);
        Check(!FleetDirty && !_lmBankTab.Disabled, "Clearing a temporary standby must unlock the tabs");
        Activate(_lmBankTab);
        Activate(_lmAll);
        Activate(_lmApply);
        foreach (bool paused in new[] { true, false })
        {
            Activate(_lmBankService);
            Check(_lmConfirm.Visible && _lmBank.IsOutOfService != paused, "Bank service preview");
            Activate(_lmConfirm);
            Check(_lmBank.IsOutOfService == paused && !_lmCurrent.Suspended, "Bank vs individual suspension");
        }
        Pick(_lmBankPicker, 0);
        Check(_lmBankId == 1 && _lmCapacity.Text == HighCapacityLift.Large.Capacity.ToString()
            && !_lmTravel.Editable && !_lmDoors.Editable && _lmAccess.Disabled && _lmFloors.Count == 28, "Fixed bank");
        Pick(_lmBankPicker, 1);
        await Click(_lmCarsTab);
        Check(!_lmConfiguringBank && _lmCurrent.Capacity == legacyBank.Capacity && _lmStops.Count == 7 && _lmCopy.Visible,
            "Car editor must reload the bank settings");
        Pick(_lmBanks, 1);
        Check(_lmShaftId == 2 && _lmCars.Count == 8 && _lmAdd.Disabled && _lmCars.ContainsKey(Car(8, 2).CarId),
            "Second shaft should have its own slots");
        Pick(_lmBanks, 0);
        await Layout();
        await Click(_lmCars[Car(2).CarId]);
        Check(_lmCarId == Car(2).CarId && _lmShaftId == 1 && _lmFloors.Count == 28, "Second car and physical landings");
        string saved = Session.Serialize();
        await Press(Key.Home);
        await Press(Key.Right);
        Check(_lmFloors[1].HasFocus(), "Grid navigation");
        await Press(Key.Tab);
        Check(_lmStandby.HasFocus(), "Tab exits grid");
        await Press(Key.Tab, shift: true);
        Check(_lmFloors[1].HasFocus(), "Shift+Tab enters grid");
        Pick(_lmStandby, 2);
        Check(_lmHold == 1, "Standby choice");
        await Click(_lmFloors[1]);
        Check(_lmHold == null && _lmStandby.Selected == 0 && _lmCars[1].Disabled && _lmBanks.Disabled && _lmBankTab.Disabled
            && Session.Serialize() == saved, "Stop removal should reset standby and only change the draft");
        await Click(_lmReset);
        Check(_lmFloors[1].ButtonPressed && !_lmCars[1].Disabled && _lmHold == null, "Reset");
        Zone(2);
        await Press(Key.Enter, ctrl: true);
        Check(Car(2).StandbyFloor == 3 && Car(2).Stops.SequenceEqual(routes[1]) && Car(1).Stops.Length == 28,
            "Independent settings");
        foreach (int slot in new[] { 1, 3, 4, 5, 7, 8, 6 })
        {
            Zone(slot);
            Activate(_lmApply);
            Check(!_lmConfirm.Visible && Car(slot).StandbyFloor == standby[slot - 1]
                && Car(slot).Stops.SequenceEqual(routes[slot - 1]), "Separate car settings " + slot);
        }
        Check(_lmCoverageText.Text.Contains("28 / 28") && _lmCurrent.Slot == 6, "Coverage after splitting service");
        long balance = World.CashMinor;
        Check(_lmAdd.Disabled && !Session.Transport.PreviewCarAddition(1, _lmCarId).Success
            && World.CashMinor == balance, "Ninth car should be blocked");
        await Capture("");

        saved = Session.Serialize();
        Activate(_lmFloors[16]);
        Check(_lmCopyShaft.Disabled, "A draft must block shaft copy");
        Check(_lmCoverageText.Text.Contains("27 / 28") && Car(1, 2).Stops.Contains(16), "Draft coverage by shaft");
        await Click(_lmApply);
        Check(_lmConfirm.Visible && _lmNotice.Text.Contains("16") && Session.Serialize() == saved, "Last service warning");
        await Click(_lmCancel);
        Check(FleetDirty && !_lmConfirm.Visible, "Cancel keeps the draft");
        await Press(Key.Escape);
        Check(!LiftManagementOpen && Session.Serialize() == saved && _runner.Speed == 0, "Discard on close");

        OpenLiftManagement(1, Car(4).CarId);
        await Layout();
        Check(_lmCurrent.Slot == 4 && _lmShaftId == 1, "Slot preselection");
        await Click(_lmService);
        await Press(Key.Enter, ctrl: true);
        Check(Car(4).Suspended, "Suspend");
        await Click(_lmService);
        await Click(_lmConfirm);
        Check(!Car(4).Suspended, "Resume");
        int fourth = Car(4).CarId, eighth = Car(8).CarId;
        await Click(_lmRemove);
        await Click(_lmConfirm);
        Check(_lmCars.Count == 7 && !_lmCars.ContainsKey(fourth) && Car(8).CarId == eighth && Car(8).StandbyFloor == 24
            && World.CashMinor == balance && !_lmAdd.Disabled, "Preserve slots after removal");
        await Click(_lmCars[Car(6).CarId]);
        var price = Session.Transport.PreviewCarAddition(1, _lmCarId);
        Check(price.Success && price.CostMinor == HighCapacityLift.Large.CarMinor, "In-shaft quote " + price.Message);
        await Click(_lmAdd);
        Check(_lmConfirm.Visible && _lmNotice.Text.Contains(Money(price.CostMinor)), "Price confirmation");
        await Capture("-add");
        await Press(Key.Escape);
        Check(LiftManagementOpen && !_lmConfirm.Visible && World.CashMinor == balance, "Cancel before closing");
        await Click(_lmAdd);
        await Click(_lmConfirm);
        Check(_lmCarId == fourth && _lmCurrent.Slot == 4 && Car(4).StandbyFloor == null
            && Car(4).Stops.SequenceEqual(Car(6).Stops) && Car(8).CarId == eighth && _lmAdd.Disabled
            && World.CashMinor == balance - price.CostMinor, "Paid middle-slot replacement " + _lmNotice.Text);
        await Press(Key.Escape);
        // All eight cars share one full-width drawing with separate hit targets.
        Canvas.ChangeZoom(2.4f / Canvas.Zoom);
        FramePlacement(11, 0);
        await Layout();
        var stack = Canvas.CarDisplay(1, Car(1).CarId);
        Check(stack is { Count: 8, Capacity: 192, Occupied: 0, Area.Size.X: 46 }, "Full-width grouped car and seat totals");
        await Capture("-stack");
        async Task DoubleClick(Vector2 position)
        {
            GetViewport().PushInput(new InputEventMouseMotion { Position = position }, true);
            foreach (bool down in new[] { true, false })
                GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down,
                    DoubleClick = down, Position = position }, true);
            await Layout();
        }
        foreach (int slot in Enumerable.Range(1, 8))
        {
            int id = Car(slot).CarId;
            Check(Canvas.CarDisplay(1, id)?.Area == stack?.Area, "Aligned cars must share the same bounds");
            var center = Canvas.BankScreenPosition(1, id)!.Value;
            await DoubleClick(Canvas.GetGlobalTransformWithCanvas() * center);
            Check(LiftManagementOpen && _lmShaftId == 1 && _lmCarId == id, $"Map car {slot} selected {_lmCarId} at {center}");
            await Press(Key.Escape);
        }
        int right = Car(1, 2).X;
        FramePlacement(right, 8);
        await Layout();
        var point = Canvas.GetGlobalTransformWithCanvas() * Canvas.CellCenter(right, 8);
        await DoubleClick(point);
        Check(LiftManagementOpen && _lmBankId == 1 && _lmShaftId == 2, "Double-click second shaft");
        for (int i = 0; i < 8; i++)
        {
            Activate(_lmRemove);
            Activate(_lmConfirm);
        }
        Check(!_lmDestinations.Contains((1, 2)) && _lmCopyShaft.Disabled, "An empty shaft cannot copy");
        Check(!_lmAdd.Disabled && _lmCars.Count == 0 && _lmVacancy.IsVisibleInTree()
            && Session.Transport.ManagedCars.Count(c => c.BankId == 1) == 8, "Empty second shaft");
        await Press(Key.Escape);
        await DoubleClick(point);
        Check(LiftManagementOpen && _lmShaftId == 2 && _lmCars.Count == 0, "Empty shaft selection");
        Activate(_lmBankTab);
        Check(_lmConfiguringBank && _lmShaftId == 2 && _lmAll.Disabled && _lmFloors.Values.All(b => b.Disabled)
            && _lmApply.Disabled && _lmSharedHint.Text.Contains("Individual"), "Protect custom routes from empty shaft");
        Activate(_lmExtent);
        Check(!LiftManagementOpen && ActiveTool == "extend-elevator" &&
            Math.Abs(Canvas.CellCenter(12, 27).Y - Canvas.Size.Y * .5f) < 1, "Focus the top handle of a vacant shaft");
        SetTool("select");
        OpenLiftManagement(1, shaftId: 2, configureBank: true);
        Activate(_lmCarsTab);
        Check(_lmVacancy.Visible && _lmShaftId == 2, "Switching tabs lost the empty shaft");
        await Click(_lmAdd);
        await Press(Key.Enter, ctrl: true);
        Check(_lmShaftId == 2 && Car(1, 2).Stops.Length == 28 && _lmCars.Count == 1 && _lmCurrent.Slot == 1,
            "Refit empty shaft with construction stops");
        float zoom = Canvas.Zoom;
        PreviewSizing(new InterfaceChoice(175, 130));
        await Layout();
        await Press(Key.End);
        Check(_lmFloors[27].HasFocus() && _lmWindow.Size.X <= GetViewportRect().Size.X
            && _lmWindow.Size.Y <= GetViewportRect().Size.Y && Canvas.Zoom == zoom, "Compact layout or End key");
        await Press(Key.Pageup);
        Check(!_lmFloors[27].HasFocus(), "Page up");
        await Press(Key.Home);
        Check(_lmFloors[0].HasFocus(), "Home");
        Activate(_lmBankTab);
        Pick(_lmBankPicker, 1);
        await Layout();
        _lmAccess.GrabFocus();
        await Press(Key.Tab);
        await Capture("-bank-compact");
        Check(_lmExtent.HasFocus() && _lmScroll.GetGlobalRect().Encloses(_lmExtent.GetGlobalRect()),
            $"Scaled bank focus {_lmWindow.GuiGetFocusOwner()?.Name}, extent {_lmExtent.GetGlobalRect()} in {_lmScroll.GetGlobalRect()}");
        await Press(Key.Escape);
        PreviewSizing(_appliedSizing);
        await Layout();
        OpenManage();
        _manageNav["Transport"].EmitSignal(BaseButton.SignalName.Pressed);
        await Layout();
        _manageControls["lift-management"].EmitSignal(BaseButton.SignalName.Pressed);
        await Layout();
        Check(Managing && LiftManagementOpen && ClockHeld, "Manage → Transport → Elevator Management");
        await Press(Key.Escape);
        Check(Managing && !LiftManagementOpen && _managePage == "Transport", "Restore Transport page");
        CloseManage();

        Canvas.ChangeZoom(.65f / Canvas.Zoom);
        FramePlacement(15, 8);
        OpenLiftManagement(1, Car(6).CarId);
        await Layout();
        // Restore the refitted car's original route so the example covers every landing.
        Zone(4);
        Activate(_lmApply);
        Activate(_lmCars[Car(6).CarId]);
        Check(_lmCoverageText.Text.Contains("28 / 28"), "Missing service in schedule example");
        long lunchTick = Session.Tick, cash = World.CashMinor;
        await Layout();
        _lmScroll.EnsureControlVisible(_lmByTime);
        await Click(_lmByTime);
        Check(_lmByTime.ButtonPressed && _lmSchedule == new StandbySchedule(18, 18, 18, 18)
            && _lmTime.Text.Contains("12:30") && _lmPeriodLabels[StandbyPeriod.Lunch].Text.Contains("Now")
            && _lmPeriodLabels.Values.Count(label => label.Text.Contains("Now")) == 1, "Initial period choices or clock");
        void ChooseSchedule(StandbySchedule schedule)
        {
            foreach (var (period, menu) in _lmPeriods)
            {
                Check(menu.IsVisibleInTree() && menu.ItemCount == _lmStops.Count + 1, "Missing choices for " + period);
                Pick(menu, schedule.For(period) is int floor ? Array.IndexOf(_lmStops.ToArray(), floor) + 1 : 0);
            }
            Check(_lmSchedule == schedule && !_lmApply.Disabled, "Schedule draft " + _lmNotice.Text);
        }
        ChooseSchedule(lunchExample);
        Check(_lmFloors[18].Text.StartsWith("S") && _lmHold == 18 && Car(6).StandbySchedule == null, "Lunch marker and draft");
        await Press(Key.Enter, ctrl: true);
        Check(Car(6).StandbySchedule == lunchExample && Car(6).StandbyFloor == 18 && Car(5).StandbySchedule == null,
            "Future-only change did not apply independently");
        await Capture("-schedule");
        saved = Session.Serialize();
        Activate(_lmFloors[18]);
        Check(_lmSchedule == (lunchExample with { Lunch = null }) && _lmHold == null && _lmNotice.Text.Contains("Lunch")
            && _lmPeriods[StandbyPeriod.Lunch].Selected == 0 && !_lmFloors[18].Text.StartsWith("S"), "Clear only affected periods");
        Activate(_lmReset);
        Check(!FleetDirty && _lmSchedule == lunchExample && _lmFloors[18].Text.StartsWith("S"), "Reset timed draft");
        Activate(_lmAllDay);
        Check(_lmAllDay.ButtonPressed && _lmHold == 18 && FleetDirty, "Switch to active floor");
        await Press(Key.Escape);
        Check(!LiftManagementOpen && Session.Serialize() == saved && _runner.Speed == 0, "Discard schedule and restore pause");

        PreviewSizing(new InterfaceChoice(175, 130));
        await Layout();
        OpenLiftManagement(1, Car(1).CarId);
        await Layout();
        for (int slot = 1; slot <= 8; slot++)
        {
            Activate(_lmCars[Car(slot).CarId]);
            if (slot == 6) continue;
            Activate(_lmByTime);
            ChooseSchedule(plans[slot - 1]);
            Activate(_lmApply);
        }
        await Press(Key.Home);
        foreach (var period in Enum.GetValues<StandbyPeriod>())
        {
            await Press(Key.Tab);
            var menu = _lmPeriods[period];
            Check(menu.HasFocus() && _lmScroll.GetGlobalRect().Encloses(menu.GetGlobalRect()),
                $"Scaled {period} picker outside scroll area {menu.GetGlobalRect()} in {_lmScroll.GetGlobalRect()}");
        }
        Check(Enumerable.Range(1, 8).All(slot => Car(slot).StandbySchedule == plans[slot - 1])
            && Car(1, 2).StandbySchedule == null && Session.Tick == lunchTick && World.CashMinor == cash,
            "Eight independent schedules while paused");
        await Press(Key.Escape);
        PreviewSizing(_appliedSizing);
        await Layout();
        OpenLiftManagement(2, 1);
        await Layout();
        Check(_lmCopy.Disabled, "A single car cannot copy to a neighboring shaft");
        Activate(_lmByTime);
        ChooseSchedule(new(0, 3, null, 6));
        Activate(_lmApply);
        Check(_lmCurrent.StandbyFloor == 3 && _lmCurrent.StandbySchedule?.Night == 6, "Legacy schedule");
        Activate(_lmAllDay);
        Pick(_lmStandby, 0);
        Activate(_lmApply);
        Check(_lmCurrent.StandbySchedule == null && _lmCurrent.StandbyFloor == null, "Return legacy car to all-day Hold");
        await Press(Key.Escape);
        // Passenger timetables are independent of the four standby menus.
        OpenLiftManagement(1, Car(6).CarId);
        await Layout();
        saved = Session.Serialize();
        _lmScroll.EnsureControlVisible(_lmStopsByTime);
        await Click(_lmStopsByTime);
        Check(_lmViewedPeriod == StandbyPeriod.Lunch && _lmStopTabs[StandbyPeriod.Lunch].Text.Contains("Now")
            && _lmStopSchedule != null && _lmStopTabs.Keys.All(p => _lmStopSchedule.For(p).SequenceEqual(routes[5])),
            "By time must open on the saved clock with four copies");
        Activate(_lmStopTabs[StandbyPeriod.Night]);
        Activate(_lmAll);
        Check(_lmStops.Count == 28 && _lmStopSchedule!.Lunch.Length == 12, "All floors touched another period");
        Activate(_lmEnds);
        Activate(_lmFloors[27]);
        Activate(_lmStopTabs[StandbyPeriod.Lunch]);
        Check(_lmApply.Disabled && _lmNotice.Text.Contains("Night") && Session.Serialize() == saved,
            "An invalid hidden period should block Apply");
        Activate(_lmReset);
        Check(!FleetDirty && _lmStopSchedule == null, "Reset should restore all day");

        Activate(_lmStopsByTime);
        foreach (var period in _lmStopTabs.Keys)
        {
            Activate(_lmStopTabs[period]);
            foreach (var f in _lmLandings)
                if (_lmStops.Contains(f) != service.For(period).Contains(f)) Activate(_lmFloors[f]);
            Check(_lmStops.SetEquals(service.For(period)) && _lmPeriods[period].ItemCount == _lmStops.Count + 1
                && _lmStopTabs[period].Text.Contains(_lmStops.Count.ToString()), $"Draft grid or standby options for {period}");
        }
        Check(_lmViewedPeriod == StandbyPeriod.Night && _lmSchedule == lunchExample && Session.Tick == lunchTick,
            "Viewing Night changed the clock or daytime standby");
        await Press(Key.Enter, ctrl: true);
        Check(_lmConfirm.Visible && _lmNotice.Text.Contains("Night") && !_lmNotice.Text.Contains("Lunch") &&
            Session.Serialize() == saved, "Last service warning should name affected periods");
        await Press(Key.Enter, ctrl: true);
        Check(_lmViewedPeriod == StandbyPeriod.Lunch && _lmStopTabs.Keys.All(p =>
            Car(6).StopSchedule!.For(p).SequenceEqual(service.For(p))) && Car(6).Stops.SequenceEqual(routes[5])
            && Car(6).StandbySchedule == lunchExample && Car(7).StopSchedule == null && World.CashMinor == cash,
            "Applying from Night must publish the lunch service");
        await Layout();
        _lmScroll.ScrollVertical = 0;
        await Capture("-stops");

        Activate(_lmServicePeriods[StandbyPeriod.Night]);
        Check(FleetDirty && _lmCopy.Disabled && !_lmServicePeriods[StandbyPeriod.Night].ButtonPressed,
            "Unsaved operating hours must block copying");
        Activate(_lmReset);
        Check(!_lmCopy.Disabled && _lmServicePeriods[StandbyPeriod.Night].ButtonPressed, "Reset operating hours");
        Activate(_lmServicePeriods[StandbyPeriod.Night]);
        Activate(_lmApply);
        if (_lmConfirm.Visible) Activate(_lmConfirm);
        Check(!Car(6).ScheduledOff && Car(6).ServiceSchedule?.Night == false && Session.Tick == lunchTick,
            "Night closure should preserve Lunch service");
        saved = Session.Serialize();
        await Click(_lmCopy);
        Check(_lmCopyReview.Visible && _lmCopyPreview.Success && _lmCopyPreview.RecipientSlots.SequenceEqual([1, 2, 3, 4, 5, 7, 8])
            && _lmCopyGroups.Values.All(b => b.ButtonPressed) && _lmCopyTargets.Text.Contains("1, 2, 3, 4, 5, 7 and 8")
            && _lmCopyPreview.Coverage.Select(c => c.Floors.Length).SequenceEqual([6, 12, 10, 0])
            && _lmCopyPreview.Coverage.Select(c => c.Cars).SequenceEqual([8, 8, 8, 0])
            && _lmCopyCoverage[StandbyPeriod.Night].Text.Contains("No service")
            && !_lmConfirm.Disabled && _lmConfirm.Text == "Copy to 7 cars", "Car 6 review " + _lmNotice.Text);
        await Capture("-copy");
        await Press(Key.Escape);
        Check(LiftManagementOpen && !_lmCopyReview.Visible && Session.Serialize() == saved, "Escape should cancel review");
        Activate(_lmCopy);
        Activate(_lmCopyGroups["service"]);
        Check(_lmCopyPreview.Coverage.Last().Cars == 7 && _lmCopyPreview.Success, "Keep other cars running overnight");
        Activate(_lmCopyGroups["standby"]);
        Check(_lmConfirm.Disabled && _lmNotice.Text.Contains("Car 1") && _lmNotice.Text.Contains("Lunch")
            && _lmNotice.Text.Contains("F3"), "Partial copy conflict " + _lmNotice.Text);
        await Press(Key.Enter, ctrl: true);
        Check(_lmCopyReview.Visible && !_lmCopyGroups["service"].ButtonPressed && Session.Serialize() == saved,
            "An incompatible copy changed settings");
        Activate(_lmCopyGroups["stops"]);
        Check(_lmConfirm.Disabled, "No selected fields");
        Activate(_lmCancel);
        Check(!_lmCopyReview.Visible && Session.Serialize() == saved, "Cancel changed settings");
        saved = Session.Serialize();
        Activate(_lmStopTabs[StandbyPeriod.Evening]);
        Activate(_lmFloors[24]);
        Check(_lmSchedule == (lunchExample with { Evening = null }) && _lmHold == 18, "Isolated standby reset");
        Activate(_lmReset);
        Activate(_lmAllDay);
        Check(_lmHold == null && _lmStandby.ItemCount == 5, "Fixed standby must use intersection");
        await Press(Key.Escape);
        Check(Session.Serialize() == saved, "Unapplied stop changes escaped the panel");
        Session = GameSession.Deserialize(Catalog, _rules, _locations, saved);
        ResetSessionView();
        _runner.SetSpeed(0);
        PreviewSizing(new InterfaceChoice(175, 130));
        await Layout();
        OpenLiftManagement(1, Car(6).CarId);
        await Layout();
        Check(_lmStopsByTime.ButtonPressed && _lmStopTabs[StandbyPeriod.Lunch].ButtonPressed &&
            _lmFloors[18].Text.StartsWith("S") && _lmTime.Text.Contains("12:30"), "Restore clock, tab and marker");
        Activate(_lmCopy);
        await Layout();
        foreach (var button in new[] { _lmCopyGroups["stops"], _lmCopyGroups["standby"], _lmCopyGroups["service"], _lmConfirm })
        {
            if (button != _lmCopyGroups["stops"]) await Press(Key.Tab);
            Check(button.HasFocus() && (button == _lmConfirm || _lmScroll.GetGlobalRect().Encloses(button.GetGlobalRect())),
                "Scaled copy review focus " + button.Text);
        }
        await Press(Key.Enter, ctrl: true);
        Check(!_lmCopyReview.Visible && _lmCurrent.CarId == Car(6).CarId && _lmNotice.Text.Contains("7 cars")
            && Enumerable.Range(1, 8).All(i => Car(i).ServiceSchedule?.Night == false && Car(i).StandbySchedule == lunchExample
                && Car(i).StopSchedule!.Night.SequenceEqual(service.Night)) && cash == World.CashMinor && Session.Tick == lunchTick,
            "Copy settings and keep source " + _lmNotice.Text);
        await Press(Key.Escape);
        Session = GameSession.Deserialize(Catalog, _rules, _locations, saved);
        ResetSessionView();
        _runner.SetSpeed(0);
        OpenLiftManagement(1, Car(6).CarId);
        await Layout();
        _lmScroll.EnsureControlVisible(_lmStopsByTime);
        _lmStopsByTime.GrabFocus();
        await Layout();
        foreach (var tab in _lmStopTabs.Values)
        {
            await Press(Key.Tab);
            if (!tab.HasFocus() || !_lmScroll.GetGlobalRect().Encloses(tab.GetGlobalRect())) await Capture("-focus");
            Check(tab.HasFocus() && _lmScroll.GetGlobalRect().Encloses(tab.GetGlobalRect()),
                $"Scaled stop tab {tab.Text} {tab.GetGlobalRect()} in {_lmScroll.GetGlobalRect()}, focus {_lmWindow.GuiGetFocusOwner()?.Name}");
            await Press(Key.Enter);
        }
        Check(_lmViewedPeriod == StandbyPeriod.Night && _lmStopCount.Text.Contains("21:00"), "Keyboard Night tab");
        Activate(_lmStopsAllDay);
        Check(_lmStopSchedule == null && _lmStops.SetEquals(service.Night) && _lmSchedule?.Lunch == null,
            "All day uses the visible stop list");
        await Press(Key.Enter, ctrl: true);
        if (_lmConfirm.Visible) await Press(Key.Enter, ctrl: true);
        Check(Car(6).StopSchedule == null && Car(6).Stops.SequenceEqual(service.Night) && Car(7).StandbySchedule == plans[6],
            "Returning to fixed stops affected another car");
        await Press(Key.Escape);
        PreviewSizing(_appliedSizing);
        await Layout();
        // Express cars may visit neighboring supported floors, even when
        // their original construction plan only provided express endpoints.
        Build(Session.BuildLargeBank(HighCapacityLift.ExpressLarge.Definition(3, 18, 0, 10, 1, [5])));
        OpenLiftManagement(3, 1);
        await Layout();
        Activate(_lmStopsByTime);
        Activate(_lmFloors[6]);
        Activate(_lmStopTabs[StandbyPeriod.Night]);
        Activate(_lmAll);
        Check(!_lmApply.Disabled, "Consecutive express landings rejected " + _lmNotice.Text);
        Activate(_lmApply);
        Check(_lmCurrent.Stops.SequenceEqual([0, 5, 6, 10]) && _lmCurrent.StopSchedule?.Night.Length == 11,
            "Neighboring express stops missing from the lunch or night route");
        Activate(_lmAdd);
        Activate(_lmConfirm);
        Check(_lmCurrent.Slot == 2 && _lmCurrent.StopSchedule?.Night.Length == 11 &&
            _lmCurrent.StandbyFloor == null && _lmCurrent.StandbySchedule == null, "Copy express stop schedule");
        await Press(Key.Escape);
        saved = Session.Serialize();
        Check(GameSession.Deserialize(Catalog, _rules, _locations, saved).Serialize() == saved, "Save round trip");

        // Offer both modes for a complete shaft, then shrink the two rosters without renumbering.
        for (int i = 1; i < 8; i++) Build(Session.AddManagedCar(1, Car(1, 2).CarId));
        Build(Session.ConfigureCar(1, Car(6).CarId, service.Lunch, null, lunchExample, service,
            serviceSchedule: new(true, true, true, false)));
        OpenLiftManagement(1, Car(6).CarId);
        await Layout();
        saved = Session.Serialize();
        cash = World.CashMinor;
        await Click(_lmCopyShaft);
        Check(_lmDestChecks[0].HasFocus() && _lmMatching.ButtonPressed && !_lmOneToAll.ButtonPressed
            && _lmDestinations.SequenceEqual([(1, 2), (2, 1), (3, 1)]) && _lmDestChecks[0].Text.Contains("Bay")
            && _lmCopyGroups.Values.All(b => b.ButtonPressed) && _lmShaftPreview.Success &&
            _lmConfirm.Text == "Copy to 8 cars", "Matching shafts " + _lmNotice.Text);
        await Capture("-shaft");
        Activate(_lmDestChecks[1]);
        Activate(_lmDestChecks[0]);
        Activate(_lmDestStatus[1]);
        Check(_lmConfirm.Disabled && _lmNotice.Text.Contains("Car 1") && _lmNotice.Text.Contains("Morning"),
            "Incompatible destination " + _lmNotice.Text);
        await Press(Key.Enter, ctrl: true);
        Check(_lmCopyReview.Visible && Session.Serialize() == saved, "Incompatible destination was applied");
        Activate(_lmCopyGroups["stops"]);
        Activate(_lmCopyGroups["standby"]);
        Check(_lmShaftPreview.Success && _lmConfirm.Text == "Copy to 1 car", "Hours-only copy to another bank");
        await Press(Key.Escape);
        Check(_lmCopyShaft.HasFocus() && Session.Serialize() == saved, "Cancel destination picker");
        Activate(_lmCopyShaft);
        Activate(_lmOneToAll);
        Check(_lmShaftPreview.Coverage.Last().Cars == 0 && _lmCopyCoverage[StandbyPeriod.Night].Text.Contains("No service")
            && _lmCopyCoverage[StandbyPeriod.Night].AccessibilityDescription.Contains("Lost floors")
            && !_lmConfirm.Disabled, "Car 6 to all closure and lost floor hint");
        await Capture("-shaft-template");
        Activate(_lmMatching);
        await Click(_lmConfirm);
        Check(!_lmCopyReview.Visible && _lmBankId == 1 && _lmShaftId == 1 && _lmCurrent.CarId == Car(6).CarId
            && _lmNotice.Text.Contains("8 cars") && Session.Tick == lunchTick && World.CashMinor == cash
            && Enumerable.Range(1, 8).All(i => Car(i, 2).Stops.SequenceEqual(Car(i).Stops)
                && Car(i, 2).StandbySchedule == Car(i).StandbySchedule && Car(i, 2).ServiceSchedule == Car(i).ServiceSchedule),
            "Wrong destination or source changed " + _lmNotice.Text);
        await Press(Key.Escape);
        Session = GameSession.Deserialize(Catalog, _rules, _locations, saved);
        foreach (var slot in new[] { 2, 4, 5, 7, 8 }) Build(Session.RemoveManagedCar(1, Car(slot).CarId));
        foreach (var slot in new[] { 4, 5, 6, 7 }) Build(Session.RemoveManagedCar(1, Car(slot, 2).CarId));
        ResetSessionView();
        _runner.SetSpeed(0);
        OpenLiftManagement(1, Car(6).CarId);
        await Layout();
        Activate(_lmCopyShaft);
        Check(_lmShaftPreview.RecipientSlots.SequenceEqual([1, 3]) && _lmShaftPreview.KeptSlots.SequenceEqual([2, 8])
            && _lmShaftPreview.UnmatchedSlots.SequenceEqual([6]) && _lmConfirm.Text == "Copy to 2 cars", "Sparse match");
        await Capture("-shaft-sparse");
        saved = Session.Serialize();
        Activate(_lmCancel);
        await Press(Key.Escape);
        Check(Session.Serialize() == saved, "Sparse cancellation");
        PreviewSizing(new InterfaceChoice(175, 130));
        await Layout();
        OpenLiftManagement(1, Car(6).CarId);
        await Layout();
        Activate(_lmCopyShaft);
        await Layout();
        foreach (var button in new Button[] { _lmDestChecks[0], _lmDestStatus[0], _lmDestAll, _lmDestClear, _lmMatching, _lmOneToAll, _lmCopyGroups["stops"],
            _lmCopyGroups["standby"], _lmCopyGroups["service"], _lmConfirm })
        {
            if (button != _lmDestChecks[0]) await Press(Key.Tab);
            Check(button.HasFocus() && (button == _lmConfirm || _lmScroll.GetGlobalRect().Encloses(button.GetGlobalRect())),
                "Scaled destination focus " + button.Text + " at " + button.GetGlobalRect() + " in " + _lmScroll.GetGlobalRect());
            if (button == _lmOneToAll) await Press(Key.Enter);
        }
        Check(_lmConfirm.Text == "Copy to 4 cars" && _lmShaftPreview.RecipientSlots.SequenceEqual([1, 2, 3, 8]), "Template across gaps");
        await Press(Key.Enter, ctrl: true);
        Check(_lmCurrent.CarId == Car(6).CarId && new[] { 1, 2, 3, 8 }.All(i =>
            Car(i, 2).StopSchedule!.Evening.SequenceEqual(service.Evening) && Car(i, 2).ServiceSchedule?.Night == false),
            "Scaled template confirmation");
        await Press(Key.Escape);
        PreviewSizing(_appliedSizing);
        saved = Session.Serialize();
        Check(GameSession.Deserialize(Catalog, _rules, _locations, saved).Serialize() == saved, "Copied shaft save round trip");

        await CheckMultiShaftReview();

        async Task CheckMultiShaftReview()
        {
            // A full-size destination list with three compatible fleets (8 + 6 + 4)
            // and a shorter shaft that only accepts their operating hours.
            Session = new GameSession(Catalog, _rules, _locations, sandbox: true);
            ResetSessionView();
            _runner.SetSpeed(0);
            Session.Advance(12 * 3600 + 30 * 60 - Session.ClockOriginSeconds);
            Build(Session.BuildRoom("lobby", 0, 0));
            for (int f = 1; f <= 27; f++) Build(World.BuildFloor(f));
            Build(Session.BuildLargeBank(HighCapacityLift.Large.Definition(1, 10, 0, 27, 2, [], 8)));
            Build(Session.BuildLargeBank(HighCapacityLift.Large.Definition(2, 16, 0, 27, 1, [], 6)));
            Build(Session.BuildLargeBank(HighCapacityLift.Large.Definition(3, 22, 0, 27, 1, [], 4)));
            Build(Session.BuildLargeBank(HighCapacityLift.ExpressLarge.Definition(4, 28, 0, 10, 1, [5])));
            Build(Session.BuildLargeBank(HighCapacityLift.Large.Definition(5, 34, 0, 27, 4, [])));
            Build(Session.BuildLargeBank(HighCapacityLift.ExpressLarge.Definition(6, 50, 0, 14, 4, [7])));
            for (int i = 1; i <= 8; i++)
                Build(Session.ConfigureCar(1, Car(i).CarId, routes[i - 1], null, plans[i - 1]));
            Build(Session.ConfigureCar(1, Car(6).CarId, service.Lunch, null, lunchExample, service,
                serviceSchedule: new(true, true, true, false)));
            ResetSessionView();
            _runner.SetSpeed(0);
            FramePlacement(14, 6);
            ShowBuildCategory("Transport");
            OpenLiftManagement(1, Car(6).CarId);
            await Layout();
            string multiStart = Session.Serialize();
            long multiCash = World.CashMinor, multiTick = Session.Tick;
            await Click(_lmCopyShaft);
            Check(_lmDestinations.Count == 12 && _lmDestChecks[0].ButtonPressed && _lmSelectedDestinations.Count == 1
                && _lmDestStatus[3].Text.Contains("Conflict") && !_lmConfirm.Disabled, "Default destination or conflict");
            await Click(_lmDestChecks[1]);
            await Click(_lmDestChecks[2]);
            Check(_lmMultiPreview.Success && _lmMultiPreview.RecipientCount == 18 && _lmDestCount.Text.Contains("18")
                && _lmConfirm.Text == "Copy to 3 shafts", "Matching 8, 6 and 4 " + _lmNotice.Text);
            await Capture("-multi");
            await Click(_lmDestStatus[3]);
            Check(!_lmDestChecks[3].ButtonPressed && _lmDestIndex == 3 && !_lmShaftPreview.Success &&
                !_lmConfirm.Disabled && _lmSelectedDestinations.Count == 3, "Inspecting a conflict changed recipients");
            Activate(_lmDestChecks[3]);
            Check(_lmConfirm.Disabled && _lmNotice.Text.Contains("Car 1") && _lmNotice.Text.Contains("Morning"),
                "The incompatible fourth destination did not block the batch " + _lmNotice.Text);
            await Capture("-multi-conflict");
            await Press(Key.Enter, ctrl: true);
            Check(_lmSelectedDestinations.Count == 4 && Session.Serialize() == multiStart, "A rejected copy wrote earlier changes");
            Activate(_lmDestChecks[3]);
            Activate(_lmOneToAll);
            Activate(_lmDestStatus[2]);
            Check(!_lmConfirm.Disabled && _lmMultiPreview.RecipientCount == 18 && _lmShaftPreview.RecipientSlots.Length == 4
                && _lmShaftPreview.Coverage.Last().Cars == 0, "Template with no matching Car 6");
            await Capture("-multi-template");
            Activate(_lmCopyGroups["stops"]);
            Check(!_lmConfirm.Disabled, "The original standby floors should be compatible.");
            // Change one receiving car after preview. Confirmation must rebuild the plan.
            Build(Session.ConfigureCar(3, 1, [0, 1], null));
            string stale = Session.Serialize();
            Activate(_lmConfirm);
            Check(_lmCopyReview.Visible && _lmSelectedDestinations.Count == 3 && _lmConfirm.Disabled
                && Session.Serialize() == stale, "Failed submission must retain the selection and reject the entire batch");
            Activate(_lmCopyGroups["stops"]);
            await Press(Key.Enter, ctrl: true);
            Check(!_lmCopyReview.Visible && _lmBankId == 1 && _lmShaftId == 1 && _lmCurrent.Slot == 6
                && _lmNotice.Text.Contains("18") && Session.Tick == multiTick && World.CashMinor == multiCash
                && Session.Transport.Cars.Count(c => c.ServiceSchedule?.Night == false) == 19
                && Session.Transport.Cars.Where(c => c.BankId is 2 or 3 || c.BankId == 1 && c.ShaftId == 2)
                    .All(c => c.StopSchedule!.Night.SequenceEqual(service.Night) && c.StandbySchedule == lunchExample),
                "Retry failed to update only the selected 18 cars " + _lmNotice.Text);
            await Press(Key.Escape);
            Session = GameSession.Deserialize(Catalog, _rules, _locations, multiStart);
            ResetSessionView();
            _runner.SetSpeed(0);
            PreviewSizing(new InterfaceChoice(175, 130));
            await Layout();
            OpenLiftManagement(1, Car(6).CarId);
            await Layout();
            Activate(_lmCopyShaft);
            await Layout();
            await Press(Key.End);
            await Capture("-multi-end");
            Check(_lmDestChecks[^1].HasFocus() && _lmDestScroll.ScrollVertical > 0
                && _lmDestScroll.GetGlobalRect().Encloses(_lmDestChecks[^1].GetGlobalRect())
                && _lmScroll.GetGlobalRect().Encloses(_lmDestChecks[^1].GetGlobalRect()), $"Scaled last destination focus {_lmWindow.GuiGetFocusOwner()?.Name}, scroll {_lmDestScroll.ScrollVertical}, item {_lmDestChecks[^1].GetGlobalRect()}, list {_lmDestScroll.GetGlobalRect()}, view {_lmScroll.GetGlobalRect()}");
            await Click(_lmDestChecks[^1]);
            Check(_lmSelectedDestinations.Count == 2 && _lmConfirm.Disabled, $"Pointer selection at the end of the list. Selected {string.Join(", ", _lmSelectedDestinations)}, inspected {_lmDestIndex}");
            await Press(Key.Right);
            await Press(Key.Enter);
            Check(_lmDestIndex == 11 && _lmSelectedDestinations.Count == 2, "Keyboard forecast at the end of the list");
            Activate(_lmDestClear);
            Check(_lmConfirm.Disabled && _lmSelectedDestinations.Count == 0, "Empty selection should block confirmation");
            Activate(_lmDestAll);
            Check(_lmSelectedDestinations.Count == 12 && _lmConfirm.Disabled, "All destinations include conflicts");
            Activate(_lmCopyGroups["stops"]);
            Activate(_lmCopyGroups["standby"]);
            Check(!_lmConfirm.Disabled && _lmConfirm.Text == "Copy to 12 shafts", "Hours only across heights");
            Activate(_lmCopyGroups["service"]);
            Check(_lmConfirm.Disabled, "An empty group selection must block all destinations");
            await Press(Key.Escape);
            Check(_lmCopyShaft.HasFocus() && Session.Serialize() == multiStart, "Cancel altered the tower");
            await Press(Key.Escape);
            PreviewSizing(_appliedSizing);
        }
    }
}
