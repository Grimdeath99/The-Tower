using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task UtilitySmoke()
    {
        bool capture = OS.GetCmdlineUserArgs().Contains("--utility-capture") && DisplayServer.GetName() != "headless";
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("Utilities · " + detail);
        }
        static CommandResult Build(CommandResult result)
        {
            Check(result.Success, result.Message);
            return result;
        }
        async Task Layout()
        {
            for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task ClickHud(Button button)
        {
            Check(button.IsVisibleInTree() && !button.Disabled, "Hidden or disabled " + button.Name);
            var point = button.GetGlobalRect().GetCenter();
            foreach (bool down in new[] { true, false })
                GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = point }, true);
            await Layout();
        }
        async Task Photo(string name, bool hover = false)
        {
            if (!capture) return;
            _statusPanel.Hide();
            await Layout();
            if (hover)
            {
                var point = Canvas.GetGlobalTransformWithCanvas() * Canvas.CellCenter(4, 21);
                GetViewport().PushInput(new InputEventMouseMotion { Position = point }, true);
            }
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            Check(image.SavePng($"res://artifacts/utility-{name}.png") == Error.Ok, "Capture " + name);
        }
        static void Press(Control control)
        {
            Check(control is Button { Disabled: false } && control.IsVisibleInTree(), "Inactive " + control.Name);
            control.EmitSignal(BaseButton.SignalName.Pressed);
        }
        Button Card(string id) => _roomList.GetNode<Button>(id);

        Session = new GameSession(Catalog, _rules, _locations, sandbox: true);
        Build(Session.BuildLobby(0, 0, 28, 1));
        for (int f = 1; f <= 36; f++) Build(Session.BuildFloorSpan(f, 0, 28));
        Build(Session.Transport.InstallBank(new(1, 23, 0, 36, [0, .. Enumerable.Range(18, 19)], TypeId: "express"), _rules.ElevatorCostMinor));
        Build(Session.BuildRoom("floor-network-cabinet", 10, 36));
        long hotel = Build(Session.BuildRoom("hotel-room", 2, 36)).EntityId!.Value;
        Build(Session.BuildRoom("hotel-room", 13, 36));
        Build(Session.BuildRoom("battery-bank", 0, 21));
        Build(Session.BuildRoom("utility-room", 11, 21));
        Build(Session.BuildRoom("telecom", 16, 21));
        // Keep the 21F pump and relocation bays free. Adjacent floors model
        // a staffed service core below a mixed-use district and hotel.
        void Floor(int floor, params string[] facilities)
        {
            int x = 0;
            foreach (var id in facilities)
            {
                Build(Session.BuildRoom(id, x, floor));
                x += Catalog.Get(id).Width;
            }
        }
        Floor(18, "studio", "studio", "studio", "studio", "studio");
        Floor(19, "cafe", "shop", "stationery", "cafe", "stationery");
        Floor(20, "standby-generator", "building-control-room", "spare-parts-store", "power", "fibre-exchange");
        Floor(22, "heat-pump-room", "ventilation-unit", "thermal-storage", "hvac", "leak-detection-station");
        Floor(23, "stationery", "shop", "cafe", "stationery", "cafe");
        Floor(24, "studio", "studio", "studio", "studio", "studio");
        for (int floor = 25; floor <= 35; floor++)
        {
            if (floor % 3 == 0) Floor(floor, "studio", "studio", "studio", "studio", "studio");
            else if (floor % 3 == 1) Floor(floor, "office", "office", "office");
            else Floor(floor, "shop", "cafe", "stationery", "stationery", "cafe");
        }
        Build(Session.BuildRoom("rooftop-solar-array", 16, 36));
        Session.Advance(60);
        ResetSessionView();
        _runner.SetSpeed(0);
        ShowSidebarHome(false);
        Canvas.ChangeZoom(1.22f / Canvas.Zoom);
        FramePlacement(12, 22);
        await Layout();
        var beforeView = Session.Serialize();
        var camera = Canvas.CellCenter(12, 22);
        await PointerClick(5, 23);
        long inspected = SelectedId ?? throw new InvalidOperationException("No selected shop");
        await ClickHud(_views["Utilities"]);
        Check(UtilityViewBar.Visible && _utilityViewTabs.Keys.SequenceEqual(UtilitySystems) &&
            _utilityViewTabs["All"].ButtonPressed, "Direct Utilities view");
        foreach (var group in UtilityCatalog.Groups)
        {
            await ClickHud(_utilityViewTabs[group]);
            var meter = Session.UtilityInfo(inspected, group)!;
            Check(UtilityOverlay == group && _utilityViewTabs[group].ButtonPressed && _utilityViewTabs.Values.Count(b => b.ButtonPressed) == 1
                && _utilityWarning.Visible && _utilityWarning.Text.Contains(meter.Flow) && _utilityWarning.Text.Contains(group)
                && RoomHint(Canvas.CellCenter(5, 23)).Contains(meter.Flow)
                && UtilityMap[inspected].State == meter.State, "Map, hover and inspector for " + group);
            foreach (var (state, button) in _utilityCounts)
            {
                int count = UtilityMap.Values.Count(value => value.State == state);
                Check(button.Text == $"{state}  {count}" && button.Disabled == (count == 0), group + " count for " + state);
            }
            if (group == "Water") await Photo("view");
        }
        Check(UtilityViewBar.GetCombinedMinimumSize().X <= UiSize.X && Canvas.CellCenter(12, 22) == camera &&
            SelectedId == inspected && !AnalyticsOpen, "View overflow or camera change");
        PreviewSizing(new(250, 150));
        await Layout();
        Check(_utilityViewPicker.IsVisibleInTree() && !_utilitySystemsRow.Visible &&
            UtilityViewBar.GetCombinedMinimumSize().X <= UiSize.X && _bottomBar.GetGlobalRect().End.Y <= GetViewportRect().End.Y + 1,
            $"Compact map {UtilityViewBar.GetCombinedMinimumSize()} in {UiSize}");
        _utilityViewPicker.EmitSignal(OptionButton.SignalName.ItemSelected, Array.IndexOf(UtilitySystems, "Water"));
        await Layout();
        Check(UtilityOverlay == "Water" && _utilityViewTabs["Water"].ButtonPressed, "Compact utility picker");
        await Photo("view-compact");
        foreach (var state in UtilityStates) _utilityTotals[state] = 12345;
        FitUtilityView();
        Check(UtilityViewBar.GetCombinedMinimumSize().X <= UiSize.X, "Large counts overflow the compact map");
        _hudViewPicker.EmitSignal(OptionButton.SignalName.ItemSelected, Array.IndexOf(_views.Keys.ToArray(), "None"));
        Check(!UtilityViewBar.Visible, "Leaving Utilities in compact mode");
        _hudViewPicker.EmitSignal(OptionButton.SignalName.ItemSelected, Array.IndexOf(_views.Keys.ToArray(), "Utilities"));
        Check(_utilityViewPicker.IsVisibleInTree() && _utilityViewPicker.Selected == Array.IndexOf(UtilitySystems, "Water"),
            "Reopening Utilities in compact mode");
        PreviewSizing(InterfaceChoice.Default);
        await Layout();
        await ClickHud(_utilityCounts["Constrained"]);
        long first = SelectedId!.Value;
        await ClickHud(_utilityCounts["Constrained"]);
        Check(SelectedId != first && UtilityMap[first].State == "Constrained" && UtilityMap[SelectedId!.Value].State == "Constrained",
            "Cycle through water shortages");
        await ClickHud(_utilityReport);
        Check(AnalyticsOpen && _analyticsTab == "Utilities" &&
            ((OptionButton)_analyticsControls["utility-system"]).Selected == Array.IndexOf(UtilitySystems, "Water"), "Map → report");
        await ClickHud(_utilityViewTabs["Climate"]);
        Check(((OptionButton)_analyticsControls["utility-system"]).Selected == Array.IndexOf(UtilitySystems, "Climate"), "Report synchronization");
        await ClickHud(_utilityBuild);
        Check(!AnalyticsOpen && _utilityFilter == "climate" && _preferredUtilityFilter == "all", "Map → Build");
        await ClickHud(_views["None"]);
        Check(!UtilityViewBar.Visible && Session.Serialize() == beforeView, "Closing map changed the tower");
        ClearEntitySelection();
        ShowSidebarHome(false);
        FramePlacement(12, 22);
        Refresh();
        await Layout();
        await ClickPlacementControl(_sidebarChoices["Utilities"].Row);
        await Layout();
        Check(_utilityTabBar.IsVisibleInTree() && _utilityTabs.Count == 8, "Missing Utilities filters");
        Check(_roomList.GetChildren().OfType<Button>().Count() == 38, "30 specialist rooms, six crew depots and two shared facilities");
        foreach (var unit in UtilityCatalog.All)
        {
            var art = Card(unit.Id).FindChild("Interior", true, false) as TextureRect;
            Check(art?.Texture.GetSize() == new Vector2(UtilityCatalog.BayPixels * unit.Width, UtilityCatalog.FloorPixels), "Native cutaway · " + unit.Id);
        }
        Check(Card("lift-machinery-room").AccessibilityName == "Lift Service Workshop", "Optional lift workshop label");
        await Photo("build");
        await ClickPlacementControl(_utilityTabs["operations"]);
        var crews = ServiceCatalog.Rooms.Where(s => s.IsOperations).ToArray();
        Check(_roomList.GetChildCount() == 6 && crews.All(s => _roomList.HasNode(s.Id)) &&
            !UtilitySystems.Contains("Operations"), "Crew catalogue or overlay");
        _preferredUtilityFilter = "all";
        LoadUtilityFilters();
        Check(_preferredUtilityFilter == "operations", "Saved crew filter");
        foreach (var system in UtilityCatalog.Groups)
        {
            await ClickPlacementControl(_utilityTabs[system.ToLowerInvariant()]);
            var cards = _roomList.GetChildren().OfType<Button>().Select(b => b.Name.ToString()).ToArray();
            Check(cards.Count(UtilityCatalog.IsRoom) == 5 && cards.All(id => UtilityGroup(id) == system), system + " filter");
        }
        await ClickPlacementControl(_utilityTabs["climate"]);
        _search.Text = "HVAC";
        RefreshRoomList();
        Check(_roomList.GetChildCount() == 5, "HVAC search");
        _search.Clear();
        await ClickPlacementControl(_utilityTabs["telecom"]);
        await Layout();
        await ClickPlacementControl(Card("floor-network-cabinet"));
        Check(ActiveTool == "room" && ActiveDefinition == "floor-network-cabinet", "Two-bay tool");
        var saved = Session.Serialize();
        long cash = World.CashMinor;
        await PointerMove(8, 21);
        Check(PreviewAt(8, 21) is { Success: true, CostMinor: 85_000 }, "Two-bay quote");
        SetTool("select");
        Check(Session.Serialize() == saved, "Preview or cancel changed the tower");
        await ClickPlacementControl(Card("floor-network-cabinet"));
        await PointerClick(8, 21);
        Check(RoomAt(9, 21)?.DefinitionId == "floor-network-cabinet" && World.CashMinor == cash - 85_000 &&
            !PreviewAt(9, 21).Success && CanUndoRoom, "Footprint, cost or undo");
        Press(_leisureUndo);
        Check(Session.Serialize() == saved, "Undo lost funds, reserves or history");

        FramePlacement(10, 36);
        await PointerClick(2, 36);
        Check(SelectedId == hotel && _utilityWarning.Visible && _utilityWarning.Text.Contains("Pressure"),
            "Hotel diagnosis · " + _utilityWarning.Text);
        await ClickPlacementControl(_utilityWarning);
        Check(AnalyticsOpen && _analyticsTab == "Utilities" && Overlay == "Utilities" &&
            _utilityViewTabs["Water"].ButtonPressed && _preferredUtilityOverlay == "Climate", "Warning → Utilities");
        foreach (var group in new[] { "Power", "Water" })
        {
            var picker = (OptionButton)_analyticsControls["utility-system"];
            picker.EmitSignal(OptionButton.SignalName.ItemSelected, Array.IndexOf(UtilitySystems, group));
            Check(UtilityOverlay == group && _utilityViewTabs[group].ButtonPressed, group + " overlay");
        }
        Check(_analyticsControls.ContainsKey("suggestion-" + hotel), "Missing pressure remedy");
        await Photo("analytics");
        Press(_analyticsControls["trace-" + hotel]);
        Check(!AnalyticsOpen && SelectedId == hotel && UtilityOverlay == "Water", "Trace → hotel");
        await ClickPlacementControl(_utilityWarning);
        Press(_analyticsControls["suggestion-" + hotel]);
        await Layout();
        Check(!AnalyticsOpen && Card("pressure-booster").IsVisibleInTree(), "Remedy → catalogue");
        await ClickPlacementControl(Card("pressure-booster"));
        Check(ActiveDefinition == "pressure-booster" && ActiveTool == "room", "Booster tool");
        Canvas.ChangeZoom(Math.Clamp((Canvas.Size.Y - 150) / (17 * 64), .32f, 1f) / Canvas.Zoom);
        Canvas.Pan(new Vector2(Canvas.Size.X * .46f, Canvas.Size.Y * .49f - 43) - Canvas.CellCenter(11, 28));
        await PointerMove(4, 21);
        var forecast = Session.ForecastUtility(ActiveDefinition, 4, 21);
        Check(forecast.Draw == 5 && forecast.Floors.Contains(36) && forecast.Consumers.Contains(hotel) &&
            Session.Serialize() == saved, "Pressure projection · " + forecast.Message);
        await Photo("forecast", true);
        await PointerClick(4, 21);
        Check(RoomAt(4, 21)?.DefinitionId == "pressure-booster", "Booster placement · " + _status.Text);
        long pump = RoomAt(4, 21)!.Id;
        SetTool("select");
        Session.Advance(60);
        Refresh();
        Check(Session.HasUtilities(hotel) && UtilityMap[hotel].State == "Served", "Commissioned booster did not supply the hotel");
        Canvas.ChangeZoom(1.45f / Canvas.Zoom);
        OpenSelectedFacility();
        await Layout();
        Check(Managing && _managePage == "Health" && _manageRoom == pump && _roomDetailTab == "Network",
            $"Expected Building Health · {_managePage} / {_roomDetailTab}");
        LocateManagedRoom(pump);
        Press(_manageControls["utility-priority-2"]);
        Check(Session.UtilityInfo(pump)?.Priority == 2, "Priority");
        await Photo("management");
        Press(_manageControls["utility-switch"]);
        Check(!Session.HasUtilities(hotel) && UtilityMap[hotel].State == "Constrained" && UtilityMap[pump].State == "Offline"
            && !_utilityCounts["Offline"].Disabled, "Shutdown on the paused service map");
        Press(_manageControls["utility-switch"]);
        Check(Session.HasUtilities(hotel) && UtilityMap[hotel].State == "Served" && UtilityMap[pump].State == "Served",
            "Reopen on the paused service map");
        Press(_manageControls["utility-report"]);
        Press(_analyticsControls["supply-Grid"]);
        Check(!Session.GridOnline, "Isolate grid");
        Press(_analyticsControls["supply-Grid"]);
        Check(Session.GridOnline, "Restore grid");
        CloseAnalytics();
        await Layout();
        saved = Session.Serialize();
        Press(_manageControls["utility-move"]);
        await Layout();
        FramePlacement(10, 21);
        Check(MovingUtility == pump && PreviewAt(7, 21).Success, "Relocation · " + PreviewAt(7, 21).Message);
        await PointerClick(7, 21);
        Check(RoomAt(4, 21) == null && RoomAt(7, 21)?.DefinitionId == "pressure-booster", "Move");
        Press(_leisureUndo);
        Check(Session.Serialize() == saved, "Relocation undo");
        _preferredUtilityFilter = "all";
        _preferredUtilityOverlay = "All";
        LoadUtilityFilters();
        Check(_preferredUtilityFilter == "telecom" && _preferredUtilityOverlay == "Water",
            "A shortcut or reload lost the selected filters");
        GD.Print("UTILITY_SMOKE_PASS: six tower views, compact picker, live counts, inspector, catalogue, saved filters, placement, undo, pressure forecast, shutdown, priority, outage and move.");
    }
}
