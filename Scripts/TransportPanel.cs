using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;
using System.Globalization;

namespace VerticalDistrict.Game;

/// <summary>Transport overview and construction. Installed banks are managed in Elevator Management.</summary>
public partial class TransportPanel : AcceptDialog
{
    public event Action<string>? Changed;
    public event Action<string, int?>? ConstructionRequested;
    public event Action<int>? ConfigureBankRequested;
    private GameSession? _session;
    private OptionButton _bank = null!, _connectorType = null!;
    private VBoxContainer _installed = null!;
    private Button _configure = null!;
    private SpinBox _x = null!, _min = null!, _max = null!, _travel = null!, _doors = null!;
    private Label _seats = null!;
    private SpinBox _stairFloor = null!, _stairX = null!;
    private LineEdit _stops = null!;
    private CheckBox _service = null!;
    private Label _status = null!, _metrics = null!, _carDetails = null!, _stairDetails = null!, _costs = null!, _accessInfo = null!;
    private Label _equipment = null!;
    private double _refreshElapsed;
    private bool _built;

    public override void _Ready()
    {
        Title = "Transport control";
        MinSize = new Vector2I(850, 620);
        Size = new Vector2I(920, 720);
        GetOkButton().Text = "Close";
        BuildInterface();
        _built = true;
    }

    internal void ForgetSession() => _session = null;
    internal void Publish(GameSession session)
    {
        if (_session != null) _session = session;
    }

    public void OpenFor(GameSession session)
    {
        _session = session;
        if (!_built) return;
        _x.MaxValue = _stairX.MaxValue = session.World.SiteWidth;
        _status.Text = "";
        _status.AddThemeColorOverride("font_color", new Color("8dabb7"));
        var game = GetParent() as Main;
        RefreshBanks(game?.SelectedBankId);
        LoadNewBank();
        if (game?.SelectedConnection is { } location && session.Transport.Stairs.FirstOrDefault(
                stair => stair.LowerFloor == location.Floor && stair.X == location.X) is { } flight)
        {
            _connectorType.Select(flight.Direction == 0 ? 0 : 1);
            _stairFloor.Value = flight.LowerFloor;
            _stairX.Value = flight.X + 1;
        }
        else
        {
            _stairFloor.Value = session.World.Floors.Max() == 0 && session.World.Floors.Min() < 0 ? -1 : 0;
            SuggestConnectionBay();
        }
        RefreshMetrics();
        PopupCentered(Size);
    }

    public override void _Process(double delta)
    {
        if (!Visible || _session == null || !_built) return;
        _refreshElapsed += delta;
        if (_refreshElapsed < .5) return;
        _refreshElapsed = 0;
        RefreshMetrics();
    }

    private void BuildInterface()
    {
        var margin = new MarginContainer();
        AddChild(margin);
        margin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        margin.OffsetLeft = 18; margin.OffsetTop = 12; margin.OffsetRight = -18; margin.OffsetBottom = -56;
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        margin.AddChild(scroll);
        var content = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        content.AddThemeConstantOverride("separation", 12);
        scroll.AddChild(content);
        _installed = new VBoxContainer();
        content.AddChild(_installed);
        _installed.AddChild(Label("INSTALLED BANKS", 18, "8ed9bd"));
        var selector = new HBoxContainer();
        _bank = new OptionButton { Name = "InstalledBank", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 36) };
        _bank.ItemSelected += _ => RefreshMetrics();
        selector.AddChild(_bank);
        _configure = ActionButton("Configure bank", () =>
        {
            int id = SelectedBankId;
            Hide();
            ConfigureBankRequested?.Invoke(id);
        });
        _configure.Name = "ConfigureBank";
        selector.AddChild(_configure);
        _installed.AddChild(selector);
        _equipment = Wrap("");
        _installed.AddChild(_equipment);
        var placement = new HBoxContainer();
        placement.AddChild(ActionButton("Build similar in cutaway", () =>
        {
            var bank = _session?.Transport.Banks.FirstOrDefault(b => b.Definition.Id == SelectedBankId)?.Definition;
            if (bank == null) return;
            var tool = HighCapacityLift.Find(bank.TypeId)?.Id ?? (bank.ServiceOnly ? "elevator-service"
                : bank.TypeId == "express" ? "elevator-express" : bank.TypeId == "deluxe" ? "elevator-deluxe" : "elevator");
            StartConstruction(tool, bank.Id);
        }));
        placement.AddChild(ActionButton("Edit shaft extent", () => StartConstruction("extend-elevator", SelectedBankId)));
        _installed.AddChild(placement);
        _installed.AddChild(new HSeparator());

