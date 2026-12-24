using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using System.Globalization;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private string _manageMode = "Rooms", _lastDirectory = "Rooms";
    private DirectoryQuery _directoryQuery = new();
    private DirectoryReport _directoryReport = new([],0,new Dictionary<string,int>(),[]);
    private readonly Dictionary<string,(DirectoryQuery Query,float FirstRow)> _directoryState = new();
    private LineEdit _manageSearch = null!;
    private Label _directoryHeading = null!, _directoryTotal = null!, _directoryHint = null!, _directoryEmpty = null!;
    private Label _directoryStateHeading = null!;
    private Button _directoryPrimary = null!, _directorySecondary = null!, _sortDirection = null!;
    private OptionButton _categoryPicker = null!, _statePicker = null!, _levelPicker = null!, _sortPicker = null!;
    private readonly List<OptionButton> _directoryPickers = new();
    private string[] _directoryCategories = [], _directoryStatuses = [];
    private int?[] _directoryLevels = [];
    private static readonly string[] DirectorySorts = ["Room","Floor","Name","Category","Status","Issues","Condition","Cleanliness","Satisfaction"];
    private ScrollContainer _directoryScroll = null!;
    private Control _directoryCanvas = null!;
    private readonly Dictionary<string,(DirectoryRow Entry, Button Control, bool Selected)> _directoryVisible = new();
    private int _listLayoutVersion;
    private float _directoryRestore = -1;
    private bool _officeDirectory;
    private int DirectoryStride => ScaledTextSize(_officeDirectory ? 77 : 46);

    private string DirectoryTenantName(TenantContract tenant) =>
        tenant.Kind == "Office" ? Session.CompanyName(tenant.CompanyId) : $"Household {tenant.Id}";

    private void BuildDirectoryControls(VBoxContainer parent)
    {
        var top = Row(4);
        _directoryHeading = Heading("ROOMS",25);
        top.AddChild(_directoryHeading);
        top.AddChild(Space());
        _directoryTotal = Text("",14,Accent);
        top.AddChild(_directoryTotal);
        top.AddChild(ManageButton("list-smaller"," − ",() => ResizeManage(true,-1),"Narrow directory"));
        top.AddChild(ManageButton("list-larger"," + ",() => ResizeManage(true,1),"Widen directory"));
        parent.AddChild(top);
        var tabs = Row(4);
        _directoryPrimary = SidebarTab("Rooms",() => ChangeDirectory(PrimaryMode()));
        _directorySecondary = SidebarTab("Tenants",() => ChangeDirectory(SecondaryMode()));
        _directoryPrimary.Name = "PrimaryMode"; _directorySecondary.Name = "SecondaryMode";
        _manageControls["primary"] = _directoryPrimary; _manageControls["secondary"] = _directorySecondary;
        foreach (var b in new[] {_directoryPrimary,_directorySecondary})
        {
            b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            b.CustomMinimumSize = new(0,35); tabs.AddChild(b);
        }
        parent.AddChild(tabs);
        _offerEntry = ManageButton("renewals","Renewal offers",() => OpenPricing(_manageRoom ?? SelectedId));
        _offerEntry.Icon = HudIcon("dollar",18,Blue);
        _offerEntry.FocusMode = FocusModeEnum.All;
        parent.AddChild(_offerEntry);
        var search = Row(4);
        _manageSearch = new LineEdit
        {
            Name = "ManageSearch", PlaceholderText = "Find room, floor or name…", ClearButtonEnabled = true,
            RightIcon = HudIcon("search",18,"89bade"), SizeFlagsHorizontal = SizeFlags.ExpandFill
        };
        _manageSearch.TextChanged += term => FilterDirectory(_directoryQuery with { Search = term });
        _manageSearch.TextSubmitted += _ =>
        {
            if (_directoryReport.Rows.Length == 0) return;
            _manageSearch.ReleaseFocus(); SelectDirectoryRow(_directoryReport.Rows[0],true);
        };
        search.AddChild(_manageSearch);
        search.AddChild(ManageButton("clear-search","Reset",() =>
        {
            _manageSearch.Clear();
            FilterDirectory(DefaultDirectoryQuery(_manageMode));
        },"Clear search, filters and sorting"));
        DistrictHints.Set(_manageSearch,"Find a name, room address, floor, category or facility. Use # plus the room ID for an exact match.");
        _filterDisclosure = ManageButton("filters","Filters", () =>
        {
            _directoryOptions = !_directoryOptions;
            FitDirectoryControls();
        }, "Show or hide filters and sorting");
        search.AddChild(_filterDisclosure);
        parent.AddChild(search);
        OptionButton Picker(string key, string help, Action<int> changed)
        {
            var p = new OptionButton { FocusMode = FocusModeEnum.All, FitToLongestItem = false, ClipText = true,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            p.ItemSelected += i => changed((int)i);
            DistrictHints.Set(p,help);
            _directoryPickers.Add(p); _manageControls[key] = p;
            return p;
        }
        var filters = Row(4);
        _categoryPicker = Picker("category","One category per record. Counts include the current search, floor and status.",
            i => FilterDirectory(_directoryQuery with { Category = _directoryCategories[i] }));
        _statePicker = Picker("state","Filter by contract, availability, operation or service needs",
            i => FilterDirectory(_directoryQuery with { Status = _directoryStatuses[i] }));
        filters.AddChild(_categoryPicker); filters.AddChild(_statePicker);
        parent.AddChild(filters);
        var sort = Row(4);
        _levelPicker = Picker("level","Filter by physical floor", i => FilterDirectory(_directoryQuery with { Floor = _directoryLevels[i] }));
        _sortPicker = Picker("order","Sort by ID, height, group, state or measured value",
            i => FilterDirectory(_directoryQuery with { Sort = DirectorySorts[i] }));
        _sortPicker.SizeFlagsStretchRatio = 1.45f;
        _sortDirection = ManageButton("reverse","↑",() =>
        {
            string order = _directoryQuery.Sort;
            FilterDirectory(_directoryQuery with { Sort = order.StartsWith('-') ? order[1..] : "-" + order });
        },"Reverse the current sort");
        sort.AddChild(_levelPicker); sort.AddChild(_sortPicker); sort.AddChild(_sortDirection);
        parent.AddChild(sort);
        var head = Row(6);
        head.AddChild(Text("Room",14,Muted)); head.AddChild(Glyph("layers",17,Blue));
        _directoryStateHeading = Text("State",14,Muted);
        head.AddChild(Text("Name / type",14,Muted)); head.AddChild(Space()); head.AddChild(_directoryStateHeading);
        parent.AddChild(_directoryLabels = Surface(head,"122943",7,3));
        _directoryScroll = new ScrollContainer
        {
            SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            MouseForcePassScrollEvents = false, FollowFocus = true
        };
        parent.AddChild(_directoryScroll);
        _directoryCanvas = new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Pass };
        _directoryScroll.AddChild(_directoryCanvas);
        _directoryScroll.GetVScrollBar().ValueChanged += _ => RecycleDirectoryRows();
        _directoryScroll.Resized += () => Callable.From(() => RecycleDirectoryRows()).CallDeferred();
        _directoryEmpty = Wrap("",15,Muted);
        _directoryEmpty.SizeFlagsVertical = SizeFlags.ExpandFill;
        parent.AddChild(_directoryEmpty);
        _directoryHint = Wrap("",14,Muted);
        parent.AddChild(_directoryHint);
        _manageGo = ManageButton("go-detail","Selected room  ›",() =>
        {
            _manageShowingDetail = true; _manageInspector = false; RefreshManage();
            _manageBack.GrabFocus();
        });
        parent.AddChild(_manageGo);
    }

    private string PrimaryMode() => _managePage switch { "Health" => "Health", "Operations" => "Operations", _ => "Rooms" };
    private string SecondaryMode() => _managePage switch { "Health" => "Tasks", "Operations" => "Staff", _ => "Tenants" };
    private static DirectoryQuery DefaultDirectoryQuery(string mode) => new(Mode:mode, Sort:mode is "Health" or "Tasks" ? "Issues" : "Room");

    private void ResetDirectoryState()
    {
        _directoryOptions = false;
        _directoryState.Clear(); _directoryQuery = new();
        _manageMode = _lastDirectory = "Rooms"; _directoryRestore = 0;
        _manageSearch.Clear(); _directoryScroll.ScrollVertical = 0;
        foreach (var e in _directoryVisible.Values) e.Control.QueueFree();
        _directoryVisible.Clear();
    }

    private void ChooseDirectory(string mode)
    {
        if (_manageMode == mode) return;
        _directoryState[_manageMode] = (_directoryQuery, (float)_directoryScroll.ScrollVertical / DirectoryStride);
        _manageMode = mode;
        if (mode is "Rooms" or "Tenants") _lastDirectory = mode;
        (_directoryQuery,_directoryRestore) = _directoryState.GetValueOrDefault(mode,(DefaultDirectoryQuery(mode),0));
        _manageSearch.Text = _directoryQuery.Search;
        _manageKey = null; _manageTenant = null;
        if (mode is "Tasks" or "Staff" || mode == "Tenants" && _manageRoom is long id && Session.TenantFor(id) == null &&
            Session.OfficeFor(id) == null)
        {
            _manageRoom = null; ClearEntitySelection();
        }
    }

    private void ChangeDirectory(string mode)
    {
        ChooseDirectory(mode);
        _manageSub = _manageReason = "";
        _manageInspector = _manageShowingDetail = false; _viewTask = null;
        RefreshManage();
        if (_manageRoom.HasValue) RevealManageSelection();
    }

    private void FilterDirectory(DirectoryQuery query)
    {
        _directoryQuery = query; _directoryRestore = 0;
        RefreshManage();
    }

    private static void SetDirectoryPicker(OptionButton picker, string[] items, int current)
    {
        if (picker.ItemCount != items.Length || items.Where((title,i) => picker.GetItemText(i) != title).Any())
        {
            picker.Clear();
            foreach (var title in items) picker.AddItem(title);
        }
        picker.Select(Math.Max(0,current));
    }

    private void RefreshDirectory()
    {
        var data = Session.ManagementDirectory(_directoryQuery,DirectoryTenantName);
        _directoryReport = data;
        _officeDirectory = _manageMode == "Tenants" && World.Rooms.Any(r => IsOffice(Catalog.Get(r.DefinitionId)));
        _directoryStateHeading.Text = _officeDirectory ? "Floors / state" : "State";
        var match = data.Rows.FirstOrDefault(r => r.RoomId == _manageRoom);
        // A selected vacant suite keeps its room ID when a new employer signs.
        // Switch to the contract key so the row stays selected and edits track the lease.
        if (match != null && (_manageKey == null ||
            _officeDirectory && _manageTenant == null && match.Model == "Office" && match.TenantId.HasValue))
        {
            _manageKey = match.Key;
            _manageTenant = _manageMode == "Tenants" ? match.TenantId : null;
        }
        _directoryHeading.Text = _managePage switch { "Health" => "HEALTH", "Operations" => "OPERATIONS", _ => _manageMode.ToUpperInvariant() };
        _directoryTotal.Text = $"{data.Rows.Length:N0} of {data.AllCount:N0}";
        _directoryPrimary.Text = _managePage switch { "Operations" => "Businesses", "Health" => "Rooms", _ => "Rooms" };
        _directorySecondary.Text = _managePage switch { "Operations" => "Staff", "Health" => "Active jobs", _ => "Tenants" };
        HighlightSidebarTab(_directoryPrimary,_manageMode == PrimaryMode());
        HighlightSidebarTab(_directorySecondary,_manageMode == SecondaryMode());
        _directoryCategories = data.Categories.Keys.Prepend("").ToArray();
        _directoryStatuses = data.Statuses.Prepend("").ToArray();
        _directoryLevels = World.Floors.Cast<int?>().Append(_directoryQuery.Floor).Distinct().Where(x => x.HasValue)
            .OrderByDescending(x => x).Prepend(null).ToArray();
        SetDirectoryPicker(_categoryPicker,data.Categories.Select(p => $"{p.Key} ({p.Value:N0})").Prepend($"All ({data.AllCount:N0})").ToArray(),
            Array.IndexOf(_directoryCategories,_directoryQuery.Category));
        SetDirectoryPicker(_statePicker,data.Statuses.Prepend("Any state").ToArray(),Array.IndexOf(_directoryStatuses,_directoryQuery.Status));
        SetDirectoryPicker(_levelPicker,_directoryLevels.Select(f => f.HasValue ? "Floor " + FloorName(f.Value) : "All floors").ToArray(),
            Array.IndexOf(_directoryLevels,_directoryQuery.Floor));
        string sort = _directoryQuery.Sort.TrimStart('-');
        SetDirectoryPicker(_sortPicker,DirectorySorts.Select(s => "By " + s.ToLowerInvariant()).ToArray(),Array.IndexOf(DirectorySorts,sort));
        _sortDirection.Text = _directoryQuery.Sort.StartsWith('-') ^ (sort is "Issues" or "Floor") ? "↓" : "↑";
        _directoryEmpty.Visible = data.Rows.Length == 0;
        _directoryScroll.Visible = !_directoryEmpty.Visible;
        _directoryEmpty.Text = _directoryQuery.Search != "" || _directoryQuery.Status != "" || _directoryQuery.Category != "" || _directoryQuery.Floor != null
            ? "No records match. Choose Reset to clear filters." : _manageMode switch
            {
                "Tenants" => "No current household or office contracts. Choose Rooms to find vacant units.",
                "Tasks" => "No unresolved service jobs.",
                "Staff" => "No staffed workplaces yet.",
                "Operations" => "No tower-operated facilities yet.",
                _ => "No rooms yet. Start with a lobby on G in Build."
            };
        _directoryHint.Text = _manageMode switch
        {
            "Tenants" when _officeDirectory => "One row per suite. Both rents are daily.",
            "Tenants" => "One household or company per contract.",
            "Operations" => "Operating state follows hours and access.",
            "Tasks" => "Unresolved jobs only. Select one to inspect.",
            "Staff" => "Assigned staff by workplace. Pay is daily.",
            "Health" => "Room condition and service needs.",
            _ => "One row per room.   !  Needs attention"
        };
        _rowStrideBeforeResize = DirectoryStride;
        _directoryCanvas.CustomMinimumSize = new(0,data.Rows.Length * DirectoryStride);
        if (_directoryRestore >= 0)
        {
            int scroll = Mathf.RoundToInt(_directoryRestore * DirectoryStride); _directoryRestore = -1;
            _directoryScroll.ScrollVertical = scroll;
            if (scroll != 0) Callable.From(() => { if (Managing) _directoryScroll.ScrollVertical = scroll; }).CallDeferred();
        }
        int layout = HashCode.Combine(_interfaceTextSize,_manageListSize,_manageMode,sort,_officeDirectory);
        bool reflow = layout != _listLayoutVersion;
        _listLayoutVersion = layout;
        RecycleDirectoryRows(reflow);
    }

    private void RevealManageSelection()
    {
        int index = Array.FindIndex(_directoryReport.Rows,r => r.Key == _manageKey);
        if (index < 0) return;
        var id = _manageKey;
        Callable.From(() =>
        {
            if (!Managing || id != _manageKey || !_manageDirectory.Visible) return;
            int y = index * DirectoryStride;
            int position = _directoryScroll.ScrollVertical;
            if (y < position || y + DirectoryStride > position + _directoryScroll.Size.Y)
                _directoryScroll.ScrollVertical = Math.Max(0,y - (int)_directoryScroll.Size.Y/2);
            RecycleDirectoryRows();
        }).CallDeferred();
    }

    // Only the visible range plus two rows on each side owns Godot controls.
    private void RecycleDirectoryRows(bool reflow = false)
    {
        if (!Managing || !_manageDirectory.Visible || !DirectoryPage) return;
        int stride = DirectoryStride;
        int first = Math.Max(0,_directoryScroll.ScrollVertical / stride - 2);
        int last = Math.Min(_directoryReport.Rows.Length, first + (int)(_directoryScroll.Size.Y / stride) + 6);
        var keep = new HashSet<string>();
        for (int i = first; i < last; i++)
        {
            var row = _directoryReport.Rows[i]; keep.Add(row.Key);
            bool active = row.Key == _manageKey;
            bool exists = _directoryVisible.TryGetValue(row.Key,out var old);
            bool hadFocus = exists && old.Control.HasFocus();
            var control = old.Control;
            if (!exists || reflow || old.Entry != row || old.Selected != active)
            {
                if (exists) { _directoryCanvas.RemoveChild(control!); control!.QueueFree(); }
                control = DirectoryButton(row,active);
                _directoryVisible[row.Key] = (row,control,active);
                _directoryCanvas.AddChild(control);
                control.SetAnchorsPreset(LayoutPreset.TopWide);
                control.OffsetLeft = 0; control.OffsetRight = -2;
            }
            // A lease or operation row can remain unchanged as people come and go.
            if (_officeDirectory && row.Model == "Office" &&
                control!.GetNodeOrNull<VBoxContainer>("Suite") is { } suite)
                UpdateOfficeRow(control, suite, row);
            else if (Session.OperationFor(row.RoomId) != null)
                DistrictHints.Set(control!, $"{row.Name} · {row.Facility} #{row.RoomId} · {row.State}\n"
                    + RoomNow(Session.PresentationFor(row.RoomId)) + (row.Issue.Length == 0 ? "" : "\n" + row.Issue));
            control!.OffsetTop = i * stride; control.OffsetBottom = (i+1) * stride - 2;
            if (hadFocus && !control.HasFocus() && control.IsVisibleInTree()) control.GrabFocus();
        }
        foreach (var key in _directoryVisible.Keys.Where(k => !keep.Contains(k)).ToArray())
        {
            var b = _directoryVisible[key].Control;
            _directoryVisible.Remove(key);
            _directoryCanvas.RemoveChild(b); b.QueueFree();
        }
    }

    private Button DirectoryButton(DirectoryRow row,bool active)
    {
        var b = ManageButton("","",() => SelectDirectoryRow(row));
        b.CustomMinimumSize = Vector2.Zero;
        var style = SidebarStyle(active ? "153a59" : "0a1a2e",active ? "64dbff" : "243e59",2);
        if (active) style.SetBorderWidthAll(2);
        else { style.BorderWidthTop = style.BorderWidthLeft = style.BorderWidthRight = 0; }
        b.AddThemeStyleboxOverride("normal",style);
        b.GuiInput += input =>
        {
            if (input is not InputEventKey { Pressed: true } key || key.Keycode is not (Key.Down or Key.Up or Key.Home or Key.End)) return;
            int i = Array.FindIndex(_directoryReport.Rows,r => r.Key == row.Key);
            if (i < 0) return;
            i = key.Keycode switch { Key.Home => 0, Key.End => _directoryReport.Rows.Length - 1,
                _ => Math.Clamp(i + (key.Keycode == Key.Down ? 1 : -1),0,_directoryReport.Rows.Length - 1) };
            b.AcceptEvent();
            int y = i * DirectoryStride;
            _directoryScroll.ScrollVertical = (int)Math.Clamp(_directoryScroll.ScrollVertical,
                Math.Clamp(y + DirectoryStride - _directoryScroll.Size.Y, 0, y), y);
            RecycleDirectoryRows();
            if (_directoryVisible.TryGetValue(_directoryReport.Rows[i].Key,out var next)) next.Control.GrabFocus();
        };
        if (_officeDirectory && row.Model == "Office")
        {
            var suite = Column(1);
            suite.Name = "Suite";
            var title = Row(6);
            title.AddChild(Glyph("office", ScaledTextSize(18), "9acbff"));
            var name = Text(row.Name, 15, active ? Accent : Ink);
            name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            title.AddChild(name);
            title.AddChild(Text(OfficeSpan(row.Floor, World.RoomHeight(World.Rooms.First(r => r.Id == row.RoomId))), 14, Accent));
            suite.AddChild(title);
            var rents = Text("", 13, Ink);
            rents.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            suite.AddChild(rents);
            suite.AddChild(Text("", 13, Muted));
            ButtonContent(b,suite,7,5);
            return b;
        }
        var line = Row(7);
        var address = Text(row.Address,14,active ? Accent : Ink);
        address.CustomMinimumSize = new(ScaledTextSize(48),0);
        line.AddChild(address);
        var (icon,tint) = row.Model switch {
            "Office" => ("office","9acbff"), "Home" => ("home","7ce4bc"), "Condo" => ("district","a3aaff"),
            "Hotel" => ("service","d6b3fd"), "Service" => ("wrench","97c4ed"), "Shop" => ("storefront","fca699"),
            "Food" => ("cup","ffd69b"), "Parking" => ("bus","85ddee"), "Utility" => ("bolt",Gold), _ => ("cube",Blue)
        };
        var venue = row.Model == "Leisure" ? Catalog.Get(Session.PresentationFor(row.RoomId).Room.DefinitionId).Leisure : null;
        if (venue != null) (icon, tint) = LeisureMark(venue);
        if (row.Model == "Terminal" && Session.PresentationFor(row.RoomId).Room.DefinitionId == "subway")
            (icon, tint) = ("subway", SubwayColor);
        if (row.Model is "Service" or "PublicService" or "Security" or "Operations" &&
            ServiceCatalog.Find(Session.PresentationFor(row.RoomId).Room.DefinitionId) is { } service)
            (icon, tint) = ServiceMark(service);
        if (row.Model == "Shop" && Catalog.Get(Session.PresentationFor(row.RoomId).Room.DefinitionId).Shop is { } shop)
            line.AddChild(ShopMark(shop.Icon,ScaledTextSize(22)));
        else line.AddChild(Glyph(icon,ScaledTextSize(22),tint));
        var names = Column(0);
        names.SizeFlagsHorizontal = SizeFlags.ExpandFill; names.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var main = Text(row.Name,15,active ? Accent : Ink); main.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        string meta = venue?.Group ?? (row.Name == row.Facility ? row.Category : row.Facility);
        string metric = _directoryQuery.Sort.TrimStart('-') switch
        {
            "Condition" => $" · {row.Condition}%", "Cleanliness" => $" · {row.Cleanliness}%",
            "Satisfaction" => $" · {row.Satisfaction}/100", _ => $" · #{row.RoomId}"
        };
        var sub = Text(meta + metric,14,Muted); sub.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        names.AddChild(main); names.AddChild(sub);
        line.AddChild(names);
        var tone = row.Severity > 0 ? IssueColor(row.Severity) :
            row.State is "Leased" or "Open" or "Occupied" or "Owner occupied" ? new Color(Green) : Muted;
        if (row.Severity > 0) line.AddChild(Heading("!",21));
        else line.AddChild(Glyph("status",11,tone.ToHtml(false)));
        line.AddChild(Text(row.State,14,tone));
        ButtonContent(b,line,7,1);
        return b;
    }
}
