using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

internal static partial class OfficeArt
{
    // Only catalogue images have illustrative people. The reusable live frame
    // has no employee IDs or masks in its key; the person layer draws them once.
    private readonly record struct Key(string Id, bool Tower, int Phase, string State);
    private static readonly Dictionary<Key,Texture2D> Frames = [];

    internal static int PreviewFrame(FacilityDefinition d,double seconds) =>
        (int)(seconds * (d.Office!.PackId is "games_studio" or "media_duplex" ? 5 : 3)) & 3;

    internal static Texture2D Preview(FacilityDefinition d,int frame=0,string state="busy",int[]? slots=null) =>
        Draw(d.Office!,false,frame,state,slots);

    internal static Texture2D Interior(OfficeDefinition d,int frame,string state) =>
        Draw(d,true,frame,state,null);

    private static Texture2D Draw(OfficeDefinition d,bool tower,int phase,string state,int[]? slots)
    {
        if (state is "vacant" or "closed") phase=0;
        if (tower && state is "some" or "busy") state="quiet";
        var key = new Key(d.Id,tower,phase&3,state);
        if (slots==null && Frames.TryGetValue(key,out var saved)) return saved;
        using var px = new TowerCanvas.PixelArt(d.Width*OfficeCatalog.BayPixels,d.Height*OfficeCatalog.FloorPixels);
        var painter = new Painter(px,key,d,OfficeLayout.For(d),Style(d.PackId));
        painter.Paint(slots);
        if (tower) painter.Project();
        else if (state=="closed") px.ShadeOffice();
        var result=px.Finish();
        if (slots==null) Frames[key]=result;
        return result;
    }

    private sealed record Palette(string Title,string Wall,string Floor,string Frame,string Accent,string Timber,int Pattern);
    private static Palette Style(string id) => id switch
    {
        "open_plan" => new("WORKSPACE","a4cbd0","819d9c","2d5764","8defbd","cc864d",0),
        "accounting" => new("ACCOUNTS","d5c6a9","987c6d","4d4352","ffd476","98543a",1),
        "newsroom" => new("NEWS","7992ac","4d5c76","1b294c","ff5260","8aa9b9",2),
        "architecture" => new("ARCHITECTURE","cfc791","91816b","355060","fff4ba","dd935b",3),
        "software" => new("SOFTWARE","637e9a","425978","203451","53f2ef","8395ad",4),
        "design" => new("DESIGN","e7b6ab","a3808f","653c64","ff8d8a","d4855b",5),
        "legal_duplex" => new("LAW","c99672","8f6654","502f3b","f7ce73","ab6341",1),
        "media_duplex" => new("BROADCAST","655c81","504c70","342351","fc79b8","9b7899",2),
        "engineering" => new("ENGINEERING","819da0","62727e","284159","ffae52","9b7364",3),
        "logistics" => new("FREIGHT","b4bfc5","69798f","204674","ffce53","65899f",0),
        "games_studio" => new("GAME STUDIO","725d99","514775","271945","ea71fa","786caa",4),
        "data_science" => new("DATA LAB","588894","465573","213951","95edc5","659590",2),
        "insurance" => new("INSURANCE","c5d6c6","87a5a9","2b5665","84d7e6","c48e59",0),
        "publishing" => new("PUBLISHING","e4b979","8e7158","703d46","ffdf93","9a5e40",1),
        "regional_bank" => new("BANK","c4ae7d","8f7666","214851","ffdc77","ab7148",1),
        "robotics" => new("ROBOTICS","a7c7d7","738ca9","23395b","ff9858","849fb7",4),
        "energy" => new("ENERGY","a9cc98","668b75","184f59","a9f781","99734a",0),
        "aerospace" => new("AEROSPACE","789bba","55668a","222e57","68ccff","7b92b7",3),
        "tech_hq" => new("TECHNOLOGY","5d97ac","455a81","192f51","59f1ec","5a8fb1",4),
        "creative_hq" => new("CREATIVE","e7c8b7","ad8b86","5a3466","ff9cc5","da8255",5),
        "financial_hq" => new("FINANCE","98b5ac","506d75","1b3747","83e6bb","937758",2),
        "mobility_hq" => new("TRANSPORT","91afc8","697e90","223760","ffb337","7398b1",3),
        "regional_hq" => new("CONTINENTAL","d7b384","848475","344957","ffcb74","aa6540",1),
        "global_hq" => new("INTERNATIONAL","a7c9d4","6d8598","243a63","f5d277","ad7b50",0),
        _ => throw new ArgumentOutOfRangeException(nameof(id))
    };

