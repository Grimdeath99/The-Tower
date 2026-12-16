using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

internal static partial class OfficeArt
{
    private sealed partial class Painter
    {
        private void Floor(int level,int y,int width)
        {
            R(0,y,width,48,c.Wall); R(0,y,width,5,c.Frame);
            R(0,y+35,width,3,c.Frame); R(0,y+38,width,8,c.Floor);
            R(0,y+43,width,1,c.Wall); R(0,y+46,width,2,Ink);
            for(int x=20;x<width-15;x+=20)
            {
                L(x,y+38,x-4,y+45,c.Wall);
                R(x,y+6,1,29,c.Floor);
            }
            // A working floor alternates daylight, acoustic partitions and
            // storage or presentation walls. The left doorway is always clear.
            for(int x=20,j=0;x<width-10;x+=80,j++)
            {
                int style=j+level*3;
                int length=Math.Min(76,width-x-3);
                if (style%3==0 || c.Pattern==0 && style%4!=3)
                    Skyline(x+1,y+7,length,style);
                else BackWall(x+1,y+7,length,style);
                R(x-2,y+5,3,33,c.Frame); R(x,y+5,1,33,c.Timber);
                if (length>20)
                {
                    int cx=x+length/2;
                    R(cx-13,y+1,26,3,Ink);
                    R(cx-12,y+2,24,2,Night?Steel:White);
                    if (c.Pattern is 1 or 5)
                    {
                        R(cx+15,y+1,1,8,Ink); R(cx+10,y+9,11,3,c.Accent);
                        R(cx+12,y+8,7,2,c.Timber);
                        R(cx+12,y+12,7,1,White);
                    }
                }
            }
            Box(3,y+10,14,30,c.Frame);
            R(5,y+12,10,19,"5592b2"); R(6,y+14,7,6,Ice);
            R(9,y+12,1,24,c.Frame); R(12,y+27,2,4,Gold);
            R(4,y+7,12,2,Night?Red:c.Accent);
            R(4,y+39,12,2,c.Timber); R(16,y+28,2,2,Night?Steel:Mint);
        }

        private void Skyline(int x,int y,int width,int seed)
        {
            Box(x,y,width,28,Night?"243352":"9ed9e4",c.Frame);
            string horizon=Night?"433758":c.Pattern==1?"fabb92":"f9d6ad";
            R(x+1,y+12,width-2,15,horizon);
            for(int i=1;i<width-4;i+=5)
            {
                int size=4+(i*7+seed*3)%14;
                string shade=i%3==0?"6884a2":"819fb3";
                R(x+i,y+26-size,5,size,Night?Navy:shade);
                for(int j=2;j<size-1;j+=4)
                    R(x+i+1,y+26-size+j,2,1,(j+i)%3==0?Gold:Ice);
            }
            for(int i=1;i<width-8;i+=18)
            {
                L(x+i+1,y+11,x+i+7,y+5,Night?Steel:"d8fbf6");
                R(x+i,y,2,28,c.Frame);
                R(x+i+2,y,1,28,Silver);
            }
            R(x,y+6,width,1,c.Frame);
            R(x,y+26,width,2,c.Timber);
            if(office.PackId=="energy" || seed%5==1) Fern(x+width/2,y+26);
        }

        private void BackWall(int x,int y,int width,int seed)
        {
            Box(x,y,width,27,c.Frame);
            if(width<14) return;
            switch(c.Pattern)
            {
                case 1:
                    Books(x+1,y+1,width-2,3);
                    break;
                case 2:
                case 4:
                    for(int i=4;i<width-14;i+=17)
                    {
                        Box(x+i,y+3,15,12,Ink,Steel);
                        R(x+i+2,y+5,11,1,c.Accent);
                        for (int j=0;j<4;j++)
                        {
                            int bar=2+(i*5+j*7+F)%5;
                            R(x+i+2+j*3,y+13-bar,2,bar,j%2==0?c.Accent:Silver);
                        }
                        R(x+i+1,y+17,13,5,Steel); R(x+i+2,y+18,11,1,Mint);
                    }
                    break;
                case 3:
                    R(x+2,y+2,width-4,21,"225788");
                    for(int j=3;j<width-4;j+=6) R(x+j,y+3,1,19,"3376a6");
                    for(int i=4;i<width-19;i+=21)
                    {
                        L(x+i,y+10,x+i+8,y+4,Ice); L(x+i+8,y+4,x+i+16,y+10,Ice);
                        R(x+i,y+10,17,1,White); R(x+i+4,y+11,1,8,Ice); R(x+i+12,y+11,1,8,Ice);
                        R(x+i+1,y+18,15,1,White);
                    }
                    break;
                default:
                    for(int i=4;i<width-13;i+=16)
                    {
                        string paint=Colors[(i/16+seed)%8];
                        Box(x+i,y+3,14,19,White,c.Timber);
                        R(x+i+2,y+5,10,13,paint);
                        O(x+i+7,y+10,4,4,c.Frame);
                        R(x+i+3,y+13,5,4,c.Accent);
                    }
                    break;
            }
        }

