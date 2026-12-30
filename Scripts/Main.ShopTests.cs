using Godot;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private static readonly (string Type, string CaptureName, int Bays, int OldBays, int Places, int StartMinute)[] StoreScenarios =
    [
        ("shop", "convenience", 8, 4, 18, 12 * 60),
        ("electronics", "electronics", 12, 8, 30, 9 * 60 + 9),
        ("video-games", "games", 8, 6, 20, 17 * 60 + 9),
        ("sporting-goods", "sports", 10, 8, 25, 17 * 60 + 9),
        ("computer-store", "computers", 10, 8, 25, 18 * 60 - 1),
        ("clothing-store", "clothing", 10, 6, 25, 18 * 60 - 1),
        ("shoe-store", "shoes", 10, 6, 25, 18 * 60 - 1),
        ("childrens-clothing", "kids", 8, 6, 20, 9 * 60 + 9),
        ("bags-luggage", "bags", 8, 6, 20, 9 * 60 + 9)
    ];
    private const int ShopLiftSize = 6;

    private long SetupShopArrivals(string type, int start)
    {
        static void Check(bool success, string message)
        {
            if (!success) throw new InvalidOperationException(message);
        }
        Session = new GameSession(Catalog, _rules, _locations, "tokyo", "transit", sandbox: true);
        Session.Advance(start * 60 - Session.ClockOriginSeconds);
        Check(Session.BuildLobby(0, 0, 8, 1).Success, "Transit lobby.");
        for (int level = -1; level >= -3; level--)
            Check(Session.BuildFloorSpan(level, 0, 32).Success, "Station floor.");
        // A small lift delivers the train in groups, leaving time to inspect
        // a lightly occupied store before the final passengers arrive.
        Check(Session.Transport.InstallBank(new BankDefinition(1, 2, -3, 0, [-3, -2, -1, 0], ShopLiftSize),
            _rules.ElevatorCostMinor).Success, "Station lift.");
        Check(Session.BuildRoom("subway", 6, -3).Success && Session.BuildRoom(type, 8, 0).Success, "Transit store.");
        return RoomAt(8, 0)!.Id;
    }

    private async Task VerifyShops()
    {
        static void Check(bool success, string message)
        {
            if (!success) throw new InvalidOperationException("Shops: " + message);
        }
        if (OS.GetCmdlineUserArgs().Contains("--management-captures"))
            GetChildren().OfType<DistrictHints>().FirstOrDefault()?.Hide();
        static UInt128 LogoMask(Image image, int center, int top, int scale)
        {
            // Sample the 13 x 9 emblem once per source pixel. Compare silhouettes
            // so changing a background or accent color cannot disguise a duplicate.
            UInt128 mask = 0;
            for (int y = 0; y < 9; y++)
                for (int x = 0; x < 13; x++)
                    if (image.GetPixel(center + (x - 6) * scale, top + y * scale + scale / 2).ToRgba32() == 0xfffef4ff)
                        mask |= (UInt128)1 << (y * 13 + x);
            return mask;
        }
        static void CheckShutters(string type, int width, bool compact)
        {
            string prefix = compact ? "compact-" : "";
            using var roller = RoomSprites.GetImage(type, prefix + "roller");
            Check(roller.GetSize() == new Vector2I(width, 44) && roller.DetectAlpha() == Image.AlphaMode.None,
                $"{type} {prefix}roller must cover the entire frontage below the 12-pixel fascia.");

            // Compare the door and floor against the lowered roller. Electronics
            // also has identical panels on either side of the illuminated sign.
            int pitch = compact ? 33 : 37;
            int side = type == "electronics" ? pitch * (compact ? 2 : 3) : 20;
            using var bank = roller.GetRegion(new Rect2I(0, 0, side, 44));
            using var rail = roller.GetRegion(new Rect2I(0, 38, width, 6));
            bool checkoutLogo = type is "computer-store" or "clothing-store" or "shoe-store" or "childrens-clothing" or "bags-luggage";
            var logos = new HashSet<UInt128>();
            for (int i = 0; i < 20; i++)
            {
                string key = $"{prefix}closed-{i}";
                using var closed = RoomSprites.GetImage(type, key);
                using var left = closed.GetRegion(new Rect2I(0, 12, side, 44));
                using var floor = closed.GetRegion(new Rect2I(0, 50, width, 6));
                Check(left.GetData().SequenceEqual(bank.GetData()) && floor.GetData().SequenceEqual(rail.GetData()),
                    $"{type} {key} has a gap over the door or floor.");
                if (checkoutLogo || type is "video-games" or "sporting-goods")
                {
                    var mask = LogoMask(closed, width / 2, 14, 3);
                    Check(mask != 0 && logos.Add(mask), $"Missing or duplicated {type} logo on {key}.");
                    if (checkoutLogo)
                    {
                        using var open = RoomSprites.GetImage(type, compact ? $"compact-{i}" : $"day-{i}");
                        Check(LogoMask(open, width - 23, 15, 1) == mask, $"{type} checkout logo differs from {key}.");
                    }
                }
                if (type != "electronics") continue;
                using var right = closed.GetRegion(new Rect2I(width - side, 12, side, 44));
                Check(right.GetData().SequenceEqual(bank.GetData()), $"Uneven shutters on {type} {key}.");
            }
        }
        async Task Layout()
        {
            for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Press(Key code)
        {
            foreach (var down in new[] { true, false })
                GetViewport().PushInput(new InputEventKey { Keycode = code, Pressed = down }, true);
            await Layout();
        }
        async Task Capture(string name)
        {
            if (!OS.GetCmdlineUserArgs().Contains("--management-captures")) return;
            await Layout();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            Check(image.SavePng($"res://artifacts/shops-{name}.png") == Error.Ok, "Capture failed " + name);
        }
        void Search(string query)
        {
            _search.Text = query;
            _search.EmitSignal(LineEdit.SignalName.TextChanged, query);
        }
        Button Card() => _roomList.GetNode<Button>("shop");
        string[] Entries() => _roomList.GetChildren().OfType<Button>().Select(b => b.Name.ToString()).Order().ToArray();
        void Choose(OptionButton picker, int index)
        {
            picker.Select(index);
            picker.EmitSignal(OptionButton.SignalName.ItemSelected, (long)index);
        }

        StartDistrict(new(Sandbox: true));
        _runner.SetSpeed(0);
        ShowSidebarHome(false);
        await Layout();
        var row = _sidebarChoices["Shops"].Row;
        var definition = Catalog.Get("shop");
        var retailers = Catalog.Definitions.Where(d => d.Operations.Model == "Shop" && AvailableAtLocation(d)).ToArray();
        var expected = retailers.Select(d => d.Id).Order();
        var original = Session.Serialize();
        Check(row.IsVisibleInTree(), "Missing top-level category.");
        await Capture("home");
        await ClickPlacementControl(row);
        Check(_sidebarPaletteTitle.Text == "SHOPS" && _roomList.IsVisibleInTree() && Entries().SequenceEqual(expected),
            "Retail catalogue is missing an entry, duplicates a room or includes another business.");
        Check(retailers.Length == 32 + ThemedRooms.Count(r => r.Role == "Shop") && _shopGroup.ItemCount == 8 && _shopGroup.IsVisibleInTree(), "Shop profile coverage.");
        Check(_roomList.GetChildren().OfType<Button>().All(b =>
            b.FindChild("Merchandise", true, false) is TextureRect { Texture: not null } &&
            b.FindChild("Interior", true, false) is TextureRect { Texture: not null } &&
            b.FindChild("Availability", true, false) is Label { Text.Length: > 0 }), "Incomplete retail card.");
        await Capture("catalogue");
        for (int i = 1; i < _shopGroup.ItemCount; i++)
        {
            Choose(_shopGroup, i);
            string group = _shopGroup.GetItemText(i);
            Check(Entries().Length > 0 && Entries().SequenceEqual(retailers.Where(d => d.Shop?.Group == group)
                .Select(d => d.Id).Order()), "Group mismatch " + group);
        }
        Choose(_shopGroup, 0);
        Check(definition.Name == "Convenience Store" && definition.Width == 8 && definition.Height == 1,
            "The Convenience Store needs an eight-bay, single-floor footprint.");
        foreach (var phrase in new[] { "convenience store", "corner shop", "corner store" })
        {
            Search(phrase);
            Check(Entries().Contains("shop"), "Missing search result for " + phrase);
        }
        Search("notebooks");
        Check(Entries().Contains("stationery"), "Tag search lost stationery.");
        Search("");
        Choose(_catalogueSort, 2);
        var costs = _roomList.GetChildren().OfType<Button>().Select(b => Catalog.Get(b.Name.ToString()).CostMinor).ToArray();
        Check(costs.SequenceEqual(costs.Order()), "Construction cost order.");
        Choose(_catalogueSort, 0);
        var normalSize = _interfaceTextSize;
        ApplyInterfaceTextSize(20);
        await Layout();
        await Capture("large");
        var shopping = Enumerable.Range(0, _catalogueCategory.ItemCount)
            .Single(i => _catalogueCategory.GetItemText(i) == definition.Category);
        _catalogueCategory.Select(shopping);
        _catalogueFilter.Select(1);
        RefreshRoomList();
        Check(Entries().SequenceEqual(retailers.Where(d => CatalogueGate(d).Length == 0).Select(d => d.Id).Order()),
            "Unlocked retail filter disagrees with the rank gates.");
        await ClickPlacementControl(Card());
        Check(ActiveTool == "room" && ActiveDefinition == definition.Id && Card().ButtonPressed,
            "Entry selection failed at maximum text size.");
        await ClickPlacementControl(_sidebarPalette.GetChild<Button>(0));
        Check(_sidebarHome.IsVisibleInTree() && !Card().IsVisibleInTree() && ActiveTool == "select", "Back left placement active.");
        await Capture("home-large");
        ApplyInterfaceTextSize(normalSize);
        await ClickPlacementControl(_sidebarChoices["Leisure"].Row);
        Check(Entries().SequenceEqual(Catalog.Definitions.Where(IsLeisure).Where(AvailableAtLocation).Select(d => d.Id).Order()) && original == Session.Serialize(),
            "Category navigation changed the world or moved other venues.");

        StartSite(false);
        Check(Session.BuildLobby(0, 0, 6, 1).Success, "Could not build the street entrance.");
        FramePlacement(12, 0);
        Refresh();
        var before = Session.Serialize();
        row.GrabFocus();
        await Press(Key.Enter);
        Check(ShopsOpen, "Keyboard activation did not open the shop catalogue.");
        var locked = Catalog.Get("watch-boutique");
        Choose(_catalogueFilter, 2);
        Check(Entries().Contains(locked.Id) && Entries().Contains(definition.Id) && CatalogueGate(definition).Contains("Requires rank 2"), "Locked shop filter.");
        var lockedCard = _roomList.GetNode<Button>(locked.Id);
        Check(lockedCard.FindChild("Availability", true, false) is Label reason &&
            reason.Text.Contains($"Requires rank {GameSession.RequiredRank(locked)}"), "Missing rank explanation.");
        lockedCard.EmitSignal(BaseButton.SignalName.Pressed);
        Check(_catalogueDialog.Visible && _catalogueText.Text.Contains(locked.Name)
            && ActiveTool == "select" && before == Session.Serialize(), "Locked shop armed a tool or opened the wrong detail.");
        _catalogueDialog.Hide();
        StartDistrict(new(Sandbox: true));
        Check(Session.BuildLobby(0, 0, 6, 1).Success, "Shop fixture lobby.");
        FramePlacement(12, 0);
        Refresh();
        before = Session.Serialize();
        ShowBuildCategory("Shops");
        Choose(_catalogueFilter, 0);
        await ClickPlacementControl(Card());
        _search.GrabFocus();
        Search("definitely no such shop");
        Check(ActiveTool == "select" && _search.HasFocus() && Entries().Length == 0 && _roomList.GetChildren().OfType<Label>().Any(l => l.IsVisibleInTree() && l.Text.Length > 0),
            "Empty search has no explanation.");
        await Press(Key.Escape);
        Check(_search.Text.Length == 0 && !_search.HasFocus() && Entries().SequenceEqual(expected), "Search Escape failed.");
        Search(definition.Name);
        Check(Entries().SequenceEqual(new[] { definition.Id }), "Search did not return the existing shop.");
        await ClickPlacementControl(Card());
        // Put a legal site directly behind the active card and press it again.
        var cardCenter = Canvas.GetGlobalTransformWithCanvas().AffineInverse() * Card().GetGlobalRect().GetCenter();
        Canvas.ChangeZoom(1.45f);
        Canvas.Pan(cardCenter - Canvas.CellCenter(12, 0));
        Check(Canvas.Cell(cardCenter) == (12, 0) && PreviewAt(12, 0).Success, "Invalid click-through fixture.");
        await ClickPlacementControl(Card());
        Check(ActiveTool == "room" && Card().ButtonPressed && Session.Serialize() == before, "A menu click built a shop.");
        Canvas.ResetView();
        FramePlacement(12, 0);
        await PointerMove(12, 0);
        Check(PreviewAt(12, 0).Success && !PreviewAt(2, 0).Success && Session.Serialize() == before,
            "Preview ignored the occupied lobby or menu input placed a room.");
        await Capture("preview");
        await PointerClick(2, 0);
        Check(Session.Serialize() == before, "Invalid placement changed the tower.");
        var cash = World.CashMinor;
        await PointerClick(12, 0);
        var shop = RoomAt(12, 0)!;
        Check(shop.DefinitionId == definition.Id && RoomAt(12 + definition.Width - 1, 0) == shop &&
            World.CashMinor == cash - definition.CostMinor && SelectedId == shop.Id, "Shop identity, cost or footprint changed.");
        await Press(Key.Escape);
        Check(ActiveTool == "select" && !Card().ButtonPressed && Card().IsVisibleInTree(), "Escape did not cancel placement.");
        await Press(Key.Escape);
        Check(_sidebarHome.IsVisibleInTree() && !Card().IsVisibleInTree(), "Escape did not leave the catalogue.");
        await PointerClick(10, 0);
        await PointerClick(13, 0);
        Check(SelectedId == shop.Id && _propertyRoom.IsVisibleInTree(), "Could not inspect the built shop.");

        var storeView = Session.PresentationFor(shop.Id);
        Check(storeView.Capacity == 18, "Incorrect customer capacity.");
        foreach (var (type, _, bays, oldBays, places, _) in StoreScenarios)
        {
            var design = Catalog.Get(type);
            Check(design.Width == bays && design.Height == 1 && design.Operations.Capacity == places, type + " dimensions");
            if (type == "computer-store")
                Check(design.Operations.StaffRequired == 2 && _rules.For(type) is { Staff: 2, PriceMinor: 10900 },
                    "Computer Store needs two staff and a $109 default price.");
            foreach (int width in new[] { oldBays * 27 - 3, bays * 27 - 3 })
            {
                CheckShutters(type, width, width == oldBays * 27 - 3);
                var line = Enumerable.Range(0, places).Select(i => TowerCanvas.StoreQueueX(width, i, places)).ToArray();
                Check(line.Distinct().Count() == places && line.Min() - 8 >= 27 && line.Max() < width - 40,
                    "The full waiting line must clear the left wall and fit beside the till.");
            }
            var looks = new HashSet<Texture2D>();
            for (int i = 0; i < 20; i++)
            {
                var placed = shop with { DefinitionId = type, X = i * bays };
                var art = Canvas.RoomPreview(design, placed.X, 0);
                Check(looks.Add(art) && art.GetSize() == new Vector2(bays * 27 - 3, 56) &&
                    art == Canvas.RoomArtwork(storeView with { Room = placed }) &&
                    art == RoomSprites.Get(type, $"day-{i}") &&
                    RoomSprites.Get(type, $"foreground-{i}").GetSize() == art.GetSize() &&
                    RoomSprites.Get(type, $"closed-{i}").GetSize() == art.GetSize(), type + " storefront " + i);
                var legacy = placed with
                {
                    LegacyShop = type == "shop", LegacyElectronics = type == "electronics",
                    LegacyVideoGames = type == "video-games", LegacySportingGoods = type == "sporting-goods",
                    LegacyComputerStore = type == "computer-store", LegacyClothingStore = type == "clothing-store",
                    LegacyShoeStore = type == "shoe-store", LegacyChildrensClothing = type == "childrens-clothing",
                    LegacyBagsLuggage = type == "bags-luggage"
                };
                var compact = Canvas.RoomArtwork(storeView with { Room = legacy });
                Check(compact.GetSize() == new Vector2(oldBays * 27 - 3, 56) &&
                    compact == RoomSprites.Get(type, $"compact-{i}") &&
                    RoomSprites.Get(type, $"compact-foreground-{i}").GetSize() == compact.GetSize() &&
                    RoomSprites.Get(type, $"compact-closed-{i}").GetSize() == compact.GetSize(), "Compact " + type + i);
                if (type == "electronics")
                    for (int phase = 1; phase <= 3; phase++)
                        Check(RoomSprites.Get(type, $"screen-{i}-{phase}").GetSize() == new Vector2(32, 18), "TV screen " + i);
            }
            Check(Canvas.RoomPreview(design, 0, 1) == Canvas.RoomPreview(design, bays * 7, 0)
                && Canvas.RoomPreview(design, bays * 20, 0) == Canvas.RoomPreview(design), type + " rotation.");
        }
        GD.Print("CONVENIENCE_STORE_PASS: 8 x 1, 18 customers, 20 open and closed designs at both widths.");

        // Branch from the placed shop. Check a real purchase across load, then use the
        // empty checkpoint for an immediate hammer click without advancing the clock.
        var empty = Session.Serialize();
        var lobby = World.Rooms.Single(r => r.DefinitionId == "lobby" && r.Floor == 0);
        for (int i = 0; i < 24000 && Session.RetailOrders.Count == 0; i++) Session.Step();
        var first = Session.RetailOrders.First();
        var inbound = Session.Transport.Journeys.Single(j => j.PersonId == first.PersonId);
        Check(inbound.Floor == 0 && inbound.X == lobby.X && inbound.DestinationX == shop.X
            && first.Status == FoodOrderStatus.Traveling && !World.Ledger.Any(e => e.Category == "Sales.Shop"),
            "The customer must start at the actual entrance with an unpaid order.");
        for (int i = 0; i < 24000 && !Session.RetailOrders.Any(o => o.Status == FoodOrderStatus.Serving); i++) Session.Step();
        var order = Session.RetailOrders.First(o => o.Status == FoodOrderStatus.Serving);
        Check(order.Id == first.Id && Session.Occupancy(shop.Id) == 1 && order.QueuedAt > first.CreatedAt
            && !World.Ledger.Any(e => e.Category == "Sales.Shop"), "The visitor skipped the trip or paid before service.");
        Canvas.VerifyOccupantAnchors();
        if (OS.GetCmdlineUserArgs().Contains("--management-captures"))
        {
            Refresh();
            Canvas.ChangeZoom(3f / Canvas.Zoom);
            Canvas.Pan(new Vector2(Canvas.Size.X * .42f, Canvas.Size.Y * .48f) - Canvas.CellCenter(16, 0));
            await Capture("convenience");
            Canvas.ResetView();
            FramePlacement(12, 0);
        }
        var path = System.IO.Path.Combine(_saveDirectory, "shops.json");
        var saved = Session.Serialize();
        var previous = Session;
        Check(SaveTo(path), "Shop checkpoint failed.");
        LoadFrom(path);
        Check(Session != previous && Session.Serialize() == saved && RoomAt(12, 0) == shop, "Loading changed the active shop.");
        Session.Advance(checked((int)(order.CompletesAt - Session.Tick + 1)));
        Check(Session.RetailOrders.Single(o => o.Id == order.Id).Status == FoodOrderStatus.Completed &&
            World.Ledger.Single(e => e.EntityId == shop.Id && e.Category == "Sales.Shop").AmountMinor == order.AgreedPriceMinor,
            "The restored order did not settle once at the original price.");
        var exit = Session.Transport.Journeys.Single(j => j.PersonId == order.PersonId);
        Check(exit.DestinationFloor == 0 && exit.DestinationX == lobby.X, "The shopper has no route out.");
        for (int i = 0; i < 300 && Session.People.Any(p => p.Id == order.PersonId); i++) Session.Step();
        Check(!Session.People.Any(p => p.Id == order.PersonId) &&
            !Session.Transport.Journeys.Any(j => j.PersonId == order.PersonId) && Session.CompletedTrips >= 2,
            "The shopper failed to leave through the lobby.");
        GD.Print($"SHOP_ROUND_TRIP_PASS person {order.PersonId}, lobby bay {lobby.X + 1}, shop bay {shop.X + 1}, " +
            $"order {order.Id} paid {order.AgreedPriceMinor} minor units at {order.CompletesAt}, exited at {Session.Tick}.");

        Session = GameSession.Deserialize(Catalog, _rules, _locations, empty);
        ResetSessionView();
        FramePlacement(12, 0);
        var hammer = _toolButtons["demolish"].GetGlobalRect().GetCenter();
        foreach (var down in new[] { true, false })
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = hammer }, true);
        await PointerMove(13, 0);
        Check(Canvas.DemolitionHoverId == shop.Id, "Hammer did not target the placed shop.");
        await PointerClick(13, 0);
        Check(RoomAt(12, 0) == null && Session.OperationFor(shop.Id) == null && World.HasFloor(0, 12) &&
            World.CashMinor == cash - definition.CostMinor + definition.CostMinor / 2, "Shop demolition changed salvage or floor.");
        Check(World.ApplyOperatingTransaction(definition.CostMinor - 1 - World.CashMinor, Session.Tick,
            "Test.Expense", null, "Funds one cent below the shop cost.").Success, "Could not test low funds.");
        Refresh();
        await ClickPlacementControl(row);
        Check(Card().FindChild("Availability", true, false) is Label availability &&
            availability.Text.Contains("Insufficient funds", StringComparison.OrdinalIgnoreCase), "Missing budget explanation.");
        before = Session.Serialize();
        await ClickPlacementControl(Card());
        await PointerClick(12, 0);
        Check(!PreviewAt(12, 0).Success && before == Session.Serialize(), "Unaffordable shop was built.");
        if (OS.GetCmdlineUserArgs().Contains("--shops-smoke"))
        {
            // Use real trains to exercise the instant queue and browsing floors.
            foreach (var (type, name, bays, _, places, start) in StoreScenarios)
            {
                bool browsing = type != "shop";
                long transitStoreId = SetupShopArrivals(type, start);
                int staff = Catalog.Get(type).Operations.StaffRequired;
                int Clerks() => TowerCanvas.OpenRegisters(Session.PresentationFor(transitStoreId));
                Check(Clerks() == staff && Session.Occupancy(transitStoreId) == 0, "Opening shift in " + type);
                Check(Session.SetStaff(transitStoreId, 0).Success && Clerks() == 0, "Unstaffed register in " + type);
                Check(Session.SetStaff(transitStoreId, staff).Success && Clerks() == staff, "Restaffing " + type);
                Check(Session.SetOpen(transitStoreId, false).Success && Clerks() == 0, "Closed shift in " + type);
                Check(Session.SetOpen(transitStoreId, true).Success && Clerks() == staff, "Reopening " + type);
                ResetSessionView();
                SelectedId = transitStoreId;
                Refresh();
                Canvas.ChangeZoom(2.4f / Canvas.Zoom);
                int center = 8 + bays / 2;
                Canvas.Pan(new Vector2(Canvas.Size.X * .44f, Canvas.Size.Y * .40f) - Canvas.CellCenter(center, 0));
                // Keep the pointer over the empty sky so a subway hint cannot obscure the shop.
                if (OS.GetCmdlineUserArgs().Contains("--management-captures")) await PointerMove(center, 1);
                if (type == "electronics") await Capture(name);
                Session.Advance(60);
                for (int i = 0; i < 500 && Session.Occupancy(transitStoreId) < ShopLiftSize; i++) Session.Step();
                Check(Session.Occupancy(transitStoreId) >= ShopLiftSize && Session.Occupancy(transitStoreId) < places,
                    "Missing first group of shoppers for " + type);
                Refresh();
                Canvas.VerifyShoppingMotion(Session.PresentationFor(transitStoreId));
                await Capture(name + "-light");
                for (int i = 0; i < 500 && Session.Occupancy(transitStoreId) < places; i++) Session.Step();
                Check(Session.Occupancy(transitStoreId) == places, "Transit shoppers did not fill " + type);
                Refresh();
                Canvas.VerifyOccupantAnchors();
                var showroom = Session.PresentationFor(transitStoreId);
                if (browsing)
                    Check(showroom.VisitorsInside == places && showroom.Workload == 0, "Full browsing floor for " + type);
                else
                    Check(showroom.Workload == 1 && showroom.OutsideQueue > 0, "Convenience Store checkout and queue.");
                Canvas.VerifyShoppingMotion(showroom);
                await Capture(name + "-rush");
                Check(_propertyMetrics[0].Value.Text == $"{places} / {places}", "Full store capacity display.");
                if (browsing)
                {
                    var line = Session.PresentationFor(transitStoreId);
                    for (int i = 0; i < 300 && (line.Workload < staff || line.OutsideQueue == 0); i++)
                    {
                        Session.Step();
                        line = Session.PresentationFor(transitStoreId);
                    }
                    Refresh();
                    Check(line.Workload == staff && Clerks() == staff && line.OutsideQueue > 0, type + " checkout and queue.");
                    Canvas.VerifyOccupantAnchors();
                    Canvas.VerifyShoppingMotion(line);
                    await Capture(name + "-checkout");
                    GD.Print(type switch
                    {
                        "electronics" => "ELECTRONICS_STORE_PASS: 12 x 1, 30 shoppers, two tills, 20 designs, 4 screen frames and both widths.",
                        "video-games" => "VIDEO_GAME_STORE_PASS: 8 x 1, 20 shoppers, checkout, 20 distinct logos at both widths.",
                        "sporting-goods" => "SPORTING_GOODS_STORE_PASS: 10 x 1, 25 shoppers, checkout, 20 distinct logos at both widths.",
                        "computer-store" => "COMPUTER_STORE_PASS: 10 x 1, 25 shoppers, two tills, 20 matching logos at both widths.",
                        "clothing-store" => "CLOTHING_STORE_PASS: 10 x 1, 25 shoppers, shirt browsing, 20 matching logos at both widths.",
                        "shoe-store" => "SHOE_STORE_PASS: 10 x 1, 25 shoppers, shoe comparisons, 20 matching logos at both widths.",
                        "childrens-clothing" => "CHILDRENS_CLOTHING_PASS: 8 x 1, 20 shoppers, outfit browsing, 20 matching logos at both widths.",
                        "bags-luggage" => "BAGS_LUGGAGE_PASS: 8 x 1, 20 shoppers, suitcase browsing, 20 matching logos at both widths.",
                        _ => throw new InvalidOperationException("Unexpected browsing store " + type)
                    });
                }
            }
            foreach (var (type, name, bays, _, _, _) in StoreScenarios)
            {
                if (!OS.GetCmdlineUserArgs().Contains("--management-captures")) break;
                Session = new GameSession(Catalog, _rules, _locations, "tokyo", "transit", sandbox: true);
                Session.Advance(11 * 3600 - Session.ClockOriginSeconds);
                Check(Session.BuildLobby(0, 0, 8, 1).Success && Session.BuildRoom(type, 8, 0).Success, name + " shutter test.");
                var store = RoomAt(8, 0)!;
                ResetSessionView();
                SelectedId = store.Id;
                Refresh();
                Check(Session.PresentationFor(store.Id).SpriteState != RoomVisualState.Closed, name + " must start open.");
                Canvas.ChangeZoom(2.4f / Canvas.Zoom);
                int center = store.X + bays / 2;
                Canvas.Pan(new Vector2(Canvas.Size.X * .44f, Canvas.Size.Y * .40f) - Canvas.CellCenter(center, 0));
                await Layout();
                if (type is not ("electronics" or "shop")) await Capture(name);
                _runner.SetSpeed(1);
                Check(Session.SetOpen(store.Id, false).Success, "Close " + name);
                Refresh();
                for (int i = 0; i < 24; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                Check(Canvas.StoreShutterMoving(store.Id), name + " shutters should be partway down.");
                await Capture(name + "-moving");
                for (int i = 0; i < 55; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                Check(!Canvas.StoreShutterMoving(store.Id) && Session.PresentationFor(store.Id).SpriteState == RoomVisualState.Closed,
                    name + " shutters should be fully closed.");
                await Capture(name + "-closed");
                _runner.SetSpeed(0);
            }
            // Exercise the same construction, selection, editing and demolition
            // callbacks for every card, reusing one clear sandbox footprint.
            Session = new GameSession(Catalog, _rules, _locations, sandbox: true);
            Check(Session.BuildLobby(0,0,6,1).Success, "Sandbox lobby.");
            ResetSessionView();
            ShowBuildCategory("Shops");
            await Layout();
            foreach (var d in retailers)
            {
                var button = _roomList.GetNode<Button>(d.Id);
                button.EmitSignal(BaseButton.SignalName.Pressed);
                Check(ActiveTool == "room" && ActiveDefinition == d.Id && PreviewAt(12,0).Success, "Select " + d.Id);
                var funds = World.CashMinor;
                ClickAt(12,0);
                var built = RoomAt(12,0)!;
                Check(built.DefinitionId == d.Id && SelectedId == built.Id && RoomAt(11 + d.Width,0) == built &&
                    World.CashMinor == funds - d.CostMinor, "Build " + d.Id);
                SetTool("select");
                ClickAt(13,0);
                OpenSelectedFacility();
                Check(_facility.Visible && _facilityLiveText.Text.Contains("PLAYER-OPERATED SHOP")
                    && _facilityLiveText.Text.Contains(d.Shop!.Group) && _facilityOpen != null, "Inspector " + d.Id);
                var edits = Session.RoomEdits(built.Id);
                Check(edits.Contains(RoomEdit.Price) && edits.Contains(RoomEdit.Staff) &&
                    edits.Contains(RoomEdit.Offering) == (d.Id == "shop"), "Unsupported controls " + d.Id);
                _facilityOpen!.ButtonPressed = false;
                Check(Session.OperationFor(built.Id)!.Open == false, "Close " + d.Id);
                _facilityOpen.ButtonPressed = true;
                Check(Session.OperationFor(built.Id)!.Open, "Reopen " + d.Id);
                _facility.Hide();
                OpenRoomEdit(built.Id,RoomEdit.Price);
                _editValue.Text = "23.15";
                PreviewRoomEdit(); SubmitRoomEdit();
                Check(Session.OperationFor(built.Id)!.PriceMinor == 2315, "Set price " + d.Id);
                var snapshot = Session.Serialize();
                Session = GameSession.Deserialize(Catalog, _rules, _locations, snapshot);
                Check(Session.Serialize() == snapshot && Session.ProductForRoom(built.Id) != null,
                    "Restore " + d.Id);
                SetTool("demolish"); ClickAt(12,0);
                Check(RoomAt(12,0) == null && Session.OperationFor(built.Id) == null, "Demolish " + d.Id);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            GD.Print($"SHOP_COLLECTION_PASS {retailers.Length} shop cards built, inspected, closed, reopened, repriced, saved, loaded and demolished.");

            // A live sales floor for seeing the selected card beside its
            // completed room and checking an actual extended shift.
            for (int level = 1; level <= 3; level++) Check(Session.BuildFloorSpan(level, level == 1 ? 4 : 8, 37).Success, "Shop floor.");
            foreach (var (level, x, type) in new (int, int, string)[]
            {
                (0,6,"supermarket"), (0,20,"stationery"), (0,24,"bookshop"), (0,30,"bakery-shop"), (0,34,"service-room"),
                (1,4,"clothing-store"), (1,14,"cosmetics"), (1,20,"toy-shop"), (1,26,"mobile-accessories"),
                (1,30,"florist"), (1,34,"security-room"),
                (2,8,"office"), (2,13,"office"), (2,20,"office"), (2,25,"office"), (2,30,"cafe"), (2,34,"public-restroom"),
                (3,8,"utility-room"), (3,12,"studio"), (3,20,"studio"), (3,24,"hotel-room"), (3,27,"hotel-room"),
                (3,30,"utility-room")
            })
                Check(Session.BuildRoom(type,x,level).Success, "Retail street " + type);
            var lift = Session.Transport.InstallBank(new BankDefinition(1,18,0,3,[0,1,2,3],12),_rules.ElevatorCostMinor);
            Check(lift.Success, "Retail street lift " + lift.Message);
            var bookshop = RoomAt(24,0)!;
            Session.Advance(3 * 3600);
            for (int n = 0; n < 720 && !Session.RetailOrders.Any(o => o.RoomId == bookshop.Id &&
                    o.Status == FoodOrderStatus.Browsing); n++) Session.Advance(30);
            Canvas.ResetView(); Canvas.ChangeZoom(1.7f / Canvas.Zoom); FramePlacement(23,1);
            SetTool("select"); ClickAt(24,0);
            Choose(_shopGroup, Enumerable.Range(1,_shopGroup.ItemCount-1)
                .Single(i => _shopGroup.GetItemText(i) == Catalog.Get("bookshop").Shop!.Group));
            _sidebarScroll.ScrollVertical = 0;
            await Capture("books");
            ShowSidebarHome(true);
            ManageWorldRoom(bookshop.Id);
            Check(!_manageControls.ContainsKey("edit-Offering"), "Single-product shop must not offer product changes.");
            ((Button)_manageControls["detail-tab-Orders"]).EmitSignal(BaseButton.SignalName.Pressed);
            await Layout();
            await Capture("orders");
            long overtime = Session.ShopExtensionCost(bookshop.Id);
            var prior = World.CashMinor;
            Check(overtime > 0 && _manageControls["extend-shop"].Visible, "Missing overtime shift.");
            ((Button)_manageControls["extend-shop"]).EmitSignal(BaseButton.SignalName.Pressed);
            Check(World.CashMinor == prior - overtime && Session.ShopExtensionCost(bookshop.Id) == 0 &&
                !_manageControls["extend-shop"].Visible, "Repeatable or uncharged overtime.");
            ((Button)_manageControls["detail-tab-Money"]).EmitSignal(BaseButton.SignalName.Pressed);
            await Capture("finances");
            ShowRoomReport(bookshop.Id);
            Check(_report.Finance.Transactions.Count(t => t.Entry.Category == "Operations.Overtime") == 1 &&
                _report.Finance.Transactions.All(t => t.RoomId == bookshop.Id), "Overtime reporting and shop report scope.");
            await Capture("report");
        }
        GD.Print("SHOPS_SMOKE_PASS: category, search, selection, text scale, input isolation, preview, placement, inspection, live order reload, demolition and funds.");
    }
}
