namespace VerticalDistrict.Game;

internal static partial class DecorArt
{
    private sealed partial class Painter
    {
        private const string Pine = "163838", Sage = "277350", Moss = "77b944", Leaf = "c6e762";

        private void Pot(int x, int floor, int r, int height, bool porcelain = false)
        {
            string body = porcelain ? "98c9d6" : "c15e40", rim = porcelain ? "f2f4d0" : "ffa356";
            string dark = porcelain ? "47608c" : "713744";
            int y = floor - height;
            Shadow(x,floor,r+1);
            R(x-r+1,y+2,2*r-1,height-3,Ink); R(x-r+2,floor-1,2*r-3,1,Ink);
            R(x-r+2,y+2,2*r-3,height-3,dark);
            R(x-r+2,y+2,r+1,height-4,body); R(x-r+3,y+3,1,height-6,rim);
            R(x-r,y,2*r+1,3,Ink); R(x-r+1,y+1,2*r-1,2,body); R(x-r+1,y+1,r+2,1,rim);
        }

        // Faceted sprays: each leaf has a distinct light-facing plane and spine.
        private void Frond(int x, int y, int dx, int dy, int width, string dark, string light)
        {
            int m = x + dx/2, n = y + dy/2;
            int a = Math.Abs(dy) > Math.Abs(dx) ? width : 0;
            int b2 = a == 0 ? width : width/2;
            Tri(x,y,m+a,n+b2,x+dx,y+dy,dark);
            Tri(x,y,m-a,n-b2,x+dx,y+dy,light);
            L(x,y,x+dx,y+dy,Sage);
        }

        private void Fern(int x, int y, int size, int tilt = 0)
        {
            for (int i = -4; i <= 4; i++)
            {
                int dx = i * size / 5 + tilt;
                int dy = -(size - Math.Abs(i)*size/7 - Noise(x,i,4));
                Frond(x,y,dx,dy,Math.Max(1,size/8),Pine,i%2 == 0 ? Sage : Moss);
            }
            Frond(x,y,-size/2,-size/3,2,Sage,Leaf); Frond(x,y,size/3,-size/2,2,Sage,Moss);
        }

        private void Tuft(int x, int y, int radius, bool blossom = false)
        {
            string low = blossom ? "bb6380" : Pine, mid = blossom ? "ed94ae" : Sage,
                upper = blossom ? "ffccd0" : Moss, shine = blossom ? "fff6da" : Leaf;
            int height = Math.Max(2, radius*2/3);
            O(x,y,radius,height,low);
            for (int i = 0; i < radius*2; i++)
            {
                int dx = Noise(i,x,radius*2)-radius, dy = Noise(x+i,y,height*2)-height;
                if (dx*dx+dy*dy*2 > radius*radius) continue;
                int r = 2+Noise(dx,dy,3);
                O(x+dx,y+dy,r,r-1,dy < 0 ? upper : mid);
                R(x+dx-1,y+dy-r+1,3,1,dy < 0 ? shine : upper);
                Dot(x+dx+r-1,y+dy,mid);
            }
        }

        private void Bamboo(int x, int floor, int height, int tilt)
        {
            int top = floor-height;
            R(x-2,top,5,height,Pine); R(x-1,top,3,height,"639640"); R(x-1,top,1,height,Leaf);
            for (int j = top+4; j < floor; j += 12)
            {
                R(x-2,j,5,1,Pine); R(x-1,j+1,3,1,"d4df76");
                int d = Noise(x,j,2)==0 ? -1 : 1;
                L(x,j,x+9*d,j-5,Pine);
                Frond(x+7*d,j-4,8*d+tilt,-2,2,Pine,Moss);
                Frond(x+5*d,j-3,5*d+tilt,-7,1,Pine,Leaf);
                Frond(x+8*d,j-4,6*d+tilt,5,1,Pine,Sage);
            }
        }

        private void Palm(int x, int floor, int height, int radius)
        {
            int y = floor-height;
            for (int j=0; j<height; j++)
            {
                int u = x + (int)(Math.Sin(j*3.14/height)*4);
                R(u-3,y+j,7,1,Walnut); R(u-2,y+j,4,1,j%5 == 0 ? Wood : "b1763c");
                if(j%5 != 0) Dot(u-2,y+j,"e6be6f");
            }
            O(x,y,6,5,Pine);
            foreach (int d in new[] {-1,1})
            for (int k = 0; k < 4; k++)
            {
                int size = radius * (k == 0 ? 2 : k == 1 ? 3 : k == 2 ? 4 : 3)/4;
                int drop = (k-2)*radius/3;
                for (int i = 0; i < size; i++)
                {
                    int u = x + d*i + i*sway*2/size;
                    int v = y + drop*i/size - 4*i*(size-i)/size/3 + Wave(f+k)*i*3/size;
                    int length = 2 + i*(size-i)/size;
                    if (i%3 != 1) L(u,v,u+d*3,v+length,k%2==1 ? Moss : Sage);
                    L(u,v,u+d*2,v+length/2,k%2==1 ? Leaf : Moss);
                    Dot(u,v,Pine);
                }
                Dot(x+d*5,y+2,Gold);
            }
            Frond(x,y,2*sway,-radius/2,3,Sage,Moss);
        }

