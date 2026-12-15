using Godot;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task VerifyResidential()
    {
        static void Check(bool success, string message)
        {
            if (!success) throw new InvalidOperationException("Residential: " + message);
        }
        async Task Layout()
        {
            for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Press(Key key)
        {
            foreach (var down in new[] { true, false })
                GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down }, true);
            await Layout();
        }
        bool capture = OS.GetCmdlineUserArgs().Contains("--residential-captures");
        async Task Capture(string name)
        {
            if (!capture) return;
            await Layout();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            Check(image.SavePng($"res://artifacts/residential-{name}.png") == Error.Ok, "Capture failed " + name);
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
        Button Card(string id) => _roomList.GetNode<Button>(id);
        string[] Entries() => _roomList.GetChildren().OfType<Button>().Select(b => b.Name.ToString()).ToArray();
        var homes = new[] { Catalog.Get("studio"), Catalog.Get("condo") };
        var row = _sidebarChoices["Residential"].Row;
        var back = _sidebarPalette.GetNode<Button>("BackToCategories");

        _runner.SetSpeed(0);
        ShowSidebarHome(false);
        await Layout();
        var original = Session.Serialize();
        var legacyKeys = DistrictInput.Normalize("rooms=H,None");
        Check(DistrictInput.Get(legacyKeys,"rooms",0) == Key.H &&
            DistrictInput.Get(legacyKeys,"residential",0) != Key.H, "Saved key displaced by the Residential default.");
        Check(row.IsVisibleInTree() && row.GetParent() == _sidebarChoices["Shops"].Row.GetParent()
            && _sidebarChoices["Residential"].Icon.Texture != null, "Missing category or icon.");
        await ClickPlacementControl(row);
        Check(_sidebarPaletteTitle.Text == "RESIDENTIAL" && _roomList.IsVisibleInTree()
            && Entries().Order().SequenceEqual(homes.Select(d => d.Id).Order()), "Unexpected housing catalogue.");
        await Capture("catalogue");
        foreach (var d in homes)
        {
            var card = Card(d.Id);
            var text = string.Join(" ", card.FindChildren("*", "Label", true, false).Cast<Label>().Select(l => l.Text));
            var rule = _rules.For(d.Id)!;
            Check(card.FindChild("Interior", true, false) is TextureRect { Texture: not null } &&
                card.FindChild("Availability", true, false) is Label { Text.Length: > 0 } &&
                text.Contains(d.Name) && text.Contains(ExactMoney(d.CostMinor)) && text.Contains(ExactMoney(rule.UpkeepMinor))
                && text.Contains(ExactMoney(rule.PriceMinor)) && text.Contains($"{d.Width} × {d.Height}")
                && text.Contains($"Rank {d.MinimumRank}")
                && text.Contains($"{rule.Capacity} resident", StringComparison.OrdinalIgnoreCase)
                && (rule.Model == "Home" ? text.Contains("rent", StringComparison.OrdinalIgnoreCase) :
                    new[] { "owner", "sale", "buyer" }.Any(word => text.Contains(word, StringComparison.OrdinalIgnoreCase))),
                "Incomplete " + d.Id + " card: " + text);
        }
        Choose(_homeTenure, 1);
        Check(Entries().SequenceEqual(new[] { "studio" }), "Rental filter.");
        Choose(_homeTenure, 2);
        Check(Entries().SequenceEqual(new[] { "condo" }), "Ownership filter.");
        Choose(_homeTenure, 0);
        OpenCatalogueEntry("condo");
        Check(_catalogueText.Text.Contains("Reacquisition") && _catalogueText.Text.Contains(HousingPrice(homes[1]))
            && Session.Serialize() == original, "Ownership guide.");
        _catalogueDialog.Hide();
        OpenCatalogueEntry("studio");
        Check(_catalogueText.Text.Contains("lease") && _catalogueText.Text.Contains(HousingPrice(homes[0]))
            && Session.Serialize() == original, "Rental guide.");
        _catalogueDialog.Hide();
        Choose(_catalogueSort, 1);
        Check(Entries().SequenceEqual(new[] { "condo", "studio" }), "Alphabetical order.");
        Choose(_catalogueSort, 2);
        Check(Entries().SequenceEqual(new[] { "studio", "condo" }), "Construction cost order.");
        foreach (int filter in new[] { 1, 2 })
        {
            Choose(_catalogueFilter, filter);
            Check(Entries().Order().SequenceEqual(homes.Where(d => (CatalogueGate(d).Length == 0) == (filter == 1))
                .Select(d => d.Id).Order()), "Filter disagrees with real unlocks.");
        }
        Choose(_catalogueFilter, 0);
        Search("owner");
        Check(Entries().SequenceEqual(new[] { "condo" }), "Ownership search.");
        Search("rental");
        Check(Entries().SequenceEqual(new[] { "studio" }), "Rental search.");
        await ClickPlacementControl(Card("studio"));
        _search.GrabFocus();
        Search("hotel");
        Check(_search.HasFocus() && Entries().Length == 0 && ActiveTool == "select", "Hidden preview or non-housing result.");
        await Press(Key.Escape);
        Check(!_search.HasFocus() && Entries().Length == 2, "Escape did not clear search.");
        await ClickPlacementControl(back);
        Check(_sidebarHome.IsVisibleInTree() && _sidebarChoices["Residential"].Marker.IsVisibleInTree(), "Selected category.");
        await Capture("home");

        // The narrowest preset and the largest text still allow scrolling to the last card.
        var window = GetWindow();
        var size = window.Size;
        var fontSize = _interfaceTextSize;
        if (capture) window.Size = new(960, 540);
        await Layout();
        row.GrabFocus();
        await Press(Key.Enter);
        Check(_sidebarCategory == "Residential" && _roomList.IsVisibleInTree(), "Keyboard category activation.");
        await Capture("compact");
        ApplyInterfaceTextSize(20);
        await Layout();
        Card("condo").GrabFocus();
        await Layout();
        Check(_sidebarScroll.GetGlobalRect().Intersects(Card("condo").GetGlobalRect()), "Cannot reach last card.");
        await Press(Key.Enter);
        Check(ActiveTool == "room" && ActiveDefinition == "condo" && Card("condo").ButtonPressed, "Keyboard selection.");
        await ClickPlacementControl(back);
        Check(ActiveTool == "select", "Back left the condo preview armed.");
        ApplyInterfaceTextSize(fontSize);
        if (capture) window.Size = size;
        await Layout();
        await ClickPlacementControl(_sidebarChoices["Shops"].Row);
        Check(Entries().All(id => Catalog.Get(id).Operations.Model == "Shop"), "Housing leaked into retail.");
        await ClickPlacementControl(Card("shop"));
        Check(ActiveDefinition == "shop" && ActiveTool == "room", "Shop preview.");
        await Press(DistrictInput.Get(Preferences.Bindings,"residential",0));
        Check(_sidebarCategory == "Residential" && ActiveTool == "select" && Entries().Length == 2, "Residential shortcut.");
        await ClickPlacementControl(Card("studio"));
        await Press(DistrictInput.Get(Preferences.Bindings,"rooms",0));
        Check(_sidebarCategory == "Rooms" && ActiveTool == "select" && Entries().Contains("office"), "All facilities shortcut.");
        foreach (var d in homes)
        {
            Check(Entries().Count(id => id == d.Id) == 1, "Duplicate or missing " + d.Id);
            Search(d.Id);
            Check(Entries().Count(id => id == d.Id) == 1, "Lost search result " + d.Id);
            Search("");
        }
        Search("Residential");
        Check(Entries().Order().SequenceEqual(homes.Select(d => d.Id).Order()), "Global residential search.");
        ShowBuildCategory("Homes");
        Check(_sidebarCategory == "Residential" && Entries().Length == 2, "Homes route.");
        ShowBuildCategory("Services");
        Check(!Entries().Contains("hotel-room") && Entries().Contains("service-room") &&
            !Entries().Intersect(homes.Select(d => d.Id)).Any()
            && Session.Serialize() == original, "Hospitality routing or world mutation during navigation.");

        StartSite(false);
        Check(Session.BuildLobby(0, 0, 6, 1).Success, "Fixture lobby.");
        Refresh();
        FramePlacement(12, 0);
        var before = Session.Serialize();
        await ClickPlacementControl(row);
        await ClickPlacementControl(Card("studio"));
        // Click the armed card above a legal site. A leaked event would buy a real studio.
        var center = Canvas.GetGlobalTransformWithCanvas().AffineInverse() * Card("studio").GetGlobalRect().GetCenter();
        Canvas.ChangeZoom(1.45f);
        Canvas.Pan(center - Canvas.CellCenter(12, 0));
        Check(Canvas.Cell(center) == (12, 0) && PreviewAt(12, 0).Success, "Click-through fixture.");
        await ClickPlacementControl(Card("studio"));
        Check(ActiveTool == "room" && Session.Serialize() == before, "Menu click reached the world.");
        await Press(Key.Escape);
        Check(ActiveTool == "select" && Card("studio").IsVisibleInTree() && !Card("studio").ButtonPressed, "Cancel preview.");
        await Press(Key.Escape);
        Check(_sidebarHome.IsVisibleInTree() && before == Session.Serialize(), "Leave catalogue.");
        Canvas.ResetView();
        FramePlacement(12, 0);

        foreach (var d in homes)
        {
            before = Session.Serialize();
            var cash = World.CashMinor;
            await ClickPlacementControl(row);
            await ClickPlacementControl(Card(d.Id));
            await PointerMove(12, 0);
            Check(ActiveDefinition == d.Id && ActiveTool == "room" && PreviewAt(12, 0).Success
                && !PreviewAt(2, 0).Success && !PreviewAt(12, 1).Success && !PreviewAt(World.SiteWidth - 1, 0).Success,
                "Placement validation " + d.Id);
            if (d.Id == "studio") await Capture("preview");
            await PointerClick(2, 0);
            Check(Session.Serialize() == before, "Invalid placement changed the world.");
            await PointerClick(12, 0);
            var built = RoomAt(12, 0) ?? throw new InvalidOperationException("Missing " + d.Id);
            Check(built.DefinitionId == d.Id && World.RoomWidth(built) == d.Width && World.RoomHeight(built) == d.Height
                && World.CashMinor == cash - d.CostMinor && SelectedId == built.Id, "Footprint, cost or ID " + d.Id);
            var placed = Session.Serialize();
            await ClickPlacementControl(back);
            await PointerClick(10, 0);
            await PointerClick(13, 0);
            Check(SelectedId == built.Id && _propertyRoom.IsVisibleInTree(), "Inspect " + d.Id);
            OpenSelectedFacility();
            Check(_facility.Visible && _facility.Title.Contains(d.Name) && placed == Session.Serialize(), "Operations " + d.Id);
            _facility.Hide();
            var quote = Session.QuoteDemolition(built.Id);
            Check(quote.Check.Success && !quote.NeedsConfirmation, "Empty home demolition quote.");
            await Press(Key.X);
            await PointerClick(13, 0);
            Check(RoomAt(12, 0) == null && Session.OperationFor(built.Id) == null && World.HasFloor(0, 12)
                && World.CashMinor == cash - d.CostMinor + quote.NetMinor, "Demolition " + d.Id);
            await Press(Key.Escape);
        }
        Check(World.ApplyOperatingTransaction(homes[0].CostMinor - 1 - World.CashMinor, Session.Tick,
            "Test.Expense", null, "One cent short of a studio.").Success, "Budget fixture.");
        Refresh();
        before = Session.Serialize();
        await ClickPlacementControl(row);
        Check(Card("studio").FindChild("Availability", true, false) is Label reason &&
            reason.Text.Contains("Insufficient funds", StringComparison.OrdinalIgnoreCase), "Missing budget warning.");
        await ClickPlacementControl(Card("studio"));
        await PointerClick(12, 0);
        Check(before == Session.Serialize(), "Unaffordable home was built.");
        GD.Print("RESIDENTIAL_SMOKE_PASS: catalogue, search, filters, keyboard, text scale, input isolation, preview, placement, inspection, demolition and funds.");
    }
}
