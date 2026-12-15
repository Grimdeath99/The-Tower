namespace VerticalDistrict.Game;

internal static partial class DecorArt
{
    private sealed partial class Painter
    {
        private void Lamp(int x,int y,bool on,int length)
        {
            L(x,y,x,y+length,Ink); R(x-2,y,5,2,Walnut);
            int v=y+length;
            Tri(x,v-2,x-9,v+6,x+9,v+6,Ink);
            Tri(x,v-1,x-7,v+5,x+7,v+5,on?Gold:Steel);
            R(x-8,v+6,17,1,Wood); R(x-4,v+7,9,2,on?Pale:Steel);
            if(on) { p.Glow(x,v+7,17,12,"ffb943"); R(x-5,v+6,11,1,Cream); }
        }

        private void Lantern(int x,int y,bool on,int radius = 7)
        {
            O(x,y,radius+1,radius+2,Walnut);
            O(x,y,radius,radius+1,on?"dc4530":"76374d");
            O(x-1,y,radius/2,radius,on?"ff9350":"8b5355");
            for (int j=-radius+2; j<radius; j+=4) R(x-radius+1,y+j,radius*2-1,1,on?"cd4336":"582f43");
            R(x-4,y-radius-2,9,2,Ink); R(x-4,y+radius+1,9,2,Ink);
            R(x-1,y+radius+3,3,4,Gold); Dot(x,y+radius+5,Wood);
            if(on)
            {
                p.Glow(x,y,radius*2,radius*2,"ffb733"); R(x-2,y-radius/2,2,radius,Pale);
                R(x+3,y-2,1,4,Gold);
            }
        }

        private void Chandelier(int x,int y,int span,int rows,bool on)
        {
            for(int j=0;j<rows;j++)
            {
                int width=span*(rows-j+1)/(rows+1), v=y+j*13;
                O(x,v,width,3,Ink); O(x,v-1,width-2,2,Oak); R(x-width+1,v,2*width-1,2,Gold);
                for(int i=-width+3; i<width; i+=6)
                {
                    int fall=10+Noise(i,j,5);
                    R(x+i,v+2,1,fall,Steel);
                    O(x+i,v+fall,2,3,on?"6991cf":"495178");
                    R(x+i-1,v+fall-2,2,4,on?Ice:Steel);
                    R(x+i-2,v-5,4,5,on?Gold:Steel);
                    if (!on) continue;
                    R(x+i-1,v-5,2,4,Cream);
                    if((i/6+j+f)%4==0) Spark(x+i,v+fall,3,Cream);
                }
                if(on) p.Glow(x,v,width,10,"ffba57");
            }
        }

