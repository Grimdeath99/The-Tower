using Godot;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task VerifyDining()
    {
        static void Check(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException("Dining: " + detail);
        }
        async Task Layout()
        {
            for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Escape()
        {
            foreach (bool down in new[] { true, false })
                GetViewport().PushInput(new InputEventKey { Keycode = Key.Escape, PhysicalKeycode = Key.Escape, Pressed = down }, true);
            await Layout();
        }
        bool capture = OS.GetCmdlineUserArgs().Contains("--dining-captures");
        async Task Capture(string key)
        {
            if (!capture) return;
            await Layout();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            Check(image.SavePng($"res://artifacts/dining-{key}.png") == Error.Ok, "Capture " + key);
        }
        static void Choose(OptionButton picker, int index)
        {
            picker.Select(index);
            picker.EmitSignal(OptionButton.SignalName.ItemSelected, (long)index);
        }
        void Search(string query)
        {
            _search.Text = query;
            _search.EmitSignal(LineEdit.SignalName.TextChanged, query);
        }
        Button Card(string id) => _roomList.GetNode<Button>(id);
        string[] Entries() => _roomList.GetChildren().OfType<Button>().Select(b => b.Name.ToString()).Order().ToArray();
        static string Labels(Control parent) =>
            string.Join(" ", parent.FindChildren("*", "Label", true, false).Cast<Label>().Select(l => l.Text));

        _runner.SetSpeed(0);
        ShowSidebarHome(false);
        var venues = Catalog.Definitions.Where(d => d.Dining != null).ToArray();
        if (capture) SaveDiningGallery();
        Check(venues.Length == 32, "Expected 32 new dining options.");
        var original = Session.Serialize();
        await Layout();
        await ClickPlacementControl(_sidebarChoices["Leisure"].Row);
        Check(_leisureGroup.IsVisibleInTree() && _leisureGroup.Selected == 0 &&
            Entries().SequenceEqual(venues.Select(d => d.Id).Concat(["cafe","cinema","event-hall"]).Order()),
            "Leisure routing or duplicates.");
        foreach (var d in venues)
        {
            var rule = _rules.For(d.Id)!;
            var card = Card(d.Id);
            var text = Labels(card);
            Check(card.FindChild("Interior", true, false) is TextureRect { Texture: not null } &&
                card.FindChild("Availability", true, false) is Label { Text.Length: > 0 } &&
                new[] { d.Name, d.Description, DiningSeats(d.Dining!), ExactMoney(d.CostMinor), $"{d.Width} × {d.Height}",
                    RoomHours(rule), $"{rule.Staff} staff", ExactMoney(rule.UpkeepMinor), $"rank {d.MinimumRank}" }
                    .All(v => text.Contains(v, StringComparison.OrdinalIgnoreCase)), $"Bad card {d.Id}: {text}");
            Check(_rules.ProductsForFacility(d.Id).Count == 2 &&
                _rules.ProductsForFacility(d.Id).All(p => CatalogueDescription(d).Contains(p.Name)), "Menu " + d.Id);
        }
        foreach (int i in new[] { 1, 2 })
        {
            Choose(_leisureGroup,i);
            var group = _leisureGroup.GetItemText(i);
            Check(Entries().Length == (i == 1 ? 20 : 12) &&
                Entries().SequenceEqual(venues.Where(d => d.Dining!.Group == group).Select(d => d.Id).Order()), group);
            await Capture(i == 1 ? "restaurants" : "cafes");
        }
        Choose(_leisureGroup,3);
        Check(Entries().SequenceEqual(new[] { "cafe","cinema","event-hall" }), "Legacy Leisure content.");
        Choose(_leisureGroup,0);
        foreach (var (term, id) in new[] { ("cafe", "patisserie-cafe"), ("café", "patisserie-cafe"),
            ("coffee shop", "neighbourhood-coffee-shop"), ("boba", "bubble-tea-shop"), ("takeaway", "espresso-kiosk"),
            ("crêpe", "crepe-cafe"), ("margherita", "pizza-kitchen"), ("Chef's Tasting Room", "chefs-tasting-room") })
        {
            Search(term);
            Check(Entries().Contains(id), "Search " + term);
        }
        ShowBuildCategory("Rooms");
        Search("Bakery Shop");
        Check(Entries().Contains("bakery-shop") && !Entries().Contains("patisserie-cafe"), "Retail bakery search.");
        ShowBuildCategory("Shops");
        Check(Entries().Contains("bakery-shop") && Entries().Contains("gourmet-gifts") &&
            Entries().All(id => Catalog.Get(id).Dining == null), "Bakeries and retail.");
        ShowBuildCategory("Rooms");
        Search("Patisserie Cafe");
        Check(Entries().Contains("patisserie-cafe") && !Entries().Contains("bakery-shop"), "Global café search.");
        Check(Session.Serialize() == original, "Browsing mutated the game.");

        StartSite(false);
        Check(Session.BuildLobby(0,0,6,1).Success, "Lobby fixture.");
        FramePlacement(12,0);
        Refresh();
        var before = Session.Serialize();
        ShowBuildCategory("Leisure");
        Choose(_catalogueFilter,2);
        Check(Card("chefs-tasting-room").FindChild("Availability",true,false) is Label reason &&
            reason.Text.Contains("Requires rank 7") && !Entries().Contains("espresso-kiosk"), "Rank gate.");
        Card("chefs-tasting-room").EmitSignal(BaseButton.SignalName.Pressed);
        Check(_catalogueDialog.Visible && ActiveTool == "select", "Locked preview.");
        _catalogueDialog.Hide();
        Choose(_catalogueFilter,0);
        Search("espresso kiosk");
        await Layout();
        await ClickPlacementControl(Card("espresso-kiosk"));
        Check(ActiveTool == "room" && ActiveDefinition == "espresso-kiosk" && !PreviewAt(2,0).Success &&
            !PreviewAt(12,1).Success && PreviewAt(12,0).Success && Session.Serialize() == before, "Preview.");
        await Escape();
        Check(ActiveTool == "select" && Session.Serialize() == before, "Cancel preview.");
        await ClickPlacementControl(Card("espresso-kiosk"));
        Choose(_leisureGroup,1);
        Check(Entries().Length == 0 && ActiveTool == "select" && Session.Serialize() == before, "Hidden preview.");
        Choose(_leisureGroup,2);
        await ClickPlacementControl(Card("espresso-kiosk"));
        var cash = World.CashMinor;
        int ledger = World.Ledger.Count;
        await PointerClick(2,0);
        Check(Session.Serialize() == before, "Invalid placement.");
        await PointerClick(12,0);
        Check(RoomAt(12,0)?.DefinitionId == "espresso-kiosk" && World.Ledger.Count == ledger + 1 &&
            World.CashMinor == cash - Catalog.Get("espresso-kiosk").CostMinor, "Single placement charge.");

        // Check the actual per-instance offer control, price reset and demolition for every concept.
        Session = new GameSession(Catalog,_rules,_locations,sandbox:true);
        Check(Session.BuildLobby(0,0,6,1).Success, "Sandbox lobby.");
        ResetSessionView();
        ShowBuildCategory("Leisure");
        foreach (var d in venues)
        {
            Card(d.Id).EmitSignal(BaseButton.SignalName.Pressed);
            Check(ActiveTool == "room" && ActiveDefinition == d.Id && PreviewAt(12,0).Success, "Select " + d.Id);
            ClickAt(12,0);
            var built = RoomAt(12,0)!;
            Check(built.DefinitionId == d.Id && SelectedId == built.Id && RoomAt(11 + d.Width,0) == built, "Place " + d.Id);
            SetTool("select");
            OpenRoomEdit(built.Id,RoomEdit.Offering);
            Check(_editDialog.Visible && _editChoice.ItemCount == 2, "Menu control " + d.Id);
            Choose(_editChoice,1);
            PreviewRoomEdit();
            SubmitRoomEdit();
            var alternative = _rules.ProductsForFacility(d.Id).Last();
            Check(Session.ProductForRoom(built.Id)?.Id == alternative.Id &&
                Session.OperationFor(built.Id)?.PriceMinor == alternative.PriceFor(_rules.For(d.Id)!), "Menu selection " + d.Id);
            SetTool("demolish"); ClickAt(12,0);
            Check(RoomAt(12,0) == null, "Removal " + d.Id);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        // A street of lunch and coffee venues, with access to more kitchens upstairs.
        Session = new GameSession(Catalog,_rules,_locations,sandbox:true);
        Check(Session.BuildLobby(0,0,6,1).Success, "Lunch lobby.");
        ResetSessionView();
        for (int level = 1; level <= 3; level++)
            Check(Session.BuildFloorSpan(level,6,42).Success, "Dining floor.");
        foreach (var (floor, x, type) in new (int, int, string)[]
        {
            (0,32,"service-room"), (0,35,"utility-room"), (1,30,"service-room"), (2,32,"service-room"),
            (1,33,"security-room"), (3,30,"public-restroom"), (1,36,"public-restroom"),
            (3,8,"office"), (3,13,"office"), (3,20,"office"), (3,25,"office")
        })
            Check(Session.BuildRoom(type,x,floor).Success, "Office district " + type);
        Check(Session.Transport.InstallBank(new BankDefinition(1,18,0,3,[0,1,2,3],12),_rules.ElevatorCostMinor).Success, "Lift.");
        for (int floor = 0; floor < 3; floor++)
            Check(Session.Transport.BuildStair(floor,40,_rules.StairCostMinor).Success, "Backup stairs.");
        Session.Advance(10 * 3600 + 50 * 60 - Session.ClockOriginSeconds);
        foreach (var (floor, x, type) in new (int, int, string)[]
        {
            (0,6,"espresso-kiosk"), (0,10,"pizza-kitchen"), (0,20,"neighbourhood-coffee-shop"), (0,26,"burger-grill"),
            (1,6,"noodle-bar"), (1,12,"patisserie-cafe"), (1,20,"rice-bowl-counter"), (1,24,"dumpling-kitchen"),
            (2,6,"pasta-trattoria"), (2,12,"garden-bistro"), (2,20,"conveyor-sushi"), (2,28,"gelato-parlour")
        })
            Check(Session.BuildRoom(type,x,floor).Success, "Dining street " + type);
        // Sample an actual lunch rush so the room and inspector show the same live work.
        Session.Advance(75 * 60);
        var lunch = Session.Serialize();
        int best = -1;
        for (int minute = 0; minute < 40; minute++)
        {
            var active = Session.FoodOrders.Where(o => o.Dining?.Stage is "Preparing" or "Ready" or "Eating").ToArray();
            int score = active.Length + 2 * active.Select(o => o.RoomId).Distinct().Count()
                + active.Count(o => o.Dining?.Stage == "Preparing")
                + (Session.DiningFor(RoomAt(10,0)!.Id).Preparing > 0 ? 6 : 0);
            if (score > best) { lunch = Session.Serialize(); best = score; }
            Session.Advance(60);
        }
        Session = GameSession.Deserialize(Catalog, _rules, _locations, lunch);
        Check(Session.Serialize() == lunch, "Active lunch did not survive load.");
        ResetSessionView();
        var kiosk = RoomAt(6,0)!;
        var pizza = RoomAt(10,0)!;
        var report = Session.DiningReport();
        Check(report.Completed > 0 && report.Diners > 0 && report.Pickup + report.DineIn == report.Diners &&
            Session.DiningReport(kiosk.Id).SeatUsePercent == null, "Lunch receipts and handoff counts.");
        Refresh();
        Canvas.ResetView();
        Canvas.ChangeZoom(1.65f / Canvas.Zoom);
        FramePlacement(17,1);
        Canvas.VerifyOccupantAnchors();
        ClickAt(10,0);
        ShowBuildCategory("Leisure");
        Choose(_leisureGroup,1);
        Search("pizza");
        await Capture("street");
        Canvas.ChangeZoom(2.4f / Canvas.Zoom);
        FramePlacement(13,1);
        await Capture("closeup");
        var saved = Session.Serialize();
        ShowSidebarHome(true);
        ManageWorldRoom(pizza.Id);
        ((Button)_manageControls["detail-tab-Orders"]).EmitSignal(BaseButton.SignalName.Pressed);
        await Layout();
        Check(_manageControls.ContainsKey("edit-Offering") && _manageControls.ContainsKey("edit-Price") &&
            _manageControls.ContainsKey("edit-Staff") && _manageControls.ContainsKey("dining-report"), "Manage actions.");
        await Capture("orders");
        ((Button)_manageControls["dining-report"]).EmitSignal(BaseButton.SignalName.Pressed);
        await Layout();
        Check(AnalyticsOpen && _analyticsTab == "Dining" && _diningRoom == pizza.Id &&
            _analyticsControls.ContainsKey("dining-room"), "Room report.");
        SelectDiningRoom(kiosk.Id);
        Check(Labels(_analyticsBody).Contains("N/A"), "Takeaway-only seating.");
        Choose((OptionButton)_analyticsControls["dining-room"],0);
        await Layout();
        Check(_diningRoom == null && Labels(_analyticsBody).Contains(FinanceMoney(report.GrossMinor)), "All venues.");
        await Capture("report");
        var window = GetWindow();
        var previousSize = window.Size;
        if (capture) window.Size = new(960,540);
        await Layout();
        Check(_analyticsBody.GetCombinedMinimumSize().X <= _analyticsScroll.Size.X + 1, "Analytics width.");
        await Capture("compact");
        if (capture) window.Size = previousSize;
        CloseAnalytics();
        Check(saved == Session.Serialize(), "Reporting mutated the district.");
        GD.Print($"DINING_SMOKE_PASS: {venues.Length} venues, filters, prices, placement, menus, demolition, Manage and Analytics. Lunch had {report.Completed} bills and {report.Diners} handoffs.");
    }
}
