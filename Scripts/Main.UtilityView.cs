using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private static readonly string[] UtilityStates = ["Served", "Constrained", "Disconnected", "Offline"];
    private readonly Dictionary<string, Button> _utilityViewTabs = [], _utilityCounts = [];
    private readonly Dictionary<string, int> _utilityTotals = [];
    private HBoxContainer _utilitySystemsRow = null!;
    private OptionButton _utilityViewPicker = null!;
    private Button _utilityBuild = null!, _utilityReport = null!;
    private Label _utilityViewTitle = null!;
    internal Control UtilityViewBar { get; private set; } = null!;
    internal Dictionary<long, UtilityMapReading> UtilityMap { get; private set; } = [];

    internal static string ShortUtilityState(string state) => state switch
    {
        "Served" => "OK", "Constrained" => "LOW", "Disconnected" => "CUT", _ => "OFF"
    };

    private Control BuildUtilityView()
    {
        var bar = Row(9);
        _utilityViewTitle = Heading("Service map", 17);
        bar.AddChild(_utilityViewTitle);
        _utilitySystemsRow = Row(3);
        bar.AddChild(_utilitySystemsRow);
        _utilityViewPicker = new OptionButton
        {
            Name = "UtilitySystem", AccessibilityName = "Utility system", FocusMode = FocusModeEnum.All,
            CustomMinimumSize = new(160, 38), SizeFlagsHorizontal = SizeFlags.ExpandFill
        };
        _utilityViewPicker.ItemSelected += index => ChooseUtilitySystem(UtilitySystems[index]);
        bar.AddChild(_utilityViewPicker);

        Button MapButton(string text, Action action, string hint)
        {
            var button = Button(text, action, hint);
            button.FocusMode = FocusModeEnum.All;
            button.AddThemeFontSizeOverride("font_size", 15);
            button.AddThemeConstantOverride("h_separation", 5);
            button.AddThemeStyleboxOverride("normal", PropertyStyle("10263e", "294762", 2, 8, 4));
            button.AddThemeStyleboxOverride("focus", PropertyStyle("00000000", "ffcf75", 2));
            return button;
        }

        foreach (string group in UtilitySystems)
        {
            string label = group == "All" ? "All systems" : group;
            _utilityViewPicker.AddItem(label);
            var tab = MapButton(label, () => ChooseUtilitySystem(group), group switch
            {
                "Power" => "Check electrical supply and backup power.",
                "Water" => "Check water flow and pressure by floor.",
                "Climate" => "Check fresh air, heating and cooling.",
                "Telecom" => "Check network access and local applications.",
                "Waste" => "Check collection and waste storage.",
                "Maintenance" => "Check room condition and outstanding work.",
                _ => "Show equipment and the first unmet need in each room."
            });
            tab.Name = group;
            tab.ToggleMode = true;
            tab.Icon = DistrictIcons.Utility(group, 20);
            var selected = PropertyStyle("1b4568", "77d5ff", 2, 8, 4);
            selected.BorderWidthBottom = 3;
            tab.AddThemeStyleboxOverride("pressed", selected);
            tab.AddThemeStyleboxOverride("hover_pressed", selected);
            _utilityViewTabs.Add(group, tab);
            _utilitySystemsRow.AddChild(tab);
        }
        bar.AddChild(Space());
        var legend = Row(4);
        foreach (string state in UtilityStates)
        {
            var button = MapButton(state, () => LocateUtilityState(state),
                $"{state} across the tower. Select to cycle through matching rooms.");
            button.Name = state;
            var ink = new Color(UtilityColor(state));
            button.AddThemeColorOverride("font_color", ink);
            button.AddThemeColorOverride("font_disabled_color", ink.Darkened(.23f));
            var style = PropertyStyle("0e243a", UtilityColor(state), 1, 8, 4);
            style.BorderWidthRight = style.BorderWidthBottom = style.BorderWidthTop = 0;
            style.BorderWidthLeft = 3;
            button.AddThemeStyleboxOverride("normal", style);
            button.AddThemeStyleboxOverride("disabled", PropertyStyle("0c1e32", "0c1e32", 1, 8, 4));
            _utilityCounts.Add(state, button);
            legend.AddChild(button);
        }
        bar.AddChild(legend);
        bar.AddChild(Space());
        _utilityBuild = MapButton("Build", BuildMappedUtility, "Open the Build catalogue for this system.");
        _utilityBuild.Icon = HudIcon("hammer", 20);
        _utilityBuild.AccessibilityName = "Build utilities";
        _utilityReport = MapButton("Report", () => OpenUtilityReport(UtilityOverlay),
            "Open Utilities in Analytics for this system.");
        _utilityReport.Icon = HudIcon("chart", 20, "78d7ff");
        _utilityReport.AccessibilityName = "Utilities report";
        bar.AddChild(_utilityBuild);
        bar.AddChild(_utilityReport);
        var close = MapButton("×", () => SelectView("None"), "Close the service map.");
        close.AccessibilityName = "Close Utilities view";
        close.CustomMinimumSize = new(38, 38);
        bar.AddChild(close);
        UtilityViewBar = Surface(bar, "0c1e32", 14, 6);
        UtilityViewBar.Name = "UtilityView";
        UtilityViewBar.Hide();
        UtilityViewBar.MouseFilter = MouseFilterEnum.Stop;
        UtilityViewBar.MouseForcePassScrollEvents = false;
        return UtilityViewBar;
    }

    private void FitUtilityView()
    {
        if (!UtilityViewBar.Visible) return;
        // Measure the actual labels, including the digits in a large tower.
        bool Fits() => UtilityViewBar.GetCombinedMinimumSize().X <= UiSize.X;
        void Labels(bool abbreviate, string gap)
        {
            foreach (var (state, button) in _utilityCounts)
                button.Text = (abbreviate ? ShortUtilityState(state) : state) + gap + _utilityTotals[state];
        }
        // A live count change must not close a system menu the player is using.
        bool picking = _utilityViewPicker.GetPopup().Visible;
        bool restoreFocus = _utilityViewPicker.HasFocus();
        _utilityViewTitle.Visible = _utilitySystemsRow.Visible = !picking;
        _utilityViewPicker.Visible = picking;
        _utilityBuild.Text = "Build";
        _utilityReport.Text = "Report";
        Labels(false, "  ");
        if (!Fits()) _utilityViewTitle.Hide();
        if (!Fits())
        {
            _utilitySystemsRow.Hide();
            _utilityViewPicker.Show();
        }
        if (!Fits()) _utilityBuild.Text = _utilityReport.Text = "";
        if (!Fits()) Labels(true, "  ");
        if (!Fits()) Labels(true, "\n");
        if (restoreFocus && !picking)
        {
            if (_utilityViewPicker.Visible) _utilityViewPicker.GrabFocus();
            else _utilityViewTabs[UtilityOverlay].GrabFocus();
        }
    }

    private void ChooseUtilitySystem(string group)
    {
        _preferredUtilityOverlay = UtilityOverlay = group;
        SaveUtilityFilters();
        if (_analyticsTab == "Utilities") _roomPage = 0;
        SelectView("Utilities");
        if (AnalyticsOpen) RenderAnalytics();
    }

    private void BuildMappedUtility()
    {
        CloseAnalytics();
        SetTool("select");
        ShowBuildCategory("Utilities", UtilityOverlay.ToLowerInvariant());
    }

    private void RefreshUtilityMap()
    {
        if (Overlay != "Utilities") return;
        UtilityMap = Session.ReadUtilityMap(UtilityOverlay);
        bool changed = false;
        foreach (var (state, button) in _utilityCounts)
        {
            int count = UtilityMap.Values.Count(reading => reading.State == state);
            if (_utilityTotals.TryGetValue(state, out int previous) && count == previous) continue;
            changed = true;
            _utilityTotals[state] = count;
            button.AccessibilityName = $"{state} rooms in tower, {count}";
            button.Disabled = count == 0;
        }
        if (changed) FitUtilityView();
    }

    private void SyncUtilityView()
    {
        bool active = Overlay == "Utilities";
        if (UtilityViewBar.Visible != active)
        {
            UtilityViewBar.Visible = active;
            _propertySummary.MoveChild(_utilityWarning, active ? 0 : _propertySignals.GetIndex());
            _utilityTotals.Clear();
            if (!active) UtilityMap.Clear();
        }
        foreach (var (group, tab) in _utilityViewTabs) tab.SetPressedNoSignal(group == UtilityOverlay);
        _utilityViewPicker.Select(Array.IndexOf(UtilitySystems, UtilityOverlay));
        RefreshUtilityMap();
        if (SelectedId is long id)
        {
            RefreshPropertyPanel(true);
            RefreshUtilityWarning(World.Rooms.FirstOrDefault(room => room.Id == id));
        }
        if (Managing) RefreshManage();
    }

    private void LocateUtilityState(string state)
    {
        var rooms = World.Rooms.Where(room => UtilityMap.TryGetValue(room.Id, out var reading) && reading.State == state)
            .OrderBy(room => room.Floor).ThenBy(room => room.X).Select(room => room.Id).ToArray();
        if (rooms.Length == 0) return;
        int next = (Array.FindIndex(rooms, id => id == SelectedId) + 1) % rooms.Length;
        CloseAnalytics();
        LocateRoom(rooms[next]);
    }
}
