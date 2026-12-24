using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    // Public transfer structures share the construction ledger but have no business
    // operation, lease, arrivals or rentable capacity. All live traffic belongs to Transport.
    private SkyProposal CheckSkyFootprint(SkyProposal quote)
    {
        if (!quote.Check.Success || quote.Structure is not { } s) return quote;
        if (ConstructionIssue(3, s.Floor, s.Floor + s.Height - 1) is { } problem) return quote with { Check = new(false, problem) };
        string? reason = !HasGroundLobby ? LobbyRequired
            : s.IsBridge && Transport.OverlapsInstallation(s.X, s.Floor, s.Width, s.Height)
                ? "Clear the shaft, stairs or landing from the bridge span."
            : !s.IsBridge && !Transport.CanOverlaySky(s)
                ? "Move the existing upper landing out of the open atrium first."
            : !s.IsBridge && quote.Check.EntityId == null && Transport.HasActiveWalk(s.X, s.Floor, s.Width, s.Height)
                ? "Wait for people to clear the new lobby footprint."
            : s.Height > 1 && Transport.HasActiveWalk(s.X, s.Floor + 1, s.Width, s.Height - 1)
                ? "Wait for people to leave the upper atrium space."
            : null;
        return reason == null ? quote : RejectSky(quote, reason);
    }

    private static SkyProposal RejectSky(SkyProposal quote, string reason) =>
        quote with { Check = quote.Check with { Success = false, Message = reason } };

    public SkyProposal QuoteSkyLobby(int floor, int first, int end, int height, long? resizeId = null)
    {
        var quote = CheckSkyFootprint(World.QuoteSkyLobby(floor, first, end, height, resizeId));
        if (quote.Check.Success && resizeId is long id && World.SkyById(id) is { } original
            && end - first < original.Width && Transport.SkyBusy(id))
            return RejectSky(quote, "Wait for travellers to clear the lobby before shrinking it.");
        if (quote.Check.Success && resizeId is long changed && World.SkyById(changed) is { } current
            && Transport.SkySupportRequired(current, quote.Structure))
            return RejectSky(quote, "This end supports transport. Move the installation before shrinking.");
        if (quote.Check.Success && resizeId is long existing && quote.Structure is { } proposed &&
            World.SkyStructures.Any(b => b.IsBridge &&
                (b.LeftLobbyId == existing && !Transport.SkyLandingConnected(proposed, true) ||
                 b.RightLobbyId == existing && !Transport.SkyLandingConnected(proposed, false))))
            return RejectSky(quote, "Keep a corridor from this lobby to its wing.");
        return quote;
    }

    public CommandResult BuildSkyLobby(int floor, int first, int end, int height, long? resizeId = null)
    {
        var quote = QuoteSkyLobby(floor, first, end, height, resizeId);
        return quote.Check.Success ? World.BuildSkyLobby(floor, first, end, height, resizeId) : quote.Check;
    }

    public SkyProposal QuoteSkybridge(int floor, int startBay, int endBay)
    {
        var quote = CheckSkyFootprint(World.QuoteSkybridge(floor, startBay, endBay));
        if (!quote.Check.Success || quote.Structure is not { } bridge) return quote;
        if (!Transport.SkyLandingWalkable(bridge.LeftLobbyId))
            return RejectSky(quote, "The left Sky Lobby needs a clear walking floor.");
        if (!Transport.SkyLandingWalkable(bridge.RightLobbyId))
            return RejectSky(quote, "The right Sky Lobby needs a clear walking floor.");
        return quote;
    }

    // Shared by the preview and inspector. The gates are evaluated again
    // by SkyRouteOpen whenever the player changes the transport network.
    public string? SkyApproachHint(SkyStructure span)
    {
        if (!span.IsBridge) return null;
        if (!World.SkyOpen(span.LeftLobbyId)) return $"Left landing · {SkyStatus(span.LeftLobbyId)}";
        if (!World.SkyOpen(span.RightLobbyId)) return $"Right landing · {SkyStatus(span.RightLobbyId)}";
        bool left = Transport.SkyLandingConnected(span.LeftLobbyId, true);
        bool right = Transport.SkyLandingConnected(span.RightLobbyId, false);
        if (left && right) return null;
        var where = !left && !right ? "both lobbies" : !left ? "the left lobby" : "the right lobby";
        return $"Add stairs, escalators or a public lift stop in {where} on {span.Floor}F.";
    }

    public CommandResult BuildSkybridge(int floor, int startBay, int endBay)
    {
        var quote = QuoteSkybridge(floor, startBay, endBay);
        return quote.Check.Success ? World.BuildSkybridge(floor, startBay, endBay) : quote.Check;
    }

    public int SkyPeople(long id) => Transport.SkyOccupancy(id);

    public string SkyStatus(long id)
    {
        var s = World.SkyById(id);
        if (s == null) return "Removed";
        if (s.PendingRemoval) return "Draining";
        if (s.WorkRemaining > 0) return "Building";
        if (s.Closed) return "Closed";
        if (s.IsBridge && !Transport.SkyRouteOpen(id)) return "No path";
        return "Open";
    }

    public string SkyAccessNote(SkyStructure s)
    {
        if (s.PendingRemoval) return "Waiting for travellers to clear. New entries are stopped.";
        if (s.WorkRemaining > 0)
        {
            string work = $"Construction · {s.WorkRemaining} seconds remaining";
            return SkyApproachHint(s) is { } hint ? $"{work}\n{hint}" : work;
        }
        if (s.Closed) return "Closed manually. Reopen to admit new journeys.";
        if (!s.IsBridge) return "Public hall · Add elevators, stairs or escalators in Transport.";
        return SkyApproachHint(s) ?? "Two-way pedestrian crossing";
    }

    public CommandResult QuoteSkyRemoval(long id)
    {
        var quote = World.QuoteSkyRemoval(id);
        if (quote.Success && World.SkyById(id) is { IsBridge: false } hall && Transport.SkySupportRequired(hall))
            return new(false, "Move the transport supported by this lobby before removing it.", quote.CostMinor);
        return quote;
    }

    public CommandResult RequestSkyRemoval(long id)
    {
        var quote = QuoteSkyRemoval(id);
        if (!quote.Success) return quote;
        // Pending is orthogonal to the player's manual closure. Cancelling a
        // removal must never reopen a landing the player had explicitly closed.
        return Transport.SkyBusy(id) ? World.SetSkyPending(id, true) : World.RemoveSky(id);
    }

    public CommandResult CancelSkyRemoval(long id) => World.SetSkyPending(id, false);

    public CommandResult UndoSky()
    {
        if (World.SkyUndoChange is { } change)
        {
            if (change.After is { } live && Transport.SkyBusy(live.Id))
                return new(false, "Wait for travellers to clear before undoing.");
            if (change.After is { IsBridge: false } hall && Transport.SkySupportRequired(hall, change.Before))
                return new(false, "This hall supports transport. Move the installation before undoing.");
            if (change.Before is { } old && (old.IsBridge
                ? Transport.OverlapsInstallation(old.X, old.Floor, old.Width, old.Height)
                : !Transport.CanOverlaySky(old)))
                return new(false, "An incompatible installation now occupies this space.");
        }
        return World.UndoSky();
    }

    private void AdvanceSkyStructures()
    {
        if (World.SkyStructures.Count == 0) return;
        // Iterate backwards because a removal may complete on this tick.
        for (int i = World.SkyStructures.Count - 1; i >= 0; i--)
        {
            var s = World.SkyStructures[i];
            if (s.PendingRemoval && !Transport.SkyBusy(s.Id))
            {
                if (QuoteSkyRemoval(s.Id).Success) World.RemoveSky(s.Id);
                else World.SetSkyPending(s.Id, false);
            }
        }
        World.StepSkyWork();
        if ((Tick + ClockOriginSeconds) % 86400 == 0) World.ResetSkyDaily();
    }
}
