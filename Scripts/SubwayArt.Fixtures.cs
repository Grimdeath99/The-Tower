namespace VerticalDistrict.Game;

internal static partial class SubwayArt
{
    private sealed partial class StationPainter
    {
        private void NameBoard(int cx,int y)
        {
            int x=cx-42;
            bool west=city is "new-york" or "chicago" or "san-francisco";
            bool night=city is "new-york" or "hong-kong" or "dubai" or "san-francisco";
            var ink=night?White:Black;
            var fill=night?Black:White;
            R(cx-28,y-7,2,7,Smoke); R(cx+27,y-7,2,7,Smoke);
            R(x+2,y+2,85,27,Shade);
            Box(x,y,85,27,fill,Smoke);
            R(x+1,y+1,83,1,night?s.Trim:White);
            R(x+1,y+24,83,2,s.Line);
            p.Oval(x+12,y+12,10,10,s.Line);
            p.Oval(x+12,y+12,8,8,west?s.Line:White);
            if(s.Code.Length==3 && !west)
            {
                Text(s.Code[..1],x+12,y+6,Black);
                Text(s.Code[1..],x+12,y+13,Black);
            }
            else Text(s.Code,x+12,y+10,west&&city!="san-francisco"?White:Black);
            if(!west) LocalName(p,city,cx+10,y+3,ink);
            else
            {
                Text(s.Name,cx+10,y+6,ink);
                R(cx-14,y+13,49,1,s.Line);
            }
            Text(west ? s.Route.ToUpperInvariant():s.Name,cx+10,y+18,ink);
        }

        private void Wayfinding(int x,int y,string text,bool exit)
        {
            string face = exit ? Lemon : Black;
            string fg = exit ? Black : White;
            Box(x-23,y,47,10,face,Shade);
            int k=exit ? x-19 : x+19;
            int sign=exit?1:-1;
            R(k-1,y+4,3,1,fg);
            for (int i=0;i<3;i++) R(k+i*sign,y+4-i,1,1+2*i,fg);
            R(k+3*sign-1,y+4,3,1,fg);
            Text(text,x+sign*3,y+2,fg);
        }

        private void RouteMap(int x,int y,int w,int h)
        {
            Box(x,y,w,h,White,Smoke);
            R(x+1,y+1,w-2,4,Black); R(x+2,y+2,4,2,s.Line);
            for (int j=0;j<4;j++) R(x+8+j*4,y+2,3,1,White);
            for(int j=0;j<3;j++)
            {
                int row=y+8+j*5;
                var c=j==0?s.Trim:j==1?"ea4a58":"40a77b";
                R(x+3,row,6+j*2,1,c);
                L(x+8+j*2,row,x+12+j*2,row+4,c);
                R(x+12+j*2,row+4,w-15-j*2,1,c);
                for(int n=0;n<3;n++) R(x+17+n*4,row+3,1,3,Shade);
            }
            R(x+21,y+6,1,h-8,"3e78be");
            Box(x+18,y+13,6,6,Lemon);
            R(x+20,y+15,2,2,"e61b52");
            R(x+3,y+h-5,10,2,Silver);
        }

        private void Machines(int x,int b,int count)
        {
            R(x-2,b-32,count*18+3,33,Smoke);
            R(x-2,b,count*18+4,2,Dark(s.Floor));
            for(int i=0;i<count;i++)
            {
                int l=x+18*i;
                var c=i%3==0?"75be63":i%3==1?"22afc1":"fb6179";
                Box(l,b-32,18,33,"d5dad7",Steel);
                R(l+1,b-31,16,5,c);
                R(l+4,b-30,8,1,White);R(l+4,b-28,5,1,White);
                Box(l+3,b-24,12,10,"15456d",Silver);
                R(l+5,b-22,8,5,"82ddce");
                R(l+7,b-21,6,1,White);
                R(l+2,b-14,14,1,White);
                R(l+3,b-11,6,2,Shade);
                R(l+11,b-11,4,2,"d74958");
                R(l+3,b-7,12,5,"a0a9aa");
                R(l+5,b-6,7,2,Shade);R(l+6,b-4,4,1,Lemon);
                R(l+14,b-8,1,1,"45c276");
            }
        }

        private void TicketBooth(int x,int b)
        {
            Box(x,b-12,22,12,Silver,Shade);
            R(x+2,b-6,18,5,Steel); R(x+2,b-10,18,2,White);
            R(x+1,b-12,20,3,s.Trim); R(x+4,b-11,10,1,Ice);
            Box(x+4,b-18,8,6,Glass);
            R(x+14,b-16,3,4,"43a992");
        }

        private void Turnstiles(int x,int b,int count)
        {
            bool ny=city=="new-york";
            for(int i=0;i<count;i++)
            {
                int a=x+15*i;
                R(a-2,b,14,2,Dark(s.Floor));
                Box(a,b-21,10,21,Silver,Smoke);
                R(a+1,b-19,4,17,White);R(a+6,b-17,3,15,Steel);
                R(a+1,b-2,8,2,Shade);
                if(ny)
                {
                    p.Oval(a+7,b-11,3,3,Shade);
                    L(a+6,b-10,a+12,b-3,Black);L(a+7,b-11,a+15,b-14,Black);
                    L(a+7,b-11,a+15,b-12,White);
                }
                else
                {
                    R(a+10,b-13,5,9,"63969e");
                    L(a+10,b-8,a+14,b-12,Ice);
                }
                R(a-1,b-23,12,5,Black);R(a,b-22,9,1,"647696");
                Box(a,b-20,10,9,Black,Shade);
                if (i==count-1)
                {
                    L(a+3,b-18,a+7,b-14,"fb554d"); L(a+3,b-14,a+7,b-18,"fb554d");
                }
                else
                {
                    R(a+4,b-18,2,5,"4aff78");
                    L(a+2,b-16,a+5,b-18,"4aff78"); L(a+5,b-18,a+7,b-16,"4aff78");
                }
            }
        }

