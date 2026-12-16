namespace VerticalDistrict.Game;

internal static partial class ServiceArt
{
    private sealed partial class Painter
    {
        private void Education(int capacity)
        {
            bool art=key.Id=="art-school", play=key.Id=="daycare", lab=key.Id=="computer-lab";
            bool languages=key.Id=="language-school", hall=key.Id=="continuing-education";
            for(int y=b;y>0;y-=48)
            {
                Floor(y,lab?"657796":play?"f6cba0":"c89466",lab?Blue:Bronze,lab?"7992ac":"f0cc88");
                if(play)
                {
                    for(int i=0;i<5;i++) Pane(19+i*34,y-35,28);
                    for(int j=0;j<14;j++)
                    {
                        int x=13*j+9;
                        L(x,8,x+13,8,Ink);
                        for (int k=0;k<6;k++) R(x+k,9+k,11-k*2,1,Colors[j%8]);
                    }
                    for(int k=0;k<18;k++) R(10+k*10,y-4,9,4,Colors[(k+3)%8]);
                }
                else if(art)
                {
                    for(int x=20;x<w-25;x+=36) Pane(x,y-38,34);
                }
                else if(lab)
                {
                    for(int j=0;j<7;j++)
                    {
                        int x=7+27*j;
                        Box(x,y-36,24,24,Navy);
                        R(x+2,y-33,20,1,Steel);
                        for(int k=0;k<4;k++)
                        {
                            R(x+2,y-29+k*3,2,2,Cyan);
                            R(x+6,y-29+k*3,5+(k*j+f)%11,1,Silver);
                        }
                    }
                }
                else
                {
                    Box(25,y-36,w-52,20,"20534d",Wood);
                    R(26,y-18,w-54,2,Butter);
                    for(int x=35;x<w-39;x+=37)
                    {
                        if(languages)
                        {
                            Text(x%3==0?"ABC":"HELLO",x+8,y-30,Paper);
                            R(x-3,y-24,24,1,Teal);
                            continue;
                        }
                        if(x%2==0)
                        {
                            L(x,y-21,x+13,y-31,Ice); L(x+13,y-31,x+22,y-21,White);
                            R(x,y-21,23,1,Pearl); O(x+13,y-31,1,1,Gold);
                        }
                        else for(int j=0;j<6;j++)
                        {
                            int ht = 3+(j*7+f)%8;
                            R(x+j*4,y-20-ht,3,ht,j%2==0?Teal:Butter);
                        }
                    }
                }
                Counter(12,y,y==b?0:1,play?Pink:lab?Ice:Gold,lab?Navy:Wood);
                if(play || art || hall&&y==b) Counter(w-12,y,hall?2:1,Teal,Wood);
            }

            for(int i=0;i<capacity;i++)
            {
                var place=Place(key.Id,i);
                int x=(int)place.X,y=(int)place.Y;
                if(play)
                {
                    O(x,y-1,10,2,Plum); O(x,y-2,9,2,Colors[i%8]);
                    int u=x+6;
                    Box(u-2,y-6,5,5,Gold); Box(u+3,y-6,5,5,Red);
                    Box(u,y-10,5,5,Blue);
                    if (i%2==1) O(x-6,y-6,3,3,Red);
                }
                else if(art)
                {
                    L(x+9,y-27,x+2,y,Wood); L(x+9,y-27,x+16,y,Wood);
                    R(x+1,y-7,17,2,Oak);
                    Box(x+2,y-23,15,16,Paper,Wood);
                    R(x+3,y-22,13,7,i%2==0?"77bbce":Pink);
                    O(x+12,y-19,2,2,Butter);
                    for (int j=0;j<13;j++)
                    {
                        int hh=3+Math.Abs(j-7)/2;
                        R(x+3+j,y-8-hh,1,hh,Teal);
                    }
                    R(x+5,y-14,4,5,Red);
                    R(x+7,y-14,1,5,Butter);
                    L(x+5,y-14,x+7,y-16,Ink); L(x+7,y-16,x+9,y-14,Ink);
                    if (live) L(x+3,y-12,x+11,y-13+Wave(f+i)*2,Pearl);
                }
                else
                {
                    Seat(x,y,lab ? Blue : "995341",false);
                    R(x+5,y-8,2,8,Wood); R(x+15,y-8,2,8,Wood);
                    Box(x+3,y-12,16,5,lab?Steel:Oak);
                    if(lab)
                    {
                        Box(x+4,y-25,15,12,Spruce); R(x+10,y-14,3,3,Ink);
                        R(x+5,y-24,12,2,Blue);
                        for(int k=0;k<3;k++) R(x+6,y-21+2*k,3+(k+i+f)%7,1,k==2?Mint:White);
                        R(x+3,y-12,9,1,Ice);
                    }
                    else
                    {
                        Box(x+5,y-15,12,4,Paper); R(x+10,y-14,1,3,Bronze);
                        R(x+6,y-14,3,1,Steel);
                        if (live) L(x+12,y-15,x+15,y-20+Wave(f+i),Gold);
                    }
                }
            }
            DrawLabel(play?"DAYCARE":art?"ART SCHOOL":lab?"DIGITAL LAB":languages?"LANGUAGES":
                hall?"ACADEMY":"TUTOR",mid,2,play?Pink:lab?Cyan:Gold);
        }

        // Young dependents stay on the mat while their guardian is away.
        // On pickup this sprite is removed before the guardian starts home.
        private void Child(int x,int y,int i)
        {
            int t = live ? Wave(i+f) : 0;
            string face = i%2==0?"ffc898":"ce8756";
            R(x-4,y-13,8,6,Ink); R(x-2,y-12,5,5,face);
            R(x-3,y-14,6,3,i%2==0?Wood:Ink);
            R(x+1,y-10,1,1,Ink); R(x-2,y-8,4,1,face);
            Box(x-4,y-8,8,6,Colors[(i+2)%8]);
            R(x-3,y-3,8,2,Navy); R(x+3,y-2,4,2,Ice);
            L(x+2,y-6,x+6,y-7+t,face); R(x+5,y-9+t,3,3,Colors[i%8]);
        }
    }
}
