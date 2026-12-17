using Godot;
using System.Globalization;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

// Handle Escape inside the modal viewport before LineEdit consumes it to clear focus.
internal partial class OfficeOfferWindow : Window
{
    public override void _Input(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }) return;
        SetInputAsHandled();
        Hide();
    }
}

public partial class Main
{
    private Button _reportOffer = null!;
    private long? _reportOfferId;
    private string OfferNotice(OfficeOffer row) => (row.IsLeased ? "Renewal due" : "Next listing") +
        $"  ·  {OfferTime(row.DueTick)}  ·  {(row.IsLeased ? row.Company : row.Name)}   ›";
    private Window? _offerWindow;
    private Button _offerEntry = null!, _offerSingle = null!, _offerAll = null!;
    private LineEdit _offerDraft = null!;
    private ScrollContainer _offerSchedule = null!;
    private Label _offerFeedback = null!, _offerDue = null!, _offerChance = null!;
    private long _offerSelected;
    private bool EditingOffers => _offerWindow?.Visible == true;
    private static string OfferDollars(long cents) => (cents / 100m).ToString("0.##", CultureInfo.InvariantCulture);
    private string OfferAddress(OfficeOffer o)
        => $"{OfficeSpan(o.Floor, Catalog.Get(o.DefinitionId).Height)}  ·  Bay {o.X + 1}  ·  #{o.RoomId}";

    private string OfferTime(long tick)
    {
        if (tick < 0 || tick == long.MaxValue) return "On hold";
        long seconds = tick + Session.ClockOriginSeconds;
        return $"D{seconds / 86400 + 1}  {seconds / 3600 % 24:00}:{seconds / 60 % 60:00}";
    }