        private void Lockers(int x,int b)
        {
            R(x-2,b,43,2,Smoke);
            for(int i=0;i<4;i++) for(int j=0;j<2;j++)
            {
                int u=x+i*10,v=b-28+j*14;
                string c=city=="tokyo" ? "f2d13a" : Light(s.Trim,.32f);
                Box(u,v,11,15,c,Shade);
                R(u+1,v+1,9,1,Light(c,.6f)); R(u+7,v+7,2,3,Shade);
                R(u+3,v+4,5,1,Dark(c,.45f)); R(u+3,v+2,5,1,Dark(c,.45f));
            }
        }

        private void Emergency(int x,int b)
        {
            Box(x-7,b-26,15,27,"e52837","9a2734");
            R(x-5,b-24,10,1,"ff958b");
            R(x-4,b-20,8,5,"a31639");
            R(x-3,b-19,6,2,White);
            R(x-4,b-11,2,5,White);
            R(x-5,b-2,11,1,"a50e22");
        }

        private void Clock(int x,int y)
        {
            R(x-1,y-12,2,10,Shade);
            p.Oval(x,y,7,7,Shade);p.Oval(x,y,6,6,White);
            R(x,y-5,1,2,Black);R(x-5,y,2,1,Black);R(x+4,y,2,1,Black);R(x,y+4,1,2,Black);
            L(x,y,x+2,y-3,Black); L(x,y,x-3,y-2,Black); R(x,y,1,1,"bf303f");
        }

        private void Kiosk(int x,int b)
        {
            R(x,b-36,71,37,Shade);
            R(x+2,b-26,67,23,"573d4a");
            var trim=city switch { "tokyo"=>"ff5077","new-york"=>"328154", "osaka"=>"d62937", _=>s.Trim };
            for(int j=0;j<3;j++)
            {
                for(int k=0;k<15;k++)
                {
                    string c=Merchandise[(j*3+k*7)%Merchandise.Length];
                    R(x+6+4*k,b-24+j*6,3,5,c); R(x+6+4*k,b-23+j*6,2,2,White);
                }
                R(x+4,b-20+j*6,63,1,"ba845b");
            }
            Box(x-1,b-38,73,11,city=="tokyo"?White:Black);
            Text(s.Shop,x+35,b-35,city=="tokyo"?"2250b9":White);
            for(int i=0;i<12;i++)
            {
                string c=i%2==0?trim:White;
                R(x-1+6*i,b-28,6,4,c);R(x+6*i,b-24,4,1,Dark(c));
            }
            Box(x+2,b-10,67,11,trim);
            R(x+3,b-10,65,2,"ffe4bb");R(x+3,b-6,65,2,White);
            Box(x+45,b-16,11,7,Silver); R(x+47,b-14,7,2,Glass);
            R(x+9,b-21,2,10,Smoke);R(x+60,b-21,2,10,Smoke);
        }

        private static readonly string[] Merchandise = ["e33954","33af78","4ab1ed","ffb638","d7509e","fbeaaf"];
        private void Vending(int x,int b,string c,int n)
        {
            Box(x,b-32,22,33,c,Shade);
            R(x+1,b-31,20,1,Light(c,.6f));
            Box(x+2,b-29,18,14,"fcf6c0",Dark(c,.42f));
            for(int i=0;i<5;i++) for(int j=0;j<2;j++)
            {
                int a=x+4+i*3;
                R(a,b-27+j*6,2,4,Merchandise[(n+i+j)%6]);
                R(a,b-23+j*6,2,1,Smoke);
            }
            R(x+13,b-14,6,5,Shade);R(x+14,b-13,4,1,"64fe84");
            Box(x+4,b-7,14,5,Black,Dark(c,.36f));
        }

        private void Bench(int x,int b,int n)
        {
            R(x-2,b,n*12+3,2,Dark(s.Floor));
            for(int i=0;i<n;i++)
            {
                int a=x+12*i;
                var seat=s.Seat;
                R(a+2,b-8,2,9,Shade);R(a+8,b-8,2,9,Shade);
                Box(a,b-16,11,11,seat,Dark(seat,.48f));
                R(a+1,b-15,9,2,Light(seat,.5f));
                R(a+2,b-12,2,5,Light(seat,.25f));
                R(a+1,b-7,9,1,Dark(seat));
                Box(a-1,b-6,13,5,seat,Shade);
                R(a,b-5,11,1,Light(seat,.55f));
            }
        }

        private void Screens()
        {
            for(int x=-40;x<Width;x+=48)
            {
                R(x,127,2,36,Steel);
                R(x+2,127,1,36,Ice);
                L(x+6,150,x+19,132,Ice);
                L(x+11,148,x+21,134,Glass);
                R(x,153,47,1,White); R(x,154,47,2,s.Line);
                R(x,161,47,2,Silver);
            }
        }

        private void NextTrain(int cx)
        {
            int x=cx-38;
            R(x,174,79,2,Dark(s.Floor));
            for(int j=0;j<2;j++)
            {
                R(x+4+66*j,141,3,34,Shade);
                R(x+5+66*j,141,1,34,Silver);
            }
            Box(x,140,77,24,Black,Silver);
            R(x+2,142,73,1,s.Line);
            Text(s.Name,cx,145,White);
            R(x+3,152,70,1,Smoke);
            Text(s.Bound,x+26,155,"ffb938");
            Text("METRO",x+62,155,"a6fc97");
            R(x+38,165,1,6,Steel);
        }
    }
}
