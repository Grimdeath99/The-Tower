using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task VerifyShops()
    {
        static void Check(bool success, string message)
        {
            if (!success) throw new InvalidOperationException("Shops: " + message);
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

        _runner.SetSpeed(0);
        ShowSidebarHome(false);
        await Layout();
        var row = _sidebarChoices["Shops"].Row;
        var definition = Catalog.Get("shop");
        var expected = Catalog.Definitions.Where(d => d.Operations.Model == "Shop").Select(d => d.Id).Order();
        var original = Session.Serialize();
        Check(row.IsVisibleInTree(), "Missing top-level category.");
        await Capture("home");
        await ClickPlacementControl(row);
        Check(_sidebarPaletteTitle.Text == "SHOPS" && _roomList.IsVisibleInTree() && Entries().SequenceEqual(expected),
            "Retail catalogue is missing an entry, duplicates a room or includes another business.");
        await Capture("catalogue");
        var normalSize = _interfaceTextSize;
        ApplyInterfaceTextSize(20);
        await Layout();
        await Capture("large");
        var shopping = Enumerable.Range(0, _catalogueCategory.ItemCount)
            .Single(i => _catalogueCategory.GetItemText(i) == definition.Category);
        _catalogueCategory.Select(shopping);
        _catalogueFilter.Select(1);
        RefreshRoomList();
        Check(Entries().SequenceEqual(expected), "Unlocked retail filter lost the shop.");
        await ClickPlacementControl(Card());
        Check(ActiveTool == "room" && ActiveDefinition == definition.Id && Card().ButtonPressed,
            "Entry selection failed at maximum text size.");
        await ClickPlacementControl(_sidebarPalette.GetChild<Button>(0));
        Check(_sidebarHome.IsVisibleInTree() && !Card().IsVisibleInTree() && ActiveTool == "select", "Back left placement active.");
        await Capture("home-large");
        ApplyInterfaceTextSize(normalSize);
        await ClickPlacementControl(_sidebarChoices["Leisure"].Row);
        Check(Entries().SequenceEqual(new[] { "cafe", "cinema", "event-hall" }) && original == Session.Serialize(),
            "Category navigation changed the world or moved other venues.");

        StartSite(false);
        Check(Session.BuildLobby(0, 0, 6, 1).Success, "Could not build the street entrance.");
        FramePlacement(12, 0);
        Refresh();
        var before = Session.Serialize();
        // The shipping catalogue has only a rank-one shop. Exercise the lock explanation
        // off-tree with a stricter requirement, without adding an entry or changing content.
        var locked = definition with { MinimumRank = World.Rank + 1 };
        using (var state = new Label())
        {
            UpdateShopState(state, locked, CatalogueGate(locked));
            Check(state.Text.Contains($"Requires rank {locked.MinimumRank}"), "Missing rank explanation.");
            state.Free();
        }
        row.GrabFocus();
        await Press(Key.Enter);
        Check(ShopsOpen, "Keyboard activation did not open the shop catalogue.");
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
        GD.Print("SHOPS_SMOKE_PASS: category, search, selection, text scale, input isolation, preview, placement, inspection, live order reload, demolition and funds.");
    }
}
