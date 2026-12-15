namespace VerticalDistrict.Game;

internal static partial class DecorArt
{
    private sealed partial class Painter
    {
        internal void Furnishing(string id, bool on, bool left)
        {
            switch (id)
            {
                case "oak-bench": Bench(cx,b,68); break;
                case "reading-chair": Chair(cx,b,"257084","59c8b3"); break;
                case "window-sofa": Sofa(cx,b,72,"374775","638ed7"); break;
                case "planter-bench":
                    Bench(cx,b,65);
                    Flowers(17,b,29,"ffa966"); Flowers(w-17,b,29,"e986cf"); break;
                case "bistro-table":
                    Chair(15,b,"ab3c3b","f07443",21); Chair(w-15,b,"ab3c3b","f07443",21);
                    Table(cx,b); break;
                case "lobby-banquette":
                    Sofa(cx,b,108,"852b4c","cf5564");
                    for(int i=0;i<6;i++) Dot(20+i*16,b-12,Gold);
                    break;
                case "lounge-chairs":
                    Chair(25,b,"6d3862","c98289"); Chair(w-25,b,"6d3862","c98289");
                    Table(cx,b); break;
                case "reading-nook":
                    Books(4,4,72,37,3);
                    R(28,16,24,26,Walnut); R(30,18,20,20,"d08b53");
                    Chair(40,b,"155156","419692");
                    Lamp(17,1,true,7);
                    break;
                case "framed-landscape": Print(cx,8,34,26,0); break;
                case "gallery-triptych":
                    for (int i=0;i<3;i++) Print(16+i*24,7,22,28,i+1);
                    break;
                case "ceramic-vase":
                    Plinth(cx,b,22,15); Vase(cx,b-15,"357ea9","b2eff9",0); break;
                case "bronze-bird":
                    Plinth(cx,b,24,12);
                    L(19,b-13,17,25,Gold); L(22,b-13,19,24,Oak);
                    Tri(20,25,36,5,27,24,"8c503c"); Tri(20,25,36,5,23,20,Oak);
                    O(19,23,9,4,Wood); O(18,22,8,3,"df8752");
                    Tri(12,21,4,4,21,23,Wood); Tri(12,21,4,4,16,16,Gold);
                    L(23,23,28,16,"efab57"); O(28,16,3,2,Oak); R(30,16,6,1,Gold); Dot(29,15,Ink);
                    break;
                case "city-mural":
                    R(3,3,114,37,Ink); R(5,5,110,33,"7262a8"); O(74,21,14,13,"ff9d67");
                    for(int x=5;x<111;x+=6)
                    {
                        int height = 5+Noise(x,1,16);
                        R(x,38-height,6,height,"272748"); R(x,38-height,2,height,"386580");
                        for(int y=40-height;y<37;y+=3) R(x+3,y,2,1,Gold);
                    }
                    L(5,35,47,24,Ice); L(47,24,114,35,Ice); R(46,8,3,30,Ice);
                    R(5,35,110,1,"f27362"); Frame(4,4,112,35,Oak); break;
                case "kinetic-mobile":
                    R(38,0,4,8,Gold);
                    L(12,11+sway,68,6-sway,Steel);
                    for(int i=0;i<5;i++)
                    {
                        int x=13+13*i, y=11-i+sway*(2-i)/2, t=y+6+(i%3)*3;
                        int drift=Wave(f+i)*2;
                        L(x,y,x+drift,t,Ink); x+=drift;
                        if(i%2==0) O(x,t,5,4,i==2?Gold:"eb6657");
                        else Tri(x,t-5,x+6,t+4,x-5,t+4,"44beba");
                        R(x-2,t-2,2,1,Pale);
                    }
                    break;
                case "carved-stone-arch":
                    for(int i=0;i<=36;i++)
                    {
                        double a = Math.PI*i/36;
                        int x=(int)(cx+29*Math.Cos(a)), y=(int)(31-24*Math.Sin(a));
                        O(x,y,6,6,Ink); O(x,y,5,5,i%6==0?"946a55":"c89970"); O(x-1,y-2,3,2,Pale);
                    }
                    foreach (int x in new[] {11,69})
                    {
                        R(x-5,28,11,15,Ink); R(x-4,28,8,15,"b98760"); R(x-2,28,2,14,Pale);
                        Plinth(x,b,15,5);
                    }
                    R(35,1,10,12,Wood); R(36,2,8,9,Gold); O(cx,6,2,3,"4fbdb5"); break;
                case "prism-sculpture":
                    Plinth(cx,b,56,14); Crystal(cx-12,b-14,41,17,2); Crystal(cx+10,b-14,62,18,1);
                    Crystal(cx-2,b-14,35,15,0);
                    Spark(cx+10+sway*7,33+Wave(f+1)*6,3,Cream);
                    Spark(cx-15-sway*5,50-Wave(f+1)*4,2,Ice);
                    break;
                case "wall-sconce": case "floor-lamp": case "pendant-lamp": case "lantern-row":
                case "gallery-spotlights": case "art-deco-lamp": case "ring-chandelier": case "cascade-chandelier":
                    Lighting(id,on); break;
                case "floor-plaque": case "direction-arrow": case "lift-sign": case "tower-directory":
                case "lobby-clock": case "hotel-sign": case "dining-sign": case "skyline-marquee":
                    Wayfinding(id,on,left); break;
                case "lobby-runner": case "mosaic-inlay": case "oak-slat-screen": case "trophy-cabinet":
                case "lobby-aquarium": case "indoor-fountain": case "waterfall-wall": case "landmark-tower-model":
                    Feature(id,on); break;
                default: Plant(id); break;
            }
        }