        private void Flowers(int x, int floor, int width, string accent)
        {
            Shadow(x,floor,width/2+1);
            int l = x-width/2;
            R(l+1,floor-9,width-2,9,Walnut);
            for (int i=3;i<width-3;i+=5) R(l+i,floor-6,4,5,i%2==0?Oak:Wood);
            R(l,floor-9,width,2,Oak); R(l,floor-9,width,1,Gold);
            for (int i=6;i<width-5;i+=6)
            {
                int t = floor-13-Noise(x,i,7);
                Fern(l+i,floor-9,11);
                L(l+i,floor-9,l+i+1,t,Pine);
                O(l+i+1,t,3,2,"8b335c"); O(l+i,t-1,2,2,i%4==0 ? accent : "ff745c"); Dot(l+i,t-1,Pale);
            }
        }

        private void Plant(string id)
        {
            switch(id)
            {
                case "fern-stand":
                    R(10,b-12,2,12,Walnut); R(28,b-12,2,12,Walnut); R(8,b-13,24,3,Wood); R(8,b-13,24,1,Gold);
                    Pot(cx,b-13,9,8,true); Fern(cx,b-20,20);
                    break;
                case "rubber-tree":
                    L(cx,b-6,cx-3,6,Walnut);
                    for(int i=0;i<6;i++)
                    {
                        int d = i%2==0 ? 1 : -1;
                        Frond(cx-2,8+i*5,d*(11+i%3*2),i-6,5,Pine,i%3==0?Moss:Sage);
                    }
                    Pot(cx,b,9,11,true);
                    break;
                case "flower-trough": Flowers(cx,b,72,"ffe263"); break;
                case "bamboo-screen":
                    for (int i=0;i<6;i++) Bamboo(13+i*11,b-6,27+Noise(i,9,9),Wave(f+i));
                    R(5,b-7,70,7,Walnut); R(6,b-6,68,4,Wood); R(6,b-6,68,1,Gold);
                    for (int x=10;x<w-7;x+=8) R(x,b-5,1,3,Oak);
                    break;
                case "hanging-ivy":
                    R(16,0,9,2,Walnut); L(20,1,11,10,Wood); L(20,1,29,10,Wood);
                    Pot(cx,17,11,8);
                    for (int i=-2;i<=2;i++)
                    for (int j=0;j<4+Noise(i,21,4);j++)
                    {
                        int u = cx + i*6 + Wave(f+i)*j/3, v=10+j*3;
                        L(u,v,u,v+3,Pine); Frond(u,v,(j%2==0?5:-5),3,2,Sage,(i+j)%3==0?Leaf:Moss);
                    }
                    break;
                case "bonsai-display":
                    R(6,b-12,28,12,Walnut); R(8,b-10,24,9,Wood); Frame(10,b-9,20,7,Oak);
                    R(4,b-13,32,2,Oak); Dot(cx,b-6,Gold);
                    for (int i=0;i<4;i++) { L(18+i,28,24+i,22,Wood); L(24+i,22,14+i,11,Walnut); }
                    L(21,17,30,16,Walnut); L(23,23,9,21,Wood);
                    Tuft(10,20,6); Tuft(28,15,7); Tuft(16,8,7);
                    Pot(cx,b-13,11,5,true); break;
                case "living-wall":
                    R(3,3,w-6,38,Walnut); Frame(4,4,w-8,36,Oak);
                    for(int j=0;j<3;j++)
                    for(int i=0;i<6;i++) Tuft(10+i*12,10+j*12,6,(j+i*3)%8==1);
                    for(int i=0;i<4;i++) Fern(10+i*19,39,14);
                    break;
                case "atrium-palm":
                    Palm(cx,b-10,51,35); Fern(cx-9,b-11,14); Fern(cx+10,b-11,16); Pot(cx,b,19,13);
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(id), id, "Missing furnishing artwork");
            }
        }
    }
}
