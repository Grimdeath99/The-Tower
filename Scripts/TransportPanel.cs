using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;
using System.Globalization;

namespace VerticalDistrict.Game;

/// <summary>Editable transport controls; all mutations pass through authoritative core commands.</summary>
public partial class TransportPanel : AcceptDialog
{
    public event Action<string>? Changed;
    public event Action<string>? ConstructionRequested;
    private GameSession? _session;
    private OptionButton _bank = null!, _connectorType = null!, _car = null!;
    private Button _addCar = null!, _removeCar = null!, _pauseCar = null!, _resumeCar = null!;
    private SpinBox _x = null!, _min = null!, _max = null!, _capacity = null!, _travel = null!, _doors = null!;
    private SpinBox _stairFloor = null!, _stairX = null!;
    private LineEdit _stops = null!;
    private Button _allLandings = null!;
    private Label _landingInfo = null!;
    private CheckBox _service = null!;
    private Label _status = null!, _metrics = null!, _carDetails = null!, _stairDetails = null!, _costs = null!, _accessInfo = null!;
    private Button _install = null!, _update = null!, _remove = null!, _disable = null!, _restore = null!;
    private Label _equipment = null!;
    private Button _serviceEquipment = null!;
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

    public void OpenFor(GameSession session, int selectedBankId = 0, int selectedCarId = 1)
    {
        _session = session;
        if (!_built) return;
        _x.MaxValue = _stairX.MaxValue = session.World.SiteWidth;
        _status.Text = "Select an installation to inspect it, or New bank to preview a complete elevator in the cutaway.";
        _status.AddThemeColorOverride("font_color", new Color("8dabb7"));
        RefreshBanks(selectedBankId);
        SelectCar(selectedCarId);
        _stairFloor.Value = session.World.Floors.Max() == 0 && session.World.Floors.Min() < 0 ? -1 : 0;
        SuggestConnectionBay();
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
        content.AddChild(Label("ELEVATOR BANKS", 18, "8ed9bd"));
        content.AddChild(Wrap("An installation coordinates independently moving cars. Add a car within its existing footprint. Landing opportunities and enabled stops are separate; passing a floor does not allow boarding there."));
        var placement = new HBoxContainer();
        placement.AddChild(ActionButton("Build in cutaway", () =>
        {
            var type = _session?.Transport.Banks.FirstOrDefault(b => b.Definition.Id == SelectedBankId)?.Definition.TypeId;
            var tool = HighCapacityLift.Find(type)?.Id ?? (_service.ButtonPressed ? "elevator-service"
                : type == "express" ? "elevator-express" : "elevator");
            Hide();
            ConstructionRequested?.Invoke(tool);
        }));
        placement.AddChild(ActionButton("Edit shaft extent", () => { Hide(); ConstructionRequested?.Invoke("extend-elevator"); }));
        content.AddChild(placement);
        var selector = new HBoxContainer();
        selector.AddChild(Label("Selected bank", 14));
        _bank = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 36) };
        _bank.ItemSelected += _ => LoadSelectedBank();
        selector.AddChild(_bank);
        content.AddChild(selector);
        var cars = new HBoxContainer();
        _car = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _car.ItemSelected += _ => RefreshMetrics(); cars.AddChild(_car);
        _pauseCar = ActionButton("Pause car", () => MutateCar(true)); cars.AddChild(_pauseCar);
        _resumeCar = ActionButton("Restore car", () => MutateCar(false)); cars.AddChild(_resumeCar);
        _removeCar = ActionButton("Remove empty car", RemoveSelectedCar); cars.AddChild(_removeCar);
        content.AddChild(cars);
        var addCar = new HBoxContainer();
        _addCar = ActionButton("Add car in this installation", AddCar); addCar.AddChild(_addCar); content.AddChild(addCar);

        var grid = new GridContainer { Columns = 6 };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 10);
        _x = Number(1, ConstructionWorld.Width, 1);
        _min = Number(ConstructionWorld.MinFloor, ConstructionWorld.MaxFloor - 1, 0);
        _max = Number(ConstructionWorld.MinFloor + 1, ConstructionWorld.MaxFloor, 1);
        _capacity = Number(1, 256, 8);
        _travel = Number(1, 120, 2);
        _doors = Number(1, 120, 2);
        Field(grid, "Shaft bay", _x); Field(grid, "Bottom floor", _min); Field(grid, "Top floor", _max);
        Field(grid, "Capacity", _capacity); Field(grid, "Seconds / floor", _travel); Field(grid, "Door seconds", _doors);
        content.AddChild(grid);

        var stopRow = new HBoxContainer();
        stopRow.AddChild(Label("Bank defaults", 14));
        _stops = new LineEdit { PlaceholderText = "0, 1, 2, 3", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        DistrictHints.Set(_stops, "Enter at least two different floor numbers, separated by commas. Negative numbers are basement floors.");
        stopRow.AddChild(_stops);
        _allLandings = ActionButton("Serve all landings", () =>
        {
            if (_session == null || !_stops.Editable) return;
            var low = (int)_min.Value; var high = (int)_max.Value;
            if (high <= low) { Report(new CommandResult(false, "Top floor must be higher than bottom floor.")); return; }
            var floors = SelectedBankId == 0 ? ProposedLandings((int)_x.Value - 1, low, high, _service.ButtonPressed)
                : _session.Transport.AvailableBankLandings(SelectedBankId);
            _stops.Text = string.Join(", ", floors);
        });
        stopRow.AddChild(_allLandings);
        content.AddChild(stopRow);
        content.AddChild(_landingInfo = Wrap(""));
        _service = new CheckBox { Text = "Service duties only" };
        DistrictHints.Set(_service, "Select the duty elevator profile. Staff commuting and security use public access.");
        _service.Toggled += _ => RefreshAccess();
        content.AddChild(_service);
        _accessInfo = Wrap(""); content.AddChild(_accessInfo);
        _costs = Label("", 13, "8dabb7");
        content.AddChild(_costs);
        var actions = new HBoxContainer();
        _install = ActionButton("Build bank", Install);
        _update = ActionButton("Apply settings", UpdateBank);
        _remove = ActionButton("Remove empty bank", RemoveBank);
        _disable = ActionButton("Pause service", () => MutateSelected(id => _session!.TriggerLiftDisruption(id)));
        _restore = ActionButton("Restore service", () => MutateSelected(id => _session!.Transport.SetBankOutOfService(id, false)));
        foreach (var button in new[] { _install, _update, _remove, _disable, _restore }) actions.AddChild(button);
        content.AddChild(actions);
        _equipment = Wrap(""); content.AddChild(_equipment);
        _serviceEquipment = ActionButton("Maintain elevator", () =>
        {
            if (GetParent() is not Main { IsPlanning: true })
                MutateSelected(id => _session!.RequestLiftService(id));
        });
        _serviceEquipment.Name = "MaintainElevator";
        content.AddChild(_serviceEquipment);
        content.AddChild(Wrap("Settings require every car to be stopped and empty. Pausing a car preserves riders until its next safe stop; other cars keep serving the bank. Removing a car or bank is rejected while its passengers or assignments remain."));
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
        content.AddChild(new HSeparator());
        content.AddChild(Label("LIVE SERVICE", 18, "8ed9bd"));
        _metrics = Wrap(""); content.AddChild(_metrics);
        _carDetails = Wrap(""); content.AddChild(_carDetails);
        _status = Wrap(""); content.AddChild(_status);
    }

    private int SelectedBankId => _bank.Selected >= 0 ? _bank.GetItemId(_bank.Selected) : 0;
    private int SelectedCarId => _car.Selected >= 0 ? _car.GetItemId(_car.Selected) : 1;

    private void RefreshBanks(int selectedId)
    {
        if (_session == null) return;
        _bank.Clear(); _bank.AddItem("New bank", 0);
        var index = 0; var selected = 0;
        foreach (var bank in _session.Transport.Banks)
        {
            index++;
            var d = bank.Definition;
            string kind = HighCapacityLift.Find(d.TypeId)?.Name ?? (d.ServiceOnly ? "Service" : d.TypeId == "express" ? "Express" : d.TypeId == "deluxe" ? "Deluxe" : "Local");
            _bank.AddItem($"Bank {d.Id} · {kind} · {bank.CarCount} cars · {d.MinFloor} to {d.MaxFloor}", d.Id);
            if (d.Id == selectedId) selected = index;
        }
        _bank.Select(selected);
        LoadSelectedBank();
    }

    private int[] ProposedLandings(int x, int low, int high, bool service)
    {
        var family = service ? TransportFamily.ServiceElevator : TransportFamily.PublicElevator;
        return Enumerable.Range(low, high - low + 1)
            .Where(floor => !_session!.Transport.CrossesLobbyVoid(x, floor, family)).ToArray();
    }

    private void LoadSelectedBank()
    {
        if (_session == null) return;
        var bank = _session.Transport.Banks.FirstOrDefault(b => b.Definition.Id == SelectedBankId);
        var isNew = bank == null;
        var lower = _session.World.Floors.Min();
        var upper = Math.Max(lower + 1, _session.World.Floors.Max());
        var definition = bank?.Definition;
        if (definition == null)
        {
            int id = NextBankId();
            var profile = _session.Rules.Transport;
            BankDefinition Proposal(int bay)
            {
                var landings = ProposedLandings(bay, lower, upper, false);
                return new(id, bay, lower, upper, profile.LocalStopsAtEveryFloor ? landings : [lower, upper],
                    profile.DefaultElevatorCapacity, profile.DefaultTravelTicksPerFloor, profile.DefaultDoorTicks,
                    Landings: landings);
            }
            definition = Enumerable.Range(0, _session.World.SiteWidth).Select(Proposal)
                .FirstOrDefault(candidate => _session.Transport.ValidateBank(candidate).Success) ?? Proposal(0);
        }
        _x.Value = definition.X + 1; _min.Value = definition.MinFloor; _max.Value = definition.MaxFloor;
        var model = HighCapacityLift.Find(definition.TypeId);
        _capacity.Editable = _travel.Editable = _doors.Editable = model == null;
        _service.Disabled = model != null;
        _stops.Editable = isNew || !_session.Transport.HasCustomStops(definition.Id);
        _allLandings.Disabled = !_stops.Editable;
        _landingInfo.Visible = !isNew;
        if (!isNew)
            _landingInfo.Text = _stops.Editable
                ? "Available floors for all cars · " + LandingRanges(_session.Transport.AvailableBankLandings(definition.Id))
                : "This bank uses individual routes. Edit stops in Elevator Management (F10).";
        var purchase = model == null ? $"Installation {Main.Money(_session.Rules.ElevatorCostMinor)}"
            : $"Car {Main.Money(model.CarMinor)} · Machinery per shaft {Main.Money(model.MachineryMinor)}";
        var extension = model?.ShaftLevelMinor ?? _session.World.Catalog.FloorConstructionCostMinor;
        _costs.Text = $"{purchase} · Extension per shaft-floor {Main.Money(extension)}\n" +
            $"Stairs {Main.Money(_session.Rules.StairCostMinor)} · Escalator {Main.Money(_session.Rules.EscalatorCostMinor)}";
        _capacity.Value = definition.Capacity; _travel.Value = definition.TravelTicksPerFloor; _doors.Value = definition.DoorTicks;
        _stops.Text = string.Join(", ", definition.Stops);
        _service.ButtonPressed = definition.ServiceOnly;
        RefreshAccess();
        _x.Editable = isNew; _min.Editable = isNew; _max.Editable = isNew;
        _install.Disabled = !isNew;
        _update.Disabled = isNew; _remove.Disabled = isNew; _disable.Disabled = isNew; _restore.Disabled = isNew;
        _car.Clear();
        var fleet = _session.Transport.Cars.Where(c => c.BankId == SelectedBankId).ToArray();
        foreach (var car in fleet)
            _car.AddItem($"Car {car.Slot} · shaft {car.ShaftId} · bay {car.X + 1}", car.CarId);
        // A vacant shaft keeps its original front-car ID as the refit target.
        if (model != null)
            foreach (var shaft in _session.Transport.PhysicalShafts(definition))
                if (!fleet.Any(car => car.ShaftId == shaft.Id))
                    _car.AddItem($"Empty shaft {shaft.Id} · bay {shaft.X + 1}", shaft.Id);
        RefreshMetrics();
    }

    private static string LandingRanges(int[] floors)
    {
        var ranges = new List<string>();
        for (int i = 0; i < floors.Length; i++)
        {
            int first = floors[i];
            while (i + 1 < floors.Length && floors[i + 1] == floors[i] + 1) i++;
            ranges.Add(first == floors[i] ? first.ToString() : $"{first} to {floors[i]}");
        }
        return ranges.Count == 0 ? "None" : string.Join(", ", ranges);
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
        var original = _session?.Transport.Banks.FirstOrDefault(b => b.Definition.Id == id)?.Definition;
        if (original != null && HighCapacityLift.IsLarge(original.TypeId))
        {
            definition = original with { Stops = floors.Order().ToArray() };
            return true;
        }
        definition = new BankDefinition(id, (int)_x.Value - 1, (int)_min.Value, (int)_max.Value, floors.ToArray(),
            (int)_capacity.Value, (int)_travel.Value, (int)_doors.Value, _service.ButtonPressed,
            original?.AdditionalShafts, original?.Landings, _service.ButtonPressed ? "service" :
                original?.TypeId is "express" or "deluxe" ? original.TypeId : "local");
        return true;
    }

    private void Install()
    {
        if (_session == null || !TryDefinition(NextBankId(), out var definition)) return;
        var result = _session.Transport.InstallBank(definition, _session.Rules.ElevatorCostMinor);
        if (result.Success) RefreshBanks(definition.Id);
        Report(result);
    }

    private void UpdateBank()
    {
        if (_session == null || SelectedBankId == 0 || !TryDefinition(SelectedBankId, out var definition)) return;
        var result = _session.Transport.ConfigureBank(definition);
        if (result.Success) RefreshBanks(definition.Id);
        Report(result);
    }

    private void RemoveBank()
    {
        if (_session == null || SelectedBankId == 0) return;
        var result = _session.Transport.RemoveBank(SelectedBankId);
        if (result.Success) RefreshBanks(0);
        Report(result);
    }

    private void MutateSelected(Func<int, CommandResult> action)
    {
        if (_session == null || SelectedBankId == 0) return;
        Report(action(SelectedBankId));
    }

    private void SelectCar(int carId)
    {
        for (var i = 0; i < _car.ItemCount; i++) if (_car.GetItemId(i) == carId) { _car.Select(i); break; }
        RefreshMetrics();
    }
    private void AddCar()
    {
        if (_session == null || SelectedBankId == 0) return;
        var result = _session.AddManagedCar(SelectedBankId, SelectedCarId);
        if (result.Success && result.EntityId is long next) { RefreshBanks(SelectedBankId); SelectCar((int)next); }
        Report(result);
    }
    private void RemoveSelectedCar()
    {
        if (_session == null || SelectedBankId == 0) return;
        var result = _session.RemoveManagedCar(SelectedBankId, SelectedCarId);
        if (result.Success) RefreshBanks(SelectedBankId);
        Report(result);
    }
    private void MutateCar(bool disabled)
    {
        if (_session == null || SelectedBankId == 0) return;
        Report(_session.SetManagedCarEnabled(SelectedBankId, SelectedCarId, !disabled));
    }

    internal void VerifySharedStopControls()
    {
        if (_session == null || !_stops.Editable || _allLandings.Disabled || _update.Disabled)
            throw new InvalidOperationException("Shared stop controls are unavailable.");
        var floors = _session.Transport.AvailableBankLandings(SelectedBankId);
        _allLandings.EmitSignal(BaseButton.SignalName.Pressed);
        _update.EmitSignal(BaseButton.SignalName.Pressed);
        if (_session.Transport.Cars.Where(c => c.BankId == SelectedBankId).Any(c => !c.Stops.SequenceEqual(floors)))
            throw new InvalidOperationException("Serve all landings did not update every car.");
    }

    internal void VerifyCarControls(int bankId, int carId)
    {
        if (_session == null) throw new InvalidOperationException("No transport session.");
        RefreshBanks(bankId); SelectCar(carId);
        _pauseCar.EmitSignal(BaseButton.SignalName.Pressed);
        if (!_session.Transport.Cars.Single(c => c.BankId == bankId && c.CarId == carId).IsOutOfService)
            throw new InvalidOperationException("Pause car did not issue its validated command.");
        _resumeCar.EmitSignal(BaseButton.SignalName.Pressed);
        if (_session.Transport.Cars.Single(c => c.BankId == bankId && c.CarId == carId).IsOutOfService)
            throw new InvalidOperationException("Restore car did not issue its validated command.");
    }

    internal void VerifyAccessControl(int bankId, bool dutyOnly)
    {
        if (_session == null) throw new InvalidOperationException("No transport session.");
        RefreshBanks(bankId);
        _service.ButtonPressed = dutyOnly;
        _update.EmitSignal(BaseButton.SignalName.Pressed);
        if (_session.Transport.Banks.Single(b => b.Definition.Id == bankId).Definition.ServiceOnly != dutyOnly
            || !_accessInfo.Text.Contains(dutyOnly ? "Housekeeping duty" : "Staff commute"))
            throw new InvalidOperationException("Access control did not apply its activity profile through the validated command.");
    }

    internal void VerifyCompactCarControl(int bankId)
    {
        if (_session == null) throw new InvalidOperationException("No transport session.");
        RefreshBanks(bankId);
        var count = _session.Transport.Cars.Count(car => car.BankId == bankId);
        var columns = _session.Transport.Cars.Where(car => car.BankId == bankId).Select(car => car.X).Distinct().ToArray();
        _addCar.EmitSignal(BaseButton.SignalName.Pressed);
        if (_session.Transport.Cars.Count(car => car.BankId == bankId) != count + 1
            || !_session.Transport.Cars.Where(car => car.BankId == bankId).Select(car => car.X).Distinct().SequenceEqual(columns))
            throw new InvalidOperationException("Adding a car required an extra physical shaft.");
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
        _carDetails.Text = cars.Count == 0 ? "No elevator banks installed." : string.Join("\n", cars.Select(car =>
            $"Bank {car.BankId} / shaft {car.ShaftId} / car {car.Slot} / bay {car.X + 1}: {car.State}{(car.PowerLost ? " · No power" : "")}   |   floor {car.DrawFloor:F1} → {car.TargetFloor}   |   {car.PassengerCount}/{car.Capacity} onboard   |   {banks[car.BankId].WaitingCount} bank queue"));
        _stairDetails.Text = _session.Transport.Stairs.Count == 0 ? "No stairs or escalators installed. Both carry people up and down between adjacent floors." :
            string.Join("   •   ", _session.Transport.Stairs.OrderBy(s => s.LowerFloor).ThenBy(s => s.X).Select(s =>
                $"{(s.Direction == 0 ? (s.LegacyNarrow ? "Original stairs" : "Stairs · 3 × 1") : s.LegacyNarrow ? "Original escalator" : "Escalator · 3 × 1")} {s.LowerFloor} ↔ {s.LowerFloor + 1}, bay {s.X + 1}{(s.PowerLost ? " · No power" : "")}"));
        var selected = banks.GetValueOrDefault(SelectedBankId);
        var maintenance = _session.Transport.MaintenanceFor(SelectedBankId);
        _equipment.Text = _session.LiftServiceStatus(SelectedBankId);
        if (maintenance != null)
            _equipment.Text += $" Parts on completion {Main.Money(_session.LiftServicePrice(maintenance.Faulted))}.";
        bool planning = GetParent() is Main { IsPlanning: true };
        _serviceEquipment.Disabled = planning || maintenance == null || maintenance.Wear == 0 || maintenance.WorkRemaining > 0;
        _serviceEquipment.Text = planning ? "Finish blueprint to maintain elevators"
            : maintenance switch
            {
                null => "Select an elevator to maintain",
                { Faulted: true } => "Repair ordered",
                { WorkRemaining: > 0 } => "Maintenance ordered",
                { Wear: 0 } => "No maintenance needed",
                _ => $"Maintain elevator · {Main.Money(_session.LiftServicePrice(false))}"
            };
        _disable.Disabled = selected == null || selected.IsOutOfService;
        _restore.Disabled = selected == null || !selected.IsOutOfService || maintenance?.Faulted == true;
        var fleet = cars.Where(c => c.BankId == SelectedBankId);
        var chosen = fleet.FirstOrDefault(c => c.CarId == SelectedCarId);
        _update.Disabled = selected == null || (!_capacity.Editable && !_stops.Editable)
            || fleet.Any(c => c.PassengerCount > 0 || c.State == CarState.Traveling);
        _remove.Disabled = selected == null || !_session.Transport.ValidateRemoveBank(SelectedBankId).Success;
        if (HighCapacityLift.IsLarge(selected?.Definition.TypeId) && _session.InspectLargeBank(SelectedBankId) is { } report)
            _equipment.Text += $"\n{report.Onboard}/{report.Seats} aboard · {report.Waiting} waiting · " +
                $"oldest {report.OldestWaitTicks}s · {report.EnabledPower} kW supplied · {Main.Money(report.DailyUpkeepMinor)}/day.";
        _pauseCar.Disabled = chosen == null || chosen.IsOutOfService || selected?.IsOutOfService == true;
        _resumeCar.Disabled = chosen == null || !chosen.IsOutOfService || chosen.PowerLost || selected?.IsOutOfService == true;
        var offer = _session.Transport.PreviewCarAddition(SelectedBankId, SelectedCarId);
        _addCar.Disabled = !offer.Success;
        var purchase = chosen == null ? "Refit shaft" : "Add car in this shaft";
        _addCar.Text = offer.Success ? $"{purchase} · {Main.Money(offer.CostMinor)}" : "Add car";
        DistrictHints.Set(_addCar, offer.Message);
        var removal = _session.Transport.PreviewCarRemoval(SelectedBankId, SelectedCarId);
        _removeCar.Disabled = !removal.Success;
        DistrictHints.Set(_removeCar, removal.Message);
    }

    private void RefreshAccess()
    {
        if (_session == null || _accessInfo == null) return;
        var profile = _session.Transport.Ruleset;
        var family = _service.ButtonPressed ? TransportFamily.ServiceElevator : TransportFamily.PublicElevator;
        string Allowed(TransportFamily mode) => string.Join(", ", Enum.GetValues<TransportActivity>()
            .Where(activity => profile.Allows(activity, mode)).Select(TransportRuleset.ActivityName));
        _accessInfo.Text = "Elevator access: " + Allowed(family) + ".\nStairs: " + Allowed(TransportFamily.Stair)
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
