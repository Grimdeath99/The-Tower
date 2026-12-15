using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

/// <summary>Global bay and lowest occupied level. Widening a lobby to the left leaves furniture in place.</summary>
public sealed record DecorPiece(long Id, string DefinitionId, long HostId, int X, int Floor,
    bool Left = false, long? TargetId = null);

public sealed partial class GameSession
{
    private readonly SortedDictionary<long, DecorPiece> _decorPieces = new();
    private readonly Dictionary<long, SortedDictionary<long, DecorPiece>> _piecesByHost = new();
    private sealed record PieceEdit(DecorPiece? Before, DecorPiece? After, long When, long Visits);
    private PieceEdit? _pieceEdit;

    public IReadOnlyList<DecorPiece> DecorPieces => _decorPieces.Values.ToArray();
    public DecorPiece? PieceFor(long id) => _decorPieces.GetValueOrDefault(id);
    public IEnumerable<DecorPiece> PiecesFor(long hostId) => _piecesByHost.TryGetValue(hostId, out var group)
        ? group.Values : Array.Empty<DecorPiece>();
    public long PieceUpkeep(long hostId) => _piecesByHost.TryGetValue(hostId, out var parts)
        ? parts.Values.Sum(p => DecorCatalog.Get(p.DefinitionId).UpkeepMinor) : 0;
    public long PieceRefund(DecorPiece piece) => DecorCatalog.Get(piece.DefinitionId).CostMinor / 2;
    // The presentation index already allocates the municipal connection and staffed
    // power plants once per network change. Do not sort the tower once per lamp.
    public bool PiecePowered(DecorPiece piece) => !DecorCatalog.Get(piece.DefinitionId).Powered
        || OperationFor(piece.HostId) is { Open: true, Condition: >= 30 } && PresentationFor(piece.HostId).Powered;

    private void StorePiece(DecorPiece piece)
    {
        if (_decorPieces.TryGetValue(piece.Id, out var old) && old.HostId != piece.HostId) ForgetPiece(old);
        _decorPieces[piece.Id] = piece;
        if (!_piecesByHost.TryGetValue(piece.HostId, out var group))
            _piecesByHost[piece.HostId] = group = new();
        group[piece.Id] = piece;
        Transport.ConflictsWithDecor ??= ConflictsWithPiece;
    }

    private void ForgetPiece(DecorPiece piece)
    {
        _decorPieces.Remove(piece.Id);
        var group = _piecesByHost[piece.HostId];
        group.Remove(piece.Id);
        if (group.Count == 0) _piecesByHost.Remove(piece.HostId);
    }

    private bool ConflictsWithPiece(PlacementFootprint footprint)
    {
        foreach (var piece in _decorPieces.Values)
        {
            var d = DecorCatalog.Get(piece.DefinitionId);
            if (piece.X < footprint.X + footprint.Width && footprint.X < piece.X + d.Width
                && piece.Floor < footprint.Floor + footprint.Height && footprint.Floor < piece.Floor + d.Height)
                return true;
        }
        return false;
    }

    // Occupied vertical interval in native pixels measured up from the base. The walking lane
    // remains in front of free-standing furnishings. A finish never competes for that lane.
    private static (int Bottom, int Top) Envelope(DecorDesign d, int floor)
    {
        int bottom = floor * 48, top = bottom + d.Height * 48;
        return d.Mount switch
        {
            "surface" => (bottom, bottom + 2),
            "ceiling" => (top - (d.Id switch
            {
                "gallery-spotlights" => 14, "lift-sign" or "dining-sign" => 22,
                "cascade-chandelier" => 75, "hanging-ivy" or "lantern-row" => 33,
                "ring-chandelier" => 28, "kinetic-mobile" => 26, _ => 19
            }), top),
            "wall" => (bottom + (d.Id switch
            {
                "waterfall-wall" or "living-wall" => 4, "city-mural" => 8,
                "gallery-triptych" or "framed-landscape" or "lobby-clock" => 13, "wall-sconce" => 19, _ => 21
            }), top - 3),
            _ => (bottom, bottom + (d.Id switch
            {
                "oak-bench" => 19, "window-sofa" or "lobby-banquette" => 22,
                "reading-chair" or "lounge-chairs" or "bistro-table" => 23,
                "planter-bench" or "flower-trough" or "indoor-fountain" => 30,
                "ceramic-vase" or "fern-stand" => 32,
                _ => d.Height * 48 - 5
            }))
        };
    }

    private static bool PieceConflict(DecorPiece a, DecorDesign da, DecorPiece b, DecorDesign db)
    {
        if (a.Id == b.Id || a.X >= b.X + db.Width || b.X >= a.X + da.Width) return false;
        if (da.Mount == "surface" || db.Mount == "surface") return da.Mount == db.Mount;
        var first = Envelope(da, a.Floor);
        var second = Envelope(db, b.Floor);
        return first.Bottom < second.Top && second.Bottom < first.Top;
    }

