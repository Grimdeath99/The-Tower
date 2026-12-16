namespace VerticalDistrict.Game;

internal static partial class LeisureArt
{
    private sealed partial class Painter
    {
        private void Games()
        {
            switch (key.Id)
            {
                case "video-arcade":
                case "rhythm-arcade":
                    bool dance = key.Id == "rhythm-arcade";
                    Room("35265a","362851","644196");
                    for (int i=0;i<(dance ? 3 : 4);i++)
                    {
                        int x = dance ? 46 + i*55 : 27 + i*34;
                        string trim = Colors[2+i];
                        int size = dance ? 20 : 11;
                        Box(x-size+3,6,size*2+1,36,trim);
                        R(x-size+5,8,2*size-3,33,Navy);
                        Box(x-size+6,10,2*size-5,17,"222141");
                        R(x-size+5,8,2*size-3,1,White);
                        if (dance)
                        {
                            for (int u=-1;u<=1;u++)
                            {
                                int v = 12+(f+u*2+8)%8;
                                string flash = Colors[(u+f+1)%8];
                                R(x+u*8,v+2,3,4,flash);
                                for (int j=0;j<3;j++) R(x+u*8+1-j,v+j,j*2+1,1,flash);
                            }
                            for (int j=-1;j<=1;j++)
                            {
                                Box(x-5+j*11,37,12,7,j==(f%3)-1 ? White : trim);
                                R(x-2+j*11,40,6,1,Ink);
                            }
                            for (int u=-1;u<=1;u+=2)
                            {
                                int cx = x+3+16*u;
                                O(cx,32,4,4,Ink); O(cx,32,3,3,Steel); O(cx,32,2,2,Ink);
                            }
                        }
                        else
                        {
                            int ship = x+2+Wave(f+i)*2;
                            for (int j=0;j<3;j++) R(ship-j,21+j,j*2+1,1,Gold);
                            for (int k=0;k<4;k++)
                            {
                                int u = x-2+6*(k%2)+Wave(f/2);
                                int v = 13+4*(k/2);
                                R(u,v,4,2,trim); R(u+1,v-1,2,4,trim); R(u+1,v,1,1,Navy);
                            }
                            R(ship,20-f%6,1,2,White);
                            Box(x-10,27,25,5,Steel); R(x-4,25,1,4,Ink); R(x-5,24,3,2,Red);
                            R(x+5,28,2,1,Red); R(x+9,28,2,1,Gold);
                            R(x-4,34,11,6,Ink); R(x-2,35,3,2,trim); R(x+3,36,2,2,Red);
                        }
                    }
                    DrawLabel(dance?"BEAT":"ARCADE",mid,2,Pink);
                    break;
                case "board-game-room":
                case "billiards-hall":
                    Tables(key.Id=="billiards-hall");
                    break;
                case "bowling-club":
                    Bowling();
                    break;
                case "esports-arena":
                    Esports();
                    break;
            }
            Desk(10);
        }

        private void Tables(bool pool)
        {
            Room(pool?"365750":"a46648","a46f53",Wood);
            for (int x=19;x<w-20;x+=17)
            {
                Box(x,7,17,17,pool?Navy:Wood);
                for (int j=0;j<5;j++)
                    R(x+2+j*3,pool?9:13+j%3,2,pool?13:7, pool ? (j%2==0?Gold:Oak) : Colors[(j+x)%8]);
            }
            for (int i=0;i<2;i++)
            {
                int x = pool ? 58+85*i : 47+66*i;
                int side = pool ? 35 : 17;
                R(x,4,1,11,Ink);
                for (int j=0;j<6;j++) R(x-4-j,10+j,9+j*2,1,j<5 ? "226760":Gold);
                R(x-6,16,13,1,White);
                Box(x-side+3,32,6,12,Wood); Box(x+side-8,32,6,12,Wood);
                Box(x-side,24,side*2+1,13,Oak); R(x-side+2,26,side*2-3,8,pool?"188357":"834035");
                if (pool)
                {
                    for (int j=-1;j<=1;j++)
                    {
                        O(x+j*32,26,2,1,Ink); O(x+j*32,33,2,1,Ink);
                    }
                    for (int j=0;j<3;j++)
                    for (int k=0;k<=j;k++) O(x+10+3*j,30-j+2*k,1,1,Colors[(j+k)%8]);
                    O(x-16+2*f,30,1,1,White);
                }
                else
                {
                    for (int j=0;j<4;j++)
                    for (int k=0;k<6;k++)
                        R(x-9+k*3,26+j*2,3,2,(j+k)%2==0 ? White : Navy);
                    R(x-5+f,24,3,6,Red); R(x+4,29,3,4,Gold);
                    for (int j=-1;j<=1;j+=2) Seat(x+j*18,43,"337174",j==1);
                }
            }
            DrawLabel(pool?"POOL":"CLUB",mid,3,Gold);
        }

