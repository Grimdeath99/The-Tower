namespace VerticalDistrict.Game;

internal static partial class OfficeArt
{
    private sealed partial class Painter
    {
        private void Atrium(int x,int y,int width)
        {
            int radius=width/2-9, sway=Wave(F);
            R(x-radius,y+28,radius*2,9,c.Floor);
            R(x-radius,y+28,radius*2,2,c.Wall);
            // The right-hand window is uninterrupted across the slab line.
            // Neither job markers nor service furniture occupy the upper void.
            switch(office.PackId)
            {
                case "regional_bank":
                    for(int i=-1;i<=1;i+=2)
                    {
                        Box(x+i*41-6,y-30,13,57,c.Timber);
                        R(x+i*41-3,y-28,3,53,c.Wall);
                        Box(x+i*41-9,y-31,19,6,Gold);
                    }
                    void Vault(int r,string ink) => O(x,y,(int)(r*RadialX),(int)(r*RadialY),ink);
                    Vault(29,Silver); Vault(27,Steel); Vault(24,Navy);
                    Vault(20,c.Floor); Gear(x,y,14,Gold,1);
                    for(int i=0;i<8;i++)
                    {
                        double a=Math.Tau*i/8;
                        O(x+(int)(25*RadialX*Math.Cos(a)),y+(int)(25*RadialY*Math.Sin(a)),2,key.Tower?1:2,c.Accent);
                    }
                    break;
                case "robotics":
                    R(x-24,y-28,48,3,c.Accent); R(x-1,y-28,3,7,Silver);
                    Box(x-20,y+18,18,11,Steel); R(x-19,y+20,16,2,Cyan);
                    int elbow=x-15+3*sway;
                    Arm(x-12,y+18,elbow,y-8); Arm(elbow,y-8,x+13,y-17+sway*3);
                    R(x+12,y-17+sway*3,3,17,Silver);
                    R(x+7,y-3+sway*3,13,3,Gold);
                    R(x+6,y+sway*3,3,8,c.Accent); R(x+18,y+sway*3,3,8,c.Accent);
                    Box(x+9,y+3+sway*3,9,10,Mint);
                    Box(x+3,y+22,23,7,Steel);
                    for(int i=0;i<5;i++) R(x+5+i*4,y+24,2,2,i==F?Mint:Ink);
                    break;
                case "energy":
                    Landscape(x,y,radius,true);
                    for(int j=0;j<3;j++)
                    {
                        int px=x-51+j*43,py=y-12+j*4;
                        R(px-2,py,4,y+28-py,Silver);
                        R(px-1,py,2,y+28-py,White);
                        for(int i=0;i<3;i++)
                        {
                            double a=(i+F*.25)*Math.Tau/3;
                            int u=px+(int)(20*Math.Cos(a)),v=py+(int)(20*Math.Sin(a));
                            L(px,py,u,v,White); L(px+1,py,u,v,White);
                        }
                        O(px,py,3,3,Steel); O(px,py,2,2,White);
                    }
                    for (int i=0;i<7;i++) Fern(x-75+i*25,y+32);
                    break;
                case "aerospace":
                    Stars(x,y,radius);
                    O(x,y+23,62,15,Blue); O(x,y+24,57,13,"274f93");
                    O(x-11,y+17,19,4,"5aa391"); O(x+10,y+22,14,3,Mint);
                    int orbitalY=y-10+sway*2;
                    R(x-45,orbitalY-1,90,3,Silver);
                    for(int side=-1;side<=1;side+=2)
                    {
                        int u=x+side*35;
                        Box(u-20,orbitalY-10,41,20,"235eb2",Gold);
                        for(int j=-17;j<=17;j+=6) R(u+j,orbitalY-8,1,16,Ice);
                        R(u-19,orbitalY,39,1,Cyan);
                    }
                    Box(x-12,orbitalY-10,25,22,Silver);
                    R(x-10,orbitalY-8,20,6,c.Frame);
                    R(x-8,orbitalY-6,5,2,F%2==0?Red:Gold);
                    O(x,orbitalY+8,9,5,White); R(x,orbitalY+6,1,11,Ink);
                    break;
                case "tech_hq":
                    for(int j=-3;j<=3;j++)
                    {
                        for(int side=-1;side<=1;side+=2)
                        {
                            R(x+side*22-6,y+j*5,13,2,Cyan);
                            R(x+j*5,y+side*21-5,2,11,Silver);
                            L(x+side*27,y+j*5,x+side*42,y+j*8,Steel);
                            O(x+side*42,y+j*8,2,2,j+3==F?White:c.Accent);
                        }
                    }
                    Box(x-20,y-20,41,41,Navy,White);
                    for (int j=0;j<16;j++)
                        Box(x-16+j%4*8,y-16+j/4*8,8,8,j%4==F?Cyan:Blue);
                    break;
                case "creative_hq":
                    for(int j=-3;j<=3;j++)
                    {
                        int u=x+j*11+Wave(j+F)*2,v=y+((j+4)*11)%36-18;
                        R(u,y-32,1,32+v-y,Silver);
                        if(j%2==0) O(u,v,(int)(10*RadialX),(int)(10*RadialY),Colors[j+3]);
                        else
                        {
                            Box(u-7,v-7,15,15,Colors[6-j-3]);
                            L(u-5,v-6,u+6,v+5,White);
                        }
                    }
                    R(x-31,y+23,63,5,c.Timber);
                    R(x-28,y+20,57,4,c.Wall);
                    break;
                case "financial_hq":
                    Box(x-65,y-32,131,58,"122336",Steel);
                    for(int j=0;j<6;j++) R(x-63,y-27+j*8,127,1,c.Frame);
                    int previous=14;
                    for(int i=0;i<20;i++)
                    {
                        int a=(i*17+F*3)%23;
                        int u=x-59+i*6,v=14-i-a/2;
                        R(u,y+20-a/2,4,a/2,Blue);
                        L(u-5,y+previous,u+1,y+v,v<previous?Mint:Red);
                        R(u,y+v-2,3,5,v<previous?Mint:Red); previous=v;
                    }
                    for(int i=0;i<8;i++)
                    {
                        int px=x-60+i*15;
                        R(px,y-28,11,4,i%3==0?Red:Mint);
                        R(px+3,y-27,6,1,Ink);
                    }
                    break;
                case "mobility_hq":
                    Landscape(x,y,radius,false);
                    R(x-67,y+11,134,5,Steel);
                    for(int j=-1;j<=1;j+=2)
                    {
                        int tower=x+35*j;
                        R(tower-2,y-20,5,47,Red);
                        for(int k=-3;k<=3;k++) L(tower,y-19,tower+k*9,y+11,White);
                        R(tower-4,y-22,9,4,Red);
                    }
                    for(int j=0;j<3;j++)
                    {
                        int u=x-60+j*28+F*12;
                        Box(u,y-1,28,12,Silver);
                        for(int k=0;k<4;k++) R(u+3+k*6,y+1,4,5,Navy);
                        R(u+1,y+7,26,2,Gold);
                    }
                    break;
                case "regional_hq":
                    Landscape(x,y,radius,true);
                    for(int j=0;j<18;j++)
                    {
                        int u=x-12+j*2;
                        R(u,y-8,2,33,j%2==0?Blue:Cyan);
                        for(int k=0;k<3;k++) R(u,y-8+k*11+(F*3+j)%9,2,3,Ice);
                    }
                    O(x+6,y+25,41,5,Cyan); O(x+7,y+24,24,2,White);
                    for(int j=0;j<4;j++) Clock(x-60+j*40,y-24,8,F+j*3);
                    Fern(x+61,y+31); Fern(x-63,y+31);
                    break;
                case "global_hq":
                    Stars(x,y,radius); Globe(x,y);
                    for(int side=-1;side<=1;side+=2)
                    {
                        int u=x+side*61;
                        Clock(u,y-15,11,F+side*3);
                        Box(u-19,y+1,39,23,c.Frame,c.Accent);
                        Text(side<0?"WEST":"EAST",u,y+4,c.Accent);
                        for(int i=0;i<3;i++)
                        {
                            R(u-13,y+12+i*4,11+i*2,2,Silver);
                            R(u+7,y+12+i*4,5,2,(i+F)%3==0?Mint:Gold);
                        }
                    }
                    break;
            }
        }

