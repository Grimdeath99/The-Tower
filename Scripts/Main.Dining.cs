using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private const string DiningCategory = "Restaurants & Cafés";
    private BoxContainer _diningTabBar = null!;
    private readonly Dictionary<string, Button> _diningTabs = new();
    private string _diningFilter = "all";

    private static string? DiningFilterKey(string group) => SearchTerms(group).ToLowerInvariant() switch
    {
        "restaurants" => "restaurants",
        "cafes" or "cafes & coffee shops" => "cafes",
        _ => null
    };

    private Control BuildDiningTabs()
    {
        _diningTabBar = new BoxContainer { Name = "DiningTabs", Visible = false };
        _diningTabBar.AddThemeConstantOverride("separation", 0);
        foreach (var (key, title) in new[] { ("all", "All"), ("restaurants", "Restaurants"), ("cafes", "Cafés") })
        {
            var tab = SidebarTab(title, () =>
            {
                if (_diningFilter == key) return;
                if (ActiveTool == "room") SetTool("select");
                _diningFilter = key;
                RefreshRoomList();
                _sidebarScroll.ScrollVertical = 0;
            });
            tab.Name = key;
            tab.AccessibilityName = Tr(title);
            tab.AddThemeFontSizeOverride("font_size", 13);
            tab.SizeFlagsStretchRatio = key == "restaurants" ? 2.2f : key == "cafes" ? 1.4f : 1;
            _diningTabs.Add(key, tab);
            _diningTabBar.AddChild(tab);
        }
        return _diningTabBar;
    }

    private IEnumerable<FacilityDefinition> FilterDining(IEnumerable<FacilityDefinition> matches)
    {
        // All tabs share one set of results after applying the search and rank filters.
        var venues = matches.DistinctBy(d => d.Id)
            .Select(d => (Room: d, Key: DiningFilterKey(d.Dining!.Group)))
            .Where(item => item.Key != null).ToArray();
        foreach (var (key, tab) in _diningTabs)
        {
            int count = key == "all" ? venues.Length : venues.Count(item => item.Key == key);
            tab.Text = $"{tab.AccessibilityName}\n{count}";
            HighlightSidebarTab(tab, key == _diningFilter);
        }
        return venues.Where(item => _diningFilter == "all" || item.Key == _diningFilter).Select(item => item.Room);
    }

    private static string DiningSeats(DiningProfile venue) => venue.Mode switch
    {
        "Pickup" => "Takeaway only",
        "Mixed" => $"{venue.Seats} seats + takeaway",
        "Counter" => $"{venue.Seats} counter seats",
        _ => $"{venue.Seats} seats · Table service"
    };

    private static string PrepTime(int seconds) => seconds % 60 == 0 ? $"{seconds / 60} min" : $"{seconds} s";

    private void VenueCard(VBoxContainer body, FacilityDefinition d, BusinessRule rule)
    {
        body.AddChild(Wrap($"Build {ExactMoney(d.CostMinor)}  ·  {d.Width} × {d.Height}", 15, new Color("a5eac5")));
        body.AddChild(Wrap($"Upkeep {ExactMoney(rule.UpkeepMinor)}/day", 13, Muted));
        body.AddChild(Wrap($"{RoomHours(rule)}  ·  {rule.Staff} staff", 14));
        if (d.Dining is { } venue)
        {
            body.AddChild(Wrap(DiningSeats(venue), 14, Accent));
            body.AddChild(Wrap(d.Description, 13, Muted));
        }
        else
        {
            body.AddChild(Wrap($"Classic  ·  {rule.Capacity} places", 14, Accent));
            body.AddChild(Wrap($"{ExactMoney(rule.PriceMinor)} ticket  ·  {rule.VisitSeconds / 60} min", 13, Muted));
            body.AddChild(Wrap(d.Id switch
            {
                "cinema" => "Choose a film and sell screening tickets.",
                _ => "Schedule events for groups of visitors."
            }, 13, Muted));
        }
    }

    private string DiningGuide(FacilityDefinition d, BusinessRule rule, string gate)
    {
        var venue = d.Dining!;
        var menu = _rules.ProductsForFacility(d.Id).Select(item => $"{item.Name}  ·  {FinanceMoney(item.PriceFor(rule))}");
        return $"{d.Name}  ·  {venue.Group}\n{d.Description}\n\n" +
            $"BUILD\n{ExactMoney(d.CostMinor)}  ·  {d.Width} × {d.Height}  ·  {(gate.Length > 0 ? gate : $"Rank {d.MinimumRank}")}\n" +
            "Choose a clear, supported floor. Keep the entrance at the leftmost bay accessible from a lobby.\n\n" +
            $"SERVICE\n{RoomHours(rule)}  ·  {DiningSeats(venue)}\n" +
            $"{venue.PrepPerHour} starts/hour  ·  {PrepTime(rule.ServiceSeconds)} preparation" +
            (venue.Seats > 0 ? $"  ·  {venue.CycleMinutes} min seat cycle" : "") +
            $"\nDaily upkeep {ExactMoney(rule.UpkeepMinor)}  ·  {rule.Staff} staff at {ExactMoney(rule.StaffSalaryMinor)} each per day\n" +
            "Keep utilities available and provide a route for cleaning and maintenance.\n\n" +
            $"MENU  ·  Suggested prices\n{string.Join('\n', menu)}\n" +
            "Choose the current offer and set the price for new orders in Manage.\n\n" +
            $"NEIGHBORHOOD\n{NeighborhoodGuidance(d.Id, rule.Model)}";
    }

    private static string DiningStage(FoodOrder order)
    {
        if (order.Dining is not { } service) return order.Status.ToString();
        string channel = service.Channel == "Pickup" ? "Takeaway" : "Dine-in";
        return $"{channel} · {service.Stage}" + (service.Seat >= 0 ? $" · Seat {service.Seat + 1}" : "");
    }

    private void DiningOrders(VBoxContainer body, RoomInstance room, BusinessRule rule, RoomOperation op)
    {
        var id = room.Id;
        var venue = Catalog.Get(room.DefinitionId).Dining!;
        var now = Session.DiningFor(id);
        var menu = Column(4);
        menu.AddChild(Wrap("ON THE MENU  ·  " + RoomHours(rule), 14, Accent));
        var title = Heading(Session.ProductForRoom(id)!.Name, 25);
        title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        menu.AddChild(title);
        RoomFact(menu, "New order price", FinanceMoney(op.PriceMinor), "dollar");
        RoomFact(menu, "Preparation", PrepTime(Session.ProductServiceSeconds(id)), "status");
        var changes = Row(5);
        foreach (var edit in new[] { RoomEdit.Offering, RoomEdit.Price })
        {
            if (!Session.RoomEdits(id).Contains(edit)) continue;
            var button = ManageButton("edit-" + edit, EditLabel(id,edit,rule.Model), () => OpenRoomEdit(id,edit));
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            changes.AddChild(button);
        }
        menu.AddChild(changes);
        body.AddChild(Surface(menu, "102b40", 11, 8));

        body.AddChild(Heading("Kitchen & service", 23));
        if (!string.IsNullOrEmpty(now.Constraint))
            body.AddChild(Wrap(now.Constraint, 15, new Color(now.Constraint == "Operating" ? Green : Gold)));
        RoomFact(body, "Staff on duty", $"{op.Staff} / {rule.Staff} target", "people");
        RoomFact(body, "Kitchen at full staff", $"{venue.PrepPerHour} starts/hour", "cup");
        RoomFact(body, "Waiting to start", now.Waiting.ToString("N0"));
        RoomFact(body, "Preparing", now.Preparing.ToString("N0"));
        RoomFact(body, "Ready to serve", now.Ready.ToString("N0"));
        if (venue.Seats > 0)
        {
            RoomFact(body, "Seated", WithCapacity(now.Seated, venue.Seats));
            RoomFact(body, "Seats held", now.Held.ToString("N0"));
            RoomFact(body, "Seats being cleared", now.Clearing.ToString("N0"));
        }
        else RoomFact(body, "Seats", "N/A · Takeaway only");
        if (Session.RoomEdits(id).Contains(RoomEdit.Staff))
            body.AddChild(ManageButton("edit-Staff", "Adjust staffing", () => OpenRoomEdit(id, RoomEdit.Staff)));
        body.AddChild(ManageButton("dining-report", "Dining report  ·  Today", () => OpenDiningReport(id)));
        PropertyLine(body);
        body.AddChild(Heading("Recent orders", 22));
        var orders = Session.FoodOrders.Where(o => o.RoomId == id).TakeLast(5).Reverse().ToArray();
        if (orders.Length == 0) RoomNote(body, "No orders yet.");
        foreach (var order in orders)
        {
            var name = _rules.ProductFor(order.ProductId)?.Name ?? order.ProductId;
            body.AddChild(Wrap($"#{order.Id}  ·  {name}  ·  {FinanceMoney(order.AgreedPriceMinor)}\n{DiningStage(order)}", 14, Muted));
        }
        RoomNote(body, "Each accepted order keeps its quoted price. The room ledger shows the payment and ingredient expense.");
    }

    private long? _diningRoom;

    private void OpenDiningReport(long id)
    {
        _diningRoom = id;
        _analyticsTab = "Dining";
        _investigating = null;
        _roomPage = 0;
        OpenAnalytics();
    }

    private void SelectDiningRoom(long? id)
    {
        _diningRoom = id;
        _roomPage = 0;
        RenderAnalytics(0);
    }

    private void DiningDetails()
    {
        var rooms = World.Rooms.Where(room => Catalog.Get(room.DefinitionId).Dining != null)
            .OrderByDescending(room => room.Floor).ThenBy(room => room.X).ToArray();
        int index = Array.FindIndex(rooms, room => room.Id == _diningRoom);
        if (index < 0) _diningRoom = null;
        string RoomLabel(RoomInstance room) => $"{Catalog.Get(room.DefinitionId).Name}  ·  {FloorName(room.Floor)}  ·  #{room.Id}";
        var picker = AnalyticsPicker("dining-room", rooms.Select(RoomLabel).Prepend("All dining venues").ToArray(),
            index + 1, i => SelectDiningRoom(i == 0 ? null : rooms[i - 1].Id), "Select a kitchen to see its service and sales today.");
        picker.ClipText = true;
        picker.FitToLongestItem = false;
        _analyticsBody.AddChild(picker);
        var report = Session.DiningReport(_diningRoom);
        string wait = report.AverageWaitSeconds is int seconds ? $"{seconds / 60}m {seconds % 60:00}s" : "N/A";
        string seats = report.SeatUsePercent is int use ? $"{use}%" : "N/A";
        var title = Row();
        title.AddChild(Glyph("cup", 24, Gold));
        title.AddChild(Heading("Dining  ·  Today so far", 25));
        title.AddChild(Space());
        title.AddChild(Text($"{Session.Hour:00}:{Session.Minute:00}", 15, Accent));
        _analyticsBody.AddChild(title);
        Stats(("Completed orders", report.Completed.ToString("N0")), ("Diners served", report.Diners.ToString("N0")),
            ("Takeaway", report.Pickup.ToString("N0")), ("Dine-in", report.DineIn.ToString("N0")),
            ("Average wait", wait), ("Abandoned visits", report.Abandoned.ToString("N0")),
            ("Gross sales", FinanceMoney(report.GrossMinor)), ("Operating contribution", FinanceMoney(report.ContributionMinor)));
        Breakdown("Seat use now", seats, Green);
        Note("Wait runs from queue entry to handoff. Diners include both channels. A takeaway-only venue has no seat usage.");
        if (index >= 0)
        {
            var room = rooms[index];
            var now = Session.DiningFor(room.Id);
            var active = Row(5);
            active.AddChild(Heading("Kitchen now", 22));
            active.AddChild(Space());
            RoomActions(active, room.Id, "dining-" + room.Id);
            _analyticsBody.AddChild(active);
            Breakdown("Waiting  ·  Preparing  ·  Ready", $"{now.Waiting}  ·  {now.Preparing}  ·  {now.Ready}");
            if (!string.IsNullOrEmpty(now.Constraint)) Note(now.Constraint);
            _analyticsBody.AddChild(AnalyticsAction("dining-all", "All dining venues", () => SelectDiningRoom(null)));
            return;
        }

        Note("Covers restaurants and cafés with a preparation queue. Corner Cafe keeps its original sales report in Manage.");
        if (rooms.Length == 0) { Note($"Open Build → {DiningCategory} to add a restaurant or café."); return; }
        int skip = Pages("Kitchens", rooms.Length, false);
        foreach (var room in rooms.Skip(skip).Take(10))
        {
            var line = Row(5);
            var button = AnalyticsAction("dining-" + room.Id, RoomLabel(room), () => SelectDiningRoom(room.Id));
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            line.AddChild(button);
            RoomActions(line, room.Id, "dining-" + room.Id);
            _analyticsBody.AddChild(line);
        }
    }
}