    // The entrance and desk correspond to PaintLobby. Both are anchored to the first module.
    private static string? FixtureConflict(DecorPiece piece, DecorDesign d, RoomInstance host, int width)
    {
        if (piece.Floor > host.Floor || d.Mount is "surface" or "ceiling") return null;
        if (piece.X == host.X) return "Keep the entrance and its doorway clear.";
        if (host.DefinitionId != "lobby") return null;
        int desk = host.X + (width >= 5 ? 2 : 1);
        int end = desk + (width >= 4 ? 2 : 1);
        return piece.X < end && piece.X + d.Width > desk ? "Keep the reception desk and its queue clear." : null;
    }

    private string? PieceBlocker(DecorPiece piece, RoomInstance host, bool editing)
    {
        var d = DecorCatalog.Get(piece.DefinitionId);
        int width = World.RoomWidth(host), height = World.RoomHeight(host);
        if (host.DefinitionId is not ("lobby" or "atrium") || host.Id != piece.HostId)
            return "Choose an entrance lobby or Double-height Atrium.";
        if (World.Rank < d.Rank) return $"Requires rank {d.Rank}.";
        if (height < d.Height) return $"Needs {d.Height} clear levels in one room.";
        if (piece.X < host.X || piece.X > host.X + width - d.Width)
            return $"Needs {d.Width} consecutive bays inside one room.";
        if (piece.Floor < host.Floor || piece.Floor > host.Floor + height - d.Height
            || d.Mount is "floor" or "surface" && piece.Floor != host.Floor
            || d.Mount == "ceiling" && piece.Floor != host.Floor + height - d.Height)
            return "The whole piece must fit against its support inside this room.";
        if (Transport.OverlapsInstallation(piece.X, piece.Floor, d.Width, d.Height))
            return "Keep lift queues, shafts, stairs and landings clear.";
        if (FixtureConflict(piece, d, host, width) is { } fixture) return fixture;
        foreach (var other in PiecesFor(host.Id))
            if (PieceConflict(piece, d, other, DecorCatalog.Get(other.DefinitionId)))
                return d.Mount == "surface" ? "This surface already has a finish."
                    : $"Overlaps {DecorCatalog.Get(other.DefinitionId).Name}. Choose a clear space.";
        if (editing && (!IsAccessible(host.Id) || Entrance is not { } entry
            || !Transport.CanReach(host.Floor, host.X, entry.Floor, entry.X)))
            return "Connect this space to an open entrance lobby in both directions.";
        return null;
    }

    private bool PendingPieceBill(long id) =>
        _pendingBilling.Any(batch => batch.Obligations.Any(bill => bill.RoomId == id));

    public (CommandResult Check, DecorPiece? Piece) PreviewPiece(string id, int x, int floor, long? movingId = null)
    {
        if (string.IsNullOrEmpty(id) || !DecorCatalog.IsPiece(id))
            return (new(false, "Unknown decoration."), null);
        var d = DecorCatalog.Get(id);
        var previous = movingId is { } previousId ? PieceFor(previousId) : null;
        if (movingId.HasValue && previous?.DefinitionId != id)
            return (new(false, "This decoration no longer exists."), null);
        var price = movingId.HasValue ? 0 : d.CostMinor;
        var host = World.Rooms.FirstOrDefault(r => r.DefinitionId is "lobby" or "atrium"
            && r.X <= x && x < r.X + World.RoomWidth(r) && floor >= r.Floor && floor < r.Floor + World.RoomHeight(r));
        if (host == null) return (new(false, "Place in a lobby or Double-height Atrium.", price), null);
        int bottom = d.Mount switch
        {
            "ceiling" => host.Floor + World.RoomHeight(host) - d.Height, "wall" => floor, _ => host.Floor
        };
        var piece = new DecorPiece(movingId ?? World.Ledger.Count + 1L, id, host.Id, x, bottom,
            previous?.Left ?? false, previous?.TargetId);
        var blocker = PieceBlocker(piece, host, true);
        if (blocker == null && (PendingPieceBill(host.Id) || previous != null && PendingPieceBill(previous.HostId)))
            blocker = "Settle the outstanding maintenance bill before changing the furnishings.";
        if (blocker == null && price > 0 && World.CashMinor < price) blocker = "Insufficient funds for this piece.";
        return (new(blocker == null, blocker ?? $"Ready to place {d.Name}.", price, piece.Id), piece);
    }

    public CommandResult BuildPiece(string id, int x, int floor)
    {
        var preview = PreviewPiece(id, x, floor);
        if (!preview.Check.Success) return preview.Check;
        return EditPiece(null, preview.Piece!, -preview.Check.CostMinor, "Decor.Install", "Installed");
    }

