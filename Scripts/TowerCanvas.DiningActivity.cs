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
        if (_roomSession != OwnerGame.Session || _observedLedger > entries.Count)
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
        int edge = 22 + (w - 22)*progress/18;
        // A blueprint sweep reveals the counter then the table modules.
        Rect(x+edge,y+11,w-edge,h-12,"142943ca");
        for (int i = w-10; i>edge; i -= 22)
        {
            Rect(x+i-6,y+h-14,10,9,"a0734b"); Rect(x+i-2,y+h-14,2,9,"ffe0a2");
            Rect(x+i-6,y+h-14,10,1,"dfb780");
        }
        Rect(x+edge,y+11,1,h-12,"adf3ff");
        Rect(x+edge-1,y+17+progress%6*4,3,3,"ffffdd");
    }

    private Texture2D DiningPlate(string id) => Art($"plate-{id}", 14, 14,
        p => DiningArt.Dish(p, id, 7, 11));

    private void DrawDiningService(CanvasItem surface, RoomPresentation view, int x, int b, int w, string mode)
    {
        var room = view.Room;
        string id = room.DefinitionId;
        int beat = RoomPhase(room.Id, 10, 8);
        int preparing = 0;
        foreach (var order in OwnerGame.Session.DiningOrdersFor(room.Id))
        {
            if (order.Stage == "Preparing") preparing++;
            if (order.Stage == "Ready" && !order.AtTable)
            {
                if (order.Channel == "Pickup" && id == "pizza-kitchen")
                {
                    Rect(surface,x+38,b-22,13,4,"e69e4e"); Rect(surface,x+37,b-23,15,2,"fff2d6");
                }
                else surface.DrawTexture(DiningPlate(id),new(x+35,b-30));
            }
            if (order.Seat < 0) continue;
            var (sx, inset, left) = DiningArt.Place(w, order.Seat);
            int tx = x + sx + (left ? -6 : 6), ty = b - 15 - (inset - 8);
            switch (order.Stage)
            {
                case "Clearing":
                    Rect(surface,tx-5,ty-1,10,2,"ebe0bd");
                    Rect(surface,tx-3+beat%4,ty-3,4,3,"7cc4c1");
                    break;
                case "Eating":
                    if (id == "korean-barbecue" || id == "hot-pot-restaurant")
                    {
                        Rect(surface,tx-4,ty-1,9,1,beat%2==0 ? "ff6b39" : "ffbc4c");
                        Rect(surface,tx+beat%3,ty-9-beat%4,2,4,"fff5cfb0");
                    }
                    if (id == "chefs-tasting-room")
                    {
                        // Animate courses against the actual meal interval. Serving
                        // another plate never calls the settlement path.
                        long span = Math.Max(1L, order.ReleaseAt-order.ServedAt);
                        int course = (int)Math.Clamp(3*(OwnerGame.Session.Tick-order.ServedAt)/span,0L,2L);
                        Rect(surface,tx-4,ty,9,1,"fff5e0");
                        Rect(surface,tx-2,ty-2,5,2,course switch { 0=>"84dd69", 1=>"d4794e", _=>"ff91b5" });
                        Rect(surface,tx,ty-4,2,2,"ffe39d");
                    }
                    else surface.DrawTexture(DiningPlate(id),new(tx-7,ty-11));
                    break;
                case "Ready" when order.AtTable:
                    float delivery = RoomMotion ? Math.Clamp((OwnerGame.Session.Tick-order.ReadyAt)/30f,0f,1f) : 1f;
                    int at = x+44+(int)((tx-x-44)*delivery);
                    Rect(surface,at-8,ty-5,16,2,"c0e0e0");
                    surface.DrawTexture(DiningPlate(id),new(at-7,ty-17));
                    break;
                default:
                    if (order.Stage is "Queue" or "Preparing" or "Ready")
                    {
                        Rect(surface,tx-2,ty-4,5,4,"fff3cc");
                        Rect(surface,tx-1,ty-3,3,1,order.AtTable ? "6db76f" : "cc594a");
                    }
                    break;
            }
        }
        if (preparing == 0) return;
        // Payroll in this game represents a shift, not individual kitchen NPCs.
        // Animate the working tools and hands at the station only during real prep.
        surface.DrawTexture(Art($"prep-{id}-{beat}", 33, 22,
            p => DiningArt.Prepare(p, id, beat)), new(x+21,b-40));
        for (int i=0;i<Math.Min(6,preparing);i++)
            Rect(surface,x+25+i*4,b-11,3,2,i%2==0 ? "78ffcc" : "fff293");
        if (mode == "Counter" && id is "conveyor-sushi" or "tower-canteen")
        {
            int length = w-64;
            for(int i=0;i<Math.Min(preparing,4);i++)
                surface.DrawTexture(DiningPlate(id),new(x+49+(i*29+RoomPhase(room.Id,3,length))%length,b-27));
        }
    }

    private static partial class DiningArt
    {
        public static void Prepare(PixelArt p, string id, int frame)
        {
            int lift = Math.Min(frame,8-frame);
            int side = frame < 4 ? frame : 7-frame;
            string filling = Palettes[id].Filling;
            void R(int x,int y,int w,int h,string c) => p.R(x,y,w,h,c);
            void Hand(int x,int y)
            {
                p.Line(30,10,x,y,Ink); p.Line(30,9,x,y-1,White); p.Line(30,8,x,y-2,White);
                R(x-2,y-2,4,3,"df9d67");
            }
            void Steam(int cx,int cy)
            {
                for (int i=0; i<2; i++)
                {
                    int d=(frame+4*i)%8;
                    R(cx+i*5+d%2,cy-d,2,3,"fffbddd5"); R(cx+i*5+1-d%2,cy-d-2,2,2,"fffbdd99");
                }
            }
            switch (id)
            {
                case "espresso-kiosk" or "neighbourhood-coffee-shop":
                    if (frame<5) R(7,15,1,1+lift,"e79945");
                    else { R(5+3*(frame-5),18,5,3,White); R(6+3*(frame-5),18,3,1,filling); }
                    Steam(12,9); break;
                case "pizza-kitchen":
                    R(5,16,14,4,"f05d21"); R(7,15-lift,3,5+lift,"ff9b21"); R(12,17-lift,4,3+lift,Gold);
                    R(10+2*side,19,16,1,Steel); R(8+2*side,17,11,2,Gold); R(10+2*side,17,3,1,"cc492b");
                    Hand(22+2*side,19); break;
                case "chefs-tasting-room" or "skyline-brasserie" or "levantine-mezze-house" or "afternoon-tea-lounge":
                    Hand(16+side,10+lift);
                    p.Line(16+side,11+lift,16,14+lift,Steel); R(15,14+lift,2,1,"aadc5d"); break;
                case "rice-bowl-counter" or "curry-house" or "hot-pot-restaurant":
                    Hand(20,8+lift); p.Line(9+2*side,11+lift,21,8+lift,Steel);
                    p.Oval(9+2*side,12+lift,3,2,White); R(7+2*side,11+lift,4,1,filling);
                    Steam(13,11); break;
                case "noodle-bar":
                    R(6,11-lift,14,1,"70362a"); R(7,9-lift,14,1,"87432a");
                    for(int i=0;i<3;i++) R(7+i*2,10-lift,1,6+lift,Gold);
                    Hand(20,11-lift); Steam(4,9); break;
                case "dumpling-kitchen":
                    R(4,9-lift,8,2,Gold); R(6,7-lift,4,2,"bb7742"); Steam(4,12); break;
                case "sandwich-deli" or "breakfast-cafe":
                    R(5,12-lift,12,4,Gold); R(6,12-lift,10,1,White);
                    if (id=="sandwich-deli") R(3,8+lift,18,2,Steel);
                    break;
                case "pasta-trattoria" or "garden-bistro":
                    for (int i=0;i<5;i++) R(6+3*i,11-lift-i%3,2,2,i%2==0?filling:"ff7252");
                    Hand(23,11-lift); break;
                case "juice-and-smoothie-bar" or "bubble-tea-shop":
                    R(14+side%2,8+lift,6,9,White); R(15+side%2,10+lift,4,6,filling); R(15,13+lift,2,1,Ink);
                    Hand(20,12+lift); break;
                case "pour-over-coffee-house" or "matcha-stand":
                    R(7+side,10,1,7,Gold); R(5+side,15,7,3,filling);
                    p.Line(8+side,11,15+side,7,Steel); Hand(15+side,7); break;
                case "gelato-parlour" or "patisserie-cafe" or "parfait-and-dessert-lounge":
                    p.Oval(14+side,13-lift,3,2,filling);
                    p.Line(15+side,14-lift,22,10-lift,Steel); Hand(22,10-lift); break;
                case "taco-counter" or "crepe-cafe" or "conveyor-sushi" or "tower-canteen":
                    R(7+2*side,14,11-lift,3,filling); R(8+2*side,13,8,1,"a3d655"); Hand(17+side,12); break;
                default:
                    Steam(5,11); R(14,15-lift,7,1,Steel); R(14,13-lift,7,2,filling);
                    p.Line(20,15-lift,25,11-lift,Steel); Hand(25,11-lift); break;
            }
        }
    }
}
