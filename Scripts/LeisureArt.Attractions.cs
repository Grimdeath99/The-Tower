namespace VerticalDistrict.Game;

internal static partial class LeisureArt
{
    private sealed partial class Painter
    {
        private void Attractions()
        {
            switch (key.Id)
            {
                case "photo-studio":
                    Room("ab6888","ca8c91","eda99e");
                    for (int i=0;i<2;i++)
                    {
                        int x=39+i*52;
                        Box(x-18,6,40,37,i==0?"4394a9":"aa4874");
                        for (int k=0;k<8;k++) R(x-15+4*k,10,2,27,i==0?"397193":"813357");
                        Box(x+8,12,12,23,Navy);
                        O(x+14,21,4,4,Ink); O(x+14,21,2,2,Cyan);
                        R(x+11,15,7,2,live&&f==2+i*4 ? White : Gold);
                        Box(x+11,26,6,7,White); R(x+12,27,4,4,Pink);
                        Seat(x,43,Blue,false);
                    }
                    DrawLabel("PHOTO",mid,2,Gold);
                    break;
                case "mirror-maze":
                    Room("2f2c51","484361","625a90");
                    for(int i=0;i<13;i++)
                    {
                        int x=18+13*i,y=6+i%3*3;
                        string c=Colors[(2+i%4)];
                        Box(x,y,13,38-y,"314d81",c);
                        for (int k=0;k<3;k++) L(x+1,y+11+5*k,x+11,y+1+5*k,k==0?c:Steel);
                        R(x+3,y+1,1,35-y,Silver);
                        R(x+5,y+1,2,35-y,Navy);
                        R(x+2,37,8,1,c);
                        if ((i+f)%4==0) R(x+2,y+5+f,9,1,Ice);
                    }
                    for(int j=0;j<4;j++) L(29+j*40,43,65+j*40,38,Colors[2+j]);
                    DrawLabel("MIRRORS",mid,2,Pink);
                    break;
                case "mini-golf": Golf(); break;
                case "observation-deck":
                    Panorama();
                    for(int i=0;i<8;i++)
                    {
                        int x=40+i*27;
                        L(x,73,x-4,89,Ink); L(x,73,x+5,89,Navy);
                        R(x-6,70,13,5,Steel); R(x-6,70,11,2,Ice);
                        Box(x+4,67,6,7,Blue); R(x+8,68,2,5,Cyan);
                        R(x-8,72,3,2,Ink); R(x-2,76,5,3,Gold);
                    }
                    DrawLabel("OBSERVATORY",mid,3,Gold);
                    if (key.Staff>=2) Figure(w-10,b,2,true);
                    break;
                case "planetarium": Planetarium(); break;
                case "indoor-sky-wheel": Wheel(); break;
            }
            Desk(10);
        }

        private void Golf()
        {
            Room("68a49a","6dbb63","499164");
            R(3,5,w-6,15,"91d7dc");
            for(int i=0;i<15;i++)
            {
                int x=12+i*16;
                O(x,25,11,10+i%4,i%2==0?"388664":"50a960");
                R(x,27,2,6,Wood);
            }
            R(5,32,w-10,9,"348252");
            for(int i=0;i<6;i++)
            {
                int x=27+i*38;
                O(x,39,14,4,"80c667"); O(x+8,39,3,1,Ink);
                R(x+8,24,1,15,White); R(x+9,24,7,4,Red);
                O(x-6+f,40,1,1,White);
            }
            for(int i=0;i<2;i++)
            {
                int x=53+i*130;
                for(int y=16;y<37;y++)
                {
                    int r=5+(y-16)/5;
                    R(x-r,y,r*2,1,White); R(x+r-4,y,4,1,Oak);
                }
                Box(x-3,29,6,8,Navy);
                for (int j=0;j<4;j++)
                {
                    double a=Math.Tau*(f+8*j)/32;
                    int u=x+(int)(14*Math.Cos(a)),v=20+(int)(14*Math.Sin(a));
                    L(x,20,u,v,Ink); L(x+1,20,u+1,v,Red);
                    R(u-1,v-1,4,4,Gold);
                }
                O(x,20,3,3,Red);
            }
            for (int x=96;x<=144;x++)
            {
                int y=26+(x-120)*(x-120)/60;
                R(x,y,1,4,Oak); R(x,y,1,1,Gold); R(x,y-8,1,1,Wood);
                if (x%5==0) R(x,y-8,1,10,Wood);
            }
            DrawLabel("MINI GOLF",mid,2,Gold);
        }

        private void Panorama()
        {
            R(0,0,w,h,"36528b");
            R(2,8,w-4,b/4,"7178ad");
            R(2,b/4,w-4,b/4,"ce8595");
            R(2,b*2/5,w-4,b/2,"ffc177");
            O(w*3/4,b*2/5,key.Tower?16:9,9,White);
            for (int layer=0;layer<=1;layer++)
            for (int i=0;i<w;i+=12)
            {
                int top=b*2/5+((i*37+i/12*layer+layer*11)%27)+layer*18;
                string color = layer==0?"605d83":"36416b";
                R(i,top,12,b-top,color);
                if (i%48!=0) R(i+2,top-5,8,7,color);
                if (i%60==0) R(i+6,top-12,1,12,color);
                for (int j=top+3;j<b;j+=5)
                for(int k=0;k<3;k++)
                    R(i+2+k*3,j,2,2,(j+k+i)%5==0 ? Gold : layer==0?"8885a2":"4c5f87");
            }
            for (int x=3;x<w-3;x+=27)
            {
                R(x,4,2,b-8,Ink); R(x+2,4,1,b-8,Silver);
                L(x+4,19,x+14,9,Ice); L(x+4,23,x+10,17,Silver);
                R(x+6,4,15,2,White);
            }
            R(0,0,w,4,Navy); R(0,b-10,w,14,Navy);
            R(0,b-11,w,2,Silver); R(0,b-8,w,1,Cyan);
            R(0,b-25,w,2,Ink); R(0,b-26,w,1,White);
            for(int x=5;x<w-3;x+=18) R(x,b-24,2,13,Silver);
        }

