using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

// Office, Leisure and Services share a 40 by 48 source grid and the same tower transform.
internal abstract class CutawayPainter(TowerCanvas.PixelArt pixels, bool tower)
{
    protected const string Ink = "171932", Steel = "688099", Silver = "abbfd1", Ice = "caf7fc", White = "fffadd",
        Cyan = "43dfeb", Blue = "2d79c7", Navy = "293553", Oak = "c57e4f", Wood = "693536",
        Gold = "ffbe4a", Red = "f74853", Pink = "ff78ae", Mint = "74ecbc", Wine = "7e284c";
    protected static readonly string[] Colors = [Red, Gold, Cyan, Pink, Mint, "b291fb", "f6844e", "cbf467"];
    protected readonly int w = pixels.Width, h = pixels.Height, mid = pixels.Width/2, b = pixels.Height-4;
    protected void R(int x, int y, int width, int height, string c) => pixels.R(x,y,width,height,c);
    protected void L(int x, int y, int u, int v, string c) => pixels.Line(x,y,u,v,c);
    protected void O(int x, int y, int rx, int ry, string c) => pixels.Oval(x,y,rx,ry,c);
    protected void Text(string s, int x, int y, string c) => TowerCanvas.DecorLettering(pixels,s,x,y,c);
    protected static int Wave(int t) => (t & 3) switch { 1 => 1, 3 => -1, _ => 0 };
    protected void Box(int x, int y, int width, int height, string c, string edge = Ink)
    {
        R(x,y,width,height,edge);
        R(x+1,y+1,width-2,height-2,c);
    }
    protected (string Text, int X, int Y, string Ink)? _sign;
    protected void DrawLabel(string label, int x, int y, string c)
    {
        if (tower) _sign = (label,x,y,c);
        else Lettering(label,x,y,c);
    }

    // The anisotropic bay transform would throw away entire columns of
    // three-pixel lettering. Letter the sign on the final grid instead.
    internal void Project()
    {
        TowerCanvas.ProjectCutaway(pixels);
        if (_sign is not { } s) return;
        int margin = s.Text.Length*2+7;
        int x = Math.Clamp(s.X*pixels.Width/w,margin,pixels.Width-margin-1);
        Lettering(s.Text,x,s.Y*pixels.Height/h,s.Ink);
    }

    protected void Lettering(string label, int x, int y, string c)
    {
        int side = label.Length*2+5;
        Box(x-side,y,side*2+1,10,Ink,c);
        Text(label,x,y+2,White);
    }

    protected void FinishFrame(bool closed)
    {
        if (closed)
        {
            // In play the host supplies lighting, transition and lock plaque.
            for (int x=0;x<w;x+=32)
            {
                R(x,b-31,2,31,"31405e");
                for (int y=b-32;y<b;y+=3) R(x,y,32,1,Ink);
            }
            DrawLabel("CLOSED",mid,b-23,Gold);
        }
        R(0,0,w,2,Ink);
        R(0,h-2,w,2,Ink);
        R(0,0,2,h,Navy);
        R(w-2,0,2,h,Navy);
    }

    protected void Shell(bool works)
    {
        Room("685f6b","968977",Steel);
        for (int x=4;x<w-22;x+=31)
        {
            R(x,2,3,h-6,Navy);
            if (!works) continue;
            for (int y=4;y<h-16;y+=24)
            {
                L(x+2,y,x+29,y+21,Silver);
                L(x+2,y+21,x+29,y,Steel);
                R(x,y+21,30,2,Oak);
            }
        }
        if (works)
        {
            for (int x=6;x<w-15;x+=40)
            {
                Box(x,b-9,24,7,Gold);
                for (int j=1;j<20;j+=6)
                    for (int k=0;k<3;k++) L(x+j+k,b-4,x+j+k+2,b-8,Ink);
                R(x+3,b-3,2,4,Ink); R(x+19,b-3,2,4,Ink);
            }
            Builder(21,b-2,0); Builder(w-14,b-2,1);
        }
        DrawLabel(works ? "FITTING OUT" : "AVAILABLE",mid,b-28,works ? Gold : Mint);
    }

    protected void Room(string wall, string floor, string trim)
    {
        R(0,0,w,h,wall);
        for (int x=4;x<w;x+=20)
        {
            R(x,3,1,b-13,trim); R(x+2,3,1,b-13,Navy);
            R(x+3,4,15,2,Ink);
        }
        R(0,0,w,4,Navy); R(0,3,w,1,trim);
        R(0,b-10,w,3,Ink); R(0,b-9,w,1,trim);
        R(0,b-7,w,9,floor);
        for (int x=3;x<w;x+=16) L(x,b-6,x-5,b+1,wall);
        for (int y=b-6;y<b+1;y+=3) R(0,y,w,1,trim);
    }

    protected void Seat(int x, int foot, string c, bool left = true)
    {
        int rear = left ? x+3 : x-6;
        R(x-4,foot-6,9,6,Ink); R(x-2,foot-5,4,4,Steel);
        Box(rear,foot-17,5,13,c);
        R(rear+1,foot-16,3,1,Pink);
        Box(x-6,foot-8,13,4,c);
        R(x-5,foot-7,10,1,White);
    }

    protected abstract void Builder(int x, int y, int index);
}

public partial class TowerCanvas
{
    internal static void ProjectCutaway(PixelArt pixels) =>
        pixels.Resize(pixels.Width / 40 * Bay - 3, pixels.Height / 48 * Story - 8);

    private static bool CutawayQueue(RoomPresentation view, PersonState person, int width, int height, Vector2 origin,
        out Vector2 position, out PersonPose pose, out bool left)
    {
        // Reservations are drawn only when the actual journey has arrived.
        // Leave the central doorway free and stagger deep queues on the apron.
        int rank = 0;
        while (rank < view.OutsideQueue && view.WaitingOutside[rank].Id != person.Id) rank++;
        int lanes = Math.Max(1, (width - 18) / 22);
        int side = rank%2 == 0 ? 1 : -1;
        position = origin + new Vector2(width/2 + side*(10+11*(rank/2%lanes)), height-1-5*(rank/(2*lanes)));
        left = side == 1;
        pose = PersonPose.Wait;
        return rank < view.OutsideQueue;
    }
}
