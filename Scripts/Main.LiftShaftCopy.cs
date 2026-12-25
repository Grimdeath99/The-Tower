using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private Button _lmCopyShaft = null!, _lmMatching = null!, _lmOneToAll = null!;
    private Button _lmDestAll = null!, _lmDestClear = null!;
    private ScrollContainer _lmDestScroll = null!;
    private VBoxContainer _lmDestList = null!;
    private Control _lmDestPanel = null!;
    private Label _lmDestCount = null!, _lmDestAssignment = null!;
    private BoxContainer _lmReviews = null!;
    private readonly List<Button> _lmDestChecks = [], _lmDestStatus = [];
    private readonly List<(int BankId, int ShaftId)> _lmDestinations = [];
    private readonly HashSet<(int BankId, int ShaftId)> _lmSelectedDestinations = [];
    private readonly Dictionary<(int BankId, int ShaftId), ShaftCopyPreview> _lmDestPlans = [];
    private MultiShaftCopyPreview _lmMultiPreview = null!;
    private ShaftCopyPreview _lmShaftPreview = null!;
    private int _lmDestIndex, _lmDestCursor;
    private GridContainer _lmPairing = null!;
    private BoxContainer _lmPairingLine = null!;
    private bool _lmAcrossShafts, _lmTemplate;
    private string ShaftCopyMode => _lmTemplate ? "one_to_all" : "matching";
    private int? ShaftTemplateCar => _lmTemplate ? _lmCarId : null;

    private void BuildFleetDestinations()
    {
        var list = Column(8);
        _lmDestPanel = Surface(list, "102338", 11, 10);
        _lmReviews.AddChild(_lmDestPanel);
        var tools = Row(6);
        var title = Wrap("DESTINATIONS", 15, Accent);
        title.VerticalAlignment = VerticalAlignment.Center;
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        tools.AddChild(title);
        _lmDestAll = FleetButton("SelectAllShafts", "Select all", () => SetAllDestinations(true));
        _lmDestClear = FleetButton("ClearShafts", "Clear", () => SetAllDestinations(false));
        foreach (var b in new[] { _lmDestAll, _lmDestClear })
        {
            b.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
            b.AutowrapMode = TextServer.AutowrapMode.Off;
            b.CustomMinimumSize = new(0, 34);
            tools.AddChild(b);
        }
        list.AddChild(tools);
        list.AddChild(Wrap("Check shafts to include them. Select a status for details.", 14, Muted));
        _lmDestScroll = FleetScroll(240);
        _lmDestList = Column(5);
        _lmDestList.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _lmDestScroll.AddChild(_lmDestList);
        list.AddChild(_lmDestScroll);
    }

    private void LoadFleetDestinations(IReadOnlyList<CarView> roster)
    {
        var occupied = roster.Select(c => (c.BankId, c.ShaftId)).ToHashSet();
        occupied.Remove((_lmBankId, _lmShaftId));
        _lmDestinations.Clear();
        foreach (var (bank, shaft) in _lmShafts)
            if (occupied.Contains((bank, shaft.Id))) _lmDestinations.Add((bank, shaft.Id));
    }

    private void OpenFleetDestinations()
    {
        _lmDestCursor = _lmDestIndex = 0;
        _lmTemplate = false;
        _lmOneToAll.Text = $"Car {_lmCurrent.Slot} to all";
        _lmSelectedDestinations.Clear();
        _lmSelectedDestinations.Add(_lmDestinations[0]);
        _lmDestScroll.ScrollVertical = 0;
        Clear(_lmDestList);
        _lmDestChecks.Clear();
        _lmDestStatus.Clear();
        // Bank and physical shaft form the address. Display names, car IDs and
        // positions in the filtered list are never used as command payloads.
        var banks = Session.Transport.Banks.ToDictionary(b => b.Definition.Id, b => b.Definition);
        var shafts = _lmShafts.ToDictionary(s => (s.BankId, s.Shaft.Id), s => s.Shaft);
        for (int i = 0; i < _lmDestinations.Count; i++)
        {
            int index = i;
            var target = _lmDestinations[i];
            string text = FleetBankName(banks[target.BankId], shafts[target], twoLines: true);
            var row = Row(6);
            var check = new CheckBox
            {
                Name = $"Destination{index}", Text = text, Alignment = HorizontalAlignment.Left,
                MouseDefaultCursorShape = CursorShape.PointingHand, FocusMode = FocusModeEnum.All,
                SizeFlagsHorizontal = SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart
            };
            check.Pressed += () => ToggleDestination(index);
            check.AddThemeFontSizeOverride("font_size", 14);
            check.AddThemeStyleboxOverride("normal", _lmStopBox);
            check.AddThemeStyleboxOverride("hover", CompactStopBox("1d4162", "69b8da"));
            check.AddThemeStyleboxOverride("pressed", _lmServedBox);
            check.AddThemeStyleboxOverride("hover_pressed", CompactStopBox("22668d", "81dcff"));
            check.AddThemeColorOverride("font_pressed_color", Ink);
            check.FocusEntered += () => _lmDestCursor = index;
            _lmDestChecks.Add(check);
            row.AddChild(check);
            var status = FleetButton("Forecast" + i, "", () => InspectDestination(index));
            status.ToggleMode = true;
            status.SizeFlagsHorizontal = SizeFlags.Fill;
            status.CustomMinimumSize = new(104 * UiTextFactor, 46);
            status.AddThemeFontSizeOverride("font_size", 14);
            status.AddThemeStyleboxOverride("normal", CompactStopBox("0b1c2e", "426586"));
            status.AddThemeStyleboxOverride("hover", CompactStopBox("193452", "84d1ff"));
            status.AddThemeStyleboxOverride("pressed", _lmBaseBox);
            status.AddThemeStyleboxOverride("hover_pressed", _lmBaseBox);
            status.FocusEntered += () => _lmDestCursor = index;
            _lmDestStatus.Add(status);
            row.AddChild(status);
            _lmDestList.AddChild(row);
        }
    }

    private void ToggleDestination(int index)
    {
        var target = _lmDestinations[index];
        if (_lmSelectedDestinations.Add(target)) _lmDestIndex = index;
        else _lmSelectedDestinations.Remove(target);
        RefreshShaftCopy(refreshRoutes: false);
    }

    private void SetAllDestinations(bool selected)
    {
        _lmSelectedDestinations.Clear();
        if (selected) _lmSelectedDestinations.UnionWith(_lmDestinations);
        RefreshShaftCopy(refreshRoutes: false);
    }

    private void InspectDestination(int index)
    {
        _lmDestIndex = index;
        ShowDestinationForecast();
        // On narrow displays the forecast is stacked below the scrollable
        // list. Move the view, keeping the status key as the focus anchor.
        if (_lmReviews.Vertical)
            Callable.From(() =>
            {
                if (_lmAcrossShafts && _lmDestIndex == index)
                    _lmScroll.ScrollVertical += (int)(_lmPreviewTitle.GlobalPosition.Y - _lmScroll.GlobalPosition.Y);
            }).CallDeferred();
    }

    private void BuildFleetPairing(VBoxContainer options)
    {
        _lmPairingLine = new BoxContainer();
        _lmPairingLine.AddThemeConstantOverride("separation", 10);
        _lmPairing = new GridContainer { Columns = 2 };
        _lmPairing.AddThemeConstantOverride("h_separation", 5);
        _lmPairing.AddThemeConstantOverride("v_separation", 5);
        _lmMatching = FleetButton("MatchCars", "Match car numbers", () => SetShaftTemplate(false));
        _lmOneToAll = FleetButton("OneCarToAll", "", () => SetShaftTemplate(true));
        foreach (var b in new[] { _lmMatching, _lmOneToAll })
        {
            b.ToggleMode = true;
            b.AddThemeStyleboxOverride("normal", CompactStopBox("0b1c2e", "426586"));
            b.AddThemeStyleboxOverride("pressed", _lmBaseBox);
            b.AddThemeStyleboxOverride("hover_pressed", CompactStopBox("1b6460", "81f4ca"));
            b.AddThemeColorOverride("font_pressed_color", new Color("81f4ca"));
            _lmPairing.AddChild(b);
        }
        DistrictHints.Set(_lmMatching, "Copy Car 1 to Car 1, Car 2 to Car 2 and so on. Skip missing numbers.");
        DistrictHints.Set(_lmOneToAll, "Use the selected source car for every installed destination car.");
        _lmPairingLine.AddChild(_lmPairing);
        var help = Wrap("COPY replaces the selected setting. KEEP preserves each car’s own setting.", 16, Ink);
        help.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        help.VerticalAlignment = VerticalAlignment.Center;
        _lmPairingLine.AddChild(help);
        options.AddChild(_lmPairingLine);
    }

    private void FitFleetPairing(float width)
    {
        _lmReviews.Vertical = width < 1000;
        _lmDestPanel.CustomMinimumSize = new(_lmReviews.Vertical ? 0 : 476 * UiTextFactor, 0);
        _lmDestScroll.CustomMinimumSize = new(0, _lmReviews.Vertical ? 196 : 260);
        _lmPairingLine.Vertical = width < 820;
        _lmPairing.Columns = width >= 365 ? 2 : 1;
        _lmPairing.CustomMinimumSize = new(_lmPairingLine.Vertical ? 0 : 405 * UiTextFactor, 0);
    }

    private void SetShaftTemplate(bool singleCar)
    {
        if (!_lmAcrossShafts || _lmPending != FleetAction.Copy) return;
        _lmTemplate = singleCar;
        RefreshShaftCopy();
    }

    private (int BankId, int ShaftId)[] FleetCopySelection() =>
        _lmDestinations.Where(_lmSelectedDestinations.Contains).ToArray();

    private void RefreshShaftCopy(bool refreshRoutes = true)
    {
        var selected = FleetCopySelection();
        var fields = FleetCopyFields();
        var plan = _lmMultiPreview = Session.Transport.PreviewCopyShaftsSettings(
            _lmBankId, _lmShaftId, selected, ShaftCopyMode, ShaftTemplateCar, fields);
        // Only selected destinations can invalidate the batch. Cache the
        // remaining forecasts while the paused source and group choices match.
        if (refreshRoutes) _lmDestPlans.Clear();
        foreach (var review in plan.Reviews)
            _lmDestPlans[(review.BankId, review.ShaftId)] = review.Preview;
        for (int i = 0; i < _lmDestinations.Count; i++)
        {
            var target = _lmDestinations[i];
            if (!_lmDestPlans.TryGetValue(target, out var item))
                _lmDestPlans[target] = item = Session.Transport.PreviewCopyShaftSettings(
                    _lmBankId, _lmShaftId, target.BankId, target.ShaftId, ShaftCopyMode, ShaftTemplateCar, fields);
            _lmDestChecks[i].SetPressedNoSignal(_lmSelectedDestinations.Contains(target));
            SetDestinationStatus(i, item);
        }
        _lmMatching.SetPressedNoSignal(!_lmTemplate);
        _lmOneToAll.SetPressedNoSignal(_lmTemplate);
        _lmCopySource.Text = "FROM    " + _lmBanks.GetItemText(_lmBanks.Selected);
        int n = plan.RecipientCount;
        int count = selected.Length;
        _lmDestCount.Text = $"{count} / {_lmDestinations.Count} {(_lmDestinations.Count == 1 ? "shaft" : "shafts")} selected" +
            $"    ·    {n} receiving {(n == 1 ? "car" : "cars")}";
        ShowDestinationForecast();
        _lmConfirm.Text = count switch
        {
            0 => "Copy to shafts",
            1 => $"Copy to {n} {(n == 1 ? "car" : "cars")}",
            _ => $"Copy to {count} shafts"
        };
        _lmConfirm.Disabled = !plan.Success || n == 0 || count == 0 || fields.Length == 0;
        var periods = plan.Reviews.SelectMany(r => r.Preview.Coverage).ToArray();
        if (fields.Length == 0) FleetNotice("Choose at least one group to copy.", true);
        else if (!plan.Success) FleetNotice(plan.Message, true);
        else if (periods.Any(c => c.Cars == 0))
        {
            var closed = periods.Where(c => c.Cars == 0).Select(c => c.Period).Distinct().Order();
            FleetNotice($"No service in {(count == 1 ? "the selected shaft" : "some selected shafts")} during {string.Join(", ", closed)}. Confirm to accept.", true);
        }
        else if (periods.Any(c => c.LostFloors.Length > 0))
            FleetNotice("Selected shafts lose stops. Select a status to review the affected floors.", true);
        else FleetNotice("No selected shaft loses service. Ctrl+Enter copies the selected settings.");
    }

    private void SetDestinationStatus(int i, ShaftCopyPreview item)
    {
        var status = _lmDestStatus[i];
        var target = _lmDestinations[i];
        int n = item.RecipientSlots.Length;
        bool closed = item.Coverage.Any(c => c.Cars == 0);
        bool lost = item.Coverage.Any(c => c.LostFloors.Length > 0);
        string rating = closed ? "Closure" : lost ? "Lost stops" : "Ready";
        status.Text = item.Success ? $"{n} {(n == 1 ? "car" : "cars")}\n{rating}" : "Conflict";
        var tint = new Color(!item.Success ? "ff9a8d" : closed || lost ? "ffc47e" : "81f4ca");
        status.AddThemeColorOverride("font_color", tint);
        status.AddThemeColorOverride("font_pressed_color", tint);
        status.AccessibilityName = $"Forecast for Bank {target.BankId}, Shaft {target.ShaftId}, {status.Text}";
        string hint = item.Success ? "Show planned coverage without changing your selection." : item.Message;
        status.AccessibilityDescription = hint;
        DistrictHints.Set(status, hint);
    }

    private void ShowDestinationForecast()
    {
        for (int i = 0; i < _lmDestStatus.Count; i++)
            _lmDestStatus[i].SetPressedNoSignal(i == _lmDestIndex);
        var target = _lmDestinations[_lmDestIndex];
        var plan = _lmShaftPreview = _lmDestPlans[target];
        string state = _lmSelectedDestinations.Contains(target) ? "Selected" : "Unselected";
        _lmPreviewTitle.Text = $"FORECAST   ·   Bank {target.BankId}   ·   Shaft {target.ShaftId}   ·   {state}";
        int n = plan.RecipientSlots.Length;
        var details = new List<string>();
        if (n > 0) details.Add($"Copy to {string.Join(", ", plan.RecipientSlots)}");
        if (plan.KeptSlots.Length > 0) details.Add($"Keep {string.Join(", ", plan.KeptSlots)}");
        if (plan.UnmatchedSlots.Length > 0) details.Add($"Unmatched source {string.Join(", ", plan.UnmatchedSlots)}");
        _lmDestAssignment.Text = plan.Success ? string.Join("    ·    ", details) : plan.Message;
        _lmDestAssignment.AddThemeColorOverride("font_color", plan.Success ? Ink : new Color("ff9a8d"));
        RefreshFleetProjection(plan.Success, plan.Message, n, plan.Coverage);
    }

    private CommandResult CommitShaftCopy(GameSession game) =>
        game.CopyShaftsSettings(_lmBankId, _lmShaftId, FleetCopySelection(), ShaftCopyMode,
            ShaftTemplateCar, FleetCopyFields());
}
