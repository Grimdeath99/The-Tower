using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task VerifyHotel()
    {
        static void Check(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException("Hotel catalogue: " + detail);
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
        Task Shortcut(string action) => Press(DistrictInput.Get(Preferences.Bindings, action, 0));
        bool capture = OS.GetCmdlineUserArgs().Contains("--hotel-captures");
        async Task Capture(string name)
        {
            if (!capture) return;
            await Layout();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            Check(image.SavePng($"res://artifacts/hotel-{name}.png") == Error.Ok, "Capture failed " + name);
        }
        void Search(string query)
        {
            _search.Text = query;
            _search.EmitSignal(LineEdit.SignalName.TextChanged, query);
        }
        static void Choose(OptionButton picker, int index)
        {
            picker.Select(index);
            picker.EmitSignal(OptionButton.SignalName.ItemSelected, (long)index);
        }

        var savedKeys = DistrictInput.Normalize("zoom_in=J,KpAdd");
        Check(DistrictInput.Get(savedKeys, "zoom_in", 0) == Key.J && DistrictInput.Get(savedKeys, "hotel", 0) != Key.J,
            "The new shortcut displaced a saved key.");
        var d = Catalog.Get("hotel-room");
        var rule = _rules.For(d.Id)!;
        var expected = Catalog.Definitions.Where(IsHotel).Where(AvailableAtLocation).Select(f => f.Id).Order();
        var row = _sidebarChoices["Hotel"].Row;
        string[] Entries() => _roomList.GetChildren().OfType<Button>().Select(b => b.Name.ToString()).ToArray();
        Button Card() => _roomList.GetNode<Button>(d.Id);

        StartSite(false);
        Check(GameSession.RequiredRank(d) == 3 && CatalogueGate(d).Contains("Requires rank 3"), "Basic hotel permit.");
        StartDistrict(new(Sandbox: true));
        _runner.SetSpeed(0);
        ShowSidebarHome(false);
        await Layout();
        var original = Session.Serialize();
        Check(row.IsVisibleInTree() && row.GetParent() == _sidebarChoices["Shops"].Row.GetParent()
            && row.GetParent() == _sidebarChoices["Residential"].Row.GetParent()
            && _sidebarChoices["Hotel"].Icon.Texture != null, "Missing hotel row or icon.");
        await ClickPlacementControl(row);
        Check(_sidebarPaletteTitle.Text == "HOTEL" && _catalogueFilter.Selected == 0
            && Entries().Order().SequenceEqual(expected) && ActiveTool == "select", "Hotel did not open the full catalogue.");
        await Capture("catalogue");
        var labels = string.Join(" ", Card().FindChildren("*", "Label", true, false).Cast<Label>().Select(l => l.Text));
        Check(Card().FindChild("Interior", true, false) is TextureRect { Texture: not null } &&
            Card().FindChild("Availability", true, false) is Label { Text.Length: > 0 } &&
            new[] { d.Name, "Build cost", ExactMoney(d.CostMinor), "Nightly rate", ExactMoney(rule.PriceMinor),
                ExactMoney(rule.UpkeepMinor), $"{rule.Capacity} guest", $"{rule.StayDays} night",
                $"{d.Width} × {d.Height}", $"Rank {GameSession.RequiredRank(d)}" }
            .All(value => labels.Contains(value, StringComparison.OrdinalIgnoreCase)), "Card fields: " + labels);
        foreach (int index in new[] { 1, 2, 0 })
        {
            Choose(_catalogueFilter, index);
            Check(Entries().Contains(d.Id) == (index == 0 || (index == 1) == (CatalogueGate(d).Length == 0)),
                "Rank filter disagrees with placement gate.");
        }
        Search(d.Id);
        Check(Entries().SequenceEqual(new[] { d.Id }), "Stable ID search.");
        await ClickPlacementControl(Card());
        _search.GrabFocus();
        Search("Condominium");
        Check(Entries().Length == 0 && ActiveTool == "select" && _search.HasFocus(), "Filtered preview stayed active.");
        await Press(Key.Escape);
        Check(!_search.HasFocus() && Entries().Order().SequenceEqual(expected), "Search Escape.");
        await ClickPlacementControl(_categoryBack);
        Check(_sidebarChoices["Hotel"].Marker.IsVisibleInTree(), "No selected category highlight.");
        await Capture("home");

        var window = GetWindow();
        var size = window.Size;
        int textSize = _interfaceTextSize;
        if (capture) window.Size = new(960, 540);
        await Layout();
        row.GrabFocus();
        await Press(Key.Enter);
        Check(_sidebarCategory == "Hotel" && Card().IsVisibleInTree(), "Keyboard category activation.");
        await Capture("compact");
        ApplyInterfaceTextSize(20);
        await Layout();
        Card().GrabFocus();
        await Layout();
        Check(_sidebarScroll.GetGlobalRect().Intersects(Card().GetGlobalRect()), "Card unreachable with large text.");
        await Press(Key.Enter);
        Check(ActiveTool == "room" && ActiveDefinition == d.Id && Card().ButtonPressed, "Keyboard preview.");
        await Shortcut("residential");
        Check(ActiveTool == "select" && _sidebarCategory == "Residential" &&
            Entries().Order().SequenceEqual(Catalog.Definitions.Where(IsHousing).Where(AvailableAtLocation).Select(home => home.Id).Order()),
            "Residential route or preview cancellation.");
        ApplyInterfaceTextSize(textSize);
        if (capture) window.Size = size;
        await Layout();
        await Shortcut("hotel");
        Check(_sidebarCategory == "Hotel" && Card().HasFocus(), "Hotel shortcut did not focus the original guest room.");
        await ClickPlacementControl(Card());
        await ClickPlacementControl(_categoryBack);
        await ClickPlacementControl(_sidebarChoices["Shops"].Row);
        Check(ActiveTool == "select" && Entries().Contains("shop") && !Entries().Contains(d.Id), "Retail route.");
        await Shortcut("hotel");
        var cleaning = _sidebarPalette.FindChild("HotelCleaningLink", true, false) as Button
            ?? throw new InvalidOperationException("No link to the shared cleaning depot.");
        await ClickPlacementControl(cleaning);
        await Layout();
        Check(_sidebarCategory == "Utilities" && _utilityFilter == "operations" && _roomList.GetNode<Button>("service-room").HasFocus()
            && ActiveTool == "select", "Cleaning link did not focus the shared service card.");
        await Shortcut("services");
        Check(_sidebarCategory == "Services" && !Entries().Contains(d.Id) && !Entries().Contains("service-room")
            && !Entries().Contains("security-room") && Entries().Contains("public-restroom"), "Shared service placement.");
        await Shortcut("rooms");
        Check(_sidebarCategory == "Rooms" && _lobbyTool.IsVisibleInTree() && _lobbyHeights.Count == 3
            && !Entries().Contains(d.Id), "Rooms or lobby routing.");
        ShowBuildCategory("Hospitality");
        Check(_sidebarCategory == "Hotel" && Entries().Order().SequenceEqual(expected), "Legacy category routing.");
        await Shortcut("rooms");
        Search(d.Id);
        Check(Entries().Count(id => id == d.Id) == 1, "Global search lost or duplicated the guest room.");
        Search("");
        Choose(_catalogueCategory, 1);
        Check(Entries().Count(id => id == d.Id) == 1 && Entries().Contains("office"), "All buildings routing.");
        await ClickPlacementControl(Card());
        Check(_sidebarCategory == "Hotel" && ActiveTool == "room" && ActiveDefinition == d.Id &&
            Card().ButtonPressed, "All buildings selected a different room or left a hidden preview.");
        await Press(Key.Escape);
        Check(Session.Serialize() == original, "Browsing, cancelling or switching categories changed the district.");

        StartDistrict(new(Sandbox: true));
        Check(Session.BuildLobby(0, 0, 6, 1).Success, "Fixture lobby.");
        Refresh();
        FramePlacement(12, 0);
        var before = Session.Serialize();
        await ClickPlacementControl(row);
        await ClickPlacementControl(Card());
        // A legal ground-floor footprint directly behind the button catches clicks leaking into the world.
        var centre = Canvas.GetGlobalTransformWithCanvas().AffineInverse() * Card().GetGlobalRect().GetCenter();
        Canvas.ChangeZoom(1.45f);
        Canvas.Pan(centre - Canvas.CellCenter(12, 0));
        Check(Canvas.Cell(centre) == (12, 0) && PreviewAt(12, 0).Success, "Click-through fixture.");
        await ClickPlacementControl(Card());
        Check(ActiveTool == "room" && Session.Serialize() == before, "Card press placed a room.");
        await Press(Key.Escape);
        Check(ActiveTool == "select" && !Card().ButtonPressed && Card().IsVisibleInTree(), "Cancel preview.");
        await Press(Key.Escape);
        Check(_sidebarHome.IsVisibleInTree() && Session.Serialize() == before, "Cancel catalogue.");
        Canvas.ResetView();
        FramePlacement(12, 0);
        await Shortcut("hotel");
        await ClickPlacementControl(Card());
        await PointerMove(12, 0);
        Check(PreviewAt(12, 0).Success && !PreviewAt(2, 0).Success && !PreviewAt(12, 1).Success
            && !PreviewAt(World.SiteWidth - 1, 0).Success, "Placement constraints.");
        await Capture("preview");
        await PointerClick(2, 0);
        Check(Session.Serialize() == before, "Invalid placement changed the world.");
        var cash = World.CashMinor;
        int count = World.Rooms.Count, transactions = World.Ledger.Count;
        await PointerClick(12, 0);
        var room = RoomAt(12, 0);
        Check(room != null && room.DefinitionId == d.Id && World.RoomWidth(room) == d.Width &&
            World.RoomHeight(room) == d.Height && SelectedId == room.Id && World.Rooms.Count == count + 1 &&
            World.CashMinor == cash - d.CostMinor && World.Ledger.Count == transactions + 1, "Build identity or charge.");
        await Press(Key.Escape);
        await VerifyHotelSave();
        await VerifyRoomPricing();
        await VerifyHotelExpansion();
        GD.Print("HOTEL_SMOKE_PASS: Hotel routing, guest card, search, shared services, keyboard, layout, preview, single charge and saved stays.");
    }
}