        private void Bowling()
        {
            Room("2b3b64","a8644d","88445b");
            for (int i=0;i<2;i++)
            {
                int x = 68 + i*106;
                Box(x-31,7,63,18,"142645");
                for (int j=0;j<21;j++)
                {
                    int span = 28+j;
                    R(x-span,23+j,2*span,1,Wood);
                    R(x-span+4,23+j,2*span-8,1,j==15?Red:"f3b264");
                    for (int k=-3;k<=3;k++) R(x+k*span/5,23+j,1,1,Oak);
                }
                for (int j=0;j<4;j++)
                for (int k=0;k<=j;k++)
                {
                    int u=x+6*k-3*j, v=24-2*j;
                    if (f==7 && k!=1) { R(u-1,v-2,5,2,White); continue; }
                    R(u,v-7,2,7,White); R(u,v-5,2,1,Red); R(u-1,v-2,4,2,Ice);
                }
                O(x-11+2*f,38-2*f,5-f/3,5-f/3,i==0?Blue:Wine);
                R(x-12+2*f,36-2*f,2,1,Ice);
                for (int k=-1;k<=1;k+=2)
                {
                    int u = x+k*40;
                    Box(u-8,5,16,13,Ink);
                    for (int j=0;j<3;j++) R(u-6,7+j*3,5+(i+j+f)%6,2,Colors[(j+1)%8]);
                }
            }
            DrawLabel("STRIKE",mid,2,Red);
            if (key.Staff>=2) Figure(w-10,b,2,true);
        }

        private void Esports()
        {
            Room("212340","2c3371","474178");
            for (int i=0;i<2;i++)
            {
                int x = 25+i*120;
                string led = i==0?Cyan:Pink;
                Box(x,6,110,40,"101832",led);
                R(x+2,8,106,13,"713493");
                O(x+34,16,7,7,Gold);
                for (int j=0;j<21;j++)
                {
                    int height = 3+(j*13)%11;
                    R(x+2+j*5,25-height,5,height,Ink);
                    R(x+3+j*5,27-height,2,1,led);
                }
                for (int y=0;y<19;y++)
                {
                    R(x+41-y*2,25+y,27+y*4,1,Steel);
                    R(x+42-y*2,25+y,25+y*4,1,Navy);
                    if ((f+y)%5<3) R(x+55,25+y,2,1,White);
                }
                int car = x+50+Wave(f/2+i)*13;
                Box(car-7,33,15,7,led);
                R(car-4,31,9,4,Blue); R(car-6,37,4,2,Red); R(car+3,37,4,2,Red);
                Text(i==0?"EAST":"WEST",x+88,11,White);
                for (int k=0;k<7;k++) R(x+6+14*k,48,9,2,led);
            }
            DrawLabel("RACING",mid,3,Gold);
            for (int i=0;i<6;i++)
            {
                int x = 37+i*41;
                Seat(x,90,i<3?Blue:Wine,false);
                Box(x+6,74,19,16,Navy);
                R(x+7,75,17,2,i<3?Cyan:Pink);
                Box(x+7,59,17,14,Ink,Steel);
                for (int j=0;j<5;j++) R(x+9+j*2,67-j,j+1,5,Colors[(i+f)%8]);
                R(x+14,71,3,3,Steel);
            }
            if (key.Staff>=2) Figure(w-10,b,2,true);
            if (key.Staff>=3)
            {
                Box(3,54,20,7,Steel); R(5,55,16,1,Cyan);
                Figure(14,54,3,true);
                R(3,45,19,1,Silver);
                for(int u=3;u<24;u+=6) R(u,46,1,8,Steel);
            }
        }
    }
}
