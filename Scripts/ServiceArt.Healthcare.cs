namespace VerticalDistrict.Game;

internal static partial class ServiceArt
{
    private sealed partial class Painter
    {
        private void Healthcare(int capacity)
        {
            bool centre=key.Id=="medical-center";
            bool therapy=key.Id=="physiotherapy";
            bool eye=key.Id=="eye-clinic";
            bool dental=key.Id=="dental-office";
            bool aid=key.Id=="first-aid-room";
            for(int y=b;y>0;y-=48)
            {
                Floor(y,therapy?"f0bd85":eye?"847da0":"a9d8d0",therapy?Oak:eye?Plum:"6cb2b0",Pearl);
                for(int x=20;x<w-12;x+=28)
                {
                    Box(x-10,y-35,24,17,eye?Plum:"709ea8");
                    for(int i=0;i<4;i++)
                    {
                        R(x-8+i*5,y-33,4,12,eye?Navy:Ice);
                        R(x-8+i*5,y-26,3,5,i%2==0?Teal:Silver);
                    }
                }
                Cross(12,y-31,aid?Mint:White);
                Counter(12,y,(b-y)/24,White,Lagoon);
                if (!aid) Counter(w-12,y,1+(b-y)/24,White,Lagoon);
            }
            for(int i=0;i<capacity;i++)
            {
                var place=Place(key.Id,i);
                int x=(int)place.X,y=(int)place.Y;
                if(dental)
                {
                    Seat(x,y,Teal,false);
                    R(x-11,y-22,5,11,Navy); R(x-10,y-20,3,8,Ice);
                    R(x-14,y-6,29,3,Spruce); R(x-13,y-6,26,1,Silver);
                    Box(x+8,y-18,8,15,White);
                    R(x+10,y-15,4,2,Teal);
                    L(x+15,y-16,x+18,y-28,Ink); L(x+14,y-16,x+17,y-28,Pearl);
                    R(x+4,y-29,15,3,Silver); R(x+17,y-30,3,4,Navy);
                    O(x+5,y-26,5,3,Spruce); O(x+5,y-25,4,2,live&&f%4==0?White:Butter);
                    R(x+4,y-24,4,1,White);
                }
                else if (eye)
                {
                    Box(x+5,y-30,14,20,White);
                    Text("E",x+12,y-28,Ink);
                    for(int row=0;row<3;row++)
                    for(int j=0;j<=row+1;j++)
                        R(x+7+j*3,y-20+row*3,2,2,live&&f/3==row?Blue:Navy);
                    Seat(x,y,Plum,false);
                    Box(x+5,y-11,13,6,Silver); R(x+10,y-6,3,6,Ink);
                    R(x+6,y-19,2,9,Spruce); R(x+3,y-17,8,5,Ink);
                    R(x+4,y-16,3,2,Cyan); R(x+8,y-16,2,2,Ice);
                }
                else if(therapy)
                {
                    for(int j=0;j<6;j++)
                    {
                        R(x-8,y-29+4*j,16,2,Wood); R(x-8,y-29+4*j,16,1,Butter);
                    }
                    R(x-9,y-30,2,26,Bronze); R(x+8,y-30,2,26,Bronze);
                    Box(x-11,y-2,24,4,i%2==0?Blue:Wine);
                    O(x+9,y-6,5,5,i%2==0?Teal:Pink); O(x+7,y-8,2,1,Pearl);
                    L(x-7,y-27,x+Wave(f+i)*2,y-14,Navy);
                    L(x+8,y-27,x+Wave(f+i)*2,y-14,Ink);
                }
                else
                {
                    bool bedside=aid||centre&&i<5;
                    if(bedside)
                    {
                        Box(x-15,y-7,30,6,Ice); R(x-14,y-6,27,2,Pearl);
                        R(x-12,y-1,2,3,Ink); R(x+10,y-1,2,3,Ink);
                        R(x-14,y-11,8,5,White); R(x+7,y-6,8,6,Teal);
                        R(x+13,y-25,1,19,Navy); R(x+10,y-24,6,7,White);
                        R(x+11,y-21,4,3,Cyan);
                        R(x+12,y-17,1,6,Ice);
                    }
                    else
                    {
                        Seat(x,y,Blue,false);
                        Box(x+6,y-12,9,11,Pearl); R(x+7,y-10,7,2,Silver);
                        R(x+7,y-5,7,2,Teal); R(x+10,y-19,2,7,Navy);
                    }
                    if (i%2==0 || aid) Pulse(x-12,y-29,i);
                    else
                    {
                        Box(x-9,y-28,19,12,White,Steel);
                        Cross(x,y-22,Teal);
                    }
                }
            }
            DrawLabel(key.Id switch
            {
                "first-aid-room"=>"FIRST AID", "dental-office"=>"DENTAL", "eye-clinic"=>"OPTICS",
                "family-clinic"=>"FAMILY CLINIC", "physiotherapy"=>"PHYSIO", _=>"MEDICAL CENTER"
            },mid,2,therapy?Butter:Mint);
        }

        private void Cross(int x,int y,string color)
        {
            Box(x-5,y-5,11,11,Lagoon); R(x-1,y-4,3,9,color); R(x-4,y-1,9,3,color);
        }
        private void Pulse(int x,int y,int i)
        {
            Box(x,y,19,10,Spruce);
            R(x+2,y+5,15,1,Teal);
            int t = x+4+(live?(i*3+f)%8:3);
            L(t-1,y+5,t+1,y+2,Mint); L(t+1,y+2,t+3,y+7,Mint); L(t+3,y+7,t+5,y+5,Mint);
            R(x+15,y+2,2,1,live&&f%3!=0?Pink:Gold);
        }
    }
}
