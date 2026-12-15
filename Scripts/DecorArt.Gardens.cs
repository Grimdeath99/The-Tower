namespace VerticalDistrict.Game;

internal static partial class DecorArt
{
    private sealed partial class Painter
    {
        private void Garden(string id)
        {
            Glass(2,b-9,id=="blossom-garden");
            int floor=b-8;
            R(2,floor-5,w-4,6,Pine);
            for (int x=4; x<w-5; x+=12) Tuft(x,floor-6,6+Noise(x,1,6));
            switch (id)
            {
                case "pocket-garden":
                    Flowers(78,b-6,59,"ffdd64"); Flowers(115,b-3,30,"e689fb");
                    Flowers(31,b-7,37,"ffc582");
                    for(int i=0;i<4;i++) Vine(19+i*37,2,7+Noise(i,1,6),i);
                    Butterfly(81+3*sway,9+Wave(f+1),Gold);
                    break;
                case "moss-court":
                    for (int i=0;i<3;i++)
                    {
                        int width=114-i*26, y=b-7-i*4;
                        R(cx-width/2,y,width,4,"50615b");
                        for(int x=cx-width/2;x<cx+width/2;x+=9)
                        {
                            O(x,y,6,3,"84936f"); O(x-1,y-2,6,2,Moss);
                            R(x-2,y-3,4,1,Leaf);
                        }
                    }
                    Bamboo(32,floor,30,sway); Bamboo(w-17,floor,28,sway);
                    StoneLantern(cx,b-16); Rock(54,b-5,10); Rock(136,b-4,9);
                    Butterfly(79+5*sway,13+Wave(f+1),"ff9857"); break;
                case "blossom-garden":
                    // Twisting dark boughs and white-edged blossom clusters.
                    R(cx-13,67,15,16,Walnut);
                    foreach(var (a,z,l,m,r) in new(int,int,int,int,int)[]
                    {
                        (-7,75,-2,53,8),(-2,53,-21,31,6),(-16,37,-12,20,3),
                        (-2,55,33,40,5),(26,43,59,25,4),(43,34,81,39,2),
                        (23,45,19,17,3),(-7,60,-53,48,4),(-51,48,-73,28,2),
                        (-40,51,-72,55,2),(-53,46,-46,26,2)
                    })
                    {
                        for(int j=-r;j<=r;j++) L(cx+a+j,z,cx+l+j,m,j==-r?Oak:Walnut);
                        if(m<45) Tuft(cx+l,m,11,true);
                    }
                    for(int i=0;i<12;i++)
                    {
                        int x=cx-80+i*14, y=19+Noise(i,1,12);
                        Tuft(x,y,11+Noise(i,6,7),true);
                    }
                    Tuft(43,50,13,true); Tuft(184,40,14,true);
                    Flowers(66,b-6,39,"ffe0ee"); Rock(137,b-6,13); Rock(150,b-4,8);
                    for(int i=0;i<36;i++)
                    {
                        int x=22+Noise(i,1,w-39)+Wave(f+i)*2, y=30+(Noise(i,3,50)+f*3)%50;
                        R(x,y,2,2,i%3==0?"ff96b5":"fff1d2"); Dot(x+2,y-1,"ffa1c4");
                    }
                    break;
                case "koi-garden":
                    for(int i=0;i<4;i++)
                    {
                        int x=9+i*13;
                        Bamboo(x,68,49+Noise(i,3,17),sway); Bamboo(w-x,66,34+Noise(i,2,29),sway);
                    }
                    O(cx,70,105,14,"13556a"); O(cx,69,101,12,"27949c");
                    for (int i=0;i<60;i++)
                        R(cx-79+Noise(i,11,151),61+Noise(i,1,18),4+Noise(i,2,6),1,i%3==0?"87dfbb":"50babc");
                    Bridge(cx,60,67);
                    for(int i=0;i<6;i++)
                    {
                        int x=49+i*26, y=65+Noise(i,6,12);
                        O(x,y,7,2,Sage); O(x-1,y-1,6,1,Leaf);
                        if(i%2==0) { O(x+2,y-3,3,2,"e6829d"); Dot(x+2,y-4,Pale); }
                    }
                    Fish(83+f*3,72,"ff8233"); Fish(126-f*3,67,"ff563e",-1); Fish(152+f*4,74,"ffe755");
                    for(int x=46;x<w-41;x+=17) Rock(x,84,6+Noise(x,1,5));
                    Tuft(18,55,14); Tuft(w-14,58,18); StoneLantern(202,77);
                    Vine(cx-44,2,10,1); Vine(cx+32,2,16,2);
                    break;
                case "bamboo-grove":
                    for (int i=0;i<12;i++)
                    {
                        int x = i<6 ? 8+i*12 : w-8-(i-6)*12;
                        Bamboo(x,floor,47+Noise(i,4,34),Wave(f+i));
                        Fern(x,floor+1,19+Noise(i,7,16));
                    }
                    // Painted torii with a flared cap, brass ties and a hanging plaque.
                    foreach (int d in new[] {-1,1})
                    {
                        int x=cx+d*32;
                        R(x-5,29,11,54,Walnut); R(x-4,29,8,50,"bb3231"); R(x-3,30,3,49,"f25a33");
                        R(x-6,75,13,9,Ink); R(x-6,75,13,2,Gold);
                        R(x-6,29,13,4,Ink); L(x-10*d,47,x,59,"972f36");
                    }
                    R(cx-46,41,92,6,Walnut); R(cx-45,41,90,4,"eb5333"); R(cx-45,41,90,1,"ffa84e");
                    for(int i=-54;i<=54;i++)
                    {
                        int v=24-i*i/480;
                        R(cx+i,v,1,7,Ink); R(cx+i,v+4,1,2,"f65636"); Dot(cx+i,v+3,Gold);
                    }
                    R(cx-7,31,15,15,Walnut); Frame(cx-6,32,13,13,Gold);
                    O(cx,38,3,3,Gold); Dot(cx,38,Wood); L(cx-27,50,cx+27,50,Gold);
                    for(int i=-2;i<=2;i++) { R(cx+i*11,51,3,6,Cream); Dot(cx+i*11,54,Oak); }
                    StoneLantern(47,82); Rock(149,85,11);
                    for(int j=0;j<10;j++) R(4+Noise(j,5,w-12),28+(Noise(j,4,40)+4*f)%42,3,1,Leaf);
                    break;
                case "palm-conservatory":
                    for(int i=-3;i<=3;i++)
                    {
                        int x=cx+i*41;
                        L(cx,3,x,37,Ink); L(cx,4,x,38,Steel); R(x-1,37,3,92,"2e535a");
                    }
                    R(2,36,w-4,3,"275059"); R(2,36,w-4,1,Ice);
                    Palm(46,floor,62,40); Palm(237,floor,60,40);
                    Palm(98,floor,88,57); Palm(192,floor,83,56);
                    for(int i=0;i<10;i++)
                    {
                        int x=20+i*26;
                        Fern(x,floor,19+Noise(i,3,23)); Tuft(x,floor-3,11);
                    }
                    Flowers(85,b-3,56,"ffd431"); Flowers(194,b-3,62,"ff75ba");
                    for(int i=0;i<3;i++) Butterfly(123+i*18+Wave(f+i)*4,60+i*16+Wave(f+i+1)*3,i==1?Gold:"ff5687");
                    break;
            }
            RestSpots(id);
        }

