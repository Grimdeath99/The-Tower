using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

// Cutaways share their 40x48 layout with the agent layer. Live textures carry
// only the fixtures, on-duty desk staff and staff who have not left on a job.
internal static partial class ServiceArt
{
    private readonly record struct Key(string Id, bool Tower, int Phase, string State, int Staff, int Seats, int Jobs);
    private static readonly Dictionary<Key,Texture2D> Frames = [];

    internal static int PreviewFrame(FacilityDefinition d, double seconds) =>
        (int)(seconds * (d.Id is "laundromat" or "central-laundry" ? 7 : 4)) & 7;

    internal static Texture2D Preview(FacilityDefinition d, int frame = 0, string state = "quiet",
        int[]? slots = null, int? staff = null)
    {
        var v = d.Service!;
        int count = state switch { "busy" => v.Capacity, "some" => Math.Max(1,v.Capacity/2), _ => 0 };
        int mask = (1 << count)-1;
        if (slots != null && count > 0)
        {
            mask = 0;
            foreach (int i in slots)
                if (i>=0 && i<v.Capacity) mask |= 1<<i;
        }
        // Busy operations display lit dispatch indicators, never fictitious customers.
        int jobs = v.IsOperations ? mask : 0;
        int available = staff ?? (state == "quiet" ? v.InitialStaff : Math.Max(0,v.Staff-System.Numerics.BitOperations.PopCount((uint)jobs)));
        return Draw(v,false,frame,state,available,v.IsOperations?0:mask,jobs,slots==null && staff==null);
    }

    internal static Texture2D Interior(ServiceDefinition v, int frame, string state, int staff, int work, int stations=0) =>
        Draw(v,true,frame,state,staff,stations,v.IsOperations ? (1<<Math.Clamp(work,0,v.Capacity))-1 : 0,true);

    private static Texture2D Draw(ServiceDefinition v, bool tower, int frame, string state, int staff, int seats, int jobs, bool cache)
    {
        if (state is "vacant" or "construction" or "closed") staff = 0;
        if (state is not ("some" or "busy")) { frame = 0; jobs = 0; }
        if (tower && state == "closed") state = "quiet"; // The live gate is a separate layer.
        var key = new Key(v.Id,tower,frame & 7,state,Math.Clamp(staff,0,v.Staff),seats,jobs);
        if (cache && Frames.TryGetValue(key,out var texture)) return texture;
        using var pixels = new TowerCanvas.PixelArt(v.Width*40,v.Height*48);
        var painter = new Painter(pixels,key);
        painter.Draw(v);
        if (tower) painter.Project();
        var result = pixels.Finish();
        if (cache) Frames.Add(key,result);
        return result;
    }

    internal static Vector2 Marker(FacilityDefinition d,int slot) => Place(d.Id,slot);

    // Every floor uses private internal space. None of these markers is a door.
    private static Vector2 Place(string id,int i) => id switch
    {
        "first-aid-room" => new(41+48*i,42),
        "dental-office" or "eye-clinic" => new(37+42*i,42),
        "family-clinic" or "physiotherapy" => new(35+32*i,42),
        "medical-center" => new(39+40*(i%5),90-48*(i/5)),
        "daycare" => new(34+26*i,42),
        "tutoring-room" => new(31+27*i,42),
        "language-school" => new(30+25*i,42),
        "computer-lab" => new(29+29*i,42),
        "art-school" => new(30+25*i,42),
        "continuing-education" => new(36+29*(i%8),90-48*(i/8)),
        "information-desk" => new(41+50*i,42),
        "post-office" => new(39+40*i,42),
        "parcel-lockers" => new(18+38*i,42),
        "bank-branch" => new(37+41*i,42),
        "laundromat" => new(27+29*i,42),
        "civic-center" => new(42+51*(i%4),90-48*(i/4)),
        "security-room" or "service-room" => new(34+52*i,42),
        "maintenance-shop" or "central-laundry" => new(36+64*i,42),
        "recycling-center" => new(42+76*i,42),
        "tower-service-center" => new(48+70*(i%3),138-48*(i/3)),
        _ => throw new ArgumentOutOfRangeException(nameof(id),id,"Missing service marker")
    };

    internal static bool Seated(string id) => id is "first-aid-room" or "dental-office" or "eye-clinic" or
        "family-clinic" or "medical-center" or "daycare" or "tutoring-room" or "language-school" or
        "computer-lab" or "continuing-education" or "civic-center";

    private sealed partial class Painter(TowerCanvas.PixelArt pixels,Key key) : CutawayPainter(pixels,key.Tower)
    {
        private const string Pearl = "e9f4e3", Lagoon = "24747e", Spruce = "184a61", Teal = "3ebcae",
            Paper = "fff4c9", Plum = "69406a", Bronze = "a85d44", Butter = "ffdf83";
        private readonly int f = key.Phase;
        private readonly bool live = key.State is "busy" or "some";

        internal void Draw(ServiceDefinition v)
        {
            if (key.State is "construction" or "vacant")
            {
                Shell(key.State == "construction");
                return;
            }
            switch(v.Group)
            {
                case "Healthcare": Healthcare(v.Capacity); break;
                case "Education": Education(v.Capacity); break;
                case "Convenience": Convenience(v.Capacity); break;
                case "Operations": Operations(v.Capacity); break;
                default: throw new ArgumentOutOfRangeException(nameof(v));
            }
            for (int i=0;i<v.Capacity;i++)
            {
                if ((key.Seats & (1<<i)) == 0) continue;
                var point = Place(v.Id,i);
                if (v.Id=="daycare") Child((int)point.X,(int)point.Y,i);
                else if (!key.Tower) Figure((int)point.X,(int)point.Y,i,null,Seated(v.Id));
            }
            FinishFrame(key.State=="closed");
        }

