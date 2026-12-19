using VerticalDistrict.Core.Persistence;

namespace VerticalDistrict.Core;

public sealed partial class ConstructionWorld
{
    // Geometry and payments always come from ledger replay. Only access, work and
    // counters can change on an ordinary simulation tick between transactions.
    private void ValidateSkyState(SkyStructure built, SkyStructure saved)
    {
        RequireSave(saved == (built with
        {
            WorkRemaining = saved.WorkRemaining, Closed = saved.Closed, PendingRemoval = saved.PendingRemoval,
            Crossings = saved.Crossings, CrossingsToday = saved.CrossingsToday
        }), "Sky structure position, size, wing, cost or ports differ from its history.");
        int duration = saved.IsBridge ? Catalog.SkyRates.BridgeWorkTicks : Catalog.SkyRates.LobbyWorkTicks;
        RequireSave(saved.WorkRemaining >= 0 && saved.WorkRemaining <= duration && saved.CrossingsToday >= 0
            && saved.Crossings >= saved.CrossingsToday && (saved.Crossings == 0 || saved.IsBridge && saved.WorkRemaining == 0),
            "Sky structure work remaining or pedestrian totals are invalid.");
    }

    private void ReplaySky(LedgerEntry entry)
    {
        var change = entry.Sky!;
        if (change.Before is { } original)
        {
            int index = _sky.FindIndex(s => s.Id == original.Id);
            RequireSave(index >= 0 && !original.PendingRemoval, "Missing or pending previous Sky Lobby or Skybridge.");
            ValidateSkyState(_sky[index], original);
            _sky[index] = original;
            _skyMasks.Clear();
        }
        // Re-run the command against the exact earlier floor coverage. New structures
        // are considered finished for subsequent structural replay. The actual work
        // remaining at save time is validated and installed in RestoreSkyState.
        int count = _ledger.Count;
        var result = entry.Category switch
        {
            "Construction.SkyLobby" or "Construction.SkyResize" when change.After is { } hall =>
                BuildSkyLobby(hall.Floor, hall.X, hall.End, hall.Height, change.Before?.Id),
            "Construction.Skybridge" when change.After is { } deck =>
                BuildSkybridge(deck.Floor, deck.X - 1, deck.End),
            "Demolition.Sky" when change.Before is { } removed => RemoveSky(removed.Id),
            "Construction.SkyUndo" => UndoSky(),
            _ => throw new SaveValidationException("Invalid Sky Lobby or Skybridge transaction.")
        };
        RequireSave(result.Success && _ledger.Count == count + 1, "Saved Sky Lobby or Skybridge command is blocked.");
        var actual = _ledger[count];
        RequireSave(actual.Category == entry.Category && actual.AmountMinor == entry.AmountMinor
            && actual.EntityId == entry.EntityId && actual.Floor == entry.Floor && actual.Sky == change,
            "Saved Sky Lobby or Skybridge differs from its purchase, resize, removal or undo.");
        _ledger.RemoveAt(count);
        if (change.After is { } after)
        {
            int index = _sky.FindIndex(s => s.Id == after.Id);
            _sky[index] = after with { WorkRemaining = 0, Closed = false };
        }
        _skyJobs = 0;
    }

    private void RestoreSkyState(SkyStructure[] structures, int version)
    {
        RequireSave(structures.Length == _sky.Count, "Sky structure count differs from the ledger.");
        for (int i = 0; i < structures.Length; i++)
        {
            var s = structures[i] ?? throw new SaveValidationException("Missing Sky Lobby or Skybridge record.");
            ValidateSkyState(_sky[i], s);
            _sky[i] = s;
            if (s.WorkRemaining > 0) _skyJobs++;
        }
        foreach (var s in _sky)
        {
            if (s.WorkRemaining > 0) RequireSave(!NeedsSkyRoof(s, SpanMask(s.X, s.End)),
                "A floor depends on the roof of an unfinished Sky Lobby.");
            if (s.IsBridge)
                RequireSave(SkyById(s.LeftLobbyId) is { IsBridge: false, WorkRemaining: 0, PendingRemoval: false }
                    && SkyById(s.RightLobbyId) is { IsBridge: false, WorkRemaining: 0, PendingRemoval: false },
                    "Every Skybridge needs two finished Sky Lobbies.");
            if (s.PendingRemoval) RequireSave(QuoteSkyRemoval(s.Id).Success, "Invalid pending sky removal.");
        }
        _skyAccessVersion = version;
        _skyMasks.Clear();
    }
}
