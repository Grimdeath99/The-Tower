using Godot;
using VerticalDistrict.Core.Simulation;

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
        bool capture = OS.GetCmdlineUserArgs().Contains("--residential-captures") && DisplayServer.GetName() != "headless";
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
        var homes = Catalog.Definitions.Where(IsHousing).Where(AvailableAtLocation).ToArray();
        if (OS.GetCmdlineUserArgs().Contains("--residential-gallery")) Canvas.SaveResidentialGallery();
        var rentals = homes.Where(d => d.Operations.Model == "Home").Select(d => d.Id).Order().ToArray();
        var condos = homes.Where(d => d.Operations.Model == "Condo").Select(d => d.Id).Order().ToArray();
        Check(rentals.Contains("studio") && rentals.Contains("micro-studio") && rentals.Contains("compact-maisonette")
            && condos.Contains("condo") && condos.Contains("starter-condo"), "Reference designs.");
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
        Check(_sidebarPaletteTitle.Text == "RESIDENTIAL" && _roomList.IsVisibleInTree() && _homeTenure.IsVisibleInTree()
            && Entries().Order().SequenceEqual(homes.Select(d => d.Id).Order()), "Unexpected housing catalogue.");
        await Capture("catalogue");
        foreach (var d in homes)
        {
            var card = Card(d.Id);
            var text = string.Join(" ", card.FindChildren("*", "Label", true, false).Cast<Label>().Select(l => l.Text));
            var rule = _rules.For(d.Id)!;
            Check(card.FindChild("Interior", true, false) is TextureRect { Texture: not null } image &&
                image.Texture == Canvas.RoomPreview(d) &&
                card.FindChild("Availability", true, false) is Label { Text.Length: > 0 } &&
                text.Contains(d.Name) && text.Contains(ExactMoney(d.CostMinor)) && text.Contains(ExactMoney(rule.UpkeepMinor))
                && text.Contains(ExactMoney(rule.PriceMinor)) && text.Contains($"{d.Width} × {d.Height}")
                && text.Contains($"Rank {d.MinimumRank}") && text.Contains("1 household")
                && (d.Height == 1 || text.Contains("both floors"))
                && (rule.PriceMinor <= Session.HousingBudgetLimit(rule.Model) ||
                    text.Contains("Above budget") && text.Contains(HomeBudget(rule.Model)))
                && text.Contains($"{rule.Capacity} resident", StringComparison.OrdinalIgnoreCase)
                && (rule.Model == "Home" ? text.Contains("rent", StringComparison.OrdinalIgnoreCase) :
                    new[] { "owner", "sale", "buyer" }.Any(word => text.Contains(word, StringComparison.OrdinalIgnoreCase))),
                "Incomplete " + d.Id + " card: " + text);
        }
        var star = (Button)Card("micro-studio").FindChild("Favorite", true, false)!;
        await ClickPlacementControl(star);
        Check(star.ButtonPressed && ActiveTool == "select", "Starring a home armed a build preview.");
        LoadFavoriteHomes(null);
        _favoriteHomesOnly.ButtonPressed = true;
        RefreshRoomList();
        Check(Entries().SequenceEqual(new[] { "micro-studio" }) && Session.Serialize() == original, "Saved favorites.");
        _favoriteHomesOnly.ButtonPressed = false;
        Choose(_homeTenure, 1);
        Check(Entries().Order().SequenceEqual(rentals), "Rental filter.");
        Choose(_homeTenure, 2);
        Check(Entries().Order().SequenceEqual(condos), "Ownership filter.");
        Choose(_homeTenure, 0);
        OpenCatalogueEntry("condo");
        Check(_catalogueText.Text.Contains("Reacquisition") && _catalogueText.Text.Contains(HousingPrice(Catalog.Get("condo")))
            && Session.Serialize() == original, "Ownership guide.");
        _catalogueDialog.Hide();
        OpenCatalogueEntry("studio");
        Check(_catalogueText.Text.Contains("lease") && _catalogueText.Text.Contains(HousingPrice(Catalog.Get("studio")))
            && Session.Serialize() == original, "Rental guide.");
        _catalogueDialog.Hide();
        Choose(_catalogueSort, 1);
        Check(Entries().SequenceEqual(homes.OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase).Select(d => d.Id)),
            "Alphabetical order.");
        Choose(_catalogueSort, 2);
        Check(Entries().SequenceEqual(homes.OrderBy(d => d.CostMinor).Select(d => d.Id)), "Construction cost order.");
        foreach (int filter in new[] { 1, 2 })
        {
            Choose(_catalogueFilter, filter);
            Check(Entries().Order().SequenceEqual(homes.Where(d => (CatalogueGate(d).Length == 0) == (filter == 1))
                .Select(d => d.Id).Order()), "Filter disagrees with real unlocks.");
        }
        Choose(_catalogueFilter, 0);
        Search("owner");
        Check(Entries().Order().SequenceEqual(condos), "Ownership search.");
        Search("duplex");
        Check(Entries().Order().SequenceEqual(homes.Where(d => d.Height == 2).Select(d => d.Id).Order()), "Duplex search.");
        Search("Studio Apartment");
        Check(Entries().Contains("studio"), "Legacy name.");
        Search("rental");
        Check(Entries().Order().SequenceEqual(rentals), "Rental search.");
        await ClickPlacementControl(Card("studio"));
        _search.GrabFocus();
        Search("hotel");
        Check(_search.HasFocus() && Entries().Length == 0 && ActiveTool == "select", "Hidden preview or non-housing result.");
        await Press(Key.Escape);
        Check(!_search.HasFocus() && Entries().Length == homes.Length, "Escape did not clear search.");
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
        var last = Card(Entries()[^1]);
        last.GrabFocus();
        await Layout();
        Check(_sidebarScroll.GetGlobalRect().Intersects(last.GetGlobalRect()), "Cannot reach last card.");
        Card("condo").GrabFocus();
        await Layout();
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
        Check(ActiveTool == "select" && _catalogueDialog.Visible &&
            CatalogueGate(Catalog.Get("shop")).Contains("Requires rank 2"), "Local retail permit.");
        _catalogueDialog.Hide();
        await Layout();
        await Press(DistrictInput.Get(Preferences.Bindings,"residential",0));
        Check(_sidebarCategory == "Residential" && ActiveTool == "select" && Entries().Length == homes.Length, "Residential shortcut.");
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
        Search("Presidential Suite");
        Check(Entries().SequenceEqual(new[] { "hotel-presidential-suite" }), "Global presidential search.");
        ShowBuildCategory("Homes");
        Check(_sidebarCategory == "Residential" && Entries().Length == homes.Length, "Homes route.");
        ShowBuildCategory("Services");
        Check(!Entries().Contains("hotel-room") && !Entries().Contains("service-room") && Entries().Contains("family-clinic") &&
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

        foreach (var d in homes.Where(d => d.MinimumRank == 1))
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
        Check(World.ApplyOperatingTransaction(Catalog.Get("studio").CostMinor - 1 - World.CashMinor, Session.Tick,
            "Test.Expense", null, "One cent short of a studio.").Success, "Budget fixture.");
        Refresh();
        before = Session.Serialize();
        await ClickPlacementControl(row);
        Check(Card("studio").FindChild("Availability", true, false) is Label reason &&
            reason.Text.Contains("Insufficient funds", StringComparison.OrdinalIgnoreCase), "Missing budget warning.");
        await ClickPlacementControl(Card("studio"));
        await PointerClick(12, 0);
        Check(before == Session.Serialize(), "Unaffordable home was built.");
        Session = new GameSession(Catalog, _rules, _locations, sandbox: true);
        Check(Session.BuildLobby(0, 0, 6, 1).Success, "Sandbox lobby.");
        ResetSessionView();
        ShowBuildCategory("Residential");
        await Layout();
        Card("compact-maisonette").EmitSignal(BaseButton.SignalName.Pressed);
        before = Session.Serialize();
        Check(!PreviewAt(12, 0).Success, "A duplex needs upper support.");
        ClickAt(12, 0);
        Check(before == Session.Serialize(), "Incomplete duplex placement.");
        Check(Session.BuildFloorSpan(1, 12, 22).Success, "Upper floor.");
        Refresh();
        foreach (var d in homes)
        {
            Card(d.Id).EmitSignal(BaseButton.SignalName.Pressed);
            var preview = PreviewAt(12, 0);
            Check(ActiveTool == "room" && ActiveDefinition == d.Id && preview.Success &&
                preview.Message.Contains(HousingPrice(d)) && (d.Height == 1 || preview.Message.Contains("Upper")), "Select " + d.Id);
            var funds = World.CashMinor;
            ClickAt(12, 0);
            var room = RoomAt(12, 0)!;
            int top = d.Height - 1;
            Check(room.DefinitionId == d.Id && RoomAt(11 + d.Width, top) == room &&
                World.CashMinor == funds - d.CostMinor, "Whole-home cost or footprint " + d.Id);
            SetTool("select");
            ClickAt(11 + d.Width, top);
            OpenSelectedFacility();
            Check(SelectedId == room.Id && _facility.Visible && (_condoBuyback != null) == (d.Operations.Model == "Condo"),
                "Inspect tenure " + d.Id);
            _facility.Hide();
            SetTool("demolish");
            ClickAt(12, top);
            Check(RoomAt(12, 0) == null && RoomAt(11 + d.Width, top) == null && Session.OperationFor(room.Id) == null,
                "Remove from upper floor " + d.Id);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        // Stage, undo and buy a two-level home from its entrance. Both rows share one selection.
        SetTool("select");
        before = Session.Serialize();
        BeginBlueprint();
        SetTool("room", "compact-maisonette");
        ClickAt(12, 0);
        Check(_draft.Count == 1 && !PreviewAt(12, 0).Success && Session.Serialize() == before, "Draft isolation.");
        UndoBlueprint();
        Check(_draft.Count == 0 && PreviewAt(12, 0).Success, "Undo duplex.");
        ClickAt(12, 0);
        CommitBlueprint();
        FramePlacement(13, 1);
        await PointerClick(13, 1);
        long from = RoomAt(12, 0)!.Id;
        Check(SelectedId == from && RoomAt(13, 1)?.Id == from, "Upper-level pointer selection.");
        Check(Session.SetPrice(from, 20_000).Success, "Duplex rent fixture.");
        var micro = Session.BuildRoom("micro-studio", 7, 0);
        var commuter = Session.BuildRoom("commuter-studio", 9, 0);
        Check(micro.Success && commuter.Success, "Compact rentals fixture.");
        Session.Advance(23 * 3600 - Session.ClockOriginSeconds);
        Refresh();
        Check(Session.PresentationFor(from).VisitorsInside > 0, "Duplex remained empty.");
        Check(Session.PresentationFor(micro.EntityId!.Value).VisitorsInside == 1 &&
            Session.PresentationFor(commuter.EntityId!.Value).VisitorsInside > 0, "Compact households at night.");
        Canvas.VerifyOccupantAnchors();
        await Capture("duplex-night");
        before = Session.Serialize();
        Canvas.Pan(new(-3900, 0));
        await Layout();
        Canvas.ResetView();
        FramePlacement(13, 1);
        Canvas.ChangeZoom(1.7f / Canvas.Zoom);
        await Layout();
        Canvas.VerifyOccupantAnchors();
        Check(Session.Serialize() == before, "Housing presentation mutated the simulation.");

        // Move at 14:00 after the occupants have left. A stale price must cancel the purchase.
        Session.Advance(15 * 3600);
        var source = Session.TenantFor(from)!;
        var townhouse = Session.BuildRoom("tower-townhouse", 16, 0);
        Check(townhouse.Success, "Townhouse destination.");
        long to = townhouse.EntityId!.Value;
        Check(Session.SetPrice(to, 1_200_000).Success, "Sale price fixture.");
        var transfer = Session.PreviewHouseholdMove(from, to);
        Check(transfer.Success, "Available ownership destination. " + transfer.Message);
        ShowSidebarHome(true);
        ManageWorldRoom(from);
        await Layout();
        _manageControls["move-household"].EmitSignal(BaseButton.SignalName.Pressed);
        var move = GetNode<ConfirmationDialog>("HouseholdMove");
        Check(move.Visible && !move.GetOkButton().Disabled, "Move preview.");
        Check(Session.SetPrice(to, 1_201_000).Success, "Change sale offer.");
        before = Session.Serialize();
        move.EmitSignal(AcceptDialog.SignalName.Confirmed);
        Check(move.GetOkButton().Disabled && before == Session.Serialize(), "Accepted a stale offer.");
        move.Hide();
        await Layout();
        _manageControls["move-household"].EmitSignal(BaseButton.SignalName.Pressed);
        move = GetNode<ConfirmationDialog>("HouseholdMove");
        Check(move.Visible && !move.GetOkButton().Disabled, "Second move preview.");
        long balance = World.CashMinor;
        move.EmitSignal(AcceptDialog.SignalName.Confirmed);
        await Layout();
        Check(Session.TenantFor(from) == null && World.CashMinor == balance + 1_201_000 &&
            Session.OwnershipFor(to) is { Status: CondoOwnershipStatus.Owned } deed &&
            deed.ResidentIds.SequenceEqual(source.MemberIds) && SelectedId == to && Session.PresentationFor(to).VisitorsInside == 0,
            "Ownership transfer lost members, failed settlement or invented occupants.");
        var restored = GameSession.Deserialize(Catalog, _rules, _locations, Session.Serialize());
        Check(restored.World.CashMinor == World.CashMinor && restored.OwnershipFor(to)?.Status == CondoOwnershipStatus.Owned,
            "Ownership transfer changed after load.");
        GD.Print($"RESIDENTIAL_SMOKE_PASS: {homes.Length} designs, search, favorites, filters, budgeting, construction, two-level blueprints, presence, demolition and household transfers.");
    }
}

