using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private ConfirmationDialog _demolitionConfirm = null!;
    private Button _leisureUndo = null!;
    private Label _removalTitle = null!, _removalDetail = null!, _removalCash = null!, _removalNote = null!;
    private ScrollContainer _removalScroll = null!;
    private (GameSession Session, RoomDemolitionQuote Offer)? _pendingDemolition;

    // Always reachable, including while browsing the long room and transport palettes.
    private void BuildDemolitionButton(Container bar)
    {
        _leisureUndo = Button("Undo room removal", UndoLeisure,
            "Restore the room, requests and ledger before changing the tower or restarting time.");
        _leisureUndo.Name = "UndoLeisure";
        _leisureUndo.FocusMode = FocusModeEnum.All;
        _leisureUndo.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _leisureUndo.Visible = false;
        bar.AddChild(_leisureUndo);
        AddTool(bar, "demolish", "Demolish", "Remove transport or a room. Shift-click targets the room behind transport.");
        var tool = _toolButtons["demolish"];
        tool.Name = "DemolishRoom";
        tool.Icon = DemolitionArt.Hammer();
        tool.Alignment = HorizontalAlignment.Center;
        tool.CustomMinimumSize = new Vector2(0, 58);
        tool.AddThemeFontSizeOverride("font_size", 18);
        tool.AddThemeConstantOverride("h_separation", 13);
        tool.AddThemeColorOverride("font_color", new Color("ffce91"));
        tool.AddThemeColorOverride("font_pressed_color", new Color("fff3db"));
        tool.AddThemeColorOverride("font_hover_pressed_color", new Color("fff3db"));
        tool.AddThemeStyleboxOverride("normal", Box("22293a", "775841"));
        tool.AddThemeStyleboxOverride("hover", Box("44333a", "e4a654"));
        var active = Box("623c27", "ffca78");
        active.BorderWidthLeft = 5;
        tool.AddThemeStyleboxOverride("pressed", active);
        tool.AddThemeStyleboxOverride("hover_pressed", active);
    }

    private void BuildDemolitionDialog()
    {
        _demolitionConfirm = new ConfirmationDialog { Name = "ConfirmDemolition", Title = "Room demolition",
            MinSize = new Vector2I(500, 220), Size = new Vector2I(546, 248), Exclusive = true, OkButtonText = "Demolish room" };
        // Constrain wrapped labels before Godot measures the native dialog's minimum size.
        // Leave the two confirmation buttons outside the scrolling content.
        var scroll = _removalScroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
        var body = Column(12);
        body.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(body);
        var title = new HBoxContainer();
        title.AddThemeConstantOverride("separation", 10);
        title.AddChild(new TextureRect { Texture = DemolitionArt.Hammer(), SizeFlagsVertical = SizeFlags.ShrinkCenter });
        _removalTitle = Heading("", 30);
        _removalTitle.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _removalTitle.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.AddChild(_removalTitle);
        body.AddChild(title);
        _removalDetail = Wrap("", 17, Ink);
        _removalCash = Wrap("", 17, new Color("9cebc2"));
        body.AddChild(_removalDetail);
        body.AddChild(_removalCash);
        body.AddChild(_removalNote = Wrap("", 15, Muted));
        _demolitionConfirm.AddChild(scroll);
        AddChild(_demolitionConfirm);
        _managementWindows.Add(_demolitionConfirm);
        var confirm = _demolitionConfirm.GetOkButton();
        confirm.AddThemeStyleboxOverride("normal", Box("583527", "eeab61"));
        confirm.AddThemeStyleboxOverride("hover", Box("78472a", "ffca78"));
        confirm.AddThemeColorOverride("font_color", new Color("ffe6bc"));
        _demolitionConfirm.Canceled += ClearRemoval;
        _demolitionConfirm.Confirmed += () =>
        {
            var room = _pendingDemolition;
            var transport = _pendingTransportDemolition;
            ClearRemoval();
            if (IsPlanning) return;
            if (transport is { } t && t.Session == Session) CommitTransportDemolition(t.Offer);
            else if (room is { } r && r.Session == Session) CommitDemolition(r.Offer);
        };

        void ClearRemoval()
        {
            _pendingDemolition = null;
            _pendingTransportDemolition = null;
        }
    }

    internal void RequestDemolition(long id)
    {
        if (BlocksWorldInput) return;
        if (IsPlanning) { SetStatus("Build or discard the blueprint before demolishing a room."); return; }
        var offer = Session.QuoteDemolition(id);
        if (!offer.Check.Success) { SetStatus($"Blocked   ·   {offer.Name} #{id}    {offer.Check.Message}"); return; }
        var office = Session.OfficeFor(id);
        if (!offer.NeedsConfirmation && office == null) { CommitDemolition(offer); return; }

        _statusPanel.Hide();
        _pendingTransportDemolition = null;
        _pendingDemolition = (Session, offer);
        _removalTitle.Text = $"Remove {offer.Name} #{id}?";
        _removalDetail.Text = World.Rooms.FirstOrDefault(r => r.Id == id && r.DefinitionId == "subway") is { } station
            ? $"The entire {SubwaySize(station)} station will be removed. {offer.Detail}" : offer.Detail;
        if (office != null)
        {
            var room = World.Rooms.First(r => r.Id == id);
            var d = OfficeCatalog.Find(room.DefinitionId)!;
            string effect = Session.TenantFor(id) != null
                ? $"{office.Company}  ·  {ExactMoney(office.SignedMinor)} / day  ·  {office.OnSite} on site. "
                : "This office has no tenant. ";
            _removalDetail.Text = $"{d.Width} × {d.Height} suite on {OfficeSpan(room.Floor,d.Height)}  ·  " +
                effect + offer.Detail + "\n" +
                (SimulationPaused ? "Undo is available until your next change or clock tick." : "Pause before removing to enable undo.");
        }
        else if (Session.OfficeCompany(id) is { Length: > 0 } employer)
            _removalDetail.Text = employer + "  ·  " + _removalDetail.Text;
        _removalCash.Text = offer.DepartureMinor == 0
            ? $"Net cash from salvage   +{ExactMoney(offer.NetMinor)}"
            : $"Salvage   +{ExactMoney(offer.SalvageMinor)}    {(office == null ? "Parking" : "Final rent")}   +{ExactMoney(offer.DepartureMinor)}\nNet cash   +{ExactMoney(offer.NetMinor)}";
        _removalNote.Text = "The floor stays. You can build here again.";
        ShowDemolitionDialog("Room demolition", "Demolish room");
    }

    private void ShowDemolitionDialog(string title, string action)
    {
        _demolitionConfirm.Title = title;
        _demolitionConfirm.OkButtonText = action;
        _removalScroll.ScrollVertical = 0;
        _demolitionConfirm.PopupCentered();
        _demolitionConfirm.GetCancelButton().GrabFocus();
    }

    private void CommitDemolition(RoomDemolitionQuote offer)
    {
        var host = World.Rooms.FirstOrDefault(r => r.Id == offer.RoomId);
        bool venue = host != null && (host.DefinitionId == "subway" || IsLeisure(Catalog.Get(host.DefinitionId))
            || ServiceCatalog.IsRoom(host.DefinitionId) || OfficeCatalog.IsRoom(host.DefinitionId)
            || UtilityCatalog.IsRoom(host.DefinitionId));
        bool remember = SimulationPaused && host != null &&
            (venue || DecorCatalog.IsRoom(host.DefinitionId) || Session.PiecesFor(host.Id).Any());
        var before = remember ? Session.Serialize() : null;
        var result = EditSession().DemolishRoom(offer.RoomId, offer);
        if (result.Success)
        {
            _removedRoom = before == null ? null : (Session, Session.Tick, offer.RoomId, before, Session.Serialize(), venue, "removal");
            if (SelectedId == offer.RoomId) ClearEntitySelection();
            if (_facilityRoomId == offer.RoomId) _facilityRoomId = null;
            if (Managing) RefreshManage();
            _finderPanel.Hide();
            Clear(_matches);
            PlayCue(330);
        }
        Refresh();
        SetStatus(result.Success
            ? $"Removed {offer.Name} #{offer.RoomId}   ·   +{ExactMoney(-result.CostMinor)}   ·   {(host != null && World.RoomHeight(host) > 1 ? "Floors" : "Floor")} preserved"
            : "No change   ·   " + result.Message);
    }
}