        private void Arm(int x,int y,int u,int v)
        {
            for(int j=-4;j<=4;j++) L(x+j,y,u+j,v,j==-4 || j==4?Ink:c.Accent);
            O(x,y,6,6,Ink); O(x,y,4,4,Silver); O(x,y,2,2,Navy);
            O(u,v,5,5,Steel); O(u,v,3,3,White);
        }

        private void Stars(int x,int y,int radius)
        {
            for(int j=0;j<65;j++)
            {
                int px=x-radius+2+(j*83)%(radius*2-5),py=y-31+(j*31)%56;
                R(px,py,1,1,j%4==F?White:Steel);
            }
        }

        private void Landscape(int x,int y,int radius,bool garden)
        {
            R(x-radius,y-33,radius*2,61,garden?"76c9d1":"f1ad8e");
            O(x+radius-19,y-18,(int)(9*RadialX),(int)(9*RadialY),White);
            for(int j=-radius;j<radius;j++)
            {
                int height=garden ? 23-Math.Abs((j+radius)%42-21) : ((j+radius)/8*7)%29;
                int top=y+5-height;
                R(x+j,top,1,28+height-5,garden?"59977f":"7c7898");
                if(garden) R(x+j,top,1,3,Mint);
                else if (j%3==0) R(x+j,top+3,1,2,Gold);
            }
            R(x-radius,y+18,radius*2,10,garden?"256151":"498aae");
        }

        private void Globe(int x,int y)
        {
            int rx=(int)Math.Round(30*RadialX), ry=(int)Math.Round(30*RadialY);
            O(x,y,rx+2,ry+2,Gold); O(x,y,rx,ry,"104889");
            for(int row=1-ry;row<ry;row++)
            {
                int j=(int)Math.Round(30d*row/ry);
                int span=(int)(rx*Math.Sqrt(1-row*row/(double)(ry*ry)));
                for(int col=-span;col<=span;col++)
                {
                    int i=(int)Math.Round(30d*col/rx), u=i+F*3;
                    bool land=(u+12)*(u+12)+(j+9)*(j+9)<135 ||
                        (u+7)*(u+7)*2+(j-8)*(j-8)<130 ||
                        (u-13)*(u-13)+(j+5)*(j+5)*3<168 ||
                        (u-8)*(u-8)*3+(j-5)*(j-5)<77 ||
                        (u-19)*(u-19)+(j-13)*(j-13)*2<25;
                    if(land) R(x+col,y+row,1,1,i<11?Mint:"37a699");
                    if(row%(ry/3)==0 || col*3/(span+1)!=(col+1)*3/(span+1))
                        R(x+col,y+row,1,1,land?"5acea4":"478bd0");
                }
            }
        }
    }
}
