namespace VerticalDistrict.Game;

internal static partial class ServiceArt
{
    private sealed partial class Painter
    {
        private void Convenience(int capacity)
        {
            switch(key.Id)
            {
                case "information-desk":
                    Floor(b,"93c5cd",Steel,"d1bca2");
                    Box(21,8,43,23,Paper);
                    for(int i=0;i<5;i++)
                    {
                        R(25+i*7,11,5,16,i%2==0?Teal:Silver);
                        R(26+i*7,20,3,7,Blue);
                    }
                    L(24,22,55,14,Red); O(52,15,2,2,Red); R(52,15,1,1,White);
                    if (live) R(25+f*4,21-f,3,2,White);
                    Pane(66,8,35);
                    R(28,33,56,1,Gold); Box(25,34,61,9,Spruce); R(28,35,55,2,Cyan);
                    Counter(12,b,0,Teal,Blue); Plant(w-10,b);
                    DrawLabel("INFO",mid,2,Cyan);
                    break;
                case "post-office":
                    Floor(b,"bba086",Oak,"dcaf7e");
                    for(int i=0;i<9;i++)
                    {
                        int x=22+13*i;
                        Box(x,6,14,25,Wood);
                        for (int j=0;j<3;j++)
                        {
                            int y=9+7*j;
                            if((j+i)%3==0) Parcel(x+2,y,9,6);
                            else
                            {
                                R(x+2,y,9,5,White);
                                L(x+2,y,x+6,y+3,Steel); L(x+6,y+3,x+10,y,Blue);
                            }
                        }
                    }
                    Box(19,31,w-38,10,"174886");
                    R(20,32,w-40,2,White);
                    for(int i=0;i<9;i++)
                        L(22+i*12+f%4,40,26+i*12+f%4,35,Red);
                    Counter(12,b,0,Blue,Red); Counter(w-12,b,1,Blue,Red);
                    DrawLabel("POST OFFICE",mid,2,Red);
                    break;
                case "parcel-lockers":
                    Floor(b,"83617c",Plum,Steel);
                    for(int i=0;i<3;i++)
                    {
                        int x=6+37*i;
                        Box(x,6,35,36,Blue);
                        for(int j=0;j<6;j++)
                        {
                            int u=x+2+j%2*16,y=8+10*(j/2);
                            Box(u,y,15,10,j%2==0?"31539d":"377db5");
                            R(u+2,y+2,4,1,Butter); R(u+11,y+3,2,2,Ice);
                            if (j==3)
                            {
                                if ((key.Seats & (1<<i)) != 0)
                                {
                                    R(u+1,y+1,13,8,Ink); Parcel(u+3,y+2,10,7);
                                    R(u+1,y+2,1+Math.Abs(4-f),6,Blue);
                                    R(u+11,y+2,2,2,f%2==0?Mint:White);
                                }
                                else R(u+3,y+3,9,4,Cyan);
                            }
                        }
                        R(x+2,38,31,2,Gold);
                    }
                    DrawLabel("LOCKERS",mid,2,Gold);
                    break;
                case "bank-branch":
                    Floor(b,"8a9e85",Bronze,"d3ba8e");
                    for(int i=0;i<4;i++)
                    {
                        int x=36+i*41;
                        Box(x-10,7,32,28,Lagoon);
                        R(x-8,9,28,21,"799d96"); R(x-7,10,10,20,"98c0b9");
                        L(x-7,22,x+5,10,Ice); R(x+10,9,1,20,White);
                        Box(x+2,24,16,8,Ink);
                        for(int j=0;j<3;j++) R(x+4,26+j*2,8,1,Gold);
                        if (live) R(x+5,30,10,1+Math.Abs(4-f),Mint);
                        Box(x-11,31,33,12,"175e57");
                        R(x-10,32,31,2,Butter); R(x+3,36,6,4,Gold);
                    }
                    Counter(12,b,0,White,Wood); Counter(w-12,b,1,White,Wood);
                    DrawLabel("BANK",mid,2,Gold);
                    break;
                case "laundromat":
                    Floor(b,"6d9bb5",Cyan,Pearl);
                    for(int i=0;i<capacity;i++)
                    {
                        int x=33+29*i;
                        Washer(x,b-3,i,(key.Seats & (1<<i)) != 0);
                        if(i%2==0) Basket(x+9,b-1,i);
                    }
                    Counter(11,b,0,Pink,Blue);
                    DrawLabel("WASH",mid,2,Pink);
                    break;
                case "civic-center":
                    for(int y=b;y>0;y-=48)
                    {
                        Floor(y,"bf9676","f1d7ad","b5917d");
                        for(int i=0;i<4;i++)
                        {
                            int x=42+i*51;
                            Pane(x-16,y-34,35);
                            R(x+21,y-38,6,29,White); R(x+23,y-38,1,28,Oak);
                            Box(x+19,y-38,10,5,Butter);
                            Seat(x,y-2,Blue,false);
                            Box(x+6,y-16,16,14,Wood); R(x+6,y-16,16,2,Butter);
                            Box(x+7,y-23,12,8,Steel); R(x+9,y-21,8,4,Ice);
                            R(x+8,y-11,9,1,Gold);
                        }
                        Counter(12,y,(b-y)/24,Blue,Wood);
                        Counter(w-12,y,1+(b-y)/24,Blue,Wood);
                    }
                    DrawLabel("CIVIC CENTER",mid,2,Butter);
                    break;
            }
        }

        private void Parcel(int x,int y,int width,int height)
        {
            Box(x,y,width,height,Oak,Wood); R(x+width/2,y+1,2,height-2,Butter);
            R(x+1,y+height/2,3,2,White);
        }

        private void Washer(int x,int y,int i,bool on)
        {
            Box(x-12,y-31,25,32,Silver); R(x-10,y-30,20,28,Pearl);
            Box(x-10,y-29,21,6,Steel); R(x-8,y-27,7,2,Ice);
            R(x+4,y-27,4,2,on ? Mint : Navy);
            O(x,y-13,10,10,Navy); O(x,y-13,9,9,Steel); O(x,y-13,7,7,Spruce);
            for (int j=0;j<4;j++)
            {
                double a=(j*2+(on?f+i:0))*Math.Tau/8;
                int u=x+(int)(4*Math.Cos(a)),v=y-13+(int)(4*Math.Sin(a));
                O(u,v,2,2,on?Colors[(i+j)%8]:Lagoon);
            }
            R(x-4,y-17,2,3,Ice); R(x-3,y-18,3,1,Ice);
        }

        private void Basket(int x,int y,int i)
        {
            Box(x-7,y-9,15,9,Colors[(i+2)%8]);
            for(int j=0;j<5;j++) R(x-5+j*2,y-6,1,5,Ink);
            R(x-6,y-11,10,3,Pearl); R(x-2,y-13,8,3,Butter);
        }
    }
}
