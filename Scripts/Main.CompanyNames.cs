using Godot;
using System.Text;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private ConfirmationDialog? _companyNamesDialog;
    private Button _browseCompanyNames = null!;

    // A picker lives for a single visit. The choices, style and shuffle cursor
    // are UI state. Only applying a name or a future naming region issues a command.
    private void OpenCompanyNames(long roomId = 0)
    {
        if (_companyNamesDialog?.Visible == true) return;
        var game = Session;
        var rooms = World.Rooms.Where(r => IsOffice(Catalog.Get(r.DefinitionId))).ToDictionary(r => r.Id);
        var contracts = game.Tenants.Where(t => t.Kind == "Office" && t.CompanyId > 0 &&
            t.Status is TenancyStatus.Active or TenancyStatus.Notice && rooms.ContainsKey(t.RoomId))
            .OrderBy(t => rooms[t.RoomId].Floor).ThenBy(t => rooms[t.RoomId].X).ToArray();
        var types = OfficeCatalog.Rooms.Select(d => d.Id).Prepend("office")
            .Concat(ThemedRooms.Where(r => r.Role == "Office").Select(r => r.Id)).ToArray();
        var sites = _locations.Locations.Where(l => l.Id != "civic-center").ToArray();
        string SiteName(string id) => sites.FirstOrDefault(l => l.Id == id)?.Name ?? "Global";
        var dialog = new ConfirmationDialog
        {
            Name = "CompanyNames", Title = "Company names", Size = new(884, 604), MinSize = new(700, 420),
            Borderless = true, Exclusive = true, DialogHideOnOk = false, OkButtonText = "Apply name", Visible = false
        };
        var veil = new ColorRect { Color = new Color("041122aa") };
        AddChild(veil);
        veil.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
        var body = Column(10);
        body.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(body);
        dialog.AddChild(scroll);

        Button ActionButton(string name, string label, string hint)
        {
            var b = new Button { Name = name, Text = label, FocusMode = FocusModeEnum.All,
                MouseDefaultCursorShape = CursorShape.PointingHand, CustomMinimumSize = new(0,38) };
            DistrictHints.Set(b,hint);
            return b;
        }
        OptionButton Selector(string key)
            => new() { Name = key, FitToLongestItem = false, ClipText = true,
                SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new(0,38) };
        var header = Row(13);
        header.AddChild(Glyph("office",42,Blue));
        var heading = Column(1);
        heading.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        heading.AddChild(Heading("Company names",32));
        var current = Wrap("",16,Accent);
        heading.AddChild(current);
        header.AddChild(heading);
        var interior = new TextureRect { Name = "Interior", TextureFilter = TextureFilterEnum.Nearest,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            CustomMinimumSize = new(244,64) };
        header.AddChild(interior);
        body.AddChild(Surface(header,"112c45",12,8));

        var tenants = Selector("Tenant");
        tenants.AddItem("Browse without a tenant");
        foreach (var t in contracts)
        {
            var room = rooms[t.RoomId];
            var floors = OfficeSpan(room.Floor,Catalog.Get(room.DefinitionId).Height);
            tenants.AddItem($"{floors}   ·   {game.CompanyName(t.CompanyId)}");
        }
        var office = Selector("OfficeType");
        foreach (string id in types) office.AddItem(Catalog.Get(id).Name);
        var site = Selector("Location");
        site.AddItem("Global");
        foreach (var place in sites) site.AddItem(place.Name);
        site.Select(Array.FindIndex(sites, l => l.Id == game.CompanySite) + 1);
        string Region() => site.Selected == 0 ? "" : sites[site.Selected - 1].Id;
        string Industry() => types[office.Selected];
        TenantContract? Target() => tenants.Selected <= 0 ? null : contracts[tenants.Selected - 1];
        var targetLine = Row(9);
        targetLine.AddChild(Text("Tenant",15,Muted));
        tenants.SizeFlagsStretchRatio = 1.65f;
        targetLine.AddChild(tenants);
        targetLine.AddChild(Text("Office type",15,Muted));
        targetLine.AddChild(office);
        body.AddChild(targetLine);

        var placeLine = Row(9);
        placeLine.AddChild(Text("Location",15,Muted));
        placeLine.AddChild(site);
        var future = ActionButton("UseSite","Use for new tenants",
            "Set the naming pool for future companies. Existing companies and the tower location stay the same.");
        placeLine.AddChild(future);
        var regionNote = Wrap("",14,Muted);
        regionNote.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        placeLine.AddChild(regionNote);
        body.AddChild(placeLine);

        var style = "auto";
        int salt = 0;
        var styleRow = Row(4);
        var tabs = new Dictionary<string,Button>();
        foreach (string title in new[]{"Auto","Modern","Classic","Local"})
        {
            var key = title.ToLowerInvariant();
            var tab = SidebarTab(title, () => style = key);
            tab.CustomMinimumSize = new(0, 38);
            tab.Name = title;
            tabs.Add(key,tab);
            styleRow.AddChild(tab);
        }
        var shuffle = ActionButton("Shuffle","Shuffle",
            "Show six new options. Suggestions stay available until used.");
        shuffle.CustomMinimumSize = new(136,38);
        styleRow.AddChild(shuffle);
        body.AddChild(styleRow);
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 6);
        body.AddChild(grid);
        var choices = new List<Button>();
        var draft = new LineEdit { Name = "NewName", PlaceholderText = "Choose a suggestion or type an original name",
            CustomMinimumSize = new(0,42), SizeFlagsHorizontal = SizeFlags.ExpandFill, ClearButtonEnabled = true };
        for (int i = 0; i < 6; i++)
        {
            var option = ActionButton("Suggestion"+i,"","Use this suggestion in the name field.");
            option.CustomMinimumSize = new(0,48);
            option.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            option.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            option.TextOverrunBehavior = TextServer.OverrunBehavior.NoTrimming;
            choices.Add(option);
            grid.AddChild(option);
        }
        var editLine = Row(9);
        editLine.AddChild(draft);
        var count = Text("",14,Muted);
        editLine.AddChild(count);
        var copy = ActionButton("Copy","Copy","Copy the name field to the clipboard.");
        copy.CustomMinimumSize = new(94,40);
        editLine.AddChild(copy);
        var editor = Column(7);
        editor.AddChild(editLine);
        var message = Wrap("",15,Muted);
        message.Name = "Feedback";
        editor.AddChild(message);
        body.AddChild(Surface(editor,"0b1a2e",10,9));
        var foot = Row(8);
        foot.AddChild(Glyph("pause",15,Blue));
        foot.AddChild(Text("Clock paused",14,Muted));
        foot.AddChild(Space());
        foot.AddChild(Text("Lease terms and employees stay the same.",14,Muted));
        body.AddChild(foot);
        var apply = dialog.GetOkButton();
        apply.CustomMinimumSize = new(170,41);
        apply.AddThemeStyleboxOverride("normal",Box("1e527d","66d9ff",2));
        dialog.GetCancelButton().CustomMinimumSize = new(130,41);
        shuffle.Pressed += () => { salt++; ShowSuggestions(); };
        copy.Pressed += CopyName;
        future.Pressed += SaveRegion;
        foreach (var tab in tabs.Values) tab.Pressed += ShowSuggestions;
        foreach (var option in choices) option.Pressed += () =>
        {
            draft.Text = option.Text;
            draft.CaretColumn = draft.Text.EnumerateRunes().Count();
            CheckDraft();
        };
        dialog.RegisterTextEnter(draft);
        draft.TextChanged += _ => CheckDraft();
        tenants.ItemSelected += _ => SelectTenant();
        office.ItemSelected += _ =>
        {
            if (Target() is { } t && rooms[t.RoomId].DefinitionId != Industry())
            {
                tenants.Select(0);
                draft.Clear();
            }
            ShowSuggestions();
        };
        site.ItemSelected += _ => ShowSuggestions();
        dialog.Confirmed += Submit;
        dialog.VisibilityChanged += () =>
        {
            if (dialog.Visible) return;
            veil.QueueFree();
            dialog.QueueFree();
            if (_companyNamesDialog == dialog) _companyNamesDialog = null;
        };
        dialog.TreeExited += () => _managementWindows.Remove(dialog);
        _managementWindows.Add(dialog);
        _companyNamesDialog = dialog;
        AddChild(dialog);
        var initial = rooms.GetValueOrDefault(roomId)?.DefinitionId ?? ActiveDefinition;
        office.Select(types.Contains(initial) ? Array.IndexOf(types,initial) : 1);
        tenants.Select(Array.FindIndex(contracts, t => t.RoomId == roomId) + 1);
        SelectTenant();
        dialog.PopupCentered();
        tenants.GrabFocus();

        void SelectTenant()
        {
            if (Target() is { } t) office.Select(Array.IndexOf(types,rooms[t.RoomId].DefinitionId));
            draft.Text = Target() is { } tenant ? game.CompanyName(tenant.CompanyId) : "";
            ShowSuggestions();
        }

        void ShowSuggestions()
        {
            current.Text = Target() is { } t ? $"Company #{t.CompanyId}   ·   {game.CompanyName(t.CompanyId)}" :
                "Browse ideas   ·   No company selected";
            DistrictHints.Set(tenants,current.Text);
            interior.Texture = PropertyPhoto(Industry());
            bool global = Region().Length == 0;
            if (global && style == "local") style = "auto";
            tabs["local"].Disabled = global;
            DistrictHints.Set(tabs["local"], global ? "Choose a location to use Local." : $"Names inspired by {SiteName(Region())}.");
            foreach (var (key,tab) in tabs) HighlightSidebarTab(tab,style==key);
            future.Disabled = Region() == game.CompanySite;
            regionNote.Text = $"New tenants   ·   {SiteName(game.CompanySite)}";
            var names = game.SuggestCompanyNames(Industry(),Region(),style,salt);
            for (int i = 0; i < choices.Count; i++)
            {
                choices[i].Text = i < names.Length ? names[i] : "";
                choices[i].Disabled = choices[i].Text.Length == 0;
            }
            CheckDraft();
        }

        void SaveRegion()
        {
            if (Session != game) return;
            var result = EditSession().SetCompanySite(Region());
            if (result.Success) ShowSuggestions();
            Feedback(result.Message,!result.Success);
        }

        void Feedback(string text, bool error = false)
        {
            message.Text = text;
            message.AddThemeColorOverride("font_color", error ? new Color("ffac98") : Accent);
        }

        void CheckDraft()
        {
            var target = Target();
            var text = draft.Text;
            var clean = CompanyNames.Clean(text);
            count.Text = $"{clean.EnumerateRunes().Count()} / {CompanyNames.Limit}";
            bool empty = clean.Length == 0;
            string error = game.CompanyNameError(text,target?.CompanyId ?? 0);
            bool unchanged = target != null && clean == game.CompanyName(target.CompanyId);
            copy.Disabled = empty;
            apply.Disabled = target == null || error.Length > 0 || unchanged;
            foreach (var button in choices)
            {
                bool selected = !empty && button.Text == clean;
                button.AddThemeStyleboxOverride("normal", selected ? _tabSelected : _tabNormal);
                button.AddThemeColorOverride("font_color", selected ? Accent : Ink);
            }
            if (error.Length > 0 && !empty) Feedback(error,true);
            else if (target == null) Feedback("Select a leased office to apply a name. You can copy ideas at any time.");
            else if (empty || unchanged) Feedback("Choose a suggestion or enter an original name of up to 40 characters.");
            else Feedback($"Only {game.CompanyName(target.CompanyId)} will be renamed.");
        }

        void CopyName()
        {
            DisplayServer.ClipboardSet(CompanyNames.Clean(draft.Text));
            Feedback("Copied the name to the clipboard.");
        }

        void Submit()
        {
            if (apply.Disabled || Target() is not { } target) return;
            if (Session != game || rooms[target.RoomId].DefinitionId != Industry() ||
                game.TenantFor(target.RoomId)?.CompanyId != target.CompanyId)
            {
                Feedback("The tenant changed. Close this window and select the current company.",true);
                apply.Disabled = true;
                return;
            }
            var result = EditSession().RenameCompany(target.RoomId,target.CompanyId,draft.Text);
            if (!result.Success) { Feedback(result.Message,true); return; }
            dialog.Hide();
            ApplyOperation(result);
            if (Managing) RefreshManage();
            if (_finderPanel.Visible || _roomFinder.HasFocus()) UpdateSearch(_roomFinder.Text);
        }
    }
}
