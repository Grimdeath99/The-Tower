using Godot;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    // _lmStops is the grid being edited. _lmStopSchedule retains all four
    // independent drafts, including the ones outside the selected tab.
    private StopSchedule? _lmStopSchedule;
    private StandbyPeriod _lmViewedPeriod;
    private Button _lmStopsAllDay = null!, _lmStopsByTime = null!;
    private GridContainer _lmStopHeader = null!, _lmStopBar = null!;
    private readonly Dictionary<StandbyPeriod, Button> _lmStopTabs = [];
    private readonly StyleBoxFlat _lmNowBox = CompactStopBox("123e46", "67ddbf");
    private bool UseAllDayStops => _lmStopSchedule == null && _lmCurrent.StopSchedule != null;
    private int? ViewedStandby => _lmSchedule == null ? _lmHold : _lmSchedule.For(_lmViewedPeriod);

    private static string FleetPeriodHours(StandbyPeriod period) => period switch
    {
        StandbyPeriod.Morning => "06:00 – 11:00",
        StandbyPeriod.Lunch => "11:00 – 15:00",
        StandbyPeriod.Evening => "15:00 – 21:00",
        _ => "21:00 – 06:00"
    };

    private static HBoxContainer FleetModeButtons(Button allDay, Button byTime)
    {
        var modes = Row(3);
        foreach (var b in new[] { allDay, byTime })
        {
            b.ToggleMode = true;
            b.AutowrapMode = TextServer.AutowrapMode.Off;
            b.CustomMinimumSize = new(94, 34);
            b.AddThemeStyleboxOverride("normal", CompactStopBox("0b1c2e", "426586"));
            b.AddThemeStyleboxOverride("pressed", CompactStopBox("194972", "65ccff"));
            b.AddThemeStyleboxOverride("hover_pressed", CompactStopBox("215a84", "81dcff"));
            modes.AddChild(b);
        }
        return modes;
    }

    private void BuildFleetStopModes(VBoxContainer route, HBoxContainer overview)
    {
        _lmStopHeader = new GridContainer { Columns = 2 };
        _lmStopHeader.AddThemeConstantOverride("h_separation", 12);
        _lmStopHeader.AddThemeConstantOverride("v_separation", 6);
        overview.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _lmStopHeader.AddChild(overview);
        _lmStopsAllDay = FleetButton("StopsAllDay", "All day", () => SetTimedStops(false));
        _lmStopsByTime = FleetButton("StopsByTime", "By time", () => SetTimedStops(true));
        _lmStopsAllDay.AccessibilityName = "All-day passenger stops";
        _lmStopsByTime.AccessibilityName = "Passenger stops by time";
        var modes = FleetModeButtons(_lmStopsAllDay, _lmStopsByTime);
        modes.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _lmStopHeader.AddChild(modes);
        route.AddChild(_lmStopHeader);

        _lmStopBar = new GridContainer { Columns = 4 };
        _lmStopBar.AddThemeConstantOverride("h_separation", 6);
        _lmStopBar.AddThemeConstantOverride("v_separation", 6);
        foreach (var period in Enum.GetValues<StandbyPeriod>())
        {
            var tab = FleetButton("Stops" + period, "", () => ViewStopPeriod(period));
            tab.ToggleMode = true;
            tab.CustomMinimumSize = new(0, 34);
            tab.AddThemeFontSizeOverride("font_size", 15);
            tab.AddThemeStyleboxOverride("pressed", _lmServedBox);
            tab.AddThemeStyleboxOverride("hover_pressed", _lmServedBox);
            tab.AddThemeStyleboxOverride("hover", CompactStopBox("1d4162", "69b8da"));
            _lmStopTabs.Add(period, tab);
            _lmStopBar.AddChild(tab);
        }
        route.AddChild(_lmStopBar);
    }

    private void ResetFleetStops()
    {
        _lmServicePreview = null;
        _lmViewedPeriod = Session.Transport.ActiveStandbyPeriod;
        _lmStopSchedule = _lmCurrent.StopSchedule is { } saved
            ? new StopSchedule([.. saved.Morning], [.. saved.Lunch], [.. saved.Evening], [.. saved.Night])
            : null;
        _lmStops.Clear();
        _lmStops.UnionWith(_lmStopSchedule?.For(_lmViewedPeriod) ?? _lmCurrent.Stops);
    }

    private bool StopDraftChanged()
    {
        var saved = _lmCurrent.StopSchedule;
        if (_lmStopSchedule == null) return saved != null || !_lmStops.SetEquals(_lmCurrent.Stops);
        if (saved == null) return true;
        foreach (var period in _lmStopTabs.Keys)
            if (!_lmStopSchedule.For(period).SequenceEqual(saved.For(period))) return true;
        return false;
    }

    private void SetTimedStops(bool timed)
    {
        if (_lmPending != FleetAction.None || _lmFleet.Length == 0) return;
        _lmServicePreview = null;
        if (timed != (_lmStopSchedule != null))
        {
            // Moving back to All day keeps the visible grid, including when
            // the player is viewing a period other than the tower's current one.
            _lmViewedPeriod = Session.Transport.ActiveStandbyPeriod;
            _lmStopSchedule = timed
                ? new StopSchedule([.. _lmStops], [.. _lmStops], [.. _lmStops], [.. _lmStops])
                : null;
        }
        RefreshFleetDraft();
    }

    private void ViewStopPeriod(StandbyPeriod period)
    {
        if (_lmPending != FleetAction.None || _lmStopSchedule == null) return;
        _lmViewedPeriod = period;
        _lmStops.Clear();
        _lmStops.UnionWith(_lmStopSchedule.For(period));
        RefreshFleetDraft();
    }

    private void StoreFleetStops()
    {
        _lmServicePreview = null;
        _lmStopSchedule = _lmStopSchedule?.WithStops(_lmViewedPeriod, [.. _lmStops]);
        RefreshFleetDraft();
    }

    private int[] DraftStops(StandbyPeriod period) => _lmStopSchedule?.For(period) ?? [.. _lmStops];
    private int[] CurrentDraftStops => DraftStops(Session.Transport.ActiveStandbyPeriod);

    private int[] AllDayStandbyChoices()
    {
        if (_lmStopSchedule is not { } routes) return [.. _lmStops];
        return routes.Morning.Intersect(routes.Lunch).Intersect(routes.Evening).Intersect(routes.Night).ToArray();
    }

    private void RefreshFleetStopModes(bool pending)
    {
        var schedule = _lmStopSchedule;
        bool timed = schedule != null;
        _lmStopsAllDay.Disabled = _lmStopsByTime.Disabled = pending;
        _lmStopsAllDay.SetPressedNoSignal(!timed);
        _lmStopsByTime.SetPressedNoSignal(timed);
        _lmStopBar.Visible = timed;
        string count = $"{_lmStops.Count} / {_lmLandings.Length} stops";
        _lmStopCount.Text = timed ? $"{_lmViewedPeriod}   ·   {FleetPeriodHours(_lmViewedPeriod)}   ·   {count}" : count;
        _lmHelp.Text = (timed ? "Select at least two stops per period. " : "Keep the current landing when editing stops. ") +
            (timed && _lmSchedule == null ? "All-day standby requires a stop shared by all four periods." :
             timed ? "S marks standby for the period you are viewing." : "Hold position leaves an idle car where it stopped.");
        if (schedule == null) return;
        foreach (var (period, tab) in _lmStopTabs)
        {
            bool now = period == Session.Transport.ActiveStandbyPeriod;
            int n = schedule.For(period).Length;
            tab.Text = $"{period}  ·  {n}" + (now ? "  ·  Now" : "");
            tab.AccessibilityName = $"{period}, {FleetPeriodHours(period)}, {n} stops" + (now ? ", now" : "");
            tab.Disabled = pending;
            tab.SetPressedNoSignal(period == _lmViewedPeriod);
            tab.AddThemeStyleboxOverride("normal", now ? _lmNowBox : _lmStopBox);
            tab.AddThemeColorOverride("font_color", now ? new Color("81f4ca") : Ink);
            tab.AddThemeColorOverride("font_pressed_color", now ? new Color("81f4ca") : Accent);
        }
    }

    private static int[] ScheduledFloors(CarView car, StandbyPeriod period) =>
        car.StopSchedule?.For(period) ?? car.Stops;

    // Compare each scheduled period with other cars in this shaft only.
    // Group matching losses to keep the warning legible in a compact window.
    private string FleetLoss(FleetAction action)
    {
        var losses = new Dictionary<string, List<StandbyPeriod>>();
        foreach (var period in _lmStopTabs.Keys)
        {
            if (!FleetInService(_lmCurrent, period)) continue;
            var remaining = _lmFleet.Where(c => c.CarId != _lmCarId && FleetInService(c, period))
                .SelectMany(c => ScheduledFloors(c, period)).ToHashSet();
            if (action == FleetAction.Save && DraftService(period)) remaining.UnionWith(DraftStops(period));
            var lost = ScheduledFloors(_lmCurrent, period).Where(f => !remaining.Contains(f)).Order().ToArray();
            if (lost.Length == 0) continue;
            string floors = string.Join(", ", lost.Take(5).Select(FloorName)) + (lost.Length > 5 ? $" and {lost.Length - 5} more" : "");
            if (!losses.TryGetValue(floors, out var group)) losses[floors] = group = [];
            group.Add(period);
        }
        if (losses.Count == 0) return "";
        var details = losses.Select(entry =>
            (entry.Value.Count == 4 ? "All day" : string.Join(", ", entry.Value)) + " · " + entry.Key);
        return $"Shaft {_lmShaftId} loses service on these floors. " + string.Join("   /   ", details)
            + ". Other routes may still serve them.";
    }

    // Planned coverage excludes suspensions but does not extrapolate a power outage.
    private bool FleetInService(CarView car, StandbyPeriod period) =>
        !_lmBank.IsOutOfService && !car.Suspended && (car.ServiceSchedule?.For(period) ?? true);
}
