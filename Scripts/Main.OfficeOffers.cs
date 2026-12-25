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
        $"  ·  {OfferTime(row.DueTick)}  ·  {(row.IsLeased ? row.Occupant : row.Name)}   ›";
    private Window? _offerWindow;
    private Action? _fitPricing;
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

    private LineEdit _pricingSearch = null!;
    private Label _pricingScope = null!, _hiddenPrices = null!;
    private static readonly string[] PriceTabs = ["Offices","Residential","Hotel"];

    private void OpenRenewals(long? requested = null) => OpenPricing(requested,"Offices");

    private void OpenPricing(long? requested = null, string? category = null)
    {
        if (EditingOffers || IsPlanning) return;
        var focus = GetViewport().GuiGetFocusOwner();
        string? origin = _manageControls.FirstOrDefault(e => e.Value == focus).Key;
        var inventory = World.Rooms.Select(r => (r.Id, Tab: GameSession.PriceCategory(Catalog.Get(r.DefinitionId).Operations.Model)))
            .Where(item => item.Tab != null).ToDictionary(item => item.Id,item => item.Tab!);
        if (category == null) requested ??= SelectedId;
        string tab = inventory.GetValueOrDefault(requested ?? 0) ?? category ??
            PriceTabs.FirstOrDefault(t => inventory.ContainsValue(t)) ?? PriceTabs[0];
        var snapshot = Session.RoomOffers(tab);
        var visited = new Dictionary<string, long>();
        var tabs = new Dictionary<string, Button>();
        bool byName = false;
        var rows = new Dictionary<long, Button>();
        var draftPicks = new Dictionary<int, Button>();
        OfficeOffer? selected = null;
        bool submitting = false;
        int matches = 0;
        var win = _offerWindow = new OfficeOfferWindow
        {
            Name = "RenewalOffers", Title = "Room pricing", Borderless = true,
            Exclusive = true, Transient = true, Visible = false,
            Size = new Vector2I(1220, 760).Min((Vector2I)GetViewportRect().Size - new Vector2I(32,32))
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
            var focusStyle = SidebarStyle("00000000","ffc667",1);
            focusStyle.SetBorderWidthAll(2);
            b.AddThemeStyleboxOverride("focus",focusStyle);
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
        var pricingIcon = Glyph("dollar",30,Blue);
        var pricingTitle = Heading("Room pricing",36);
        var switchPane = Action("PriceBack","‹ Units",null);
        top.AddChild(switchPane);
        top.AddChild(pricingIcon);
        top.AddChild(pricingTitle);
        top.AddChild(Space());
        foreach (var group in PriceTabs)
        {
            var tabButton = Action("Prices"+group,group,null);
            tabs[group] = tabButton;
            tabButton.CustomMinimumSize = new(144,42);
            top.AddChild(tabButton);
        }
        top.AddChild(Space());
        var pausedIcon = Glyph("pause",16,Blue);
        var pausedLabel = Text("Clock paused",15,Muted);
        top.AddChild(pausedIcon);
        top.AddChild(pausedLabel);
        var close = Action("Close","  Close   Esc  ",win.Hide);
        top.AddChild(close);
        root.AddChild(top);
        var columns = Row(14);
        columns.SizeFlagsVertical = SizeFlags.ExpandFill;
        root.AddChild(columns);
        var left = Column(8);
        var header = Row();
        var scheduleTitle = Heading("",25);
        header.AddChild(scheduleTitle);
        header.AddChild(Space());
        var count = Text("",15,Accent);
        header.AddChild(count);
        left.AddChild(header);
        var filters = Row(6);
        var search = _pricingSearch = new LineEdit
        {
            Name = "PriceSearch", PlaceholderText = "Type, unit, occupant or status",
            ClearButtonEnabled = true, TextureFilter = TextureFilterEnum.Linear, RightIcon = HudIcon("search",16,Blue),
            SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new(0,40)
        };
        filters.AddChild(search);
        var sort = Action("PriceSort","By event",null);
        sort.CustomMinimumSize = new(104,40);
        filters.AddChild(sort);
        left.AddChild(filters);
        var guide = Row();
        guide.AddChild(Text("Unit  /  Location",14,Muted));
        guide.AddChild(Space());
        guide.AddChild(Text("Listing  /  Next event",14,Muted));
        left.AddChild(guide);
        var list = _offerSchedule = new ScrollContainer
        {
            Name = "Schedule", FollowFocus = true, SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        EnableReportScrolling(list);
        var items = Column(4);
        items.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        list.AddChild(items);
        left.AddChild(list);
        var rail = Surface(left,"0d2034",12,12);
        rail.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        rail.SizeFlagsStretchRatio = .79f;
        columns.AddChild(rail);

        var detail = Column(9);
        var terms = new ScrollContainer
        {
            Name = "PriceTerms", FollowFocus = true,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        detail.SizeFlagsHorizontal = detail.SizeFlagsVertical = SizeFlags.ExpandFill;
        EnableReportScrolling(terms);
        terms.AddChild(detail);
        var sheet = Surface(terms,"0e233a",16,13);
        sheet.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        columns.AddChild(sheet);
        var blank = Column(12);
        blank.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var noMatch = Heading("No matching units",32);
        noMatch.HorizontalAlignment = HorizontalAlignment.Center;
        blank.AddChild(noMatch);
        var emptyHint = Wrap("",16,Muted);
        emptyHint.HorizontalAlignment = HorizontalAlignment.Center;
        blank.AddChild(emptyHint);
        sheet.AddChild(blank);
        var company = Heading("",31);
        company.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var identity = Row();
        company.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        identity.AddChild(company);
        var status = Text("",15,new Color(Green));
        identity.AddChild(Surface(status,"0c323f",10,5));
        detail.AddChild(identity);
        var location = Wrap("",16,Accent);
        detail.AddChild(location);
        var preview = new TextureRect
        {
            Name = "Interior", TextureFilter = TextureFilterEnum.Nearest,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, CustomMinimumSize = new(0,60),
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        detail.AddChild(preview);
        var rents = new GridContainer { Columns = 3 };
        rents.AddThemeConstantOverride("h_separation",6);
        (Label Caption,Label Amount) Rent()
        {
            var cell = Column(3);
            var caption = Text("",14,Muted);
            cell.AddChild(caption);
            var amount = Wrap("",18,Ink);
            cell.AddChild(amount);
            var border = Surface(cell,"091a2c",10,8);
            border.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            rents.AddChild(border);
            return (caption,amount);
        }
        var signed = Rent();
        var basis = Rent();
        var asking = Rent();
        detail.AddChild(rents);
        var title = new BoxContainer();
        var fieldTitle = Heading("",25);
        title.AddChild(fieldTitle);
        title.AddChild(Space());
        var units = Text("",14,Muted);
        title.AddChild(units);
        detail.AddChild(title);
        var controls = Row(6);
        var draft = _offerDraft = new LineEdit
        {
            Name = "PriceAmount", PlaceholderText = "0.00", AccessibilityName = "Daily rent in dollars",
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
        var line = new BoxContainer();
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
        var scope = _pricingScope = Wrap("",15,Accent);
        detail.AddChild(scope);
        var hidden = _hiddenPrices = Wrap("",15,new Color(Gold));
        detail.AddChild(hidden);
        var policy = Wrap("",15,Muted);
        detail.AddChild(policy);
        var feedback = _offerFeedback = Wrap("",15,Muted);
        feedback.CustomMinimumSize = new(0,40);
        detail.AddChild(feedback);
        var buttons = new BoxContainer();
        buttons.AddThemeConstantOverride("separation",8);
        var one = _offerSingle = Action("ApplyOne","Apply to this office",null, true);
        var all = _offerAll = Action("ApplyType","Apply to all of this type (0)",null);
        foreach (var b in new[] {one,all})
        {
            b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            b.CustomMinimumSize = new(0,46);
            b.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            buttons.AddChild(b);
        }
        detail.AddChild(buttons);
        var bottom = Row();
        bottom.AddChild(Glyph("dollar",16,Blue));
        var note = Wrap("",15,Muted);
        note.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        bottom.AddChild(note);

        bottom.AddChild(Text("Enter   Apply one",15,Accent));
        root.AddChild(bottom);

        // Only presentation changes here. Never rebuild a quote, the schedule,
        // or the active LineEdit when the window changes displays.
        bool editing = true;
        void FitPricing()
        {
            if (!win.Visible) return;
            Vector2 space = win.GetVisibleRect().Size;
            bool narrow = space.X < 1100 * UiTextFactor;
            if (narrow && rail.Visible && sheet.Visible && win.GuiGetFocusOwner() is { } current)
                editing = !rail.IsAncestorOf(current);
            bool details = editing && selected != null;
            bool shortWindow = space.Y < 620 * UiTextFactor;
            pricingIcon.Visible = pricingTitle.Visible = !narrow;
            pausedIcon.Visible = pausedLabel.Visible = !narrow && UiTextFactor <= 1.05f;
            foreach (var b in tabs.Values) b.CustomMinimumSize = new(narrow ? 0 : 144,42);
            switchPane.Visible = narrow && selected != null;
            switchPane.Text = details ? "‹ Units" : "Details ›";
            close.Text = narrow ? "Close" : "  Close   Esc  ";
            rail.Visible = !narrow || !details;
            sheet.Visible = !narrow || details;
            bottom.Visible = !shortWindow;
            policy.Visible = shortWindow;
            guide.Visible = !shortWindow;
            title.Vertical = line.Vertical = buttons.Vertical = UiTextFactor > 1.2f && space.X < 960;
            rents.Columns = signed.Amount.Text.Length > 15 || asking.Amount.Text.Length > 15 ? 1 : 3;
            foreach (var row in rows.Values) row.CustomMinimumSize = new(0, ScaledTextSize(78));
            if (win.GuiGetFocusOwner() is { } focusTarget)
            {
                if (terms.IsAncestorOf(focusTarget)) terms.EnsureControlVisible(focusTarget);
                if (list.IsAncestorOf(focusTarget)) list.EnsureControlVisible(focusTarget);
            }
        }
        win.SizeChanged += FitPricing;
        _fitPricing = FitPricing;
        switchPane.Pressed += () =>
        {
            editing = !editing;
            FitPricing();
            if (!editing) search.GrabFocus();
            else if (draft.Editable) draft.GrabFocus();
            else switchPane.GrabFocus();
        };

        void Message(string value, Color color)
        {
            feedback.Text = value;
            feedback.AddThemeColorOverride("font_color",color);
        }
        void Quote()
        {
            bool valid = GameSession.TryParseRoomPrice(draft.Text, out long cents);
            bool enabled = selected?.Editable == true;
            one.Disabled = !enabled || !valid;
            all.Disabled = one.Disabled || matches == 0;
            foreach (var (pct,button) in draftPicks)
            {
                button.Disabled = !enabled;
                bool picked = valid && selected != null && cents == GameSession.OfficePreset(selected.BaseMinor,pct);
                button.AddThemeStyleboxOverride("normal",picked ? Box("1d527e","75d9ff") : Box("122c47","406382"));
            }
            if (selected == null) return;
            meter.Visible = enabled && valid;
            if (!enabled)
            {
                chance.Text = "Sale record";
                due.Text = "Off market";
                var ownership = Session.OwnershipFor(selected.RoomId);
                hint.Text = ownership?.PurchasedAtTick is long purchased
                    ? $"Purchased {OfferTime(purchased)}   ·   One-time sale   ·   No recurring rent"
                    : "This unit has no active listing.";
                Message("The sale is locked. Use the ownership controls to review buyback terms.",Muted);
                return;
            }
            if (!valid)
            {
                chance.Text = "Check amount";
                due.Text = selected.Event + "  " + OfferTime(selected.DueTick);
                hint.Text = "Use digits, optional thousands separators and up to two decimal places.";
                Message("Enter $0 to $92,233,720,368,547,758.07. For example, $1,275.50.",new Color(Gold));
                return;
            }
            var quote = Session.RoomProspect(selected.RoomId,cents);
            string forecast = selected.Model switch
            {
                "Hotel" => "Next booking", "Home" when !selected.IsLeased => "Next intake",
                "Condo" => "Next buyer", _ => selected.IsLeased ? "Renewal" : "Signing"
            };
            chance.Text = $"{forecast} chance    {quote.Chance}%";
            due.Text = quote.DueTick < 0 ? "On hold" : $"{selected.Event}  {OfferTime(quote.DueTick)}";
            meter.Value = quote.Chance;
            fill.BgColor = new(quote.Chance >= 70 ? Green : quote.Chance >= 30 ? Gold : "ff9288");
            hint.Text = string.IsNullOrEmpty(quote.Reason) ? "Based on the proposed price, demand and current conditions." : quote.Reason;
            Message($"Proposed listing    {ExactMoney(cents)}{(selected.Model == "Condo" ? " one-time sale" : "/" + selected.Period)}",Ink);
        }

        void Choose(OfficeOffer? offer, bool focusAmount = true)
        {
            if (rows.TryGetValue(_offerSelected, out var previous)) previous.RemoveThemeStyleboxOverride("normal");
            selected = offer;
            _offerSelected = offer?.RoomId ?? 0;
            bool editable = offer?.Editable == true;
            draft.Editable = editable;
            if (focusAmount) editing = offer != null;
            terms.Visible = offer != null;
            blank.Visible = offer == null;
            title.Visible = controls.Visible = buttons.Visible = editable;
            if (offer == null)
            {
                bool empty = snapshot.Count == 0;
                noMatch.Text = empty ? "No units in this category" : "No matching units";
                emptyHint.Text = empty ? "Build a unit in this category or choose another tab." : "Try another search or clear the search field.";
                draft.Clear();
                preview.Texture = null;
                matches = 0;
                Quote();
                FitPricing();
                if (focusAmount) search.GrabFocus();
                return;
            }
            visited[tab] = offer.RoomId;
            var active = rows[offer.RoomId];
            active.AddThemeStyleboxOverride("normal",Box("194369","6cd8ff"));
            company.Text = offer.Occupant.Length == 0 ? offer.Name : offer.Occupant;
            location.Text = (offer.Occupant.Length == 0 ? "" : offer.Name + "   ·   ") + OfferAddress(offer);
            status.Text = offer.Status;
            var def = Catalog.Get(offer.DefinitionId);
            preview.Texture = Canvas.RoomPreview(def,offer.X,offer.Floor);
            string period = offer.Model == "Condo" ? "sale" : offer.Period;
            signed.Caption.Text = (offer.Model == "Hotel" || offer.Model == "Condo" ? "Agreed" : "Signed") + " / " + period;
            basis.Caption.Text = "Base / " + period;
            asking.Caption.Text = "Listing / " + period;
            signed.Amount.Text = offer.SignedMinor is long rate ? ExactMoney(rate) : "—";
            basis.Amount.Text = ExactMoney(offer.BaseMinor);
            asking.Amount.Text = editable ? ExactMoney(offer.AskingMinor) : "Off market";
            fieldTitle.Text = offer.Model switch { "Hotel" => "Nightly rate", "Condo" => "Sale price", _ => "Daily rent" };
            units.Text = $"USD  /  whole {offer.Unit}";
            draft.AccessibilityName = fieldTitle.Text + " in dollars";
            one.Text = "Apply to this " + offer.Unit;
            draft.Text = editable ? OfferDollars(offer.AskingMinor) : "";
            var group = snapshot.Where(o => o.Editable && o.DefinitionId == offer.DefinitionId).ToArray();
            matches = group.Length;
            int missing = group.Count(o => !rows.ContainsKey(o.RoomId));
            var counts = group.GroupBy(o => o.Status).Select(g => $"{g.Count()} {g.Key.ToLowerInvariant()}");
            scope.Text = editable ? offer.Name + "   ·   " + string.Join("   ·   ",counts) : "Owned units are excluded from bulk changes.";
            hidden.Visible = editable && missing > 0;
            hidden.Text = $"{missing} of {matches} matches hidden by search will also be updated.";
            all.Text = $"Apply to all of this type ({matches})";
            Quote();
            FitPricing();
            if (focusAmount)
            {
                if (editable) { draft.GrabFocus(); draft.SelectAll(); }
                else if (active.IsVisibleInTree()) active.GrabFocus();
                else switchPane.GrabFocus();
            }
            Callable.From(() =>
            {
                if (IsInstanceValid(active) && active.IsInsideTree() && win.Visible) list.EnsureControlVisible(active);
            }).CallDeferred();
        }

        void Populate(long? target, bool focusAmount = true)
        {
            Clear(items);
            rows.Clear();
            string query = search.Text.Trim();
            bool Includes(string value) => value.Contains(query,StringComparison.OrdinalIgnoreCase);
            bool Match(OfficeOffer o)
            {
                if (query.StartsWith('#')) return query == $"#{o.RoomId}";
                return Includes(o.Name) || Includes(o.DefinitionId) || Includes(o.Status) || Includes(o.Occupant) ||
                    Includes(o.Event) || Includes(OfferAddress(o)) || Includes($"{o.Unit} {o.RoomId}") || Includes(o.Model);
            }
            var matchesSearch = snapshot.Where(Match);
            if (byName) matchesSearch = matchesSearch.OrderBy(o => o.Name,StringComparer.OrdinalIgnoreCase).ThenBy(o => o.RoomId);
            var visible = matchesSearch.ToArray();
            scheduleTitle.Text = tab switch { "Hotel" => "Guest rooms", "Residential" => "Homes", _ => "Office suites" };
            count.Text = $"{visible.Length} of {snapshot.Count} units";
            note.Text = policy.Text = tab switch
            {
                "Hotel" => "New bookings only. Confirmed reservations and checked-in guests keep their nightly rate.",
                "Residential" => "New leases, accepted renewals and future sales only. Signed terms and agreed sale prices stay fixed.",
                _ => "New leases and accepted renewals only. Signed rents stay fixed until renewal."
            };
            foreach (var (group,b) in tabs)
                b.AddThemeStyleboxOverride("normal", group == tab ? Box("195583","6ccaff") : Box("122c47","406382"));
            foreach (var o in visible)
            {
                var row = Action("Suite"+o.RoomId,"",() => Choose(o));
                rows[o.RoomId] = row;
                row.RemoveThemeStyleboxOverride("normal");
                row.CustomMinimumSize = new(0,ScaledTextSize(78));
                var content = Column(1);
                var nameLine = Row(5);
                nameLine.AddChild(Glyph(o.Model == "Office" ? "office" : "dollar",17,o.Editable ? Blue : Gold));
                string tenant = o.Occupant.Length == 0 ? o.Name : o.Occupant;
                nameLine.AddChild(Fit(tenant,16,Ink));
                string price = o.Editable ? ExactMoney(o.AskingMinor)+"/"+o.Period : "Sold  "+ExactMoney(o.SignedMinor ?? 0);
                nameLine.AddChild(Text(price,price.Length > 20 ? 13 : 16,new Color(Green)));
                content.AddChild(nameLine);
                content.AddChild(Fit(o.Occupant.Length == 0 ? o.Status : o.Name+"  ·  "+o.Status,14,Muted));
                var footer = Row(4);
                footer.AddChild(Fit(OfferAddress(o),14,Muted));
                string when = o.Editable ? o.Event + "  " + OfferTime(o.DueTick) : o.Event;
                footer.AddChild(Text(when,14,Accent));
                content.AddChild(footer);
                row.AccessibilityName = $"{o.Name}   {o.Occupant}   {o.Status}   {OfferAddress(o)}   {when}   {price}";
                ButtonContent(row,content,11,7);
                items.AddChild(row);
            }
            Choose(visible.FirstOrDefault(o => o.RoomId == target) ?? visible.FirstOrDefault(),focusAmount);
        }

        foreach (var (group,button) in tabs) button.Pressed += () =>
        {
            tab = group;
            search.Text = "";
            snapshot = Session.RoomOffers(tab);
            Populate(visited.GetValueOrDefault(tab));
        };
        search.TextChanged += _ => Populate(_offerSelected,false);
        search.TextSubmitted += _ => Choose(selected);
        sort.Pressed += () =>
        {
            byName = !byName;
            sort.Text = byName ? "By type" : "By event";
            Populate(_offerSelected);
        };

        void Apply(bool bulk)
        {
            if (submitting || !win.Visible || selected?.Editable != true || !GameSession.TryParseRoomPrice(draft.Text,out long value))
            { Quote(); return; }
            submitting = true;
            try
            {
                long id = selected.RoomId;
                var result = EditSession().ApplyRoomOffer(snapshot,id,value,bulk);
                snapshot = Session.RoomOffers(tab);
                Populate(id);
                Message(result.Message,new Color(result.Success ? Green : Gold));
                if ((bulk || !result.Success) && feedback.IsVisibleInTree())
                {
                    feedback.FocusMode = FocusModeEnum.Click;
                    feedback.GrabFocus();
                    terms.EnsureControlVisible(feedback);
                }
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
            _fitPricing = null;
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
        Callable.From(() => { if (IsInstanceValid(win)) FitPricing(); }).CallDeferred();
    }
}
