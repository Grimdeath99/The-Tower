using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

internal static partial class DecorArt
{
    private sealed partial class Painter
    {
        internal void Interior(string id)
        {
            string group = DecorCatalog.Get(id).Group;
            bool garden = group == "Gardens", lounge = group == "Lounges";
            string edge = garden ? "2c675b" : lounge ? Wood : "3d526b";
            R(0,0,w,h,Ink);
            // Wide sill, parapet and a foreshortened path across the front.
            R(2,2,w-4,h-4,group switch
            {
                "Gardens" => "749d89", "Lounges" => "aa6348",
                "Galleries" => "627789", _ => "394469"
            });
            R(2,b-10,w-4,11,garden ? "978572" : lounge ? Wood : "637b8b");
            for(int i=-4;i<w+16;i+=15)
            {
                int x = i+(i-cx)/16;
                L(i,b-9,x,b+1,garden ? "726959": lounge ? Walnut : "4a5970");
                if(!lounge) L(i+1,b-9,x+1,b+1,garden?"d7b884":"8fa1af");
            }
            R(0,b-10,w,2,edge); R(0,b-8,w,1,garden?"d9c897":lounge?Oak:Steel);
            R(0,b+1,w,1,garden?"e5c688":lounge?Oak:Ice);
            switch(group)
            {
                case "Gardens": Garden(id); break;
                case "Lounges": Lounge(id); break;
                case "Galleries": Gallery(id); break;
                case "Atriums": Atrium(id); break;
                default: throw new ArgumentOutOfRangeException(nameof(group), group, "Unknown public space");
            }
            // One entrance at grade, even when the room reserves several levels.
            R(2,b-35,17,34,Ink); R(3,b-34,15,32,edge); R(4,b-33,13,31,"334a60");
            R(5,b-32,11,6,"71b6c4"); R(5,b-25,11,22,"577a8d");
            L(5,b-17,15,b-25,"97c8d0"); L(5,b-14,15,b-22,"739cae");
            R(6,b-15,2,6,Gold); R(3,b-2,15,1,Pale);
            R(0,0,w,2,Ink); R(0,2,w,1,edge); R(0,0,2,h,Ink); R(w-2,0,2,h,Ink);
            R(0,h-2,w,2,Ink);
        }

        // Two layers of skyline beyond the glazing. Keep the distant buildings
        // low contrast so even miniature cutaways emphasize interior objects.
        private void Glass(int top,int bottom,bool evening=false, bool night=false)
        {
            string[] sky = night ? ["1e2049","343067","493a80","865491","dc7982"]
                : evening ? ["5a659f","8b7ab0","cf8fa3","ffba93","ffdb95"]
                : ["55a8ce","76c0da","9ed7df","bfe2dc","f5e5bb"];
            int gap=bottom-top;
            for(int j=0;j<5;j++) R(2,top+gap*j/5,w-4,gap/5+1,sky[j]);
            for (int i=0;i<w/3;i++)
            {
                int u=Noise(i,11,w), v=Noise(i,1,Math.Max(1,gap/2))+top+2;
                if(night) Dot(u,v,Noise(i,4,4)==0 ? Ice : Steel);
                else if (i%4==0) R(u,v,6+Noise(i,9,16),1,evening?"f9b294":"bae3e0");
            }
            for(int d=0;d<2;d++)
            for (int x=3;x<w;x+=d==0?8:13)
            {
                int tall=4 + Noise(x+3,d,gap/(d==0?2:3));
                string face = night ? (d==0?"524b74":"2a385d")
                    : evening ? (d==0?"977398":"535781") : (d==0?"88b7be":"548c9e");
                R(x,bottom-tall,7+d*4,tall,face);
                R(x+2,bottom-tall-2,3,2,face);
                if(d!=1) continue;
                for (int j=3;j<tall-1;j+=4)
                for (int k=1;k<10;k+=3)
                    if (Noise(j+k,x,5)<3) R(x+k,bottom-j,2,2,night||evening?Gold:"9bc4c8");
            }
            for (int x=4;x<w;x+=32)
            {
                R(x,top,3,gap,night?"242646":"364861");
                R(x+3,top,1,gap,night?"4b5686":"9ecacb");
                if(!night)
                {
                    L(x+6,top+gap/2,x+26,top+gap/2-14,"bce4e1");
                    L(x+7,top+gap/2+3,x+27,top+gap/2-11,"96c6d3");
                }
            }
            for(int y=top+35;y<bottom-5;y+=36)
            {
                R(2,y,w-4,2,night?"323458":"4a6374");
                R(2,y,w-4,1,night?"555288":"aacacc");
            }
            R(1,bottom-1,w-2,2,Ink);
        }

        private void Cornice(int x,int y,int width,string accent)
        {
            R(x,y,width,6,Ink); R(x+1,y+1,width-2,2,accent); R(x+2,y+4,width-4,1,Wood);
            for (int i=x+4;i<x+width-4;i+=5) R(i,y+2,2,1,Pale);
        }

        private void Pillar(int x,int top,int bottom,bool gold=false)
        {
            R(x-5,top,11,bottom-top,Ink);
            R(x-4,top,8,bottom-top,gold ? Wood : "495374");
            R(x-3,top,3,bottom-top,gold ? Oak : Steel);
            R(x-3,top,1,bottom-top,gold ? Gold : Ice);
            for(int y=top;y<bottom-6;y+=42) R(x-4,y,9,1,Ink);
            foreach (int y in new[] {top,bottom-5})
            {
                R(x-7,y,15,5,Ink); R(x-6,y+1,13,3,gold?Oak:Steel);
                R(x-6,y+1,13,1,gold?Pale:Ice);
            }
        }

        private void EveningLights(int x,int y,int count,int spacing)
        {
            for(int i=0;i<count;i++)
            {
                int u=x+i*spacing;
                p.Glow(u,y+5,16,14,"ffb65c");
                R(u-5,y-1,11,2,Ink); R(u-4,y,9,2,Pale);
            }
        }

        private void Carpet(int x,int y,int width, string fill="803350")
        {
            R(x-width/2,y,width,7,fill); Frame(x-width/2+1,y,width-2,6,Gold);
            for(int u=x-width/2+3;u<x+width/2-2;u+=6) R(u,y+2,2,2,Oak);
        }

        private void FlowerUrn(int x,int y)
        {
            Fern(x,y-9,17); Pot(x,y,10,10,true); R(x-8,y-5,17,1,Gold);
        }

        private void RestSpots(string id,bool sofa=false)
        {
            foreach(int x in SeatCenters(id,w))
                if (sofa) Chair(x,b,"254361","42819c",24);
                else Bench(x,b,24);
        }
    }
}
