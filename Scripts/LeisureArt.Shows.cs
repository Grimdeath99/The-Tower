namespace VerticalDistrict.Game;

internal static partial class LeisureArt
{
    private sealed partial class Painter
    {
        private void Shows(int capacity)
        {
            bool gala = key.Id=="grand-concert-hall";
            Room(gala?"623654":"471e41","7b3040",Oak);
            Curtains(3,4,w-6,b-11);
            if (key.Id=="karaoke-room")
            {
                Box(23,7,67,22,Navy);
                Note(29,20,Cyan); Note(78,17,Pink);
                for (int i=0;i<3;i++)
                {
                    R(39,14+i*4,32-i*2,2,Steel);
                    R(39,14+i*4,live?(f*4+i*10)%30:14,2,i==1?Cyan:Gold);
                }
                Speaker(14,17); Speaker(100,14);
                DrawLabel("KARAOKE",mid,2,Pink);
                R(57,30,1,13,Silver); R(55,28,5,3,Ink); R(54,41,7,2,Ink);
            }
            else if (key.Id=="comedy-club")
            {
                Box(12,9,47,26,"93404b");
                for (int y=11;y<35;y+=4)
                {
                    R(13,y,45,1,Wine);
                    for (int x=17+(y%8);x<56;x+=10) R(x,y,1,4,Wood);
                }
                DrawLabel("LAUGHS",37,4,Gold);
                Box(7,37,48,7,Oak);
                R(45,22,1,15,Silver); R(42,21,5,3,Ink);
                R(40,22,3,1,White); R(42,35,7,2,Ink);
                if (key.Staff>0) Figure(35,37,0,true);
            }
            else if (key.Id=="multiplex-cinema")
            {
                Film();
                Desk(12);
                if (key.Staff>1) Figure(26,b,1,true);
            }
            else if (gala) Orchestra();
            else SmallStage(key.Id=="jazz-club");

            for (int i=0;i<capacity;i++)
            {
                if (!Seated(key.Id,i)) continue;
                var point = Point(key.Id,i,f,key.Tower);
                int x=(int)point.X,y=(int)point.Y;
                if (y<b-2)
                {
                    R(x-8,y,17,b-y,Ink);
                    R(x-8,y,17,1,Gold);
                    R(x-7,y+2,15,b-y-2,Wine);
                }
                Seat(x,y,gala?"c23d46":Red,FaceLeft(key.Id,i));
            }
            if (key.Id=="karaoke-room") Desk(11);
        }

        private void Curtains(int x,int y,int width,int height)
        {
            for (int j=0;j<width;j++)
            {
                int dist=Math.Min(j,width-1-j);
                int drop=dist<width/9 ? height : Math.Min(height,4+Math.Abs(j%28-14)/3);
                string cloth = (j%7) switch { 0=>Ink, 1 or 2=>Wine, 3 or 4=>"aa2752", 5=>Red, _=>"96233d" };
                R(x+j,y,1,drop,cloth);
                R(x+j,y+drop-2,1,2,Gold);
                if (drop==height) R(x+j,y+height*2/3,1,3,Gold);
            }
        }

        private void Speaker(int x,int y)
        {
            Box(x-5,y,11,18,Navy);
            O(x,y+5,3,3,Steel); O(x,y+5,2,2,Ink);
            O(x,y+12,4,4,Silver); O(x,y+12,3,3,Ink); O(x,y+12,1,1,Gold);
        }

        private void Note(int x,int y,string c)
        {
            O(x,y,2,1,c);
            R(x+2,y-6,1,7,c);
            L(x+2,y-6,x+5,y-4,c);
        }