        protected override void Builder(int x,int y,int index) => Figure(x,y,index,Gold);
        private void Figure(int x,int y,int i,string? uniform,bool seated=false,bool left=false)
        {
            int dir=left?-1:1, top=y-(seated?18:21), wave=live?Wave(f+i):0;
            string face = (i%4) switch {0=>"fcc69b",1=>"cd8259",2=>"ffddac",_=>"ac644b"};
            string hair=i%3==0?"623643":Ink, coat=uniform??Colors[(i+2)%8];
            R(x-3,top,7,6,Ink); R(x-2,top+1,5,5,face); R(x+dir,top+3,1,1,Ink);
            R(x-3,top-1,6,3,hair); R(x-(dir==1?3:-2),top+1,2,4,hair);
            if (i%3==1) { R(x-4,top,3,7,hair); R(x-3,top-2,7,3,hair); }
            if (i%3==2) { R(x-4,top-2,6,3,Bronze); R(x-3,top,4,2,Bronze); }
            if (uniform!=null)
            {
                R(x-3,top-1,7,2,uniform); R(x-3,top+1,7,1,Steel);
                R(x+dir,top-1,1,2,White);
            }
            Box(x-3,top+6,7,8,coat);
            R(x-2,top+7,2,2,White);
            int hand=top+10+wave;
            if (live && uniform==null)
            {
                if (key.Id is "post-office" or "parcel-lockers") Parcel(x+3,hand-3,8,7);
                if (key.Id is "tutoring-room" or "continuing-education" or "language-school" or "civic-center" or "bank-branch")
                {
                    Box(x+3,hand-5,6,7,Paper);
                    R(x+5,hand-3,3,1,Steel);
                }
                if (key.Id=="art-school")
                {
                    L(x+6,hand,x+9,hand-5,Ink);
                    R(x+8,hand-6,3,2,i%2==0?Blue:Bronze);
                }
                if (key.Id=="physiotherapy")
                {
                    hand=top+1+wave*2;
                    L(x,top+8,x-6,hand,face);
                }
            }
            L(x,top+8,x+dir*6,hand,face);
            if (seated)
            {
                R(x-2,y-6,5,3,Navy);
                R(left?x-5:x,y-5,6,2,Ink); R(x+dir*4,y-4,2,4,Ink);
            }
            else
            {
                R(x-2,y-8,2,8,Ink); R(x+1,y-8,2,8,Navy); R(x-2,y-1,6,1,Ink);
            }
        }

        private void Floor(int y,string wall,string trim,string floor)
        {
            R(0,y-44,w,48,wall); R(0,y-44,w,4,Ink);
            R(0,y-40,w,1,trim); R(0,y-10,w,3,Navy); R(0,y-8,w,11,floor);
            for (int x=4;x<w;x+=16)
            {
                R(x,y-38,1,28,trim); R(x+1,y-38,1,28,Silver);
                L(x,y-7,x-5,y+1,trim);
                R(x+4,y-39,10,2,Pearl); R(x+5,y-39,7,1,White);
            }
            R(0,y-5,w,1,trim); R(0,y+1,w,1,Navy); R(0,y+2,w,2,Ink);
        }

        private void Counter(int x,int y,int index,string coat,string front)
        {
            if (index<key.Staff) Figure(x,y,index,coat,false,x>mid);
            Box(x-9,y-12,19,12,front); R(x-8,y-11,17,2,Pearl);
            R(x-6,y-7,10,1,Gold); R(x-6,y-5,6,1,Silver);
            Box(x+1,y-17,7,6,Spruce); R(x+2,y-16,5,3,Ice);
            if (live && index<key.Staff)
            {
                R(x+2,y-15,1+(index+f)%5,1,Blue);
                int lift=Math.Max(0,Wave(f+index))*2;
                R(x-7,y-14-lift,4,4,Paper);
                R(x-7,y-13-lift,3,1,Steel);
                R(x-4,y-13-lift,2,2,"ffcc95");
            }
        }

        private void Plant(int x,int y)
        {
            for(int i=-2;i<=2;i++)
            {
                int top=y-23+Math.Abs(i)*3;
                L(x,y-5,x+i*2,top,Ink);
                O(x+i*2,top,2,4,i%2==0?Teal:Lagoon);
                R(x+i*2,top-3,1,4,Mint);
            }
            Box(x-5,y-9,11,9,Oak); R(x-4,y-8,9,2,Gold);
        }

        private void Pane(int x,int y,int width)
        {
            Box(x,y,width,21,"76bdcc"); R(x+1,y+8,width-2,10,"f2bd92");
            for(int u=2;u<width-4;u+=4)
            {
                int high=2+(u*7+x)%8;
                R(x+u,y+19-high,4,high,Steel); R(x+u+1,y+20-high,1,1,White);
            }
            L(x+3,y+10,x+10,y+3,Ice); R(x+width/2,y,1,21,Navy);
            R(x,y+5,width,1,Spruce); R(x,y+20,width,2,Pearl);
        }
    }
}
