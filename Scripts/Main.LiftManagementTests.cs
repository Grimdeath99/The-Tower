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
            var pos = button.GetGlobalTransformWithCanvas() * (button.Size * .5f) + win.Position;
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

        DistrictInput.Apply("");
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
        Build(Session.Transport.InstallBank(new BankDefinition(2, 29, 0, 6, [0, 1, 2, 3, 4, 5, 6]), _rules.ElevatorCostMinor));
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
        Check(_lmCarId == 1 && _lmBankId == 2 && !_lmService.Visible && _lmRemove.Disabled, "Legacy bank controls");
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
        Check(_lmHold == null && _lmStandby.Selected == 0 && _lmCars[1].Disabled && _lmBanks.Disabled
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
        // All eight cars share exactly the same landing. Drawing and hit testing
        // must agree on each depth band, including the two edge bands.
        Canvas.ChangeZoom(2.4f / Canvas.Zoom);
        FramePlacement(11, 0);
        await Layout();
        await Capture("-bands");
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
            var center = Canvas.BankScreenPosition(1, id)!.Value;
            await DoubleClick(Canvas.GetGlobalTransformWithCanvas() * center);
            Check(LiftManagementOpen && _lmShaftId == 1 && _lmCarId == id, $"Map band {slot} selected {_lmCarId} at {center}");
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
        Check(!_lmAdd.Disabled && _lmCars.Count == 0 && _lmVacancy.IsVisibleInTree()
            && Session.Transport.ManagedCars.Count(c => c.BankId == 1) == 8, "Empty second shaft");
        await Press(Key.Escape);
        await DoubleClick(point);
        Check(LiftManagementOpen && _lmShaftId == 2 && _lmCars.Count == 0, "Empty shaft selection");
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
        var lunchExample = new StandbySchedule(0, 18, 24, null);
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
        StandbySchedule[] plans =
        [
            new(0, 3, 6, 0), new(0, 6, 12, null), new(0, 9, 12, 6), new(0, 12, 18, null),
            new(6, 15, 18, 12), lunchExample, new(12, 21, 24, null), new(18, 24, 27, 24)
        ];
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

        var service = new StopSchedule([0, 6, 12, 18, 24, 27], routes[5],
            [0, 12, 18, 21, 22, 23, 24, 25, 26, 27], [0, 12, 24, 27]);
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
    }
}
