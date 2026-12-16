namespace VerticalDistrict.Game;

internal static partial class SubwayArt
{
    // One landing between two equal flights. Use the same step function for
    // the masonry, rubber handrails and walkers in both directions.
    internal static int StairX(int side,int level,int distance) =>
        side==0 ? 217-level*77-distance : 427+level*77+distance;
    internal static int Drop(int d) => d<32 ? d : d<45 ? 32 : d-13;

    private sealed partial class StationPainter
    {
        private void Hall(int y)
        {
            string grout=Dark(s.Wall,.18f), gleam=Light(s.Wall);
            R(0,y,Width,56,s.Wall);
            int tile = city switch { "hong-kong"=>3,"new-york"=>9,"shanghai"=>26,"dubai"=>22,"chicago"=>11,_=>7 };
            int high = city switch { "hong-kong"=>3,"new-york"=>5,"beijing"=>8,"san-francisco"=>14,_=>7 };
            for(int j=0;j<39;j+=high)
            {
                R(0,y+j,Width,1,grout);
                int start = city is "new-york" or "chicago" ? -(j/high%2)*4 : 0;
                for(int i=start;i<Width;i+=tile)
                {
                    R(i,y+j,1,high,grout);
                    if(city=="hong-kong" && (i*37+j*3)%11==0) R(i+1,y+j+1,2,2,Light(s.Wall,.13f));
                    if(tile>=20) R(i+1,y+j+1,tile-1,1,gleam);
                }
            }
            R(0,y+17,Width,4,s.Trim); R(0,y+21,Width,1,gleam);
            R(0,y+28,Width,2,s.Trim);
            if(city!="tokyo") R(0,y+16,Width,2,s.Line);
            R(0,y+37,Width,3,Smoke);
            R(0,y+39,Width,1,Dark(s.Trim));
            R(0,y+40,Width,15,s.Floor);
            R(0,y+40,Width,1,Steel);
            R(0,y+44,Width,1,Light(s.Floor));
            R(0,y+50,Width,1,Dark(s.Floor,.17f));
            for(int i=0;i<Width;i+=16)
            {
                L(i,y+41,i-6,y+54,Dark(s.Floor,.13f));
                if(i%64==0) R(i+2,y+45,7,1,Light(s.Floor));
            }
            if(y!=0) Tactile(0,y+52,Width);
            else { R(0,y+52,Width,2,Light(s.Floor)); R(0,y+54,Width,1,Smoke); }
            R(0,y+55,Width,8,Black); R(0,y+55,Width,1,Shade);
            R(0,y+62,Width,3,"454050");
            R(0,y,Width,3,Black); R(0,y+3,Width,1,Smoke);
            // The repeat follows the local station architecture, not the room grid.
            for(int i=0;i<Width;i+=80)
            {
                if(city is "osaka" or "dubai")
                {
                    for(int k=0;k<80;k++)
                    {
                        int rise=(k-40)*(k-40)/110;
                        R(i+k,y+3,1,rise+1,city=="osaka" ? "91665b" : "996732");
                        R(i+k,y+4+rise,1,2,city=="osaka" ? "dfad70" : "f9cc68");
                        R(i+k,y+6+rise,1,1,White);
                    }
                    if(city=="osaka")
                    {
                        R(i+39,y+3,2,6,Shade);
                        for(int k=-2;k<=2;k++) R(i+39+k*3,y+8,2,6-System.Math.Abs(k),White);
                        R(i+31,y+8,17,1,"815533");
                    }
                    else
                    {
                        for(int k=0;k<7;k++) L(i+12+k*4,y+38,i+33+k*4,y+7,"b8f1ee");
                    }
                }
                else if(city is "new-york" or "chicago")
                {
                    string iron=Dark(s.Pillar);
                    R(i,y+2,80,5,iron);
                    for(int k=0;k<80;k+=6) R(i+k,y+4,2,1,Light(s.Pillar));
                    R(i,y+7,80,2,s.Pillar);
                    for(int n=0;n<10;n++)
                    {
                        R(i+n,y+7,1,12-n,iron); R(i-n,y+7,1,12-n,iron);
                    }
                    if(city=="new-york")
                    {
                        R(i,y+22,80,4,"d3af54");
                        for(int j=0;j<80;j+=4) R(i+j,y+23,2,2,s.Trim);
                        Box(i+17,y+14,46,16,s.Trim,"fcdb88");
                        Text("42 STREET",i+40,y+19,White);
                    }
                    else
                    {
                        R(i,y+19,80,5,White);
                        R(i,y+24,80,2,"be3d3f");
                        R(i,y+26,80,3,"194584");
                    }
                }
                else if(city=="san-francisco")
                {
                    for(int k=0;k<80;k+=20)
                    {
                        Box(i+k,y+3,20,10,"736d6b","99958b");
                        R(i+k+1,y+11,18,2,"e6d9bb");
                        L(i+k,y+3,i+k+4,y+11,"c1a68b");
                        L(i+k+19,y+3,i+k+15,y+11,"c1a68b");
                    }
                    for(int k=0;k<80;k+=8) R(i+k,y+21,7,7,(i+k)%16==0 ? "7b4e23" : "cf732c");
                }
                else if(city=="beijing")
                {
                    R(i,y+3,80,5,"2f5656");
                    for(int j=0;j<80;j+=8)
                    {
                        R(i+j,y+4,6,1,"ddaf54"); R(i+j+4,y+5,2,2,"ddaf54"); R(i+j,y+6,3,1,"ddaf54");
                    }
                    R(i,y+8,80,2,"d54336"); R(i,y+10,80,1,"ffc655");
                    R(i+8,y+8,1,5,Black);p.Oval(i+8,y+16,4,4,"cb2a26");
                    R(i+6,y+20,5,1,Lemon); R(i+8,y+21,1,3,"c93225");
                }
                else if(city=="shanghai")
                {
                    for(int k=0;k<80;k+=5) R(i+k,y+3,3,5,Steel);
                    for(int k=0;k<5;k++) L(i+1+k,y+36,i+23+k,y+9,k==2 ? White : Silver);
                }
                else if(city=="seoul")
                {
                    p.Oval(i+40,y+20,18,8,s.Line);
                    p.Oval(i+40,y+20,16,6,White);
                    Text("GANGNAM",i+40,y+18,Black);
                }
                if(city!="osaka")
                {
                    R(i+21,y+3,38,3,Smoke);
                    R(i+23,y+4,34,2,White);
                    R(i+25,y+6,30,1,Ice);
                }
                if(y==64) { R(i+8,124,62,3,Smoke); R(i+10,125,58,2,White); }
            }
        }