        private void Film()
        {
            // Moving railcar silhouetted against the setting sun.
            Box(38,10,164,45,Ink,Gold);
            R(41,13,158,39,"785592");
            R(41,20,158,16,"ce6896"); R(41,26,158,13,"ff9c71");
            O(mid+23,28,key.Tower?20:11,11,"ffe88e");
            for (int x=41;x<199;x++)
            {
                int y=24+Math.Abs(x%34-17)*2/3;
                R(x,y,1,41-y,"945176");
                y=32+Math.Abs((x+13)%23-11)/2;
                R(x,y,1,43-y,"49386a");
            }
            R(41,42,158,10,"365778");
            for (int k=0;k<23;k++) R(42+(k*37+f)%146,43+k%8,3+k%7,1,k%3==0?Oak:"69678d");
            R(41,41,158,2,Ink);
            for (int x=45;x<199;x+=21) R(x,43,3,9,Ink);
            for (int i=0;i<3;i++)
            {
                int x=52+f*5+19*i;
                Box(x,34,19,7,Red);
                for(int u=0;u<4;u++) R(x+2+4*u,35,3,3,White);
            }
            DrawLabel("CINEMA",mid,2,Gold);
            Speaker(20,32); Speaker(w-20,32);
            for (int x=8;x<w-7;x+=11) R(x,56,4,2,Gold);
        }

        private void SmallStage(bool jazz)
        {
            string color=jazz?"713b83":"32458b";
            Box(14,13,w-28,48,color);
            for (int k=0;k<73;k++)
            {
                int x=18+k*83%(w-37);
                R(x,16+k*67%38,1+(k+f)%2,1,(k+f)%4==0?Gold:Ice);
            }
            if (jazz)
            {
                for (int k=0;k<9;k++) Note(40+k*13,29+Wave(k+f)*6,k%2==0?Pink:Gold);
                Box(12,79,71,13,Wood); R(12,79,71,2,Gold);
                if (key.Staff>0) Figure(30,79,0,true);
                Box(35,65,21,13,Ink);
                R(33,67,20,3,White);
                for (int i=0;i<6;i++) R(34+i*3,67,1,2,Ink);
                if (key.Staff>1) Figure(65,79,1,true);
                O(73,71,5,6,Gold); R(71,61,3,10,Gold); O(73,71,3,4,Oak);
                DrawLabel("BLUE NOTE",mid,6,Gold);
            }
            else
            {
                O(75,28,key.Tower?19:10,10,White); O(79,26,key.Tower?17:9,9,color);
                for (int i=0;i<4;i++)
                {
                    int x=19+i*23,y=25+i%2*10;
                    Box(x,y,22,44,Steel);
                    for (int j=0;j<3;j++)
                    {
                        R(x+8*j,y-6,6,7,Silver);
                        R(x+4+j*6,y+7,2,7,Gold);
                    }
                }
                Box(10,78,50,14,Wood); R(10,78,50,2,Gold);
                for (int i=0;i<key.Staff;i++) Figure(17+15*i+Wave(f+i),78,i,true,false,i%2==1);
                DrawLabel("PLAYHOUSE",mid,5,Gold);
            }
        }

        private void Orchestra()
        {
            Box(14,7,w-28,66,"301f47",Gold);
            for (int k=0;k<45;k++)
            {
                int height=20+Math.Abs(k%15-7)*4;
                int x=27+k*6;
                R(x,66-height,5,height,Oak); R(x+1,66-height,2,height,Gold);
                R(x,66-height,5,2,White); R(x,70-height,5,2,Ink);
            }
            Curtains(7,4,w-14,73);
            for (int i=0;i<6;i++)
            {
                int x=40+i*48;
                R(x,4,1,17,Gold);
                for (int j=0;j<4;j++) R(x-9+2*j,20+3*j,18-j*4,2,Gold);
                for (int j=-3;j<=3;j++) R(x+3*j,17+j%2,1,4,White);
                R(x,31,2,4,White);
            }
            Box(11,70,234,11,Wine,Gold);
            for (int x=15;x<242;x+=9) R(x,72,3,6,Oak);
            DrawLabel("GRAND CONCERT HALL",mid,5,Gold);
            for (int k=0;k<6;k++)
            {
                int x=89+k*17;
                O(x,94+Wave(f+k),3,3,Gold);
                R(x+1,82+Wave(f+k),2,12,Gold);
            }
            Box(8,124,71,16,Wood); R(9,124,68,2,Gold);
            for (int i=0;i<key.Staff;i++)
            {
                int x = 14+i*13;
                Figure(x,124,i,true,false,i==4);
                if (i<4)
                {
                    O(x+4,115,3,5,Oak); R(x+4,105,1,11,Gold);
                    L(x-2,111+Wave(f+i),x+8,118+Wave(f+i),Ice);
                }
                else L(x-4,115,x-9,103+Wave(f)*5,White);
            }
        }
    }
}
