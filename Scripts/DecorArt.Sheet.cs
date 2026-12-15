using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

internal static partial class DecorArt
{
    // Make the directory from live catalogue textures. No gallery-only fixtures or figures.
    internal static Error SaveGallery(string path)
    {
        ValidateArt();
        const int roomStep = 340, pitch = 178, piecePitch = 128, rim = 10, sectionHeight = 24;
        const int width = roomStep*3+rim;
        int height = 2*rim + 8*pitch + 6*piecePitch + 10*sectionHeight;
        using var sheet = Image.CreateEmpty(width,height,false,Image.Format.Rgba8);
        sheet.Fill(new Color("091626"));
        void Block(int x,int y,int w,int h,string ink) => sheet.FillRect(new(x,y,w,h),new Color(ink));
        void Type(string title, int x, int y, string color, int scale = 1)
        {
            int length=title.Length*4;
            using var letters = new TowerCanvas.PixelArt(length,5);
            TowerCanvas.DecorLettering(letters,title.ToUpperInvariant(),length/2-1,0,color);
            using var label = letters.Finish();
            using var glyphs = label.GetImage();
            if(scale>1) glyphs.Resize(length*scale,5*scale,Image.Interpolation.Nearest);
            sheet.BlendRect(glyphs,new(Vector2I.Zero,glyphs.GetSize()),new(x,y));
        }
        int top=rim;
        foreach(bool rooms in new[] {true,false})
        {
            var definitions=rooms?DecorCatalog.Rooms:DecorCatalog.Pieces;
            int columns=rooms?3:8, step=rooms?roomStep:127, row=rooms?pitch:piecePitch;
            string accent=rooms?"78deca":"ffc475";
            foreach(var group in definitions.GroupBy(d=>d.Group))
            {
                string heading=(rooms?"ROOMS   ":"PIECES   ")+group.Key;
                Block(rim,top+3,4,12,accent); Type(heading,rim+12,top+4,accent,2);
                Type("VERTICAL DISTRICT",width-rim-69,top+7,"93b1cc");
                top+=sectionHeight;
                int index=0;
                foreach(var d in group)
                {
                    int x=rim+step*(index%columns), y=top+row*(index/columns);
                    int size=step-7;
                    Block(x,y,size,row-7,"34516a"); Block(x+1,y+1,size-2,row-9,rooms?"0c1a29":"23364c");
                    int bar=rooms?20:14;
                    Block(x+1,y+1,size-2,bar,"162a40");
                    Block(x+1,y+1,2,bar,accent);
                    Type(d.Name,x+7,y+6,"ddecff",rooms?2:1);
                    using var art=(rooms?Room(d.Id):Piece(d.Id)).GetImage();
                    if(art.GetWidth()*2<=size-6 && art.GetHeight()*2<=row-bar-10)
                        art.Resize(art.GetWidth()*2,art.GetHeight()*2,Image.Interpolation.Nearest);
                    sheet.BlendRect(art,new(Vector2I.Zero,art.GetSize()),new(x+(size-art.GetWidth())/2,y+bar+1+(row-bar-8-art.GetHeight())/2));
                    index++;
                }
                top+=row*((index+columns-1)/columns);
            }
        }
        return sheet.SavePng(path);
    }

    // Read back only in the explicit rendered capture check. The headless
    // simulation uses no graphics data to reserve a seat or advance a visit.
    private static void ValidateArt()
    {
        static string Hash(Texture2D texture)
        {
            using var image=texture.GetImage();
            return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(image.GetData()));
        }
        var images = new HashSet<string>();
        int places=0, loops=0, powered=0;
        foreach (var d in DecorCatalog.Rooms.Concat(DecorCatalog.Pieces))
        {
            bool room = d.Mount=="room";
            var texture=room?Room(d.Id):Piece(d.Id);
            var signature=Hash(texture);
            if (texture.GetWidth()!=d.Width*40 || texture.GetHeight()!=d.Height*48 || !images.Add(signature))
                throw new InvalidOperationException($"Unexpected art size or duplicate cutaway for {d.Id}.");
            var markers = new HashSet<Vector2>();
            for (int i=0;i<d.Capacity;i++)
            {
                var point=Marker(d.Id,i);
                if (!markers.Add(point) || !new Rect2(Vector2.Zero,texture.GetSize()).HasPoint(point))
                    throw new InvalidOperationException($"Out of bounds or overlapping marker {i} for {d.Id}.");
            }
            places+=markers.Count;
            if (d.Powered)
            {
                if(Hash(Piece(d.Id,0,false))==signature)
                    throw new InvalidOperationException($"Missing outage state for {d.Id}.");
                powered++;
            }
            if (d.Fps<=0) continue;
            var frames=new HashSet<string> {signature};
            for (int f=1;f<4;f++) frames.Add(Hash(room?Room(d.Id,f):Piece(d.Id,f)));
            if(frames.Count<(room?2:4)) throw new InvalidOperationException($"Missing motion in {d.Id}.");
            loops++;
        }
        GD.Print($"DECOR_ART_PASS: {images.Count} distinct designs, {places} marker coordinates, {loops} animated designs, {powered} outage states.");
    }
}
