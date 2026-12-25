using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task OfficesSmoke()
    {
        bool capture = OS.GetCmdlineUserArgs().Contains("--offices-capture") && DisplayServer.GetName() != "headless";
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("Offices: " + detail);
        }
        static void Build(CommandResult result) => Check(result.Success, result.Message);
        async Task Layout()
        {
            for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Capture(string name)
        {
            if (!capture) return;
            _statusPanel.Hide();
            Refresh();
            await Layout();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            Check(image.SavePng($"res://artifacts/offices-{name}.png") == Error.Ok, "Capture " + name);
        }
        if (DisplayServer.GetName() == "headless") GetWindow().Size = new(1672,940);
        _runner.SetSpeed(0);
        if (capture) await SaveOfficeGallery();
        int seated = 0, standing = 0;
        foreach (var office in OfficeCatalog.Rooms)
        {
            var d = Catalog.Get(office.Id);
            var size = new Vector2(40*d.Width, 48*d.Height);
            foreach (var state in new[] { "construction", "vacant", "closed", "quiet", "some", "busy" })
                Check(OfficeArt.Preview(d, 1, state).GetSize() == size, d.Id + " " + state);
            var layout = OfficeLayout.For(office);
            Check(layout.Markers.Count == office.Capacity && layout.Markers.Select(m => (m.X,m.Y)).Distinct().Count() == office.Capacity, d.Id + " capacity");
            foreach (var m in layout.Markers)
            {
                Check(new Rect2(Vector2.Zero, size).HasPoint(new(m.X,m.FeetY)) && !layout.IsVoid(m.Bay,m.FloorOffset), d.Id + " marker");
                if (m.Seated) seated++; else standing++;
            }
        }
        Check(seated == 1285 && standing == 275, $"Markers {seated} seated, {standing} standing");
        GD.Print("OFFICES_ART_PASS: 24 cutaways, six states and 1560 distinct employee positions.");

        Session = new GameSession(Catalog,_rules,_locations,sandbox:true);
        Build(Session.BuildLobby(0,0,12,1));
        for (int floor=1; floor<=8; floor++) Build(Session.BuildFloorSpan(floor,0,30));
        Build(Session.Transport.InstallBank(new BankDefinition(1,3,0,8,Enumerable.Range(0,9).ToArray()),_rules.ElevatorCostMinor));
        for (int level=0; level<8; level++) Build(Session.Transport.BuildStair(level,5,_rules.StairCostMinor));
        ResetSessionView();
        ShowSidebarHome(false);
        _runner.SetSpeed(0);
        await Layout();
        var saved = Session.Serialize();
        await ClickPlacementControl(_sidebarChoices["Offices"].Row);
        int localOffices = ThemedRooms.Count(r => r.Role == "Office");
        Check(_sidebarCategory == "Offices" && _roomList.GetChildCount() == 25 + localOffices && _roomList.HasNode("office"), "All offices");
        foreach (var group in OfficeCatalog.Groups)
        {
            await ClickPlacementControl(_officeTabs[group.ToLowerInvariant()]);
            Check(_roomList.GetChildCount() == 6, "Filter " + group);
            foreach (var d in OfficeCatalog.Rooms.Where(v => v.Group == group))
            {
                var card = _roomList.GetNode<Button>(d.Id);
                var text = string.Join(" ",card.FindChildren("*","Label",true,false).Cast<Label>().Select(l => l.Text));
                Check(card.FindChild("Interior",true,false) is TextureRect { Texture: not null } &&
                    new[] { d.Name, d.Hours, ExactMoney(d.PriceMinor), ExactMoney(d.UpkeepMinor), ExactMoney(d.CostMinor),
                        d.Capacity+" staff", "Rank "+d.Rank }.All(text.Contains), d.Id + " card detail");
            }
        }
        await ClickPlacementControl(_officeTabs["small"]);
        Check(_roomList.GetChildCount() == 1 + localOffices && _roomList.HasNode("office"), "Small office");
        ApplyInterfaceTextSize(20);
        await Layout();
        Check(_officeGroups.Columns == 1 && _officeGroups.Size.X <= _sidebarScroll.Size.X, "Large type");
        ApplyInterfaceTextSize(15);
        ShowBuildCategory("Offices");
        _search.Text = "legal_duplex";
        RefreshRoomList();
        await Layout();
        Check(_roomList.GetChildCount() == 1 && _roomList.HasNode("office-legal-duplex"), "Search by pack ID");
        Check(Session.Serialize() == saved,"Browsing changed the tower");

        FramePlacement(12,1);
        await ClickPlacementControl(_roomList.GetNode<Button>("office-legal-duplex"));
        Check(ActiveTool == "room" && ActiveDefinition == "office-legal-duplex", "Arm law firm");
        await PointerClick(6,1);
        var law = RoomAt(6,1);
        Check(law?.DefinitionId == "office-legal-duplex" && law == RoomAt(17,2), "Duplex identity");
        long id = law!.Id;
        SetTool("demolish");
        saved = Session.Serialize();
        await PointerClick(12,2);
        Check(_demolitionConfirm.Visible && saved == Session.Serialize(), "Top level confirmation");
        _demolitionConfirm.Hide();
        _demolitionConfirm.EmitSignal(AcceptDialog.SignalName.Confirmed);
        await Layout();
        Check(RoomAt(6,1) == null && RoomAt(17,2) == null && CanUndoRoom, "All floors removed");
        UndoLeisure();
        Check(saved == Session.Serialize() && RoomAt(17,2)?.Id == id, "Paused undo");

        Build(Session.BuildRoom("office-engineering",18,1));
        Build(Session.BuildRoom("office-open-plan",6,3));
        Build(Session.BuildRoom("office-accounting",14,3));
        Build(Session.BuildRoom("office-global-hq",6,4));
        var hq = RoomAt(6,8)!;
        Build(Session.SetOfficeAsk(hq.Id,80));
        Build(Session.BuildRoom("utility-room",26,0));
        Build(Session.BuildRoom("cafe",12,0));
        Build(Session.BuildRoom("shop",18,0));
        Build(Session.BuildRoom("public-restroom",16,0));
        Build(Session.BuildRoom("maintenance-shop",23,3));
        Build(Session.BuildRoom("public-restroom",28,3));
        Build(Session.BuildRoom("security-room",0,1));
        Build(Session.BuildRoom("service-room",0,2));
        Build(Session.BuildRoom("parcel-lockers",0,3));
        Build(Session.BuildRoom("first-aid-room",0,4));
        Build(Session.BuildRoom("service-room",0,6));
        Session.Advance(86400 + 10*3600 + 30*60 - Session.ClockOriginSeconds);
        Check(Session.TenantFor(id) != null && Session.OfficeFor(id) is { SignedMinor: > 0 }, "No lease on Law Firm");
        Canvas.ChangeZoom(1.13f/Canvas.Zoom);
        Canvas.Pan(new Vector2(Canvas.Size.X*.46f,Canvas.Size.Y*.50f)-Canvas.CellCenter(15,4));
        ShowBuildCategory("Headquarters");
        SelectedId = id;
        Refresh();
        await Layout();
        await Capture("menu");
        long signed = Session.OfficeFor(id)!.SignedMinor;
        OpenOfficeControls(id);
        await Layout();
        Check(_manageMode == "Tenants" && _directoryReport.Rows.Count(x => x.RoomId == id) == 1 &&
            _directoryReport.Rows.Count(x => x.RoomId == hq.Id) == 1, "One row per suite");
        _manageControls["office-offers"].EmitSignal(BaseButton.SignalName.Pressed);
        await Layout();
        Check(EditingOffers && _offerSelected == id && BlocksWorldInput, "Office editor");
        foreach (int percent in new[] { 80, 100, 120 })
        {
            long previous = Session.OperationFor(id)!.PriceMinor;
            _offerWindow!.FindChild("Pick" + percent,true,false)!.EmitSignal(BaseButton.SignalName.Pressed);
            Check(Session.OperationFor(id)!.PriceMinor == previous,"Quick pick changed the ask before Apply.");
            _offerSingle.EmitSignal(BaseButton.SignalName.Pressed);
            var r = Session.OfficeFor(id)!;
            Check(r.AskingPercent == percent && r.SignedMinor == signed, "Asking rent and current contract");
        }
        _offerWindow!.Hide(); await Layout();
        Check(_manageControls.ContainsKey("office-move") && _manageControls.ContainsKey("office-renovate"), "Lease controls");
        await Capture("tenants");
        OpenOfficeControls(hq.Id);
        await Layout();
        OpenRenewals(RoomAt(6,8)!.Id);
        await Layout();
        Check(_offerSelected == hq.Id && _offerAll.Text.EndsWith("(1)"), "Headquarters upper floor");
        _offerWindow!.Hide(); await Layout();
        Check(Canvas.GridCorner(hq.X,hq.Floor).X >= _manageDirectory.GetRect().End.X &&
            Canvas.GridCorner(hq.X+24,hq.Floor+5).X <= _manageDetails.Position.X, "HQ width framed in Manage");
        OpenOfficeControls(id);
        await Layout();
        saved = Session.Serialize();
        OpenOfficesReport();
        Canvas.ChangeZoom(1.0f/Canvas.Zoom);
        Canvas.Pan(new Vector2(Canvas.Size.X*.39f,Canvas.Size.Y*.50f)-Canvas.CellCenter(15,4));
        await Layout();
        Check(_analyticsControls.ContainsKey("chart") && _analyticsControls.ContainsKey("office-floor-2"), "Office report");
        await Capture("report");
        ApplyInterfaceTextSize(20);
        RenderAnalytics();
        await Layout();
        Check(_analyticsBody.GetCombinedMinimumSize().X <= _analyticsScroll.Size.X+1 &&
            _analyticsPanel.GetGlobalRect().Encloses(_analyticsControls["tab-Offices"].GetGlobalRect()), "Report at large type");
        ApplyInterfaceTextSize(15);
        CloseAnalytics();
        Check(saved == Session.Serialize(), "Read-only report");
        // Exercise the same confirmation dialogs used by the player. A second
        // small tower keeps the off-hours move independent of lift servicing.
        Session = new GameSession(Catalog,_rules,_locations,sandbox:true);
        Build(Session.BuildLobby(0,0,4,1));
        Build(Session.BuildRoom("office-open-plan",8,0));
        Build(Session.BuildRoom("office-open-plan",16,0));
        long source = RoomAt(8,0)!.Id, target = RoomAt(16,0)!.Id;
        Build(Session.SetOpen(target,false));
        Session.Advance(11*3600);
        Build(Session.SetOpen(target,true));
        var lease = Session.TenantFor(source)!;
        ResetSessionView();
        _runner.SetSpeed(0);
        OpenOfficeControls(source);
        await Layout();
        async Task Confirm(string control, string node)
        {
            _manageControls[control].EmitSignal(BaseButton.SignalName.Pressed);
            await Layout();
            var dialog = GetNode<ConfirmationDialog>(node);
            Check(dialog.Visible && !dialog.GetOkButton().Disabled, control + " valid confirmation");
            dialog.EmitSignal(AcceptDialog.SignalName.Confirmed);
            await Layout();
        }
        long balance = Session.World.CashMinor;
        await Confirm("office-renovate","OfficeRenovation");
        Check(Session.World.CashMinor == balance - 32000 && Session.OperationFor(source)?.Condition == 100, "One renovation");
        await Confirm("office-move","OfficeMove");
        Check(Session.TenantFor(source) == null && Session.TenantFor(target)?.Id == lease.Id
            && SelectedId == target, "Moved tenant and selection");
        await VerifyRenewalOffers();
        GD.Print("OFFICES_SMOKE_PASS: menu, original office, art, two UI scales, upper level demolition and paused undo, lease, renovation, move, daily arrivals and transit by level.");
    }
}