public partial class TowerCanvas
{
    // Use the same native-pixel previews and the same registry order as the game.
    internal void SaveResidentialGallery()
    {
        const int col = 300, gap = 10, head = 40, pitch = 87, width = 2 * col + 3 * gap;
        var homes = OwnerGame.Catalog.Definitions.Where(d => d.Local == null && d.Residential != null)
            .GroupBy(d => d.Operations.Model).OrderByDescending(g => g.Key, StringComparer.Ordinal).ToArray();
        int height = head + gap + homes.Max(g => g.Sum(d => pitch + Story * (d.Height - 1)));
        using var sheet = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        sheet.Fill(C("091523"));
        void Block(int x, int y, int w, int h, string tint) => sheet.FillRect(new(x, y, w, h), C(tint));
        void Text(int x, int y, string value, string tint, int scale = 1)
        {
            int length = value.Length * 4;
            using var letters = new PixelArt(length, 5);
            ShopArt.Sign(letters, value, length / 2 - 1, 0, tint);
            using var texture = letters.Finish();
            using var pixels = texture.GetImage();
            if (scale > 1) pixels.Resize(length * scale, 5 * scale, Image.Interpolation.Nearest);
            sheet.BlendRect(pixels, new(Vector2I.Zero, pixels.GetSize()), new(x, y));
        }
        var unique = new HashSet<string>();
        foreach (var group in homes)
        {
            bool rental = group.Key == "Home";
            int x = rental ? gap : 2 * gap + col;
            string accent = rental ? "68e5d6" : "ffc575";
            Text(x, 10, "VERTICAL DISTRICT    /    RESIDENTIAL", "98afc4");
            Text(x, 21, rental ? "RENTALS" : "CONDOMINIUMS", accent, 2);
            int y = head;
            foreach (var d in group.OrderBy(d => d.Height).ThenBy(d => d.MinimumRank).ThenBy(d => d.Width))
            {
                using var art = RoomPreview(d).GetImage();
                if (!unique.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(art.GetData()))))
                    throw new InvalidOperationException("Duplicate residential cutaway " + d.Id);
                int h = art.GetHeight() + 26;
                Block(x, y, col, h, "122538");
                Block(x, y, col, 15, "203951");
                Block(x, y, 2, 15, accent);
                Text(x + 8, y + 5, d.Name.ToUpperInvariant().Replace('-', ' ').Replace("’", ""), "f6f7ed");
                int nodes = d.Operations.Capacity;
                for (int i = 0; i < nodes; i++)
                {
                    int cx = x + col - 12 - i * 7;
                    Block(cx + 1, y + 3, 3, 3, accent);
                    Block(cx, y + 7, 5, 5, accent);
                }
                sheet.BlitRect(art, new(Vector2I.Zero, art.GetSize()), new(x + (col - art.GetWidth()) / 2, y + 20));
                y += h + 5;
            }
        }
        sheet.Resize(width * 2, height * 2, Image.Interpolation.Nearest);
        if (sheet.SavePng("res://artifacts/residential-gallery.png") != Error.Ok)
            throw new InvalidOperationException("Could not save residential gallery.");
        GD.Print($"RESIDENTIAL_ART_PASS {unique.Count} distinct home cutaways.");
    }
}
