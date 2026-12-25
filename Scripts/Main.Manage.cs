using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using System.Globalization;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    // The existing Build rail and property inspector retain their original bounds outside Manage.
    public bool Managing { get; private set; }
    internal bool ManageListVisible => Managing && _manageDirectory.Visible;
    public bool ManageFocused => Managing && GetViewport().GuiGetFocusOwner() is { } focus &&
        (_manageDirectory.IsAncestorOf(focus) || _manageDetails.IsAncestorOf(focus) || _analyticsSidebar.IsAncestorOf(focus));

    private readonly Dictionary<string,Button> _manageNav = new();
    private readonly Dictionary<string,Control> _manageControls = new();
    private readonly List<Control> _manageCaptions = new();
    private PanelContainer _manageDirectory = null!, _manageDetails = null!;
    private VBoxContainer _manageBody = null!;
    private ScrollContainer _manageDetailScroll = null!;
    private Label _manageHeading = null!;
    private Button _manageRailButton = null!, _manageBack = null!, _manageInspectBack = null!, _manageGo = null!;
    private string _managePage = "Directory", _manageSub = "", _manageReason = "";
    private bool _manageCompact, _manageDrawer, _manageShowingDetail, _manageInspector;
    private int _manageListSize, _managePaneSize, _manageRevision, _manageStamp;
    private int _manageReturnScroll;
    private double _manageElapsed;
    private long? _viewTask;
    private long? _manageRoom, _manageTenant;
    private string? _manageKey;
    private bool DirectoryPage => _managePage is "Directory" or "Operations" or "Health";

    private Button ManageButton(string key, string label, Action action, string hint = "", bool selected = false)
    {
        var b = Button(label,action,hint);
        b.FocusMode = FocusModeEnum.All;
        b.CustomMinimumSize = new(0,32);
        var style = Box(selected ? "1d4167" : "122840",selected ? "69d9ff" : "355a7e",2);
        style.ContentMarginLeft = style.ContentMarginRight = 7;
        style.ContentMarginTop = style.ContentMarginBottom = 4;
        if (selected) { style.BorderWidthBottom = 3; b.AddThemeColorOverride("font_color",Accent); }
        b.AddThemeStyleboxOverride("normal",style);
        var focus = SidebarStyle("00000000","ffc667",1);
        focus.SetBorderWidthAll(2);
        b.AddThemeStyleboxOverride("focus",focus);
        if (key.Length > 0) _manageControls[key] = b;
        return b;
    }

    private void BuildSidebarManagement()
    {
        _manageRailButton = ManageButton("rail","‹  Compact rail", () =>
        {
            _manageCompact = !_manageCompact;
            LayoutManage();
        }, "Collapse or expand management navigation");
        _sidebarManage.AddChild(_manageRailButton);
        foreach (var (key,name,icon,note) in new (string,string,string,string)[]
        {
            ("Directory","Tenants & rooms","people","Leases, ownership"),
            ("Pricing","Pricing","cash","Rents, sales, rates"),
            ("Operations","Operations","service","Staff, businesses"),
            ("Transport","Transport","lift","Cars, stops, standby"),
            ("Finance","Finances","dollar","Income, bills"),
            ("Health","Building health","wrench","Condition, jobs"),
            ("Analytics","Analytics","chart","Trends, alerts"),
            ("Policies","Policies","layers","Elevator access"),
            ("District","District","district","Saves, guides")
        })
        {
            var b = ManageButton("nav-" + key,"",() => VisitManagePage(key),name + " · " + note);
            b.Name = "Manage" + key;
            b.CustomMinimumSize = new(0,69);
            b.SizeFlagsVertical = SizeFlags.ExpandFill;
            var line = Row(7);
            var tile = Surface(Glyph(icon,31,"aad3f5"),"1b354e",6,6);
            tile.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            line.AddChild(tile);
            var labels = Column(2); labels.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            labels.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            var title = Heading(name,17);
            title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            title.AddThemeConstantOverride("line_spacing", 0);
            labels.AddChild(title);
            labels.AddChild(Wrap(note,14,Muted));
            line.AddChild(labels); _manageCaptions.Add(labels);
            ButtonContent(b,line,6,2);
            // Button children use anchors. Include wrapped captions in the
            // minimum height so each entry stays inside its own border.
            line.MinimumSizeChanged += () => b.CustomMinimumSize =
                new(0, labels.Visible ? Math.Max(69, line.GetCombinedMinimumSize().Y + 10) : 61);
            _sidebarManage.AddChild(b);
            _manageNav[key] = b;
        }
    }

    private void BuildManageDock(Control stage)
    {
        var left = Column(7);
        BuildDirectoryControls(left);
        _manageDirectory = Surface(left,"0a1a2e",10,10);
        var detail = Column(7);
        var head = Row(5);
        _manageBack = ManageButton("back","‹ List",BackFromManage,"Return to the list or previous view");
        head.AddChild(_manageBack);
        _manageHeading = Text("",15,Accent);
        _manageHeading.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _manageHeading.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        head.AddChild(_manageHeading);
        head.AddChild(ManageButton("pane-smaller"," − ",() => ResizeManage(false,-1),"Narrow the details panel"));
        head.AddChild(ManageButton("pane-larger"," + ",() => ResizeManage(false,1),"Widen the details panel"));
        head.AddChild(ManageButton("manage-close"," × ",() => ShowSidebarHome(false),"Close Manage · Escape"));
        detail.AddChild(head);
        _manageDetailScroll = new ScrollContainer
        {
            FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = SizeFlags.ExpandFill, MouseForcePassScrollEvents = false
        };
        _manageDetailScroll.Name = "ManageDetailScroll";
        EnableReportScrolling(_manageDetailScroll);
        detail.AddChild(_manageDetailScroll);
        _manageBody = Column(8); _manageBody.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _manageDetailScroll.AddChild(_manageBody);
        _manageDetails = Surface(detail,"091a2f",13,11);
        foreach (var panel in new[] { _manageDirectory, _manageDetails })
        {
            panel.Name = panel == _manageDirectory ? "ManagementDirectory" : "ManagementDetails";
            panel.MouseFilter = MouseFilterEnum.Stop;
            panel.MouseForcePassScrollEvents = false;
            stage.AddChild(panel);
            panel.SetAnchorsPreset(panel == _manageDirectory ? LayoutPreset.LeftWide : LayoutPreset.RightWide);
            panel.OffsetTop = 13; panel.OffsetBottom = -8;
            panel.Hide();
        }
        _manageDetails.GrowHorizontal = GrowDirection.Begin;
        _manageInspectBack = ManageButton("inspector-back","‹  Return to Manage",ReturnFromInspector);
        stage.AddChild(_manageInspectBack);
        _manageInspectBack.SetAnchorsPreset(LayoutPreset.TopRight);
        _manageInspectBack.OffsetLeft = -420; _manageInspectBack.OffsetRight = -10;
        _manageInspectBack.OffsetTop = 4; _manageInspectBack.OffsetBottom = 40;
        _manageInspectBack.Hide();
    }

    private void ResetManage()
    {
        CloseManage();
        _roomDetailSelection = null;
        _manageRoom = _manageTenant = _viewTask = null; _manageKey = null;
        _manageSub = _manageReason = "";
        _managePage = "Directory";
        _manageCompact = _manageShowingDetail = false;
        _managePaneSize = _manageListSize = 0;
        ResetDirectoryState();
    }

    private void OpenManage()
    {
        if (Managing) return;
        CloseAnalytics();
        SetTool("select");
        _finderPanel.Hide();
        Managing = true;
        _manageInspector = _manageShowingDetail = false;
        _toolButtons["demolish"].Hide();
        if (SelectedId.HasValue && SelectedId != _manageRoom)
        {
            _managePage = "Directory"; ChooseDirectory("Rooms"); _manageKey = null;
            _manageSub = _manageReason = ""; _manageTenant = _viewTask = null;
            _manageRoom = SelectedId;
        }
        else if (_manageRoom.HasValue && World.Rooms.Any(r => r.Id == _manageRoom))
        {
            ClearEntitySelection(); SelectedId = _manageRoom;
        }
        LayoutManage();
        RefreshManage();
        RevealManageSelection();
    }

    private void CloseManage()
    {
        if (!Managing) return;
        Managing = false;
        CloseAnalytics();
        _manageSearch.ReleaseFocus();
        _manageDetails.Hide(); _manageDirectory.Hide(); _manageInspectBack.Hide();
        _analyticsFloat.OffsetLeft = -365; _analyticsFloat.OffsetRight = 365;
        _analyticsProperty.OffsetTop = 25; _analyticsProperty.Show();
        _toolButtons["demolish"].Show();
        _manageInspector = false;
        StyleManageRail(false);
        Canvas.SetHudBounds(_analyticsSidebar,_analyticsProperty,_analyticsFloat);
        Canvas.QueueRedraw();
        ClearManageContent(_manageBody);
        FitAdaptiveHud();
    }

    private void StyleManageRail(bool compact)
    {
        var width = compact ? 94 : Math.Max(218, MathF.Ceiling(172 * UiTextFactor));
        _analyticsSidebar.CustomMinimumSize = new(width,0);
        _analyticsSidebar.OffsetRight = width;
        _sidebarBuildTab.Text = compact ? "" : "BUILD";
        _sidebarBuildTab.Icon = compact ? HudIcon("cube",26) : null;
        _sidebarBuildTab.IconAlignment = HorizontalAlignment.Center;
        DistrictHints.Set(_sidebarBuildTab, "Build · return to construction categories");
        _sidebarManageTab.Visible = !compact;
        _manageRailButton.Text = compact ? "››" : "‹  Compact rail";
        foreach (var caption in _manageCaptions)
        {
            caption.Visible = !compact;
            caption.GetChild<Control>(1).Visible = _interfaceTextSize < 18;
        }
        foreach (var (page,button) in _manageNav)
        {
            bool current = AnalyticsOpen ? page == "Analytics" : _managePage == page;
            var style = SidebarStyle(current ? "173855" : "101f33",current ? "65d9ff" : "27405a",2);
            style.BorderWidthLeft = current ? 4 : 1;
            button.AddThemeStyleboxOverride("normal",style);
        }
    }

    private void ResizeManage(bool directory, int change)
    {
        if (directory) _manageListSize = Math.Clamp(_manageListSize + change, -1, 2);
        else _managePaneSize = Math.Clamp(_managePaneSize + change, -1, 2);
        LayoutManage();
        RecycleDirectoryRows(true);
    }

    private void LayoutManage()
    {
        if (!Managing) return;
        bool compact = _manageCompact || NarrowReports;
        _analyticsSidebar.Visible = !AnalyticsOpen || !NarrowReports;
        _manageRailButton.Visible = !NarrowReports;
        StyleManageRail(compact);
        float rail = _analyticsSidebar.OffsetRight;
        float listWidth = 377 + _manageListSize * 32 + Math.Max(0,_interfaceTextSize - 15) * 23;
        float detailWidth = 543 + _managePaneSize * 32 + Math.Max(0,_interfaceTextSize - 15) * 34;
        _manageDrawer = CompactReport || UiSize.X < rail + listWidth + detailWidth + 385;
        float available = UiSize.X - rail - 16;
        // Leave a generous reading width in drawer mode, but never let a pane cover navigation.
        if (NarrowReports) listWidth = Math.Max(listWidth, Math.Min(available, 530 + (UiTextFactor - 1) * 280));
        listWidth = Math.Min(available, listWidth);
        detailWidth = Math.Min(available, detailWidth);
        _manageDirectory.OffsetLeft = rail + 8;
        _manageDirectory.OffsetRight = rail + 8 + listWidth;
        _manageDetails.OffsetRight = -8; _manageDetails.OffsetLeft = -8 - detailWidth;
        _manageDirectory.Visible = !AnalyticsOpen && DirectoryPage && (!_manageDrawer || !_manageShowingDetail);
        _manageDetails.Visible = !AnalyticsOpen && !_manageInspector && (!DirectoryPage || !_manageDrawer || _manageShowingDetail);
        _analyticsProperty.Visible = !AnalyticsOpen && _manageInspector;
        _manageInspectBack.Visible = _analyticsProperty.Visible;
        _analyticsProperty.OffsetTop = _manageInspector ? Math.Max(47, ScaledTextSize(40)) : 25;
        _manageInspectBack.OffsetBottom = _analyticsProperty.OffsetTop - 3;
        _analyticsProperty.OffsetLeft = _manageInspectBack.OffsetLeft = -10 - (_interfaceTextSize > 17 ? 460 : 410);
        _analyticsProperty.OffsetRight = -10;
        FitDirectoryControls();
        _manageGo.Text = _manageRoom == null ? "Summary  ›" : "Selected room  ›";
        _manageBack.Visible = _manageDrawer && DirectoryPage || _manageSub != "" || !DirectoryPage;
        _manageBack.Text = _manageSub != "" || !DirectoryPage ? "‹ Back" : "‹ List";
        foreach (string part in new[] {"list","pane"})
        {
            int step = part == "list" ? _manageListSize : _managePaneSize;
            ((Button)_manageControls[part+"-smaller"]).Disabled = step == -1;
            ((Button)_manageControls[part+"-larger"]).Disabled = step == 2;
        }
        // Keep feedback fully visible between the active docks.
        float left = _manageDirectory.Visible ? rail + listWidth + 18 : rail + 10;
        float right = UiSize.X - (_manageDetails.Visible ? detailWidth + 18 : _manageInspector ? 430 : 10);
        float half = Math.Clamp((right - left) * .5f,120,365);
        float center = right - left < 240 ? 0 : (left + right - UiSize.X) * .5f;
        if (right - left < 240) half = Math.Min(365, UiSize.X / 2 - 8);
        _analyticsFloat.OffsetLeft = center - half;
        _analyticsFloat.OffsetRight = center + half;
        Canvas.SetHudBounds(_manageDirectory.Visible ? _manageDirectory : _analyticsSidebar,
            AnalyticsOpen ? _analyticsPanel : _manageInspector ? _analyticsProperty : _manageDetails,_analyticsFloat);
        Canvas.QueueRedraw();
    }

    private void VisitManagePage(string page)
    {
        if (page == "Pricing") { OpenPricing(); return; }
        if (page == "Analytics") { ToggleAnalytics(); return; }
        if (AnalyticsOpen) CloseAnalytics();
        _manageSearch.ReleaseFocus();
        if (page is "Operations" or "Health")
        {
            _manageRoom = _manageTenant = null; _manageKey = null; ClearEntitySelection();
        }
        _managePage = page;
        _manageInspector = _manageShowingDetail = false;
        _manageSub = _manageReason = ""; _viewTask = null;
        ChooseDirectory(page switch { "Operations" => "Operations", "Health" => "Health",
            "Directory" => _lastDirectory, _ => _manageMode });
        LayoutManage(); RefreshManage();
        _manageDetailScroll.ScrollVertical = 0;
        if (_manageRoom.HasValue) RevealManageSelection();
    }

    private void BackFromManage()
    {
        if (_manageSearch.HasFocus()) { _manageSearch.ReleaseFocus(); return; }
        if (_manageInspector) { ReturnFromInspector(); return; }
        if (_manageSub != "")
        {
            _manageSub = ""; _viewTask = null;
            RefreshManage(); RestoreManageDetail(_manageReturnScroll); return;
        }
        if (!DirectoryPage) { VisitManagePage("Directory"); return; }
        if (_manageDrawer && _manageShowingDetail)
        {
            _manageShowingDetail = false;
            LayoutManage(); RecycleDirectoryRows(true);
            if (_manageKey is { } key && _directoryVisible.TryGetValue(key, out var selected))
                selected.Control.GrabFocus();
            else _manageSearch.GrabFocus();
            return;
        }
        ShowSidebarHome(false);
    }

    private void ClearManageContent(Control container)
    {
        foreach (var key in _manageControls.Where(kv => !IsInstanceValid(kv.Value) || container.IsAncestorOf(kv.Value))
            .Select(kv => kv.Key).ToArray()) _manageControls.Remove(key);
        Clear(container);
    }

    private void RestoreManageDetail(int scroll)
    {
        var generation = _manageRevision;
        Callable.From(() =>
        {
            if (Managing && generation == _manageRevision) _manageDetailScroll.ScrollVertical = scroll;
        }).CallDeferred();
    }

    private int ManageStamp()
    {
        var h = new HashCode();
        h.Add(Session.Tick); h.Add(World.TopologyVersion); h.Add(Session.Transport.TopologyVersion);
        h.Add(World.Ledger.Count); h.Add(_interfaceTextSize); h.Add(UiSize);
        if (_runner.Speed == 0 || _draftWorld != null)
        {
            foreach (var op in Session.Operations) h.Add(op);
            foreach (var task in Session.ServiceTasks) h.Add(task);
        }
        return h.ToHashCode();
    }

    private void TickManage(double delta)
    {
        if (!Managing || AnalyticsOpen || AnyManagementDialogVisible || (_manageElapsed += delta) < 1 ||
            Input.IsMouseButtonPressed(MouseButton.Left) || _directoryPickers.Any(p => p.GetPopup().Visible)) return;
        _manageElapsed = 0;
        if (_manageStamp != ManageStamp()) RefreshManage();
    }

    private void RefreshManage()
    {
        if (!Managing || AnalyticsOpen) return;
        _manageElapsed = 0;
        _manageStamp = ManageStamp();
        var previous = _manageDetailScroll.ScrollVertical;
        var focus = GetViewport().GuiGetFocusOwner();
        string? key = focus == null ? null : _manageControls.FirstOrDefault(e => e.Value == focus).Key;
        _manageRevision++;
        if (_manageRoom is long id && !World.Rooms.Any(r => r.Id == id))
        {
            if (SelectedId == id) ClearEntitySelection();
            _manageReason = $"Room #{id} has been removed. Choose another room.";
            _manageRoom = _manageTenant = _viewTask = null; _manageKey = null; _manageSub = "";
            _manageInspector = false;
        }
        if (_manageTenant is long lease && _manageRoom is long unit && Session.TenantFor(unit)?.Id != lease)
        {
            _manageReason = $"Lease #{lease} ended. Select a current contract.";
            _manageRoom = _manageTenant = _viewTask = null; _manageKey = null; _manageSub = "";
            _manageInspector = false; ClearEntitySelection();
        }
        LayoutManage();
        if (DirectoryPage) RefreshDirectory();
        if (_manageInspector) return;
        ClearManageContent(_manageBody);
        _manageHeading.Text = _managePage switch
        {
            "Transport" => "TRANSPORT", "Finance" => "FINANCES", "District" => "DISTRICT", "Policies" => "ACCESS POLICIES",
            _ when _manageSub == "Task" => "SERVICE JOB", _ when _manageSub == "Issues" => "CURRENT ISSUES",
            _ when _manageMode == "Staff" => "STAFF & WORKPLACE",
            _ when _manageMode == "Tenants" && _manageTenant != null => "TENANT DETAILS",
            _ when _managePage == "Health" => "BUILDING HEALTH", _ => "ROOM DETAILS"
        };
        if (_managePage == "Finance") ManageFinances();
        else if (_managePage == "Transport") ManageTransport();
        else if (_managePage == "Policies") ManagePolicies();
        else if (_managePage == "District") ManageDistrict();
        else if (_manageSub == "Task") RenderServiceJob();
        else if (_manageRoom is long roomId)
        {
            var row = _directoryReport.Rows.FirstOrDefault(r => r.RoomId == roomId);
            if (row == null || _manageMode == "Tasks") row = Session.ManagedRoom(roomId, DirectoryTenantName);
            if (row != null)
            {
                if (_manageSub == "Issues") RenderManageIssues(row);
                else
                {
                    if (!_directoryReport.Rows.Any(r => r.RoomId == roomId))
                        _manageBody.AddChild(Wrap("Selected room is outside the current list.",14,Muted));
                    RenderManageDetails(_manageBody,row);
                }
            }
        }
        else
        {
            if (_manageReason.Length > 0) _manageBody.AddChild(Wrap(_manageReason,15,IssueColor(1)));
            ManageSummary();
        }
        if (key != null && _manageControls.TryGetValue(key,out var replacement) && replacement.IsVisibleInTree())
            replacement.GrabFocus();
        _manageDetailScroll.ScrollVertical = previous;
    }

    private void SelectDirectoryRow(DirectoryRow row, bool reveal = false)
    {
        // IDs are captured by the row. The former index is never an edit target.
        if (!Managing || AnalyticsOpen || !World.Rooms.Any(r => r.Id == row.RoomId) ||
            _manageMode == "Tenants" && Session.TenantFor(row.RoomId)?.Id != row.TenantId)
        { RefreshManage(); return; }
        ClearEntitySelection(); SelectedId = _manageRoom = row.RoomId;
        _manageKey = row.Key;
        _manageTenant = _manageMode == "Tenants" ? row.TenantId : null;
        _manageInspector = false; _manageReason = ""; _manageShowingDetail = true;
        _manageSub = _manageMode == "Tasks" ? "Task" : "";
        _viewTask = _manageMode == "Tasks" ? row.Task?.Id : null;
        _manageReturnScroll = 0;
        RefreshManage(); Refresh();
        if (_manageDrawer && _manageBack.Visible) _manageBack.GrabFocus();
        if (row.Model == "Office" && World.Rooms.FirstOrDefault(r => r.Id == row.RoomId) is { } office &&
            OfficeCatalog.IsRoom(office.DefinitionId)) Canvas.FrameOffice(office);
        RestoreManageDetail(0);
        if (reveal) RevealManageSelection();
    }

    private void ManageWorldRoom(long? id)
    {
        if (!Managing) return;
        if (AnalyticsOpen) CloseAnalytics();
        _manageInspector = false; _manageSub = _manageReason = ""; _viewTask = null;
        if (!id.HasValue)
        {
            _manageRoom = _manageTenant = null; _manageKey = null; _manageShowingDetail = false;
            RefreshManage(); return;
        }
        if (!DirectoryPage || _manageMode == "Tasks" ||
            (_manageMode != "Rooms" && !_directoryReport.Rows.Any(r => r.RoomId == id)))
        {
            _managePage = "Directory"; ChooseDirectory("Rooms");
        }
        var entry = _directoryReport.Rows.FirstOrDefault(r => r.RoomId == id && (_manageMode == "Tenants" ||
            r.Key.StartsWith("room:",StringComparison.Ordinal))) ?? Session.ManagedRoom(id.Value,DirectoryTenantName);
        if (entry != null) SelectDirectoryRow(entry,true);
    }

    private void LocateManagedRoom(long id)
    {
        var room = World.Rooms.FirstOrDefault(r => r.Id == id);
        if (room == null) { RefreshManage(); return; }
        if (OfficeCatalog.IsRoom(room.DefinitionId)) { Canvas.FrameOffice(room); return; }
        var left = (_manageDirectory.Visible ? _manageDirectory.GetRect().End.X : _analyticsSidebar.GetRect().End.X) * UiScale;
        var right = _manageDetails.Visible ? _manageDetails.Position.X * UiScale : Canvas.Size.X;
        if (right - left < 80 && _manageDrawer && DirectoryPage)
        {
            _manageShowingDetail = false;
            LayoutManage();
            left = _manageDirectory.GetRect().End.X * UiScale;
            right = Canvas.Size.X;
        }
        var center = (Canvas.CellCenter(room.X,room.Floor) + Canvas.CellCenter(
            room.X + World.RoomWidth(room) - 1,room.Floor + World.RoomHeight(room) - 1)) * .5f;
        Canvas.Pan(new Vector2((left+right)*.5f,Canvas.Size.Y*.5f) - center);
    }

    private void ShowManageInspector(long id)
    {
        if (!World.Rooms.Any(r => r.Id == id)) return;
        ClearEntitySelection(); SelectedId = id;
        _manageInspector = true; LayoutManage(); Refresh();
    }

    private void ReturnFromInspector()
    {
        _manageInspector = false;
        ClearEntitySelection(); SelectedId = _manageRoom;
        RefreshManage(); Refresh();
    }

    private void ShowRoomReport(long id)
    {
        var room = World.Rooms.FirstOrDefault(r => r.Id == id);
        if (room == null) { RefreshManage(); return; }
        _analyticsFinanceRoom = room.Id;
        _scope = new(Floor:room.Floor);
        _returnScope = null; _investigating = null;
        _transactionPage = 0; _analyticsTab = "Finance";
        OpenAnalytics();
    }

    private void SuspendManageForReport()
    {
        _manageDirectory.Hide(); _manageDetails.Hide(); _manageInspectBack.Hide();
        _analyticsFloat.OffsetLeft = -365; _analyticsFloat.OffsetRight = 365;
    }

    private void ResumeManageAfterReport()
    {
        LayoutManage();
        RefreshManage();
    }
}
