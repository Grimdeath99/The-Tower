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
    private const int DecorPageSize = 6;
    private Control _decorPager = null!;
    private Button _decorPrevious = null!, _decorNext = null!;
    private Label _decorPageNumber = null!;
    private int _decorPage;
    private string? _decorFocus;
    private sealed record DecorBookmark(int Group, int Page, string Query, bool Starred, string? Selected, bool Placing);
    private DecorBookmark? _decorBookmark;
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
                    if (DecorCatalog.IsPiece(id) || DecorCatalog.IsRoom(id) ||
                        Catalog.TryGet(id, out var d) && d?.Local?.Role == "Decor room") _decorFavorites.Add(id);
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
            tab.CustomMinimumSize = new(0, 34);
            tab.AddThemeFontSizeOverride("font_size", 15);
            row.AddChild(tab);
        }
        row.Visible = false;
        return row;
    }

    private static void StyleDecorControl(Button button)
    {
        button.AddThemeStyleboxOverride("normal", SidebarStyle("14263c", "415c79", 2));
        button.AddThemeStyleboxOverride("hover", SidebarStyle("234765", "76cff7", 2));
        button.AddThemeStyleboxOverride("pressed", SidebarStyle("21436a", "76cdfa", 2));
        button.AddThemeStyleboxOverride("disabled", SidebarStyle("101a29", "2b4056", 2));
    }

    private Control BuildDecorFilters()
    {
        var options = Column(5);
        _decorOptions = options;
        var filter = Row(4);
        _decorGroup = new OptionButton { Name = "DecorGroup", FitToLongestItem = false, ClipText = true,
            SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _decorGroup.ItemSelected += _ => ResetDecorFilter();
        filter.AddChild(_decorGroup);
        _decorStars = Button("", ResetDecorFilter, "Show starred designs only");
        _decorStars.CustomMinimumSize = new(0, 32);
        _decorStars.Name = "DecorFavorites";
        _decorStars.AccessibilityName = "Favorites only";
        _decorStars.Icon = HudIcon("star", 17, Gold);
        _decorStars.ToggleMode = true;
        _decorStars.FocusMode = FocusModeEnum.All;
        filter.AddChild(_decorStars);
        options.AddChild(filter);
        _decorPager = Row(2);
        _decorPrevious = Button("‹", () => ChangeDecorPage(-1), "Previous room page");
        _decorNext = Button("›", () => ChangeDecorPage(1), "Next room page");
        foreach (var arrow in new[] { _decorPrevious, _decorNext })
        {
            arrow.FocusMode = FocusModeEnum.All;
            arrow.CustomMinimumSize = new Vector2(24, 31);
            arrow.ClipText = true;
            arrow.AddThemeFontSizeOverride("font_size", 18);
            StyleDecorControl(arrow);
        }
        _decorPrevious.AccessibilityName = "Previous room page";
        _decorNext.AccessibilityName = "Next room page";
        _decorPageNumber = Text("", 13, Accent);
        _decorPageNumber.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _decorPageNumber.HorizontalAlignment = HorizontalAlignment.Center;
        _decorPager.AddChild(_decorPrevious);
        _decorPager.AddChild(_decorPageNumber);
        _decorPager.AddChild(_decorNext);
        var actions = Row(3);
        actions.AddChild(_decorPager);
        var pick = Button("Inspect", () => SetTool(_piecesPage ? "pick-piece" : "select"), "Select a placed room or furnishing.");
        pick.Name = "InspectPiece";
        pick.AccessibilityName = "Inspect";
        _decorUndo = Button("Undo", UndoDecor, "Undo the last decoration edit or a paused removal.");
        _decorUndo.Name = "UndoDecor";
        foreach (var button in new[] { pick, _decorUndo })
        {
            button.FocusMode = FocusModeEnum.All;
            button.CustomMinimumSize = new(0, 32);
            StyleDecorControl(button);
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
        _sidebarPaletteTitle.Visible = !active;
        _sidebarPalette.AddThemeConstantOverride("separation", active ? 5 : 7);
        _ordinaryFilterButton.Visible = !active;
        _ordinaryFilters.Visible = !active && _ordinaryFilterButton.ButtonPressed;
        if (active) OpenDecorPage(false, true);
    }

    private void OpenDecorPage(bool pieces, bool opening = false)
    {
        if (!opening && pieces == _piecesPage) return;
        // A tab switch disarms the tool on the other tab. Keep room browsing local
        // to this menu so a trip into Pieces never changes the tower or a save.
        if (opening) _decorBookmark = null;
        else if (pieces)
            _decorBookmark = new(_decorGroup.Selected, _decorPage, _search.Text, _decorStars.ButtonPressed,
                ActiveTool == "room" ? ActiveDefinition : _decorFocus, ActiveTool == "room");
        if (ActiveTool is "piece" or "pick-piece" or "room") SetTool("select");
        _piecesPage = pieces;
        _decorFocus = null;
        HighlightSidebarTab(_decorRooms, !pieces);
        HighlightSidebarTab(_decorPieces, pieces);
        _search.PlaceholderText = pieces ? "Piece or mount…" : "Room or feature…";
        _decorGroup.Clear();
        var designs = pieces ? DecorCatalog.Pieces : DecorCatalog.Rooms;
        int localCount = pieces ? 0 : LocalRooms.Count(r => r.Role == "Decor room");
        int imports = pieces ? 0 : ImportedRooms.Count(r => r.Role == "Decor room");
        _decorGroup.AddItem($"All ({designs.Count + localCount + imports})");
        foreach (var group in designs.GroupBy(d => d.Group).OrderBy(g => DecorGroupOrder(g.Key)))
        {
            _decorGroup.AddItem(group.Key switch
            {
                "1 Bay" => "1 × 1 Rooms",
                "2 Bays" => "2 × 1 Rooms",
                _ => $"{group.Key} ({group.Count()})"
            });
            _decorGroup.SetItemMetadata(_decorGroup.ItemCount - 1, group.Key);
        }
        if (localCount > 0)
        {
            _decorGroup.AddItem($"Local ({localCount})");
            _decorGroup.SetItemMetadata(_decorGroup.ItemCount - 1, "Local");
        }
        if (imports > 0)
        {
            _decorGroup.AddItem($"Worldwide ({imports})");
            _decorGroup.SetItemMetadata(_decorGroup.ItemCount - 1, "Worldwide");
        }
        if (!pieces) _decorGroup.AddItem("Original tools (2)");
        var restore = pieces ? null : _decorBookmark;
        _decorGroup.Select(restore?.Group ?? 0);
        _decorStars.SetPressedNoSignal(restore?.Starred ?? false);
        _decorPage = restore?.Page ?? 0;
        if (opening) return;
        _search.Text = restore?.Query ?? "";
        RefreshRoomList();
        _sidebarScroll.ScrollVertical = 0;
        if (restore?.Selected is string id && _roomList.GetNodeOrNull<Button>(id) is { } card)
        {
            _decorFocus = id;
            if (restore.Placing && card.ToggleMode) SetTool("room", id);
            card.GrabFocus();
            _ = RevealBuildCard(card);
        }
    }

    private static int DecorGroupOrder(string group) => group switch { "1 Bay" => 0, "2 Bays" => 1, _ => 2 };

    private void ResetDecorFilter()
    {
        _decorPage = 0;
        _decorFocus = null;
        RefreshRoomList();
        _sidebarScroll.ScrollVertical = 0;
    }

    private void ChangeDecorPage(int step)
    {
        _decorPage += step;
        _decorFocus = null;
        RefreshRoomList();
        _sidebarScroll.ScrollVertical = 0;
    }

    // Open the size filter before looking for the card, including a card on page two.
    private void ShowDecorDesign(string id)
    {
        if (id is "atrium" or "billboard")
            _decorGroup.Select(_decorGroup.ItemCount - 1);
        else if (DecorCatalog.IsRoom(id))
        {
            string key = DecorCatalog.Get(id).Group;
            for (int i = 1; i < _decorGroup.ItemCount - 1; i++)
                if (_decorGroup.GetItemMetadata(i).AsString() == key) { _decorGroup.Select(i); break; }
            _decorPage = DecorCatalog.Rooms.Where(d => d.Group == key).TakeWhile(d => d.Id != id).Count() / DecorPageSize;
        }
        else return;
        _decorFocus = id;
        RefreshRoomList();
    }

    private void RefreshDecorList()
    {
        _hotelSupport.Visible = false;
        _decorCosts.Clear();
        var words = SearchTerms(_search.Text).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        bool Matches(string terms) => words.All(word => SearchTerms(terms).Contains(word, StringComparison.OrdinalIgnoreCase));
        bool classic = !_piecesPage && _decorGroup.Selected == _decorGroup.ItemCount - 1;
        string? group = _decorGroup.Selected > 0 && !classic ? _decorGroup.GetSelectedMetadata().AsString() : null;
        var matches = new List<string>();
        if (!classic)
        {
            if (!_piecesPage && group is null or "Local" or "Worldwide")
                foreach (var room in ThemedRooms.Where(r => r.Role == "Decor room" && (group == null || CollectionFor(r) == group)))
                    if ((!_decorStars.ButtonPressed || _decorFavorites.Contains(room.Id)) && Matches(LocalTerms(room)))
                        matches.Add(room.Id);
            var designs = _piecesPage ? DecorCatalog.Pieces.OrderBy(d => d.Rank)
                : DecorCatalog.Rooms.OrderBy(d => DecorGroupOrder(d.Group));
            foreach (var design in designs)
            {
                if (group != null && design.Group != group || _decorStars.ButtonPressed && !_decorFavorites.Contains(design.Id)) continue;
                string tags = (design.Seats > 0 ? " seats sitting" : "") + (design.Powered ? " power electric" : "") +
                    (design.Group == "Lighting" ? " light" : design.Group == "Plants" ? " greenery" : "");
                if (Matches($"{design.Name} {design.Width}x{design.Height} {design.Group} {design.Mount} {design.Description}{tags}"))
                    matches.Add(design.Id);
            }
        }
        if (!_piecesPage && !_decorStars.ButtonPressed && (classic || words.Length > 0 && group == null))
        {
            foreach (string id in new[] { "atrium", "billboard" })
                if (Matches(Catalog.Get(id).Name)) matches.Add(id);
        }
        // Pieces retain their continuous list and eight-item groups.
        int pages = _piecesPage ? 1 : Math.Max(1, (matches.Count + DecorPageSize - 1) / DecorPageSize);
        _decorPage = Math.Clamp(_decorPage, 0, pages - 1);
        _decorPager.Visible = pages > 1;
        _decorPageNumber.Text = $"{_decorPage + 1}/{pages}";
        _decorPrevious.Disabled = _decorPage == 0;
        _decorNext.Disabled = _decorPage == pages - 1;
        foreach (string id in matches.Skip(_decorPage * DecorPageSize).Take(_piecesPage ? matches.Count : DecorPageSize))
        {
            if (id is "atrium" or "billboard" || !_piecesPage && Catalog.Get(id).Local != null)
            {
                var old = Catalog.Get(id);
                _roomList.AddChild(CatalogueCard(old, CatalogueGate(old)));
            }
            else _roomList.AddChild(DecorCard(DecorCatalog.Get(id)));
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
                ResetDecorFilter();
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
            else { _decorFocus = design.Id; SetTool("room", design.Id); }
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
        if (DecorCatalog.IsSmallRoom(design.Id))
        {
            FillSmallDecorCard(card, design);
            return card;
        }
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
        if (!piece) body.AddChild(Wrap(DecorCapacityText(design), 14));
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

    // A compact row keeps a six-room page visible together on the standard HUD.
    // The picture previews the design, the text selects it and the star saves it.
    private void FillSmallDecorCard(Button card, DecorDesign design)
    {
        var row = Row(6);
        row.MouseFilter = MouseFilterEnum.Ignore;
        card.AddChild(row);
        row.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        row.OffsetLeft = 6;
        row.OffsetRight = -4;
        row.OffsetTop = 2;
        row.MinimumSizeChanged += () => card.CustomMinimumSize = new(0, row.GetCombinedMinimumSize().Y + 4);
        var preview = Button("", () => OpenSmallDecorPreview(design), $"Preview {design.Name}, visitors and construction");
        preview.Name = "Preview";
        preview.AccessibilityName = $"Preview {design.Name}";
        preview.CustomMinimumSize = new(46, 54);
        preview.FocusMode = FocusModeEnum.All;
        preview.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        preview.AddThemeStyleboxOverride("normal", SidebarStyle("071421", "36546e", 2));
        preview.AddThemeStyleboxOverride("hover", SidebarStyle("15384e", "67dafa", 2));
        var image = new TextureRect { Name = "Interior", Texture = DecorArt.Room(design.Id),
            MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.Nearest,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered };
        preview.AddChild(image);
        image.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        image.OffsetLeft = image.OffsetTop = 3;
        image.OffsetRight = image.OffsetBottom = -3;
        row.AddChild(preview);
        var body = Column(0);
        body.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        body.MouseFilter = MouseFilterEnum.Ignore;
        row.AddChild(body);
        var title = Row(1);
        title.MouseFilter = MouseFilterEnum.Ignore;
        body.AddChild(title);
        var name = Heading(design.Name, 18);
        name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.AddChild(name);
        var star = FavoriteStar(design.Id, design.Name, _decorFavorites, _decorFavoritesPath, _decorStars);
        foreach (var style in new[] { "normal", "pressed", "hover", "hover_pressed" })
            star.AddThemeStyleboxOverride(style, new StyleBoxEmpty());
        title.AddChild(star);
        var state = Wrap("", 13);
        state.Name = "Availability";
        body.AddChild(state);
        body.AddChild(Wrap(DecorCapacityText(design), 13));
        body.AddChild(Wrap($"Build {ExactMoney(design.CostMinor)}  ·  {ExactMoney(design.UpkeepMinor)}/day", 13, new Color("a5eac5")));
        _decorCosts.Add((design, state));
    }

    private void RefreshDecorTools()
    {
        if (_sidebarCategory != "Decor") return;
        _decorUndo.Disabled = !CanUndoRoom && !Session.CanUndoPiece;
        foreach (var (design, state) in _decorCosts)
        {
            bool locked = World.Rank < design.Rank, affordable = BuildingSession.World.CashMinor >= design.CostMinor;
            if (DecorCatalog.IsSmallRoom(design.Id))
                state.Text = $"{design.Width} × 1  ·  Rank {design.Rank}" + (locked ? "  Locked" : !affordable ? "  Low funds" : "");
            else state.Text = locked ? $"Requires rank {design.Rank}" :
                $"Rank {design.Rank}  ·  " + (affordable ? "Available" : "Insufficient funds");
            state.AddThemeColorOverride("font_color", locked || !affordable ? new Color("ffcb83") : Accent);
        }
    }
}