        private void Lighting(string id,bool on)
        {
            string lit = on ? Pale : Steel;
            switch(id)
            {
                case "wall-sconce":
                    R(15,9,10,20,Walnut); Frame(16,10,8,18,Gold);
                    Tri(cx,25,11,12,29,12,Wood); Tri(cx,23,13,13,27,13,lit);
                    R(12,12,17,2,Gold); R(17,21,6,2,Ink);
                    if(on) p.Glow(cx,12,18,14,"ffb344"); break;
                case "floor-lamp":
                    Shadow(cx,b,12); R(18,9,4,b-9,Walnut);
                    R(19,11,1,b-12,Gold); R(12,b-3,16,3,Ink); R(14,b-3,12,1,Gold);
                    R(12,6,16,9,lit); Tri(12,6,7,18,18,18,lit); Tri(27,6,21,18,32,18,lit);
                    R(12,13,16,6,lit); R(7,18,26,2,Oak); R(11,5,18,2,Gold); L(26,20,26,25,Wood); Dot(26,25,Gold);
                    if(on) p.Glow(cx,17,19,15,"ffbf55"); break;
                case "pendant-lamp": Lamp(cx,0,on,10); break;
                case "lantern-row":
                    R(5,1,70,2,Wood);
                    for(int i=0;i<3;i++)
                    {
                        int x=17+i*23, y=15+i%2*4;
                        R(x-1,3,2,y-7,Ink); Lantern(x,y,on);
                    }
                    break;
                case "gallery-spotlights":
                    R(6,1,68,4,Ink); R(6,2,68,1,Steel);
                    for(int j=0;j<3;j++)
                    {
                        int x=16+j*24;
                        if(on) Tri(x,11,x-12,35,x+12,35,"ffe5ab30");
                        R(x-2,4,4,4,Ink); R(x-6,7,12,6,Ink); R(x-5,7,10,2,Steel); R(x-5,12,10,2,lit);
                        if(on) p.Glow(x,12,12,10,Gold);
                    }
                    break;
                case "art-deco-lamp":
                    R(10,b-3,20,3,Ink); R(13,b-6,14,4,Walnut); R(14,b-5,12,1,Gold);
                    for(int i=-2;i<=2;i++)
                    {
                        int x=cx+i*5, y=4+Math.Abs(i)*6;
                        L(cx,b-5,x,y+15,Gold); R(x-2,y,5,16,Wood); R(x-1,y+1,3,13,lit);
                        R(x-2,y+2,5,1,Gold);
                    }
                    if(on) p.Glow(cx,16,20,17,"ffc04f"); break;
                case "ring-chandelier":
                    L(cx,0,cx-27,10,Wood); L(cx,0,cx+27,10,Wood); R(cx-1,0,3,10,Gold);
                    Chandelier(cx,10,31,1,on); break;
                case "cascade-chandelier":
                    for(int i=-2;i<=2;i++) L(cx,0,cx+i*22,18,Oak);
                    R(cx-2,0,4,18,Gold); Chandelier(cx,18,49,4,on); break;
            }
        }

        private void Dial(int x,int y,int radius)
        {
            int rx=tower?(radius<16?17:29):radius;
            int ry=tower?(radius<16?9:15):radius;
            O(x,y,rx+2,ry+2,Ink); O(x,y,rx+1,ry+1,Gold);
            O(x,y,rx-1,ry-1,Wood); O(x,y,rx-2,ry-2,Pale);
            for(int j=0;j<12;j++)
            {
                double a = j*Math.PI/6;
                int u=x+(int)Math.Round(Math.Cos(a)*(rx-5)), v=y+(int)Math.Round(Math.Sin(a)*(ry-4));
                R(u,v,j%3==0 || tower?2:1,ry>10?2:1,Ink);
            }
            L(x,y,x-rx/2,y-ry/3,Ink); L(x-1,y,x-rx/2-1,y-ry/3,Ink);
            L(x,y,x+rx/3,y-ry/2,Ink); L(x+1,y,x+rx/3+1,y-ry/2,Ink);
            O(x,y,tower?2:1,1,"ba422f");
        }

