using Godot;

namespace VerticalDistrict.Game;

internal static partial class SubwayArt
{
    private static readonly Dictionary<(string City, bool Open, int Phase), Texture2D> Trains = [];

    // Keep rolling stock on a transparent layer. The station moves the whole
    // consist and draws its own platform riders, in front of these windows.
    internal static Texture2D Train(string locationId, bool doorsOpen, int frame)
    {
        int phase = frame & 3;
        var key = (locationId, doorsOpen, phase);
        if (Trains.TryGetValue(key, out var cached)) return cached;
        using var pixels = new TowerCanvas.PixelArt(7*144, 38);
        new RollingStock(pixels,locationId,doorsOpen,phase).Draw();
        return Trains[key] = pixels.Finish();
    }

    private sealed class RollingStock(TowerCanvas.PixelArt p, string city, bool open, int phase)
    {
        private const string Ink = "111628", Iron = "344057", Steel = "677e96", Silver = "aec2cc",
            Glass = "3b657f", Ice = "caf4ff", Lamp = "fff8cb", Led = "ffc159", Carbon = "222b3d";

        // Route-inspired liveries. All fit the same platform screen-door pitch,
        // with local differences in cab rake, panels, glazing, trim and signage.
        private sealed record Livery(string Body, string Roof, string Skirt, string Belt, string Pin,
            string Door, string Badge, string Code);
        private readonly Livery train = city switch
        {
            "tokyo" => new("ffad26","ffdb66","bd641b","f09212","fff2a1","ffb337","f59310","G"),
            "osaka" => new("c7d2d3","ecf4e9","869599","c6213e","ff6872","a6bcc7","c92038","M"),
            "seoul" => new("e5f1ef","fcfff1","829c9e","159859","70d549","35ac70","168c50","2"),
            "dubai" => new("d6e8ed","f8fff8","4f7ea9","145ca8","53dcea","2565a8","cc2c47","R"),
            "new-york" => new("bacbd0","e4e6d9","727e8b","2463a0","5ea6d6","b2bfc1","1255a6","A"),
            "shanghai" => new("e8f2f1","fffcf4","889fa8","89c934","477c41","d9e8e7","66991d","2"),
            "hong-kong" => new("b8c2c7","e9f2ee","757e8e","ce2042","ff6b54","98afbc","b92840","TW"),
            "beijing" => new("f3debc","fff7dc","864951","a81f39","ee7748","d0bfa4","b52539","1"),
            "san-francisco" => new("e8eef1","fffdea","6c93b9","136bb2","57d6dc","246bb0","ffce46","Y"),
            "chicago" => new("aec1cf","e3e7e5","69798d","217bc0","ce344a","a6b4c0","267abd","BL"),
            _ => throw new ArgumentOutOfRangeException(nameof(city), city, "No subway service at this location.")
        };

        private int x0;
        private void R(int x,int y,int w,int h,string c) => p.R(x0+x,y,w,h,c);
        private void Line(int x,int y,int a,int b,string c) => p.Line(x0+x,y,x0+a,b,c);

        internal void Draw()
        {
            // Stable across save/load and across every frame of this line.
            int riders = train.Badge[0]*2 + train.Badge[1];
            for (int car=0; car<7; car++)
            {
                x0 = car*144;
                if (car < 6) Joint();
                RunningGear();
                Coachwork();
                Window(40,riders+car*3+1);
                Window(84,riders+car*3+2);
                for (int door=0; door<3; door++) Door(28+door*44);
                if (car == 0) Cab(false);
                else SidePanel(10,car+1);
                if (car == 6) Cab(true);
                else SidePanel(133,car+1);
                // The high LED strip sits above the passenger windows.
                string destination = Network[city].Bound;
                int width = destination.Length*4+2;
                R(50-width/2,3,width,7,Ink);
                TowerCanvas.DecorLettering(p,destination,x0+49,4,Led);
            }
        }

        private void Joint()
        {
            R(139,6,10,24,Ink);
            for (int j=0;j<3;j++)
            {
                R(141+j*2,8,1,20,Iron);
                R(141+j*2,9,1,3,Steel);
            }
            R(139,31,10,2,Iron);
        }

