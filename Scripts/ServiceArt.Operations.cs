namespace VerticalDistrict.Game;

internal static partial class ServiceArt
{
    private sealed partial class Painter
    {
        private void Operations(int capacity)
        {
            bool centre=key.Id=="tower-service-center";
            for(int y=b;y>0;y-=48)
            {
                Floor(y,key.Id=="central-laundry"?"65a7b3":key.Id=="recycling-center"?"467966":"425271",
                    Steel,"73829b");
                R(0,y-37,w,2,Navy);
                R(0,y-35,w,1,Silver);
                for (int x=3;x<w;x+=24)
                {
                    R(x,y-42,3,7,Ink); R(x+6,y-39,15,2,Ice);
                    R(x,y-9,11,2,Gold);
                }
            }

            // Jobs have a board light, separate from the dispatchers' home
            // posts. Away staff are rendered on their real routes or targets.
            int available=key.Staff;
            if(centre)
            {
                Counter(w-27,44,0,Gold,Navy);
                available=Math.Max(0,available-1);
                Box(w-78,13,39,24,Spruce);
                for (int i=0;i<8;i++)
                {
                    int x=w-75+i%4*8,y=16+i/4*9;
                    Box(x,y,7,7,(key.Jobs & (1<<i))!=0?Gold:Mint);
                }
            }

            for(int i=0;i<capacity;i++)
            {
                var place=Place(key.Id,i);
                int x=(int)place.X,y=(int)place.Y;
                bool assigned=(key.Jobs & (1<<i))!=0;
                string room=centre ? i<3?"maintenance-shop":i<6?"service-room":"security-room" : key.Id;
                switch(room)
                {
                    case "security-room": Patrol(x,y,i,assigned); break;
                    case "service-room": Janitor(x,y,i,assigned); break;
                    case "maintenance-shop": Workshop(x,y,i,assigned); break;
                    case "central-laundry":
                        Washer(x+11,y-1,i,assigned);
                        R(x-24,y-31,22,2,Navy); R(x-24,y-29,2,23,Navy);
                        for (int j=0;j<4;j++) R(x-20,y-28+j*4,15,3,j%2==0?Pearl:Cyan);
                        Basket(x-17,y,i);
                        break;
                    case "recycling-center": Sorter(x,y,i,assigned); break;
                }
                Box(x-21,y-32,8,7,Navy);
                R(x-19,y-30,4,3,assigned?f%4==0?White:Gold:Mint);
                if (!assigned && available>0)
                {
                    available--;
                    Figure(x-6,y,i,room=="service-room"?Teal:room=="security-room"?Blue:Gold);
                }
            }
            DrawLabel(key.Id switch
            {
                "security-room"=>"SECURITY", "service-room"=>"JANITORS",
                "maintenance-shop"=>"WORKSHOP", "central-laundry"=>"LINEN",
                "recycling-center"=>"SORTING", _=>"TOWER SERVICES"
            },mid,2,centre?Butter:Cyan);
        }

        private void Patrol(int x,int y,int i,bool away)
        {
            for(int j=0;j<2;j++)
            {
                int u=x-17+19*j;
                Box(u,y-31,19,14,Ink,Steel);
                R(u+2,y-29,15,10,Spruce);
                L(u+3,y-20,u+8,y-28,Teal); L(u+15,y-20,u+10,y-28,Teal);
                R(u+3,y-29,13,1,Ice);
                R(u+5+(f+j*3)%8,y-24,2,5,White);
                R(u+13,y-27,3,1,away?Gold:Mint);
            }
            Box(x-19,y-13,41,12,Navy);
            R(x-17,y-13,37,2,Silver);
            Box(x+1,y-18,14,7,Ice);
            for (int j=0;j<6;j++) R(x+3+j*2,y-6,1,3,j%2==0?Steel:Blue);
            R(x+16,y-20,2,8,Ink); R(x+16,y-22,2,2,Cyan);
        }

        private void Janitor(int x,int y,int i,bool away)
        {
            Box(x-17,y-30,33,24,Steel);
            for(int j=0;j<4;j++)
            {
                int u=x-14+j*7;
                R(u,y-24,5,8,Colors[(j+i)%8]); R(u+1,y-26,3,2,White);
                R(u,y-22,5,3,Pearl); R(u+1,y-28,5,2,Spruce);
            }
            R(x-16,y-16,31,2,Silver);
            R(x+17,y-29,2,24,Oak); R(x+14,y-7,9,5,Butter);
            if(away)
            {
                Box(x-9,y-9,15,8,Teal); R(x-4,y-8,3,5,White); R(x-6,y-7,7,2,White);
            }
            else
            {
                Box(x-3,y-14,18,12,Gold);
                R(x-7,y-17,5,3,Ink); R(x-3,y-16,2,4,Ink); R(x-1,y-12,14,3,Teal);
                O(x,y-2,2,2,Ink); O(x+11,y-2,2,2,Ink);
            }
        }

        private void Workshop(int x,int y,int i,bool away)
        {
            Box(x-22,y-31,45,19,"9b6343");
            for(int u=x-20;u<x+22;u+=4)
            for(int v=y-29;v<y-13;v+=4) R(u,v,1,1,Wood);
            for(int j=0;j<4;j++)
            {
                int u=x-14+j*9;
                R(u,y-27,2,12,Silver); R(u,y-20,2,5,j%2==0?Red:Gold);
                if (j%2==0) R(u-3,y-28,8,3,Ink);
                else { R(u-1,y-27,4,4,Silver); R(u,y-28,2,3,Wood); }
            }
            Box(x-25,y-12,51,12,Navy);
            R(x-24,y-12,49,2,Gold);
            for(int j=0;j<3;j++)
            {
                Box(x-22+j*15,y-10,15,8,Red);
                R(x-18+j*15,y-8,7,1,White);
            }
            if (!away)
            {
                Box(x-4,y-19,16,8,Gold); Box(x,y-21,8,3,Navy);
                R(x-1,y-17,3,2,Steel);
            }
        }

        private void Sorter(int x,int y,int i,bool on)
        {
            Box(x-28,y-27,57,15,Spruce);
            for (int j=0;j<5;j++)
            {
                int u=x-25+j*10+(on?f/2:0);
                R(u,y-23,6,9,Colors[(j+i)%8]); R(u+2,y-26,2,4,Ice);
            }
            Box(x-32,y-15,65,6,Ink,Silver);
            for(int j=0;j<8;j++) R(x-30+j*7+(on?f%6:0),y-13,3,2,Teal);
            for (int j=0;j<3;j++)
            {
                int u=x-23+j*16;
                Box(u,y-9,14,10,j==0?Gold:j==1?Blue:Teal);
                R(u+4,y-6,6,2,Ice); R(u+5,y-7,2,4,White);
            }
        }
    }
}
