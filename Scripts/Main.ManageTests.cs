using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using System.Globalization;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task VerifyManage()
    {
        static void Check(bool success, string message)
        {
            if (!success) throw new InvalidOperationException("Manage: " + message);
        }
        async Task Layout()
        {
            for (int i = 0; i < 5; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        void Hit(Vector2 point)
        {
            GetViewport().PushInput(new InputEventMouseMotion { Position = point }, true);
            foreach (var down in new[] { true,false })
                GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = point }, true);
        }
        async Task Click(Control target)
        {
            if (_manageBody.IsAncestorOf(target)) _manageDetailScroll.EnsureControlVisible(target);
            if (_sidebarManage.IsAncestorOf(target)) _sidebarScroll.EnsureControlVisible(target);
            await Layout();
            Check(target.IsVisibleInTree(),"Hidden control " + target.Name);
            var point = target.GetGlobalTransformWithCanvas() * (target.Size / 2);
            if (target.GetViewport() is Window popup && popup != GetWindow()) point += popup.Position;
            Hit(point); await Layout();
        }
        Task Press(string key) => Click(_manageControls[key]);
        void KeyPress(Key key)
        {
            foreach (var down in new[] {true,false})
                GetViewport().PushInput(new InputEventKey { Keycode = key, Pressed = down },true);
        }
        void Term(string search)
        {
            _manageSearch.Text = search;
            _manageSearch.EmitSignal(LineEdit.SignalName.TextChanged,search);
        }
        async Task Choose(long id)
        {
            var entry = _directoryReport.Rows.First(row => row.RoomId == id);
            int i = Array.IndexOf(_directoryReport.Rows,entry);
            _directoryScroll.ScrollVertical = Math.Max(0,DirectoryStride * i - DirectoryStride);
            await Layout();
            await Click(_directoryVisible[entry.Key].Control);
            Check(SelectedId == id && _manageRoom == id && _manageKey == entry.Key,"Row selection is inconsistent.");
        }
        void CheckCaptions()
        {
            foreach (var button in _manageNav.Values)
                foreach (var label in button.FindChildren("*", "Label", true, false).OfType<Label>().Where(l => l.IsVisibleInTree()))
                {
                    var bounds = button.GetGlobalRect().Grow(-2);
                    Check(bounds.Encloses(label.GetGlobalRect()),
                        $"Manage caption '{label.Text}' exceeds {button.Name} at {UiTextFactor:P0}: {label.GetGlobalRect()} vs {bounds}");
                }
        }
        void Fits()
        {
            CheckCaptions();
            var limit = GetViewportRect().End;
            if (_manageDirectory.Visible)
                Check(_manageDirectory.GetGlobalRect().End.X < limit.X && _manageDirectory.GetGlobalRect().End.Y <= limit.Y
                    && _directoryScroll.Size.Y >= 100,"Directory overflow " + _manageDirectory.GetGlobalRect() + "  " + limit);
            if (_manageDetails.Visible)
                Check(_manageDetails.GetGlobalRect().End.X <= limit.X + 1 &&
                    _manageBody.GetCombinedMinimumSize().X <= _manageDetailScroll.Size.X + 1,
                    $"Details overflow {_manageMode} {_managePage} {_roomDetailTab} {_manageDetails.GetGlobalRect()}, {_manageBody.GetCombinedMinimumSize()}, {_manageDetailScroll.Size}, viewport {limit}");
        }
        var window = GetWindow();
        if (DisplayServer.GetName() == "headless") window.Size = new(1672,940);
        await Layout();
        _runner.SetSpeed(0);
        Session.Advance(620); Refresh();
        var office = World.Rooms.First(r => r.Id == SelectedId);
        var lease = Session.TenantFor(office.Id)!;
        var snapshot = Session.Serialize();
        var camera = Canvas.CellCenter(3,3);
        SetTool("demolish"); await Click(_sidebarManageTab);
        Check(Managing && ActiveTool == "select" && _runner.Speed == 0,"Entering Manage disturbed the clock or construction tool.");
        Check(_directoryReport.Rows.Length == World.Rooms.Count && _directoryReport.AllCount == _directoryReport.Categories.Values.Sum(),"Room counts disagree.");
        Fits();
        await CaptureManagementView("manage-rooms");
        await Press("secondary");
        Check(_directoryReport.Rows.Length == Session.Tenants.Count(t => t.Status != TenancyStatus.Ended),"Tenant count differs from leases.");
        await Choose(office.Id); Fits();
        await CaptureManagementView("manage-tenants");
        await Press("detail-tab-Lease"); Fits();
        await CaptureManagementView("manage-lease");
        Check(_roomDetailTab == "Lease" && !_manageControls.ContainsKey("edit-Staff"),"Wrong lease controls.");
        await Press("detail-tab-Overview");
        Term(DirectoryTenantName(lease)); await Layout();
        Check(_directoryReport.Rows.Length == 1 && _directoryReport.Rows[0].TenantId == lease.Id,"Company search failed.");
        await Press("detail-reports");
        Check(AnalyticsOpen && _analyticsTab == "Finance" && _scope.Floor == office.Floor && _analyticsFinanceRoom == office.Id &&
            _report.Finance.Transactions.Count > 0 && _report.Finance.Transactions.All(r => r.RoomId == office.Id),"Reports leaked a neighboring room.");
        await CaptureManagementView("manage-reports");
        await Click(_analyticsControls["close"]);
        Check(Managing && _manageSearch.Text == DirectoryTenantName(lease) && SelectedId == office.Id,"Lost search after Analytics.");
        await Press("detail-inspect"); await Press("inspector-back");
        Check(_directoryReport.Rows.Single().TenantId == lease.Id,"Inspector lost directory state.");
        Check(!_manageNav.ContainsKey("Settings") && !_manageControls.ContainsKey("nav-Settings"),
            "Manage still offers Settings.");
        await Click(_pauseMenuButton);
        Check(_menu.Visible && !SettingsActive && _menu.GuiGetFocusOwner() == _menu.GetOkButton(),
            "The top-right gear did not open the pause menu.");
        await CaptureManagementView("pause-menu");
        var menuScroll = _pauseSettings.GetParent().GetParent<ScrollContainer>();
        menuScroll.EnsureControlVisible(_pauseSettings);
        await Layout();
        await Click(_pauseSettings);
        Check(SettingsActive && !_menu.Visible, "Pause menu Settings did not open.");
        KeyPress(Key.Escape); await Layout();
        Check(!SettingsActive && _menu.Visible && _menu.GuiGetFocusOwner() == _pauseSettings,
            "Closing Settings did not return to the pause menu.");
        await Click(_menu.GetOkButton());
        Check(!_menu.Visible && Managing && _runner.Speed == 0 && _manageSearch.Text == DirectoryTenantName(lease) &&
            SelectedId == office.Id, "Resume lost the Manage selection, search or speed.");
        await Press("clear-search"); await Press("primary");
        await Press("rail"); await Press("list-larger"); await Press("pane-larger"); Fits();
        Check(_analyticsSidebar.Size.X < 110 && _manageCompact,"Rail did not collapse.");
        await CaptureManagementView("manage-rail");
        await Press("list-smaller"); await Press("pane-smaller"); await Press("rail");
        Check(Canvas.CellCenter(3,3) == camera && Session.Serialize() == snapshot,"Inspection moved the camera or changed gameplay.");
        var shop = World.Rooms.First(r => r.DefinitionId == "shop" && r.X == 15 && r.Floor == 1);
        Hit(Canvas.GlobalPosition + Canvas.CellCenter(shop.X+1,shop.Floor)); await Layout();
        Check(_manageRoom == shop.Id && SelectedId == shop.Id,"World room did not update selected record.");
        await Choose(office.Id);
        Check(!_demolitionConfirm.Visible && snapshot == Session.Serialize(), "Directory click entered construction.");
        await Press("edit-Price");
        Check(EditingOffers && _offerSelected == office.Id && _offerDue.Text.Contains("D" + lease.RenewalDay), "Missing renewal date.");
        _offerDraft.Text = "810.25";
        _offerDraft.EmitSignal(LineEdit.SignalName.TextChanged,_offerDraft.Text);
        await Layout(); await CaptureManagementView("manage-renewal");
        _offerDraft.EmitSignal(LineEdit.SignalName.TextSubmitted,_offerDraft.Text);
        Check(Session.TenantFor(office.Id)!.AgreedRentMinor == lease.AgreedRentMinor &&
            Session.OperationFor(office.Id)!.PriceMinor == 81025,"Renewal edited current agreement.");
        _offerWindow!.Hide(); await Layout();
        await Press("nav-Operations");
        await Choose(shop.Id); Fits();
        await CaptureManagementView("manage-shop");
        Check(_manageControls.ContainsKey("edit-Staff") && _manageControls.ContainsKey("edit-Offering"),"Missing shop controls.");
        long pausedAt = Session.Tick;
        var shopPoint = Canvas.CellCenter(shop.X, shop.Floor);
        await Press("edit-Open"); _editDialog.EmitSignal(AcceptDialog.SignalName.Confirmed); await Layout();
        Check(!Session.OperationFor(shop.Id)!.Open,"Closing a business failed.");
        Check(Session.Tick == pausedAt && _propertyMetrics[4].Value.Text == "Closed" &&
            _propertySignals.Text.Contains("Closed by manager") && RoomHint(shopPoint).Contains("Closed by manager") &&
            _manageBody.FindChildren("*", "Label", true, false).OfType<Label>().Any(l => l.Text.Contains("Closed by manager")),
            "The paused inspector, room hint and Manage details did not reflect the closure.");
        await Press("edit-Open"); _editDialog.EmitSignal(AcceptDialog.SignalName.Confirmed); await Layout();
        Check(Session.OperationFor(shop.Id)!.Open,"Reopening a business failed.");
        Check(!RoomHint(shopPoint).Contains("Closed by manager") && !_propertySignals.Text.Contains("Closed by manager"),
            "The room inspection retained a stale closure reason.");
        await Press("edit-Staff");
        _editValue.Text = "0";
        _editValue.EmitSignal(LineEdit.SignalName.TextChanged,_editValue.Text);
        _editDialog.EmitSignal(AcceptDialog.SignalName.Confirmed); await Layout();
        await Press("detail-issues"); await Press("back");
        await Press("secondary");
        Check(_manageMode == "Staff","Missing workplace directory.");
        await Press("nav-Finance"); Fits();
        await Press("nav-Policies"); Fits();
        Check(_manageControls.ContainsKey("bank-policy-1"),"Access profile missing.");
        await Press("nav-Health"); Fits();
        await CaptureManagementView("manage-health");
        var healthSizing = CurrentSizing;
        foreach (int percent in new[] { 110, 120, 130, 140, 150 })
        {
            PreviewSizing(new(100, percent));
            await Layout();
            CheckCaptions();
        }
        await CaptureManagementView("manage-health-large");
        PreviewSizing(healthSizing);
        await Layout();
        await Press("secondary");
        await CaptureManagementView("manage-jobs-empty");
        await Press("nav-Directory"); await Press("primary");
        Term("no match anywhere"); await Layout();
        Check(_directoryEmpty.IsVisibleInTree(),"No empty state.");
        await Press("clear-search");
        await Choose(office.Id);
        // Exercise keyboard travel beyond the virtualized viewport before changing the scale.
        _directoryVisible[_manageKey!].Control.GrabFocus();
        KeyPress(Key.End); await Layout();
        Check(_directoryScroll.ScrollVertical > 0 && _directoryVisible.Count < _directoryReport.Rows.Length &&
            _directoryVisible[_directoryReport.Rows[^1].Key].Control.HasFocus(),"End did not reach the last virtual row.");
        KeyPress(Key.Up); await Layout();
        Check(_directoryVisible[_directoryReport.Rows[^2].Key].Control.HasFocus(),"Up lost the keyboard cursor.");
        var beforeReflow = _previewSizing;
        PreviewSizing(new(250,150)); await Layout();
        Check(_manageDirectory.Visible && _directoryVisible[_directoryReport.Rows[^2].Key].Control.HasFocus(),
            "Resizing the virtual directory lost the focused row.");
        PreviewSizing(beforeReflow); await Layout();
        KeyPress(Key.Home); await Layout();
        Check(_directoryScroll.ScrollVertical == 0,"Home did not return to the first row.");
        await Choose(office.Id);
        foreach (var (facility,tab) in new[] { ("hotel-room","Booking"),("service-room","Crew"),
            ("parking","Activity"),("condo","Owners") })
        {
            var room = World.Rooms.First(r => r.DefinitionId == facility);
            await Choose(room.Id);
            Check(!_manageControls.ContainsKey("detail-tab-Lease"),facility + " has an unrelated lease.");
            if (facility == "service-room")
                Check(_manageControls.ContainsKey("edit-Staff") && !_manageControls.ContainsKey("edit-Price"),"Depot controls.");
            if (facility == "hotel-room" || facility == "parking")
                Check(_manageControls.ContainsKey("edit-Price"),"Missing rate controls.");
            await Press("detail-tab-" + tab); Fits();
            Check(_roomDetailTab == tab,"Wrong facility tab " + facility);
        }
        await Choose(office.Id);
        var originalSize = window.Size;
        var originalSizing = _previewSizing;
        PreviewSizing(new(125,130));
        foreach (var size in new Vector2I[] { new(960,540),new(1280,720),new(1920,1080),new(2560,1080) })
        {
            window.Size = size;
            await Layout(); RefreshManage(); await Layout(); Fits();
            GD.Print($"MANAGE_LAYOUT: requested {size}, window {window.Size}, canvas {GetViewportRect().Size}");
            if (size.X <= 1280)
            {
                Check(_manageDrawer && _manageDetails.Visible && !_manageDirectory.Visible,"Narrow details missing.");
                if (size.X == 960) await CaptureManagementView("manage-compact");
                await Press("back"); Fits();
                Check(_manageDirectory.Visible && !_manageDetails.Visible,"Narrow list missing.");
                if (size.X == 960) await CaptureManagementView("manage-list");
                await Press("go-detail");
                Check(_manageRoom == office.Id && _manageDetails.Visible,"Narrow selection lost.");
            }
        }
        PreviewSizing(originalSizing);
        window.Size = originalSize;
        Session = new GameSession(Catalog,_rules,_locations,sandbox:true);
        Session.World.BuildFloor(1);
        Session.BuildRoom("lobby",0,0);
        long empty = Session.BuildRoom("office",0,1).EntityId!.Value;
        ResetSessionView(); await Layout();
        await Click(_sidebarManageTab);
        _statePicker.EmitSignal(OptionButton.SignalName.ItemSelected,Array.IndexOf(_directoryStatuses,"Vacant"));
        await Layout();
        Check(_directoryReport.Rows.Single().RoomId == empty,"Vacancy filter missed the office.");
        await Choose(empty);
        await Press("edit-Price");
        _offerDraft.Text = "799.99";
        _offerDraft.EmitSignal(LineEdit.SignalName.TextChanged,_offerDraft.Text);
        _offerSingle.EmitSignal(BaseButton.SignalName.Pressed); await Layout();
        Check(Session.OperationFor(empty)!.PriceMinor == 79999 && Session.TenantFor(empty) == null,"Asking price was not committed.");
        Session.SetPrice(empty,80300);
        _offerSingle.EmitSignal(BaseButton.SignalName.Pressed); await Layout();
        Check(EditingOffers && _offerFeedback.Text.Contains("changed") && Session.OperationFor(empty)!.PriceMinor == 80300,"A stale quote was accepted.");
        _offerWindow!.Hide(); await Layout();
        Session.SetOpen(empty,false);
        while (!Session.RoomEdits(empty).Contains(RoomEdit.Maintenance) && Session.Tick < 17*3600) Session.Step();
        RefreshManage(); await Layout();
        await Press("edit-Maintenance");
        _editDialog.EmitSignal(AcceptDialog.SignalName.Confirmed);
        _editDialog.EmitSignal(AcceptDialog.SignalName.Confirmed); await Layout();
        var job = Session.ServiceTaskForRoom(empty)!;
        Check(job != null && Session.ServiceTasks.Count(t => t.RoomId == empty && t.FinishedTick == null) == 1,
            "Repeated confirmation queued multiple jobs.");
        await Press("detail-task"); Fits();
        Check(_viewTask == job!.Id && _manageSub == "Task","Service drill-down lost job identity.");
        var originalPoint = Canvas.CellCenter(0,1);
        await Press("job-locate");
        Check(Canvas.CellCenter(0,1) != originalPoint,"Locate failed to move to the job.");
        await CaptureManagementView("manage-job");
        await Press("back");
        await Press("nav-Health"); await Press("secondary");
        await Choose(empty);
        Check(_viewTask == job.Id && _manageControls.ContainsKey("job-locate"),"Active jobs did not lead to the same task.");
        var loaded = GameSession.Deserialize(Catalog,_rules,_locations,Session.Serialize());
        Check(loaded.OperationFor(empty)!.PriceMinor == 80300 && loaded.ServiceTaskForRoom(empty)?.Id == job.Id,
            "Saved price or pending work was lost.");
        await Press("nav-Directory"); await Press("clear-search");
        var removable = Session.BuildRoom("office",6,1).EntityId!.Value;
        RefreshManage(); await Layout(); await Choose(removable);
        Check(Session.DemolishRoom(removable).Success,"Demolition fixture failed.");
        RefreshManage(); await Layout();
        Check(_manageRoom == null && SelectedId == null && _manageReason.Contains("removed"),"Removed room still selected.");
        Session = new GameSession(Catalog,_rules,_locations,sandbox:true);
        World.BuildFloor(1);
        Session.BuildRoom("lobby",0,0);
        Session.BuildRoom("service-room",6,0);
        long owned = Session.BuildRoom("condo",0,1).EntityId!.Value;
        Session.Transport.InstallBank(new BankDefinition(1,27,0,1,[0,1],12),_rules.ElevatorCostMinor);
        for (int tick = 0; tick < 45000 && Session.OwnershipFor(owned)?.Status != CondoOwnershipStatus.Owned; tick++) Session.Step();
        ResetSessionView(); await Layout();
        _runner.SetSpeed(2);
        await Click(_sidebarManageTab);
        Check(_runner.Speed == 2 && Managing,"Manage changed the running speed.");
        _runner.SetSpeed(0);
        await Choose(owned);
        Check(_manageControls.ContainsKey("edit-Repurchase") && !_manageControls.ContainsKey("edit-Price")
            && !_manageControls.ContainsKey("edit-EndLease") && !_manageControls.ContainsKey("edit-Staff"),
            "Owned condo has inappropriate terms.");
        await Press("detail-inspect");
        Check(!_propertyPrice.Visible && !_propertyEvict.Visible,"Inspector bypassed owner restrictions.");
        await Press("inspector-back");
        await Press("edit-Repurchase");
        var cash = World.CashMinor;
        var purchase = Session.OwnershipFor(owned)!.AgreedPriceMinor;
        _editDialog.EmitSignal(AcceptDialog.SignalName.Confirmed);
        _editDialog.EmitSignal(AcceptDialog.SignalName.Confirmed); await Layout();
        Check(World.CashMinor == cash - purchase && Session.OwnershipFor(owned)?.Status == CondoOwnershipStatus.Evacuating,
            "Buyback did not settle once.");
        GD.Print("MANAGE_SMOKE_PASS: directory, navigation, room selection, financial scope, service and validated edits.");
    }

    private async Task VerifyAdaptiveReports()
    {
        static void Check(bool success, string message)
        {
            if (!success) throw new InvalidOperationException("Report scaling: " + message);
        }
        async Task Layout()
        {
            for (int i = 0; i < 6; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task ScaleTo(int menu, int text)
        {
            PreviewSizing(new(menu,text));
            await Layout();
        }
        void Fits(Control panel)
        {
            Rect2 bounds = panel.GetGlobalRect();
            Check(panel.IsVisibleInTree() && bounds.Position.X >= -1 && bounds.Position.Y >= -1 &&
                bounds.End.X <= GetViewportRect().End.X + 2 && bounds.End.Y <= GetViewportRect().End.Y + 2,
                $"{panel.Name} extends beyond the logical viewport · {bounds}");
        }

        int oldSpeed = _runner.Speed;
        _runner.SetSpeed(0);
        var previous = _previewSizing;
        var viewport = GetViewportRect().Size;
        var snapshot = Session.Serialize();
        var camera = Canvas.CellCenter(3,3);
        var office = World.Rooms.First(r => r.DefinitionId == "office");
        ShowSidebarHome(true);
        await ScaleTo(250,150);
        ChangeDirectory("Rooms");
        _manageSearch.Text = "#" + office.Id;
        _manageSearch.EmitSignal(LineEdit.SignalName.TextChanged,_manageSearch.Text);
        await Layout();
        Fits(_manageDirectory);
        Check(_manageDrawer && !_manageDetails.Visible && _directoryScroll.Size.Y >= DirectoryStride,
            $"Narrow directory cannot show a full row. Rows take {DirectoryStride} of {_directoryScroll.Size.Y}.");
        SelectDirectoryRow(_directoryReport.Rows.Single());
        await Layout();
        Fits(_manageDetails);
        Check(_manageBack.Visible && !_manageDirectory.Visible && _manageRoom == office.Id, "One-pane navigation.");
        BackFromManage();
        await Layout();
        Check(_manageSearch.Text == "#" + office.Id && _directoryReport.Rows.Single().RoomId == office.Id,
            "Back lost filter or selected room.");
        OpenPricing(office.Id);
        await Layout();
        _offerDraft.Text = "812.35";
        _offerDraft.EmitSignal(LineEdit.SignalName.TextChanged,_offerDraft.Text);
        await ScaleTo(100,100);
        await ScaleTo(250,150);
        Check(EditingOffers && _offerDraft.Text == "812.35" && _offerSelected == office.Id &&
            _offerDraft.IsVisibleInTree() && _offerWindow!.GetChild<Control>(0).Size.X <= _offerWindow.GetVisibleRect().Size.X + 1,
            "Resize lost or obscured a renewal draft.");
        _offerWindow!.Hide();
        await Layout();
        FilterDirectory(DefaultDirectoryQuery(_manageMode));
        _manageSearch.Clear();
        OpenAnalytics();
        foreach (var tab in AnalyticsTabs)
        {
            SwitchAnalytics(tab);
            await Layout();
            Fits(_analyticsPanel);
            Check(_analyticsScroll.Size.Y > 85 && _analyticsPanel.GetGlobalRect().Encloses(_analyticsControls["close"].GetGlobalRect()),
                "Compact " + tab + " controls.");
        }
        SwitchAnalytics("Overview");
        await ScaleTo(250,100);
        Fits(_analyticsPanel);
        CloseAnalytics();
        ShowSidebarHome(false);
        PreviewSizing(previous);
        await Layout();
        Check(Session.Serialize() == snapshot, "Scaling altered the simulation.");
        Check(viewport != GetViewportRect().Size || Canvas.CellCenter(3,3) == camera, "Scaling altered the camera.");
        _runner.SetSpeed(oldSpeed);
        GD.Print("ADAPTIVE_REPORTS_PASS: compact directory, Back, draft, all analytics tabs and unchanged tower.");
    }
}
