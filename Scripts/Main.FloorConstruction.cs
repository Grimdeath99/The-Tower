using Godot;
using System.Globalization;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    internal GameSession BuildingSession => _draftWorld ?? Session;
    internal Control FinderPanel => _finderPanel;
    internal bool IsPlanning => _draftWorld != null;
    internal static string ExactMoney(long cents) =>
        "$" + (cents / 100m).ToString(cents % 100 == 0 ? "N0" : "N2", CultureInfo.InvariantCulture);

    // Every new bay is connected to its horizontal neighbours, never automatically to another
    // level. Only an existing reachable corridor abutting or inside the selection can give access.
    internal static string FloorAccessNote(GameSession game, FloorProposal quote, RoomInstance? entrance)
    {
        if (!quote.Check.Success || quote.NoChange) return quote.Check.Message;
        if (entrance == null) return "The lobby on G is closed. Reopen it for public access.";
        var covered = game.World.FloorMask(quote.Floor);
        foreach (var (first, end) in ConstructionWorld.Runs(covered))
            if (first <= quote.LastExclusive && end >= quote.First
                && game.Transport.CanAccessAny(entrance.Floor, entrance.X, first, [quote.Floor], TransportActivity.Public))
                return "Connected to the lobby.";
        return "No public route yet. Add stairs, an elevator or a connecting floor.";
    }

    internal static RoomInstance? FloorEntrance(GameSession game) => game.World.Rooms.FirstOrDefault(r =>
        r.DefinitionId == "lobby" && r.Floor == 0 && game.OperationFor(r.Id)?.Open == true);

    internal void CommitFloor(int floor, int first, int end)
    {
        var quote = BuildingSession.QuoteFloorSpan(floor, first, end);
        if (!quote.Check.Success || quote.NoChange)
        {
            if (!quote.Check.Success && !IsPlanning && first >= 0 && end <= World.SiteWidth &&
                Session.CoveredUtility(floor, first, end) is { } roof)
            {
                ClearEntitySelection();
                SelectedId = roof.Id;
                Refresh();
            }
            SetStatus(quote.NoChange ? quote.Check.Message : "Floor blocked. " + quote.Check.Message);
            return;
        }
        if (_draftWorld != null)
        {
            StageBlueprint(new("floor", "", first, floor, end, quote.Added));
            return;
        }
        var result = EditSession().BuildFloorSpan(floor, first, end);
        if (!result.Success) { SetStatus(result.Message); return; }
        Refresh();
        PlayCue(660);
        var noun = quote.NewCount == 1 ? "bay" : "bays";
        SetStatus($"Floor {FloorName(floor)}   ·   {quote.NewCount} new {noun}   ·   Paid {ExactMoney(result.CostMinor)}");
    }
}
