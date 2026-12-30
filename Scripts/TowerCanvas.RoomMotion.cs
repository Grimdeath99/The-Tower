using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // Instant purchases have a short visual fit-out. Real construction work
    // uses the simulation's state for its entire duration. Loading a tower
    // never replays earlier purchases, including a furnished start.
    private int _observedLedger;
    private readonly Dictionary<long, double> _fitting = new();
    private const double FitOutSeconds = 1.5;

    private void ObserveFurnishing()
    {
        var world = OwnerGame.Session.World;
        var entries = world.Ledger;
        if (_roomSession != OwnerGame.Session.RuntimeIdentity || _observedLedger > entries.Count)
        {
            _fitting.Clear();
            _observedLedger = entries.Count;
        }
        foreach (var (room, start) in _fitting)
            if (_decorSeconds - start >= FitOutSeconds || !RoomMotion) _fitting.Remove(room);
        while (_observedLedger < entries.Count)
        {
            var entry = entries[_observedLedger++];
            if (RoomMotion && entry.Category is ("Construction.Room" or "Construction.Lobby")
                && entry.EntityId is long id && world.UsesSimulationTimestamp(entry))
                _fitting[id] = _decorSeconds;
        }
    }

    private int DrawRoomDetails(CanvasItem surface, int x, int y, int w, int h, RoomPresentation view)
    {
        var room = view.Room;
        var state = view.SpriteState;
        // A dispatcher, plant or garage can be working without anyone
        // standing inside. Show equipment activity without adding actors.
        if (state == RoomVisualState.Active && view.Workload > 0) state = RoomVisualState.SomePeople;
        // Count the shoppers waiting in the foreground aisle too.
        if (HasStoreVariants(room.DefinitionId) && state is RoomVisualState.Active or RoomVisualState.SomePeople or RoomVisualState.Busy)
        {
            int customers = view.VisitorsInside + view.OutsideQueue;
            if (customers > 0) state = customers * 4 >= view.Capacity * 3 ? RoomVisualState.Busy : RoomVisualState.SomePeople;
        }
        bool clear = view.Inside + view.OutsideQueue == 0;
        bool fitting = clear && _roomSession == OwnerGame.Session.RuntimeIdentity && _fitting.ContainsKey(room.Id)
            && OwnerGame.Session.OperationFor(room.Id) is not { Open: false };
        if (fitting) state = RoomVisualState.Construction;
        var target = new Rect2(x, y, w, h);
        int phase = RoomSprites.Phase(state, room.Id, _decorSeconds, RoomMotion);

        // Busy and quiet activity sits behind people, dishes and tools. Keep
        // vacancy signage legible. Never shutter a room over departing people.
        if (state is RoomVisualState.Busy or RoomVisualState.SomePeople or RoomVisualState.Construction ||
            state == RoomVisualState.Vacant && view.Profile.Vacancy != RoomVacancyPolicy.None)
            RoomSprites.DrawMotion(surface, target, room.DefinitionId, state, phase);
        if (state == RoomVisualState.Construction) return 0;
        int shoppers = HasStoreVariants(room.DefinitionId) ? DrawShoppingFloor(surface, x, y, w, view) : 0;
        DrawRoomFixtures(surface, x, y, w, h, view, out var padlock);
        if (state == RoomVisualState.Closed && clear &&
            (!HasStoreVariants(room.DefinitionId) || !StoreShutterMoving(room.Id)) &&
            (room.DefinitionId != "daycare" || OwnerGame.Session.DaycareSlots(room.Id).Length == 0))
            RoomSprites.DrawMotion(surface, target, room.DefinitionId, state, phase);
        if (padlock is { } position) surface.DrawTexture(RoomPlaque("lock"), position);
        return shoppers;
    }
}
