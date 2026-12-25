using Godot;
using System.Globalization;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

// Route modal shortcuts before LineEdit consumes Enter or Escape.
internal partial class LiftPickerWindow : Window
{
    internal Action? Place, Sizing, Manage;
    public override void _Input(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } key) return;
        if ((key.CtrlPressed || key.MetaPressed) && key.Keycode is Key.Enter or Key.KpEnter)
        {
            SetInputAsHandled();
            Place?.Invoke();
        }
        else if (DistrictInput.Match(key, false) == "lift_management")
        {
            SetInputAsHandled();
            Manage?.Invoke();
        }
        else if (key.Keycode == Key.Escape || DistrictInput.Match(key, false) == "elevators")
        {
            SetInputAsHandled();
            Hide();
        }
        else if (key.Keycode == Key.F6 && !key.CtrlPressed && !key.MetaPressed && !key.AltPressed)
        {
            SetInputAsHandled();
            Hide();
            Sizing?.Invoke();
        }
    }
}

public partial class Main
{
    private sealed record LiftPlan(HighCapacityLift Type, int Bottom, int Top, int Lanes, int[] Intermediate, int CarsPerShaft = 1);
    private LiftPlan? _liftPlan;
    private HighCapacityLift _liftType = HighCapacityLift.Large;
    private LiftPickerWindow _liftPicker = null!;
    private Button _liftPickerButton = null!, _liftLocalCard = null!, _liftExpressCard = null!, _liftPlace = null!;
    private LineEdit _liftBottom = null!, _liftTop = null!, _liftLanes = null!, _liftCarsPerShaft = null!, _liftStops = null!;
    private Label _liftWarning = null!, _liftCost = null!, _liftSummary = null!, _liftStopList = null!, _liftCostDetail = null!;
    private GridContainer _liftCards = null!, _liftFields = null!;
    private Control _liftStopRow = null!;
    private ScrollContainer _liftScroll = null!;
    private bool LiftPickerOpen => _liftPicker?.Visible == true;

    private void BuildLiftPicker()
    {
        _liftPicker = new LiftPickerWindow
        {
            Name = "LiftPicker", Title = "Elevators", Theme = Theme, Visible = false,
            Borderless = true, Exclusive = true, Transient = true, Size = new(964, 704),
            Place = ArmLargeBank,
            Manage = ManageFromPicker,
            Sizing = () => Callable.From(OpenInterfaceMenu).CallDeferred()
        };
        var shade = new ColorRect { Color = new("010a18a0"), Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_liftPicker);
        _managementWindows.Add(_liftPicker);
        _liftPicker.CloseRequested += _liftPicker.Hide;
        _liftPicker.SizeChanged += FitLiftPicker;
        _liftPicker.VisibilityChanged += () =>
        {
            shade.Visible = LiftPickerOpen;
            if (LiftPickerOpen) FitLiftPicker();
            RefreshOperationsHud();
        };
        var root = Column(12);
        var shell = Surface(root, "091928", 18, 15);
        _liftPicker.AddChild(shell);
        shell.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var bar = Row(10);
        bar.AddChild(Glyph("lift", 30, "80d5ff"));
        var title = Heading("Bank options", 32);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        bar.AddChild(title);
        bar.AddChild(Glyph("pause", 16, "9ac6e7"));
        bar.AddChild(Text("Paused", 15, Muted));
        var manage = Button("Manage", ManageFromPicker);
        manage.Name = "LiftPickerManage";
        manage.FocusMode = FocusModeEnum.All;
        bar.AddChild(manage);
        var close = Button("Close  ·  Esc", _liftPicker.Hide);
        close.Name = "Close";
        close.FocusMode = FocusModeEnum.All;
        bar.AddChild(close);
        root.AddChild(bar);

        _liftScroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = SizeFlags.ExpandFill, FollowFocus = true
        };
        root.AddChild(_liftScroll);
        var body = Column(12);
        body.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _liftScroll.AddChild(body);
        body.AddChild(Wrap("HIGH CAPACITY     /     RANK 3", 14, Accent));
        _liftCards = new GridContainer { Columns = 2 };
        _liftCards.AddThemeConstantOverride("h_separation", 12);
        _liftCards.AddThemeConstantOverride("v_separation", 10);
        body.AddChild(_liftCards);
        _liftLocalCard = BankCard(HighCapacityLift.Large);
        _liftExpressCard = BankCard(HighCapacityLift.ExpressLarge);

