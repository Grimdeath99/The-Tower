using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task VerifyServicesUi(long publicRoomId, long depotId)
    {
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("Services UI: " + detail);
        }
        async Task Layout()
        {
            for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        static string Labels(Control parent) => string.Join(" ", parent.FindChildren("*", "Label", true, false).Cast<Label>().Select(l => l.Text));
        void Press(string key)
        {
            Check(_manageControls.TryGetValue(key, out var item) && item is Button { Disabled: false }, "Missing " + key);
            item!.EmitSignal(BaseButton.SignalName.Pressed);
        }

        // Fastest from the lobby and shortest walk from the room need not
        // agree. A nearer but unavailable bank must not cover up the stairs.
        var preview = new GameSession(Catalog, _rules, _locations, sandbox: true);
        Check(preview.BuildLobby(0, 0, 6, 1).Success && preview.BuildFloorSpan(1, 0, 32).Success &&
            preview.Transport.BuildStair(0, 7, _rules.StairCostMinor).Success &&
            preview.Transport.InstallBank(new(1, 25, 0, 1, [0, 1]), _rules.ElevatorCostMinor).Success,
            "Preview access fixture");
        RouteLeg? Landing() => preview.Transport.NearestArrival(0, 0, 1, 22, TransportActivity.Public);
        Check(Landing() is { Kind: RouteKind.Elevator, BankId: 1 }, "Nearest usable bank");
        Check(preview.Transport.SetBankOutOfService(1, true).Success && Landing() is { Kind: RouteKind.Stair, ToX: 7 },
            "Offline bank shown instead of stairs");
        string before = Session.Serialize();
        SetTool("select");
        ShowSidebarHome(false);
        await Layout();
        await ClickPlacementControl(_sidebarChoices["Services"].Row);
        var crews = ServiceCatalog.Rooms.Where(room => room.IsOperations).ToArray();
        Check(_roomList.GetChildCount() == 19 + ThemedRooms.Count(r => r.Role == "Service") && _roomList.HasNode("public-restroom") &&
            !_serviceTabs.ContainsKey("operations") && crews.All(room => !_roomList.HasNode(room.Id)),
            "Services should only contain public facilities");
        void CheckCard(ServiceDefinition room)
        {
            var card = _roomList.GetNode<Button>(room.Id);
            var expected = new[] { room.Name, room.Group, $"{room.Width} × {room.Height}", ServiceHours(room.OpenHour, room.CloseHour),
                $"{room.VisitMinutes} min", $"Queue {room.QueueLimit}", ServiceFee(room, room.FeeMinor), ExactMoney(room.CostMinor),
                ExactMoney(room.UpkeepMinor), $"rank {room.Rank}" };
            string labels = Labels(card);
            Check(expected.All(label => labels.Contains(label, StringComparison.OrdinalIgnoreCase)) &&
                card.FindChild("Interior", true, false) is TextureRect { Texture: not null }, room.Id + " card, " + labels);
            Check(CatalogueDescription(Catalog.Get(room.Id)).Contains(room.Description), "Guide " + room.Id);
        }
        foreach (var room in ServiceCatalog.Rooms.Where(room => !room.IsOperations)) CheckCard(room);
        foreach (string group in PublicServiceGroups)
        {
            await ClickPlacementControl(_serviceTabs[group.ToLowerInvariant()]);
            Check(_roomList.GetChildCount() == (group == "Convenience" ? 7 : 6) &&
                ServiceCatalog.Rooms.Where(d => d.Group == group).All(d => _roomList.HasNode(d.Id)), group);
        }
        await ClickPlacementControl(_serviceTabs["all"]);
        _search.Text = "janitor_station";
        RefreshRoomList();
        Check(!_roomList.HasNode("service-room"), "Crew search leaked into Services");
        ShowBuildCategory("Operations");
        await Layout();
        Check(_sidebarCategory == "Utilities" && _utilityFilter == "operations" &&
            _roomList.GetChildCount() == 6 && crews.All(r => _roomList.HasNode(r.Id)), "Find crews link");
        foreach (var room in crews) CheckCard(room);
        _search.Text = "janitor_station";
        RefreshRoomList();
        Check(_roomList.GetChildCount() == 1 && _roomList.HasNode("service-room"), "Shared cleaner ID");
        var star = (Button)_roomList.GetNode<Button>("service-room").FindChild("Favorite", true, false)!;
        await ClickPlacementControl(star);
        LoadServiceFavorites();
        Check(star.ButtonPressed && _favoriteServices.Contains("service-room") && ActiveTool == "select", "Favorite");
        _search.Clear();
        _favoriteCrewsOnly.SetPressedNoSignal(true);
        RefreshRoomList();
        Check(_roomList.GetChildCount() == 1 && _roomList.HasNode("service-room"), "Favorites filter");
        FocusBuildEntry("Services", "security_office");
        await Layout();
        Check(_sidebarCategory == "Utilities" && _utilityFilter == "operations" &&
            _roomList.HasNode("security-room") && !_favoriteCrewsOnly.ButtonPressed && ActiveTool == "select", "Alias link");
        foreach (var crew in crews)
        {
            Check(CatalogueGroup(Catalog.Get(crew.Id)) == "Utilities", "Global category " + crew.Id);
            await ClickPlacementControl(_roomList.GetNode<Button>(crew.Id));
            Check(ActiveDefinition == crew.Id && ActiveTool == "room" && _sidebarCategory == "Utilities", crew.Id + " placement tool");
        }
        await ClickPlacementControl(_utilityTabs["maintenance"]);
        Check(ActiveTool == "select" && crews.All(r => !_roomList.HasNode(r.Id)), "Unexpected duplicate or armed crew tool");
        SetTool("room", "janitor_station");
        Check(ActiveDefinition == "service-room" && _utilityFilter == "operations" && _sidebarCategory == "Utilities",
            "Civic Center direct build");
        SetTool("select");
        GD.Print("OPERATIONS_MENU_PASS: six crew rooms in Utilities, 19 public facilities in Services, favorites, aliases and placement.");
        ShowSidebarHome(false);
        Check(Session.Serialize() == before, "Browsing mutated simulation");

        OpenServiceControls(publicRoomId);
        await Layout();
        Check(_managePage == "Operations" && _roomDetailTab == "Visits" &&
            _manageControls.ContainsKey("edit-Price") && _manageControls.ContainsKey("edit-Staff"), "Paid service controls");
        var report = Session.ServiceFor(publicRoomId)!;
        Press("service-pause");
        Check(Session.ServiceFor(publicRoomId)!.Paused != report.Paused, "Pause intake");
        Press("service-pause");
        Press("service-open-later");
        Check(Session.ServiceFor(publicRoomId)!.OpenHour == report.OpenHour + 1, "Shift change");
        Press("service-open-earlier");
        Press("service-report");
        await Layout();
        Check(AnalyticsOpen && _analyticsTab == "Services" && Labels(_analyticsBody).Contains("Completed visits") &&
            Labels(_analyticsBody).Contains("Operating profit") && _analyticsControls.ContainsKey("service-room-" + publicRoomId),
            "Service analytics");
        _analyticsControls["service-room-" + publicRoomId].EmitSignal(BaseButton.SignalName.Pressed);
        Check(!AnalyticsOpen && _manageRoom == publicRoomId && _roomDetailTab == "Visits", "Analytics link");
        OpenServiceControls(depotId);
        await Layout();
        Check(_roomDetailTab == "Crew" && _manageControls.ContainsKey("edit-Staff") &&
            !_manageControls.ContainsKey("edit-Price") && _manageControls.ContainsKey("detail-locate"), "Crew controls");
        Press("detail-tab-Service");
        Check(_manageControls.ContainsKey("request-Assistance") && _manageControls.ContainsKey("request-Linen") &&
            _manageControls.ContainsKey("request-Recycling"), "Work requests");
        ShowSidebarHome(false);
        await Layout();
        Check(Session.Serialize() == before, "Browsing or restoring room controls mutated simulation");
        GD.Print("SERVICES_UI_PASS: 24 rooms, shared entries, favorites, groups, shifts, dispatch and service analytics.");
    }
}
