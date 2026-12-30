using Godot;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private DistrictShortcutWindow _activityWindow = null!;
    private bool ActivityOpen => _activityWindow?.Visible == true;
    private Label _activityTime = null!, _activityStatus = null!, _activityQueue = null!, _activityShaftCount = null!;
    private ScrollContainer _activityScroll = null!;
    private Button _activityClose = null!;
    private GridContainer _activityCards = null!, _activityModes = null!, _activityPeriods = null!;
    private VBoxContainer _activityShaftList = null!;
    private readonly List<(Label Value, Label Detail)> _activityValues = [];
    private readonly List<Label> _activityModeValues = [];
    private readonly List<(Label Name, Label Detail, Label Totals, ProgressBar Bar)> _activityRows = [];
    private readonly Dictionary<(int Bank, int Shaft), ActivityShaftLine> _shaftLines = [];
    private sealed record ActivityShaftLine(GridContainer Grid, Label Title, Label Model, Label Cars,
        Label Riders, Label Queue, Label Power, Label Floors, Button Manage);
    private Task<TowerActivityReport>? _activityJob;
    private TowerActivityReport? _activityReport;
    private SimulationLane.Boundary _activityBoundary;
    private long _activityGeneration, _activityEpoch, _activitySubmitted;
    private double _activityDelay;
    private Control? _activityReturnFocus;

    private void OpenTowerActivity()
    {
        if (BlocksWorldInput || ActivityOpen) return;
        if (IsPlanning) { SetStatus("Finish the blueprint to view live tower activity."); return; }
        _activityReturnFocus = GetViewport().GuiGetFocusOwner();
        if (_activityWindow == null) BuildTowerActivity();
        _activityEpoch++;
        _activityReport = null;
        _activityTime.Text = "Reading tower…";
        _activityStatus.Text = "";
        SetActivityPage(false);
        _activityScroll.Hide();
        _activityScroll.ScrollVertical = 0;
        _activityWindow!.PopupCentered();
        _activityClose.GrabFocus();
        _activityDelay = 0;
        TickTowerActivity(0);
    }

    private void TickTowerActivity(double elapsed)
    {
        // Closing and reopening invalidates a request without scheduling a
        // second one until the first has drained, including during CPU resizes.
        if (_activityJob is { IsCompleted: true } ready)
        {
            _activityJob = null;
            if (ready.IsFaulted)
            {
                GD.PushWarning("Tower Activity refresh failed. " + ready.Exception!.GetBaseException().Message);
                _activityStatus.Text = "Retrying…";
            }
            else if (ready.IsCompletedSuccessfully && ActivityOpen && _activitySubmitted == _activityEpoch &&
                _simulation.Generation == _activityGeneration && _simulation.LastCommand == _activityBoundary &&
                ready.Result.Tick <= Session.Tick && ready.Result.Day == Session.Day &&
                ready.Result.Period == Session.Transport.ActiveStandbyPeriod &&
                (_activityReport == null || ready.Result.Tick >= _activityReport.Tick))
            {
                _activityReport = ready.Result;
                PublishTowerActivity(ready.Result);
            }
            else _activityDelay = 0;
        }
        if (!ActivityOpen) return;
        _activityStatus.Text = SimulationPaused ? "PAUSED" : "LIVE";
        _activityDelay -= elapsed;
        if (_activityJob != null || _activityDelay > 0) return;
        if (_activityReport?.Tick == Session.Tick && _activityBoundary == _simulation.LastCommand &&
            _activityGeneration == _simulation.Generation) return;
        _activitySubmitted = _activityEpoch;
        _activityGeneration = _simulation.Generation;
        _activityBoundary = _simulation.LastCommand;
        _activityDelay = .45;
        var snapshot = Session.ForkForSimulation();
        bool includeRooms = _activityRoomMode;
        _activityJob = _workers.Submit(() => snapshot.TowerActivity(includeRooms));
    }

    private void ManageActivityShaft(int bank, int shaft)
    {
        if (!ActivityOpen || _simulation.Generation != _activityGeneration) return;
        if (!Session.Transport.Banks.Any(b => b.Definition.Id == bank &&
            Session.Transport.PhysicalShafts(b.Definition).Any(s => s.Id == shaft))) return;
        int handle = Session.Transport.ManagedCars.Where(c => c.BankId == bank && c.ShaftId == shaft)
            .MinBy(c => c.Slot)?.CarId ?? shaft;
        _activityReturnFocus = null;
        _activityWindow.Hide();
        OpenLiftManagement(bank, handle, shaft);
    }

    private bool ActivityShortcut(InputEventKey key)
    {
        if (key.AltPressed || !ActivityOpen) return false;
        if (key.Keycode == Key.Escape || DistrictInput.Match(key, false) == "tower_activity")
        {
            if (!key.Echo) _activityWindow.Hide();
            return true;
        }
        if (key.Keycode is Key.Pagedown or Key.Pageup or Key.Home or Key.End)
        {
            int step = (int)(_activityScroll.Size.Y * .8);
            _activityScroll.ScrollVertical = key.Keycode switch
            {
                Key.Home => 0, Key.End => (int)_activityScroll.GetVScrollBar().MaxValue,
                Key.Pagedown => _activityScroll.ScrollVertical + step,
                _ => _activityScroll.ScrollVertical - step
            };
            return true;
        }
        return false;
    }

    private void BuildTowerActivity()
    {
        _activityWindow = new DistrictShortcutWindow
        {
            Name = "TowerActivity", Title = "Tower Activity", Borderless = true,
            Exclusive = true, Transient = true, Visible = false, Theme = Theme, Size = new(1150, 812),
            OnShortcut = ActivityShortcut
        };
        var veil = new ColorRect { Color = new("010a1890"), Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(veil);
        veil.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_activityWindow);
        _managementWindows.Add(_activityWindow);
        _activityWindow.CloseRequested += _activityWindow.Hide;
        _activityWindow.SizeChanged += FitTowerActivity;
        _activityWindow.VisibilityChanged += () =>
        {
            veil.Visible = ActivityOpen;
            if (ActivityOpen) FitTowerActivity();
            else
            {
                _activityEpoch++;
                var focus = _activityReturnFocus;
                _activityReturnFocus = null;
                if (focus != null && IsInstanceValid(focus) && focus.IsVisibleInTree()) focus.GrabFocus();
            }
        };
        var root = Column(12);
        var shell = Surface(root, "091928", 16, 14);
        _activityWindow.AddChild(shell);
        shell.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var header = Row(12);
        root.AddChild(header);
        header.AddChild(Glyph("chart", 30, "61e1ff"));
        header.AddChild(Heading("Tower Activity", 28));
        header.AddChild(Space());
        header.AddChild(_activityStatus = Text("", 15, new Color("76e9b0")));
        header.AddChild(_activityTime = Text("", 17, Ink));
        _activityClose = FleetButton("CloseActivity", "Close  ·  Esc", _activityWindow.Hide);
        _activityClose.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        _activityClose.AutowrapMode = TextServer.AutowrapMode.Off;
        _activitySwitch = FleetButton("ActivityView", "Rooms", () => SetActivityPage(!_activityRoomMode));
        _activitySwitch.AutowrapMode = TextServer.AutowrapMode.Off;
        _activitySwitch.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        header.AddChild(_activitySwitch);
        header.AddChild(_activityClose);

        _activityScroll = FleetScroll();
        root.AddChild(_activityScroll);
        var body = Column(12);
        body.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var pages = Column(0);
        pages.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _activityScroll.AddChild(pages);
        pages.AddChild(body);
        _activityOverview = body;
        BuildRoomActivityPage(pages);

        static GridContainer Grid(int columns)
        {
            var grid = new GridContainer { Columns = columns };
            grid.AddThemeConstantOverride("h_separation", 9);
            grid.AddThemeConstantOverride("v_separation", 9);
            return grid;
        }

        body.AddChild(_activityCards = Grid(4));
        foreach (var (title, icon, tone) in new[]
        {
            ("People inside", "people", "87c8ff"), ("In rooms", "office", "71e3fa"),
            ("Shop & café sales", "cash", "84eabb"), ("Net operating income", "chart", "f7c96a")
        })
        {
            var card = Column(4);
            var heading = Row(8);
            heading.AddChild(Glyph(icon, 19, tone));
            heading.AddChild(Text(title, 16, new Color(tone)));
            card.AddChild(heading);
            var value = Heading("—", 26);
            value.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            var detail = Wrap("", 14, Muted);
            card.AddChild(value);
            card.AddChild(detail);
            _activityValues.Add((value, detail));
            var tile = Surface(card, "112b42", 12, 9);
            tile.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            _activityCards.AddChild(tile);
        }

        var movement = Row(12);
        movement.AddChild(Heading("On the move", 19));
        movement.AddChild(_activityQueue = Wrap("", 15, Accent));
        _activityQueue.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _activityQueue.HorizontalAlignment = HorizontalAlignment.Right;
        body.AddChild(movement);
        body.AddChild(_activityModes = Grid(6));
        foreach (var caption in new[] { "Walking", "Stairs", "Escalators", "In lifts", "Waiting", "Disconnected" })
        {
            var pair = Row(6);
            pair.AddChild(Text(caption, 14, Muted));
            pair.AddChild(Space());
            var value = Heading("0", 18);
            _activityModeValues.Add(value);
            pair.AddChild(value);
            var tile = Surface(pair, "0e2338", 10, 7);
            tile.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            _activityModes.AddChild(tile);
        }

        body.AddChild(Heading("Today’s journeys", 19));
        body.AddChild(_activityPeriods = Grid(4));
        string[] names = ["Morning   06–11", "Lunch   11–15", "Evening   15–21", "Night   21–06"];
        foreach (var name in names)
        {
            var col = Column(5);
            var title = Text(name, 16, Muted);
            var bar = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new(0, 5) };
            bar.AddThemeStyleboxOverride("background", Box("213f5a", "213f5a", 0));
            bar.AddThemeStyleboxOverride("fill", Box("61ccfc", "61ccfc", 0));
            var totals = Wrap("", 16, Ink);
            var detail = Wrap("", 14, Muted);
            col.AddChild(title);
            col.AddChild(bar);
            col.AddChild(totals);
            col.AddChild(detail);
            _activityRows.Add((title, detail, totals, bar));
            var frame = Surface(col, "102338", 11, 9);
            frame.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            _activityPeriods.AddChild(frame);
        }
        var section = Row(10);
        section.AddChild(Glyph("lift", 21, "75d2ff"));
        section.AddChild(Heading("Elevator shafts", 20));
        section.AddChild(Space());
        section.AddChild(_activityShaftCount = Text("", 14, Muted));
        body.AddChild(section);
        body.AddChild(_activityShaftList = Column(6));
        body.AddChild(Wrap("Trips count completed journeys. Bars compare completions across periods. Wait times are measured at boarding. Manage opens Elevator Management and pauses the tower.", 14, Muted));
    }

    private void FitTowerActivity()
    {
        if (_activityShaftList == null || !ActivityOpen) return;
        float width = _activityWindow.Size.X / (_activityWindow.ContentScaleFactor * UiTextFactor);
        _activityTime.Visible = width >= 690;
        _activityStatus.Visible = width >= 560;
        _activityClose.Text = width < 760 ? "Close" : "Close  ·  Esc";
        _activityCards.Columns = _activityPeriods.Columns = width >= 950 ? 4 : width >= 516 ? 2 : 1;
        _activityModes.Columns = width >= 1000 ? 6 : width >= 600 ? 3 : width >= 435 ? 2 : 1;
        foreach (var row in _shaftLines.Values)
            row.Grid.Columns = width >= 920 ? 6 : width >= 520 ? 3 : 2;
    }

    private ActivityShaftLine AddActivityShaft(ShaftActivity item)
    {
        var grid = new GridContainer { Columns = 6 };
        grid.AddThemeConstantOverride("h_separation", 13);
        grid.AddThemeConstantOverride("v_separation", 7);
        var title = Text($"Bank {item.BankId}   ·   Shaft {item.ShaftId}", 16, Accent);
        var model = Wrap("", 14, Muted);
        void Pair(Label upper, Label lower, float weight = 1)
        {
            var col = Column(2);
            col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            col.SizeFlagsStretchRatio = weight;
            col.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            col.AddChild(upper);
            col.AddChild(lower);
            grid.AddChild(col);
        }
        Pair(title, model, 1.4f);
        var cars = Wrap("", 16, Ink);
        var riders = Wrap("", 14, Muted);
        Pair(cars, riders, 1.1f);
        var queue = Wrap("", 16, Ink);
        Pair(Text("Queue  /  oldest", 14, Muted), queue);
        var power = Wrap("", 16, Ink);
        Pair(Text("Demand", 14, Muted), power, .8f);
        var floors = Wrap("", 16, Ink);
        Pair(Text("Floors served", 14, Muted), floors, 1.5f);
        var manage = FleetButton($"Manage{item.BankId}Shaft{item.ShaftId}", "Manage",
            () => ManageActivityShaft(item.BankId, item.ShaftId), true);
        manage.AccessibilityName = $"Manage Bank {item.BankId}, Shaft {item.ShaftId}";
        manage.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        manage.SizeFlagsStretchRatio = .8f;
        grid.AddChild(manage);
        _activityShaftList.AddChild(Surface(grid, "102338", 11, 8));
        return new(grid, title, model, cars, riders, queue, power, floors, manage);
    }

    private static string ActivityDuration(long seconds) => seconds < 60 ? $"{seconds}s"
        : seconds < 3600 ? $"{seconds / 60}m {seconds % 60:00}s" : $"{seconds / 3600}h {seconds / 60 % 60:00}m";

    private void PublishTowerActivity(TowerActivityReport data)
    {
        _activityTime.Text = $"Day {data.Day}   ·   {data.Time}   ·   {data.Period}";
        void Stat(int i, string main, string caption)
        {
            _activityValues[i].Value.Text = main;
            _activityValues[i].Detail.Text = caption;
        }
        Stat(0, $"{data.People:N0}", $"{data.Registered:N0} registered");
        Stat(1, $"{data.Present:N0}", $"{data.OccupiedRooms} / {data.TotalRooms} rooms   ·   {data.BusyRooms} busy");
        Stat(2, FinanceMoney(data.SalesMinor), $"{data.Sales:N0} purchases today");
        Stat(3, FinanceMoney(data.NetMinor), "Today   ·   after expenses");
        var warn = new Color("ffc477");
        _activityValues[3].Value.AddThemeColorOverride("font_color", data.NetMinor < 0 ? new Color("ff9387") : Ink);
        var travel = data.Travel;
        _activityQueue.Text = travel.Waiting == 0 ? "No one waiting" :
            $"{travel.Waiting:N0} waiting   ·   Oldest call {ActivityDuration(travel.OldestSeconds)}";
        int[] counts = [travel.Walking, travel.Stairs, travel.Escalators, travel.Riding, travel.Waiting, travel.Disconnected];
        for (int i = 0; i < counts.Length; i++)
        {
            _activityModeValues[i].Text = $"{counts[i]:N0}";
            _activityModeValues[i].AddThemeColorOverride("font_color", i >= 4 && counts[i] > 0 ? warn : Ink);
        }
        long peak = Math.Max(1, data.Periods.Max(p => p.Trips));
        for (int i = 0; i < data.Periods.Length; i++)
        {
            var row = _activityRows[i];
            var p = data.Periods[i];
            bool current = i == (int)data.Period;
            row.Name.AddThemeColorOverride("font_color", current ? new Color("81efc6") : Muted);
            row.Bar.Value = 100d * p.Trips / peak;
            row.Totals.Text = $"{p.Trips:N0} trips   ·   {p.Boardings:N0} boardings";
            string mean = p.MeanWait is double seconds ? $"{seconds:N1}s" : "—";
            row.Detail.Text = $"Avg wait {mean}   ·   Peak queue {p.PeakQueue:N0}\n{p.Transfers:N0} lift transfers";
        }
        _activityShaftCount.Text = $"{travel.Shafts.Length} installed";
        if (!_shaftLines.Keys.SequenceEqual(travel.Shafts.Select(s => (s.BankId, s.ShaftId))) ||
            _activityShaftList.GetChildCount() == 0)
        {
            Clear(_activityShaftList);
            _shaftLines.Clear();
            if (travel.Shafts.Length == 0)
                _activityShaftList.AddChild(Wrap("Build an elevator under Transport to see its service here.", 16, Muted));
            foreach (var shaft in travel.Shafts)
                _shaftLines[(shaft.BankId, shaft.ShaftId)] = AddActivityShaft(shaft);
            FitTowerActivity();
        }
        foreach (var s in travel.Shafts)
        {
            var row = _shaftLines[(s.BankId, s.ShaftId)];
            string model = s.TypeId switch
            {
                "express" => "Express", "service" => "Service", "local" => "Local",
                "freight" => "Freight", "deluxe" => "Deluxe",
                HighCapacityLift.ExpressLargeId => "Express large", HighCapacityLift.LargeId => "Large", _ => s.TypeId
            };
            row.Model.Text = $"Bay {s.X + 1}   ·   {model}";
            row.Cars.Text = $"{s.Operating} / {s.Installed} running";
            row.Cars.AddThemeColorOverride("font_color", s.Operating == 0 ? warn : new Color("81efc6"));
            row.Riders.Text = $"{s.Riders} / {s.Capacity} seats";
            row.Queue.Text = $"{s.Waiting:N0}   /   {(s.Waiting > 0 ? ActivityDuration(s.OldestSeconds) : "—")}";
            row.Queue.AddThemeColorOverride("font_color", s.Waiting > 0 ? warn : Ink);
            row.Power.Text = $"{s.Kilowatts} kW" + (s.UnpoweredKw > 0 ? $"\n{s.UnpoweredKw} kW unmet" : "");
            row.Power.AddThemeColorOverride("font_color", s.UnpoweredKw > 0 ? warn : Ink);
            row.Floors.Text = s.Floors.Length == 0 ? "No service" : FleetCopyFloors(s.Floors);
        }
        if (_activityRoomMode) DisplayRoomActivity(data.Rooms);
        _activityScroll.Show();
    }
}
