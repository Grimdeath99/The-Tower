namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    private void RestoreDecorConstruction()
    {
        var active = World.Rooms.Where(room => DecorCatalog.IsSmallRoom(room.DefinitionId)).Select(room => room.Id).ToHashSet();
        if (active.Count == 0) return;
        foreach (var entry in World.Ledger)
            if (entry.Category == "Construction.Room" && entry.EntityId is long id && active.Contains(id))
                TrackDecorConstruction(entry);
    }

    private void ResolveDecorAttachments(long roomId)
    {
        foreach (var piece in PiecesFor(roomId).ToArray()) ForgetPiece(piece);
        foreach (var arrow in _decorPieces.Values.Where(p => p.TargetId == roomId).ToArray())
            StorePiece(arrow with { TargetId = null });
        if (_pieceEdit?.Before?.HostId == roomId || _pieceEdit?.After?.HostId == roomId) _pieceEdit = null;
    }

    // Only the ledger persists furniture. This makes identity, the paid amount and the
    // currently installed set inseparable, with no synthetic furniture in older saves.
    private void RestoreDecorPieces()
    {
        if (!World.Ledger.Any(e => e.Decor != null || e.Category.StartsWith("Decor.", StringComparison.Ordinal))) return;
        var hosts = new HashSet<long>();
        var removed = new Dictionary<long, DecorPiece>();
        var installedAt = new Dictionary<long, long>();
        foreach (var entry in World.Ledger)
        {
            if (entry.Category is "Construction.Room" or "Construction.Lobby" && entry.EntityId is long created)
                hosts.Add(created);
            if (entry.Category == "Demolition.Room" && entry.EntityId is long gone)
            {
                Require(!_piecesByHost.ContainsKey(gone), "Host removed without settling its furnishings.");
                hosts.Remove(gone);
                ResolveDecorAttachments(gone);
            }
            if (entry.Decor is not { } p)
            {
                Require(!entry.Category.StartsWith("Decor.", StringComparison.Ordinal), "Missing decoration transaction data.");
                continue;
            }

            Require(p.Id > 0 && !string.IsNullOrEmpty(p.DefinitionId) && DecorCatalog.IsPiece(p.DefinitionId)
                && hosts.Contains(p.HostId) && entry.EntityId == p.HostId && entry.Floor == null
                && (p.TargetId == null || hosts.Contains(p.TargetId.Value))
                && (p.DefinitionId == "direction-arrow" || !p.Left && p.TargetId == null),
                "Unknown piece, host or sign target in decoration history.");
            var d = DecorCatalog.Get(p.DefinitionId);
            Require(p.X >= 0 && p.X <= World.SiteWidth - d.Width && p.Floor >= ConstructionWorld.MinFloor
                && p.Floor <= ConstructionWorld.MaxFloor + 1 - d.Height, "Invalid decoration position.");
            var previous = PieceFor(p.Id);
            switch (entry.Category)
            {
                case "Decor.Install":
                    Require(p.Id == entry.Sequence && previous == null && entry.AmountMinor == -d.CostMinor
                        && entry.BalanceAfterMinor >= 0 && !p.Left && p.TargetId == null, "Invalid piece purchase.");
                    installedAt.Add(p.Id, entry.TimestampTicks);
                    StorePiece(p);
                    break;
                case "Decor.Move":
                    Require(previous != null && previous.DefinitionId == p.DefinitionId && previous.Left == p.Left
                        && previous.TargetId == p.TargetId && entry.AmountMinor == 0, "Invalid furniture move.");
                    StorePiece(p);
                    break;
                case "Decor.Sign":
                    Require(previous != null && p.DefinitionId == "direction-arrow" && entry.AmountMinor == 0
                        && p == (previous with { TargetId = p.TargetId, Left = p.Left }), "Invalid sign edit.");
                    StorePiece(p);
                    break;
                case "Decor.Remove":
                    Require(previous == p && entry.AmountMinor == PieceRefund(p), "Invalid piece salvage.");
                    removed[p.Id] = p;
                    ForgetPiece(p);
                    break;
                case "Decor.Return":
                    Require(previous == p && entry.AmountMinor == d.CostMinor && installedAt.GetValueOrDefault(p.Id) == entry.TimestampTicks,
                        "A returned decoration was not bought on this tick.");
                    ForgetPiece(p);
                    break;
                case "Decor.Restore":
                    Require(previous == null && removed.Remove(p.Id, out var item) &&
                        p == (item with { TargetId = item.TargetId is { } t && hosts.Contains(t) ? t : null })
                        && entry.BalanceAfterMinor >= 0 && entry.AmountMinor == -PieceRefund(p), "Invalid salvage reversal.");
                    StorePiece(p);
                    break;
                default:
                    Require(false, "Unexpected decoration ledger category.");
                    break;
            }
        }

        // Closures and network changes may have made a previously valid room inaccessible.
        // Validate its geometry, then let visitor restoration check actual journeys.
        foreach (var piece in _decorPieces.Values)
            Require(Room(piece.HostId) is { } host && PieceBlocker(piece, host, false) == null,
                $"Invalid support, position or clearance for decoration #{piece.Id}.");
    }
}
