namespace VerticalDistrict.Game;

internal static partial class DecorArt
{
    private sealed partial class Painter
    {
        private void Lounge(string id)
        {
            int[] seats = SeatCenters(id,w);
            switch(id)
            {
                case "window-nook":
                    Glass(3,b-9,true);
                    R(20,b-12,w-22,4,Wood); R(20,b-12,w-22,1,Gold);
                    for(int i=0;i<6;i++) R(4+i*3,3,3,31-i*3,i%2==0?"974155":"cc5d57");
                    for(int i=0;i<6;i++) R(w-7-i*3,3,3,31-i*3,i%2==0?"974155":"cc5d57");
                    Carpet(65,b-5,83,"416775");
                    SkySpark(44,8); SkySpark(85,21);
                    foreach(int x in seats) Sofa(x,b,30,"9a343c","e36344");
                    Table(65,b); Lamp(65,1,true,6); Steam(62,b-16);
                    break;
                case "reading-lounge":
                    for(int x=2;x<w-5;x+=39) Books(x,2,39,34,3);
                    Cornice(1,1,w-2,Oak); Carpet(cx,b-5,w-34);
                    foreach (int x in seats)
                    {
                        Lamp(x,2,true,6);
                        Chair(x,b,"244952","399982",26);
                    }
                    Table(62,b); Table(109,b); Steam(105,b-16);
                    break;
                case "fireside-lounge":
                    for(int x=0;x<w;x+=9)
                    {
                        R(x,2,9,b-11,"643536"); R(x,2,2,b-11,Wood);
                    }
                    for(int j=0;j<2;j++)
                    {
                        int x=28+j*108;
                        Print(x+20,5,39,18,j);
                        Lamp(x+44,2,true,6);
                    }
                    int l=cx-22;
                    R(l,2,44,37,Walnut);
                    for(int y=3;y<33;y+=5)
                    for(int i=0;i<4;i++) R(l+1+i*10+(y%2)*3,y,9,4,(i+y)%3==0?"9b5142":"bb6744");
                    R(l-3,13,50,5,Walnut); R(l-3,13,50,1,Gold); R(l,18,44,1,Oak);
                    R(l+5,20,34,17,Ink); R(l-2,37,48,3,"a3715f");
                    R(cx-13,35,27,2,Wood); R(cx-9,33,18,2,Oak);
                    for(int j=-4;j<=4;j++)
                    {
                        int x=cx+j*3, y=22+Noise(f,j,8);
                        Tri(x-4,34,x+Wave(f+j),y,x+4,34,"eb4a2d");
                        Tri(x-2,34,x,y+3,x+2,34,"ffdb58");
                    }
                    p.Glow(cx,32,28,21,"ff8f2f"); R(l-2,37,48,1,"f79152");
                    Carpet(cx,b-4,92);
                    foreach(int x in seats) Chair(x,b,"803244","d55444",25);
                    break;
                case "conversation-room":
                    R(2,2,w-4,32,"264f5b");
                    for(int x=4;x<w-17;x+=21) Frame(x,4,19,29,"488484");
                    foreach(int x in new[] {67,185})
                    {
                        Print(x,4,28,20,x==67?0:1);
                        Lamp(x-31,1,true,6); Lamp(x+31,1,true,6);
                        Carpet(x,b-5,92,"2e635d");
                        Sofa(x,b,88,"873344","d85b53");
                    }
                    R(113,6,26,19,Walnut); R(115,8,22,15,"e6bc76");
                    O(126,15,6,6,"e35f58"); R(116,16,20,5,"478791");
                    Table(126,b); Steam(122,b-16);
                    break;
                case "piano-salon":
                    Glass(4,b-11,false,true);
                    R(2,b-13,w-4,6,Walnut); R(2,b-13,w-4,1,Gold);
                    foreach(int d in new[] {-1,1})
                    {
                        // Velvet falls sweep toward a gilded tieback.
                        for(int j=2;j<79;j++)
                        {
                            int span=23+Math.Abs(j-54)*Math.Abs(j-54)/64;
                            int x=d==1?w-2-span:2;
                            for(int i=0;i<span;i+=6)
                            {
                                R(x+i,j,6,1,"661d45"); R(x+i,j,3,1,"9c274c"); R(x+i,j,1,1,"ce464d");
                            }
                        }
                        R(d<0?3:w-27,51,24,3,Gold);
                        Pillar(cx+d*55,4,82,true);
                        Lamp(cx+d*74,3,true,20);
                    }
                    Cornice(1,2,w-2,Oak); R(cx-1,4,3,9,Gold); Chandelier(cx,12,30,1,true);
                    Carpet(cx,b-7,175);
                    Piano(cx,b-4);
                    foreach (int x in seats) Chair(x,b,"672342","c14754",25);
                    break;
                case "sky-library":
                    for(int x=6;x<w-13;x+=54)
                    {
                        Books(x,3,54,76,6);
                        Pillar(x,5,80,true);
                    }
                    R(2,40,w-4,4,Walnut); R(2,40,w-4,1,Gold); R(2,77,w-4,3,Walnut);
                    for(int x=4;x<w-3;x+=13)
                    {
                        R(x,34,2,7,Wood); R(x,34,1,7,Gold);
                    }
                    R(2,33,w-4,1,Oak); Cornice(2,2,w-4,Gold);
                    R(2,15,w-4,2,Walnut); R(2,15,w-4,1,Steel);
                    for(int x=26;x<w-3;x+=54) Lamp(x,5,true,18);
                    for(int i=0;i<11;i++)
                    {
                        int x=152-i*2;
                        R(x,20+i*6,20,3,Walnut); R(x,20+i*6,20,1,Gold);
                    }
                    foreach (int x in new[] {152,172})
                    {
                        L(x,16,x-22,82,Ink); L(x-1,16,x-23,82,Oak); L(x-2,16,x-24,82,Pale);
                        O(x,16,3,3,Walnut); O(x,16,1,1,Gold); O(x-22,82,3,3,Ink);
                    }
                    Carpet(cx,b-5,246,"345664");
                    foreach (int x in seats) Chair(x,b,"813248","b84842",26);
                    Table(cx,b); Steam(cx-4,b-16);
                    for(int i=0;i<7;i++) SkySpark(26+Noise(i,1,w-47),18+Noise(i,13,39));
                    break;
            }
        }

