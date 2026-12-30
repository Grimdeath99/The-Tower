using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private SimulationRules _rules = null!;
    private LocationCatalog _locations = null!;
    private FixedStepRunner _runner = null!;
    private SimulationLane _simulation = null!;
    private bool _reportedThreadFailure;
    private double _lastAdvanceMs;

    // Godot delivers commands sequentially. Every edit targets the currently
    // displayed tick, including drag releases, never a speculative future state.
    private GameSession EditSession() => _simulation.Command(Session);

    private void ReplaceEditedSession(GameSession edited)
    {
        Session = _simulation.Command(edited);
        _transportPanel.Publish(Session);
        ResetFloorReports();
    }
    private string _saveDirectory = "";
    private Label _clockLabel = null!;
    private Button _manageSelection = null!;
    private AcceptDialog _newGame = null!, _facility = null!, _reportsDialog = null!, _menu = null!;
    private TransportPanel _transportPanel = null!;
    private VBoxContainer _facilityBody = null!;
    private RichTextLabel _reportText = null!;
    private readonly List<Window> _managementWindows = new();
    private double _hudTime;
    private long _lastNoticeTick = -1;
    private bool AnyManagementDialogVisible => _managementWindows.Any(w => w.Visible);
    public string Overlay { get; private set; } = "None";

    private void LoadSessionDefinitions()
    {
        _rules = SimulationRules.Load(Godot.FileAccess.GetFileAsString("res://Data/simulation.rules.json"), Catalog);
        _locations = LocationCatalog.Load(Godot.FileAccess.GetFileAsString("res://Data/locations.json"));
        _runner = new FixedStepRunner(_rules);
        _saveDirectory = ProjectSettings.GlobalizePath(OS.GetCmdlineUserArgs().Contains("--construction-smoke")
            ? "res://artifacts/smoke-saves/" + Guid.NewGuid().ToString("N")
            : IsSkyExample ? "user://sky-example-saves"
            : IsInGroup("inhabited_fixture") ? "user://inhabited-test-saves"
            : IsInGroup("transport_fixture") ? "user://placement-test-saves" : "user://saves");
    }
    private AcceptDialog Dialog(string title, Vector2I size, out VBoxContainer body)
    {
        var dialog = new AcceptDialog { Title = title, Size = size, MinSize = new Vector2I(520, 360), Exclusive = true };
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, OffsetLeft = 18, OffsetTop = 18, OffsetRight = -18, OffsetBottom = -60 };
        dialog.AddChild(scroll);
        scroll.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        scroll.OffsetLeft = scroll.OffsetTop = 18; scroll.OffsetRight = -18; scroll.OffsetBottom = -60;
        body = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        scroll.AddChild(body);
        AddChild(dialog); _managementWindows.Add(dialog);
        return dialog;
    }
    private static void Clear(Control body)
    { foreach (var node in body.GetChildren()) { body.RemoveChild(node); node.QueueFree(); } }
    private void BuildManagementDialogs()
    {
        _transportPanel = new TransportPanel(); AddChild(_transportPanel); _managementWindows.Add(_transportPanel);
        _transportPanel.Changed += message => { EditSession(); SetStatus(message); Refresh(); };
        _transportPanel.ConstructionRequested += (tool, bankId) => StartTransportTool(tool, bankId);
        _transportPanel.ConfigureBankRequested += bankId =>
            Callable.From(() => OpenLiftManagement(bankId, configureBank: true)).CallDeferred();
        BuildDemolitionDialog();
        BuildManageEdits();
        BuildPeopleBrowser();
        BuildFinancesDialog();
        BuildManagementLoopDialog();
        BuildCatalogueDialog();
        BuildLeisurePreview();
        BuildSmallDecorPreview();
        BuildPrestige();
        _facility = Dialog("Facility operations", new Vector2I(650, 650), out _facilityBody);
        _reportsDialog = Dialog("District reports & progression", new Vector2I(820, 700), out var reports);
        _reportText = new RichTextLabel { CustomMinimumSize = new Vector2(0, 580), FitContent = true, BbcodeEnabled = false, MouseFilter = MouseFilterEnum.Stop };
        reports.AddChild(Button("Rankings", () => { _reportsDialog.Hide(); OpenPrestige(); }));
        reports.AddChild(Button("Open detailed finances", () => { _reportsDialog.Hide(); OpenFinances(); }));
        _reportOffer = Button("Renewal offers", () => { _reportsDialog.Hide(); OpenPricing(_reportOfferId); });
        reports.AddChild(_reportOffer);
        reports.AddChild(_reportText);
        _newGame = Dialog("New district — choose your location", new Vector2I(760, 760), out var newBody);
        DistrictSetup.Populate(newBody, _locations, ConfirmNewDistrict);
        _menu = Dialog("VERTICAL DISTRICT", new Vector2I(580, 630), out var menu);
        _menu.Name = "PauseMenu";
        _menu.MinSize = new Vector2I(520, 540);
        menu.GetParent<ScrollContainer>().FollowFocus = true;
        _menu.WindowInput += input =>
        {
            if (input is not InputEventKey key) return;
            var action = DistrictInput.Match(key, false);
            if (key is { Keycode: Key.F6, Pressed: true, Echo: false, CtrlPressed: false, MetaPressed: false, AltPressed: false })
                OpenInterfaceMenu();
            else if (action == "performance") OpenSettings(SettingsOrigin.Pause, performance: true);
            else if (action == "prestige") OpenPrestige();
            else if (!RunSaveShortcut(action)) return;
            _menu.SetInputAsHandled();
        };
        _menu.GetOkButton().Text = "Resume";
        _menu.GetOkButton().Icon = HudIcon("play", 18, "80ebc6");
        _menu.GetOkButton().TextureFilter = TextureFilterEnum.Linear;
        menu.AddChild(Heading("District paused", 30));
        _pausePrestige = PauseAction("Rankings", "star", () => OpenPrestige());
        menu.AddChild(_pausePrestige);
        menu.AddChild(PauseAction("Civic Center tutorial", "book", () => { _menu.Hide(); RequestCivicCenter(); }));
        menu.AddChild(PauseAction("New district", "plus", () => { _menu.Hide(); OpenNewGame(); }));
        menu.AddChild(PauseAction("Save game", "save", OpenSaveGame));
        menu.AddChild(PauseAction("Load game", "folder", OpenLoadGame));
        _pauseSettings = PauseAction("Settings", "settings", () => OpenSettings(SettingsOrigin.Pause));
        _pauseSettings.Name = "PauseSettings";
        menu.AddChild(_pauseSettings);
        BuildTitleReturn(menu);
        menu.AddChild(PauseAction("Save and quit", "power", () => OpenSaveBrowser(true, () => GetTree().Quit()), "Saves first. If saving fails, the game stays open."));
        InitializeInterfaceTextScaling();
        RefreshBindingHints();
    }
    private Button PauseAction(string label, string icon, Action action, string hint = "")
    {
        var item = Button(label, action, hint);
        item.Icon = HudIcon(icon, 22, icon switch { "star" => "ffc667", "power" => "ffad98", _ => "a9d8ff" });
        item.FocusMode = FocusModeEnum.All;
        item.Alignment = HorizontalAlignment.Left;
        item.AddThemeConstantOverride("h_separation", 12);
        return item;
    }

    private void OpenNewGame() => _newGame.PopupCentered();
    private void OpenSelectedFacility()
    {
        if (SelectedBankId is { } bankId) { OpenLiftManagement(bankId, SelectedCarId, configureBank: true); return; }
        if (SelectedId is not { } id || Session.OperationFor(id) is not { } op) return;
        if (World.Rooms.FirstOrDefault(r => r.Id == id) is { } roomAt && UtilityCatalog.IsRoom(roomAt.DefinitionId))
        { OpenUtilityControls(id); return; }
        if (Session.ServiceFor(id) != null) { OpenServiceControls(id); return; }
        if (Session.OfficeFor(id) != null) { OpenOfficeControls(id); return; }
        if (Managing) { ManageWorldRoom(id); return; }
        var allowed = Session.RoomEdits(id);
        Clear(_facilityBody); var room = World.Rooms.Single(r => r.Id == id); var definition = Catalog.Get(room.DefinitionId);
        _facilityRoomId = id;
        _facility.Title = definition.Name + " — operations";
        _facilityLiveText = new RichTextLabel { FitContent = true, BbcodeEnabled = false, SelectionEnabled = true, MouseFilter = MouseFilterEnum.Stop };
        _facilityBody.AddChild(_facilityLiveText);
        var controls = new HBoxContainer(); controls.AddThemeConstantOverride("separation", 18);
        var priceControls = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var staffControls = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        bool unified = GameSession.PriceCategory(definition.Operations.Model) != null;
        priceControls.Visible = allowed.Contains(RoomEdit.Price) && !unified;
        if (unified)
        {
            string caption = allowed.Contains(RoomEdit.Price)
                ? EditLabel(id, RoomEdit.Price, definition.Operations.Model) : "View sale record";
            _facilityBody.AddChild(Button(caption, () => { _facility.Hide(); OpenPricing(id); }));
        }
        staffControls.Visible = allowed.Contains(RoomEdit.Staff);
        controls.Visible = priceControls.Visible || staffControls.Visible;
        controls.AddChild(priceControls); controls.AddChild(staffControls); _facilityBody.AddChild(controls);
        SpinBox? price = null;
        if (priceControls.Visible)
        {
            price = new SpinBox { MinValue = 0, MaxValue = 1_000_000, Step = .01, Value = op.PriceMinor / 100d, Prefix = "$" };
            priceControls.AddChild(Wrap(definition.Local?.Role == "Leisure" ? "Ticket price per visitor" :
                definition.Leisure != null ? "Ticket price for new reservations" :
                definition.Shop != null ? "Basket price for new orders" : "Price / contract amount", 14));
            priceControls.AddChild(price);
            priceControls.AddChild(Button("Apply price", () => ApplyOperation(EditSession().SetPrice(id, checked((long)Math.Round(price.Value * 100, MidpointRounding.AwayFromZero))))));
        }
        var staff = new SpinBox { MinValue = 0, MaxValue = 20, Step = 1, Value = op.Staff };
        staffControls.AddChild(Wrap("Assigned staff (salaries charged daily)", 14)); staffControls.AddChild(staff);
        staffControls.AddChild(Button("Apply staffing", () => ApplyOperation(EditSession().SetStaff(id, (int)staff.Value))));
        var open = new CheckButton { Text = "Open for business", ButtonPressed = op.Open };
        open.Visible = allowed.Contains(RoomEdit.Open);
        _facilityOpen = open;
        open.Toggled += value => { var result = EditSession().SetOpen(id, value); if (!result.Success) open.SetPressedNoSignal(!value); ApplyOperation(result); };
        _facilityBody.AddChild(open);
        _shopExtension = null;
        if (definition.Shop != null)
        {
            _shopExtension = Button("", () => ExtendTrading(id), "Pay staff overtime now. Regular hours return tomorrow.");
            _facilityBody.AddChild(_shopExtension);
        }
        if (GameSession.CanInsulateModel(definition.Operations.Model) && !op.Insulated)
        {
            Button? insulation = null;
            insulation = Button("Fit acoustic insulation · " + Money(GameSession.InsulationCostMinor), () =>
            {
                var result = EditSession().InstallInsulation(id);
                if (result.Success) insulation!.Hide();
                ApplyOperation(result);
            });
            _facilityBody.AddChild(insulation);
        }
        if (_rules.For(room.DefinitionId)?.Model is "Food" or "Shop")
        {
            if (price != null && allowed.Contains(RoomEdit.Offering)) BuildOfferingControls(id, room.DefinitionId, price);
            _facilityBody.MoveChild(_facilityLiveText, _facilityBody.GetChildCount() - 1);
        }
        if (definition.Leisure is { Scheduled: true } v && Session.LeisureFor(id) is { } report)
        {
            var times = new OptionButton { FocusMode = FocusModeEnum.All };
            for (int delay = 0; delay <= 30; delay += 5)
                times.AddItem($"First start  ·  {FirstStart(v, delay)}");
            times.Select(report.ScheduleOffsetMinutes / 5);
            times.ItemSelected += index =>
            {
                var result = EditSession().SetLeisureOffset(id, (int)index * 5);
                if (!result.Success && Session.LeisureFor(id) is { } latest)
                    times.Select(latest.ScheduleOffsetMinutes / 5);
                ApplyOperation(result);
            };
            _facilityBody.AddChild(times);
            _facilityBody.AddChild(Wrap("Change start times when bookings, visits and resets have ended.", 14, Muted));
        }
        if (room.DefinitionId == "cinema")
        {
            var films = new OptionButton(); foreach (var name in new[] { "City After Rain · 120 min", "Rooftop Garden · 90 min", "The Night Shift · 60 min" }) films.AddItem(name);
            films.Select(op.Film); films.ItemSelected += choice => ApplyOperation(EditSession().SetFilm(id, (int)choice)); _facilityBody.AddChild(films);
        }
        if (room.DefinitionId == "event-hall") _facilityBody.AddChild(Button("Schedule event in 1 hour · " + Money(_rules.EventPreparationCostMinor), () => ApplyOperation(EditSession().ScheduleEvent(id))));
        _condoBuyback = null;
        if (definition.Operations.Model == "Condo")
        {
            _condoBuyback = Button("Repurchase ownership", () => ApplyOperation(EditSession().BuyBackCondo(id)));
            _facilityBody.AddChild(_condoBuyback);
            _facilityBody.MoveChild(_condoBuyback, 0);
        }
        if (allowed.Contains(RoomEdit.Maintenance))
            _facilityBody.AddChild(Button("Request routed maintenance", () => { _facility.Hide(); OpenRoomEdit(id,RoomEdit.Maintenance); }));
        if (allowed.Contains(RoomEdit.EndLease))
            _facilityBody.AddChild(Button("End tenancy and release room", () => { _facility.Hide(); OpenRoomEdit(id,RoomEdit.EndLease); }));
        _facilityBody.AddChild(Button("View facility transactions", () => { _facility.Hide(); OpenFinances(id); }));
        _facility.Size = _rules.For(room.DefinitionId)?.Model is "Food" or "Shop" ? new Vector2I(800, 760) : new Vector2I(650, 650);
        _facility.PopupCentered();
        RefreshFacilityLiveState();
    }
    private void ApplyOperation(CommandResult result) { SetStatus(result.Message); if (result.Success) PlayCue(520); Refresh(); RefreshFinances(true); }
    private void OpenReports()
    {
        _reportsDialog.PopupCentered(); RefreshReports();
    }
    private void RefreshReports()
    {
        if (_reportsDialog == null || !_reportsDialog.Visible) return;
        var next = Session.NextRoomRenewal() ?? Session.OfficeOffers().FirstOrDefault();
        _reportOffer.Visible = next != null;
        _reportOfferId = next?.RoomId;
        if (next != null) _reportOffer.Text = OfferNotice(next);
        var metrics = Session.Transport.Metrics;
        var lines = new List<string> { Session.ClockText, $"Cash {Money(World.CashMinor)}  ·  Today operating result {Money(Session.TodayProfitMinor)}",
            $"People {Session.Population}  ·  Peak {Session.PeakPopulation}  ·  Satisfaction {Session.Satisfaction}%  ·  Cleanliness {Session.Cleanliness}%",
            $"Elevators: {metrics.Waiting} waiting, {metrics.Riding} riding; average wait {metrics.AverageWaitTicks:0}s, p95 {metrics.P95WaitTicks}s; utilization {metrics.Utilization:P0}",
            $"Abandoned transport trips {metrics.AbandonedTrips}; completed journeys {Session.CompletedTrips}", "", "NEXT RANK" };
        lines.Add(PrestigeOverview());
        lines.AddRange(new[] { "", "RECENT DAILY RESULTS" });
        if (Session.Reports.Count == 0) lines.Add("The first daily report is available after midnight.");
        lines.AddRange(Session.Reports.TakeLast(8).Reverse().Select(r => $"Day {r.Day}: operating revenue {Money(r.RevenueMinor)}, operating expenses {Money(r.ExpensesMinor)}, operating result {Money(r.ProfitMinor)}, arrivals {r.Arrivals}, departures {r.Departures}"));
        lines.AddRange(new[] { "", "WARNINGS & NOTICES" }); lines.AddRange(Session.Notices.TakeLast(12).Reverse().Select(n => n.Kind + ": " + n.Text));
        lines.AddRange(new[] { "", "Latest ledger entries (elapsed game seconds; imported construction retains command ordinals)" });
        lines.AddRange(World.Ledger.TakeLast(20).Reverse().Select(l => $"{(World.UsesSimulationTimestamp(l) ? l.TimestampTicks + "s" : "command #" + l.TimestampTicks)} [{l.Category}] {Money(l.AmountMinor)} — {Session.CompanyDescription(l)}"));
        _reportText.Text = string.Join("\n\n", lines);
    }
    public override void _Process(double delta)
    {
        // Manual cutaways hold the tower clock. Closing, cancelling and Live all
        // release the same hold without changing either selected or resume speed.
        PollBackgroundSave();
        if (_workers != null) TickCpu();
        if (_initialized) UpdateFloorReports(_simulation.Generation);
        if (!_initialized || SettingsActive || _browser.Visible || _demolitionConfirm.Visible ||
            _stayWindow != null || EditingOffers || _companyNamesDialog?.Visible == true) return;
        if (_smallPreview.Visible)
        {
            AdvanceSmallDecorPreview(delta);
            return;
        }
        if (_leisurePreviewDialog.Visible)
        {
            AdvanceLeisurePreview(delta);
            return;
        }
        if (_statusSeconds > 0 && (_statusSeconds -= delta) <= 0) _statusPanel.Visible = false;
        if (!ClockHeld)
        {
            // Legacy construction fixtures deliberately substitute their own runner.
            if (_smokeSession) _runner.Advance(delta, Session.Step);
            else
            {
                long begin = System.Diagnostics.Stopwatch.GetTimestamp();
                long completed = _simulation.CompletedBatches;
                Session = _simulation.Advance(Session, delta * _cpu.Status.TimeScale);
                _lastAdvanceMs = System.Diagnostics.Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
                ObserveSimulation(completed);
                _transportPanel.Publish(Session);
                if (!_reportedThreadFailure && _simulation.Failure is { } reason)
                {
                    _reportedThreadFailure = true;
                    GD.PushWarning("Continuing with serial simulation. " + reason);
                    SetStatus("Simulation worker unavailable. Continuing in serial mode.");
                }
            }
        }
        ObservePrestige();
        TickTowerActivity(delta);
        TickAnalytics(delta);
        TickManage(delta);
        _hudTime += delta;
        if (_hudTime >= .25)
        {
            _hudTime = 0; Refresh();
            if (Session.Notices.LastOrDefault() is { } notice && notice.Tick > _lastNoticeTick)
            { _lastNoticeTick = notice.Tick; if (notice.Kind is "Warning" or "Promotion" or "Victory") { SetStatus(notice.Text); PlayCue(notice.Kind == "Warning" ? 240 : 960); } }
        }
        Canvas.QueueRedraw();
        // Keep the cutaway and selected portrait on the same animation phase.
        if (_propertyView != null && !SimulationPaused && _propertyPhoto.IsVisibleInTree())
            _propertyPhoto.QueueRedraw();
        if (!_smokeSession && _runner.Speed > 0 && !ClockHeld && (!BlocksWorldInput || ActivityOpen))
            AdvanceAutosaves(delta);
    }

    private void PlayCue(int frequency)
    {
        if (!OS.GetCmdlineUserArgs().Contains("--construction-smoke")) _audio.PlayCue(frequency);
    }
}
