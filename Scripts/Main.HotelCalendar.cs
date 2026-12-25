using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private Window? _stayWindow;
    private static bool ActiveStay(HotelBooking b) => b.Status is HotelBookingStatus.Scheduled
        or HotelBookingStatus.Reserved or HotelBookingStatus.CheckedIn;
    private long StayStart(HotelBooking b) => b.Plan?.ArrivalDay ?? (b.ReservedAt+Session.ClockOriginSeconds)/86400+1;
    private string StayDates(HotelBooking b) => $"D{StayStart(b)} – D{StayStart(b)+b.Nights}";
    private static string StayExtras(HotelBooking b) => string.Join("  ·  ", new[]
    {
        b.SeparateBeds ? "Separate beds" : "Sharing allowed", b.StepFree ? "Step-free" : "",
        b.Breakfast ? "Breakfast" : "", b.Club ? "Club" : ""
    }.Where(part => part.Length != 0));

    private void OpenStayCalendar(long? initial = null)
    {
        if (_stayWindow != null || IsPlanning) return;
        var rooms = World.Rooms.Where(r => _rules.For(r.DefinitionId)?.Model == "Hotel")
            .OrderBy(r => r.Floor).ThenBy(r => r.X).ToArray();
        if (rooms.Length == 0) { SetStatus("Build a guest room or suite first."); return; }
        var focus = GetViewport().GuiGetFocusOwner();
        long roomId = initial ?? rooms[0].Id;
        if (!rooms.Any(r => r.Id == roomId)) roomId = rooms[0].Id;
        var win = _stayWindow = new OfficeOfferWindow
        {
            Name = "StayCalendar", Title = "Hotel reservations", Borderless = true,
            Exclusive = true, Transient = true, Visible = false,
            Size = new Vector2I(1280,790).Min((Vector2I)GetViewportRect().Size-new Vector2I(32,32))
        };
        var veil = new ColorRect { Color = new("020c1bc2") };
        AddChild(veil);
        veil.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(win);
        _managementWindows.Add(win);
        win.CloseRequested += win.Hide;
        win.VisibilityChanged += () =>
        {
            if (win.Visible) return;
            _managementWindows.Remove(win);
            _stayWindow = null;
            win.QueueFree();
            veil.QueueFree();
            Callable.From(() => { if (IsInstanceValid(focus) && focus!.IsVisibleInTree()) focus.GrabFocus(); }).CallDeferred();
        };

        Button Act(string id, string label, Action click, bool primary = false)
        {
            var b = Button(label,click);
            b.Name = id;
            b.FocusMode = FocusModeEnum.All;
            b.CustomMinimumSize = new(0,36);
            b.AddThemeFontSizeOverride("font_size",15);
            b.AddThemeStyleboxOverride("normal",primary ? Box("17578a","71d6ff") : Box("122c47","406382"));
            b.AddThemeStyleboxOverride("hover",Box("21547e","79daff"));
            return b;
        }
        Label Fit(string value, int size, Color color)
        {
            var label = Text(value,size,color);
            label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            return label;
        }
        var root = Column(12);
        var frame = Surface(root,"091929",18,16);
        win.AddChild(frame);
        frame.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var header = Row(12);
        header.AddChild(Glyph("bed",30,Blue));
        header.AddChild(Heading("Hotel reservations",36));
        header.AddChild(Text($"Day {Session.Day}   ·   {rooms.Length} units",16,Accent));
        header.AddChild(Space());
        foreach (var (label,color) in new[] { ("Available", "95ddcb"),("Held",Gold),("In house",Blue) })
        {
            header.AddChild(Text("■  " + label,15,new Color(color)));
        }
        header.AddChild(Space());
        header.AddChild(Glyph("pause",16,Blue));
        header.AddChild(Text("Clock paused",15,Muted));
        header.AddChild(Act("Close","  Close   Esc  ",win.Hide));
        root.AddChild(header);

        var split = Row(14);
        split.SizeFlagsVertical = SizeFlags.ExpandFill;
        root.AddChild(split);
        var schedule = Column(7);
        var schedulePanel = Surface(schedule,"0d2034",12,12);
        schedulePanel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        split.AddChild(schedulePanel);
        var period = Row(6);
        schedule.AddChild(period);
        var filter = new LineEdit { Name = "InventorySearch", PlaceholderText = "Room type or #number",
            SizeFlagsHorizontal = SizeFlags.ExpandFill, ClearButtonEnabled = true, CustomMinimumSize = new(0,38) };
        period.AddChild(filter);
        var days = Row(4);
        schedule.AddChild(days);
        var list = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = SizeFlags.ExpandFill, FollowFocus = true };
        var grid = Column(4);
        grid.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        list.AddChild(grid);
        schedule.AddChild(list);
        var records = Column(5);
        var upcoming = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            CustomMinimumSize = new(0,181), FollowFocus = true };
        records.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        upcoming.AddChild(records);
        var recordTitle = Fit("",18,Accent);
        recordTitle.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        schedule.AddChild(recordTitle);
        schedule.AddChild(upcoming);

        var edit = Column(9);
        var form = Surface(edit,"10253c",14,12);
        form.CustomMinimumSize = new(406,0);
        split.AddChild(form);
        var name = Fit("",23,Ink);
        edit.AddChild(name);
        var photo = new TextureRect { CustomMinimumSize = new(0,80), SizeFlagsVertical = SizeFlags.ExpandFill,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.Nearest };
        edit.AddChild(photo);
        var info = Wrap("",15,Accent);
        edit.AddChild(info);
        var needs = Wrap("",14,Muted);
        edit.AddChild(needs);
        var inputs = Row(5);
        SpinBox Number(string key, string caption, long min, long max,long value)
        {
            var cell = Column(3);
            cell.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            cell.AddChild(Text(caption,14,Muted));
            var number = new SpinBox { Name = key, MinValue = min, MaxValue = max, Value = value, Step = 1, Rounded = true };
            cell.AddChild(number);
            inputs.AddChild(cell);
            return number;
        }
        var arrival = Number("Arrival","Arrival day",Session.Day,Session.Day+365,Session.Day);
        var nights = Number("Nights","Nights",1,30,2);
        var party = Number("Party","Guests",1,6,1);
        edit.AddChild(inputs);
        var extras = new GridContainer { Columns = 2 };
        CheckBox Option(string key,string label)
        {
            var check = new CheckBox { Text = label, Name = key, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            check.AddThemeFontSizeOverride("font_size",15);
            extras.AddChild(check);
            return check;
        }
        var separate = Option("Separate","Separate beds");
        var adapted = Option("Adapted","Step-free");
        var breakfast = Option("Breakfast","Breakfast");
        var club = Option("Club","Club access");
        edit.AddChild(extras);
        var quote = Wrap("",17,Ink);
        var charge = Surface(quote,"081a2b",10,8);
        charge.CustomMinimumSize = new(0,66);
        edit.AddChild(charge);
        var message = Wrap("",15,new Color(Gold));
        message.CustomMinimumSize = new(0,60);
        edit.AddChild(message);
        Button cancelMove = null!;
        long page = Session.Day;
        bool updating = false;
        long? moveFrom = null;
        Button reserve = null!;
        reserve = Act("Reserve","Reserve this room",() => Book(roomId),true);
        reserve.CustomMinimumSize = new(0,46);
        edit.AddChild(reserve);
        edit.AddChild(Act("FindBest","Book best available room",() => Book(0)));
        var footer = Row(8);
        footer.AddChild(Glyph("dollar",16,Blue));
        footer.AddChild(Fit("Check in at 14:00 and pay on arrival. Local rooms check in at 15:00 and charge at midnight. Checkout is at 11:00.",15,Muted));
        footer.AddChild(Act("Rates","   Edit rates   ",() => { win.Hide(); Callable.From(() => OpenPricing(roomId)).CallDeferred(); }));
        root.AddChild(footer);

        string Result(CommandResult result)
        {
            ApplyOperation(result);
            if (Managing) RefreshManage();
            if (AnalyticsOpen) RenderAnalytics();
            return result.Message;
        }
        void Quote()
        {
            if (updating) return;
            long amount = Session.OperationFor(roomId)!.PriceMinor;
            long start = (long)arrival.Value;
            int length = (int)nights.Value;
            var matching = Session.HotelBookings.Where(b => b.RoomId == roomId && ActiveStay(b)).ToArray();
            bool blocked = matching.Any(b => start < StayStart(b)+b.Nights && StayStart(b) < start+length);
            string total = ((decimal)amount * length / 100).ToString("N2",System.Globalization.CultureInfo.InvariantCulture);
            quote.Text = $"D{start} – D{start+length}   ·   {ExactMoney(amount)}/night\n" +
                (blocked ? "Conflicting nights" : $"Stay total   ${total}");
            var held = matching.FirstOrDefault(b => StayStart(b) == start && b.Nights == length);
            if (held != null)
            {
                string locked = ((decimal)held.AgreedNightlyPriceMinor * length / 100).ToString("N2",System.Globalization.CultureInfo.InvariantCulture);
                quote.Text = $"Booking #{held.Id}   ·   {StayDates(held)}\nAgreed total   ${locked}";
            }
            reserve.Disabled = blocked && moveFrom == null;
            reserve.Text = moveFrom.HasValue ? $"Move booking #{moveFrom} here" : "Reserve this room";
            if (moveFrom.HasValue) quote.Text = "Select a different room in the calendar.\nAgreed rate and party stay fixed.";
        }
        void ResultRefresh(CommandResult result)
        {
            if (result.Success) moveFrom = null;
            string feedback = Result(result);
            Render();
            message.AddThemeColorOverride("font_color",new Color(result.Success ? Green : Gold));
            message.Text = feedback;
        }
        void Book(long selected)
        {
            if (moveFrom.HasValue) { ResultRefresh(EditSession().MoveHotelBooking(moveFrom.Value,selected)); return; }
            var result = EditSession().ReserveHotel(selected,(long)arrival.Value,(int)nights.Value,(int)party.Value,
                separate.ButtonPressed,adapted.ButtonPressed,club.ButtonPressed,breakfast.ButtonPressed);
            if (result.Success) roomId = Session.HotelBookings.Single(b => b.Id == result.EntityId).RoomId;
            ResultRefresh(result);
        }
        void SelectRoom(long id, long? day = null)
        {
            if (id != roomId && moveFrom == null)
            {
                var chosen = rooms.Single(r => r.Id == id);
                nights.Value = _rules.For(chosen.DefinitionId)!.StayDays;
            }
            roomId = id;
            if (day.HasValue && moveFrom == null) arrival.Value = day.Value;
            Render();
        }
        void Render()
        {
            Mode();
            updating = true;
            message.Text = "";
            Clear(days); Clear(grid); Clear(records);
            var active = Session.HotelBookings.Where(ActiveStay).OrderBy(StayStart).ToLookup(b => b.RoomId);
            days.AddChild(Fit("Unit  /  floor",14,Muted));
            var dateRange = Enumerable.Range(0,7).Select(i => page+i).ToArray();
            foreach (long d in dateRange)
            {
                var day = Text("D"+d,14,d == Session.Day ? Accent : Muted);
                day.CustomMinimumSize = new(66,24);
                day.HorizontalAlignment = HorizontalAlignment.Center;
                days.AddChild(day);
            }
            var selected = rooms.Single(r => r.Id == roomId);
            var design = Catalog.Get(selected.DefinitionId);
            name.Text = $"{design.Name}   ·   #{roomId}";
            photo.Texture = Canvas.RoomPreview(design,selected.X,selected.Floor);
            info.Text = $"Capacity  {_rules.For(design.Id)!.Capacity}   ·   {design.Local?.Origin ?? HotelCatalog.Find(design.Id)?.Beds ?? "Original layout"}";
            string why = Session.HotelWaitReason(roomId);
            needs.Text = $"{FloorName(selected.Floor)}   ·   Bay {selected.X+1}   ·   {Session.HotelStateFor(roomId)}" +
                (why.Length == 0 ? "" : "\n" + why);
            string query = filter.Text.Trim();
            foreach (var room in rooms)
            {
                string title = Catalog.Get(room.DefinitionId).Name;
                if (query.Length > 0 && !title.Contains(query,StringComparison.OrdinalIgnoreCase) && query != "#"+room.Id) continue;
                var row = Row(4);
                var roomButton = Act("StayUnit"+room.Id,$"  #{room.Id}  {title}  ·  {FloorName(room.Floor)}",() => SelectRoom(room.Id),room.Id == roomId);
                roomButton.ClipText = true;
                roomButton.Alignment = HorizontalAlignment.Left;
                roomButton.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                row.AddChild(roomButton);
                bool closed = Session.HotelStateFor(room.Id) == HotelReadiness.Unavailable;
                foreach (long d in dateRange)
                {
                    var existing = active[room.Id].FirstOrDefault(b => StayStart(b) <= d && d < StayStart(b)+b.Nights);
                    bool paid = existing?.Status == HotelBookingStatus.CheckedIn;
                    string label = existing == null ? closed ? "Off" : "Free" : paid ? "In" : "Held";
                    var cell = Act($"Cell{room.Id}D{d}",label,() => SelectRoom(room.Id,d));
                    cell.CustomMinimumSize = new(66,40);
                    cell.Disabled = d > Session.Day+365;
                    cell.AddThemeColorOverride("font_color",new Color(existing == null ? closed ? "e2a2a3" : "95ddcb" : paid ? Blue : Gold));
                    cell.AddThemeStyleboxOverride("normal",Box(existing == null ? closed ? "372332" : "103032" : paid ? "173b61" : "382f27",
                        room.Id == roomId && d == (long)arrival.Value ? "74e3ff" : "2c475a"));
                    row.AddChild(cell);
                }
                grid.AddChild(row);
                if (room.Id == roomId)
                    Callable.From(() => { if (IsInstanceValid(row) && row.IsInsideTree()) list.EnsureControlVisible(row); }).CallDeferred();
            }
            if (grid.GetChildCount() == 0) grid.AddChild(Wrap("No matching rooms. Clear your search to see the calendar.",16,Muted));
            recordTitle.Text = $"Bookings for #{roomId}    ·    {active[roomId].Count()} active";
            if (!active[roomId].Any()) records.AddChild(Wrap("No stays booked. Pick an arrival night above.",16,Muted));
            foreach (var stay in active[roomId])
            {
                var record = Column(4);
                var line = Row(6);
                line.AddChild(Fit($"#{stay.Id}  ·  {StayDates(stay)}  ·  {stay.PartySize} {(stay.PartySize == 1 ? "guest" : "guests")}  ·  {ExactMoney(stay.AgreedNightlyPriceMinor)}/night",16,Ink));
                if (stay.Status != HotelBookingStatus.CheckedIn)
                {
                    line.AddChild(Act("Move"+stay.Id," Move ",() =>
                    {
                        moveFrom = stay.Id;
                        arrival.Value = Math.Max(Session.Day,StayStart(stay)); nights.Value = stay.Nights; party.Value = stay.PartySize;
                        Render();
                    }));
                    line.AddChild(Act("Cancel"+stay.Id," Cancel ",() => ResultRefresh(EditSession().CancelHotelBooking(stay.Id))));
                }
                record.AddChild(line);
                record.AddChild(Wrap($"{stay.Status}  ·  {(stay.CheckedInAt > 0 ? "Paid" : "Unpaid")}  ·  {StayExtras(stay)}",14,Muted));
                records.AddChild(Surface(record,"0a192a",10,6));
            }
            updating = false;
            Quote();
        }
        period.AddChild(Act("PriorWeek","  ‹ 7  ",() => { page = Math.Max(Session.Day,page-7); Render(); }));
        period.AddChild(Act("Today"," Today ",() => { page = Session.Day; Render(); }));
        period.AddChild(Act("NextWeek","  7 ›  ",() => { page = Math.Min(Session.Day+364,page+7); Render(); }));
        cancelMove = Act("StopMove"," Stop move ",() => { moveFrom = null; Render(); });
        period.AddChild(cancelMove);
        void Mode()
        {
            bool pending = moveFrom.HasValue;
            cancelMove.Visible = pending;
            foreach (var input in new[] { arrival,nights,party }) input.Editable = !pending;
            foreach (var check in new[] {separate,adapted,breakfast,club}) check.Disabled = pending;
        }
        win.PopupCentered();
        filter.TextChanged += _ => Render();
        nights.Value = _rules.For(rooms.Single(r => r.Id == roomId).DefinitionId)!.StayDays;
        foreach (var spin in new[] { arrival,nights,party }) spin.ValueChanged += _ => Quote();
        Render();
        Mode();
    }
}
