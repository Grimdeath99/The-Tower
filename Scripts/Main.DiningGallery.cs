using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

public partial class Main
{
    private void SaveDiningGallery() => Canvas.SaveDiningGallery();
}

public partial class TowerCanvas
{
    // Rendered smoke evidence uses the very same cached cutaways as the sidebar.
    // These are empty interiors and menu symbols, with no synthetic customers.
    internal void SaveDiningGallery()
    {
        const int pitch = 82, column = 318, margin = 8, heading = 25;
        var venues = OwnerGame.Catalog.Definitions.Where(d => d.Dining != null)
            .GroupBy(d => d.Dining!.Group).OrderByDescending(g => g.Count()).ToArray();
        int width = column*2 + margin, height = margin*2 + venues.Sum(g => heading + (g.Count()+1)/2*pitch);
        using var sheet = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        sheet.Fill(C("091523"));
        void Block(int x,int y,int w,int h,string color) => sheet.FillRect(new(x,y,w,h),C(color));
        void Text(int x,int y,string text,string ink,int scale=1)
        {
            int length=text.Length*4;
            using var letters = new PixelArt(length,5);
            ShopArt.Sign(letters,text, length/2-1, 0, ink);
            using var label = letters.Finish();
            using var glyphs = label.GetImage();
            if (scale>1) glyphs.Resize(length*scale,5*scale,Image.Interpolation.Nearest);
            sheet.BlendRect(glyphs,new(Vector2I.Zero,glyphs.GetSize()),new(x,y));
        }
        int top = margin, seatCount = 0, venueCount = 0;
        var images = new HashSet<string>();
        foreach(var group in venues)
        {
            string accent = group.Key == "Restaurants" ? "ffc779" : "66dae6";
            string headingText = group.Key == "Restaurants" ? "RESTAURANTS" : "CAFES AND COFFEE SHOPS";
            Block(margin,top+5,3,11,accent);
            Text(margin+9,top+5,headingText,accent,2);
            Text(width-margin-76,top+10,"VERTICAL DISTRICT","9bb5cf");
            top+=heading;
            int k = 0;
            foreach (var d in group.OrderBy(d=>d.MinimumRank).ThenBy(d=>d.Id,StringComparer.Ordinal))
            {
                var f = DiningArt.Palettes[d.Id];
                var profile = d.Dining!;
                int x = margin+column*(k%2), y = top+pitch*(k/2);
                Block(x,y,column-margin,pitch-margin,"263e56");
                Block(x+1,y+1,column-margin-2,pitch-margin-2,"101f31");
                Block(x+1,y+1,column-margin-2,12,"18344e");
                Block(x+1,y+1,2,12,f.Trim);
                string name = d.Id.Replace('-', ' ').ToUpperInvariant();
                Text(x+9,y+5,name,"f4f4ef");
                string mode = profile.Mode.ToUpperInvariant();
                Text(x+column-margin-8-mode.Length*4,y+5,mode,accent);

                using var icon = DistrictIcons.For(d.Id).GetImage();
                sheet.BlitRect(icon, new(Vector2I.Zero,icon.GetSize()),new(x+6,y+27));
                using var art = HandDrawnRoom(d).GetImage();
                sheet.BlitRect(art, new(Vector2I.Zero,art.GetSize()),new(x+40+(268-art.GetWidth())/2,y+15));
                if (!images.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(art.GetData()))))
                    throw new InvalidOperationException("Duplicate dining interior " + d.Id);
                var positions = new HashSet<(int,int)>();
                for(int seat=0; seat<profile.Seats; seat++)
                {
                    var (px,inset,_) = DiningArt.Place(art.GetWidth(),seat);
                    if (px<8 || px>art.GetWidth()-8 || inset+29>Story || !positions.Add((px,inset)))
                        throw new InvalidOperationException($"Overlapping or invalid seat in {d.Id} at {seat}.");
                    seatCount++;
                }
                byte[] Frame(int phase)
                {
                    using var frame = new PixelArt(33,22);
                    DiningArt.Prepare(frame,d.Id,phase);
                    using var texture = frame.Finish();
                    using var source = texture.GetImage();
                    return source.GetData();
                }
                if (Frame(0).SequenceEqual(Frame(3)))
                    throw new InvalidOperationException("Missing dining activity " + d.Id);
                k++; venueCount++;
            }
            top+=pitch*((k+1)/2);
        }
        sheet.Resize(width*2,height*2,Image.Interpolation.Nearest);
        if (sheet.SavePng("res://artifacts/dining-gallery.png")!=Error.Ok)
            throw new InvalidOperationException("Could not save dining gallery.");
        GD.Print($"DINING_ART_PASS {venueCount} distinct interiors and active stations, {seatCount} seat anchors.");
    }
}
