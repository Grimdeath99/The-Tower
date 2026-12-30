using Godot;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    public long? SelectedPersonId { get; private set; }
    public int? SelectedBankId { get; private set; }
    public int? SelectedCarId { get; private set; }
    private AcceptDialog _peopleDialog = null!;
    private ItemList _peopleList = null!;
    private LineEdit _peopleSearch = null!;
    private OptionButton _peopleFilter = null!;
    private Label _peopleSummary = null!, _personDetails = null!;
    private Button _locatePerson = null!, _locateSelection = null!;
    private readonly List<long> _listedPeople = new();
    private bool _refreshingPeople;

    private void BuildPeopleBrowser()
    {
        _peopleDialog = Dialog("People & journeys", new Vector2I(820, 750), out var body);
        body.AddChild(Wrap("Select anyone inside the tower to inspect their activity, spending and route. Double-click to locate them in the cutaway.", 14, Muted));
        var filters = new HBoxContainer();
        _peopleSearch = new LineEdit { PlaceholderText = "Find ID, role or employer…", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _peopleSearch.TextChanged += _ => RefreshPeopleBrowser(); filters.AddChild(_peopleSearch);
        _peopleFilter = new OptionButton();
        foreach (var label in new[] { "All people", "Waiting for lift", "Riding", "At a room", "Walking", "Needs a route", "In service queue", "Being served", "On duty", "Browsing shops" }) _peopleFilter.AddItem(label);
        _peopleFilter.ItemSelected += _ => RefreshPeopleBrowser(); filters.AddChild(_peopleFilter); body.AddChild(filters);
        _peopleSummary = Wrap("", 14, Accent); body.AddChild(_peopleSummary);
        _peopleList = new ItemList { CustomMinimumSize = new Vector2(0, 210), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _peopleList.ItemSelected += index =>
        {
            if (!_refreshingPeople && index >= 0 && index < _listedPeople.Count) SelectPerson(_listedPeople[(int)index]);
        };
        _peopleList.ItemActivated += index =>
        {
            if (index >= 0 && index < _listedPeople.Count) { SelectPerson(_listedPeople[(int)index]); LocateSelectedPerson(); }
        };
        body.AddChild(_peopleList);
        _personDetails = Wrap("Choose a person to inspect their current journey.", 15); body.AddChild(_personDetails);
        _locatePerson = Button("Locate selected person", LocateSelectedPerson); body.AddChild(_locatePerson);
    }

    private void OpenPeople()
    {
        _peopleSearch.Text = ""; _peopleFilter.Select(0);
        _peopleDialog.PopupCentered(); RefreshPeopleBrowser();
    }

    public void SelectPerson(long id)
    {
        SelectedConnection = null;
        SelectedId = null; SelectedBankId = null; SelectedCarId = null; SelectedPersonId = id;
        if (Managing) { _manageInspector = true; LayoutManage(); }
        SetTool("select"); Refresh();
    }

    public void SelectBank(int id, int carId = 1)
    {
        SelectedConnection = null;
        SelectedId = null; SelectedPersonId = null; SelectedBankId = id; SelectedCarId = carId;
        if (Managing) { _manageInspector = true; LayoutManage(); }
        SetTool("select"); Refresh();
    }

    private void ClearEntitySelection()
    { SelectedSkyId = null; SelectedPieceId = null; SelectedId = null; SelectedPersonId = null; SelectedBankId = null; SelectedCarId = null; SelectedConnection = null; }

    private void LocateSelectedPerson()
    {
        if (SelectedPersonId is not { } id || Session.InspectPerson(id) == null) return;
        _peopleDialog.Hide(); Canvas.FocusPerson(id);
    }

    private void LocateSelection()
    {
        if (SelectedPersonId is { } person) Canvas.FocusPerson(person);
        else if (SelectedBankId is { } bank) Canvas.FocusBank(bank, SelectedCarId ?? 1);
    }

    private string ClockAt(long tick)
    {
        var absolute = tick + Session.ClockOriginSeconds;
        return $"Day {absolute / 86400 + 1} {absolute / 3600 % 24:00}:{absolute / 60 % 60:00}";
    }

    private static bool InsideFacility(PersonState p) => p.Activity is PersonActivity.Visiting or PersonActivity.Working
        or PersonActivity.WaitingForService or PersonActivity.BeingServed;

    private string PersonPhase(PersonState person, JourneyView? journey = null)
    {
        if (person.Activity == PersonActivity.Stranded) return "Waiting for a route";
        if (person.Activity == PersonActivity.WaitingForService) return "Waiting outside";
        if (person.Activity == PersonActivity.BeingServed) return "Being served";
        if (person.Activity == PersonActivity.Working) return "On service duty";
        if (person.Activity == PersonActivity.Visiting)
        {
            var room = World.Rooms.FirstOrDefault(r => r.Id == person.RoomId);
            return (room == null ? null : _rules.For(room.DefinitionId)?.Model) switch
            {
                "Home" or "Condo" => "At home", "Office" => "At work", "Food" => "Eating", "Shop" => "Browsing",
                "Leisure" => "In activity", "Cinema" => "Watching a film", "Event" => "At event", "Hotel" => "Checked in", _ => "Visiting"
            };
        }
        journey ??= Session.Transport.JourneyFor(person.Id);
        return journey?.State switch
        {
            JourneyState.Waiting => "Waiting for lift", JourneyState.Riding => "Riding",
            JourneyState.Walking => person.Activity == PersonActivity.Leaving ? "Walking to exit" : "Walking",
            _ => person.Activity.ToString()
        };
    }

    private string PersonDetails(long id)
    {
        var view = Session.InspectPerson(id);
        if (view == null) return $"Person #{id}\nThis person is no longer in this district. They may have completed their departure. Choose another person in People.";
        var p = view.Person; var journey = view.Journey;
        var target = p.ServiceTargetId ?? p.RoomId;
        var location = p.Activity == PersonActivity.WaitingForService ? "Outside " + FinanceRoomName(target)
            : InsideFacility(p) ? FinanceRoomName(target)
            : journey.State is JourneyState.Waiting or JourneyState.Riding ? view.LocationLabel
            : $"Floor {FloorName(journey.Floor)} · bay {journey.X + 1:0.0}";
        var lines = new List<string>
        {
            $"{p.Role} #{id} · {PersonPhase(p, journey)}",
            Session.PersonalRoutine(id),
            $"Satisfaction {p.Satisfaction}%" + (Session.WalletBalance(id) is long funds ? $"  ·  Wallet {ExactMoney(funds)}" : ""),
            $"Location  ·  {location}", $"Destination  ·  {view.DestinationLabel}"
        };
        if (EmployerName(p) is { Length: > 0 } employer)
            lines.Insert(1, "Employer  ·  " + employer);
        if (p.Role == "Staff" && Session.ServiceTaskForWorker(p.Id) is { } task)
            lines.Add(ServiceTaskLine(task));
        if (Session.LeisureVisits.FirstOrDefault(t => t.PersonId == id) is { } visit)
            lines.Add(LeisureVisitLine(visit));
        if (Session.ProductForRoom(p.RoomId) is { } product)
        {
            var orders = product.Model == "Food" ? Session.FoodOrders : Session.RetailOrders;
            if (orders.LastOrDefault(o => o.PersonId == p.Id && o.RoomId == p.RoomId) is { } order)
            {
                lines.Add($"Order #{order.Id}  ·  {_rules.ProductFor(order.ProductId)?.Name ?? order.ProductId}  ·  {ExactMoney(order.AgreedPriceMinor)}");
                if (order.Dining != null) lines.Add(DiningStage(order));
                lines.Add(order.Status switch
                {
                    FoodOrderStatus.Browsing => $"Browsing for {Math.Max(0, order.BrowseUntil - Session.Tick)}s more  ·  unpaid",
                    FoodOrderStatus.Queued => $"In line {Session.Tick - order.QueuedAt}s  ·  patience left {Math.Max(0, order.PatienceUntil - Session.Tick)}s",
                    FoodOrderStatus.Serving => $"Service ends in {Math.Max(0, order.CompletesAt - Session.Tick)}s",
                    FoodOrderStatus.Completed => $"Paid at {ClockAt(order.FinishedAt)}",
                    FoodOrderStatus.Abandoned => "Cancelled without charge",
                    _ => "Payment due on completion"
                });
            }
        }
        if (journey.State == JourneyState.Waiting)
            lines.Add($"Current wait: {view.CurrentWaitTicks}s / {view.PatienceTicks}s patience");
        if (journey.State is JourneyState.Unreachable or JourneyState.Abandoned || p.Activity == PersonActivity.Stranded)
            lines.Add(Session.Transport.DiagnoseRoute(journey.Floor, (int)journey.X, journey.DestinationFloor,
                journey.DestinationX, journey.Activity).Reason + " This person retries from their last safe location.");
        else if (journey.RemainingRoute is { Count: > 0 } route)
        {
            string Leg(RouteLeg leg) => leg.Kind switch
            {
                RouteKind.Elevator => $"Bank {leg.BankId} to {FloorName(leg.ToFloor)}",
                RouteKind.Stair => $"Stairs/escalator to {FloorName(leg.ToFloor)}",
                _ => $"Walk on {FloorName(leg.ToFloor)} to bay {leg.ToX + 1}"
            };
            lines.Add($"Remaining route\nNext step  ·  {Leg(route[0])}");
            lines.AddRange(route.Skip(1).Select(Leg));
        }
        else if (view.NextActionTick.HasValue) lines.Add("Next activity  ·  " + ClockAt(view.NextActionTick.Value));
        lines.Add("Journey purpose: " + TransportRuleset.ActivityName(journey.Activity));
        lines.Add($"Total lift wait {journey.TotalWaitTicks + view.CurrentWaitTicks}s  ·  {journey.TransferCount} transfers");
        lines.Add((p.Role == "Staff" ? "Dispatched" : "Entered") + $"  ·  {ClockAt(p.CreatedAt)}");
        lines.AddRange(Session.ActiveComplaints.Where(c => c.RoomId == target).Take(2).Select(c => "Room warning  ·  " + c.Message));
        return string.Join("\n", lines);
    }

    private bool RefreshEntityInspector()
    {
        if (RefreshConnectionInspector()) return true;
        _locateSelection.Visible = SelectedPersonId.HasValue || SelectedBankId.HasValue;
        _locateSelection.Disabled = true;
        if (SelectedPersonId is { } personId)
        {
            _inspector.Text = PersonDetails(personId);
            _locateSelection.Disabled = Session.InspectPerson(personId) == null;
            return true;
        }
        if (SelectedBankId is not { } bankId) return false;
        var view = Session.InspectShaft(bankId, SelectedCarId ?? 1);
        if (view == null && Session.Transport.Cars.FirstOrDefault(c => c.BankId == bankId) is { } replacement)
            view = Session.InspectShaft(bankId, replacement.CarId);
        if (view == null) { ClearEntitySelection(); return false; }
        var car = view.Car;
        var definition = view.Bank.Definition;
        _locateSelection.Disabled = false;
        _manageSelection.Disabled = false; _manageSelection.Text = "Configure bank";
        SelectedCarId = car.CarId;
        RefreshShaftActivity(view);
        var stops = string.Join(", ", car.Stops.Select(FloorName));
        if (car.StopSchedule != null) stops = $"{Session.Transport.ActiveStandbyPeriod} · {stops}";
        if (car.Changing) stops += $"\nRunning stops: {string.Join(", ", car.RunningStops.Select(FloorName))}";
        var standby = car.StandbyFloor is int floor ? FloorName(floor) : "Hold position";
        if (car.StandbySchedule != null) standby = $"{Session.Transport.ActiveStandbyPeriod} · {standby}";
        var hallCalls = view.HallCalls.Count == 0 ? "No waiting hall calls" : "Shaft calls\n" + string.Join("\n", view.HallCalls.Select(q =>
            $"{ShaftFloor(q.Floor)} {(q.Direction > 0 ? "↑" : "↓")}   {q.WaitingCount} waiting · oldest {ActivityDuration(q.OldestWaitTicks)}"));
        string extra = HighCapacityLift.Find(definition.TypeId) != null && Session.InspectLargeBank(bankId) is { } high ?
            $"Bank load {high.Onboard}/{high.Seats} · {high.Waiting} queued · oldest {high.OldestWaitTicks}s\n" +
            $"Phase remaining {car.RemainingTicks}s · {high.EnabledPower} kW supplied\n" +
            $"Installed value {Money(high.ConstructionMinor)} · {Money(high.DailyUpkeepMinor)}/day\n" : "";
        if (car.ServiceSchedule != null)
            extra += $"{Session.Transport.ActiveStandbyPeriod} service · {(car.ScheduledOff ? "Scheduled off" : "On")}\n";
        var ruleset = Session.Transport.Ruleset;
        _inspector.Text = extra + $"BANK {bankId} · CAR {car.Slot}\nShaft {car.ShaftId} · bay {car.X + 1}\n{FleetState(car)} · Standby: {standby}\n{ShaftCarRoute(car)}\n" +
            $"Passengers {car.PassengerCount}/{car.Capacity}\nExtent: {FloorName(definition.MinFloor)} to {FloorName(definition.MaxFloor)}\nLandings: {string.Join(", ", Session.Transport.AvailableCarLandings(bankId, car.CarId).Select(FloorName))}\nEnabled stops: {stops}\n" +
            $"Bank fleet: {view.Bank.AvailableCarCount}/{view.Bank.CarCount} available\n" +
            $"Travel {definition.TravelTicksPerFloor}s/floor · doors {definition.DoorTicks}s\n" +
            "Access: " + string.Join(", ", Enum.GetValues<TransportActivity>().Where(activity => ruleset.Allows(activity, definition))
                .Select(TransportRuleset.ActivityName)) +
            "\n\n" + hallCalls + "\n\nOnboard IDs: " + (car.PassengerIds.Count == 0 ? "none" : string.Join(", ", car.PassengerIds.Select(id => "#" + id))) +
            "\nShaft requested stops: " + (view.PassengerStops.Count == 0 ? "none" : string.Join(", ", view.PassengerStops.Select(ShaftFloor)));
        return true;
    }

    // The destination may be a lunch counter. Employer search still follows
    // the original office assignment, even while the employee is away.
    private string EmployerName(PersonState p) => p.Role == "Worker"
        ? Session.OfficeCompany(Session.OutingFor(p.Id)?.OriginRoomId ?? p.RoomId) : "";

    private void RefreshPeopleBrowser()
    {
        if (_peopleDialog == null || !_peopleDialog.Visible || _refreshingPeople) return;
        _refreshingPeople = true;
        try
        {
            var journeys = Session.Transport.Journeys.ToDictionary(j => j.PersonId);
            var people = Session.People.Where(p => journeys.ContainsKey(p.Id));
            var query = _peopleSearch.Text.Trim();
            if (query.Length > 0) people = people.Where(p =>
                $"#{p.Id} {p.Role} {p.Activity} {journeys[p.Id].State}".Contains(query, StringComparison.OrdinalIgnoreCase) ||
                EmployerName(p).Contains(query, StringComparison.OrdinalIgnoreCase));
            people = people.Where(p => _peopleFilter.Selected switch
            {
                1 => journeys[p.Id].State == JourneyState.Waiting,
                2 => journeys[p.Id].State == JourneyState.Riding,
                3 => InsideFacility(p),
                4 => journeys[p.Id].State == JourneyState.Walking,
                5 => p.Activity == PersonActivity.Stranded || journeys[p.Id].State is JourneyState.Unreachable or JourneyState.Abandoned,
                6 => p.Activity == PersonActivity.WaitingForService,
                7 => p.Activity == PersonActivity.BeingServed,
                8 => p.Role == "Staff",
                9 => p.Activity == PersonActivity.Visiting && Session.ProductForRoom(p.RoomId)?.Model == "Shop",
                _ => true
            });
            var matches = people.ToArray();
            var oldScroll = _peopleList.GetVScrollBar().Value;
            _peopleList.Clear(); _listedPeople.Clear();
            foreach (var p in matches.Take(500))
            {
                var j = journeys[p.Id];
                var destination = p.Activity == PersonActivity.Leaving ? "Lobby exit"
                    : FinanceRoomName(p.ServiceTargetId ?? p.RoomId, currentTenant: false);
                string employer = EmployerName(p);
                string job = employer.Length > 0 ? $"{p.Role} · {employer}" : p.Role;
                _peopleList.AddItem($"#{p.Id}  {job} · {PersonPhase(p, j)} · {destination}");
                _listedPeople.Add(p.Id);
                if (SelectedPersonId == p.Id) _peopleList.Select(_listedPeople.Count - 1);
            }
            _peopleList.GetVScrollBar().Value = oldScroll;
            _peopleSummary.Text = $"{Session.PhysicalPopulation} inside  ·  {Session.RegisteredPopulation} registered  ·  {Session.Transport.Metrics.Waiting} waiting for lifts  ·  {Session.Transport.Metrics.Riding} riding\n" +
                (Session.PhysicalPopulation == 0 ? "Nobody inside yet. See District management → Activity diagnostics for opening hours and access."
                    : matches.Length == 0 ? "No people match these filters."
                    : matches.Length > 500 ? $"First 500 of {matches.Length} shown. Narrow your search to see others."
                    : $"{matches.Length} matching people");
            _personDetails.Text = SelectedPersonId is { } id ? PersonDetails(id) : "Choose a person to inspect their current journey.";
            _locatePerson.Disabled = SelectedPersonId is not { } selected || Session.InspectPerson(selected) == null;
        }
        finally { _refreshingPeople = false; }
    }

    private void ResetSessionView()
    {
        _simulation.ReplaceWorld();
        ResetTowerCpu();
        ResetFloorReports();
        _financeSession = null;
        _pendingDemolition = null;
        _pendingTransportDemolition = null;
        _removingPiece = null;
        _transportPanel.ForgetSession();
        Canvas.ForgetSession();
        _utilityReportRoom = MovingUtility = null;
        UtilityOverlay = _preferredUtilityOverlay;
        _removedRoom = null;
        _signShowing = null;
        _hiddenShafts.Clear();
        _shownBank = null;
        ClearBlueprint();
        _runner.Reset();
        _lastNoticeTick = Session.Notices.LastOrDefault() is { Kind: "Promotion" or "Victory" } award ? award.Tick : -1;
        ResetPrestigeView();
        _resumeSpeed = 1;
        _runner.SetSpeed(OS.GetCmdlineUserArgs().Contains("--construction-smoke") ? 0 : 1);
        ClearEntitySelection();
        foreach (var window in _managementWindows) window.Hide();
        ResetDashboard();
        Canvas.ResetView(); SetTool("select"); Refresh();
    }

    private async Task VerifyOfficeCommuteInspection()
    {
        StartDistrict(new(DistrictScenario.Commute));
        for (var i = 0; i < 1200 && !Session.Transport.Journeys.Any(j => j.State == JourneyState.Waiting); i++) Session.Step();
        if (Session.People.Count != 24 || Session.Transport.Stairs.Count != 0)
            throw new InvalidOperationException("Office commute scenario is not the intended 24-worker elevator-only tower.");
        var waiting = Session.Transport.Journeys.First(j => j.State == JourneyState.Waiting);
        var unchanged = Session.Serialize();
        Canvas.FocusPerson(waiting.PersonId);
        var point = Canvas.GetGlobalRect().Position + Canvas.PersonScreenPosition(waiting.PersonId)!.Value - new Vector2(0, 9 * Canvas.Zoom);
        GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = point }, true);
        GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = point }, true);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (SelectedPersonId == null || !_inspector.Text.Contains("Current wait:"))
            throw new InvalidOperationException("Viewport person selection did not display a real waiting journey.");
        OpenPeople();
        if (!BlocksWorldInput || _peopleList.ItemCount != 24)
            throw new InvalidOperationException("People browser omitted workers or failed to block world input.");
        _peopleDialog.Hide();
        Canvas.FocusBank(1);
        point = Canvas.GetGlobalRect().Position + Canvas.BankScreenPosition(1)!.Value;
        GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = point }, true);
        GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = point }, true);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (SelectedBankId != 1 || !_inspector.Text.Contains("Passengers"))
            throw new InvalidOperationException("Viewport elevator selection failed.");
        int waitingCount = Session.Transport.Journeys.Count(j => j.State == JourneyState.Waiting);
        if (!_shaftUp.Text.EndsWith($"  {waitingCount}") || !_shaftDown.Text.EndsWith("  0") ||
            !_shaftOldest.Text.Contains("G ↑") || !_shaftCarButtons.TryGetValue(1, out var carButton))
            throw new InvalidOperationException("The shaft inspector omitted the lobby's upward call.");
        await ClickPlacementControl(carButton);
        if (!LiftManagementOpen || _lmConfiguringBank || _lmBankId != 1 || _lmShaftId != 1 || _lmCarId != 1)
            throw new InvalidOperationException("The shaft row did not open the selected car's settings.");
        _lmWindow.Hide();
        _manageSelection.EmitSignal(BaseButton.SignalName.Pressed);
        if (!LiftManagementOpen || !_lmConfiguringBank || _lmBankId != 1)
            throw new InvalidOperationException("Configure bank did not open the selected bank in Elevator Management.");
        _lmWindow.Hide();
        Canvas.ChangeZoom(1.1f); Canvas.Pan(new Vector2(15, 25));
        if (Session.Serialize() != unchanged) throw new InvalidOperationException("Inspection, camera or paused frames changed the simulation.");
        for (var i = 0; i < 1200 && Session.Transport.Cars.Single().State != CarState.Traveling; i++) Session.Step();
        Refresh();
        var moving = Session.Transport.Cars.Single();
        if (!carButton.Text.Contains("↑ G to F1") || !carButton.Text.Contains("Drop-off F3") ||
            !_shaftLoad.Text.Contains($"{moving.PassengerCount} / {moving.Capacity}"))
            throw new InvalidOperationException("The shaft inspector lost the current segment, drop-off or onboard count.");
        var rider = Session.Transport.Journeys.First(j => j.State == JourneyState.Riding);
        SelectPerson(rider.PersonId); OpenPeople(); _peopleFilter.Select(2); RefreshPeopleBrowser();
        if (!_listedPeople.Contains(rider.PersonId) || !_personDetails.Text.Contains("Riding"))
            throw new InvalidOperationException("People browser could not inspect an onboard passenger.");
        _peopleDialog.Hide();
        var saved = Session.Serialize();
        var path = System.IO.Path.Combine(_saveDirectory, "commute.json");
        if (!SaveTo(path)) throw new InvalidOperationException("Commute save failed.");
        Session.Advance(5); LoadFrom(path);
        if (SelectedPersonId != null || SelectedBankId != null || Session.Serialize() != saved)
            throw new InvalidOperationException("Loading retained stale selection or changed an active commute.");
    }
}
