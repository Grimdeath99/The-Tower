namespace VerticalDistrict.Game;

internal static partial class LeisureArt
{
    private sealed partial class Painter
    {
        private void Fitness()
        {
            switch (key.Id)
            {
                case "cardio-club":
                    Studio("CARDIO", "3394ac", Cyan);
                    for (int i=0;i<4;i++)
                    {
                        int x = 29 + 34*i;
                        Box(x-10,b-5,25,5,Steel);
                        R(x-8,b-4,17,1,Silver);
                        for (int j=0;j<3;j++) R(x-8+j*6+f%6,b-4,2,1,Ink);
                        L(x+8,b-4,x+12,b-18,Ink);
                        L(x+9,b-4,x+13,b-18,Steel);
                        Box(x+6,b-22,9,6,Cyan);
                        R(x+7,b-20,2+f%5,1,Navy);
                        R(x+4,b-15,9,2,Ink);
                        R(x-10,b-3,3,2,Red);
                    }
                    break;
                case "yoga-studio":
                    Room("b78766","e5aa66","f5c990");
                    for (int i=0;i<5;i++)
                    {
                        int x = 27 + 28*i;
                        Box(x-11,6,23,26,"95beaa",Wood);
                        R(x-9,8,19,10,"ffce89");
                        O(x+3,14,4,4,White);
                        for (int t=0;t<19;t++)
                            R(x-9+t,17+Wave(t/3+i),1,4, "ce9662");
                        R(x-10,23,21,3,"688269");
                        R(x-9,28,19,1,"dfdf9d");
                        R(x-2,7,1,24,Wood);
                        R(x-10,19,21,1,Wood);
                        Box(x-11,39,23,5,Colors[(i+2)%8], Wood);
                        O(x+9,40,2,2,Colors[i]);
                    }
                    DrawLabel("LOTUS", mid, 2, Gold);
                    for (int i=0;i<3;i++)
                    {
                        R(w-10+2*i,13+i*5,1,20,"286550");
                        for (int j=0;j<5;j++) O(w-10+2*i+Wave(j+i),14+4*j+i,2,1,j%2==0?Mint:"6ea245");
                    }
                    Box(w-13,b-10,9,9,Red);
                    break;
                case "cycling-studio":
                    Studio("SPIN", "52417d", "dc7ae3");
                    for (int i=0;i<5;i++)
                    {
                        int x = 31+i*35;
                        O(x+8,37,5,5,Ink); O(x+8,37,4,4,Cyan); O(x+8,37,3,3,Navy);
                        R(x+8+Wave(f+1)*2,37+Wave(f)*2,1,1,White);
                        R(x-6,42,21,2,Ink);
                        L(x-4,42,x+8,31,Steel); L(x-4,35,x+8,37,Gold);
                        R(x-4,31,2,11,Ink); R(x-7,31,8,2,Pink);
                        L(x+10,25,x+7,36,Silver); R(x+5,24,10,3,Ink);
                        R(x+8,24,4,1,Cyan);
                    }
                    break;
                case "strength-gym":
                    Studio("IRON", "765257", Red);
                    for (int i=0;i<6;i++)
                    {
                        int x = 29+i*30;
                        R(x-10,13,2,31,Ink); R(x+10,13,2,31,Ink); R(x-10,13,22,2,Silver);
                        R(x-12,42,25,2,Navy);
                        for (int j=0;j<3;j++)
                        {
                            int y = 18+j*6;
                            R(x-10,y,22,2,Steel);
                            foreach (int side in new int[]{ -1, 1 })
                            {
                                R(x+side*7-1,y-2,4,6,Ink);
                                R(x+side*7,y-1,2,3,Colors[(i+j)%3]);
                            }
                        }
                        Box(x-7,36,15,4,Wine);
                        R(x-5,40,2,3,Ink); R(x+3,40,2,3,Ink);
                    }
                    if (key.Staff >= 2) Figure(w-10,b,2,true);
                    break;
                case "climbing-gym": Climbing(); return;
                case "badminton-court": Court(); return;
            }
            Desk(10);
        }

        private void Studio(string name, string back, string accent)
        {
            Room(back,"51516c",Steel);
            Box(4,6,w-8,26,"8faaba");
            for (int x=5;x<w-6;x++)
            {
                int stripe = x%25;
                R(x,8,1,22,stripe<2 ? Navy : stripe<7 ? "7284a0" : "647294");
                if (stripe == 8 || stripe == 10) L(x,8,x-7,23,Silver);
            }
            for (int x=10;x<w-14;x+=25)
            {
                R(x,5,14,2,accent);
                R(x+2,5,9,1,White);
            }
            R(1,33,w-2,2,accent);
            DrawLabel(name,mid,2,accent);
        }

        private void Climbing()
        {
            Room("344163",Steel,"5e90a1");
            for (int i=0;i<5;i++)
            {
                int x = 33+i*35;
                Box(x-16,5,34,81,i%2==0?"b48a72":"7283a5");
                for (int t=0;t<31;t++)
                {
                    int start = 6+Math.Abs(14-t);
                    R(x-14+t,start,1,24,i%2==0?"d7ac82":"98a8bb");
                    R(x-14+t,55+t/2,1,12,i%2==0?"9f6f63":"54678a");
                }
                for (int k=0;k<11;k++)
                {
                    int y = 15+k*6;
                    int u = x + (k*11+i*7)%23-10;
                    O(u,y+1,3,2,Wine); O(u,y,3,1,Colors[(i+k/4)%8]); R(u-1,y-1,3,1,White);
                    R(x-12+(k*7+3)%23,y+3,4,2,Navy);
                }
                R(x,7,1,77,Ink); R(x+1,7,1,77,Gold);
                O(x,9,3,3,Ink); R(x,8,2,2,Silver);
                Box(x-15,84,33,8, i%2==0 ? Blue : "208789"); R(x-14,85,31,1,Ice);
            }
            DrawLabel("ASCENT",mid,3,Gold);
            Desk(10); if (key.Staff>=2) Figure(w-10,b,2,true);
        }

        private void Court()
        {
            Room("276c74","438e63","469692");
            for (int x=7;x<w-23;x+=24)
            {
                Box(x,8,21,29,"638fb7");
                R(x+1,21,19,15,"9bdbe0");
                R(x+3,10,3,23,Ice); R(x+1,16,19,2,Navy);
                R(x+3,6,16,2,White);
                Box(x+2,42,20,20,"24585d", "40898a");
                R(x+2,62,20,2,Navy);
            }
            DrawLabel("SHUTTLE",mid,7,Gold);
            R(4,69,w-8,22,"2c8467");
            R(20,71,w-40,1,Ice); R(11,89,w-22,1,Ice);
            for (int s=-1;s<2;s+=2)
            {
                L(mid+99*s,71,mid+109*s,89,White);
                L(mid+48*s,71,mid+52*s,89,White);
                R(mid+90*s,73,2,14,Ice);
            }
            R(mid-90,80,180,1,White);
            R(mid-1,52,3,39,Ink); R(mid,53,1,36,Gold);
            for (int j=0;j<6;j++) L(mid-6,47+j*3,mid+3,54+j*3,j==0?White:Silver);
            for (int j=0;j<4;j++) L(mid-6+j*3,47+j*2,mid-6+j*3,62+j*2,Silver);
            if (live)
            {
                int t = Math.Abs(f-8);
                int x = 73 + 12*t, y = 22 + (t-4)*(t-4)*2;
                O(x,y,2,1,Gold);
                L(x,y-1,x+(f<8?4:-4),y-3,White); R(x-1,y-2,3,2,White);
            }
            Desk(11);
        }
    }
}
