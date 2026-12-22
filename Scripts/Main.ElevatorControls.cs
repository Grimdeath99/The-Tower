using Godot;

namespace VerticalDistrict.Game;

public partial class Main
{
    private VBoxContainer _elevatorControls = null!;
    private Button _showShaft = null!, _editExtent = null!;
    private ScrollContainer _landingScroll = null!;
    private GridContainer _landingGrid = null!;
    private readonly Dictionary<int, Button> _landingButtons = [];
    private readonly HashSet<int> _hiddenShafts = [];
    private int? _shownBank;

    internal bool ShowShaft(int id) => !_hiddenShafts.Contains(id)
        || ActiveTool is "extend-elevator" or "inspect-transport" or "remove-transport";

    private void BuildElevatorControls(VBoxContainer content)
    {
        _elevatorControls = Column(6);
        _elevatorControls.Visible = false;
        content.AddChild(_elevatorControls);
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
        _elevatorControls.AddChild(Wrap("Click a floor to change stops. × means skipped.", 14, PropertyMuted));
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
        _propertyTenant.Text = bank.TypeId switch { "express" => "Express elevator", "service" => "Service elevator", _ => "Local elevator" };
        _showShaft.Text = _hiddenShafts.Contains(id) ? "Show shaft" : "Hide shaft";
        var floors = bank.Landings!;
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
            var enabled = bank.Stops.Contains(floor);
            button.Text = (enabled ? "" : "× ") + FloorName(floor);
            DistrictHints.Set(button, (enabled ? "Skip " : "Enable ") + FloorName(floor) + $" on elevator #{id}");
            button.SetPressedNoSignal(enabled);
        }
    }

    private void ToggleStop(int id, int floor)
    {
        var bank = Session.Transport.Banks.FirstOrDefault(b => b.Definition.Id == id)?.Definition;
        if (SelectedBankId != id || bank?.Landings?.Contains(floor) != true) return;
        var stops = bank.Stops.ToHashSet();
        if (!stops.Add(floor)) stops.Remove(floor);
        var result = EditSession().Transport.ConfigureBank(bank with { Stops = stops.Order().ToArray() });
        Refresh();
        SetStatus(result.Success ? $"Elevator #{id} now {(stops.Contains(floor) ? "serves" : "skips")} {FloorName(floor)}." : result.Message);
    }
}