        private void Wayfinding(string id,bool on,bool left)
        {
            int y = id is "dining-sign" or "lift-sign" ? 5 : 10;
            if(y==5) { R(8,0,2,5,Ink); R(w-10,0,2,5,Ink); }
            if (id=="lobby-clock") { Dial(cx,19,13); return; }
            if (id=="tower-directory")
            {
                Shadow(cx,b,15); R(9,b-3,22,3,Ink); R(14,b-10,12,7,Wood);
                R(5,5,30,31,Ink); Frame(6,6,28,29,Gold); R(7,7,26,6,"317494");
                if(!tower) Sign(cx,8,"INFO",Cream);
                else { R(cx-2,7,4,1,Cream); R(cx-2,9,4,3,Cream); R(cx-4,12,8,1,Cream); }
                for(int j=0;j<5;j++)
                {
                    R(9,15+j*4,4,2,j%2==0?Gold:"59dad2"); R(16,15+j*4,14-j,1,Ice);
                }
                return;
            }
            R(2,y,w-4,17,Ink); Frame(3,y+1,w-6,15,Gold);
            R(4,y+2,w-8,13,id=="hotel-sign" ? "924748" : "1a4059");
            switch(id)
            {
                case "floor-plaque":
                    R(7,y+4,2,9,Ice); R(11,y+4,2,9,Ice); R(5,y+6,10,1,Ice); R(5,y+10,10,1,Ice); break;
                case "direction-arrow":
                    R(9,y+7,22,3,Ice);
                    for (int k=0;k<8;k++) R(left?7+k:32-k,y+8-k,2,1+k*2,Ice);
                    break;
                case "lift-sign":
                    for (int i=0;i<2;i++)
                    {
                        int x=10+i*18;
                        R(x,y+4,2,9,Ice);
                        for (int k=0;k<4;k++) R(x-k,y+(i==0?4+k:12-k),2*k+2,1,Ice);
                    }
                    R(19,y+3,1,11,Gold); break;
                case "hotel-sign":
                    if(!tower) Sign(cx,y+6,"HOTEL",Cream);
                    else
                    {
                        R(8,y+4,3,9,Cream); R(30,y+7,3,6,Cream); R(10,y+9,21,2,Cream);
                        R(12,y+6,5,2,Pale); R(18,y+6,11,2,Gold);
                    }
                    break;
                case "dining-sign":
                    if(!tower) Sign(cx,y+6,"DINING",Gold);
                    else
                    {
                        R(7,y+11,26,2,Gold); O(cx,y+10,9,5,Pale); R(10,y+10,20,1,Wood);
                        R(10,y+11,20,2,Gold); R(10,y+13,20,2,"1a4059"); R(cx-2,y+3,4,2,Gold);
                    }
                    break;
                case "skyline-marquee":
                    if(!tower) Sign(cx,y+6,"S K Y L I N E",on?"76fff6":Steel);
                    else for(int i=0;i<13;i++)
                    {
                        int height=2+Noise(i,4,7);
                        R(8+5*i,y+12-height,4,height,on?"76fff6":Steel);
                        R(8+5*i,y+13-height,2,height-1,on?"2f78a1":"425165");
                    }
                    for(int i=0;i<18;i++)
                    {
                        R(5+4*i,y+2,2,2,on&&(i+f)%4!=0?Pale:Steel);
                        R(5+4*i,y+13,2,2,on&&(i-f)%4!=0?Gold:Steel);
                    }
                    break;
            }
        }

        private void Fish(int x,int y,string color,int direction=1)
        {
            Tri(x-3*direction,y,x-7*direction,y-3,x-7*direction,y+3,color);
            O(x,y,5,2,color); R(x-direction*2,y-2,2,5,Pale); R(x+direction*2,y-1,1,3,Cream);
            Dot(x+3*direction,y-1,Ink); R(x-1,y+2,3,1,Oak);
        }

        private void Water(int x,int y,int width,int height,bool on)
        {
            R(x,y,width,height,on?"186388":"354559");
            for (int i=0;i<width;i+=3)
            {
                int z = Noise(i,x,8);
                R(x+i,y,2,height,on?(z>2?"388fa6":"74c4c4"):"44586c");
                if (!on) continue;
                for(int j=0;j<height;j+=14)
                {
                    int v=(j+f*4+z*2)%height;
                    R(x+i,y+v,1,Math.Min(6,height-v),z>4?Ice:"6deae6");
                }
            }
            if (on)
            for(int i=2;i<width-2;i+=5)
            {
                O(x+i,y+height-2,4,1+Noise(i,f,3),Ice);
                Dot(x+i+1,y+height-6-Noise(f,i,3),Cream);
            }
        }

