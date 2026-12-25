using Godot;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    // Null is all-day mode. A schedule whose four values are null is still a
    // timed draft. The panel pauses the tower, so its period cannot drift.
    private StandbySchedule? _lmSchedule;
    private int? FixedStandby => _lmSchedule == null ? _lmHold : null;
    private readonly Dictionary<StandbyPeriod, OptionButton> _lmPeriods = [];
    private readonly Dictionary<StandbyPeriod, Label> _lmPeriodLabels = [];
    private readonly Dictionary<StandbyPeriod, PanelContainer> _lmPeriodCards = [];
    private GridContainer _lmPeriodGrid = null!, _lmModeBar = null!;
    private Button _lmAllDay = null!, _lmByTime = null!;
    private Label _lmTime = null!;
    private readonly Dictionary<OptionButton, int[]> _lmChoiceFloors = [];
    private StyleBoxFlat _lmPeriodNormal = null!, _lmPeriodNow = null!;

    private void BuildFleetStandby(VBoxContainer route)
    {
        _lmModeBar = new GridContainer { Columns = 2 };
        _lmModeBar.AddThemeConstantOverride("h_separation", 12);
        _lmModeBar.AddThemeConstantOverride("v_separation", 6);
        var caption = Row(14);
        caption.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        caption.AddChild(Heading("Standby floor", 18));
        _lmTime = Wrap("", 15, Accent);
        _lmTime.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _lmTime.VerticalAlignment = VerticalAlignment.Center;
        caption.AddChild(_lmTime);
        _lmModeBar.AddChild(caption);
        _lmAllDay = FleetButton("AllDay", "All day", () => SetTimedStandby(false));
        _lmByTime = FleetButton("ByTime", "By time", () => SetTimedStandby(true));
        _lmAllDay.AccessibilityName = "All-day standby";
        _lmByTime.AccessibilityName = "Standby by time";
        _lmModeBar.AddChild(FleetModeButtons(_lmAllDay, _lmByTime));
        route.AddChild(_lmModeBar);
        _lmStandby = FleetChoice("Standby", "All-day standby floor");
        _lmStandby.ItemSelected += index =>
        {
            if (_lmPending != FleetAction.None || _lmSchedule != null) return;
            _lmHold = FloorAtStandbyIndex(_lmStandby, index);
            RefreshFleetDraft();
        };
        route.AddChild(_lmStandby);

        _lmPeriodNormal = Box("0c1c30", "35516f");
        _lmPeriodNow = Box("123e46", "67ddbf");
        foreach (var style in new[] { _lmPeriodNormal, _lmPeriodNow })
            style.ContentMarginLeft = style.ContentMarginRight = 8;
        _lmPeriodGrid = new GridContainer { Columns = 4 };
        _lmPeriodGrid.AddThemeConstantOverride("h_separation", 8);
        _lmPeriodGrid.AddThemeConstantOverride("v_separation", 8);
        foreach (var period in Enum.GetValues<StandbyPeriod>())
        {
            var fields = Column(4);
            var label = Heading(period.ToString(), 16);
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _lmPeriodLabels.Add(period, label);
            fields.AddChild(label);
            string hours = FleetPeriodHours(period);
            fields.AddChild(Wrap(hours, 14, Muted));
            var pick = FleetChoice("Standby" + period, $"{period} standby floor, {hours}");
            pick.CustomMinimumSize = new(0, 34);
            pick.ItemSelected += index =>
            {
                if (_lmPending != FleetAction.None || _lmSchedule == null) return;
                int? value = FloorAtStandbyIndex(pick, index);
                _lmSchedule = period switch
                {
                    StandbyPeriod.Morning => _lmSchedule with { Morning = value },
                    StandbyPeriod.Lunch => _lmSchedule with { Lunch = value },
                    StandbyPeriod.Evening => _lmSchedule with { Evening = value },
                    _ => _lmSchedule with { Night = value }
                };
                RefreshFleetDraft();
            };
            _lmPeriods.Add(period, pick);
            fields.AddChild(pick);
            var card = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            card.AddChild(fields);
            _lmPeriodCards.Add(period, card);
            _lmPeriodGrid.AddChild(card);
        }
        route.AddChild(_lmPeriodGrid);
        route.Resized += FitFleetStandby;
    }

    private void FitFleetStandby()
    {
        if (_lmModeBar == null) return;
        float width = _lmRouteBody.Size.X / UiTextFactor;
        _lmStopHeader.Columns = width >= 560 ? 2 : 1;
        _lmStopBar.Columns = width >= 550 ? 4 : width >= 275 ? 2 : 1;
        _lmModeBar.Columns = width >= 455 ? 2 : 1;
        _lmPeriodGrid.Columns = width >= 550 ? 4 : width >= 275 ? 2 : 1;
    }

    private int? FloorAtStandbyIndex(OptionButton option, long index) =>
        _lmChoiceFloors.TryGetValue(option, out var floors) && index > 0 && index <= floors.Length
            ? floors[(int)index - 1] : null;

    private void SetTimedStandby(bool timed)
    {
        if (_lmPending != FleetAction.None || _lmFleet.Length == 0) return;
        // Switching to All day keeps the active preference, including Hold.
        if (timed) _lmSchedule ??= new(_lmHold, _lmHold, _lmHold, _lmHold);
        else _lmSchedule = null;
        RefreshFleetDraft();
    }

    private string SyncFleetStandby()
    {
        if (_lmSchedule == null)
        {
            if (!_lmHold.HasValue || AllDayStandbyChoices().Contains(_lmHold.Value)) return "";
            _lmHold = null;
            return "Standby reset to Hold position. ";
        }
        // A removed landing clears only its own periods. Keep the remaining
        // choices, even if they are not in use at the current tower time.
        var before = _lmSchedule;
        int? Keep(StandbyPeriod period) => before.For(period) is int f && DraftStops(period).Contains(f) ? f : null;
        var after = _lmStopSchedule == null
            ? before.RetainStops(_lmStops)
            : new StandbySchedule(Keep(StandbyPeriod.Morning), Keep(StandbyPeriod.Lunch),
                Keep(StandbyPeriod.Evening), Keep(StandbyPeriod.Night));
        _lmSchedule = after;
        _lmHold = after.For(Session.Transport.ActiveStandbyPeriod);
        if (after == before) return "";
        var cleared = _lmPeriods.Keys.Where(period => before.For(period) != after.For(period));
        return $"Reset to Hold for {string.Join(", ", cleared)}. ";
    }

    private void RefreshStandbyControls(bool pending)
    {
        bool timed = _lmSchedule != null;
        _lmTime.Text = $"Tower time   {Session.Transport.StandbyTime}";
        _lmAllDay.Disabled = _lmByTime.Disabled = pending;
        _lmAllDay.SetPressedNoSignal(!timed);
        _lmByTime.SetPressedNoSignal(timed);
        _lmStandby.Visible = !timed;
        _lmPeriodGrid.Visible = timed;

        // Only a route change needs to rebuild popup contents. Index 0 is
        // always Hold; negative basements are real floors, just like G.
        void SetChoice(OptionButton option, int[] floors, int? floor, string hold)
        {
            option.Disabled = pending;
            if (!_lmChoiceFloors.TryGetValue(option, out var previous) || !previous.SequenceEqual(floors))
            {
                _lmChoiceFloors[option] = floors;
                option.Clear();
                option.AddItem(hold);
                foreach (var f in floors) option.AddItem(FloorName(f));
            }
            option.Select(floor.HasValue ? Array.IndexOf(floors, floor.Value) + 1 : 0);
        }
        SetChoice(_lmStandby, AllDayStandbyChoices(), _lmHold, "Hold position");
        foreach (var (period, option) in _lmPeriods)
        {
            bool now = period == Session.Transport.ActiveStandbyPeriod;
            _lmPeriodLabels[period].Text = now ? $"{period}  ·  Now" : period.ToString();
            _lmPeriodLabels[period].AddThemeColorOverride("font_color", now ? new Color("81f4ca") : Ink);
            _lmPeriodCards[period].AddThemeStyleboxOverride("panel", now ? _lmPeriodNow : _lmPeriodNormal);
            SetChoice(option, DraftStops(period), _lmSchedule?.For(period), "Hold");
        }
    }
}