        private void RunningGear()
        {
            R(10,30,124,5,Ink);
            for(int i=0;i<4;i++)
            {
                int x=39+i*17;
                R(x,32,14,4,Iron);
                R(x,32,13,1,Steel);
                for(int j=0;j<3;j++) R(x+2+j*4,33,1,2,Ink);
            }
            for(int j=0;j<2;j++)
            {
                int x=17+j*96;
                for(int u=x;u<=x+13;u+=13)
                {
                    p.Oval(x0+u,34,4,3,Ink);
                    p.Oval(x0+u,34,2,2,Steel);
                    R(u-1,33,3,3,Carbon);
                    int f=open?0:phase;
                    R(u+(f==0?1:f==2?-1:0),34+(f==1?1:f==3?-1:0),1,1,Silver);
                }
                R(x-2,32,18,2,Iron);
                R(x,32,14,1,Steel);
                R(x+4,33,5,3,Ink);
            }
        }

        private void Coachwork()
        {
            // Vent pods and roof tracks.
            for(int j=0;j<2;j++)
            {
                int x=20+j*76;
                R(x,1,29,3,Iron); R(x+2,1,26,1,Silver);
                for(int i=0;i<7;i++) R(x+3+i*3,2,2,1,Steel);
            }
            R(54,2,36,2,Steel);
            R(4,3,136,29,Ink); R(2,5,140,26,Ink);
            R(5,4,134,27,train.Body);
            R(3,6,138,24,train.Body);
            R(4,5,136,1,train.Roof);
            R(3,7,138,1,train.Skirt);
            R(3,29,138,2,train.Skirt);
            R(6,30,132,1,train.Roof);
            R(3,23,138,1,train.Roof);
            switch (city)
            {
                case "tokyo":
                    R(3,8,138,15,Carbon); R(3,24,138,2,train.Belt);
                    R(3,28,138,1,train.Pin);
                    break;
                case "osaka":
                    R(3,6,138,2,train.Belt); R(3,23,138,5,train.Belt);
                    R(3,26,138,1,train.Pin); R(3,28,138,1,Iron);
                    break;
                case "seoul":
                    R(3,8,138,16,Iron); R(3,24,138,4,train.Belt);
                    R(3,24,138,1,train.Pin);
                    break;
                case "dubai":
                case "san-francisco":
                    bool gulf=city=="dubai";
                    R(3,8,138,15,gulf?"15385d":Carbon);
                    for(int i=3;i<141;i++)
                    {
                        int y=23+(gulf?Math.Abs(71-i)/13:Math.Max(0,4-Math.Abs(71-i)/6));
                        R(i,y,1,30-y,train.Belt);
                        R(i,y,1,1,train.Pin);
                    }
                    break;
                case "hong-kong":
                    R(3,7,138,17,Carbon); R(3,23,138,3,train.Belt);
                    R(3,23,138,1,train.Pin); R(3,27,138,1,Silver);
                    break;
                case "beijing":
                    R(3,6,138,2,train.Belt); R(3,22,138,8,train.Belt);
                    R(3,24,138,2,train.Roof); R(3,28,138,1,train.Pin);
                    break;
                case "shanghai":
                    R(3,6,138,1,train.Belt);
                    R(3,23,138,5,train.Belt); R(3,27,138,1,train.Pin);
                    for(int i=0;i<4;i++) Line(86+i*4,26,89+i*4,23,train.Roof);
                    break;
                case "new-york":
                case "chicago":
                    for(int i=23;i<30;i+=2)
                    {
                        R(4,i,136,1,train.Skirt); R(4,i+1,136,1,train.Roof);
                    }
                    if (city=="chicago")
                    {
                        R(3,5,138,2,train.Belt);
                        R(3,23,138,1,train.Pin); R(3,25,138,2,train.Belt);
                    }
                    else R(3,6,138,1,Silver);
                    break;
            }
        }