        private void Butterfly(int x,int y,string color)
        {
            for(int d=-1;d<=1;d+=2)
            {
                O(x+d*2,y-1,2,2+sway,Ink); O(x+d*2,y-1,1,1+Math.Max(0,sway),color);
                Dot(x+d*2,y+2,Gold);
            }
            R(x,y-2,1,4,Ink);
        }

        private void Vine(int x,int top,int height,int offset)
        {
            for(int y=top;y<top+height;y+=2)
            {
                int u=x+Wave(y/4+offset);
                R(u,y,1,3,Pine); O(u+(y%4==0?2:-2),y,2,1,(y+offset)%3==0?Moss:Sage);
                Dot(u-1,y-1,Leaf);
            }
        }

        private void Rock(int x,int y,int r)
        {
            O(x,y-r/3,r,r/2,"2e3945"); O(x-1,y-r/3-2,r-2,r/3,"5b7472");
            R(x-r/2,y-r/3-r/3-1,r-2,2,"afbc92"); R(x-2,y-r/3,4,1,"8a9e85");
        }

        private void StoneLantern(int x,int y)
        {
            R(x-5,y-2,11,2,Ink); R(x-3,y-9,7,8,"526767");
            R(x-2,y-8,2,6,Steel); R(x-7,y-18,15,10,Ink); R(x-5,y-17,11,7,Gold);
            p.Glow(x,y-13,14,10,"ffba57"); R(x-3,y-16,6,5,Pale); R(x,y-17,1,7,Wood);
            Tri(x-11,y-18,x,y-24,x+11,y-18,"334455");
            L(x-11,y-19,x,y-24,Steel); R(x-10,y-19,21,1,"829790"); O(x,y-25,2,2,"37495a");
        }

        private void Bridge(int center,int floor,int radius)
        {
            for(int i=-radius;i<=radius;i++)
            {
                int x=center+i, y=floor+i*i/200-21;
                R(x,y,1,6,Walnut); R(x,y,1,2,"ec4835"); R(x,y+3,1,1,Oak);
                R(x,y-17,1,3,"971632"); R(x,y-17,1,1,"ff8144"); R(x,y-9,1,2,"c33027");
                if(i%13!=0) continue;
                R(x-2,y-19,5,20,"8b2931"); R(x-1,y-19,2,20,"ef5139");
                R(x-3,y-20,7,3,Ink); R(x-2,y-21,5,2,Gold);
            }
        }
    }
}