        content.AddChild(Label("NEW BANK", 18, "8ed9bd"));
        var grid = new GridContainer { Columns = 6 };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 10);
        _x = Number(1, ConstructionWorld.Width, 1);
        _min = Number(ConstructionWorld.MinFloor, ConstructionWorld.MaxFloor - 1, 0);
        _max = Number(ConstructionWorld.MinFloor + 1, ConstructionWorld.MaxFloor, 1);
        _seats = Label("", 16, "8ed9bd");
        _seats.Name = "NewBankSeats";
        _travel = Number(1, 120, 2);
        _doors = Number(1, 120, 2);
        Field(grid, "Shaft bay", _x); Field(grid, "Bottom floor", _min); Field(grid, "Top floor", _max);
        Field(grid, "Seats per car", _seats); Field(grid, "Seconds / floor", _travel); Field(grid, "Door seconds", _doors);
        content.AddChild(grid);

        var stopRow = new HBoxContainer();
        stopRow.AddChild(Label("Bank defaults", 14));
        _stops = new LineEdit { PlaceholderText = "0, 1, 2, 3", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        DistrictHints.Set(_stops, "Enter at least two different floor numbers, separated by commas. Negative numbers are basement floors.");
        stopRow.AddChild(_stops);
        stopRow.AddChild(ActionButton("Serve all landings", () =>
        {
            if (_session == null) return;
            var low = (int)_min.Value; var high = (int)_max.Value;
            if (high <= low) { Report(new CommandResult(false, "Top floor must be higher than bottom floor.")); return; }
            _stops.Text = string.Join(", ", ProposedLandings((int)_x.Value - 1, low, high, _service.ButtonPressed));
        }));
        content.AddChild(stopRow);
        _service = new CheckBox { Name = "NewBankFreight", Text = "Maintenance / freight" };
        DistrictHints.Set(_service, "Staff and service crews only. Provide a public route for tenants and visitors.");
        _service.Toggled += _ => RefreshAccess();
        content.AddChild(_service);
        _accessInfo = Wrap(""); content.AddChild(_accessInfo);
        _costs = Label("", 13, "8dabb7");
        content.AddChild(_costs);
        var actions = new HBoxContainer();
        actions.AddChild(ActionButton("Build bank", Install));
        actions.AddChild(ActionButton("Build in cutaway", () => StartConstruction(_service.ButtonPressed ? "elevator-service" : "elevator")));
        content.AddChild(actions);
        content.AddChild(new HSeparator());

        content.AddChild(Label("STAIRS & ESCALATORS", 18, "8ed9bd"));
        var stairRow = new HBoxContainer();
        _connectorType = new OptionButton { CustomMinimumSize = new Vector2(170, 36) };
        _connectorType.AddItem("Stairs · 3 × 1 ↔", 0);
        _connectorType.SetItemTooltip(0, "Build one flight here. Use the Stairs tool on G to span a whole lobby.");
        _connectorType.AddItem("Escalator · 3 × 1 ↔", 1);
        _connectorType.SetItemTooltip(1, "Both directions, one floor. Use the escalator tool on G to span a whole lobby.");
        stairRow.AddChild(_connectorType);
        _stairFloor = Number(ConstructionWorld.MinFloor, ConstructionWorld.MaxFloor - 1, 0);
        _stairX = Number(1, ConstructionWorld.Width, 1);
        _connectorType.ItemSelected += _ => SuggestConnectionBay();
        stairRow.AddChild(Label("Lower floor", 14)); stairRow.AddChild(_stairFloor);
        stairRow.AddChild(Label("Bay", 14)); stairRow.AddChild(_stairX);
        stairRow.AddChild(ActionButton("Build", () =>
        {
            if (_session == null) return;
            var direction = _connectorType.GetItemId(_connectorType.Selected);
            Report(direction == 0
                ? _session.Transport.BuildStair((int)_stairFloor.Value, (int)_stairX.Value - 1, _session.Rules.StairCostMinor)
                : _session.Transport.BuildEscalator((int)_stairFloor.Value, (int)_stairX.Value - 1, direction, _session.Rules.EscalatorCostMinor));
        }));
        stairRow.AddChild(ActionButton("Remove", () =>
        {
            if (_session != null) Report(_session.Transport.RemoveStair((int)_stairFloor.Value, (int)_stairX.Value - 1));
        }));
        content.AddChild(stairRow);
        _stairDetails = Wrap(""); content.AddChild(_stairDetails);
        _status = Wrap(""); content.AddChild(_status);
        content.AddChild(new HSeparator());
        content.AddChild(Label("LIVE SERVICE", 18, "8ed9bd"));
        _metrics = Wrap(""); content.AddChild(_metrics);
        _carDetails = Wrap(""); content.AddChild(_carDetails);
    }

    private int SelectedBankId => _bank.Selected >= 0 ? _bank.GetItemId(_bank.Selected) : 0;

    private void StartConstruction(string tool, int? bankId = null)
    {
        Hide();
        ConstructionRequested?.Invoke(tool, bankId);
    }

    private void RefreshBanks(int? selectedId)
    {
        if (_session == null) return;
        _bank.Clear();
        int selected = 0;
        foreach (var bank in _session.Transport.Banks)
        {
            var d = bank.Definition;
            string kind = HighCapacityLift.Find(d.TypeId)?.Name ?? (d.TypeId == "freight" ? "Freight" : d.ServiceOnly ? "Service" : d.TypeId == "express" ? "Express" : d.TypeId == "deluxe" ? "Deluxe" : "Local");
            if (d.Id == selectedId) selected = _bank.ItemCount;
            _bank.AddItem($"Bank {d.Id} · {kind} · {bank.CarCount} {(bank.CarCount == 1 ? "car" : "cars")} · {d.MinFloor} to {d.MaxFloor}", d.Id);
        }
        _installed.Visible = _bank.ItemCount > 0;
        if (_installed.Visible) _bank.Select(selected);
        _configure.Disabled = GetParent() is Main { IsPlanning: true };
        DistrictHints.Set(_configure, _configure.Disabled ? "Finish or discard the blueprint before managing elevators."
            : "Open Elevator Management to configure the bank or manage individual cars.");
    }

    private int[] ProposedLandings(int x, int low, int high, bool service)
    {
        var family = service ? TransportFamily.ServiceElevator : TransportFamily.PublicElevator;
        return Enumerable.Range(low, high - low + 1)
            .Where(floor => !_session!.Transport.CrossesLobbyVoid(x, floor, family)).ToArray();
    }

    private void LoadNewBank()
    {
        if (_session == null) return;
        var lower = _session.World.Floors.Min();
        var upper = Math.Max(lower + 1, _session.World.Floors.Max());
        int id = NextBankId();
        var profile = _session.Rules.Transport;
        BankDefinition Proposal(int bay)
        {
            var landings = ProposedLandings(bay, lower, upper, false);
            return new(id, bay, lower, upper, profile.LocalStopsAtEveryFloor ? landings : [lower, upper],
                profile.SeatsFor("local"), profile.DefaultTravelTicksPerFloor, profile.DefaultDoorTicks,
                Landings: landings);
        }
        var definition = Enumerable.Range(0, _session.World.SiteWidth).Select(Proposal)
            .FirstOrDefault(candidate => _session.Transport.ValidateBank(candidate).Success) ?? Proposal(0);
        _x.Value = definition.X + 1; _min.Value = definition.MinFloor; _max.Value = definition.MaxFloor;
        _costs.Text = $"Installation {Main.Money(_session.Rules.ElevatorCostMinor)} · Extension per shaft-floor {Main.Money(_session.World.Catalog.FloorConstructionCostMinor)}\n" +
            $"Stairs {Main.Money(_session.Rules.StairCostMinor)} · Escalator {Main.Money(_session.Rules.EscalatorCostMinor)}";
        _travel.Value = definition.TravelTicksPerFloor; _doors.Value = definition.DoorTicks;
        _stops.Text = string.Join(", ", definition.Stops);
        _service.ButtonPressed = definition.ServiceOnly;
        RefreshAccess();
    }

    private void SuggestConnectionBay()
    {
        if (_session == null) return;
        int direction = _connectorType.GetItemId(_connectorType.Selected);
        _stairX.Value = 1 + Enumerable.Range(0, _session.World.SiteWidth).FirstOrDefault(x =>
            _session.Transport.ValidateVerticalConnection(new((int)_stairFloor.Value, x, direction)).Success);
    }

    private int NextBankId()
    {
        if (_session == null) return 1;
        var ids = _session.Transport.Banks.Select(b => b.Definition.Id).ToHashSet();
        var id = 1;
        while (ids.Contains(id)) id++;
        return id;
    }

    private bool TryDefinition(int id, out BankDefinition definition)
    {
        definition = null!;
        if (_session == null) return false;
        var parts = _stops.Text.Split(',', StringSplitOptions.TrimEntries);
        var floors = new List<int>();
        foreach (var part in parts)
        {
            if (!int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out var floor))
            { Report(new CommandResult(false, "Served floors must be whole numbers separated by commas, for example -1, 0, 3.")); return false; }
            floors.Add(floor);
        }
        if (floors.Count < 2 || floors.Distinct().Count() != floors.Count)
        { Report(new CommandResult(false, "Select at least two different floors; remove duplicate numbers.")); return false; }
        definition = new BankDefinition(id, (int)_x.Value - 1, (int)_min.Value, (int)_max.Value, floors.ToArray(),
            _session.Rules.Transport.SeatsFor(NewBankModel), (int)_travel.Value, (int)_doors.Value, _service.ButtonPressed,
            TypeId: NewBankModel);
        return true;
    }

    private void Install()
    {
        if (_session == null || !TryDefinition(NextBankId(), out var definition)) return;
        var result = _session.Transport.InstallBank(definition, _session.Rules.ElevatorCostMinor);
        if (result.Success)
        {
            RefreshBanks(definition.Id);
            LoadNewBank();
        }
        Report(result);
    }

    private void Report(CommandResult result)
    {
        _status.Text = result.Message;
        _status.AddThemeColorOverride("font_color", new Color(result.Success ? "8ed9bd" : "f2b58c"));
        RefreshMetrics();
        Changed?.Invoke(result.Message);
    }

    private void RefreshMetrics()
    {
        if (_session == null) return;
        var m = _session.Transport.Metrics;
        var overloaded = m.OverloadedFloors.Count == 0 ? "none" : string.Join(", ", m.OverloadedFloors);
        _metrics.Text = $"Waiting {m.Waiting}   |   Riding {m.Riding}   |   Completed journeys {_session.CompletedTrips} (lifetime)\nSeat utilization {m.Utilization:P0}\n"
            + $"Completed boarding waits (last {m.WaitSampleCount}, max 2048): average {m.AverageWaitTicks:F1}s · p95 {m.P95WaitTicks}s\n"
            + $"Oldest current wait {_session.Transport.Journeys.Where(j => j.State == JourneyState.Waiting).Select(j => _session.Tick - j.WaitSinceTick).DefaultIfEmpty().Max()}s · abandoned journeys {m.AbandonedTrips} (lifetime)\n"
            + $"Queue exceeds available bank seats on floors: {overloaded} (current pressure)";
        var banks = _session.Transport.Banks.ToDictionary(b => b.Definition.Id);
        var cars = _session.Transport.Cars;
        _carDetails.Text = cars.Count == 0 ? "No elevator cars installed." : string.Join("\n", cars.Select(car =>
            $"Bank {car.BankId} / shaft {car.ShaftId} / car {car.Slot} / bay {car.X + 1}: {car.State}{(car.PowerLost ? " · No power" : "")}   |   floor {car.DrawFloor:F1} → {car.TargetFloor}   |   {car.PassengerCount}/{car.Capacity} onboard   |   {banks[car.BankId].WaitingCount} bank queue"));
        _stairDetails.Text = _session.Transport.Stairs.Count == 0 ? "No stairs or escalators installed. Both carry people up and down between adjacent floors." :
            string.Join("   •   ", _session.Transport.Stairs.OrderBy(s => s.LowerFloor).ThenBy(s => s.X).Select(s =>
                $"{(s.Direction == 0 ? (s.LegacyNarrow ? "Original stairs" : "Stairs · 3 × 1") : s.LegacyNarrow ? "Original escalator" : "Escalator · 3 × 1")} {s.LowerFloor} ↔ {s.LowerFloor + 1}, bay {s.X + 1}{(s.PowerLost ? " · No power" : "")}"));
        if (!banks.TryGetValue(SelectedBankId, out var selected)) return;
        _equipment.Text = _session.LiftServiceStatus(SelectedBankId);
        if (_session.Transport.MaintenanceFor(SelectedBankId) is { } maintenance)
            _equipment.Text += $" Parts on completion {Main.Money(_session.LiftServicePrice(maintenance.Faulted))}.";
        if (HighCapacityLift.IsLarge(selected.Definition.TypeId) && _session.InspectLargeBank(SelectedBankId) is { } report)
            _equipment.Text += $"\n{report.Onboard}/{report.Seats} aboard · {report.Waiting} waiting · " +
                $"oldest {report.OldestWaitTicks}s · {report.EnabledPower} kW supplied · {Main.Money(report.DailyUpkeepMinor)}/day.";
    }

    private string NewBankModel => _service.ButtonPressed ? "freight" : "local";

    private void RefreshAccess()
    {
        if (_session == null || _accessInfo == null) return;
        var profile = _session.Transport.Ruleset;
        _seats.Text = profile.SeatsFor(NewBankModel).ToString();
        string Allowed(TransportFamily mode) => string.Join(", ", Enum.GetValues<TransportActivity>()
            .Where(activity => profile.Allows(activity, mode)).Select(TransportRuleset.ActivityName));
        var elevator = _service.ButtonPressed ? string.Join(", ", Enum.GetValues<TransportActivity>()
            .Where(profile.AllowsFreight).Select(TransportRuleset.ActivityName)) : Allowed(TransportFamily.PublicElevator);
        _accessInfo.Text = "Elevator access: " + elevator + ".\nStairs: " + Allowed(TransportFamily.Stair)
            + ".\nEscalators: " + Allowed(TransportFamily.Escalator) + ". Changing this setting affects actual routes and boarding.";
    }

    private static Label Label(string text, int size = 14, string? color = null)
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", size);
        if (color != null) label.AddThemeColorOverride("font_color", new Color(color));
        return label;
    }
    private static Label Wrap(string text)
    {
        var label = Label(text);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return label;
    }
    private static SpinBox Number(int min, int max, int value) => new()
    { MinValue = min, MaxValue = max, Value = value, Step = 1, Rounded = true, CustomMinimumSize = new Vector2(96, 34) };
    private static void Field(GridContainer grid, string title, Control input)
    { grid.AddChild(Label(title)); grid.AddChild(input); }
    private static Button ActionButton(string text, Action action)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(0, 36) };
        button.Pressed += action;
        return button;
    }
}