        private void SidePanel(int x,int number)
        {
            R(x-5,10,11,12,Ink); R(x-4,11,9,10,Glass);
            R(x-4,11,9,1,Ice); R(x-3,13,1,6,Steel);
            p.Oval(x0+x,16,5,5,train.Badge);
            string color=city is "san-francisco" or "tokyo" ? Ink : "ffffff";
            if(train.Code.Length==1 && char.IsDigit(train.Code[0])) Digit(train.Code[0]-'0',x,14,color);
            else if(train.Code=="M")
            {
                R(x-2,14,1,5,color); R(x+2,14,1,5,color);
                R(x-1,15,1,1,color); R(x+1,15,1,1,color); R(x,16,1,1,color);
            }
            else if(train.Code=="G")
            {
                R(x-2,15,1,3,color); R(x-1,14,4,1,color); R(x-1,18,4,1,color);
                R(x,16,3,1,color); R(x+2,17,1,1,color);
            }
            else TowerCanvas.DecorLettering(p,train.Code,x0+x-(train.Code.Length-1),14,color);
            if(city=="new-york")
            {
                R(x-4,24,9,5,Lamp);
                for(int i=0;i<5;i+=2) R(x-4,24+i,9,1,"cb3c45");
                R(x-4,24,4,3,train.Belt);
            }
            else
            {
                R(x-3,23,7,7,Carbon);
                Digit(number,x,24,train.Roof);
            }
        }

        private void Digit(int n,int x,int y,string ink)
        {
            string rows = n switch { 1=>"26227", 2=>"71747", 3=>"71717", 4=>"55711", 5=>"74717", 6=>"74757", _=>"71111" };
            for(int a=0;a<5;a++)
            for(int b=0;b<3;b++)
                if(((rows[a]-'0') & (4>>b))!=0) R(x+b-1,y+a,1,1,ink);
        }

        private void Window(int x,int seed)
        {
            R(x,10,20,13,Ink);
            R(x+1,11,18,11,Glass);
            R(x+1,11,18,1,Lamp);
            R(x+1,12,18,3,"a1cbd4");
            R(x+2,15,16,4,"678aa1");
            R(x+1,19,18,3,Steel);
            R(x+3,19,14,2,Network[city].Seat);
            R(x+8,12,1,10,Silver);
            R(x+8,13,1,2,Lamp);
            R(x+1,12,3,2,train.Pin);
            // Through riders stay on board. Tower visitors are drawn at
            // the doorway by the live station, never in the window layer.
            if(seed%4!=0) Rider(x+5,seed,false);
            if(seed%3!=0) Rider(x+14,seed+7,true);
            int reflection = x + 12 + (open ? 1 : phase);
            Line(reflection,12,reflection-2,14,"bce3ea");
            if(city is "new-york" or "chicago" or "beijing") R(x+10,11,1,11,Iron);
            R(x+1,21,18,1,"42617b");
        }

        private void Rider(int x,int seed,bool left)
        {
            int dx=left?-1:1;
            int y=seed%3==0 ? 13 : 15;
            string face = (seed%4) switch { 0=>"e69e74", 1=>"ffcb99", 2=>"b57755", _=>"edb883" };
            string shirt = (seed%5) switch {0=>"dc726a", 1=>"5579b8", 2=>"46715f", 3=>"9c5783", _=>"dfac68"};
            string hair=seed%3==0?"68412d":Ink;
            R(x-2,y,5,5,hair); R(x-1,y+1,3,4,face);
            R(x+dx,y+2,1,1,(phase+seed)%7==0 ? face : Ink);
            R(x-dx*2,y+2,2,4,hair);
            R(x-3,y+5,7,2,shirt); R(x-1,y+5,2,1,face);
            if (y==13) R(x-2,20,5,1,shirt);
            if (seed%3==0)
            {
                Line(x+3,19,x+3,14,face);
                R(x+2,12,3,1,Lamp); R(x+3,13,1,1,train.Pin);
            }
            else if(seed%5==1)
            {
                R(x+3*dx,17,1,3,Ice); R(x+3*dx,20,1,1,face);
            }
        }