        private void Chair(int x,int y,string baseColor,string cushion,int width=28)
        {
            int l=x-width/2;
            Shadow(x,y,width/2);
            R(l+4,y-8,3,8,Walnut); R(l+width-7,y-8,3,8,Walnut);
            R(l+2,y-19,width-4,16,Ink); R(l+3,y-18,width-6,13,baseColor);
            R(l+4,y-18,width-8,2,cushion); R(l+4,y-16,2,7,cushion);
            R(l+4,y-7,width-8,4,cushion); R(l+5,y-7,width-10,1,Pale);
            R(l+3,y-3,width-6,1,Walnut);
            foreach(int u in new[] { l,l+width-5 })
            {
                R(u,y-10,5,7,Ink); R(u+1,y-9,3,6,baseColor);
                R(u+1,y-9,3,2,cushion); R(u+1,y-9,2,1,Pale);
            }
            Dot(x,y-13,Ink); Dot(x,y-12,cushion);
        }

        private void Sofa(int x,int y,int width,string dark,string light)
        {
            int l=x-width/2;
            Shadow(x,y,width/2); R(l+4,y-4,width-8,4,Walnut);
            R(l+1,y-18,width-2,16,Ink); R(l+2,y-17,width-4,14,dark);
            for (int i=4; i<width-7; i+=9)
            {
                R(l+i,y-17,7,7,light); R(l+i,y-17,7,1,Pale); R(l+i,y-15,6,5,dark);
            }
            R(l+3,y-7,width-6,4,light); R(l+4,y-7,width-8,1,Pale);
            foreach(int u in new[]{l,l+width-5})
            {
                R(u,y-11,5,9,Ink); R(u+1,y-10,3,7,light);
            }
            foreach(int u in new[]{l+8,l+width-16})
            {
                R(u,y-14,8,7,Oak); R(u+1,y-14,6,6,Gold); R(u+2,y-14,1,6,Pale);
            }
        }

        private void Bench(int x,int y,int width)
        {
            int l=x-width/2;
            Shadow(x,y,width/2);
            foreach(int u in new[] {l+3,l+width-6}) R(u,y-15,3,15,Ink);
            for(int j=0;j<3;j++)
            {
                int t=y-15+4*j;
                R(l,t,width,3,Walnut); R(l+1,t,width-2,1,Gold); R(l+1,t+1,width-2,1,Oak);
                Dot(l+4,t+1,Walnut); Dot(l+width-5,t+1,Walnut);
            }
        }

        private void Table(int x,int y)
        {
            Shadow(x,y,10);
            R(x-1,y-10,3,10,Ink); R(x-5,y-1,11,1,Walnut);
            R(x-11,y-11,23,3,Walnut); R(x-10,y-11,21,1,Pale);
            R(x-6,y-15,5,4,Cream); Frame(x-2,y-14,3,3,Pale);
            R(x+3,y-14,3,3,"428495"); L(x+5,y-14,x+7,y-18,Sage); O(x+7,y-18,2,1,"e44c5a");
        }

