using Godot;
using System.IO;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private Control _decorTabs = null!, _decorOptions = null!, _ordinaryFilters = null!;
    private Button _decorRooms = null!, _decorPieces = null!, _decorStars = null!, _decorUndo = null!, _ordinaryFilterButton = null!;
    private OptionButton _decorGroup = null!;
    private bool _piecesPage;
    private readonly HashSet<string> _decorFavorites = new(StringComparer.Ordinal);
    private string _decorFavoritesPath = "";
    private readonly List<(DecorDesign Item, Label Label)> _decorCosts = [];
    internal string PieceDefinition { get; private set; } = "oak-bench";
    internal long? SelectedPieceId { get; private set; }
    private long? _movingPiece;

    private void LoadDecorFavorites()
    {
        _decorFavoritesPath = Path.Combine(Path.GetDirectoryName(_favoriteHomesPath)!, "decor-favorites.txt");
        _decorFavorites.Clear();
        try
        {
            if (File.Exists(_decorFavoritesPath))
                foreach (var id in File.ReadLines(_decorFavoritesPath))
                    if (DecorCatalog.IsPiece(id) || DecorCatalog.IsRoom(id)) _decorFavorites.Add(id);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning("Unable to read decor favorites. " + e.Message);
        }
    }

    private Control BuildDecorTabs()
    {
        var row = Row(0);
        _decorTabs = row;
        _decorRooms = SidebarTab("Rooms", () => OpenDecorPage(false));
        _decorPieces = SidebarTab("Pieces", () => OpenDecorPage(true));
        foreach (var tab in new[] { _decorRooms, _decorPieces })
        {
            tab.Name = "Decor" + tab.Text;
            tab.CustomMinimumSize = new(0, 40);
            tab.AddThemeFontSizeOverride("font_size", 15);
            row.AddChild(tab);
        }
        row.Visible = false;
        return row;
    }

    private Control BuildDecorFilters()
    {
        var options = Column(5);
        _decorOptions = options;
        var filter = Row(4);
        _decorGroup = new OptionButton { Name = "DecorGroup", FitToLongestItem = false, ClipText = true,
            SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _decorGroup.ItemSelected += _ => { RefreshRoomList(); _sidebarScroll.ScrollVertical = 0; };
        filter.AddChild(_decorGroup);
        _decorStars = Button("", RefreshRoomList, "Show starred designs only");
        _decorStars.Name = "DecorFavorites";
        _decorStars.AccessibilityName = "Favorites only";
        _decorStars.Icon = HudIcon("star", 17, Gold);
        _decorStars.ToggleMode = true;
        _decorStars.FocusMode = FocusModeEnum.All;
        filter.AddChild(_decorStars);
        options.AddChild(filter);
        var actions = Row(4);
        var pick = Button("Inspect", () => SetTool("pick-piece"), "Click a piece to move, configure or remove it.");
        pick.Name = "InspectPiece";
        _decorUndo = Button("Undo", UndoDecor, "Undo the last decoration edit or a paused removal.");
        _decorUndo.Name = "UndoDecor";
        foreach (var button in new[] { pick, _decorUndo })
        {
            button.FocusMode = FocusModeEnum.All;
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            button.AddThemeFontSizeOverride("font_size", 13);
            button.ClipText = true;
            actions.AddChild(button);
        }
        options.AddChild(actions);
        options.Visible = false;
        return options;
    }

    private void SetDecorVisibility(bool active)
    {
        _decorOptions.Visible = _decorTabs.Visible = active;
        _ordinaryFilterButton.Visible = !active;
        _ordinaryFilters.Visible = !active && _ordinaryFilterButton.ButtonPressed;
        if (active) OpenDecorPage(false, true);
    }

    private void OpenDecorPage(bool pieces, bool opening = false)
    {
        if (!opening && pieces == _piecesPage) return;
        if (ActiveTool is "piece" or "pick-piece" or "room") SetTool("select");
        _piecesPage = pieces;
        HighlightSidebarTab(_decorRooms, !pieces);
        HighlightSidebarTab(_decorPieces, pieces);
        _search.PlaceholderText = pieces ? "Piece or mount…" : "Room or feature…";
        _decorStars.SetPressedNoSignal(false);
        _decorGroup.Clear();
        var designs = pieces ? DecorCatalog.Pieces : DecorCatalog.Rooms;
        _decorGroup.AddItem($"All ({designs.Count})");
        foreach (var group in designs.GroupBy(d => d.Group))
        {
            _decorGroup.AddItem($"{group.Key} ({group.Count()})");
            _decorGroup.SetItemMetadata(_decorGroup.ItemCount - 1, group.Key);
        }
        if (!pieces) _decorGroup.AddItem("Original tools (2)");
        _decorGroup.Select(0);
        if (!opening)
        {
            _search.Clear();
            RefreshRoomList();
            _sidebarScroll.ScrollVertical = 0;
        }
    }

    private void RefreshDecorList()
    {
        _hotelSupport.Visible = false;
        _decorCosts.Clear();
        var words = SearchTerms(_search.Text).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        bool Matches(string terms) => words.All(word => SearchTerms(terms).Contains(word, StringComparison.OrdinalIgnoreCase));
        bool classic = !_piecesPage && _decorGroup.Selected == _decorGroup.ItemCount - 1;
        string? group = _decorGroup.Selected > 0 && !classic ? _decorGroup.GetSelectedMetadata().AsString() : null;
        if (!classic)
        {
            var designs = _piecesPage ? DecorCatalog.Pieces : DecorCatalog.Rooms;
            foreach (var design in designs.OrderBy(d => d.Rank))
            {
                if (group != null && design.Group != group || _decorStars.ButtonPressed && !_decorFavorites.Contains(design.Id)) continue;
                string tags = (design.Seats > 0 ? " seats sitting" : "") + (design.Powered ? " power electric" : "") +
                    (design.Group == "Lighting" ? " light" : design.Group == "Plants" ? " greenery" : "");
                if (Matches($"{design.Name} {design.Group} {design.Mount} {design.Description}{tags}"))
                    _roomList.AddChild(DecorCard(design));
            }
        }
        if (!_piecesPage && !_decorStars.ButtonPressed && (classic || words.Length > 0 && group == null))
        {
            foreach (string id in new[] { "atrium", "billboard" })
            {
                var old = Catalog.Get(id);
                if (Matches(old.Name)) _roomList.AddChild(CatalogueCard(old, CatalogueGate(old)));
            }
        }
        string? selected = ActiveTool == "piece" ? PieceDefinition : ActiveTool == "room" ? ActiveDefinition : null;
        if (selected != null && !_roomList.HasNode(selected))
        {
            bool typing = _search.HasFocus();
            SetTool("select");
            if (typing) _search.GrabFocus();
        }
        if (_roomList.GetChildCount() == 0)
        {
            _roomList.AddChild(Wrap("No matching designs.", 14, Muted));
            var reset = Button("Clear filters", () =>
            {
                _decorGroup.Select(0);
                _decorStars.SetPressedNoSignal(false);
                _search.Clear();
                RefreshRoomList();
            });
            reset.FocusMode = FocusModeEnum.All;
            _roomList.AddChild(reset);
        }
        RefreshDecorTools();
    }

    private Button DecorCard(DecorDesign design)
    {
        bool piece = design.Mount != "room";
        var card = Button("", () =>
        {
            if (World.Rank < design.Rank) { SetTool("select"); SetStatus($"Reach rank {design.Rank} to unlock {design.Name}."); return; }
            if (piece) { PieceDefinition = design.Id; _movingPiece = null; SetTool("piece"); }
            else SetTool("room", design.Id);
        }, design.Description.Length == 0 ? $"{design.Name} · Mount on the {design.Mount} in a lobby or Double-height Atrium." : design.Description);
        card.Name = design.Id;
        card.FocusMode = FocusModeEnum.All;
        card.AccessibilityName = design.Name;
        card.ToggleMode = World.Rank >= design.Rank;
        if (card.ToggleMode) card.SetPressedNoSignal(piece ? ActiveTool == "piece" && PieceDefinition == design.Id :
            ActiveTool == "room" && ActiveDefinition == design.Id);
        card.Pressed += card.ReleaseFocus;
        var chosen = Box("173e57", "66d9ff");
        chosen.BorderWidthLeft = 4;
        card.AddThemeStyleboxOverride("pressed", chosen);
        card.AddThemeStyleboxOverride("hover_pressed", chosen);
        var body = Column(4);
        body.MouseFilter = MouseFilterEnum.Ignore;
        card.AddChild(body);
        body.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        body.OffsetLeft = 10;
        body.OffsetRight = -10;
        body.OffsetTop = 9;
        body.MinimumSizeChanged += () => card.CustomMinimumSize = new(0, body.GetCombinedMinimumSize().Y + 18);
        var image = new TextureRect { Name = "Interior", Texture = piece ? DecorArt.Piece(design.Id) : DecorArt.Room(design.Id),
            MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.Nearest,
            CustomMinimumSize = new(0, piece ? 82 : Math.Clamp(202f * design.Height / design.Width, 60, 106)),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered };
        var picture = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        picture.AddThemeStyleboxOverride("panel", SidebarStyle(piece ? "283f54" : "0b1725", "35536d"));
        picture.AddChild(image);
        body.AddChild(picture);
        var title = Row(2);
        title.MouseFilter = MouseFilterEnum.Ignore;
        var name = Heading(design.Name, 22);
        name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.AddChild(name);
        title.AddChild(FavoriteStar(design.Id, design.Name, _decorFavorites, _decorFavoritesPath, _decorStars));
        body.AddChild(title);
        body.AddChild(Wrap($"{design.Width} × {design.Height}  ·  " + (piece ? design.Mount.Capitalize() : design.Group), 14, Accent));
        if (!piece) body.AddChild(Wrap($"{design.Capacity} places  ·  {design.Seats} seated", 14));
        else if (design.Seats > 0 || design.Powered)
            body.AddChild(Wrap(design.Powered ? "Needs power" : design.Seats == 1 ? "1 seat" : $"{design.Seats} seats", 14));
        body.AddChild(Wrap($"Build {ExactMoney(design.CostMinor)}", 15, new Color("a5eac5")));
        body.AddChild(Wrap($"Upkeep {ExactMoney(design.UpkeepMinor)} / day", 13, Muted));
        var state = Wrap("", 14);
        state.Name = "Availability";
        body.AddChild(state);
        _decorCosts.Add((design, state));
        return card;
    }

    private void RefreshDecorTools()
    {
        if (_sidebarCategory != "Decor") return;
        _decorUndo.Disabled = !CanUndoRoom && !Session.CanUndoPiece;
        foreach (var (design, state) in _decorCosts)
        {
            bool locked = World.Rank < design.Rank, affordable = BuildingSession.World.CashMinor >= design.CostMinor;
            state.Text = locked ? $"Requires rank {design.Rank}" :
                $"Rank {design.Rank}  ·  " + (affordable ? "Available" : "Insufficient funds");
            state.AddThemeColorOverride("font_color", locked || !affordable ? new Color("ffcb83") : Accent);
        }
    }
}