        private void Door(int x)
        {
            int left=x-11;
            R(left,7,22,25,Ink);
            R(left,7,22,1,Iron);
            R(x-2,6,4,1,open ? (phase%2==0?Lamp:Led) : Ink);
            if(open)
            {
                // Lit vestibule, opposite windows, grab poles and a
                // flush threshold. Leave the boarding lane clear.
                R(left+1,8,20,24,train.Skirt);
                R(x-9,9,18,23,"ced4c6");
                R(x-9,9,18,2,Lamp);
                R(x-9,12,18,3,"9cb0ac");
                for(int j=0;j<2;j++)
                {
                    int u=x-8+j*9;
                    R(u,14,7,11,Steel); R(u+1,15,5,8,Iron); R(u+1,16,5,4,Glass);
                    R(u+1,15,5,1,Ice); R(u+2,24,3,1,Silver);
                    R(u,26,7,2,"b8bbae");
                }
                R(x-9,28,18,4,"938881"); R(x-9,29,18,1,"b3aaa0");
                R(x-9,32,18,2,Lamp); R(x-9,33,18,1,Led);
                for(int a=x-8;a<=x+7;a+=15)
                {
                    R(a,11,1,20,Led); R(a,11,1,6,Lamp);
                    R(a-1,13,3,2,train.Pin);
                }
                R(x-1,12,1,16,Steel);
                R(x+2,12,3,2,train.Belt);
            }
            else
            {
                for(int j=0;j<2;j++)
                {
                    int u=left+1+j*10;
                    R(u,8,10,23,train.Door);
                    R(u,8,1,23,train.Roof);
                    R(u+9,8,1,23,train.Skirt);
                    R(u+1,10,8,12,Carbon);
                    R(u+2,11,6,10,Glass);
                    R(u+2,11,6,1,Lamp);
                    R(u+2,12,6,4,"91bfc9");
                    R(u+3,13,1,7,Steel);
                    R(u+3,19,5,2,Iron);
                    Line(u+6,12,u+3,15,Ice);
                    R(u+3,23,4,2,train.Roof);
                    R(u+3,23,4,1,train.Skirt);
                    R(u,29,10,1,train.Skirt);
                    if(city is "hong-kong" or "osaka" or "beijing" or "shanghai")
                        R(u+1,25,8,2,train.Belt);
                    else if (city is "new-york" or "chicago")
                    {
                        R(u+1,26,8,1,train.Skirt); R(u+1,27,8,1,train.Roof);
                    }
                    else if (city is "dubai")
                    {
                        R(u+1,9,8,1,train.Roof); R(u+1,26,8,1,train.Pin);
                    }
                }
                R(x-1,8,2,23,Iron);
                R(x-1,12,2,9,Ink);
                R(x-9,31,18,1,Silver);
            }
        }

        private void Cab(bool front)
        {
            // Draw the same profile at both ends. The headlight is on the
            // leading end only. The first three pixels remain transparent.
            void F(int offset,int y,int w,int h,string c) => R(front?144-offset-w:offset,y,w,h,c);
            bool slope = city is "dubai" or "san-francisco";
            bool upright = city is "new-york" or "chicago" or "beijing";
            string mask = city switch
            {
                "tokyo" => "ef881b", "osaka" or "seoul" or "beijing" or "dubai" => train.Belt,
                "new-york" => "204472", "chicago" => train.Body,
                "san-francisco" => train.Body, "shanghai" => train.Belt, _ => Iron
            };
            F(0,0,17,34,"00000000");
            for(int y=3;y<=32;y++)
            {
                int inset = 3 + (slope ? Math.Max(0,12-y/2) : upright ? Math.Max(0,5-y) :
                    y<11 ? (11-y)*(11-y)/12 : 0);
                if (y>29) inset+=y-29;
                F(inset,y,17-inset,1,Ink);
                F(inset+1,y,16-inset,1,y==3?Ink:y==4?train.Roof:y>=30?train.Skirt:mask);
                if(y is >=7 and <=22)
                {
                    F(inset+1,y,16-inset,1,Carbon);
                    F(inset+2,y,13-inset,1,y==9?Ice:y<14?Glass:Iron);
                    if(y is >=10 and <=14) F(inset+3,y,1,1,"93c4d2");
                }
            }
            if (!slope)
            {
                F(11,10,1,12,Ink);
                F(12,10,3,1,Steel);
                F(7,6,8,2,Carbon); F(8,6,5,1,Led);
                if (front)
                {
                    F(12,14,3,4,Ink); F(12,15,2,2,"e6b486");
                    F(10,18,6,3,Steel);
                }
                F(4,24,12,1,train.Pin);
            }
            F(4,25,5,4,Ink);
            F(4,26,4,2,front?Led:"f03749");
            F(4,26,3,1,front?"ffffff":"ff9187");
            F(11,26,4,1,Iron); F(11,28,4,1,Iron);
            F(8,31,9,1,Carbon);
        }
    }
}
