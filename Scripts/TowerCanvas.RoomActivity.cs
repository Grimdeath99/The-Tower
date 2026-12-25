using VerticalDistrict.Core;
using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // Prop anchors are relative to the interior's left edge and floor line.
    private void DrawOperatingDetails(CanvasItem surface, RoomPresentation view, int x, int b, int w)
    {
        if (view.State is RoomVisualState.Maintenance or RoomVisualState.Dirty
            or RoomVisualState.Cleaning or RoomVisualState.Reserved or RoomVisualState.Vacant) return;

        void Prop(string variant, int dx, int dy) =>
            surface.DrawTexture(RoomSprites.Get("props-activity", variant), new Vector2(x + dx, b + dy));

        long id = view.Room.Id;
        bool busy = view.SpriteState == RoomVisualState.Busy;
        int pulse = RoomPhase(id, 12, 4);
        // The small television sits in the same position in both showroom sizes.
        // Frame zero is part of the room itself, including on reduced motion.
        if (view.Room.DefinitionId == "electronics" && pulse != 0)
        {
            int style = StoreStyle("electronics", view.Room.X, view.Room.Floor);
            surface.DrawTexture(RoomSprites.Get("electronics", $"screen-{style}-{pulse}"), new(x + 25, b - 36));
        }
        switch (view.Room.DefinitionId)
        {
            // The seated worker bindings light their own office monitors.
            case "hotel-room" when view.VisitorsInside > 0:
                Prop("lamp", w - 19, -25);
                break;
            case "cafe" when view.Workload > 0:
                Prop($"cafe-{Math.Min(2, view.Workload)}-{pulse}", 12, -37);
                break;
            case var _ when view.Profile.Activity == RoomActivityPolicy.Counter && view.Workload > 0:
                DrawShopService(surface, view, x, b, w, pulse);
                break;
            case "public-restroom" when view.VisitorsInside > 0:
                Prop($"restroom-{pulse}", 9, -32);
                break;
            case "lobby" when view.Inside > 0:
                // The only entrance stays on the ground, regardless of hall height.
                Prop(busy ? "lobby-2" : "lobby-1", Bay / 2 - 5, -31);
                break;
            case "atrium" when view.Inside > 0:
                for (int i = 0; i < (busy ? 5 : 2); i++) Prop("atrium", 21 + i * 27, -23);
                break;
            case "cinema" when view.VisitorsInside > 0:
                int frame = RoomPhase(id, 18, 12);
                int film = OwnerGame.Session.OperationFor(id)!.Film;
                Prop($"film-{film}-{frame}", 10, -39);
                break;
            case "event-hall" when view.VisitorsInside > 0:
                Prop($"event-{(busy ? 2 : 1)}-{pulse}", 12, -36);
                break;
            case "utility-room" when view.Workload > 0:
                int modules = view.WorkCapacity == 0 ? 1 :
                    Math.Clamp((view.Workload * 4 + view.WorkCapacity - 1) / view.WorkCapacity, 1, 4);
                int rotor = RoomPhase(id, 7, 4);
                for (int i = 0; i < modules; i++)
                {
                    int column = 13 + 22 * i;
                    Prop(pulse == i ? "plant-2" : "plant-1", column + 2, -23);
                    Prop($"rotor-{(rotor + i) % 4}", column, -16);
                }
                break;
            case "parking" when view.Workload > 0:
                Prop(busy ? "parking-2" : "parking-1", 8, -34);
                break;
            case "dock" when view.Inside > 0:
                Prop($"dock-{(busy ? 2 : 1)}-{pulse}", 7, -45);
                break;
        }
    }

    private void DrawParkedVehicles(CanvasItem surface, int x, int b, RoomPresentation view)
    {
        // Four foreground bays are a sample of the logical vehicle count.
        for (int i = 0; i < Math.Min(view.Workload, 4); i++)
        {
            int paint = (int)((view.Room.Id + i) % 4);
            var car = RoomSprites.Get("props-activity", $"parked-{paint}");
            surface.DrawTexture(car, new(x + 6 + i * 46, b - 21), RoomLight(view));
        }
    }
}