        private void Planetarium()
        {
            Room("413161",Navy,"53558b");
            O(mid,66,108,62,Silver); O(mid,66,105,60,Ink);
            O(mid,65,101,55,"252a61");
            for(int j=0;j<3;j++)
            for(int i=0;i<170;i++)
            {
                int x=36+i, y=19+Math.Abs(78-i)/3+j;
                R(x,y,1,3,"4a3879");
            }
            for (int i=0;i<121;i++)
            {
                int x=32+(i*73)%175;
                int y=15+(i*53)%46+Math.Abs(mid-x)/4;
                R(x,y,(i+f)%13==0?3:1,1,i%3==0?Gold:Ice);
            }
            for(int i=0;i<2;i++)
            {
                int x=86+i*71+Wave(f/2)*4,y=33+8*i;
                int rx=key.Tower?19:11;
                O(x,y,rx,10,i==0?Gold:Blue);
                for(int j=-rx+2;j<rx;j++) R(x+j,y-1+j/6,1,3,i==0?Oak:Cyan);
                if(i==0)
                {
                    L(x-rx-8,y+7,x+rx+7,y-7,Silver);
                    L(x-rx-8,y+8,x+rx+7,y-6,White);
                }
            }
            R(0,65,w,h-65,Ink); R(0,65,w,2,"756bb3");
            for(int i=0;i<10;i++)
            {
                var chair=Point(key.Id,i,f,key.Tower);
                int x=(int)chair.X, y=(int)chair.Y;
                R(x-9,y,19,b-y,Navy); R(x-9,y,19,1,Cyan);
                R(x-9,y+1,2,b-y-1,Blue);
                R(x-6,y+3,4,1,Steel);
                Seat(x,y,Blue,i>=5);
            }
            DrawLabel("NIGHT SKY",mid,2,Cyan);
            if(key.Staff>1) Figure(w-11,b,2,true);
        }

        private void Wheel()
        {
            Panorama();
            // The broad ellipse in source space becomes a circle after the
            // tower's 27x64 bay projection. The gallery uses a 40x48 grid.
            int rx=key.Tower?100:52;
            for (int i=0;i<2;i++)
            for (int j=0;j<7;j++)
                L(mid+j-3,66,mid+(i==0?-1:1)*rx/2+j-3,b-7,j<2 ? Silver : Navy);
            for (int i=0;i<64;i++)
            {
                double a=Math.Tau*i/64, z=Math.Tau*(i+1)/64;
                for(int j=0;j<4;j++)
                {
                    int x=mid+(int)Math.Round((rx-j)*Math.Sin(a));
                    int y=66+(int)Math.Round((52-j)*Math.Cos(a));
                    L(x,y,mid+(int)Math.Round((rx-j)*Math.Sin(z)),66+(int)Math.Round((52-j)*Math.Cos(z)),j%3==0?Ink:PaleGold);
                    if (i%2==0 && j==1) R(x-1,y-1,3,3,(i+f)%4==0?White:Gold);
                }
            }
            for(int i=0;i<8;i++)
            {
                var hub=Cabin(i,f,key.Tower);
                int x=(int)hub.X,y=(int)hub.Y;
                L(mid,66,x,y,Navy); L(mid,65,x,y-1,Silver);
                L(mid,67,x,y+1,Gold);
            }
            O(mid,66,rx/5,10,Ink); O(mid,66,rx/6,8,Gold); O(mid,66,rx/8,6,Red);
            O(mid,66,rx/14,3,White);
            Box(mid-106,129,213,12,Steel); R(mid-105,130,211,2,Gold);
            for (int j=-95;j<=95;j+=10) R(mid+j,134,6,3,Navy);
            for(int i=0;i<8;i++)
            {
                var cabin=Cabin(i,f,key.Tower);
                int x=(int)cabin.X,y=(int)cabin.Y;
                int r=key.Tower?13:9;
                Box(x-r,y-11,r*2+1,23,Navy);
                R(x-r+2,y-8,2*r-3,14,"5382ad");
                R(x-r+2,y-8,2,12,Ice);
                R(x-r+1,y+4,2*r-1,6,Red);
                R(x-r+1,y-10,2*r-1,2,Gold);
                R(x-r+1,y+5,2*r-1,1,White);
                R(x-3,y+8,7,1,Gold);
            }
            DrawLabel("SKY WHEEL",31,6,Gold);
            int post=key.Tower?96:62;
            if (key.Staff>1) Figure(mid-post,b-12,2,true);
            if (key.Staff>2) Figure(mid+post,b-12,3,true,false,true);
        }

        private const string PaleGold="ffdfa5";
    }
}