        var inputs = Column(10);
        body.AddChild(Surface(inputs, "102338", 13, 11));
        _liftFields = new GridContainer { Columns = 4 };
        _liftFields.AddThemeConstantOverride("h_separation", 12);
        _liftFields.AddThemeConstantOverride("v_separation", 10);
        inputs.AddChild(_liftFields);
        LineEdit Entry(Container parent, string label, string name, string value, int limit, int maximum = 0)
        {
            var col = Column(4);
            col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            col.AddChild(Wrap(label, 15, Muted));
            var field = new LineEdit
            {
                Name = name, Text = value, SelectAllOnFocus = true, MaxLength = limit,
                CustomMinimumSize = new(0, 38), AccessibilityName = label
            };
            field.AddThemeStyleboxOverride("normal", Box("081828", "476989"));
            field.AddThemeStyleboxOverride("focus", Box("0c2236", "72d6ff"));
            field.TextChanged += _ => RefreshLiftQuote();
            if (maximum == 0) col.AddChild(field);
            else
            {
                var row = Row(4);
                field.Alignment = HorizontalAlignment.Center;
                field.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                Button StepButton(int delta)
                {
                    string action = delta < 0 ? "Decrease" : "Increase";
                    var step = Button(delta < 0 ? "−" : "+", () =>
                    {
                        int current = int.TryParse(field.Text, out int n) ? Math.Clamp(n, 1, maximum) : 1;
                        field.Text = Math.Clamp(current + delta, 1, maximum).ToString(CultureInfo.InvariantCulture);
                        field.EmitSignal(LineEdit.SignalName.TextChanged, field.Text);
                    });
                    step.Name = action + name;
                    step.AccessibilityName = $"{action} {label}";
                    step.FocusMode = FocusModeEnum.All;
                    step.CustomMinimumSize = new(38, 38);
                    return step;
                }
                var less = StepButton(-1);
                var more = StepButton(1);
                void Limits(string input)
                {
                    bool parsed = int.TryParse(input, out int number);
                    less.Disabled = parsed && number == 1;
                    more.Disabled = parsed && number == maximum;
                }
                field.TextChanged += Limits;
                Limits(value);
                row.AddChild(less);
                row.AddChild(field);
                row.AddChild(more);
                col.AddChild(row);
            }
            parent.AddChild(col);
            return field;
        }
        _liftBottom = Entry(_liftFields, "Bottom  ·  B1 = −1, G = 0", "BottomFloor", "0", 10);
        _liftTop = Entry(_liftFields, "Top floor", "TopFloor", "5", 10);
        _liftLanes = Entry(_liftFields, "Shafts  ·  1–4", "Lanes", "1", 10, 4);
        _liftCarsPerShaft = Entry(_liftFields, "Cars per shaft  ·  1–8", "CarsPerShaft", "1", 10, 8);
        _liftStops = Entry(inputs, "Intermediate stops  ·  Comma separated", "IntermediateStops", "", 256);
        _liftStops.PlaceholderText = "Example 10, 20  ·  Leave empty for direct service";
        _liftStopRow = _liftStops.GetParent<Control>();

        var breakdown = Column(6);
        body.AddChild(Surface(breakdown, "102338", 13, 11));
        _liftSummary = Wrap("", 17, Ink);
        _liftStopList = Wrap("", 15, Accent);
        _liftCostDetail = Wrap("", 15, Muted);
        breakdown.AddChild(_liftSummary);
        breakdown.AddChild(_liftStopList);
        breakdown.AddChild(_liftCostDetail);
        body.AddChild(Wrap("Cars share the same shaft and machinery. Add shafts to widen the bank. Open lobby levels have no landings.", 15, Muted));

