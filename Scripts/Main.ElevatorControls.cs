using Godot;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private VBoxContainer _elevatorControls = null!;
    private Label _landingHint = null!;
    private Button _showShaft = null!, _editExtent = null!;
    private Button _maintainLift = null!, _findLiftCrew = null!;
    private Label _liftCondition = null!, _liftServiceInfo = null!;
    private ProgressBar _liftConditionBar = null!;
    private ScrollContainer _landingScroll = null!;
    private GridContainer _landingGrid = null!;
    private readonly Dictionary<int, Button> _landingButtons = [];
    private readonly HashSet<int> _hiddenShafts = [];
    private int? _shownBank;

    internal bool ShowShaft(int id) => !_hiddenShafts.Contains(id)
        || ActiveTool is "extend-elevator" or "inspect-transport" or "remove-transport" or "demolish";

    private void BuildElevatorControls(VBoxContainer content)
    {
        _elevatorControls = Column(6);
        _elevatorControls.Visible = false;
        content.AddChild(_elevatorControls);
        _elevatorControls.AddChild(PropertyButton("Elevator Management", "lift", () =>
            OpenLiftManagement(SelectedBankId, SelectedCarId)));
        BuildLiftMaintenance();
        var tools = new HBoxContainer();
        _showShaft = PropertyButton("Hide shaft", "layers", () =>
        {
            if (SelectedBankId is not { } id) return;
            if (!_hiddenShafts.Add(id)) _hiddenShafts.Remove(id);
            SetTool("select");
            Refresh();
        });
        _editExtent = PropertyButton("Edit extent", "edit", () => SetTool("extend-elevator"));
        tools.AddChild(_showShaft);
        tools.AddChild(_editExtent);
        _elevatorControls.AddChild(tools);
        _elevatorControls.AddChild(_landingHint = Wrap("Click a floor to change stops. × means skipped.", 14, PropertyMuted));
        _landingScroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            FollowFocus = true, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _landingGrid = new GridContainer { Columns = 5, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _landingGrid.AddThemeConstantOverride("h_separation", 4);
        _landingGrid.AddThemeConstantOverride("v_separation", 4);
        _landingScroll.AddChild(_landingGrid);
        _elevatorControls.AddChild(_landingScroll);
    }

    private void RefreshElevatorControls()
    {
        if (_hiddenShafts.Count > 0) _hiddenShafts.RemoveWhere(id => !Session.Transport.Banks.Any(b => b.Definition.Id == id));
        _elevatorControls.Visible = SelectedBankId.HasValue;
        if (SelectedBankId is not { } id) { _shownBank = null; return; }
        var bank = Session.Transport.Banks.Single(b => b.Definition.Id == id).Definition;
        RefreshLiftMaintenance(bank);
        var spec = HighCapacityLift.Find(bank.TypeId);
        bool individual = spec != null || Session.Transport.HasCustomStops(id);
        var selected = Session.Transport.Cars.FirstOrDefault(c => c.BankId == id && c.CarId == SelectedCarId);
        var period = selected?.StopSchedule == null ? "All day" : Session.Transport.ActiveStandbyPeriod.ToString();
        _landingHint.Text = spec != null ? $"Car {selected?.Slot} · {period} · Click a floor to change stops. × means skipped. F10 for schedules."
            : individual ? $"Car {selected?.Slot} · F10 for stops, standby and hours."
            : "Click to change bank stops. × means skipped. F10 for standby and hours.";
        _landingHint.Text += $"  ·  Machinery on {FloorName(bank.MachineryFloor)}";
        _propertyTenant.Text = spec?.Name ?? bank.TypeId switch { "express" => "Express elevator", "service" => "Service elevator", _ => "Local elevator" };
        _showShaft.Text = _hiddenShafts.Contains(id) ? "Show shaft" : "Hide shaft";
        var floors = individual && selected != null ? Session.Transport.AvailableCarLandings(id, selected.CarId) : bank.Landings!;
        if (id != _shownBank || !_landingButtons.Keys.SequenceEqual(floors))
        {
            _shownBank = id;
            Clear(_landingGrid);
            _landingButtons.Clear();
            foreach (var floor in floors)
            {
                var button = Button("", () => ToggleStop(id, floor));
                button.Name = "Landing" + FloorName(floor);
                button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                button.CustomMinimumSize = new Vector2(0, 34);
                button.AddThemeFontSizeOverride("font_size", 13);
                button.AddThemeStyleboxOverride("normal", PropertyStyle("172d45", "405775", 2, 1, 2));
                button.AddThemeStyleboxOverride("hover", PropertyStyle("285478", "74bbe6", 2, 1, 2));
                button.AddThemeStyleboxOverride("pressed", PropertyStyle("184438", "76d8b7", 2, 1, 2));
                button.AddThemeStyleboxOverride("hover_pressed", PropertyStyle("276357", "9bf8d3", 2, 1, 2));
                button.AddThemeColorOverride("font_pressed_color", new Color("adffda"));
                button.ToggleMode = true;
                _landingButtons.Add(floor, button);
                _landingGrid.AddChild(button);
            }
            _landingScroll.CustomMinimumSize = new Vector2(0, Math.Min(3, (floors.Length + 4) / 5) * 38);
            _landingScroll.ScrollVertical = 0;
            _propertyScroll.ScrollVertical = 0;
        }
        foreach (var (floor, button) in _landingButtons)
        {
            var enabled = (selected?.Stops ?? bank.Stops).Contains(floor);
            button.Text = (selected?.StandbyFloor == floor ? "S " : enabled ? "" : "× ") + FloorName(floor);
            button.Disabled = individual && (spec == null || selected == null);
            var target = spec == null ? $"elevator #{id}" : $"shaft {selected?.ShaftId}, car {selected?.Slot} · {period}";
            DistrictHints.Set(button, button.Disabled ? $"{FloorName(floor)} · {(enabled ? "Served" : "Bypassed")}"
                : (enabled ? "Skip " : "Enable ") + FloorName(floor) + " on " + target);
            button.SetPressedNoSignal(enabled);
        }
    }

    private void BuildLiftMaintenance()
    {
        var card = Column(6);
        _elevatorControls.AddChild(PropertyFrame(card, "10283d", "355774", 3, 10, 8));
        var header = Row(8);
        header.AddChild(PropertyIcon("wrench", 19, "7dd6ff"));
        var title = PropertyLabel("Maintenance", 21, PropertyInk, true);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        header.AddChild(title);
        _liftCondition = PropertyLabel("", 15, PropertyGreen);
        header.AddChild(_liftCondition);
        card.AddChild(header);
        _liftConditionBar = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new(0, 7),
            MouseFilter = MouseFilterEnum.Ignore, AccessibilityName = "Elevator condition" };
        _liftConditionBar.AddThemeStyleboxOverride("background", PropertyStyle("263f59", "263f59", 1));
        _liftConditionBar.AddThemeStyleboxOverride("fill", PropertyStyle("ffffff", "ffffff", 1));
        card.AddChild(_liftConditionBar);
        _liftServiceInfo = Wrap("", 14, PropertyMuted);
        card.AddChild(_liftServiceInfo);
        _maintainLift = PropertyButton("", "wrench", () =>
        {
            if (IsPlanning || SelectedBankId is not { } id || _maintainLift.Disabled) return;
            ApplyOperation(EditSession().RequestLiftService(id));
        });
        _maintainLift.Name = "MaintainElevator";
        card.AddChild(_maintainLift);
        _findLiftCrew = PropertyButton("Find Janitor Station", "service", () => FocusBuildEntry("Utilities", "service-room"));
        _findLiftCrew.Name = "FindLiftCrew";
        card.AddChild(_findLiftCrew);
    }

    private void RefreshLiftMaintenance(BankDefinition bank)
    {
        var state = Session.Transport.MaintenanceFor(bank.Id)!;
        int condition = 100 - state.Wear;
        Color tint = state.Faulted ? new("fa9991") : state.Wear >= LiftMaintenance.WarningWear ? new("ffcd81") : PropertyGreen;
        _liftCondition.Text = $"{condition}%";
        _liftCondition.AddThemeColorOverride("font_color", tint);
        _liftConditionBar.Value = condition;
        _liftConditionBar.Modulate = tint;
        bool pending = state.WorkRemaining > 0;
        int crew = pending ? Session.AvailableLiftCrew(bank) : 0;
        long price = Session.LiftServicePrice(state.Faulted);
        bool needsCrew = pending && crew == 0 && World.CashMinor >= price;
        _findLiftCrew.Visible = needsCrew && !IsPlanning;
        _maintainLift.Disabled = IsPlanning || pending || state.Wear == 0;
        _maintainLift.Text = pending ? (state.Faulted ? "Repair ordered" : "Maintenance ordered")
            : state.Wear == 0 ? "No maintenance needed" : $"Maintain elevator · {Money(price)}";
        string info;
        if (pending)
        {
            info = $"Priority · {state.WorkRemaining} worker-min left · {Money(price)} on completion.";
            if (needsCrew) info += $" Waiting for a crew with access to {FloorName(bank.MinFloor)}, bay {bank.X + 1}.";
            if (crew > 0) info += $" {crew} on elevator duty.";
            if (SimulationPaused) info += " Resume time to continue work.";
            if (World.CashMinor < price) info += " Insufficient cash for parts.";
        }
        else if (IsPlanning) info = "Finish your blueprint before ordering maintenance.";
        else if (state.Wear == 0) info = "Wear is limited to 1% per two game hours. Idle elevators stay in good condition.";
        else info = $"{LiftMaintenance.ServiceMinutes} worker-min · Priority over room work. Automatic at {100 - LiftMaintenance.WarningWear}% condition.";
        _liftServiceInfo.Text = info;
    }

    private void ToggleStop(int id, int floor)
    {
        var bank = Session.Transport.Banks.FirstOrDefault(b => b.Definition.Id == id)?.Definition;
        if (SelectedBankId != id || bank == null || !_landingButtons.TryGetValue(floor, out var button) || button.Disabled) return;
        var car = HighCapacityLift.IsLarge(bank.TypeId)
            ? Session.Transport.Cars.FirstOrDefault(c => c.BankId == id && c.CarId == SelectedCarId) : null;
        var stops = new SortedSet<int>(car?.Stops ?? bank.Stops);
        bool enable = stops.Add(floor);
        if (!enable) stops.Remove(floor);
        int[] route = [.. stops];
        var result = car == null ? EditSession().Transport.ConfigureBank(bank with { Stops = route })
            : EditSession().ConfigureCar(id, car.CarId, route, car.StandbySchedule == null ? car.StandbyFloor : null,
                car.StandbySchedule, car.StopSchedule?.WithStops(Session.Transport.ActiveStandbyPeriod, route));
        Refresh();
        var target = car == null ? $"Elevator #{id}" : $"Shaft {car.ShaftId}, car {car.Slot}";
        SetStatus(result.Success ? $"{target} now {(enable ? "serves" : "skips")} {FloorName(floor)}." : result.Message);
    }
}
