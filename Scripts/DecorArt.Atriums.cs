namespace VerticalDistrict.Game;

internal static partial class DecorArt
{
    private sealed partial class Painter
    {
        private void Atrium(string id)
        {
            switch(id)
            {
                case "rain-court":
                    Glass(2,b-9);
                    for(int i=0;i<4;i++)
                    {
                        int x=i<2?26+i*30:w-26-(i-2)*30;
                        Pillar(x,5,b-8);
                    }
                    Cornice(1,3,w-2,Steel);
                    for(int i=0;i<15;i++)
                    {
                        int x=cx-35+i*5, speed=4+Noise(i,6,6);
                        for (int j=0;j<4;j++)
                        {
                            int y=9+(j*17+Noise(i,j,7)+speed*f)%66;
                            R(x,y,1,6,Ice); R(x+1,y+1,1,3,"56bddd"); Dot(x,y+6,Cream);
                        }
                    }
                    O(cx,b-10,46,5,Ink); O(cx,b-12,44,5,Steel); O(cx,b-12,40,4,"2875a3");
                    for(int i=0;i<10;i++)
                    {
                        int x=cx-34+7*i;
                        O(x,b-13+Noise(i,1,4),2+Noise(f,i,3),1,Ice);
                        Dot(x+1,b-17-Noise(i,f,3),Cream);
                    }
                    foreach (int x in new[] {33,w-24})
                    {
                        R(x-19,54,39,4,Ink); R(x-19,53,39,1,Gold); Tri(x-21,53,x,45,x+21,53,"376079");
                        R(x-17,58,2,26,Wood); R(x+16,58,2,26,Wood); EveningLights(x,59,1,0);
                    }
                    Fern(49,83,18); Fern(152,83,16);
                    break;
                case "prism-hall":
                    R(2,2,w-4,b-14,"443266");
                    for(int i=0;i<7;i++)
                    {
                        int x=4+i*28;
                        Tri(x,6,x+28,7,x+14,63,i%2==0?"52489e":"7461a8");
                        Tri(x,80,x+28,80,x+14,29,i%2==0?"634789":"864293");
                        L(x,7,x+28,79,"9175b9");
                        L(x+28,7,x,79,"826eaf");
                    }
                    p.Glow(cx+sway*25,43,88,49,"b885fa");
                    Pillar(28,4,b-9); Pillar(w-28,4,b-9); Cornice(2,2,w-4,Steel);
                    Plinth(cx,b-7,91,9);
                    Crystal(cx-28,b-16,40,16,2); Crystal(cx+26,b-16,46,19,0);
                    Crystal(cx-2,b-16,64,23,1); Crystal(cx+10,b-16,30,16,2);
                    foreach(int x in new[] {42,71,91,124,143,161}) SkySpark(x,17+Noise(x,1,56));
                    p.Glow(cx+Wave(f+1)*32,38+sway*12,15,12,"fff2da"); break;
                case "lantern-atrium":
                    Glass(2,b-9,false,true);
                    for (int x=4;x<w;x+=46)
                    {
                        Pillar(x,2,b-9,true);
                        R(x+6,10,35,3,Wood); R(x+8,15,31,1,Gold);
                    }
                    Cornice(1,2,w-2,Oak);
                    for (int i=0;i<9;i++)
                    {
                        int x=17+i*25, y=19+(i%2)*12;
                        L(x,6,x+sway,y,Wood); Lantern(x+sway,y,true,6+i%3);
                    }
                    for(int i=0;i<4;i++)
                    {
                        int x=43+i*52, y=45+i%2*9;
                        L(x,6,x+Wave(f+i+1),y,Gold); Lantern(x+Wave(f+i+1),y,true,10);
                        R(x-1,y+12,3,8,"c63732"); R(x-1,y+13,3,1,Gold);
                    }
                    R(21,b-18,w-24,12,Walnut);
                    for(int x=23;x<w-5;x+=9) Frame(x,b-17,8,10,Oak);
                    R(21,b-19,w-24,2,Gold);
                    FlowerUrn(62,b-5); FlowerUrn(w-65,b-5);
                    Carpet(cx,b-5,w-117); break;
                case "clock-hall":
                    R(2,2,w-4,b-12,"4c2744");
                    for(int i=0;i<4;i++)
                    {
                        int x=33+i*40+(i>1?54:0);
                        O(x,30,15,17,Wood); O(x,30,13,15,"eea663"); R(x-13,30,27,42,"f8c677");
                        for(int j=0;j<3;j++)
                        {
                            int u=x-11+j*8;
                            R(u,27,7,43,j==1?"629e9c":"de7c52");
                            for(int k=0;k<4;k++) Frame(u,28+k*10,8,10,Wood);
                        }
                        O(x,24,7,7,Wood); O(x,24,5,5,"cf513f"); O(x,24,2,2,Pale);
                        Pillar(x-20,5,b-10,true);
                    }
                    Cornice(2,2,w-4,Gold); R(cx-17,40,35,40,Walnut); Frame(cx-16,43,33,36,Gold);
                    R(cx-9,46,19,31,Ink);
                    int px=cx+sway*9;
                    L(cx,39,px,69,Gold); L(cx+1,39,px+1,69,Pale); O(px,69,6,6,Oak); O(px-1,68,5,5,Gold);
                    R(px-3,65,3,2,Cream); Dial(cx,29,21);
                    foreach(int d in new[] {-1,1}) { Lamp(cx+d*51,6,true,37); FlowerUrn(cx+d*62,b-6); }
                    Carpet(cx,b-5,96); SkySpark(cx+15,14); break;
                case "sky-cascade":
                    Glass(2,b-9);
                    for(int i=0;i<4;i++) Pillar(i<2?21+i*35:w-21-(i-2)*35,6,b-11);
                    for(int i=0;i<3;i++)
                    {
                        int width=64+46*i, y=10+i*36;
                        R(cx-width/2-5,y,width+10,45,"284755");
                        Water(cx-width/2,y+2,width,35,true);
                        R(cx-width/2-8,y+37,width+16,5,Steel); R(cx-width/2-8,y+37,width+16,1,Cream);
                        R(cx-width/2-8,y+41,width+16,1,Ink);
                        foreach(int d in new[] {-1,1})
                        {
                            int x=cx+d*(width/2+20);
                            Fern(x,y+37,23); Tuft(x,y+34,8); Rock(x,y+42,13);
                            Vine(x,y+41,13,i);
                        }
                    }
                    Cornice(3,3,w-6,Steel); EveningLights(cx-44,7,3,44);
                    O(cx,b-11,89,6,"317d90"); O(cx,b-12,85,5,"46bac3");
                    for(int j=0;j<20;j++) R(cx-71+Noise(j,5,132),b-15+Noise(j,f,6),8,1,Ice);
                    for(int x=42;x<w-35;x+=21) Rock(x,b-6,11);
                    Flowers(57,b-5,29,"fa776d"); Flowers(w-57,b-5,29,"fb854b");
                    break;
                case "starlight-atrium":
                    Starlight();
                    break;
            }
            RestSpots(id, id is "prism-hall" or "starlight-atrium");
        }

