using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

public partial class Main
{
    private sealed record CutawayCard(FacilityDefinition Room, string Name, string Group, int Rank, string Summary,
        string Fee, Texture2D Texture);

    private Task SaveLeisureGallery() => SaveCutawayGallery("LEISURE","24 VENUES   /   FULL ATTENDANCE",
        "leisure-gallery.png", LeisureCatalog.Venues.Select(v =>
        {
            var d = Catalog.Get(v.Id);
            string mode = v.Scheduled ? "Session" : "Walk-in";
            return new CutawayCard(d,v.Name,v.Group,v.Rank,$"{mode}   /   {v.VisitMinutes} min   /   {v.Capacity} places",
                $"$ {v.PriceMinor/100}",LeisureArt.Preview(d,3,"busy"));
        }));

    // Both catalogues use integer magnification and preserve the native
    // proportions of single, double and triple height interiors.
    private async Task SaveCutawayGallery(string title, string subheading, string file, IEnumerable<CutawayCard> cards)
    {
        const int pitch = 672, margin = 24, gap = 16, width = 3*pitch + 2*margin - gap;
        var rows = cards.GroupBy(v => v.Group).SelectMany(group => group.Chunk(3)).ToArray();
        int ArtHeight(CutawayCard[] row) => row.Max(v => v.Room.Height)*48*2;
        int height = 88 + margin + 56*rows.Select(r=>r[0].Group).Distinct().Count() + rows.Sum(r => 110+ArtHeight(r));
        using var sheet = Image.CreateEmpty(width,height,false,Image.Format.Rgba8);
        sheet.Fill(new Color("081422"));
        var labels = new List<(string Title,int X,int Y,int Size,string Ink)>();
        void Block(int x,int y,int w,int h,string color) => sheet.FillRect(new(x,y,w,h),new Color(color));
        labels.Add((title,margin,10,57,"fff5df"));
        labels.Add((subheading,margin+266,29,30,"9cc6e6"));
        labels.Add(("VERTICAL DISTRICT",width-381,22,37,"6edaf2"));
        Block(margin,79,width-2*margin,2,"38516b");
        string[] inks = ["7ee4bc","72c8fc","ffa7bf","ffe09a"];
        int y = 88;
        var seen = new HashSet<string>();
        for (int j=0;j<rows.Length;j++)
        {
            var row = rows[j];
            string ink = inks[j/2];
            if (j%2 == 0)
            {
                Block(margin,y+12,6,27,ink);
                labels.Add((row[0].Group.ToUpperInvariant(),margin+19,y+1,36,ink));
                y += 56;
            }
            int area = ArtHeight(row), cardHeight = area + 110 - gap;
            for (int k=0;k<row.Length;k++)
            {
                var v = row[k];
                var d = v.Room;
                int x = margin+pitch*k;
                Block(x,y,pitch-gap,cardHeight,"314863");
                Block(x+1,y+1,pitch-gap-2,cardHeight-2,"102136");
                Block(x+1,y+1,pitch-gap-2,40,"1b324d");
                labels.Add((v.Name,x+14,y+1,32,"f4f6ff"));
                labels.Add(($"RANK {v.Rank}",x+pitch-gap-116,y+5,25,ink));
                using var art = v.Texture.GetImage();
                if (art.GetWidth()!=d.Width*40 || art.GetHeight()!=d.Height*48 ||
                    !seen.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(art.GetData()))))
                    throw new InvalidOperationException("Bad gallery cutaway for " + v.Name);
                int scale = Math.Min((pitch-gap-14)/art.GetWidth(),area/art.GetHeight());
                art.Resize(art.GetWidth()*scale,art.GetHeight()*scale,Image.Interpolation.Nearest);
                sheet.BlitRect(art,new(Vector2I.Zero,art.GetSize()),
                    new(x+(pitch-gap-art.GetWidth())/2,y+49+(area-art.GetHeight())/2));
                labels.Add((v.Summary,x+14,y+area+55,25,"b0cfe5"));
                labels.Add((v.Fee,x+pitch-gap-Math.Max(85,16+v.Fee.Length*11),y+area+51,30,ink));
            }
            y += 110+area;
        }
        await SaveCaptionedSheet(sheet,file,caption =>
        {
            foreach (var t in labels) caption(t.Title,t.X,t.Y,t.Size,t.Ink);
        });
    }
}