    private void OpenRenewals(long? requested = null)
    {
        if (EditingOffers || IsPlanning) return;
        var focus = GetViewport().GuiGetFocusOwner();
        string? origin = _manageControls.FirstOrDefault(e => e.Value == focus).Key;
        var snapshot = Session.OfficeOffers();
        var rows = new Dictionary<long, Button>();
        var draftPicks = new Dictionary<int, Button>();
        OfficeOffer? selected = null;
        bool submitting = false;
        int matches = 0;
        var win = _offerWindow = new OfficeOfferWindow
        {
            Name = "RenewalOffers", Title = "Office renewal offers", Borderless = true,
            Exclusive = true, Transient = true, Visible = false,
            Size = new Vector2I(1140, 700).Min((Vector2I)GetViewportRect().Size - new Vector2I(32,32))
        };
        var veil = new ColorRect { Color = new Color("020e1fb8") };
        AddChild(veil);
        veil.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(win);
        _managementWindows.Add(win);

        Button Action(string key, string caption, System.Action? action, bool primary = false)
        {
            var b = new Button { Text = caption, MouseDefaultCursorShape = CursorShape.PointingHand,
                CustomMinimumSize = new Vector2(0,38) };
            if (action != null) b.Pressed += action;
            b.Name = key;
            b.FocusMode = FocusModeEnum.All;
            b.AddThemeFontSizeOverride("font_size", 16);
            b.AddThemeStyleboxOverride("normal", primary ? Box("195583","6ccaff") : Box("122c47","406382"));
            b.AddThemeStyleboxOverride("hover",Box("21547e","79daff"));
            b.AddThemeStyleboxOverride("pressed",Box("16456d","8ee8ff"));
            return b;
        }

        static Label Fit(string value, int size, Color tint)
        {
            var label = Text(value, size, tint);
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            return label;
        }

        var root = Column(12);
        var frame = Surface(root,"091929",18,16);
        win.AddChild(frame);
        frame.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var top = Row(12);
        top.AddChild(Glyph("office",34,Blue));
        top.AddChild(Heading("Renewal offers",36));
        top.AddChild(Space());
        top.AddChild(Glyph("pause",16,Blue));
        top.AddChild(Text("Clock paused",15,Muted));
        var close = Action("Close","  Close   Esc  ",win.Hide);
        top.AddChild(close);
        root.AddChild(top);
        var columns = Row(14);
        columns.SizeFlagsVertical = SizeFlags.ExpandFill;
        root.AddChild(columns);
        var left = Column(8);
        var header = Row();
        header.AddChild(Heading("Office schedule",25));
        header.AddChild(Space());
        var count = Text("",15,Accent);
        header.AddChild(count);
        left.AddChild(header);
        var guide = Row();
        guide.AddChild(Text("Tenant  /  Location",14,Muted));
        guide.AddChild(Space());
        guide.AddChild(Text("Daily ask  /  Next event",14,Muted));
        left.AddChild(guide);
        var list = _offerSchedule = new ScrollContainer
        {
            Name = "Schedule", FollowFocus = true, SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        var items = Column(4);
        items.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        list.AddChild(items);
        left.AddChild(list);
        var rail = Surface(left,"0d2034",12,12);
        rail.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        rail.SizeFlagsStretchRatio = .79f;
        columns.AddChild(rail);

        var detail = Column(9);
        var sheet = Surface(detail,"0e233a",16,13);
        sheet.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        columns.AddChild(sheet);
        var company = Heading("",31);
        company.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        detail.AddChild(company);
        var location = Fit("",16,Accent);
        detail.AddChild(location);
        var preview = new TextureRect
        {
            Name = "Interior", TextureFilter = TextureFilterEnum.Nearest,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, CustomMinimumSize = new(0,60),
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        detail.AddChild(preview);
        var rents = Row(6);
        Label Rent(string caption)
        {
            var cell = Column(3);
            cell.AddChild(Text(caption,14,Muted));
            var amount = Fit("",18,Ink);
            cell.AddChild(amount);
            var border = Surface(cell,"091a2c",10,8);
            border.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            rents.AddChild(border);
            return amount;
        }
        var signed = Rent("Signed / day");
        var basis = Rent("Base / day");
        var asking = Rent("Current ask / day");
        detail.AddChild(rents);
        var title = Row();
        title.AddChild(Heading("Daily offer",25));
        title.AddChild(Space());
        title.AddChild(Text("USD  /  whole office",14,Muted));
        detail.AddChild(title);
        var controls = Row(6);
        var draft = _offerDraft = new LineEdit
        {
            Name = "DailyAmount", PlaceholderText = "0.00", AccessibilityName = "Daily rent in dollars",
            SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new(0,43),
            SelectAllOnFocus = true, KeepEditingOnTextSubmit = true
        };
        draft.AddThemeFontSizeOverride("font_size",20);
        draft.AddThemeStyleboxOverride("normal",Box("081727","568aba"));
        controls.AddChild(draft);
        foreach (int pct in new[] {80,100,120})
        {
            var b = Action("Pick"+pct, pct+"%", null);
            b.CustomMinimumSize = new(69,43);
            draftPicks[pct] = b;
            controls.AddChild(b);
        }
        detail.AddChild(controls);
        var outcome = Column(5);
        var line = Row();
        var chance = _offerChance = Text("",17,Ink);
        line.AddChild(chance);
        line.AddChild(Space());
        var due = _offerDue = Text("",15,Muted);
        line.AddChild(due);
        outcome.AddChild(line);
        var meter = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new(0,6) };
        meter.AddThemeStyleboxOverride("background",new StyleBoxFlat { BgColor = new("243d58") });
        var fill = new StyleBoxFlat { BgColor = new(Green) };
        meter.AddThemeStyleboxOverride("fill",fill);
        outcome.AddChild(meter);
        var hint = Wrap("",14,Muted);
        outcome.AddChild(hint);
        detail.AddChild(Surface(outcome,"091a2b",10,9));
        var scope = Fit("",15,Accent);
        detail.AddChild(scope);
        var feedback = _offerFeedback = Wrap("",15,Muted);
        feedback.CustomMinimumSize = new(0,40);
        detail.AddChild(feedback);
        var buttons = Row(8);
        var one = _offerSingle = Action("ApplyOne","Apply to this office",null, true);
        var all = _offerAll = Action("ApplyType","Apply to all of this type (0)",null);
        foreach (var b in new[] {one,all})
        {
            b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            b.CustomMinimumSize = new(0,46);
            buttons.AddChild(b);
        }
        detail.AddChild(buttons);
        var bottom = Row();
        bottom.AddChild(Glyph("dollar",16,Blue));
        bottom.AddChild(Text("Signed rent stays fixed until renewal. Vacancies use the new offer immediately.",15,Muted));
        bottom.AddChild(Space());
        bottom.AddChild(Text("Enter   Apply one",15,Accent));
        root.AddChild(bottom);

        void Message(string value, Color color)
        {
            feedback.Text = value;
            feedback.AddThemeColorOverride("font_color",color);
        }
        void Quote()
        {
            bool valid = GameSession.TryParseOfficeRent(draft.Text, out long cents);
            bool enabled = selected?.Editable == true;
            one.Disabled = !enabled || !valid;
            all.Disabled = one.Disabled || matches == 0;
            foreach (var (pct,button) in draftPicks)
            {
                button.Disabled = !enabled;
                bool picked = valid && selected != null && cents == GameSession.OfficePreset(selected.BaseMinor,pct);
                button.AddThemeStyleboxOverride("normal",picked ? Box("1d527e","75d9ff") : Box("122c47","406382"));
            }
            if (selected == null || !valid)
            {
                chance.Text = "No estimate";
                due.Text = "";
                hint.Text = "Enter a daily amount to preview the next decision.";
                meter.Value = 0;
                Message(selected == null ? "Build an office to make a renewal offer."
                    : "Enter $0 to $92,233,720,368,547,758.07 with at most two decimal places. Check the commas and decimal point.",new Color(Gold));
                return;
            }
            var quote = Session.OfficeProspect(selected.RoomId,cents);
            chance.Text = (selected.IsLeased ? "Renewal" : "Signing") + $" chance    {quote.Chance}%";
            due.Text = (selected.IsLeased ? "Review  " : "Next offer  ") + OfferTime(quote.DueTick);
            meter.Value = quote.Chance;
            fill.BgColor = new(quote.Chance >= 70 ? Green : quote.Chance >= 30 ? Gold : "ff9288");
            hint.Text = string.IsNullOrEmpty(quote.Reason) ? "Based on the current price, demand and office conditions." : quote.Reason;
            Message(enabled ? $"Proposed rent   {ExactMoney(cents)} per day" : selected.Reason,enabled ? Ink : new Color(Gold));
        }

        void Choose(OfficeOffer? offer)
        {
            if (rows.TryGetValue(_offerSelected, out var previous)) previous.RemoveThemeStyleboxOverride("normal");
            selected = offer;
            _offerSelected = offer?.RoomId ?? 0;
            draft.Editable = offer?.Editable == true;
            if (offer == null)
            {
                company.Text = "No offices yet";
                location.Text = "The schedule will show built offices in this tower.";
                signed.Text = basis.Text = asking.Text = "—";
                scope.Text = "No matching offices";
                draft.Clear();
                preview.Texture = null;
                matches = 0;
                Quote();
                close.GrabFocus();
                return;
            }
            var active = rows[offer.RoomId];
            active.AddThemeStyleboxOverride("normal",Box("194369","6cd8ff"));
            company.Text = offer.IsLeased ? offer.Company : "Vacant office";
            location.Text = offer.Name + "   ·   " + OfferAddress(offer);
            var def = Catalog.Get(offer.DefinitionId);
            preview.Texture = Canvas.RoomPreview(def,offer.X,offer.Floor);
            signed.Text = offer.SignedMinor is long rate ? ExactMoney(rate) : "—";
            basis.Text = ExactMoney(offer.BaseMinor);
            asking.Text = ExactMoney(offer.AskingMinor);
            asking.TooltipText = asking.Text;
            asking.AddThemeFontSizeOverride("font_size",asking.Text.Length > 16 ? 12 : 18);
            draft.Text = OfferDollars(offer.AskingMinor);
            var group = snapshot.Where(o => o.DefinitionId == offer.DefinitionId).ToArray();
            matches = group.Length;
            int leased = group.Count(o => o.IsLeased);
            scope.Text = $"{offer.Name}   ·   {leased} leased   ·   {matches - leased} vacant";
            all.Text = $"Apply to all of this type ({matches})";
            Quote();
            draft.GrabFocus();
            draft.SelectAll();
            Callable.From(() =>
            {
                if (IsInstanceValid(active) && active.IsInsideTree() && win.Visible) list.EnsureControlVisible(active);
            }).CallDeferred();
        }

        void Populate(long? target)
        {
            Clear(items);
            rows.Clear();
            count.Text = $"{snapshot.Count(o => o.IsLeased)} leased   ·   {snapshot.Count(o => !o.IsLeased)} vacant";
            if (snapshot.Count == 0) items.AddChild(Wrap("No office renewals or vacancies are scheduled.",16,Muted));
            foreach (var o in snapshot)
            {
                var row = Action("Suite"+o.RoomId,"",() => Choose(o));
                rows[o.RoomId] = row;
                row.RemoveThemeStyleboxOverride("normal");
                row.CustomMinimumSize = new(0,78);
                var content = Column(1);
                var nameLine = Row(5);
                nameLine.AddChild(Glyph(o.IsLeased ? "office" : "dollar",17,o.IsLeased ? Blue : Gold));
                string tenant = o.IsLeased ? o.Company : "Vacant";
                nameLine.AddChild(Fit(tenant,16,o.IsLeased ? Ink : new Color(Gold)));
                nameLine.AddChild(Text(ExactMoney(o.AskingMinor),o.AskingMinor > 99999999999 ? 13 : 16,new Color(Green)));
                content.AddChild(nameLine);
                content.AddChild(Fit(o.Name,14,Muted));
                var footer = Row(4);
                footer.AddChild(Fit(OfferAddress(o),14,Muted));
                footer.AddChild(Text((o.IsLeased ? "Review  " : "Offer  ") + OfferTime(o.DueTick),14,Accent));
                content.AddChild(footer);
                row.AccessibilityName = $"{tenant}   {o.Name}   {OfferAddress(o)}   {OfferTime(o.DueTick)}   {ExactMoney(o.AskingMinor)}";
                ButtonContent(row,content,11,7);
                items.AddChild(row);
            }
            Choose(snapshot.FirstOrDefault(o => o.RoomId == target) ?? snapshot.FirstOrDefault());
        }

        void Apply(bool bulk)
        {
            if (submitting || !win.Visible || selected == null || !GameSession.TryParseOfficeRent(draft.Text,out long value))
            { Quote(); return; }
            submitting = true;
            try
            {
                long id = selected.RoomId;
                var result = Session.ApplyOfficeOffer(snapshot,id,value,bulk);
                snapshot = Session.OfficeOffers();
                Populate(id);
                Message(result.Message,new Color(result.Success ? Green : Gold));
                if (!result.Success) return;
                ApplyOperation(result);
                if (Managing) RefreshManage();
                if (AnalyticsOpen) RenderAnalytics();
            }
            finally { submitting = false; }
        }

        foreach (var (pct,button) in draftPicks) button.Pressed += () =>
        {
            if (selected == null) return;
            draft.Text = OfferDollars(GameSession.OfficePreset(selected.BaseMinor, pct));
            Quote();
            draft.GrabFocus();
            draft.SelectAll();
        };
        one.Pressed += () => Apply(false);
        all.Pressed += () => Apply(true);
        draft.TextChanged += _ => Quote();
        draft.TextSubmitted += _ => Apply(false);
        win.CloseRequested += win.Hide;
        win.VisibilityChanged += () =>
        {
            if (win.Visible) return;
            veil.QueueFree();
            _managementWindows.Remove(win);
            _offerWindow = null;
            win.QueueFree();
            Callable.From(() =>
            {
                var back = IsInstanceValid(focus) && focus!.IsInsideTree() ? focus :
                    origin != null ? _manageControls.GetValueOrDefault(origin) : null;
                if (IsInstanceValid(back) && back!.IsVisibleInTree()) back.GrabFocus();
            }).CallDeferred();
        };
        win.PopupCentered();
        Populate(requested);
    }
}