        private void Starlight()
        {
            R(1,2,w-2,b-10,"121736");
            p.Glow(cx,26,154,96,"5c43af");
            for(int i=0;i<330;i++)
            {
                int x=4+Noise(i,11,w-9), y=Noise(i,7,93);
                if (i%24==0) SkySpark(x,y); else Dot(x,y,i%4==0?Ice:"827abc");
            }
            // Two constellations follow the vaulted ceiling.
            foreach (int d in new[] {-1,1})
            {
                int x=cx+d*149,y=23;
                for(int j=0;j<7;j++)
                {
                    int u=x-15*d,v=8+Noise(j,d,22);
                    L(x,y,u,v,"917cd1"); Spark(x,y,1+Noise(j,d,3),Ice); x=u; y=v;
                }
                for(int j=0;j<3;j++)
                {
                    int u=cx+d*(141-j*34), top=50+j*10;
                    Pillar(u,top,129,true);
                    L(u,top,u-18*d,top-12,Gold); L(u-18*d,top-12,u-34*d,top,Gold);
                    L(u,top+3,u-18*d,top-9,Steel); L(u-18*d,top-9,u-34*d,top+3,Steel);
                }
            }
            R(cx-2,3,5,23,Gold);
            for(int j=-3;j<=3;j++) L(cx,4,cx+j*18,39,Gold);
            p.Glow(cx,55,96,60,"9c72d2");
            Chandelier(cx,30,42,1,true); Chandelier(cx,43,66,3,true);
            for(int i=-5;i<=5;i++)
            {
                int x=cx+i*10,y=64+Math.Abs(i)*3;
                R(x,47,1,y-47,Gold); O(x,y,3,5,"5fd4f6"); O(x-1,y-1,1,3,Cream);
                SkySpark(x,y);
            }
            for(int i=-2;i<=2;i++)
            {
                int x=cx+i*12,y=98-Math.Abs(i)*6;
                R(x,79,1,y-79,Ice); Crystal(x,y,13,5,2);
                Spark(x,y-6,2+Wave(f+i),Cream);
            }
            R(2,119,w-4,11,"553761");
            for(int x=4;x<w-6;x+=8) R(x,120,4,9,Steel);
            R(2,118,w-4,2,Gold); Carpet(cx,b-6,189,"573e7f");
            foreach(int x in new[] {58,93,w-93,w-58}) FlowerUrn(x,b-6);
        }
    }
}