        private void Books(int x,int y,int width,int rows)
        {
            for(int row=0; row<rows; row++)
            {
                R(x,y+row*8,width,8,"412f3a");
                for(int j=1;j<width-3;j+=3)
                {
                    int t=1+(row+j)%3;
                    R(x+j,y+row*8+t,2,7-t,(j+row)%5==0?Red:(j+row)%2==0?c.Timber:Steel);
                    R(x+j,y+row*8+4,2,1,(j+row)%2==0?Gold:Silver);
                }
                R(x,y+row*8+7,width,1,c.Timber);
            }
        }

        private void Fern(int x,int y)
        {
            for(int j=-2;j<=2;j++)
            {
                int end=y-18+Math.Abs(j)*3;
                L(x,y-4,x+j*3,end,"184449");
                O(x+j*3,end,2,4,j%2==0?"44ad79":"25675a"); R(x+j*3,end-3,1,3,Mint);
            }
            Box(x-4,y-6,9,7,c.Timber); R(x-3,y-5,7,1,Gold);
        }

        private void Station(OfficeMarker m)
        {
            int x=m.X,y=m.FeetY,dir=m.FaceLeft?-1:1;
            if (m.Seated)
            {
                Seat(x,y,m.Activity=="Meeting"?c.Accent:c.Frame,m.FaceLeft);
                int ux=x+dir*7;
                if(m.Activity=="Lounge")
                {
                    Box(x-7,y-9,15,9,c.Timber); R(x-6,y-8,13,3,c.Accent);
                    return;
                }
                Box(ux-5,y-10,11,3,c.Timber);
                R(ux-4,y-7,1,7,Ink); R(ux+4,y-7,1,7,Ink);
                R(ux-4,y-10,9,1,White);
                if(m.Activity=="Desk")
                {
                    R(ux+2*dir,y-15,2,5,c.Frame);
                    Box(ux-3,y-21,9,9,Night?Ink:"245d82");
                    if(!Night)
                    {
                        R(ux-2,y-20,7,1,Ice);
                        R(ux-2,y-18,3+(F+x)%4,1,c.Accent);
                        R(ux-2,y-16,3+(F+x+2)%4,1,Mint);
                    }
                    R(ux-3,y-11,6,1,Steel);
                }
                else if(m.Activity=="Draft")
                {
                    for(int j=-4;j<=4;j++)
                    {
                        int top=y-18-dir*j/2;
                        R(ux+j,top,1,7,White);
                        R(ux+j,top+2+Math.Abs(j)/2,1,1,Blue);
                    }
                    L(ux-4,y-13,ux+4,y-18,c.Timber);
                }
                else
                {
                    R(ux-3,y-11,6,1,White);
                    R(ux+1,y-14,3,4,c.Accent);
                }
            }
            else if(m.Activity=="Coffee")
            {
                Box(x-6,y-21,13,18,c.Timber);
                Box(x-5,y-20,11,10,c.Frame);
                R(x-3,y-18,7,1,Ice); R(x-1,y-15,3,3,White);
            }
            else if(m.Activity=="Files")
            {
                Box(x-6,y-25,13,23,c.Frame);
                for (int i=0;i<3;i++)
                {
                    R(x-5,y-24+i*7,11,6,Silver);
                    R(x-2,y-22+i*7,5,1,Ink);
                }
            }
            else
            {
                Box(x-7,y-28,15,12,White);
                for(int i=0;i<4;i++) R(x-5+i*3,y-24-i,2,6+i,c.Accent);
            }
        }

        private void Employee(OfficeMarker m,int i)
        {
            int x=m.X,y=m.FeetY,dir=m.FaceLeft?-1:1;
            int top=y-(m.Seated?20:24), pulse=Wave(F+i);
            string face=(i%5) switch {0=>"fdc998",1=>"cd815c",2=>"f2a175",3=>"925643",_=>"ffc295"};
            string hair=i%3==0?"674038":Ink;
            string coat=(i%7) switch { 0=>"e2e8eb",1=>"2e4162",2=>"274961",3=>"4e7496",
                4=>"ab515c",5=>"51757a",_=>c.Accent };
            R(x-3,top,7,7,hair); R(x-2,top+2,5,5,face);
            R(x+2*dir,top+3,1,1,Ink);
            R(x-2,top-1,5,2,hair); R(x-2,top,3,1,"98695d");
            R(x-dir*3,top+2,2,i%4==1?10:4,hair);
            Box(x-4,top+7,9,9,coat);
            R(x,top+7,2,3,White);
            if(i%3==1) R(x,top+9,1,5,Red);
            int hand=top+11+pulse;
            if(m.Activity=="Coffee") { hand-=2; R(x+4*dir,hand-2,3,3,White); }
            if(m.Activity=="Briefing" || m.Activity=="Draft") hand-=5;
            if(m.Activity is "Files" or "Meeting" or "Lounge") Box(x+5*dir-3,hand-4,6,6,White);
            L(x+dir,top+9,x+5*dir,hand,coat); R(x+6*dir,hand,2,2,face);
            if (m.Seated)
            {
                R(x-2,y-6,5,3,Navy); R(m.FaceLeft?x-5:x,y-5,6,2,Ink);
                R(x+dir*4,y-4,2,4,Ink);
            }
            else
            {
                R(x-3,y-8,2,8,Ink); R(x+1,y-8,2,8,Navy); R(x-3,y-1,7,1,Ink);
            }
        }
    }
}
