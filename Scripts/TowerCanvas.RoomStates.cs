using VerticalDistrict.Core;
using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // Keep transitions for two consecutive visible frames only. Re-entry and loading
    // display the current facts immediately, even when the new session reuses IDs.
    private readonly record struct EntrancePose(RoomVisualState State, long Since, bool Opening, double? MotionStart = null);
    private Dictionary<long, EntrancePose> _entrances = [], _lastEntrances = [];
    private object? _roomSession;

    private void BeginRoomFrame()
    {
        (_lastEntrances, _entrances) = (_entrances, _lastEntrances);
        _entrances.Clear();
        if (_roomSession != OwnerGame.Session.RuntimeIdentity)
        {
            _lastEntrances.Clear();
            ClearCompanySigns();
        }
        RoomSprites.TrimMotionCache();
        ObserveFurnishing();
        _roomSession = OwnerGame.Session.RuntimeIdentity;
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
        var state = view.SpriteState;
        if (DecorCatalog.IsSmallRoom(view.Room.DefinitionId) &&
            (state is RoomVisualState.Construction or RoomVisualState.Closed || !view.Powered))
            return Colors.White;
        float daylight = view.Room.Floor < 0 ? 0 : CurrentSky.Atmosphere.X;
        if (!view.Powered) return new Color(.41f, .46f, .56f).Lightened(daylight * .21f);
        // The Cinema frames already fade the house lights and retain lit exits.
        if (state == RoomVisualState.Closed && view.Room is { DefinitionId: "multiplex-cinema", LegacyCinema: false })
            return Colors.White;
        if (view.Room.DefinitionId == "subway")
            return view.Room.LegacySubway && SubwayArt.IsDark(view) ? SubwayArt.Night : Colors.White;
        Color lamp = state switch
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

    private EntrancePose EntranceFor(RoomPresentation view, bool animate)
    {
        var state = view.SpriteState;
        long now = OwnerGame.Session.Tick;
        if (animate && RoomMotion && _roomSession == OwnerGame.Session.RuntimeIdentity &&
            _lastEntrances.TryGetValue(view.Room.Id, out var previous))
        {
            if (previous.State == state) return previous;
            if (!OwnerGame.SimulationPaused &&
                (previous.State is RoomVisualState.Closed or RoomVisualState.Vacant ||
                 state is RoomVisualState.Closed or RoomVisualState.Vacant))
                return new(state, now, previous.State == RoomVisualState.Closed, _decorSeconds);
        }
        return new(state, now - 20, false);
    }

    private const double ShutterSeconds = 1.1;

    private float ShutterPosition(EntrancePose pose)
    {
        if (pose.MotionStart is not double start) return pose.State == RoomVisualState.Closed ? 1 : 0;
        float elapsed = Mathf.Clamp((float)((_decorSeconds - start) / ShutterSeconds), 0, 1);
        return pose.Opening ? 1 - elapsed : elapsed;
    }

    internal bool ElectronicsMoving(long id) =>
        _entrances.TryGetValue(id, out var pose) && pose.MotionStart is double start &&
        _decorSeconds - start < ShutterSeconds;

    private EntrancePose ElectronicsEntrance(RoomPresentation view, bool world)
    {
        // Start lowering only once the last customer is clear. The portrait follows
        // the same motion without advancing or replacing the world pose.
        bool shut = view.SpriteState == RoomVisualState.Closed && view.Inside + view.OutsideQueue == 0;
        var state = shut ? RoomVisualState.Closed : RoomVisualState.Active;
        long id = view.Room.Id, now = OwnerGame.Session.Tick;
        if (!world && _roomSession == OwnerGame.Session.RuntimeIdentity && _entrances.TryGetValue(id, out var current)) return current;
        if (RoomMotion && _roomSession == OwnerGame.Session.RuntimeIdentity && _lastEntrances.TryGetValue(id, out var previous))
        {
            if (previous.State == state) return previous;
            if (!OwnerGame.SimulationPaused)
            {
                // A reversed switch starts at the current rail height.
                float position = ShutterPosition(previous);
                return new(state, now, !shut, _decorSeconds - (shut ? position : 1 - position) * ShutterSeconds);
            }
        }
        return new(state, now - 20, false);
    }

    private void DrawElectronicsShutter(CanvasItem surface, int x, int y, RoomPresentation view, float position)
    {
        var closed = StoreArt(view.Room, true);
        var tint = view.Powered ? Colors.White : RoomLight(view);
        if (position >= 1)
        {
            surface.DrawTexture(closed, new(x, y), tint);
            return;
        }

        // The frame and left wall stay put. Draw from the bottom of the roller
        // sprite so the handles and lower rail travel with the slats.
        const int left = 20, top = 13;
        const float landed = .84f;
        var roller = RoomSprites.Get("electronics", view.Room.LegacyElectronics ? "compact-roller" : "roller");
        int width = roller.GetWidth(), height = roller.GetHeight(), full = closed.GetWidth();
        void Frame(int u, int v, int width, int height) =>
            surface.DrawTextureRectRegion(closed, new(x + u, y + v, width, height), new(u, v, width, height), tint);
        Frame(0, 0, full, top);
        Frame(0, top, left, height);
        Frame(left + width, top, full - left - width, height);
        Frame(0, top + height, full, closed.GetHeight() - top - height);
        int drop = Mathf.RoundToInt(height * Math.Min(1, position / landed));
        if (drop > 0)
            surface.DrawTextureRectRegion(roller, new(x + left, y + top, width, drop), new(0, height - drop, width, drop), tint);
        if (position > landed)
            surface.DrawTexture(closed, new(x, y), new Color(tint, (position - landed) / (1 - landed)));
    }

    private void DrawRoomFixtures(CanvasItem surface, int x, int y, int w, int h, RoomPresentation view, out Vector2? padlock)
    {
        padlock = null;
        var room = view.Room;
        if (UtilityCatalog.Find(room.DefinitionId) is {} utility) { PlantTechnicians(surface,x,y,w,view,utility); return; }
        if (room.DefinitionId == "subway") { DrawSubway(surface, x, y, view); return; }
        var state = view.SpriteState;
        if (DecorCatalog.IsSmallRoom(room.DefinitionId))
        {
            if (state == RoomVisualState.Construction) return;
            if (state == RoomVisualState.Closed || !view.Powered)
            {
                int bays = DecorCatalog.Get(room.DefinitionId).Width;
                surface.DrawTexture(RoomSprites.Get("decor-states", $"tower-shutter-{bays}"), new Vector2(x, y));
                return;
            }
        }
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

        var definition = OwnerGame.Catalog.Get(room.DefinitionId);
        if ((room.DefinitionId == "hotel-room" || definition.Local?.Role == "Hotel") &&
            view.Hotel is HotelReadiness.Dirty or HotelReadiness.Cleaning)
            surface.DrawTexture(RoomSprites.Get("props-states", "linen"), new(x + 17, b - 19));

        if (definition.Dining is { } dining)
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
        bool electronics = room.DefinitionId == "electronics";
        var pose = electronics ? ElectronicsEntrance(view, surface == this) : EntranceFor(view, surface == this);
        if (surface == this) _entrances[room.Id] = pose;
        if (electronics)
        {
            float position = ShutterPosition(pose);
            if (position > 0) DrawElectronicsShutter(surface, x, y, view, position);
            if (closed || position > 0) return;
        }
        if (room.DefinitionId == "multiplex-cinema")
        {
            if (!closed && view.Powered && view.VisitorsInside > 0 && !OwnerGame.Session.FittingVenue(room.Id))
            {
                if (!room.LegacyCinema)
                {
                    int reel = CinemaFilms.Current(OwnerGame.Session, room.Id);
                    int phase = RoomMotion ? CinemaFilms.Phase(_decorSeconds) : 0;
                    surface.DrawTexture(CinemaFilms.Frame(reel, phase), new Vector2(x, y) + CinemaFilms.Screen);
                }
                CinemaAudience.Live(surface, new Vector2(x,y), view, OwnerGame.Session,
                    RoomMotion ? (int)(_decorSeconds * CinemaFilms.Fps) : -1);
            }
            if (!room.LegacyCinema) return;
        }
        float t = Mathf.Clamp((OwnerGame.Session.Tick - pose.Since) / 20f, 0, 1);
        if (!electronics && (closed || pose.Opening && t < 1))
        {
            if (room.DefinitionId == "shop")
            {
                // Leave the entire frontage open for the last customers on their way out.
                if (view.Inside + view.OutsideQueue != 0) return;
                int rows = Mathf.RoundToInt(h * (closed ? t : 1 - t));
                if (rows > 0)
                    surface.DrawTextureRectRegion(StoreArt(room, true), new(x, y, w, rows), new(0, 0, w, rows),
                        view.Powered ? Colors.White : RoomLight(view));
                return;
            }
            // Only the original storefronts have matching roller-shutter sheets.
            bool gate = definition.Local == null && (view.Profile.Activity is RoomActivityPolicy.Counter ||
                definition.Leisure != null || definition.Service != null ||
                room.DefinitionId is "cinema" or "event-hall" or "dock" or "parking" or "service-room");
            if (gate)
            {
                bool passage = view.Inside + view.OutsideQueue > 0;
                var front = Storefront(room.DefinitionId, passage);
                int depth = Mathf.RoundToInt(49 * (closed ? t : 1 - t));
                if (depth > 0)
                    surface.DrawTextureRectRegion(front, new(x + 2, b - 49, w - 4, depth), new(0, 0, w - 4, depth));
            }
            if (closed) padlock = new(x + (gate ? (w - 18) / 2 : 5), b - 33);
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
