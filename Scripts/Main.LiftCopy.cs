using Godot;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    // Service hours are separate from physical suspension. A car can retain
    // valid stops and standby preferences even when it takes no new calls.
    private ServiceSchedule? _lmServiceSchedule;
    private StandbyPeriod? _lmServicePreview;
    private Control _lmHoursPanel = null!;
    private Label _lmHoursTitle = null!;
    private GridContainer _lmServiceHours = null!;
    private readonly Dictionary<StandbyPeriod, Button> _lmServicePeriods = [];
    private bool UseAllDayService => _lmServiceSchedule == null && _lmCurrent.ServiceSchedule != null;
    private bool DraftService(StandbyPeriod period) => _lmServiceSchedule?.For(period) ?? true;

    private void BuildFleetHours(VBoxContainer fleet)
    {
        var hours = Column(6);
        fleet.AddChild(_lmHoursPanel = hours);
        _lmHoursTitle = Wrap("", 14, Accent);
        hours.AddChild(_lmHoursTitle);
        _lmServiceHours = new GridContainer { Columns = 4 };
        _lmServiceHours.AddThemeConstantOverride("h_separation", 6);
        _lmServiceHours.AddThemeConstantOverride("v_separation", 6);
        foreach (var period in Enum.GetValues<StandbyPeriod>())
        {
            var toggle = FleetButton("Service" + period, "", () => ToggleFleetHours(period));
            toggle.ToggleMode = true;
            toggle.CustomMinimumSize = new(0, 52);
            toggle.AddThemeFontSizeOverride("font_size", 15);
            toggle.AddThemeStyleboxOverride("normal", CompactStopBox("362932", "ab694f"));
            toggle.AddThemeStyleboxOverride("hover", CompactStopBox("493336", "ffc47e"));
            toggle.AddThemeColorOverride("font_color", new Color("ffc47e"));
            toggle.AddThemeStyleboxOverride("pressed", _lmServedBox);
            toggle.AddThemeStyleboxOverride("hover_pressed", CompactStopBox("22668d", "81dcff"));
            toggle.AddThemeColorOverride("font_pressed_color", Ink);
            _lmServicePeriods.Add(period, toggle);
            _lmServiceHours.AddChild(toggle);
        }
        hours.AddChild(_lmServiceHours);
    }

    private void ToggleFleetHours(StandbyPeriod period)
    {
        if (_lmPending != FleetAction.None || _lmCurrent == null) return;
        bool On(StandbyPeriod p) => p == period ? !DraftService(p) : DraftService(p);
        var hours = new ServiceSchedule(On(StandbyPeriod.Morning), On(StandbyPeriod.Lunch),
            On(StandbyPeriod.Evening), On(StandbyPeriod.Night));
        _lmServiceSchedule = hours is { Morning: true, Lunch: true, Evening: true, Night: true } ? null : hours;
        if (_lmStopSchedule != null) ViewStopPeriod(period);
        else
        {
            // Fixed routes have no period tabs. Preview the switch's period
            // without moving the tower clock or changing the standby marker.
            _lmServicePreview = _lmServiceSchedule == _lmCurrent.ServiceSchedule ? null : period;
            RefreshFleetDraft();
        }
    }

    private void RefreshFleetHours(bool pending)
    {
        _lmHoursTitle.Text = $"CAR {_lmCurrent.Slot} SERVICE   ·   {Session.Transport.ActiveStandbyPeriod} now";
        foreach (var (period, button) in _lmServicePeriods)
        {
            bool on = DraftService(period);
            string state = on ? "On" : "Off";
            button.Text = $"{period}\n{state}";
            button.SetPressedNoSignal(on);
            button.Disabled = pending;
            button.AccessibilityName = $"{period} service, {FleetPeriodHours(period)}, {state}";
            DistrictHints.Set(button, $"{period}   ·   {FleetPeriodHours(period)}\n" +
                (on ? "Turn off new calls. Riders finish their trips." : "Allow new calls. Manual suspension still applies."));
        }
    }

    private Button _lmCopy = null!;
    private Control _lmCopyReview = null!;
    private Label _lmCopySource = null!, _lmCopyTargets = null!, _lmPreviewTitle = null!;
    private TextureRect _lmCopyArt = null!;
    private GridContainer _lmCopyModes = null!;
    private readonly Dictionary<string, Button> _lmCopyGroups = [];
    private readonly HashSet<string> _lmCopySelection = [];
    private readonly Dictionary<StandbyPeriod, BoxContainer> _lmCopyRows = [];
    private readonly Dictionary<StandbyPeriod, Label> _lmCopyCoverage = [], _lmCopyRoute = [],
        _lmCopyStatus = [], _lmCopyPeriod = [];
    private CarCopyPreview _lmCopyPreview = null!;
    private int _lmEditorScroll;

    private void BuildFleetCopyReview(VBoxContainer content)
    {
        var review = Column(13);
        review.Name = "CopyReview";
        review.Visible = false;
        content.AddChild(_lmCopyReview = review);

        var source = Row(18);
        _lmCopyArt = new TextureRect
        {
            CustomMinimumSize = new(145, 74), TextureFilter = TextureFilterEnum.Nearest,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize
        };
        source.AddChild(_lmCopyArt);
        var summary = Column(6);
        summary.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        summary.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _lmCopySource = Heading("", 24);
        _lmCopySource.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _lmCopyTargets = Wrap("", 17, Accent);
        summary.AddChild(_lmCopySource);
        summary.AddChild(_lmDestCount = Wrap("", 17, Accent));
        summary.AddChild(_lmCopyTargets);
        source.AddChild(summary);
        review.AddChild(Surface(source, "102b43", 16, 12));

        var options = Column(8);
        BuildFleetPairing(options);
        _lmCopyModes = new GridContainer { Columns = 3 };
        _lmCopyModes.AddThemeConstantOverride("h_separation", 10);
        _lmCopyModes.AddThemeConstantOverride("v_separation", 6);
        foreach (string field in new[] { "stops", "standby", "service" })
        {
            var button = FleetButton("Copy" + field, "", () => ToggleFleetCopy(field));
            button.ToggleMode = true;
            button.CustomMinimumSize = new(0, 50);
            button.AddThemeStyleboxOverride("normal", Box("122338", "426586"));
            button.AddThemeStyleboxOverride("pressed", Box("154f72", "5fc9f7"));
            button.AddThemeStyleboxOverride("hover_pressed", Box("22668d", "81dcff"));
            button.AddThemeColorOverride("font_pressed_color", new Color("98e7ff"));
            _lmCopyGroups.Add(field, button);
            _lmCopyModes.AddChild(button);
        }
        options.AddChild(_lmCopyModes);
        review.AddChild(options);

        _lmReviews = new BoxContainer();
        _lmReviews.AddThemeConstantOverride("separation", 13);
        BuildFleetDestinations();
        var preview = Column(8);
        preview.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        preview.AddChild(_lmPreviewTitle = Wrap("", 15, Accent));
        preview.AddChild(_lmDestAssignment = Wrap("", 15, Ink));
        foreach (var period in Enum.GetValues<StandbyPeriod>())
        {
            var row = new BoxContainer();
            row.AddThemeConstantOverride("separation", 12);
            _lmCopyRows.Add(period, row);
            var time = Column(3);
            time.CustomMinimumSize = new(155, 0);
            time.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var title = Heading("", 18);
            title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _lmCopyPeriod.Add(period, title);
            time.AddChild(title);
            time.AddChild(Wrap(FleetPeriodHours(period), 15, Muted));
            row.AddChild(time);

            var settings = Column(3);
            settings.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            settings.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var status = Wrap("", 15, Muted);
            var route = Wrap("", 16, Ink);
            _lmCopyStatus.Add(period, status);
            _lmCopyRoute.Add(period, route);
            settings.AddChild(route);
            settings.AddChild(status);
            row.AddChild(settings);

            var projected = Wrap("", 16, Ink);
            projected.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            projected.MouseFilter = MouseFilterEnum.Pass;
            projected.VerticalAlignment = VerticalAlignment.Center;
            _lmCopyCoverage.Add(period, projected);
            row.AddChild(projected);
            preview.AddChild(Surface(row, "102338", 14, 12));
        }
        _lmReviews.AddChild(preview);
        review.AddChild(_lmReviews);
        review.AddChild(Wrap("This is a one-time copy. Cars keep their riders, current trips and manual suspensions.", 15, Muted));
        review.Resized += FitFleetCopy;
    }

    private void FitFleetCopy()
    {
        if (_lmCopyModes == null) return;
        float width = _lmCopyReview.Size.X / UiTextFactor;
        _lmCopyModes.Columns = width >= 725 ? 3 : 1;
        _lmCopyArt.Visible = width >= (_lmAcrossShafts ? 920 : 640);
        FitFleetPairing(width);
        foreach (var row in _lmCopyRows.Values)
        {
            row.Vertical = width < 620;
            row.AddThemeConstantOverride("separation", row.Vertical ? 6 : 12);
            row.GetChild<Control>(0).CustomMinimumSize = new(_lmAcrossShafts ? 131 : 155, 0);
            row.GetChild<Control>(1).SizeFlagsStretchRatio = _lmAcrossShafts ? 1.65f : 1;
        }
    }

    private void OpenFleetCopy(bool acrossShafts)
    {
        var entry = acrossShafts ? _lmCopyShaft : _lmCopy;
        if (FleetLocked || entry.Disabled || _lmCurrent == null) return;
        _lmActionFocus = entry;
        _lmAcrossShafts = acrossShafts;
        // The destination list has its own scroller. The parent cannot follow
        // a row until the child has moved it to its new display position.
        _lmScroll.FollowFocus = !acrossShafts;
        _lmPending = FleetAction.Copy;
        _lmEditorScroll = _lmScroll.ScrollVertical;
        RefreshFleetDraft();
        _lmCopySelection.UnionWith(_lmCopyGroups.Keys);
        _lmPickerBar.Visible = _lmWorkspace.Visible = _lmCoveragePanel.Visible = false;
        _lmCopy.Visible = _lmCopyShaft.Visible = false;
        _lmCopyReview.Visible = true;
        _lmCopyArt.Texture = _lmImage.Texture;
        _lmCopySource.AddThemeFontSizeOverride("font_size", acrossShafts ? 18 : 24);
        _lmCopyTargets.Visible = !acrossShafts;
        _lmDestPanel.Visible = _lmDestCount.Visible = _lmDestAssignment.Visible = _lmPairing.Visible = acrossShafts;
        if (acrossShafts) OpenFleetDestinations();
        FitLiftManagement();
        _lmScroll.ScrollVertical = 0;
        RefreshFleetCopy();
        Button first = acrossShafts ? _lmDestChecks[0] : _lmCopyGroups["stops"];
        first.GrabFocus();
        Callable.From(() =>
        {
            if (_lmPending == FleetAction.Copy && first.HasFocus()) EnsureFleetFocus(first);
        }).CallDeferred();
    }

    private void CloseFleetCopy()
    {
        _lmCopyReview.Visible = false;
        _lmScroll.FollowFocus = true;
        _lmAcrossShafts = false;
        _lmPickerBar.Visible = _lmWorkspace.Visible = _lmCoveragePanel.Visible = true;
        _lmCopy.Visible = _lmCopyShaft.Visible = true;
        _lmConfirm.Text = "Confirm";
        _lmConfirm.Disabled = false;
        _lmScroll.ScrollVertical = _lmEditorScroll;
        FitLiftManagement();
    }

    private void ToggleFleetCopy(string group)
    {
        if (_lmPending != FleetAction.Copy) return;
        if (!_lmCopySelection.Remove(group)) _lmCopySelection.Add(group);
        RefreshFleetCopy();
    }

    private string[] FleetCopyFields() => _lmCopyGroups.Keys.Where(_lmCopySelection.Contains).ToArray();

    // A compact range still lists every affected floor. Alternating or
    // irregular lists can wrap and scroll without losing any landing.
    private static string FleetCopyFloors(int[] floors)
    {
        var ranges = new List<string>();
        for (int i = 0; i < floors.Length; i++)
        {
            int from = floors[i];
            while (i + 1 < floors.Length && floors[i + 1] == floors[i] + 1) i++;
            ranges.Add(from == floors[i] ? FloorName(from) : $"{FloorName(from)}–{FloorName(floors[i])}");
        }
        return string.Join(", ", ranges);
    }

    private void RefreshFleetCopy()
    {
        foreach (var (field, button) in _lmCopyGroups)
        {
            bool copy = _lmCopySelection.Contains(field);
            string group = field switch { "stops" => "Stopping floors", "standby" => "Standby floors", _ => "On/Off schedule" };
            button.Text = (copy ? "COPY" : "KEEP") + "   ·   " + group;
            button.SetPressedNoSignal(copy);
        }

        if (_lmAcrossShafts) { RefreshShaftCopy(); return; }
        _lmPreviewTitle.Text = "SOURCE SETTINGS    /    SHAFT COVERAGE AFTER COPYING";
        // Always preview the installed roster and the saved source. Do not
        // infer recipients from consecutive slot numbers or a lane handle.
        var plan = _lmCopyPreview = Session.Transport.PreviewCopyCarSettings(_lmBankId, _lmCarId, FleetCopyFields());
        var slots = plan.RecipientSlots;
        _lmCopySource.Text = $"Copy Car {plan.SourceSlot} settings   ·   Shaft {plan.ShaftId}   ·   Bank {_lmBankId}";
        _lmCopyTargets.Text = slots.Length switch
        {
            0 => "No destination cars",
            1 => $"To Car {slots[0]}",
            _ => $"To Cars {string.Join(", ", slots[..^1])} and {slots[^1]}"
        };
        RefreshFleetProjection(plan.Success, plan.Message, slots.Length, plan.Coverage);
    }

    private void RefreshFleetProjection(bool valid, string message, int affected, CarCopyCoverage[] forecast)
    {
        if (!_lmAcrossShafts)
        {
            _lmConfirm.Text = $"Copy to {affected} {(affected == 1 ? "car" : "cars")}";
            _lmConfirm.Disabled = !valid || affected == 0;
        }
        foreach (var (period, title) in _lmCopyPeriod)
        {
            bool now = period == Session.Transport.ActiveStandbyPeriod;
            title.Text = now ? $"{period}  ·  Now" : period.ToString();
            title.AddThemeColorOverride("font_color", now ? new Color("81f4ca") : Ink);
            var projected = forecast.FirstOrDefault(c => c.Period == period);
            bool showSource = !_lmAcrossShafts;
            _lmCopyStatus[period].Visible = showSource;
            if (showSource)
            {
                int? floor = _lmCurrent.StandbySchedule is { } standby ? standby.For(period) : _lmCurrent.StandbyFloor;
                string state = (_lmCurrent.ServiceSchedule?.For(period) ?? true) ? "On" : "Off";
                _lmCopyRoute[period].Text = "Stops   " + FleetCopyFloors(ScheduledFloors(_lmCurrent, period));
                _lmCopyStatus[period].Text = $"Standby   {(floor.HasValue ? FloorName(floor.Value) : "Hold")}     ·     Service   {state}";
            }
            else
            {
                _lmCopyRoute[period].Text = projected == null ? "" : projected.Floors.Length == 0 ?
                    "No scheduled stops" : (valid ? "Stops   " : "Requested   ") + FleetCopyFloors(projected.Floors);
                _lmCopyStatus[period].Visible = projected?.LostFloors.Length > 0;
                if (projected?.LostFloors is { Length: > 0 } lostStops)
                    _lmCopyStatus[period].Text = "Lost floors   " + FleetCopyFloors(lostStops);
            }

            var coverage = _lmCopyCoverage[period];
            string hint = projected?.LostFloors is { Length: > 0 } missing
                ? $"{period}   ·   Lost floors ({missing.Length})\n" +
                    (missing.Length > 75 ? FleetCopyFloors(missing) : string.Join(", ", missing.Select(FloorName))) : "";
            DistrictHints.Set(coverage, hint);
            DistrictHints.Set(_lmCopyRows[period], hint);
            coverage.AccessibilityDescription = hint;
            if (projected == null) { coverage.Text = ""; continue; }
            int n = projected.Cars;
            bool lost = projected.LostFloors.Length > 0;
            string divider = _lmAcrossShafts ? "\n" : "   ·   ";
            coverage.Text = $"{n} {(n == 1 ? "car" : "cars")}{divider}" +
                (n == 0 ? "No service" : !valid && _lmAcrossShafts ? $"{projected.Floors.Length} requested"
                    : $"{projected.Floors.Length} floors served");
            if (lost && !_lmAcrossShafts) coverage.Text += "\nLost floors   " + FleetCopyFloors(projected.LostFloors);
            var tint = new Color(n == 0 ? "ff9a8d" : lost ? "ffc47e" : "81f4ca");
            coverage.AddThemeColorOverride("font_color", tint);
            _lmCopyStatus[period].AddThemeColorOverride("font_color", _lmAcrossShafts ? tint : Muted);
        }
        if (_lmAcrossShafts) return;
        if (!valid) FleetNotice(message, true);
        else if (forecast.Any(c => c.Cars == 0))
            FleetNotice($"No service during {string.Join(", ", forecast.Where(c => c.Cars == 0).Select(c => c.Period))}. Confirm to accept the closure.", true);
        else if (forecast.Any(c => c.LostFloors.Length > 0))
            FleetNotice("The destination will lose service on the floors listed above.", true);
        else FleetNotice("No floors lose service. Ctrl+Enter copies the selected settings.");
    }
}
