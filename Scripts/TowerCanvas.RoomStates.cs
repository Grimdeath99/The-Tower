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

        if (view.Room.DefinitionId == "hotel-room" &&
            view.Hotel is HotelReadiness.Dirty or HotelReadiness.Cleaning)
        {
            // Tossed linen, a dropped towel and a turned-back duvet.
            Rect(surface, x + 19, b - 17, 12, 8, "ad7c80");
            Rect(surface, x + 17, b - 19, 8, 5, "efdbba");
            Rect(surface, x + 25, b - 15, 9, 3, "ccbda8");
            Rect(surface, x + 35, b - 4, 10, 4, "cbab9d");
            Rect(surface, x + 38, b - 6, 5, 3, "f3e5c4");
        }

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
                var front = Storefront(room.DefinitionId, w - 4, passage);
                int depth = Mathf.RoundToInt(49 * (closed ? t : 1 - t));
                if (depth > 0)
                    surface.DrawTextureRectRegion(front, new(x + 2, b - 49, w - 4, depth), new(0, 0, w - 4, depth));
            }
            if (closed) surface.DrawTexture(RoomPlaque("lock"), new(x + (gate ? (w - 18) / 2 : 5), b - 33));
        }
        if (state == RoomVisualState.Vacant && room.DefinitionId != "hotel-room")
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
            Rect(surface, signX + 8, y + 2, 1, top - y - 2, "42323a");
            surface.DrawTexture(RoomPlaque(sign), new(signX, top));
        }
    }

    private Texture2D ServiceCart(ServiceTaskKind kind) => Art($"work-cart-{kind}", 17, 18, p =>
    {
        p.R(2, 4, 13, 12, "303542"); p.R(0, 3, 3, 2, "394956");
        p.R(3, 6, 11, 8, kind == ServiceTaskKind.Maintenance ? "d5713b" : "4c948b");
        p.R(2, 7, 13, 1, "f5cf7a"); p.R(8, 7, 2, 3, "edf1d8");
        p.R(4, 16, 3, 2, "20212c"); p.R(12, 16, 3, 2, "20212c");
        p.R(5, 1, 3, 4, "f7f0db"); p.R(6, 0, 2, 1, "d56755"); p.R(9, 3, 4, 2, "e7d2ab");
    });

    private Texture2D RoomPlaque(string sign) => Art("door-" + sign, 18, 15, p =>
    {
        const string ink = "fff4cf";
        string field = sign switch
        {
            "lock" => "9f3c36", "wash" or "linen" or "repair" => "925119",
            "booking" => "494181", _ => "10665c"
        };
        p.R(0, 0, 18, 15, "21202d"); p.R(1, 1, 16, 12, "edc07e"); p.R(2, 2, 14, 10, field);
        switch (sign)
        {
            case "lock":
                p.R(6, 3, 6, 5, ink); p.R(7, 4, 4, 4, field);
                p.R(5, 6, 8, 5, ink); p.R(8, 7, 2, 3, field);
                break;
            case "bed":
                p.R(4, 4, 1, 7, ink); p.R(5, 7, 9, 2, ink); p.R(13, 7, 1, 4, ink);
                p.R(6, 5, 2, 2, ink); p.R(9, 6, 4, 1, ink);
                break;
            case "booking":
                p.R(5, 4, 8, 7, ink); p.R(6, 3, 1, 2, field); p.R(11, 3, 1, 2, field);
                p.R(6, 6, 6, 1, field); p.R(7, 8, 2, 2, field);
                break;
            case "linen":
                p.R(5, 7, 8, 4, ink); p.R(8, 3, 2, 5, field); p.R(8, 3, 2, 4, ink);
                p.R(8, 9, 2, 1, field);
                break;
            case "wash":
                p.R(6, 6, 7, 5, ink); p.R(6, 7, 7, 1, field);
                p.R(5, 3, 1, 3, ink); p.R(4, 4, 3, 1, ink); p.R(11, 3, 2, 2, ink);
                break;
            case "repair":
                p.Line(5, 10, 11, 4, ink); p.Line(6, 10, 12, 4, ink);
                p.R(10, 3, 2, 4, ink); p.R(11, 5, 4, 2, ink);
                break;
        }
    });
}
