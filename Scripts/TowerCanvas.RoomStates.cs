using VerticalDistrict.Core;
using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // Keep transitions for two consecutive visible frames only. Re-entry and loading
    // display the current facts immediately, even when the new session reuses IDs.
    private readonly record struct EntrancePose(RoomVisualState State, long Since, bool Opening);
    private Dictionary<long, EntrancePose> _entrances = [], _lastEntrances = [];
    private GameSession? _roomSession;

    private void BeginRoomFrame()
    {
        (_lastEntrances, _entrances) = (_entrances, _lastEntrances);
        _entrances.Clear();
        if (_roomSession != OwnerGame.Session)
        {
            _lastEntrances.Clear();
            ClearCompanySigns();
        }
        ObserveFurnishing();
        _roomSession = OwnerGame.Session;
    }

    private bool RoomMotion => Zoom >= .55f && !OwnerGame.EnvironmentPreferences.ReducedMotion;

    private int RoomPhase(long id, int ticksPerFrame, int frames)
    {
        if (!RoomMotion) return 0;
        long cycle = ticksPerFrame * frames;
        return (int)((OwnerGame.Session.Tick % cycle + id % cycle * 37) % cycle / ticksPerFrame);
    }

    private Color RoomLight(RoomPresentation view)
    {
        float daylight = view.Room.Floor < 0 ? 0 : CurrentSky.Atmosphere.X;
        if (!view.Powered) return new Color(.41f, .46f, .56f).Lightened(daylight * .21f);
        if (view.Room.DefinitionId == "subway")
            return view.State == RoomVisualState.Closed ? SubwayArt.Night : Colors.White;
        Color lamp = view.State switch
        {
            RoomVisualState.Closed => new(.43f, .50f, .65f),
            RoomVisualState.Vacant => new(.70f, .76f, .83f),
            RoomVisualState.Dirty or RoomVisualState.Maintenance => new(.81f, .74f, .73f),
            RoomVisualState.Quiet => new(.88f, .88f, .92f),
            RoomVisualState.Busy => new(1.09f, 1.04f, .98f),
            _ => Colors.White
        };
        if (view.Service?.Status == ServiceTaskStatus.InProgress)
            lamp = lamp.Lerp(Colors.White, .55f);
        else if (view.Profile.Activity == RoomActivityPolicy.Household && HomeBedtime)
            lamp *= new Color(.72f, .78f, .91f);
        return lamp * new Color(1, .93f + .07f * daylight, .87f + .13f * daylight);
    }

    private void DrawRoomDetails(CanvasItem surface, int x, int y, int w, int h, RoomPresentation view)
    {
        var room = view.Room;
        if (room.DefinitionId == "subway") { DrawSubway(surface, x, y, view); return; }
        var state = view.State;
        // Construction already paints its own workers and barriers. Keep
        // shutters up until the last occupant has actually cleared the room.
        if (OwnerGame.Session.FittingService(room.Id)) return;
        bool closed = state == RoomVisualState.Closed;
        if (closed && OwnerGame.Catalog.Get(room.DefinitionId).Service != null &&
            (view.Inside + view.OutsideQueue > 0 ||
             room.DefinitionId == "daycare" && OwnerGame.Session.DaycareSlots(room.Id).Length > 0)) return;
        int b = y + h - 3;
        if (room.DefinitionId == "parking") DrawParkedVehicles(surface, x, b, view);
        if (HotelCatalog.Find(room.DefinitionId) is { IsService: true } hotel)
            DrawHotelStaff(surface, hotel, view, x, b, w);

        if (view.Room.DefinitionId == "hotel-room" &&
            view.Hotel is HotelReadiness.Dirty or HotelReadiness.Cleaning)
            surface.DrawTexture(RoomSprites.Get("props-states", "linen"), new(x + 17, b - 19));

        if (OwnerGame.Catalog.Get(room.DefinitionId).Dining is { } dining)
        {
            if (view.Powered && Zoom >= .4f)
                DrawDiningService(surface, view, x, b, w, dining.Mode);
        }
        else if (!closed && view.Powered && Zoom >= .4f)
            DrawOperatingDetails(surface, view, x, b, w);

        if (view.Service is { Status: ServiceTaskStatus.InProgress, Kind: ServiceTaskKind.Cleaning or
                ServiceTaskKind.Maintenance or ServiceTaskKind.CleaningAndMaintenance } && room.DefinitionId != "lobby")
            surface.DrawTexture(ServiceCart(view.Service.Kind), new(x + w - 19, b - 18));

        // The small plaques are physical props. Keep the doorway clear if staff
        // or visitors are still leaving. Room names and warning overlays go above.
        long now = OwnerGame.Session.Tick;
        bool seen = _lastEntrances.TryGetValue(room.Id, out var previous);
        var pose = new EntrancePose(state, now - 20, false);
        if (surface == this && seen && RoomMotion)
        {
            if (previous.State == state) pose = previous;
            else if (!OwnerGame.SimulationPaused &&
                (previous.State is RoomVisualState.Closed or RoomVisualState.Vacant ||
                 state is RoomVisualState.Closed or RoomVisualState.Vacant))
                pose = new(state, now, previous.State == RoomVisualState.Closed);
        }
        if (surface == this) _entrances[room.Id] = pose;
        float t = Mathf.Clamp((now - pose.Since) / 20f, 0, 1);
        if (closed || pose.Opening && t < 1)
        {
            bool gate = view.Profile.Activity is RoomActivityPolicy.Counter || OwnerGame.Catalog.Get(room.DefinitionId).Leisure != null ||
                OwnerGame.Catalog.Get(room.DefinitionId).Service != null ||
                room.DefinitionId is "cinema" or "event-hall"
                or "dock" or "parking" or "service-room";
            if (gate)
            {
                bool passage = view.Inside + view.OutsideQueue > 0;
                var front = Storefront(room.DefinitionId, passage);
                int depth = Mathf.RoundToInt(49 * (closed ? t : 1 - t));
                if (depth > 0)
                    surface.DrawTextureRectRegion(front, new(x + 2, b - 49, w - 4, depth), new(0, 0, w - 4, depth));
            }
            if (closed) surface.DrawTexture(RoomPlaque("lock"), new(x + (gate ? (w - 18) / 2 : 5), b - 33));
        }
        if (state == RoomVisualState.Vacant && view.Profile.Vacancy != RoomVacancyPolicy.HotelInventory)
        {
            var board = LettingBoard(view.Profile.Vacancy == RoomVacancyPolicy.Ownership,
                view.Profile.Activity == RoomActivityPolicy.Household);
            float scale = Math.Min(1, (w - 4f) / board.GetWidth());
            var size = (board.GetSize() * scale).Round();
            surface.DrawTextureRect(board, new Rect2(x + Mathf.Round((w - size.X) / 2),
                b - 40 - Mathf.RoundToInt((1 - t) * 5), size.X, size.Y), false);
            return;
        }
        if (state is RoomVisualState.Vacant or RoomVisualState.Reserved or RoomVisualState.Dirty
            or RoomVisualState.Cleaning or RoomVisualState.Maintenance)
        {
            string sign = state switch
            {
                RoomVisualState.Reserved => "booking",
                RoomVisualState.Dirty => "linen",
                RoomVisualState.Cleaning => "wash",
                RoomVisualState.Maintenance => "repair",
                _ => "bed"
            };
            int top = b - 37 - Mathf.RoundToInt((1 - t) * 5);
            int signX = x + w - 22;
            int cordTop = y + h - Math.Min(h, Story - 8) + 2;
            surface.DrawTextureRect(RoomSprites.Get("props-states", "cord"),
                new Rect2(signX + 8, cordTop, 1, top - cordTop), false);
            surface.DrawTexture(RoomPlaque(sign), new(signX, top));
        }
    }

    private static Texture2D ServiceCart(ServiceTaskKind kind) =>
        RoomSprites.Get("props-states", kind == ServiceTaskKind.Maintenance ? "cart-maintenance" : "cart-cleaning");

    private static Texture2D RoomPlaque(string sign) => RoomSprites.Get("props-states", "door-" + sign);
}
