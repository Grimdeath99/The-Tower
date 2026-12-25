using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // Instant construction has no gameplay timer. Observe only new commands on the
    // current world. A loaded tower, or a camera moved back to it, never replays them.
    private int _observedLedger;
    private readonly Dictionary<long, long> _fitting = new();
    private void ObserveFurnishing()
    {
        var world = OwnerGame.Session.World;
        var entries = world.Ledger;
        if (_roomSession != OwnerGame.Session.RuntimeIdentity || _observedLedger > entries.Count)
        {
            _fitting.Clear();
            _observedLedger = entries.Count;
        }
        long tick = OwnerGame.Session.Tick;
        foreach (var (room, start) in _fitting)
            if (tick >= start + 18) _fitting.Remove(room);
        while (_observedLedger < entries.Count)
        {
            var entry = entries[_observedLedger++];
            if (entry.Category == "Construction.Room" && entry.EntityId is long id &&
                world.UsesSimulationTimestamp(entry) && tick - entry.TimestampTicks < 18)
                _fitting[id] = entry.TimestampTicks;
        }
    }

    private void DrawDiningAssembly(RoomPresentation view, int x, int y, int w, int h)
    {
        if (!RoomMotion || view.Inside > 0 || !_fitting.TryGetValue(view.Room.Id, out long start)) return;
        int progress = (int)(OwnerGame.Session.Tick - start);
        int edge = 22 + (w - 22) * progress / 18;
        // A blueprint sweep reveals the counter then the table modules.
        DrawTextureRect(RoomSprites.Get("props-states", "sweep"), new Rect2(x + edge, y + 11, w - edge, h - 12), false);
        var crate = RoomSprites.Get("props-states", "crate");
        for (int i = w - 10; i > edge; i -= 22)
            DrawTexture(crate, new(x + i - 6, y + h - 14));
        DrawTextureRect(RoomSprites.Get("props-states", "beam"), new Rect2(x + edge, y + 11, 1, h - 12), false);
        DrawTexture(RoomSprites.Get("props-states", "spark"), new(x + edge - 1, y + 17 + progress % 6 * 4));
    }

    private void DrawDiningService(CanvasItem surface, RoomPresentation view, int x, int b, int w, string mode)
    {
        void Prop(string variant, int px, int py) =>
            surface.DrawTexture(RoomSprites.Get("props-dining", variant), new Vector2(px, py));

        var room = view.Room;
        // Reuse the kitchen tools and plates sized for the same counter pass.
        string id = OwnerGame.Catalog.Get(room.DefinitionId).Local?.Role switch
        {
            "Café" => "neighbourhood-coffee-shop",
            "Restaurant" => "family-diner",
            _ => room.DefinitionId
        };
        int beat = RoomPhase(room.Id, 10, 8);
        int preparing = 0;
        foreach (var order in OwnerGame.Session.DiningOrdersFor(room.Id))
        {
            if (order.Stage == "Preparing") preparing++;
            if (order.Stage == "Ready" && !order.AtTable)
            {
                if (order.Channel == "Pickup" && id == "pizza-kitchen")
                    Prop("pickup-pizza", x + 37, b - 23);
                else Prop("plate-" + id, x + 35, b - 30);
            }
            if (order.Seat < 0) continue;
            var (sx, inset, left) = DiningArt.Place(w, order.Seat);
            int tx = x + sx + (left ? -6 : 6), ty = b - 15 - (inset - 8);
            switch (order.Stage)
            {
                case "Clearing":
                    Prop($"clear-{beat % 4}", tx - 5, ty - 3);
                    break;
                case "Eating":
                    if (id is "korean-barbecue" or "hot-pot-restaurant")
                        Prop($"steam-{beat}", tx - 4, ty - 12);
                    if (id == "chefs-tasting-room")
                    {
                        // Animate courses against the actual meal interval.
                        long span = Math.Max(1L, order.ReleaseAt - order.ServedAt);
                        int course = (int)Math.Clamp(3 * (OwnerGame.Session.Tick - order.ServedAt) / span, 0L, 2L);
                        Prop($"course-{course}", tx - 4, ty - 4);
                    }
                    else Prop("plate-" + id, tx - 7, ty - 11);
                    break;
                case "Ready" when order.AtTable:
                    float delivery = RoomMotion ? Math.Clamp((OwnerGame.Session.Tick - order.ReadyAt) / 30f, 0f, 1f) : 1f;
                    int at = x + 44 + (int)((tx - x - 44) * delivery);
                    Prop("tray", at - 8, ty - 5);
                    Prop("plate-" + id, at - 7, ty - 17);
                    break;
                default:
                    if (order.Stage is "Queue" or "Preparing" or "Ready")
                        Prop(order.AtTable ? "ticket-1" : "ticket-0", tx - 2, ty - 4);
                    break;
            }
        }
        if (preparing == 0) return;
        // Animate the working tools and hands only during real prep.
        Prop($"prep-{id}-{beat}", x + 21, b - 40);
        for (int i = 0; i < Math.Min(6, preparing); i++)
            Prop(i % 2 == 0 ? "light-0" : "light-1", x + 25 + i * 4, b - 11);
        if (mode == "Counter" && id is "conveyor-sushi" or "tower-canteen")
        {
            int length = w - 64;
            int offset = RoomPhase(room.Id, 3, length);
            for (int i = 0; i < Math.Min(preparing, 4); i++)
                Prop("plate-" + id, x + 49 + (i * 29 + offset) % length, b - 27);
        }
    }
}
