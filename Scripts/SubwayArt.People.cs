using Godot;

namespace VerticalDistrict.Game;

internal static partial class SubwayArt
{
    // Both paths follow the steps and half-landings on the station layer.
    private static int StairX(int side, int level, int distance) =>
        side == 0 ? 217 - level * 77 - distance : 427 + level * 77 + distance;
    private static int Drop(int d) => d < 32 ? d : d < 45 ? 32 : d - 13;

    // Avoid formatting a key for every passing commuter on every draw.
    private static readonly Texture2D?[,,] Walkers = new Texture2D?[16, 2, 5];
    private static Texture2D Commuter(int style, bool left, int step) =>
        Walkers[style, left ? 1 : 0, step] ??=
            RoomSprites.Get("subway", $"rider-{style}-{(left ? "left" : "right")}-{step}");

    private static void DrawTravellers(CanvasItem surface, Vector2 origin, string city, int t, int busy, bool still, Color tint)
    {
        if (busy<=1)
        {
            surface.DrawTexture(Handrails(city),origin,tint);
            return;
        }
        bool rush=busy==3;
        void Rider(int x,int y,int id,bool left,bool walking=true)
        {
            int step=!walking || still ? 4 : (t/9+id)%4;
            surface.DrawTexture(Commuter(id%16,left,step),origin+new Vector2(x-8,y-29),tint);
        }
        int count=rush ? 36 : 8;
        // A single closed path through both flights and their landings.
        // Match the stair profile exactly, including the flat half-landings.
        for(int i=0;i<count;i++)
        {
            int d=(t*1036/600 + i*1036/count + 13*i%19)%1036;
            if(d<210) Rider(217+d,49,i,false);
            else if(d<364 || d>=882)
            {
                int side=d<364 ? 1:0, run=side==1 ? d-210 : 1036-d;
                int level=Math.Min(1,run/77), k=run-level*77;
                Rider(StairX(side,level,k),49+level*64+Drop(k),i,false);
            }
            else Rider(581-(d-364),177,i,true);
        }
        surface.DrawTexture(Handrails(city),origin,tint);
        // Shorter, counter-flow journeys between the machines and fare gates.
        for(int i=0;i<(rush?9:3);i++)
        {
            int d=(t*9/5+i*113)%1080;
            Rider(52+Math.Min(d,1080-d),113,i+6,d>=540);
        }
        Rider(55,49,10,true,false);
        Rider(344,113,3,false,false);
        Rider(543,49,6,false,false);
        if(!rush) return;
        Rider(78,50,5,true,false);
        Rider(93,49,4,false,false);
        Rider(593,49,1,false,false);
        Rider(578,50,9,true,false);
        Rider(309,113,7,false,false);
        Rider(549,113,10,true,false);
        Rider(257,113,13,true,false);
        Rider(201,170,3,false,false);
        Rider(427,172,4,true,false);
    }
}