        private void Column(int x,int y)
        {
            var c=s.Pillar;
            int foot=y+48;
            int width=city=="dubai" ? 6 : 5;
            R(x-8,foot,19,2,Dark(s.Floor,.25f));
            R(x-width-1,y+2,width*2+3,46,Shade);
            R(x-width,y+2,width*2,45,Dark(c));
            R(x-width+1,y+2,width+2,45,c);
            R(x-2,y+2,2,45,Light(c,.67f));
            R(x+2,y+2,1,45,Light(c,.24f));
            if(city is "chicago" or "new-york")
            {
                R(x-4,y+2,8,44,Dark(c,.25f));
                R(x-3,y+3,2,43,c);
                for(int j=6;j<45;j+=5) {R(x+3,y+j,1,1,Silver); R(x-5,y+j,1,1,Silver);}
                Box(x-6,y+13,13,12,Black,Silver);
                Text(city=="new-york"?"42":s.Code,x,y+16,White);
            }
            else if(city=="san-francisco")
            {
                for(int j=0;j<10;j++) R(x-15+j,y+2+j,31-j*2,1,c);
                R(x-4,y+10,9,36,c);
                R(x-4,y+21,10,6,s.Trim);
            }
            else if(city=="hong-kong")
            {
                for(int j=5;j<46;j+=3) R(x-5,y+j,10,1,Dark(c,.19f));
            }
            else if(city=="beijing"||city=="dubai")
            {
                for(int j=0;j<8;j++) R(x-13+j,y+2+j,27-2*j,1,j%3==0 ? "ffe57a" : "b88338");
                R(x-5,foot-7,11,2,"ffdc72");
            }
            R(x-6,y+1,13,2,Dark(c,.38f));
            R(x-6,foot-4,13,4,Smoke); R(x-5,foot-3,6,3,Silver); R(x-2,foot-3,2,3,White);
            R(x-6,foot,13,1,Shade);
        }

        private void Tactile(int x,int y,int width)
        {
            R(x,y,width,4,"a08b39"); R(x,y+1,width,2,"ffe03a");
            for(int i=x;i<x+width;i+=4) {R(i,y+1,2,1,"fffaae");R(i+1,y+2,2,1,"cc8e21");}
        }

        private void Portal(int x)
        {
            Box(x-12,9,75,31,Shade,Smoke);
            R(x-9,11,69,25,"182637");
            for(int j=0;j<32;j+=4)
            {
                int w=34-j/3;
                R(x+24-w,15+j,2*w,4,Smoke);
                R(x+24-w,15+j,2*w,1,White);
                R(x+24-w,18+j,2*w,1,Shade);
            }
            for(int i=0;i<3;i++)
            {
                int a=x-9+33*i;
                L(a,12,x+1+23*i,43,Black);
                L(a+1,12,x+2+23*i,43,Silver);
            }
            R(x-9,8,68,2,s.Line);
        }

        private void StairFlight(int side,int level,bool rail)
        {
            int start=49+level*64;
            int sign=side==0?-1:1;
            for(int j=0;j<=77;j++)
            {
                int x=StairX(side,level,j);
                int y=start+Drop(j);
                int step=start+Drop(j<32 ? j-j%3 : j<45 ? j : j-(j-45)%3);
                if(rail)
                {
                    R(x,y-14,1,2,Black); R(x,y-14,1,1,Steel);
                    if(j%8==0 || j==77) { R(x,y-12,1,13,Shade); R(x+sign,y-12,1,12,Silver); }
                    continue;
                }
                // Open slab, rear balustrade, steel underside, illuminated treads.
                if(j<26) R(x,start,1,14,Black);
                R(x,y-15,1,21,Shade);
                R(x,y-14,1,13,Steel);
                R(x,y-12,1,9,j%12==0 ? White : Silver);
                R(x,y-18,1,3,Black);
                R(x,y-18,1,1,Silver);
                R(x,step,1,9,Black);
                R(x,y+5,1,3,"5b6379");
                R(x,y+8,1,1,"131625");
                R(x,step+2,1,1,Smoke);
                R(x,step,1,1,j is <3 or >=74 or >=32 and <=44 ? Lemon : White);
                if(j is >=32 and <=44)
                {
                    R(x,step+2,1,4,Smoke);
                    R(x,step+7,1,2,Black);
                }
            }
        }
    }
}
