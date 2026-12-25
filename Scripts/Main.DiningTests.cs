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
        async Task Press(Key key)
        {
            foreach (bool down in new[] { true, false })
                GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down }, true);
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
        async Task CaptureMenu(string key)
        {
            await Layout();
            _sidebarScroll.ScrollVertical = 0;
            await Capture(key);
        }
        async Task CheckLink(string id, string filter)
        {
            await Layout();
            Check(_sidebarCategory == DiningCategory && _diningFilter == filter && _search.Text.Length == 0 &&
                ActiveTool == "select" && Card(id).HasFocus() &&
                _sidebarScroll.GetGlobalRect().Intersects(Card(id).GetGlobalRect()),
                $"Link {id} opened {_sidebarCategory}/{_diningFilter}, tool {ActiveTool}, search '{_search.Text}', " +
                $"focus {GetViewport().GuiGetFocusOwner()?.Name}, scroll {_sidebarScroll.ScrollVertical}, " +
                $"card {_roomList.GetNodeOrNull<Button>(id)?.GetGlobalRect()}");
        }

        _runner.SetSpeed(0);
        ShowSidebarHome(false);
        var venues = Catalog.Definitions.Where(d => d.Dining != null && AvailableAtLocation(d)).ToArray();
        int CountLocal(string filter) => venues.Count(d => d.Local != null && DiningFilterKey(d.Dining!.Group) == filter);
        if (capture) SaveDiningGallery();
        Check(venues.Count(d => d.Local == null) == 32, "Expected 32 original dining options.");
        var original = Session.Serialize();
        var window = GetWindow();
        var previousSize = window.Size;
        var row = _sidebarChoices[DiningCategory].Row;
        await CaptureMenu("home");
        Check(row.IsVisibleInTree() && _sidebarChoices[DiningCategory].Icon.Texture != null &&
            row.GetParent() == _sidebarChoices["Shops"].Row.GetParent() &&
            _sidebarChoices.OrderBy(pair => pair.Value.Row.GetIndex()).Select(pair => pair.Key).SequenceEqual(
                new[] { "Rooms", "Local", "Worldwide", "Structure", "Offices", "Shops", DiningCategory, "Residential", "Hotel", "Transport", "Utilities", "Leisure", "Services", "Decor" }),
            "Build categories, order or dining icon.");
        await ClickPlacementControl(row);
        Check(_sidebarCategory == DiningCategory && _diningFilter == "all" && _search.Text.Length == 0 &&
            _diningTabs.Count == 3 && _diningTabs.Values.All(tab => tab.IsVisibleInTree()) &&
            Entries().SequenceEqual(venues.Select(d => d.Id).Order()), "Dining home or duplicate venues.");
        await CaptureMenu("all");
        var savedKeys = DistrictInput.Normalize("rooms=N,None");
        Check(DistrictInput.Get(savedKeys, "rooms", 0) == Key.N &&
            DistrictInput.Get(savedKeys, "dining", 0) != Key.N, "Existing N binding displaced.");
        await Press(Key.B);
        Check(_sidebarCategory == "Leisure" && Entries().Length == 26 + ThemedRooms.Count(r => r.Role == "Leisure") && Entries().Contains("cinema") && Entries().Contains("event-hall"), "Leisure shortcut.");
        await Press(Key.N);
        Check(_sidebarCategory == DiningCategory && _diningFilter == "all" && Entries().Length == venues.Length &&
            ActiveTool == "select", "Dining shortcut.");
        var oldTextSize = _interfaceTextSize;
        ApplyInterfaceTextSize(20);
        await Layout();
        Check(_diningTabs.Values.All(tab => _sidebarScroll.GetGlobalRect().Encloses(tab.GetGlobalRect())),
            "Enlarged tab labels overflow.");
        ApplyInterfaceTextSize(oldTextSize);
        await Layout();
        if (capture)
        {
            window.Size = new(960, 540);
            await CaptureMenu("menu-compact");
            window.Size = previousSize;
            await Layout();
        }
        foreach (var d in venues)
        {
            var rule = _rules.For(d.Id)!;
            var card = Card(d.Id);
            var text = Labels(card);
            Check(card.FindChild("Interior", true, false) is TextureRect { Texture: not null } &&
                card.FindChild("Availability", true, false) is Label { Text.Length: > 0 } &&
                (d.Local is { } local ? new[] { d.Name, local.Origin, local.Hours, local.Peak, LocalPrice(local, rule.PriceMinor) }
                    : new[] { d.Name, d.Description, DiningSeats(d.Dining!), ExactMoney(d.CostMinor), $"{d.Width} × {d.Height}",
                        RoomHours(rule), $"{rule.Staff} staff", ExactMoney(rule.UpkeepMinor), $"rank {d.MinimumRank}" })
                    .All(v => text.Contains(v, StringComparison.OrdinalIgnoreCase)), $"Bad card {d.Id}: {text}");
            Check(_rules.ProductsForFacility(d.Id).Count == 2 &&
                _rules.ProductsForFacility(d.Id).All(p => CatalogueDescription(d).Contains(p.Name)), "Menu " + d.Id);
        }
        foreach (var (filter, group, count) in new[] { ("restaurants", "Restaurants", 20), ("cafes", "Cafés & Coffee Shops", 12) })
        {
            await ClickPlacementControl(_diningTabs[filter]);
            Check(_diningFilter == filter && Entries().Length == count + CountLocal(filter) &&
                Entries().SequenceEqual(venues.Where(d => d.Dining!.Group == group).Select(d => d.Id).Order()), group);
            await CaptureMenu(filter);
        }
        await ClickPlacementControl(_diningTabs["all"]);
        Check(Entries().Length == venues.Length && _diningFilter == "all", "All tab.");
        foreach (var (term, id) in new[] { ("cafe", "patisserie-cafe"), ("café", "patisserie-cafe"),
            ("coffee shop", "neighbourhood-coffee-shop"), ("boba", "bubble-tea-shop"), ("takeaway", "espresso-kiosk"),
            ("crêpe", "crepe-cafe"), ("margherita", "pizza-kitchen"), ("Chef's Tasting Room", "chefs-tasting-room") })
        {
            Search(term);
            Check(Entries().Contains(id), "Search " + term);
        }
        foreach (var (filter, count, targetId, targetFilter) in new[] {
            ("restaurants", 20, "bubble-tea-shop", "cafes"), ("cafes", 12, "pizza-kitchen", "restaurants") })
        {
            ShowBuildCategory(filter);
            Check(_sidebarCategory == DiningCategory && _diningFilter == filter && _search.Text.Length == 0 &&
                Entries().Length == count + CountLocal(filter) && ActiveTool == "select", "Legacy filter " + filter);
            Search("no results expected");
            FocusBuildEntry("Leisure", targetId);
            await CheckLink(targetId, targetFilter);
        }
        FocusBuildEntry("Leisure", "cinema");
        await Layout();
        Check(_sidebarCategory == "Leisure" && Entries().SequenceEqual(new[] { "cinema", "event-hall" }) &&
            Card("cinema").HasFocus() && ActiveTool == "select", "Legacy Leisure link.");
        ShowBuildCategory("Rooms");
        Check(Entries().Contains("cafe") && Entries().All(id => Catalog.Get(id).Dining == null), "Corner Cafe in Rooms.");
        Search("Bakery Shop");
        Check(Entries().Contains("bakery-shop") && !Entries().Contains("patisserie-cafe"), "Retail bakery search.");
        ShowBuildCategory("Shops");
        Check(Entries().Contains("bakery-shop") && Entries().Contains("gourmet-gifts") &&
            Entries().All(id => Catalog.Get(id).Dining == null), "Bakeries and retail.");
        ShowBuildCategory("Rooms");
        Search("Patisserie Cafe");
        Check(Entries().Contains("patisserie-cafe") && !Entries().Contains("bakery-shop"), "Global café search.");
        await Layout();
        await ClickPlacementControl(Card("patisserie-cafe"));
        await CheckLink("patisserie-cafe", "cafes");
        Check(Session.Serialize() == original, "Browsing mutated the game.");

        StartSite(false);
        Check(Session.BuildLobby(0,0,6,1).Success, "Lobby fixture.");
        FramePlacement(12,0);
        Refresh();
        var before = Session.Serialize();
        ShowBuildCategory(DiningCategory);
        Choose(_catalogueFilter,2);
        Check(Card("chefs-tasting-room").FindChild("Availability",true,false) is Label reason &&
            reason.Text.Contains("Requires rank 7") && !Entries().Contains("espresso-kiosk"), "Rank gate.");
        Card("chefs-tasting-room").EmitSignal(BaseButton.SignalName.Pressed);
        Check(_catalogueDialog.Visible && ActiveTool == "select", "Locked preview.");
        _catalogueDialog.Hide();
        Choose(_catalogueFilter,0);
        ShowBuildCategory("Rooms");
        Search("espresso kiosk");
        await Layout();
        await ClickPlacementControl(Card("espresso-kiosk"));
        await CheckLink("espresso-kiosk", "cafes");
        await ClickPlacementControl(Card("espresso-kiosk"));
        Check(ActiveTool == "room" && ActiveDefinition == "espresso-kiosk" && !PreviewAt(2,0).Success &&
            !PreviewAt(12,1).Success && PreviewAt(12,0).Success && Session.Serialize() == before, "Preview.");
        await Press(Key.Escape);
        Check(ActiveTool == "select" && Session.Serialize() == before, "Cancel preview.");
        Search("espresso kiosk");
        await ClickPlacementControl(Card("espresso-kiosk"));
        await ClickPlacementControl(_diningTabs["restaurants"]);
        Check(_search.Text == "espresso kiosk" && Entries().Length == 0 && _search.ClearButtonEnabled &&
            _diningTabs["all"].Text.EndsWith("\n1") && _diningTabs["restaurants"].Text.EndsWith("\n0") &&
            _diningTabs["cafes"].Text.EndsWith("\n1") &&
            ActiveTool == "select" && Session.Serialize() == before, "Hidden preview or lost search.");
        await ClickPlacementControl(_diningTabs["cafes"]);
        Check(_search.Text == "espresso kiosk" && Entries().Contains("espresso-kiosk"), "Search retention.");
        await ClickPlacementControl(Card("espresso-kiosk"));
        await ClickPlacementControl(_categoryBack);
        Check(_sidebarHome.IsVisibleInTree() && ActiveTool == "select" && Session.Serialize() == before, "Back left preview active.");
        await ClickPlacementControl(row);
        Check(_diningFilter == "all" && _search.Text.Length == 0 && Entries().Length == venues.Length, "Reopen did not reset dining.");
        await ClickPlacementControl(Card("espresso-kiosk"));
        ShowBuildCategory("Shops");
        Check(ActiveTool == "select" && Session.Serialize() == before, "Category switch left preview active.");
        ShowBuildCategory("cafes");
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
        ShowBuildCategory(DiningCategory);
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
            Check(Session.Transport.BuildStair(floor,42 - PlacementWidth("stair"),_rules.StairCostMinor).Success, "Backup stairs.");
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
        ShowBuildCategory("restaurants");
        Search("pizza");
        await CaptureMenu("street");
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
