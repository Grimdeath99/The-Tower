namespace VerticalDistrict.Game;

internal static partial class DecorArt
{
    private sealed partial class Painter
    {
        private void Gallery(string id)
        {
            switch(id)
            {
                case "print-gallery":
                    R(2,3,w-4,31,"cab590");
                    for(int i=0;i<4;i++)
                    {
                        int x=36+i*35;
                        Print(x,8,26,22,i);
                        R(x-5,31,11,2,Walnut);
                        R(x-4,31,9,1,Cream);
                        R(x-5,3,11,3,Ink); R(x-4,5,9,1,Gold);
                        if(i==f) p.Glow(x,16,19,19,"ffc667");
                    }
                    Barrier(23,b-1,w-33);
                    break;
                case "ceramics-gallery":
                    R(2,3,w-4,31,"4a675f");
                    for(int i=0;i<5;i++)
                    {
                        int x=38+i*35;
                        R(x-15,4,30,30,Ink); O(x,14,13,9,"a68b66"); R(x-13,14,27,17,"a68b66");
                        p.Glow(x,14,14,14,Gold);
                        Vase(x,31,i%2==0?"235890":"2c7d7a",i%2==0?Ice:"a1ffc3",i%3);
                        R(x-15,31,30,3,Wood); R(x-14,31,28,1,Pale); R(x-5,33,10,2,Gold);
                        SkySpark(x-3,21);
                    }
                    Barrier(24,b-1,w-35); break;
                case "city-archive":
                    Glass(3,b-9,true);
                    Plinth(cx,b-3,143,10);
                    for(int i=0;i<13;i++)
                    {
                        int x=53+i*10, tall=9+Noise(i,7,17), y=b-13-tall;
                        R(x,y,9,tall,Ink); R(x+1,y+1,7,tall-1,i%2==0?"97505e":"435479");
                        R(x+1,y+1,2,tall-1,i%2==0?"df9270":"81aec5");
                        for(int j=0;j<tall-3;j+=4) R(x+4,y+2+j,3,2,i%3==0?Gold:Ice);
                        R(x+2,y-2,4,2,Steel);
                    }
                    R(44,b-15,153,3,Walnut); R(44,b-15,153,1,Steel);
                    for(int i=0;i<4;i++)
                    {
                        int x=48+f*22+i*19;
                        R(x,b-21,18,8,"cf3e3a"); R(x,b-21,18,1,Ice);
                        for (int k=0;k<4;k++) R(x+1+k*4,b-20,3,3,k==3?Gold:Ice);
                        R(x+2,b-14,14,2,Ink);
                    }
                    RestSpots(id); break;
                case "coral-gallery":
                    R(2,2,w-4,b-13,"132e51"); R(6,5,w-12,69,"0c6389");
                    R(6,5,w-12,17,"248aa3"); R(6,5,w-12,4,"5ccbcc");
                    for(int j=0;j<3;j++)
                    {
                        int x=50+j*72;
                        p.Glow(x,10,43,56,"52bee1");
                        for (int i=0; i<4;i++) L(x+i*5+10,6,x+i*4-7,35+i*2,"62b6ca");
                    }
                    for(int x=7;x<w-7;x+=14) Rock(x,77,8+Noise(x,1,7));
                    for(int i=0;i<12;i++)
                    {
                        int x=14+i*19;
                        Coral(x,70,15+Noise(i,9,16),i%2==0?"f86c6a":"ffaf59");
                        Fern(x,75,14+Noise(i,2,10));
                    }
                    for(int i=0;i<26;i++)
                    {
                        int x=11+Noise(i,7,w-22), y=14+(Noise(i,4,55)+55-f*4)%55;
                        O(x,y,2,2,"8be3dc"); O(x,y,1,1,"257e9c"); Dot(x,y-1,Ice);
                    }
                    for (int i=0;i<13;i++)
                    {
                        int d=i<6?1:-1;
                        Fish(21+i*16+f*d*3,(i<6?20:28)+Noise(i,5,16)+Wave(i+f)*2,
                            i%3==0?Gold:i%3==1?"ff733d":"78f1de",d);
                    }
                    R(2,75,w-4,6,Ink); R(3,76,w-6,1,"67e9eb");
                    R(cx-21,77,42,7,"375173");
                    if(!tower) Sign(cx,78,"REEF",Ice);
                    else { Fish(cx-7,80,Gold); Fish(cx+7,80,Ice,-1); }
                    RestSpots(id,true); break;
                case "fossil-gallery":
                    R(0,0,w,h-12,"43415b");
                    for(int i=0;i<8;i++)
                    {
                        int x=4+i*34;
                        R(x,4,31,9,Ink); R(x+1,5,29,7,Ice);
                        L(x+10,5,x+6,11,Steel); L(x+17,5,x+13,11,Steel);
                        R(x,19,32,55,"50506c"); Frame(x+2,21,28,51,"646284");
                        p.Glow(x+15,12,25,48,"e6d3bc");
                    }
                    Plinth(cx,b-7,175,8);
                    R(77,42,2,36,Ink); R(190,43,2,35,Ink); R(236,44,2,39,Ink);
                    Fossil();
                    Barrier(59,b-1,w-116); RestSpots(id); break;
                case "planet-gallery":
                    R(2,2,w-4,b-10,"182044"); R(4,4,w-8,b-14,"212457");
                    for(int i=0;i<139;i++)
                    {
                        int x=7+Noise(i,7,w-14), y=8+Noise(i,1,64);
                        if(i%11==0) SkySpark(x,y); else Dot(x,y,i%3==0?Ice:"7685c5");
                    }
                    p.Glow(cx,42,110,40,"483e88");
                    for(int i=1;i<=4;i++)
                    {
                        for(int j=0;j<350;j++)
                        {
                            double a=j*Math.PI/175;
                            int x=(int)(cx+25*i*Math.Cos(a)), y=(int)(42+6*i*Math.Sin(a)-(x-cx)*0.12);
                            Dot(x,y,i%2==0?"9886d6":"4b98c5");
                        }
                        double t=i*2.7 + f*0.085;
                        int u=(int)(cx+25*i*Math.Cos(t)), v=(int)(42+6*i*Math.Sin(t)-(u-cx)*0.12);
                        string planet=i switch { 1=>"ae4c53", 2=>"2788b6", 3=>"ed9a66", _=>"8d7ddd" };
                        int rx=tower?i+5:i+3, ry=tower?i/2+3:i+3;
                        O(u,v,rx+1,ry+1,Ink); O(u,v,rx,ry,planet);
                        R(u-i,v-ry+3,i+3,1,Pale); R(u-1-i,v+ry-5,i+4,2,i==2?Moss:Gold);
                        if(i==3)
                        {
                            L(u-12,v+3,u+12,v-3,Ice); L(u-12,v+4,u+12,v-2,Gold);
                        }
                    }
                    p.Glow(cx,42,31,tower?16:24,"ff862a"); O(cx,42,tower?16:12,tower?9:12,"ff6534");
                    O(cx,42,tower?14:11,tower?8:11,"ffbd3c"); O(cx-3,40,tower?10:7,tower?5:7,"ffef8a");
                    Spark(cx-6,38,3,Cream);
                    R(2,b-14,w-4,6,Ink); R(2,b-13,w-4,1,"5dbcf4");
                    for(int i=0;i<4;i++)
                    {
                        int x=42+i*56;
                        R(x-10,b-13,21,7,"345782"); R(x-8,b-12,7,1,Ice); R(x-8,b-10,15,2,"6cdded");
                    }
                    break;
            }
        }