        _liftWarning = Wrap("", 15, Accent);
        root.AddChild(_liftWarning);
        var footer = Row(10);
        var cost = Column(2);
        cost.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        cost.AddChild(Wrap("CONSTRUCTION TOTAL", 13, Muted));
        _liftCost = Heading("", 27);
        _liftCost.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        cost.AddChild(_liftCost);
        footer.AddChild(cost);
        _liftPlace = Button("Place shaft", ArmLargeBank, "Confirm a bay in the tower to pay for construction.");
        _liftPlace.Name = "PlaceShaft";
        _liftPlace.CustomMinimumSize = new(204, 48);
        _liftPlace.AddThemeStyleboxOverride("normal", Box("195884", "68c6ff"));
        _liftPlace.AddThemeStyleboxOverride("hover", Box("246995", "94dfff"));
        _liftPlace.AddThemeStyleboxOverride("pressed", Box("17426a", "94dfff"));
        _liftPlace.AddThemeStyleboxOverride("disabled", Box("182a3e", "405970"));
        _liftPlace.FocusMode = FocusModeEnum.All;
        footer.AddChild(_liftPlace);
        root.AddChild(footer);
    }

    private Button BankCard(HighCapacityLift type)
    {
        var card = Button("", () => { _liftType = type; RefreshLiftQuote(); });
        card.Name = type.Id;
        card.FocusMode = FocusModeEnum.All;
        string footprint = $"{type.Width} × 1 bays per shaft";
        card.AccessibilityName = $"{type.Name}, {footprint}";
        card.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        card.ToggleMode = true;
        card.AddThemeStyleboxOverride("normal", Box("12263b", "355774"));
        card.AddThemeStyleboxOverride("hover", Box("1b3853", "6596c1"));
        card.AddThemeStyleboxOverride("pressed", Box("183d61", "6ed8ff"));
        card.AddThemeStyleboxOverride("hover_pressed", Box("1e496c", "99e3ff"));
        // Size the card from its two columns. The artwork keeps square pixels.
        var content = Row(10);
        var sprite = new TextureRect
        {
            Texture = HighLiftArt.Preview(type.Express), CustomMinimumSize = new(123, 80),
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, TextureFilter = TextureFilterEnum.Nearest
        };
        content.AddChild(sprite);
        var details = Column(4);
        details.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var name = Wrap(type.Name, 18, Ink);
        name.AddThemeFontOverride("font", HeadingFont);
        details.AddChild(name);
        string speed = type.Express ? "3 floors/min" : "1 floor/min";
        details.AddChild(Wrap($"{type.Capacity} seats per car   ·   {speed}", 16, Accent));
        details.AddChild(Wrap($"{type.DoorTicks / 60} min doors   ·   {type.Power} kW per car", 14, Muted));
        details.AddChild(Wrap($"{(type.Express ? "Selected stops" : "Every floor")}   ·   {footprint}", 14, new Color("90ebbf")));
        content.AddChild(details);
        var pad = new MarginContainer();
        foreach (var side in new[] { "left", "right", "top", "bottom" }) pad.AddThemeConstantOverride($"margin_{side}", 12);
        pad.AddChild(content);
        // Both children fill the same cell. The button receives all pointer input.
        var cell = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        cell.AddChild(card);
        cell.AddChild(pad);
        pad.MouseFilter = MouseFilterEnum.Ignore;
        foreach (var child in pad.FindChildren("*", "Control", true, false).OfType<Control>()) child.MouseFilter = MouseFilterEnum.Ignore;
        _liftCards.AddChild(cell);
        return card;
    }

    private void FitLiftPicker()
    {
        if (!LiftPickerOpen || _liftCards == null) return;
        float width = _liftPicker.Size.X / _liftPicker.ContentScaleFactor;
        _liftCards.Columns = width >= 735 * Math.Min(UiTextFactor, 1.15f) ? 2 : 1;
        _liftFields.Columns = width >= 800 * UiTextFactor ? 4 : width >= 450 * UiTextFactor ? 2 : 1;
        _liftPlace.Text = width < 640 * UiTextFactor ? "Place shaft" : $"Place shaft    {DistrictInput.CommandLabel}+Enter";
    }

    private void ManageFromPicker()
    {
        _liftPicker.Hide();
        Callable.From(() => OpenLiftManagement()).CallDeferred();
    }

    private void OpenLiftPicker()
    {
        if (BlocksWorldInput) return;
        if (IsPlanning) { SetStatus("Finish or discard the blueprint before placing elevators."); return; }
        SetTool("select");
        CloseAnalytics();
        ShowBuildCategory("Transport");
        _finderPanel.Hide();
        if (_liftPicker == null) BuildLiftPicker();
        RefreshLiftQuote();
        _liftPicker!.PopupCentered();
        (_liftType.Express ? _liftExpressCard : _liftLocalCard).GrabFocus();
        _liftScroll.ScrollVertical = 0;
    }

    private LiftPlan? ReadLiftPlan(out string error)
    {
        static bool Number(string s, out int value) => int.TryParse(s.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
        if (!Number(_liftBottom.Text, out int bottom) || !Number(_liftTop.Text, out int top))
        { error = "Use whole floor numbers. Enter 0 for G or −1 for B1."; return null; }
        if (!Number(_liftLanes.Text, out int lanes) || lanes is < 1 or > 4)
        { error = "Enter 1 to 4 shafts."; return null; }
        if (!Number(_liftCarsPerShaft.Text, out int cars) || cars is < 1 or > 8)
        { error = "Enter 1 to 8 cars per shaft."; return null; }
        List<int> intermediate = [];
        if (_liftType.Express && _liftStops.Text.Trim().Length != 0)
        {
            foreach (var item in _liftStops.Text.Split(','))
            {
                if (!Number(item, out var stop))
                { error = "Use comma-separated floor numbers or leave the stops empty for direct service."; return null; }
                intermediate.Add(stop);
            }
            intermediate.Sort();
        }
        var plan = new LiftPlan(_liftType, bottom, top, lanes, intermediate.ToArray(), cars);
        error = LiftRangeError(plan, bottom, top);
        return error.Length == 0 ? plan : null;
    }

    private static string LiftRangeError(LiftPlan plan, int bottom, int top)
    {
        if (top <= bottom) return "Place the top stop above the bottom stop.";
        if (bottom < ConstructionWorld.MinFloor || top > ConstructionWorld.MaxFloor)
            return $"Choose floors between {FloorName(ConstructionWorld.MinFloor)} and {FloorName(ConstructionWorld.MaxFloor)}.";
        if (!plan.Type.Express) return "";
        int last = bottom;
        foreach (var floor in plan.Intermediate)
        {
            if (floor <= bottom || floor >= top) return $"Intermediate stops must be between {bottom} and {top}.";
            if (floor <= last) return "Choose each express stop only once.";
            last = floor;
        }
        return "";
    }

    private void RefreshLiftQuote()
    {
        _liftExpressCard.SetPressedNoSignal(_liftType.Express);
        _liftLocalCard.SetPressedNoSignal(!_liftType.Express);
        _liftStopRow.Visible = _liftType.Express;
        var plan = ReadLiftPlan(out string error);
        if (plan != null)
        {
            var (type, bottom, top, lanes, intermediate, carsPerShaft) = plan;
            var price = type.CostMinor(bottom, top, lanes, carsPerShaft);
            int levels = top - bottom + 1;
            int cars = lanes * carsPerShaft;
            _liftCost.Text = Money(price);
            string shafts = lanes == 1 ? "1 shaft" : $"{lanes} shafts";
            string fleet = cars == 1 ? "1 car" : $"{cars} cars";
            _liftSummary.Text = $"{shafts}   ·   {fleet}   ·   {cars * type.Capacity} seats   ·   {lanes * type.Width} bays × {levels} levels";
            string stops = type.Express
                ? $"{intermediate.Length + 2} stops   ·   " + string.Join("  →  ", new[] { bottom }.Concat(intermediate).Append(top).Select(FloorName))
                : $"Every landing from {FloorName(bottom)} to {FloorName(top)}";
            _liftStopList.Text = $"{stops}   ·   Auto machinery on {FloorName(top + 1)}";
            _liftCostDetail.Text = $"{type.Power * cars} kW   ·   {Money(type.DailyUpkeepMinor * cars)}/day upkeep" +
                $"\nCars {Money(type.CarMinor * cars)}   ·   Shafts {Money(type.ShaftLevelMinor * levels * lanes)}   ·   Machinery {Money(type.MachineryMinor * lanes)}";
            if (!Session.LargeBanksUnlocked) error = World.Rank < 3 ? "Reach Rank 3 to build high-capacity elevators."
                : "Expansion is currently restricted. Check your district status.";
            else if (top >= Session.PermitLevels) error = $"Your permit allows a top stop of {FloorName(Session.PermitLevels - 1)}.";
            else if (bottom < -Session.BasementLevels) error = "Below the permitted basement depth.";
            else if (World.CashMinor < price) error = $"Insufficient funds. Available balance is {Money(World.CashMinor)}.";
        }
        else
        {
            _liftCost.Text = "—";
            _liftSummary.Text = "Check your bank settings.";
            _liftStopList.Text = _liftCostDetail.Text = "";
        }
        _liftWarning.Text = error.Length > 0 ? error : $"Available {Money(World.CashMinor)}   ·   Payment on placement";
        _liftWarning.AddThemeColorOverride("font_color", error.Length > 0 ? new Color("ffb29c") : new Color("91ebbc"));
        _liftPlace.Disabled = error.Length > 0;
    }

    private void ArmLargeBank()
    {
        RefreshLiftQuote();
        if (_liftPlace.Disabled || ReadLiftPlan(out _) is not { } plan) return;
        _liftPicker.Hide();
        SetTool(plan.Type.Id);
        if (ActiveTool != plan.Type.Id) return;
        _liftPlan = plan;
        SetStatus($"Click a bay or drag vertically. Left / Right to move, Enter to build, {BoundKey("elevators")} to edit. Esc cancels.");
        Canvas.StartLiftColumn();
    }

    internal bool PlacingLargeBank => _liftPlan != null && ActiveTool == _liftPlan.Type.Id;
    internal TransportDraft LiftColumn(int x) => new(ActiveTool, x, _liftPlan!.Bottom, _liftPlan.Top);
    private CommandResult PreviewLiftColumn(TransportDraft draft)
    {
        if (draft.MinFloor == draft.MaxFloor) return new(false, "Drag up or down to another floor.");
        var plan = _liftPlan ?? new LiftPlan(HighCapacityLift.Find(draft.Tool)!, draft.MinFloor, draft.MaxFloor, 1, []);
        var error = LiftRangeError(plan, draft.MinFloor, draft.MaxFloor);
        if (error.Length > 0) return new(false, error);
        return Session.PreviewLargeBank(DraftBank(draft));
    }
}