    public CommandResult MovePiece(long pieceId, int x, int floor)
    {
        if (PieceFor(pieceId) is not { } before) return new(false, "Unknown decoration.");
        var preview = PreviewPiece(before.DefinitionId, x, floor, pieceId);
        if (!preview.Check.Success) return preview.Check;
        if (before == preview.Piece) return new(true, "Already there.", 0, pieceId);
        return EditPiece(before, preview.Piece!, 0, "Decor.Move", "Moved");
    }

    public CommandResult RemovePiece(long pieceId)
    {
        if (PieceFor(pieceId) is not { } before) return new(false, "Unknown decoration.");
        if (PendingPieceBill(before.HostId)) return new(false, "Settle the outstanding maintenance bill first.");
        return EditPiece(before, null, PieceRefund(before), "Decor.Remove", "Removed");
    }

    public CommandResult ConfigureSign(long pieceId, bool left, long? targetId = null)
    {
        if (PieceFor(pieceId) is not { DefinitionId: "direction-arrow" } before)
            return new(false, "Choose a Direction Arrow.");
        if (targetId.HasValue && Room(targetId.Value) == null) return new(false, "Choose an existing destination.");
        var after = before with { Left = left, TargetId = targetId };
        if (before == after) return new(true, "No change.", 0, pieceId);
        return EditPiece(before, after, 0, "Decor.Sign", "Updated");
    }

    public bool CanUndoPiece => _pieceEdit is { } edit && (edit.Before != null || edit.When == Tick);

    public CommandResult UndoPiece()
    {
        if (!CanUndoPiece || _pieceEdit is not { } edit) return new(false, "No reversible piece edit.");
        if (edit.Before != null && PendingPieceBill(edit.Before.HostId)
            || edit.After != null && PendingPieceBill(edit.After.HostId))
            return new(false, "Settle the outstanding maintenance bill first.");
        if (edit.Before == null)
            return EditPiece(edit.After!, null, DecorCatalog.Get(edit.After!.DefinitionId).CostMinor,
                "Decor.Return", "Returned", true);
        var old = edit.Before;
        if (Room(old.HostId) is not { } host) return new(false, "The original room has been removed.");
        if (PieceBlocker(old, host, true) is { } blocker) return new(false, blocker);
        if (old.TargetId is { } target && Room(target) == null) old = old with { TargetId = null };
        if (edit.After == null)
        {
            long cost = PieceRefund(old);
            if (World.CashMinor < cost) return new(false, "Insufficient funds to return the salvage payment.");
            var result = EditPiece(null, old, -cost, "Decor.Restore", "Restored", true);
            // Preserve earned visits. Passengers who already resumed their trip do not
            // return to their old markers simply because the furniture came back.
            if (result.Success && edit.Visits > 0) _decorVisits[(old.Id, true)] = edit.Visits;
            return result;
        }
        return EditPiece(edit.After, old, 0, old.DefinitionId == "direction-arrow" &&
            edit.After.X == old.X && edit.After.Floor == old.Floor ? "Decor.Sign" : "Decor.Move", "Reverted", true);
    }

    private CommandResult EditPiece(DecorPiece? before, DecorPiece? after, long cash, string category, string verb, bool undo = false)
    {
        var p = (after ?? before)!;
        string message = $"{verb} {DecorCatalog.Get(p.DefinitionId).Name} #{p.Id}.";
        var check = World.ApplyOperatingTransaction(cash, Tick, category, p.HostId, message, p);
        if (!check.Success) return check;
        long visits = _decorVisits.GetValueOrDefault((p.Id, true));
        if (before != null && DecorCatalog.Get(before.DefinitionId).Seats > 0)
            CancelPieceVisits(p.Id, after == null);
        if (after == null) ForgetPiece(before!); else StorePiece(after);
        _pieceEdit = undo ? null : new(before, after, Tick, visits);
        return new(true, message, -cash, p.Id);
    }

    private string? BlockedLobbyExtension(LobbyProposal quote)
    {
        if (quote.Check.EntityId is not { } hostId || Room(hostId) is not { } lobby
            || !_piecesByHost.ContainsKey(hostId)) return null;
        int left = Math.Min(lobby.X, quote.First);
        int width = Math.Max(lobby.X + World.RoomWidth(lobby), quote.LastExclusive) - left;
        var extended = lobby with { X = left, LobbyWidth = width };
        foreach (var item in PiecesFor(hostId))
            if (FixtureConflict(item, DecorCatalog.Get(item.DefinitionId), extended, width) != null)
                return $"Move {DecorCatalog.Get(item.DefinitionId).Name} #{item.Id} before the entrance changes.";
        return null;
    }
}
