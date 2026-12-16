namespace VerticalDistrict.Game;

internal static partial class OfficeArt
{
    private sealed partial class Painter
    {
        // The build grid is taller and narrower than the 40 x 48 catalogue
        // grid. Compensate for it before projecting the round exhibits.
        private double RadialX => key.Tower ? 1.17 : 1;
        private double RadialY => key.Tower ? RadialX * TowerCanvas.OfficeAspect(w,h) : 1;

        private void Exhibit()
        {
            int x=layout.ExhibitX, y=h-48*layout.ExhibitLevels;
            int width=layout.ExhibitWidth, cx=x+width/2;
            Box(x,y,width,h-y,c.Frame);
            for(int j=x+4;j<w-5;j+=10) R(j,y+5,1,h-y-13,c.Floor);
            Box(x+6,y+8,width-12,h-y-14,"1d2b45",c.Accent);
            R(x+2,y,2,h-y,c.Timber); R(x+4,y,1,h-y,c.Wall);
            R(x+3,h-6,width-5,4,c.Timber); R(x+4,h-6,width-7,1,c.Accent);
            for(int j=x+9;j<w-9;j+=10)
                R(j,h-4,5,1,(j/10+F)%4==0?White:c.Frame);
            if(layout.ExhibitLevels==1) SmallExhibit(cx,h-22);
            else Atrium(cx,h-45,width);
        }

        private void SmallExhibit(int x,int y)
        {
            int sway=Wave(F);
            switch(office.PackId)
            {
                case "open_plan":
                    Fern(x-22,y+13); Fern(x+22,y+13);
                    Clock(x,y,10,F);
                    break;
                case "accounting":
                    Box(x-25,y-11,51,24,Wood,c.Accent);
                    for(int i=0;i<4;i++)
                    {
                        int z=y-8+i*6;
                        R(x-23,z,47,1,Silver);
                        for(int j=0;j<7;j++)
                        {
                            int u=x-21+j*5+(j>=((i+F)%5+2)?11:0);
                            O(u,z,2,2,i%2==0?Red:Gold); R(u-1,z-1,2,1,White);
                        }
                    }
                    break;
                case "newsroom":
                    Box(x-29,y-12,59,25,"294977",Steel);
                    O(x-11,y-1,13,9,Blue); O(x-15,y-4,6,3,Mint); O(x-9,y+1,3,5,Mint);
                    R(x+4,y-8,20,9,Red); Text("LIVE",x+14,y-6,White);
                    for(int i=0;i<11;i++) R(x-25+i*5-F,y+8,4,2,i%3==0?Gold:White);
                    break;
                case "architecture":
                    R(x-29,y+11,58,3,Silver);
                    for(int j=0;j<6;j++)
                    {
                        int u=x-26+9*j, ht=5+((j*7)%14);
                        Box(u,y+11-ht,8,ht,White);
                        for(int k=3;k<ht;k+=3) R(u+1,y+11-ht+k,5,1,Steel);
                    }
                    R(x-7,y-12,2,14,Gold); R(x-16,y-12,40,2,Gold);
                    R(x+21,y-11,1,8+sway*3,Silver); R(x+19,y-4+sway*3,6,3,Red);
                    break;
                case "software":
                    for(int i=-1;i<=1;i+=2)
                    {
                        Box(x+i*21-5,y-11,11,24,Navy,Steel);
                        for(int j=0;j<5;j++) R(x+i*21-2,y-8+j*4,5,2,j==F?Mint:Blue);
                    }
                    int offset=5+sway*3;
                    for(int j=-1;j<=1;j+=2)
                    {
                        R(x+j*offset,y-11,1,20,c.Accent);
                        R(x+j*11,y-6,1,15,Blue);
                        L(x+j*offset,y-11,x+j*11,y-6,Ice);
                        L(x+j*offset,y+8,x+j*11,y+9,Ice);
                    }
                    R(x-offset,y-11,2*offset,1,Cyan); R(x-11,y-6,22,1,Mint);
                    R(x-11,y+9,22,1,Blue);
                    break;
                case "design":
                    O(x,y,(int)(12*RadialX),(int)(12*RadialY),White);
                    for(int i=0;i<8;i++)
                    {
                        double a=(i*4+F)*Math.Tau/32;
                        O(x+(int)(8*RadialX*Math.Cos(a)),y+(int)(8*RadialY*Math.Sin(a)),
                            (int)(4*RadialX),(int)Math.Round(4*RadialY),Colors[i]);
                        R(x+(i<4?-24:16),y-10+(i%4)*6,9,5,Colors[i]);
                    }
                    O(x,y,3,(int)Math.Round(3*RadialY),c.Frame);
                    break;
                case "legal_duplex":
                    Books(x-49,y-12,23,3); Books(x+26,y-12,23,3);
                    R(x-2,y-12,5,22,Gold); R(x-9,y+10,19,3,Gold);
                    L(x-17,y-8-sway*3,x+17,y-8+sway*3,Gold);
                    foreach(int side in new[]{-1,1})
                    {
                        int u=x+side*16,v=y+side*sway*3;
                        L(u,v-8,u-7,v+5,White); L(u,v-8,u+7,v+5,White);
                        R(u-8,v+5,17,2,Gold); R(u-6,v+7,13,1,c.Timber);
                    }
                    O(x,y-8,3,3,c.Accent);
                    break;
                case "media_duplex":
                    Box(x-27,y-11,20,12,Steel); R(x-26,y-12,5,2,Red);
                    R(x-7,y-9,6,7,Silver); R(x-3,y-11,3,11,c.Accent);
                    L(x-18,y,x-26,y+12,White); L(x-18,y,x-10,y+12,White);
                    R(x+3,y+1,26,1,c.Accent);
                    for(int i=0;i<8;i++)
                    {
                        int amp=2+(i*7+F*3)%10;
                        R(x+5+i*3,y+1-amp,2,amp*2,i%2==0?Mint:Pink);
                    }
                    break;
                case "engineering":
                    Gear(x-(int)(10*RadialX),y,10,Gold,1); Gear(x+(int)(12*RadialX),y+2,8,Silver,-1);
                    break;
                case "logistics":
                    L(x-26,y-8,x-10,y-2,Silver); L(x-10,y-2,x+19,y-11,Silver);
                    O(x-26,y-8,2,2,Red); O(x-10,y-2,2,2,Gold); O(x+19,y-11,2,2,Red);
                    for(int j=0;j<4;j++) Box(x-28+j*13+F*2,y+2,10,9,Oak);
                    R(x-29,y+11,58,3,Steel);
                    for(int i=0;i<10;i++) R(x-28+i*6+F,y+12,3,1,White);
                    break;
                case "games_studio":
                    Box(x-27,y-12,55,26,"191132",Pink);
                    for(int i=0;i<4;i++)
                    {
                        int u=x-21+i*12;
                        R(u,y-7,7,5,Colors[i]); R(u+1,y-9,5,3,Colors[i]);
                        R(u+1,y-6,1,2,Ink); R(u+5,y-6,1,2,Ink);
                        R(u,y-2,F%2==0?2:6,2,Colors[i]);
                    }
                    int ship=x-14+F*8;
                    R(ship,y+9,11,2,Cyan); R(ship+4,y+5,3,5,Ice);
                    R(ship+5,y+1-F,1,3,Gold);
                    break;
                case "data_science":
                    for(int i=0;i<8;i++)
                    {
                        int ax=x-44+i*12, ay=y-8+(i*7+F)%17;
                        for(int j=0;j<3;j++)
                            L(ax,ay,x-28+j*31,y+10-j*7,Steel);
                        O(ax,ay,3,3,i==F?White:Mint);
                    }
                    break;
                case "insurance":
                    O(x-12,y-4,9,5,Silver); O(x-21,y-2,7,4,White);
                    for(int j=0;j<4;j++) L(x-22+j*6,y+2+F,x-25+j*6,y+8+F,Cyan);
                    for(int j=0;j<21;j++)
                    {
                        int radius=j<11?12:21-j;
                        R(x+13-radius,y-10+j,2*radius+1,1,Blue);
                    }
                    L(x+6,y-2,x+11,y+4,White); L(x+11,y+4,x+21,y-7,Mint);
                    break;
                case "publishing":
                    Books(x-30,y-12,61,3);
                    for(int side=-1;side<=1;side+=2)
                    for(int i=0;i<22;i++)
                    {
                        int rise=i*(22-i)/18;
                        R(x+i*side,y-2-rise,1,15,Wood);
                        R(x+i*side,y-3-rise,1,13,White);
                    }
                    L(x,y+8,x+6*sway,y-10,c.Accent);
                    L(x+1,y+8,x+6*sway+1,y-10,Silver);
                    break;
            }
        }