        private void SkySpark(int x,int y)
        {
            int r=1+Wave(f+x+y);
            if(r>0) Spark(x,y,r,Pale); else Dot(x,y,Gold);
        }

        private void Steam(int x,int y)
        {
            for(int i=0;i<5;i++) R(x+Wave(f+i/2),y-i,2,1,i<3?"ffe8b3":"c7907c");
        }

        private void Piano(int x,int y)
        {
            Shadow(x,y,43);
            foreach(int u in new[] {x-37,x+11,x+29})
            {
                R(u,y-20,5,20,Ink); R(u+1,y-20,1,20,"525272"); R(u-1,y-3,7,3,Gold);
            }
            O(x+16,y-20,26,6,Ink); R(x-42,y-23,71,7,Ink); R(x-41,y-22,46,3,Cream);
            for (int u=x-40;u<x+5;u+=4) if(u%12!=0) R(u,y-22,2,2,Ink);
            R(x+7,y-23,32,1,Gold); R(x-42,y-17,60,1,Wood);
            Tri(x-23,y-23,x+37,y-23,x+35,y-30,"8b4336");
            L(x-10,y-23,x+3,y-36,Gold);
            for(int i=0;i<4;i++) L(x-32,y-46+i,x+40,y-30+i,Ink);
            L(x-32,y-46,x+40,y-30,Steel);
            R(x-31,y-32,15,8,Ink); R(x-30,y-31,13,7,Pale);
            R(x-24,y-31,1,7,Oak); R(x-28,y-29,3,1,Ink); R(x-22,y-27,4,1,Ink);
            SkySpark(x+16,y-20); SkySpark(x-26,y-44);
        }
    }
}
