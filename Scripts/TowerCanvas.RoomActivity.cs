using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // All coordinates are local to the same furniture modules as PaintInterior.
    // These are tiny overlays. There are no independent timers or offscreen nodes.
    private void DrawOperatingDetails(CanvasItem surface, RoomPresentation view, int x, int b, int w)
    {
        if (view.State is RoomVisualState.Maintenance or RoomVisualState.Dirty
            or RoomVisualState.Cleaning or RoomVisualState.Reserved or RoomVisualState.Vacant) return;
        long id = view.Room.Id;
        bool busy = view.State == RoomVisualState.Busy;
        int pulse = RoomPhase(id, 12, 4);
        switch (view.Room.DefinitionId)
        {
            // The seated worker bindings light their own office monitors.
            case "studio" or "hotel-room" or "condo" when view.VisitorsInside > 0:
                int lamp = x + w - (view.Room.DefinitionId == "hotel-room" ? 11 : 16);
                Rect(surface, lamp - 5, b - 25, 10, 5, "ffda84");
                Rect(surface, lamp - 4, b - 24, 8, 4, "fff6c1");
                Rect(surface, lamp - 8, b - 19, 16, 5, "ffcf731c");
                break;
            case "cafe" when view.Workload > 0:
                Rect(surface, x + 12, b - 23, 3, 1, "baffc7");
                for (int i = 0; i < (view.Workload > 1 ? 2 : 1); i++)
                {
                    int lift = (pulse + i * 2) % 4;
                    Rect(surface, x + 16 + i * 5 + lift % 2, b - 28 - lift * 2, 2, 3, "fff7dccc");
                    Rect(surface, x + 17 + i * 5, b - 31 - lift * 2, 2, 2, "fff7dc99");
                }
                break;
            case "shop" when view.Workload > 0:
                Rect(surface, x + w - 23, b - 25, 11, 6, "326561");
                Rect(surface, x + w - 22, b - 24, 5 + pulse, 1, "b1ffc5");
                Rect(surface, x + w - 22, b - 22, 3, 1, "77d8c6");
                Rect(surface, x + w - 10, b - 16 - pulse, 4, 2 + pulse, "f9eed1");
                break;
            case "public-restroom" when view.VisitorsInside > 0:
                Rect(surface, x + 31, b - 23 + pulse, 1, 4, "c4f6ff");
                Rect(surface, x + 9, b - 32, 7, 3, "9f3934");
                Rect(surface, x + 10, b - 31, 5, 1, "fffbe3");
                break;
            case "lobby" when view.Inside > 0:
                // The only entrance stays on the ground, regardless of hall height.
                int gap = busy ? 5 : 2;
                Rect(surface, x + Bay / 2 - gap, b - 27, gap * 2 + 1, 25, "182638");
                Rect(surface, x + Bay / 2 - gap, b - 27, 1, 25, "ecb968");
                Rect(surface, x + Bay / 2 + gap, b - 27, 1, 25, "ecb968");
                Rect(surface, x + Bay / 2 - 3, b - 31, 7, 1, "afffdb");
                break;
            case "atrium" when view.Inside > 0:
                for (int i = 0; i < (busy ? 5 : 2); i++)
                    Rect(surface, x + 21 + i * 27, b - 23, 7, 2, "fff2ad");
                break;
            case "cinema" when view.VisitorsInside > 0:
                int frame = RoomPhase(id, 18, 12);
                int film = OwnerGame.Session.OperationFor(id)!.Film;
                surface.DrawTexture(Screening(frame, film), new(x + 10, b - 39));
                break;
            case "event-hall" when view.VisitorsInside > 0:
                Rect(surface, x + 12, b - 36, 41, 18, "513357");
                for (int i = 0; i < (busy ? 7 : 4); i++)
                {
                    int height = 3 + (i * 3 + pulse * 2) % 10;
                    Rect(surface, x + 15 + i * 5, b - 20 - height, 3, height, i % 2 == 0 ? "ef996a" : "f9d784");
                }
                break;
            case "utility-room" when view.Workload > 0:
                int modules = view.WorkCapacity == 0 ? 1 :
                    Math.Clamp((view.Workload * 4 + view.WorkCapacity - 1) / view.WorkCapacity, 1, 4);
                for (int i = 0; i < modules; i++)
                {
                    int column = x + 13 + 22 * i;
                    Rect(surface, column + 2, b - 23, 3, 2, "baffe3");
                    Rect(surface, column + 6, b - 23, 4, 2, pulse == i ? "fff6b8" : "80c99c");
                    surface.DrawTexture(PlantRotor((RoomPhase(id, 7, 4) + i) % 4), new(column, b - 16));
                }
                break;
            case "service-room" when view.Workload > 0:
                // Dispatch board, since cleaners on a call are not in the depot.
                for (int i = 0; i < Math.Min(6, view.Workload); i++)
                    Rect(surface, x + 9 + i * 6, b - 42, 4, 3, pulse == i ? "ffffce" : "fbc05e");
                break;
            case "parking" when view.Workload > 0:
                Rect(surface, x + 8, b - 34, 3, 2, busy ? "f6ba62" : "92e3aa");
                break;
            case "subway" when view.Inside > 0:
            case "dock" when view.Inside > 0:
                for (int i = 0; i < (busy ? 4 : 2); i++)
                {
                    int start = x + 7 + 7 * i;
                    Rect(surface, start, b - 44, 4, 1, i == pulse ? "fff5ba" : "8ecab9");
                    Rect(surface, start + 3, b - 45, 1, 3, "d7ebd8");
                }
                break;
            // Staffing and advertising receipts aren't live guard or viewer counts.
            // These rooms only animate actual service visits in the people pass.
            case "security-room" or "billboard":
                break;
        }
    }

    private Texture2D PlantRotor(int frame) => Art($"intake-{frame}", 13, 13, p =>
    {
        p.Oval(6, 6, 6, 6, "263645"); p.Oval(6, 6, 5, 5, "41555c");
        for (int i = 0; i < 3; i++)
        {
            float angle = (frame + 4 * i) * Mathf.Tau / 12;
            int dx = Mathf.RoundToInt(Mathf.Cos(angle) * 4);
            int dy = Mathf.RoundToInt(Mathf.Sin(angle) * 4);
            p.Line(6, 6, 6 + dx, 6 + dy, "89b8b0"); p.R(5 + dx, 5 + dy, 3, 3, "689997");
        }
        p.Oval(6, 6, 1, 1, "cfceaf");
    });

    private Texture2D Screening(int frame, int film) => Art($"screening-{film}-{frame}", 45, 22, p =>
    {
        p.R(0, 0, 45, 22, film % 2 == 0 ? "94c3ce" : "dd8981");
        p.Oval(31, 7, 4, 4, "fff1b0");
        for (int i = 0; i < 45; i++)
        {
            int peak = 8 - Math.Abs(i % 16 - 8);
            p.R(i, 17 - peak, 1, peak, "536389");
        }
        p.R(0, 16, 45, 6, "2b4a69"); p.R(26, 17, 7, 1, "ffdb97"); p.R(29, 19, 6, 1, "e3af83");
        for (int k = -1; k <= 1; k++)
        {
            int sx = 4 * frame - 4 + 48 * k;
            p.R(sx, 17, 9, 2, "263545"); p.R(sx + 4, 11, 1, 6, "483a4b");
            for (int dx = 0; dx < 4; dx++) p.R(sx + 5 + dx, 11 + dx, 1, 5 - dx, "fff6c7");
        }
    });

    private void DrawParkedVehicles(CanvasItem surface, int x, int b, RoomPresentation view)
    {
        // Four foreground bays are a sample of the logical vehicle count.
        for (int i = 0; i < Math.Min(view.Workload, 4); i++)
        {
            int paint = (int)((view.Room.Id + i) % 4);
            var car = Art($"parked-{paint}", 38, 21, p =>
            {
                string body = paint switch { 0 => "c85b41", 1 => "dbd8cb", 2 => "3d779e", _ => "deb559" };
                p.R(1, 18, 36, 3, "2e3344"); p.R(2, 8, 34, 10, "202433");
                p.R(3, 8, 32, 8, body); p.R(7, 4, 21, 6, body); p.R(10, 2, 15, 3, body);
                p.R(10, 4, 16, 5, "213a51"); p.R(11, 4, 6, 4, "8cabb7"); p.R(19, 4, 5, 4, "64829b");
                p.R(18, 4, 1, 5, body); p.Line(25, 4, 29, 8, body);
                p.R(4, 10, 29, 1, "f0d7b1"); p.R(1, 11, 3, 2, "b02c37"); p.R(32, 11, 4, 2, "fff0bc");
                p.R(3, 15, 33, 1, "5b5255"); p.R(14, 11, 3, 1, "374054");
                foreach (int wheel in new[] { 9, 28 })
                {
                    p.Oval(wheel, 16, 4, 4, "191f2a"); p.Oval(wheel, 16, 2, 2, "8c98a2");
                    p.R(wheel, 15, 1, 2, "35404b");
                }
            });
            surface.DrawTexture(car, new(x + 6 + i * 46, b - 21), RoomLight(view));
        }
    }
}