        private void Clock(int x,int y,int radius,int moment)
        {
            int rx=(int)Math.Round(radius*RadialX), ry=(int)Math.Round(radius*RadialY);
            O(x,y,rx+1,ry+1,c.Timber); O(x,y,rx,ry,White);
            for(int i=0;i<12;i++)
            {
                double a=i*Math.Tau/12;
                R(x+(int)((rx-1)*Math.Cos(a)),y+(int)((ry-1)*Math.Sin(a)),1,1,Ink);
            }
            double minute=moment*Math.Tau/12;
            L(x,y,x-3,y-(int)Math.Round(4*RadialY),Ink);
            L(x,y,x+(int)((rx-2)*Math.Sin(minute)),y-(int)((ry-2)*Math.Cos(minute)),Red);
        }

        private void Gear(int x,int y,int radius,string paint,int sign)
        {
            int rx=(int)Math.Round(radius*RadialX), ry=(int)Math.Round(radius*RadialY);
            for(int i=0;i<8;i++)
            {
                double t=(i+F*sign*.25)*Math.Tau/8;
                int u=x+(int)(rx*Math.Cos(t)),v=y+(int)(ry*Math.Sin(t));
                R(u-2,v-(key.Tower?1:2),5,key.Tower?3:5,paint);
                L(x,y,u,v,paint);
            }
            O(x,y,rx,ry,paint); O(x,y,rx-3,ry-(key.Tower?2:3),Navy);
            O(x,y,3,key.Tower?2:3,Silver); O(x,y,1,1,Ink);
            for(int i=0;i<4;i++)
            {
                double t=(i+F*sign*.125)*Math.Tau/4;
                L(x,y,x+(int)(rx*Math.Cos(t)),y+(int)(ry*Math.Sin(t)),paint);
            }
        }
    }
}
