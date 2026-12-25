using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task VerifyLocalRooms()
    {
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("Local rooms: " + detail);
        }
        void Open(string city, bool sandbox = true)
        {
            Session = new GameSession(Catalog, _rules, _locations, city, "central", sandbox);
            Check(Session.BuildLobby(0, 0, 6, 1).Success, "Lobby");
            ResetSessionView();
        }
        string[] Entries() => _roomList.GetChildren().OfType<Button>().Select(b => b.Name.ToString()).ToArray();
        void Filter(string name)
        {
            int i = Enumerable.Range(0, _localFilter.ItemCount).Single(j => _localFilter.GetItemText(j) == name);
            _localFilter.Select(i);
            _localFilter.EmitSignal(OptionButton.SignalName.ItemSelected, (long)i);
        }
        void Search(string query)
        {
            _search.Text = query;
            _search.EmitSignal(LineEdit.SignalName.TextChanged, query);
        }
        const string cafe = "local-seoul-cafe-1", takoyaki = "local-osaka-restaurant-1";
        const string floodDesk = "local-seoul-office-6";
        void CheckCard(LocalRoom room)
        {
            var card = _roomList.GetNode<Button>(room.Id);
            var labels = string.Join(" ", card.FindChildren("*", "Label", true, false).Cast<Label>().Select(l => l.Text));
            Check(card.FindChild("Interior", true, false) is TextureRect { Texture: not null } &&
                new[] { room.Name, room.Origin, room.Role, room.Hours, room.Description, LocalAccess(room),
                    ExactMoney(room.CostMinor), ExactMoney(room.UpkeepMinor), LocalPrice(room, room.PriceMinor),
                    LocalDemand(room), $"Rank {room.RequiredRank(Session.LocationId)}" }.All(labels.Contains) &&
                (!room.HasVisitors || labels.Contains(room.Peak) && labels.Contains($"{room.PeakPercent}%")),
                "Missing room details for " + room.Id);
        }

        if (OS.GetCmdlineUserArgs().Contains("--local-rooms-capture") && DisplayServer.GetName() != "headless")
        {
            async Task Capture(string name)
            {
                _statusPanel.Hide();
                for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                Canvas.FrameStarterTower();
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                using var image = GetViewport().GetTexture().GetImage();
                Check(image.SavePng($"res://artifacts/local-rooms-{name}.png") == Error.Ok, name + " capture");
            }

            Session = LocalTowerScenario.Furnished(Catalog, _rules, _locations);
            Session.Advance(12 * 3600 + 15 * 60 - Session.ClockOriginSeconds);
            ResetSessionView();
            _runner.SetSpeed(0);
            ShowBuildCategory("Local");
            await Capture("tokyo");
            Filter("From Osaka");
            _roomList.GetNode<Button>(takoyaki).EmitSignal(BaseButton.SignalName.Pressed);
            ClickAt(6, 2);
            SetTool("select");
            Session.Advance(45 * 60);
            Refresh();
            ClickAt(8, 2);
            Check(_propertyIndustry.Text.Contains("Osaka"), "Osaka visitor room in Tokyo");
            await Capture("cross-city");
            ShowBuildCategory("Worldwide");
            Filter("From South Korea");
            _roomList.GetNode<Button>(cafe).EmitSignal(BaseButton.SignalName.Pressed);
            ClickAt(6, 1);
            SetTool("select");
            Session.Advance(2 * 3600);
            Refresh();
            ClickAt(8, 1);
            Check(_propertyIndustry.Text.Contains("Seoul") && _propertySignals.Text.Contains("53%"), "Imported café");
            await Capture("worldwide");
            Search("Cloud Cake Café");
            await Capture("cloud-cake");
            ShowSidebarHome(false);
            await Capture("collections");
            GD.Print("LOCAL_ROOMS_CAPTURE_PASS");
            return;
        }

        Open("tokyo");
        var saved = Session.Serialize();
        await ClickPlacementControl(_sidebarChoices["Local"].Row);
        var rooms = LocalRooms.ToArray();
        Check(_localCountry.Text == "Japan" && _localFilter.IsVisibleInTree() && rooms.Length == 90 &&
            rooms.Take(45).All(r => r.Origin == "Tokyo") &&
            Entries().SequenceEqual(rooms.Select(r => r.Id)), "Japan list and home-city ordering");
        foreach (var room in rooms) CheckCard(room);
        Filter("Office");
        Check(Entries().Length == 10 && Entries().SequenceEqual(rooms.Where(r => r.Role == "Office").Select(r => r.Id)),
            "Office filter");
        Filter("From Osaka");
        Check(Entries().Length == 45 && Entries().All(id => Catalog.Get(id).Local!.Origin == "Osaka"), "Origin filter");
        Filter("New rooms");
        Check(Entries().Length == 54 && Entries().All(id => Catalog.Get(id).Local!.IsNew), "New collection");
        Filter("Second collection");
        Check(Entries().Length == 20 && Entries().All(id => Catalog.Get(id).Local!.Collection == "Second"), "Second collection");
        Filter("Original rooms");
        Check(Entries().Length == 16 && Entries().All(id => Catalog.Get(id).Local!.Collection == "Original"), "Original collection");
        Search("service");
        Check(!_localFilter.Visible && Entries().Length == 10 && Entries().All(id => Catalog.Get(id).Local?.Role == "Service"), "Service search");
        Search("Japan Osaka cafe");
        Check(Entries().Length == 5 && Entries().All(id => Catalog.Get(id).Local?.Role == "Café"), "Accent-insensitive search");
        Search("Seoul");
        Check(Entries().Length == 0, "Imports in local search");
        Search("");
        Check(_localFilter.Visible && Entries().Length == 16, "Restore original rooms after search");

        ShowSidebarHome(false);
        await ClickPlacementControl(_sidebarChoices["Worldwide"].Row);
        var imports = ImportedRooms.ToArray();
        Check(World.Rank == 7 && Session.EarnedRank == 1 && imports.Length == 240 &&
            Entries().SequenceEqual(imports.Select(r => r.Id)) && ThemedRooms.Select(r => r.Id).Distinct().Count() == 330 &&
            imports.All(r => r.Worldwide && r.Country != "Japan") && imports.GroupBy(r => r.Country).All(g => g.Count() == 60),
            "Foreign-only collection at sandbox construction rank");
        foreach (var room in imports) CheckCard(room);
        foreach (var (title, collection) in new[] { ("New rooms","New"), ("Second collection","Second"), ("Original rooms","Original") })
        {
            Filter(title);
            Check(Entries().SequenceEqual(imports.Where(r => r.Collection == collection).Select(r => r.Id)), "Worldwide " + title);
        }
        Filter("From South Korea");
        Check(Entries().Length == 60 && Entries().Contains(cafe) && !Entries().Contains(floodDesk), "South Korean imports");
        Search("Deep Dish Kitchen");
        Check(!_localFilter.Visible && Entries().Length == 1, "Search outside active country");
        Search("");
        Check(_localFilter.Visible && Entries().Length == 60 && Entries().Contains(cafe), "Restore import filter");
        Filter("Café");
        Check(Entries().SequenceEqual(imports.Where(r => r.Role == "Café").Select(r => r.Id)), "Imported cafés");
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        ShowBuildCategory("Rooms");
        Search("Seoul");
        Check(Entries().Length == 60 && !Entries().Contains(floodDesk), "Imports in all facilities");
        Search("South Korea cloud cake cafe");
        Check(Entries().SequenceEqual(new[] { cafe }), "Multi-word import search");
        _roomList.GetNode<Button>(cafe).EmitSignal(BaseButton.SignalName.Pressed);
        Check(_sidebarCategory == "Worldwide" && _roomList.HasNode(cafe), "Search result opens Worldwide");
        foreach (var (category, role) in new[] { ("Offices", "Office"), ("Shops", "Shop"), (DiningCategory, "Café"),
            (DiningCategory, "Restaurant"), ("Services", "Service"), ("Leisure", "Leisure"), ("Hotel", "Hotel"),
            ("Residential", "Residential"), ("Decor", "Decor room") })
        {
            ShowBuildCategory(category);
            Check(Catalog.Get(Entries()[0]).Local?.Origin == "Tokyo", category + " home city first");
            var expected = ThemedRooms.Where(r => r.Role == role).Select(r => r.Id).ToArray();
            var choice = expected.Last();
            if (category == "Decor") Search(Catalog.Get(choice).Name);
            else Check(expected.All(id => _roomList.HasNode(id)) && Entries().All(id => AvailableAtLocation(Catalog.Get(id))),
                category + " eligible rooms");
            _roomList.GetNode<Button>(choice).EmitSignal(BaseButton.SignalName.Pressed);
            Check(_sidebarCategory == category && ActiveTool == "room" && ActiveDefinition == choice, "Category changed during placement");
            SetTool("select");
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        Check(Session.Serialize() == saved, "Browsing mutated the session");

        ShowBuildCategory("Local");
        Search("Sakai Test Kitchen");
        const string kitchen = "local-osaka-office-1";
        await ClickPlacementControl(_roomList.GetNode<Button>(kitchen));
        Check(ActiveDefinition == kitchen && ActiveTool == "room" && _sidebarCategory == "Local", "Local card navigation");
        ClickAt(10, 0);
        SetTool("select");
        ClickAt(11, 0);
        Check(RoomAt(10, 0)?.DefinitionId == kitchen && _propertyIndustry.Text.Contains("Osaka") &&
            _inspector.Text.Contains("Osaka"), "Inspector origin");
        ShowBuildCategory("Worldwide");
        Filter("From South Korea");
        _roomList.GetNode<Button>(cafe).EmitSignal(BaseButton.SignalName.Pressed);
        ClickAt(16, 0);
        SetTool("select");
        ClickAt(17, 0);
        Check(RoomAt(16, 0)?.DefinitionId == cafe && _propertyIndustry.Text.Contains("Seoul") &&
            _inspector.Text.Contains("Home rank 3") && _inspector.Text.Contains("Rank 6") &&
            _propertySignals.Text.Contains("53%") && _propertySignals.Text.Contains("14:30–17:00"), "Worldwide inspection");
        OpenRoomEdit(RoomAt(16, 0)!.Id, RoomEdit.Price);
        _editValue.Text = "8.75";
        PreviewRoomEdit();
        SubmitRoomEdit();
        Session = GameSession.Deserialize(Catalog, _rules, _locations, Session.Serialize());
        ResetSessionView();
        Check(RoomAt(10, 0)?.DefinitionId == kitchen && _localCountry.Text == "Japan", "Cross-city save");
        ClickAt(17, 0);
        Check(RoomAt(16, 0)?.DefinitionId == cafe && _propertyIndustry.Text.Contains("Seoul") &&
            Session.OperationFor(RoomAt(16, 0)!.Id)?.PriceMinor == 875, "Import and edited price after reload");
        ShowBuildCategory("Local");
        Filter("Leisure");
        _roomList.GetNode<Button>("local-osaka-leisure-1").EmitSignal(BaseButton.SignalName.Pressed);
        ClickAt(21, 0);
        SetTool("select");
        ClickAt(21, 0);
        Check(_propertyPrice.Visible && _propertyPrice.Text == "Set admission", "Admission control");
        long stage = RoomAt(21, 0)!.Id;
        OpenRoomEdit(stage, RoomEdit.Price);
        _editValue.Text = "12.35";
        PreviewRoomEdit();
        SubmitRoomEdit();
        Check(Session.OperationFor(stage)?.PriceMinor == 1235 && _inspector.Text.Contains(ExactMoney(1235)), "Admission price");
        Filter("Service");
        _roomList.GetNode<Button>("local-tokyo-service-1").EmitSignal(BaseButton.SignalName.Pressed);
        ClickAt(30, 0);
        SetTool("select");
        ClickAt(31, 0);
        Check(!_propertyPrice.Visible && _inspector.Text.Contains("Free admission"), "Public service controls");
        Open("seoul");
        ShowBuildCategory("Local");
        Check(_localCountry.Text == "South Korea" && Entries().Length == 90 && !_roomList.HasNode(kitchen) &&
            SiteRank(Catalog.Get(cafe)) == 3, "Country switch and home rank");
        SetTool("room", takoyaki);
        Check(ActiveTool == "select" && !Session.BuildRoom(takoyaki, 10, 0).Success, "Home-only room armed or built abroad");
        Open("osaka", sandbox: false);
        ShowBuildCategory("Worldwide");
        Check(!_localFilter.Visible && !_search.Visible && !_roomList.HasNode(cafe) &&
            _worldwideStatus.Text.Contains("Rank 6"), "Worldwide rank lock");
        _roomList.GetChildren().OfType<Button>().Single(b => b.Text == "View rank 6").EmitSignal(BaseButton.SignalName.Pressed);
        Check(PrestigeOpen && _selectedRank == 6, "Worldwide progression link");
        _prestige.Hide();
        SetTool("room", cafe);
        Check(ActiveTool == "select" && !Session.BuildRoom(cafe, 10, 0).Success, "Early import");
        ShowBuildCategory(DiningCategory);
        Check(!_roomList.HasNode(cafe) && _roomList.HasNode(takoyaki), "Career removes imports from normal tabs");
        ShowBuildCategory("Rooms");
        Search("Cloud Cake Café");
        Check(Entries().Length == 0, "Career removes imports from search");
        ShowBuildCategory("Local");
        Check(Entries().Take(45).All(id => Catalog.Get(id).Local!.Origin == "Osaka"), "Osaka ordering");
        var locked = _roomList.GetNode<Button>("local-tokyo-office-2");
        locked.EmitSignal(BaseButton.SignalName.Pressed);
        Check(ActiveTool == "select" && _catalogueDialog.Visible && _catalogueText.Text.Contains("Requires rank 2") &&
            _catalogueText.Text.Contains("Shinagawa Robotics"), "Rank gate and facility guide");
        _catalogueDialog.Hide();
        Open("hawaii");
        ShowBuildCategory("Local");
        Check(Entries().Length == 90 && Entries().Take(18).All(id => Catalog.Get(id).Local!.OriginId == "hawaii"),
            "United States list");
        Filter("From San Francisco");
        Check(Entries().Length == 18 && Entries().All(id => Catalog.Get(id).Local!.Origin == "San Francisco"), "Long city name");
        GD.Print("LOCAL_ROOMS_SMOKE_PASS: 90 local, 240 imports, rank and origin filters, regular categories, price edits, placement, inspection and reload.");
    }
}
