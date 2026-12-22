using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private VBoxContainer _pieceTools = null!;
    private Label _pieceName = null!, _pieceSummary = null!;
    private Button _pieceArrow = null!, _pieceDirectory = null!, _pieceNext = null!, _pieceRemove = null!;
    private OptionButton _pieceTarget = null!;
    private long? _signShowing;
    private int _signRoomCount;
    private ConfirmationDialog _pieceConfirm = null!;
    private (GameSession Session, DecorPiece Piece)? _removingPiece;

    internal (CommandResult Check, DecorPiece? Piece) PiecePreview(int x, int floor) =>
        Session.PreviewPiece(PieceDefinition, x, floor, _movingPiece);

    private IEnumerable<DecorPiece> PiecesAt(int x, int floor)
    {
        if (RoomAt(x, floor) is not { } host) yield break;
        foreach (var piece in Session.PiecesFor(host.Id).OrderByDescending(p => p.Id))
        {
            var d = DecorCatalog.Get(piece.DefinitionId);
            if (x >= piece.X && x < piece.X + d.Width && floor >= piece.Floor && floor < piece.Floor + d.Height)
                yield return piece;
        }
    }

    private IEnumerable<DecorPiece> LayersOf(DecorPiece p)
    {
        var d = DecorCatalog.Get(p.DefinitionId);
        return Session.PiecesFor(p.HostId).Where(other =>
            p.X < other.X + DecorCatalog.Get(other.DefinitionId).Width && other.X < p.X + d.Width &&
            p.Floor < other.Floor + DecorCatalog.Get(other.DefinitionId).Height && other.Floor < p.Floor + d.Height);
    }

    private bool PickDecorPiece(int x, int floor)
    {
        var stack = PiecesAt(x, floor).ToArray();
        if (stack.Length == 0)
        {
            if (ActiveTool != "pick-piece") return false;
            SetStatus("No decorations here. Select a furnished bay or press Escape.");
            return true;
        }
        int index = (Array.FindIndex(stack, p => p.Id == SelectedPieceId) + 1) % stack.Length;
        SelectDecorPiece(stack[index]);
        return true;
    }

    private void SelectDecorPiece(DecorPiece p)
    {
        ClearEntitySelection();
        SelectedId = p.HostId;
        SelectedPieceId = p.Id;
        _propertyScroll.ScrollVertical = 0;
        Refresh();
    }

    private void PlaceDecorPiece(int x, int floor)
    {
        var preview = PiecePreview(x, floor);
        if (!preview.Check.Success) { SetStatus(preview.Check.Message); return; }
        var result = _movingPiece is long move ? EditSession().MovePiece(move, x, floor) : EditSession().BuildPiece(PieceDefinition, x, floor);
        if (result.Success)
        {
            _removedRoom = null;
            if (_movingPiece != null) SetTool("select");
            if (Session.PieceFor(preview.Piece!.Id) is { } p) SelectDecorPiece(p);
            PlayCue(660);
        }
        SetStatus(result.Message);
    }

    private Control BuildPieceInspector()
    {
        var tools = _pieceTools = Column(5);
        tools.Visible = false;
        tools.AddChild(_pieceName = Heading("", 24));
        _pieceName.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        tools.AddChild(_pieceSummary = Wrap("", 14, Muted));
        var row = Row(4);
        tools.AddChild(row);
        Button ActionButton(string text, Action<DecorPiece> action)
        {
            var button = Button(text, () =>
            {
                if (SelectedPieceId is long id && Session.PieceFor(id) is { } selected) action(selected);
            });
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            button.FocusMode = FocusModeEnum.All;
            button.AddThemeFontSizeOverride("font_size", 14);
            return button;
        }
        row.AddChild(ActionButton("Move", piece =>
        {
            PieceDefinition = piece.DefinitionId;
            _movingPiece = piece.Id;
            SetTool("piece");
        }));
        _pieceNext = ActionButton("Next layer", piece =>
        {
            var layers = LayersOf(piece).OrderBy(p => p.Id).ToArray();
            SelectDecorPiece(layers[(Array.IndexOf(layers, piece) + 1) % layers.Length]);
        });
        row.AddChild(_pieceNext);
        _pieceRemove = ActionButton("Remove", piece =>
        {
            _removingPiece = (Session, piece);
            _pieceConfirm.DialogText = $"Remove {DecorCatalog.Get(piece.DefinitionId).Name}?\nSalvage refund  +{ExactMoney(Session.PieceRefund(piece))}\nThe host room stays in place.";
            _pieceConfirm.PopupCentered();
        });
        row.AddChild(_pieceRemove);
        _pieceArrow = ActionButton("Flip direction", piece =>
            EditArrow(piece, !piece.Left, piece.TargetId));
        tools.AddChild(_pieceArrow);
        _pieceTarget = new OptionButton { FitToLongestItem = false, ClipText = true };
        _pieceTarget.ItemSelected += index =>
        {
            if (SelectedPieceId is long id && Session.PieceFor(id) is { } sign)
                EditArrow(sign, sign.Left, index == 0 ? null : _pieceTarget.GetItemMetadata((int)index).AsInt64());
        };
        tools.AddChild(_pieceTarget);
        _pieceDirectory = ActionButton("Find a room or floor", piece =>
        {
            _roomFinder.Text = FloorName(piece.Floor);
            _roomFinder.GrabFocus();
            _roomFinder.SelectAll();
            UpdateSearch(_roomFinder.Text);
        });
        tools.AddChild(_pieceDirectory);
        var parent = Button("Inspect host room", () => { SelectedPieceId = null; SetTool("select"); Refresh(); });
        parent.FocusMode = FocusModeEnum.All;
        tools.AddChild(parent);
        PropertyLine(tools);
        _pieceConfirm = new ConfirmationDialog { Title = "Remove decoration", OkButtonText = "Remove",
            Exclusive = true, MinSize = new(420, 170) };
        _pieceConfirm.Confirmed += () =>
        {
            if (_removingPiece is not { } pending || pending.Session.RuntimeIdentity != Session.RuntimeIdentity ||
                Session.PieceFor(pending.Piece.Id) != pending.Piece) return;
            var result = EditSession().RemovePiece(pending.Piece.Id);
            if (result.Success) { SelectedPieceId = null; _removedRoom = null; SetTool("select"); }
            _removingPiece = null;
            Refresh();
            SetStatus(result.Message);
        };
        _pieceConfirm.Canceled += () => _removingPiece = null;
        AddChild(_pieceConfirm);
        return tools;
    }

    private void EditArrow(DecorPiece p, bool left, long? target)
    {
        var result = EditSession().ConfigureSign(p.Id, left, target);
        if (result.Success) _removedRoom = null;
        Refresh();
        SetStatus(result.Message);
    }

    private void RefreshPieceInspector(RoomInstance? room)
    {
        var p = SelectedPieceId.HasValue ? Session.PieceFor(SelectedPieceId.Value) : null;
        _pieceTools.Visible = p != null && p.HostId == room?.Id;
        if (p == null || room == null || p.HostId != room.Id) { SelectedPieceId = null; _signShowing = null; return; }
        var d = DecorCatalog.Get(p.DefinitionId);
        _pieceName.Text = d.Name;
        var seats = d.Seats == 0 ? null : Session.DecorUseFor(p.HostId, p.Id);
        var status = d.Powered ? (Session.PiecePowered(p) ? "  ·  Powered" : "  ·  Power off") :
            seats != null ? $"  ·  {seats.Seated}/{d.Seats} seated" : "";
        _pieceSummary.Text = $"{Catalog.Get(room.DefinitionId).Name} #{room.Id}  ·  {FloorName(p.Floor)}  ·  Bay {p.X + 1}\n" +
            $"{d.Mount.Capitalize()}  ·  {ExactMoney(d.UpkeepMinor)} / day{status}";
        _pieceNext.Visible = LayersOf(p).Skip(1).Any();
        _pieceDirectory.Visible = d.Id == "tower-directory";
        _pieceTarget.Visible = _pieceArrow.Visible = d.Id == "direction-arrow";
        if (!_pieceTarget.Visible) return;
        _pieceArrow.Text = p.Left ? "Point right" : "Point left";
        if (_signShowing != p.Id || _signRoomCount != World.Rooms.Count)
        {
            _signShowing = p.Id;
            _signRoomCount = World.Rooms.Count;
            _pieceTarget.Clear();
            _pieceTarget.AddItem("Unlinked");
            foreach (var target in World.Rooms.Where(r => r.Id != p.HostId).OrderBy(r => r.Floor).ThenBy(r => r.X))
            {
                _pieceTarget.AddItem($"{FloorName(target.Floor)}  ·  {Catalog.Get(target.DefinitionId).Name} #{target.Id}");
                _pieceTarget.SetItemMetadata(_pieceTarget.ItemCount - 1, target.Id);
            }
        }
        _pieceTarget.Select(0);
        if (p.TargetId is long dest)
            for (int i = 1; i < _pieceTarget.ItemCount; i++)
                if (_pieceTarget.GetItemMetadata(i).AsInt64() == dest) { _pieceTarget.Select(i); break; }
    }

    // Only the unmodified post-removal tower can be restored. Never rewind intervening
    // transactions, a changed placement, another district or even one simulation tick.
    private (GameSession Owner, long Tick, long? Room, string Before, string After, bool Venue, string Change)? _removedRoom;
    private bool CanUndoRoom => _removedRoom is { } saved && saved.Owner == Session && saved.Tick == Session.Tick;
    private bool RestoreRemovedRoom()
    {
        if (CanUndoRoom && _removedRoom is { } saved && saved.After == Session.Serialize())
        {
            ReplaceEditedSession(GameSession.Deserialize(Catalog, _rules, _locations, saved.Before));
            _removedRoom = null;
            ClearEntitySelection();
            SelectedId = saved.Room;
            Refresh();
            if (Managing) ManageWorldRoom(saved.Room);
            SetStatus(saved.Change != "removal" ? "Utility " + saved.Change + " undone. Funds restored." :
                saved.Venue ? "Room, requests and funds restored." : "Room, furnishings and funds restored.");
            return true;
        }
        _removedRoom = null;
        return false;
    }

    private void UndoLeisure()
    {
        if (!SimulationPaused || IsPlanning || _removedRoom is not { Venue: true }) return;
        SetTool("select");
        if (RestoreRemovedRoom()) return;
        Refresh();
        SetStatus("The tower has changed. Later edits were kept.");
    }

    private void UndoDecor()
    {
        SetTool("select");
        if (RestoreRemovedRoom()) return;
        var result = EditSession().UndoPiece();
        SelectedPieceId = null;
        Refresh();
        SetStatus(result.Message);
    }
}