        private void Feature(string id, bool on)
        {
            switch(id)
            {
                case "lobby-runner":
                    R(2,b-2,w-4,5,"732a4f"); Frame(5,b-2,w-10,5,"e0a459");
                    for(int x=8;x<w-5;x+=6) R(x,b,3,1,"f58d67");
                    break;
                case "mosaic-inlay":
                    R(1,b-3,w-2,6,Ink);
                    for(int i=2;i<w-3;i+=4)
                    {
                        R(i,b-2,3,2,i%8==2?Pale:"3cbbbe");
                        R(i,b,3,2,i%8==2?"3cbbbe":Gold);
                    }
                    break;
                case "oak-slat-screen":
                    for(int x=6;x<35;x+=5)
                    {
                        R(x,5,4,b-5,Walnut); R(x,6,3,b-7,Oak); R(x,6,1,b-7,Gold);
                    }
                    R(5,4,31,3,Wood); R(5,b-5,31,3,Wood); break;
                case "trophy-cabinet":
                    R(7,6,66,38,Walnut); R(9,8,62,29,"23344f"); Frame(8,7,64,31,Gold);
                    for(int i=0;i<3;i++)
                    {
                        int x=20+i*20, y=12+i%2*3;
                        Frame(x-8,y+1,17,7,Gold); Tri(x-6,y,x+6,y,x,y+12,Gold);
                        R(x-4,y+1,3,5,Pale); R(x-1,y+8,3,9,Oak); R(x-6,y+17,13,3,Gold);
                        R(x-6,34,13,2,Steel); L(x-7,25,x+6,9,"a9c5df");
                    }
                    R(9,40,62,1,Oak); break;
                case "lobby-aquarium":
                    Plinth(cx,b,70,11); R(5,5,70,28,Ink); R(7,7,66,23,on?"186c93":"253b56");
                    if (on) p.Glow(cx,9,33,20,"5eebff");
                    for(int x=10;x<w-9;x+=5)
                    {
                        int ht=Noise(x,1,9);
                        L(x,30,x+sway*2,28-ht,on?Moss:Sage); R(x-2,28,5,2,Wood);
                    }
                    Fish(21+f*3,14,on?"ff905b":Steel); Fish(59-f*3,20,on?Gold:Steel,-1);
                    R(9,7,62,1,on?Ice:Steel); R(9,9,2,10,on?Ice:Steel); break;
                case "indoor-fountain":
                    O(cx,b-4,34,5,Steel); O(cx,b-7,34,4,Ice); O(cx,b-7,30,3,on?"44aec5":Steel);
                    Plinth(cx,b-6,10,19); O(cx,b-22,19,4,Steel); R(cx-19,b-24,39,2,Ice);
                    O(cx,b-26,3,4,Gold);
                    if(on)
                    {
                        for(int i=-3;i<=3;i++)
                        {
                            int x=cx+i*5;
                            L(cx,b-27,x,8+Math.Abs(i)*4,Ice); Dot(x,6+Math.Abs(i)*4+Wave(f+i),Ice);
                            if(i!=0) { R(x,b-21,1,13,"39b2da"); R(x,b-20+(i+f*3+9)%9,1,3,Cream); }
                        }
                    }
                    break;
                case "waterfall-wall":
                    R(5,6,70,b-7,Ink); Frame(6,7,68,b-9,Steel); Frame(7,8,66,b-11,Oak);
                    Water(10,12,60,b-16,on); R(7,9,66,3,Ice); Plinth(cx,b,73,6); break;
                case "landmark-tower-model":
                    Plinth(cx,b,66,11);
                    for(int j=0;j<5;j++)
                    {
                        int width=42-8*j,x=cx-width/2,y=b-26-j*13;
                        R(x,y,width,15,Ink); R(x+1,y+1,width-2,13,"385579");
                        R(x+2,y+1,4,14,Steel); R(x,y,width,1,Gold);
                        for(int v=0;v<4;v++)
                        for(int u=7;u<width-2;u+=4) R(x+u,y+3*v+2,2,2,(v+u)%3==0?Gold:Ice);
                    }
                    R(cx-1,3,3,13,Steel); O(cx,3,2,1,"fc605b"); break;
            }
        }
    }
}