        private void Books(int x,int y,int width,int height,int rows)
        {
            string[] spines = ["b54245","e89439","507ca5","33a088","d4cda6","9f4f91","639f5a"];
            R(x,y,width,height,Walnut); Frame(x,y,width,height,Oak);
            for(int j=0;j<rows;j++)
            {
                int bottom = y+height*(j+1)/rows-2;
                R(x+1,bottom,width-2,2,Wood); R(x+1,bottom,width-2,1,Oak);
                for(int u=x+3;u<x+width-4;u+=4)
                {
                    int n = Noise(u,j,7);
                    if (n==1 && j%2==0) continue;
                    int tall = height/rows-4-Noise(j,u,4);
                    R(u,bottom-tall,3,tall,spines[n]); R(u,bottom-tall+1,2,1,Pale);
                    if(tall>7) R(u,bottom-3,3,1,Gold);
                }
            }
        }

        private void Plinth(int x,int y,int width,int height)
        {
            int l=x-width/2, t=y-height;
            Shadow(x,y,width/2); R(l,t,width,height,Ink); R(l+1,t+1,width-2,height-2,Steel);
            R(l+2,t+2,width*2/3,height-3,"b7c9c1"); R(l,t,width,2,Cream);
            if(height>8) { R(x-5,t+4,10,4,Wood); R(x-4,t+5,8,2,Gold); }
        }

        private void Vase(int x,int y,string dark,string light,int shape)
        {
            int rx=shape==1 ? 6 : 9, ry=shape==2 ? 5 : 7;
            R(x-4,y-2*ry-6,9,9,Ink); R(x-3,y-2*ry-6,7,9,dark); R(x-5,y-2*ry-6,11,2,Gold);
            O(x,y-ry-1,rx+1,ry+1,Ink); O(x,y-ry-1,rx,ry,dark);
            O(x-2,y-ry-2,rx-3,ry-2,light); R(x-5,y-ry-4,2,3,Cream);
            R(x-rx+1,y-ry,rx*2-1,1,Gold); R(x-4,y-2,9,2,dark);
        }

        private void Print(int x,int y,int width,int height,int style)
        {
            int l=x-width/2;
            R(l,y,width,height,Walnut); Frame(l+1,y+1,width-2,height-2,Gold);
            R(l+2,y+2,width-4,height-4,Cream);
            R(l+4,y+4,width-8,height-8,style%2==0?"54a3ae":"ea7656");
            O(x+2,y+9,4,4,style%2==0?Gold:Pale);
            if(style%2==0)
            {
                Tri(l+4,y+height-5,x-2,y+9,l+width-5,y+height-5,"355581");
                Tri(l+4,y+height-5,x+3,y+13,l+width-5,y+height-5,"17394d");
                R(l+4,y+height-7,width-8,2,"55c8be");
            }
            else
            {
                O(x,y+height-11,5,5,style==1?"256e83":"692e62");
                R(x-5,y+8,2,height-13,Ink); L(x-5,y+14,x+4,y+height-7,Gold);
            }
        }

        private void Crystal(int x,int bottom,int height,int radius,int style)
        {
            string[] colors = style switch
            {
                1 => ["3b257c","8361e8","e4a4fd","ffcfe4"],
                2 => ["3867a7","1baabe","65f4dc","c7ffed"],
                _ => ["7d307c","ce4797","ff8888","ffdf9a"]
            };
            int y=bottom-height, m=y+height/3;
            Tri(x-radius,m,x,y,x+radius,m,colors[2]);
            Tri(x-radius,m,x+radius,m,x,bottom,colors[0]);
            Tri(x-radius,m,x-2,y,x-5,m,colors[3]);
            Tri(x-radius,m,x-5,m,x,bottom,colors[1]);
            Tri(x+radius,m,x+5,m,x,y,colors[1]);
            Tri(x+radius,m,x+5,m,x,bottom,colors[2]);
            L(x-radius,m,x,y,Cream); L(x+5,m,x,bottom,Ice);
            Spark(x+radius/3,m-2,2,Cream);
        }
    }
}
