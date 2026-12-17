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
        int height = 2 * rim + DecorCatalog.Rooms.GroupBy(d => d.Group).Sum(g => sectionHeight + (g.Count() + 2) / 3 * pitch)
            + DecorCatalog.Pieces.GroupBy(d => d.Group).Sum(g => sectionHeight + (g.Count() + 7) / 8 * piecePitch);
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

    internal static Error SaveSmallGallery(string path)
    {
        const int pitch = 216, header = 62, row = 211, width = 6 * pitch + 20;
        using var sheet = Image.CreateEmpty(width, 2 * header + row * 4 + 8, false, Image.Format.Rgba8);
        sheet.Fill(new Color("091626"));
        void Block(int x, int y, int w, int h, string ink) => sheet.FillRect(new(x, y, w, h), new Color(ink));
        void Title(string text, int x, int y, string color, int scale = 2)
        {
            int length = text.Length * 4;
            using var letters = new TowerCanvas.PixelArt(length, 5);
            TowerCanvas.DecorLettering(letters, text.ToUpperInvariant(), length / 2 - 1, 0, color);
            using var label = letters.Finish();
            using var pixels = label.GetImage();
            pixels.Resize(length * scale, 5 * scale, Image.Interpolation.Nearest);
            sheet.BlendRect(pixels, new(Vector2I.Zero, pixels.GetSize()), new(x, y));
        }
        int top = 0;
        foreach (int bays in new[] {1, 2})
        {
            int i = 0, columns = 6 / bays;
            string accent = bays == 1 ? "74e1ce" : "ffc575";
            Block(14, top + 18, 5, 23, accent);
            Title(bays == 1 ? "ONE BAY" : "TWO BAYS", 32, top + 22, accent, 3);
            Title("VERTICAL DISTRICT   /   DECOR", width - 260, top + 26, "aec4da");
            top += header;
            foreach (var design in DecorCatalog.Rooms.Where(d => d.Width == bays && DecorCatalog.IsSmallRoom(d.Id)))
            {
                int x = 14 + i % columns * pitch * bays, y = top + i / columns * row, card = pitch * bays - 10;
                Block(x, y, card, row - 10, "34516a");
                Block(x + 1, y + 1, card - 2, row - 12, "112339");
                Title(design.Name, x + (card - design.Name.Length * 8) / 2, y + 14, "edfbff");
                int step = bays == 1 ? 1 : 2;
                for (int j = 0; j < step; j++)
                {
                    using var art = Preview(design.Id, j == 0 ? "quiet" : "busy").GetImage();
                    int scale = bays == 1 ? 3 : 2;
                    art.Resize(art.GetWidth() * scale, art.GetHeight() * scale, Image.Interpolation.Nearest);
                    int left = x + (card - art.GetWidth()) / 2;
                    if (bays == 2) left = x + 24 + j * 212;
                    sheet.BlendRect(art, new(Vector2I.Zero, art.GetSize()), new(left, y + (bays == 1 ? 33 : 53)));
                }
                i++;
            }
            top += row * ((i + columns - 1) / columns);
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