    private sealed partial class Painter(TowerCanvas.PixelArt pixels,Key key,OfficeDefinition office,
        OfficeLayout layout,Palette c) : CutawayPainter(pixels,key.Tower)
    {
        private int F => key.Phase;
        private bool Night => key.State=="closed";

        internal void Paint(int[]? slots)
        {
            if (key.State is "construction" or "vacant")
            {
                BuildSite(key.State=="construction");
                return;
            }
            for(int level=0;level<office.Height;level++)
                Floor(level,h-48*(level+1),layout.WorkingWidth(level));
            Exhibit();
            foreach(var m in layout.Markers) Station(m);
            if(!key.Tower && key.State is "some" or "busy")
            {
                if(slots!=null)
                {
                    foreach(int i in slots.Distinct())
                        if ((uint)i < layout.Markers.Count) Employee(layout.Markers[i],i);
                }
                else for(int i=0;i<layout.Markers.Count;i++)
                    if (key.State=="busy" || i%3==0) Employee(layout.Markers[i],i);
            }
            DrawLabel(c.Title,layout.ExhibitX+layout.ExhibitWidth/2,h-48*layout.ExhibitLevels+1,c.Accent);
            FinishFrame(false);
        }

        private void BuildSite(bool works)
        {
            for(int level=0;level<office.Height;level++)
            {
                int y=h-(level+1)*48;
                R(0,y,w,48,"857e80"); R(0,y,w,4,Navy); R(0,y+36,w,10,"ab9587");
                R(0,y+46,w,2,Ink);
                for(int x=5;x<w-5;x+=40)
                {
                    R(x,y+3,4,36,Steel); R(x+2,y+4,2,34,Silver);
                    Box(x+8,y+7,27,19,works?"827778":"749aa7",Navy);
                    R(x+9,y+8,25,2,Silver);
                    if(works)
                    {
                        L(x+1,y+4,x+34,y+36,Silver); L(x+1,y+36,x+34,y+4,Steel);
                        R(x,y+26,35,2,Oak);
                        for (int j=0;j<3;j++) R(x+11,y+34+j*3,20,2,j%2==0?Oak:Wood);
                    }
                    else
                    {
                        R(x+21,y+7,2,19,Navy);
                        L(x+11,y+18,x+17,y+12,Ice);
                    }
                }
                if (!works) continue;
                Builder(27+F,y+42,level);
                Builder(w-46-F,y+42,level+1);
                for(int x=45;x<w-21;x+=80)
                {
                    R(x+1,y+36,3,9,Ink); R(x+20,y+36,3,9,Ink); Box(x,y+34,25,7,Gold);
                    for(int i=0;i<4;i++) L(x+2+i*6,y+39,x+5+i*6,y+35,Ink);
                }
            }
            DrawLabel(works?"FITTING OUT":"FOR LEASE",mid,h/2-5,works?Gold:Mint);
            FinishFrame(false);
        }

        protected override void Builder(int x,int y,int index)
        {
            Box(x-4,y-15,9,8,"e48726"); R(x-3,y-11,7,2,White);
            R(x-3,y-20,7,6,"ffc692"); R(x+2,y-18,1,1,Ink);
            R(x-4,y-22,8,4,Gold); R(x-4,y-19,10,2,"e69238");
            R(x-3,y-8,3,8,Ink); R(x+1,y-8,3,8,Navy);
            int swing=Wave(index+F)*2;
            L(x+3,y-12,x+8,y-14+swing,Gold);
            L(x+8,y-12+swing,x+9,y-20+swing,Wood);
            R(x+7,y-20+swing,6,3,Navy);
        }
    }
}
