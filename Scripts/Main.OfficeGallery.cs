using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task SaveOfficeGallery()
    {
        const int pitch=1096, gap=16, margin=24, width=2*pitch-gap+2*margin;
        var rows=OfficeCatalog.Rooms.GroupBy(d=>d.Group).SelectMany(g=>g.Chunk(2)).ToArray();
        int Scale(OfficeDefinition[] row)=>(pitch-gap-40)/(row.Max(d=>d.Width)*OfficeCatalog.BayPixels);
        int ArtHeight(OfficeDefinition[] row)=>Scale(row)*row.Max(d=>d.Height)*OfficeCatalog.FloorPixels;
        int height=100+OfficeCatalog.Groups.Count*54+rows.Sum(row=>103+ArtHeight(row));
        using var sheet=Image.CreateEmpty(width,height,false,Image.Format.Rgba8);
        sheet.Fill(new Color("081422"));
        var labels=new List<(string Title,int X,int Y,int Size,string Ink)>();
        void Block(int x,int y,int w,int h,string color) => sheet.FillRect(new(x,y,w,h),new Color(color));
        labels.Add(("OFFICES",margin,10,57,"fff5df"));
        labels.Add(("24 DESIGNS   /   FULL ATTENDANCE",margin+266,29,30,"9cc6e6"));
        labels.Add(("VERTICAL DISTRICT",width-381,22,37,"6edaf2"));
        Block(margin,79,width-2*margin,2,"38516b");
        string[] inks=["7ee4bc","72c8fc","ffa7bf","ffe09a"];
        int y=88;
        var seen=new HashSet<string>();
        for(int j=0;j<rows.Length;j++)
        {
            var row=rows[j];
            string ink=inks[j/3];
            if (j%3==0)
            {
                Block(margin,y+12,6,27,ink);
                labels.Add((row[0].Group.ToUpperInvariant(),margin+19,y+1,36,ink));
                y+=54;
            }
            int area=ArtHeight(row);
            for (int k=0;k<row.Length;k++)
            {
                var d=row[k];
                int x=margin+pitch*k;
                Block(x,y,pitch-gap,area+87,"314863");
                Block(x+1,y+1,pitch-gap-2,area+85,"102136");
                Block(x+1,y+1,pitch-gap-2,38,"1b324d");
                labels.Add((d.Name,x+14,y,32,"f4f6ff"));
                labels.Add(($"RANK {d.Rank}",x+pitch-gap-109,y+4,25,ink));
                using var art=OfficeArt.Preview(Catalog.Get(d.Id),3,"busy").GetImage();
                if (art.GetWidth()!=d.Width*40 || art.GetHeight()!=d.Height*48 ||
                    !seen.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(art.GetData()))))
                    throw new InvalidOperationException("Bad office image for "+d.Name);
                int scale=Scale(row);
                if (scale>1) art.Resize(art.GetWidth()*scale,art.GetHeight()*scale,Image.Interpolation.Nearest);
                sheet.BlitRect(art,new(Vector2I.Zero,art.GetSize()),
                    new(x+(pitch-gap-art.GetWidth())/2,y+46+(area-art.GetHeight())/2));
                labels.Add(($"{d.Width} x {d.Height}   /   {d.Capacity} staff   /   {d.Hours}",x+14,y+area+50,25,"b0cfe5"));
                labels.Add(($"Rent  ${d.PriceMinor/100:N0} / day",x+pitch-gap-197,y+area+50,25,ink));
            }
            y+=103+area;
        }
        await SaveCaptionedSheet(sheet,"offices-gallery.png",caption =>
        {
            foreach(var t in labels) caption(t.Title,t.X,t.Y,t.Size,t.Ink);
        });
    }
}