        private void Barrier(int x,int y,int width)
        {
            int steps = width/22;
            for(int i=0;i<=steps;i++)
            {
                int u=x+width*i/steps;
                R(u-3,y-1,7,1,Ink); R(u,y-12,2,11,Ink); R(u,y-11,1,10,Gold);
                O(u,y-12,2,2,Gold); Dot(u-1,y-13,Pale);
                if (i==steps) continue;
                int v=x+width*(i+1)/steps;
                L(u,y-10,(u+v)/2,y-6,"922f4f"); L((u+v)/2,y-6,v,y-10,"922f4f");
            }
        }

        private void Coral(int x,int y,int height,string color)
        {
            R(x-2,y-height,4,height,color); L(x-2,y-height,x-2,y,Wood);
            for (int i=0;i<4;i++)
            {
                int d=i%2==0?-1:1, v=y-i*4, u=x+d*(6+Noise(x,i,6));
                L(x,v,u,v-6,color); L(x,v-1,u,v-7,color); R(u-1,v-13,3,8,color);
                L(u,v-9,u+d*4,v-12,color); R(u-1,v-13,2,1,Pale);
            }
        }

        private void Fossil()
        {
            const string bone="e6bf8c";
            void Joint(int x,int y,int u,int v,int r)
            {
                for(int i=-r;i<=r;i++) L(x+i,y,u+i,v,i==-r?Wood:i==0?Pale:bone);
                O(x,y,r+1,r+1,bone); R(x-r,y-r,2,1,Pale);
            }
            // Far legs, curved vertebrae, a rib cage and two nearer limbs.
            Joint(123,44,106,58,2); Joint(106,58,115,74,2);
            Joint(169,46,158,58,2); Joint(158,58,151,74,2);
            for(int i=0;i<=40;i++)
            {
                int x=23+i*4, y=i<=24?56-i*i/34:39+(i-24)*(i-24)/45;
                int r=i<8?1:i<18?2:3;
                O(x,y,r,r,Wood); O(x,y-1,r,r,bone); R(x-1,y-r-1,2,2,Pale);
                if(i>12 && i<41) Tri(x-1,y-r,x,y-6-r,x+2,y-r,bone);
            }
            for(int j=0;j<9;j++)
            {
                int x=115+j*6, y=39+(j+3)*(j+3)/28, len=17-(j-4)*(j-4)/2;
                L(x,y,x-5,y+len/2,bone); L(x-5,y+len/2,x+2,y+len,bone);
                L(x+1,y,x-4,y+len/2,Pale); L(x-4,y+len/2,x+3,y+len,Pale);
            }
            O(107,42,11,6,bone); O(104,42,4,2,Wood);
            Joint(106,44,114,59,3); Joint(114,59,104,75,2); R(100,74,15,3,bone);
            Joint(169,46,183,59,3); Joint(183,59,181,75,2); R(177,74,14,3,bone);
            O(170,44,10,6,bone); O(171,43,6,2,Pale);
            for(int j=0;j<15;j++)
            {
                int x=182+j*4, y=47-j*3+j*j/12;
                O(x,y,3,3,Wood); O(x,y-1,3,2,bone); R(x-1,y-4,2,2,Pale);
            }
            O(244,22,10,6,bone); O(243,21,4,3,Ink);
            R(248,21,13,4,Pale); R(250,25,9,2,Wood); Dot(258,22,Ink);
            R(246,27,14,2,bone); R(253,25,2,1,Pale); R(257,25,2,1,Pale);
            SkySpark(113,38); SkySpark(184,52); SkySpark(246,16);
        }
    }
}
