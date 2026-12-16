using Godot;

namespace VerticalDistrict.Game;

internal static partial class SubwayArt
{
    private static readonly Dictionary<(int Style, bool Left, int Step), Texture2D> Walkers = [];
    private static readonly string[] Coats =
    [
        "28518f","24334b","d74342","058e76","243754","e9e9df","4f52bb","d28219",
        "3885bb","cb4385","223456","2a907c","36529d","865a99","e3d8c6","524055"
    ];
    private static readonly string[] Hair = ["181b28","382235","2c2333","683d32","232337","8f5431","181927","434257"];
    private static readonly string[] Skin = ["e49e73","f1bb8d","aa6245","f3bc8e","ba7954","e5a377","f3bb91"];

    // The local rail passengers live on the paid side of the gates. Tower
    // visitors and staff still use the game's ordinary actor and routing pass.
    private static Texture2D Commuter(int style,bool left,int step)
    {
        var key = (style, left, step);
        if (Walkers.TryGetValue(key,out var saved)) return saved;
        using var px = new TowerCanvas.PixelArt(17,29);
        void R(int x,int y,int w,int h,string ink) => px.R(left ? 17-x-w : x,y,w,h,ink);
        const string shoe = "14172a", trouser = "28324b", edge = "171932";
        string coat=Coats[style], face=Skin[(style*3)%Skin.Length], hair=Hair[style%Hair.Length];
        string shade=new Color(coat).Darkened(.4f).ToHtml(false), seam=new Color(coat).Lightened(.33f).ToHtml(false);
        bool skirt=style%4==2, bag=style%3==0, tie=style is 0 or 1 or 4 or 10;
        int stride=step switch {1=>4, 3=>-4, _=>0};
        int head=(stride!=0?1:0)+style%3;
        for(int leg=0;leg<2;leg++)
        {
            int dir=leg==0?-1:1;
            int rise=(step==0 && leg==0 || step==2 && leg==1)?3:0;
            int foot=8+dir*(stride==0?1:stride);
            for (int j=0;j<10-rise;j++)
            {
                int x=8+dir+((foot-8-dir)*j)/(9-rise);
                if (rise>0 && j<4) x++;
                R(x-1,18+j,2,1,skirt?face:leg==0?edge:trouser);
                if (!skirt && leg!=0) R(x,18+j,1,1,"515b78");
            }
            R(foot-1,27-rise,3,2,shoe);
            R(foot+2,28-rise,1,1,shoe);
        }
        R(5,head+8,7,11-head,edge);
        R(6,head+8,5,10-head,coat);
        R(6,head+8,5,1,seam);
        R(10,head+9,1,9-head,shade);
        if(skirt) {R(5,16,7,4,"343752");R(4,19,9,2,"343752");R(5,20,7,1,"565772");}
        if(tie) { R(9,head+8,2,4,"ffffff"); R(10,head+9,1,5,"de4555"); }
        if(bag)
        {
            R(3,head+9,4,8,edge);
            R(3,head+10,3,6,"985136");
            R(3,head+13,3,1,"e5a061");
        }
        for (int j=0;j<7;j++)
        {
            int x=7-stride*j/7;
            R(x-1,head+9+j,3,1,shade);
            R(x,head+9+j,2,1,coat);
        }
        int hand=7-stride;
        R(hand,head+16,2,2,face);
        if (tie || style==5)
        {
            R(hand-1,head+17,4,2,edge);
            R(hand-2,head+18,6,5,edge);
            R(hand-1,head+19,4,3,style==5?"ac6842":"5c4a4b");
            R(hand,head+19,2,1,"dc9e58");
        }
        R(8,head+6,2,3,"c87e62");
        R(6,head+1,6,6,hair);
        R(6,head,5,1,hair);
        R(5,head+1,2,5,hair);
        R(8,head+3,4,4,face);
        R(12,head+5,1,1,face);
        R(7,head+4,1,2,face);
        R(11,head+4,1,1,edge);
        R(7,head+1,3,1,new Color(hair).Lightened(.18f).ToHtml(false));
        if(skirt || style==9) R(5,head+5,2,6,hair);
        if(style==8 || style==11)
        {
            R(6,head,5,2,coat); R(6,head+1,8,1,shade);
        }
        return Walkers[key]=px.Finish();
    }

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
