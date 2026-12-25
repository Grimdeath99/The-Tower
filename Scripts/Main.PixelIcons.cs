using Godot;

namespace VerticalDistrict.Game;

public partial class Main
{
    private static readonly Dictionary<(string, int, string), Texture2D> HudTextures = new();

    // Keep the dollar shape independent of typeface and scale it with the note.
    private const string CashIconSvg = """
        <svg xmlns="http://www.w3.org/2000/svg" width="34" height="34" viewBox="0 0 34 34">
          <defs>
            <linearGradient id="mint" x1="0%" y1="0%" x2="0%" y2="100%">
              <stop offset="0" stop-color="#65f5ac"/>
              <stop offset="1" stop-color="#86efcd"/>
            </linearGradient>
          </defs>
          <rect x="3.4" y="4.9" width="27.2" height="24.2" rx="3.1"
                fill="url(#mint)" stroke="#a2ffd4" stroke-width=".8"/>
          <path fill="#092335" d="M15.8 7.6H18.2V10C19.5 10.1 20.7 10.5 21.8 11.3L20.4 13.5
            C19.3 12.8 18.1 12.4 16.9 12.4C15.5 12.4 14.7 13 14.7 13.9
            C14.7 16.3 22.2 14.9 22.2 20C22.2 22.1 20.6 23.7 18.2 24V26.4H15.8V24
            C14.1 23.8 12.6 23.2 11.5 22.2L13 20.1C14.3 21.1 15.6 21.6 17 21.6
            C18.5 21.6 19.4 21 19.4 20.1C19.4 17.5 11.9 19 11.9 13.9
            C11.9 11.9 13.4 10.4 15.8 10Z"/>
        </svg>
        """;

    // Work on a small integer grid. Icons stay crisp on the inspector and at double size on the build rail.
    private static Texture2D HudIcon(string name, int size, string color = "e1ebff")
    {
        var key = (name, size, name == "cash" ? "" : color);
        if (HudTextures.TryGetValue(key, out var cached)) return cached;
        if (name == "cash")
        {
            using var note = new Image();
            if (note.LoadSvgFromString(CashIconSvg, size / 34f) == Error.Ok)
                return HudTextures[key] = ImageTexture.CreateFromImage(note);
            // Custom engine builds without SVG support can use the existing grid glyph.
        }
        using var pixels = Image.CreateEmpty(20, 20, false, Image.Format.Rgba8);
        pixels.Fill(Colors.Transparent);
        Color ink = new(color), shade = ink.Darkened(.32f), bright = ink.Lightened(.32f);
        void Fill(int x, int y, int w, int h, Color? tone = null)
            => pixels.FillRect(new Rect2I(x, y, w, h), tone ?? ink);
        void Stroke(int x, int y, int x2, int y2, Color? tone = null)
        {
            int steps = Math.Max(Math.Abs(y2 - y), Math.Abs(x2 - x));
            for (int i = 0; i <= steps; i++)
                Fill(x + (x2-x) * i / steps, y + (y2-y) * i / steps, 1, 1, tone);
        }
        void Outline(int x, int y, int w, int h)
        {
            Fill(x,y,w,1,bright); Fill(x,y+h-1,w,1);
            Fill(x,y,1,h); Fill(x+w-1,y,1,h);
        }
        void Disc(int x, int y, int r, Color? tone = null)
        {
            for (int dy = -r; dy <= r; dy++)
            {
                var half = (int)Math.Sqrt(r*r + r/2 - dy*dy);
                Fill(x-half, y+dy, 2*half+1, 1, tone);
            }
        }
        void Roof(int top, Color tone)
        {
            Stroke(2,top+4,10,top,tone); Stroke(10,top,18,top+4,tone);
            Stroke(2,top+4,10,top+8,tone); Stroke(10,top+8,18,top+4,tone);
        }
        void Triangle(int x, int y, int height)
        {
            for (int dx=0; dx<height; dx++) Fill(x+dx, y+dx, 1, 2*(height-dx)-1);
        }
        switch (name)
        {
            case "district":
                Fill(1,18,18,1); Fill(3,10,3,8,shade); Fill(4,9,2,9);
                Fill(7,5,6,13,shade); Fill(7,5,3,13,bright); Fill(9,3,2,2);
                Fill(10,0,1,4,bright); Fill(14,11,3,7,shade); Fill(14,10,1,8);
                break;
            case "cube":
                Roof(2,ink); Roof(3,bright);
                foreach (int x in new[] {2,10,18}) Fill(x,x == 10 ? 10 : 6,1,9);
                Stroke(2,14,10,18); Stroke(10,18,18,14); Stroke(3,13,9,16,shade); break;
            case "bed":
                // Twin pillows, a stitched cover and two short bedposts.
                Outline(3, 3, 14, 8);
                Fill(5, 6, 4, 3, bright); Fill(11, 6, 4, 3, bright);
                Fill(2, 9, 16, 5, shade); Fill(2, 9, 16, 1, bright);
                Fill(1, 11, 18, 3); Fill(1, 14, 18, 1, shade);
                Fill(2, 15, 2, 2); Fill(16, 15, 2, 2);
                break;
            case "residential":
                // Apartment block with a gabled entrance in front.
                Outline(8, 2, 10, 16);
                Fill(7, 1, 12, 2, bright);
                foreach (int y in new[] { 4, 8, 12 })
                {
                    Fill(14, y, 2, 2, bright);
                    if (y == 4) Fill(10, y, 2, 2, shade);
                }
                Fill(7, 8, 3, 10, Colors.Transparent);
                Stroke(1, 13, 7, 7, bright); Stroke(7, 7, 13, 13, bright);
                Fill(3, 12, 1, 6); Fill(11, 12, 1, 6);
                Fill(6, 13, 3, 5, shade); Fill(7, 14, 1, 1, bright);
                Fill(1, 17, 18, 1);
                break;
            case "storefront":
                // Striped awning, display window and recessed door on the same grid as the build rail.
                Outline(3, 7, 14, 11);
                Fill(5, 10, 5, 4, shade); Stroke(5, 12, 7, 10, bright);
                Fill(5, 14, 5, 1); Outline(11, 10, 4, 8); Fill(12, 14, 1, 1, bright);
                Fill(3, 2, 14, 1, bright);
                for (int i = 0; i < 6; i++)
                {
                    var stripe = i % 2 == 0 ? ink : shade;
                    Fill(1 + i * 3, 5, 3, 3, stripe);
                    Fill(2 + i * 3, 8, 1, 1, stripe);
                    Fill(2 + i * 3, 3, 2, 2, stripe);
                }
                Fill(2, 18, 16, 1, shade);
                break;
            case "stairs":
                for (int i = 0; i < 4; i++)
                {
                    Fill(2 + 4*i, 15 - 4*i, 4, 2, bright);
                    if (i < 3) Fill(5 + 4*i, 12 - 4*i, 1, 4);
                }
                Stroke(2, 10, 10, 2, shade); break;
            case "escalator":
                Fill(1, 2, 1, 16, shade); Fill(9, 2, 2, 16, shade); Fill(18, 2, 1, 16, shade);
                Fill(5, 5, 1, 11, bright); Stroke(3, 7, 5, 4); Stroke(5, 4, 7, 7);
                Fill(14, 4, 1, 11, bright); Stroke(12, 12, 14, 15); Stroke(14, 15, 16, 12);
                break;
            case "noise":
                Fill(1,8,4,5); for (int i=0;i<5;i++) Fill(5+i,8-i,1,5+2*i);
                Stroke(12,7,14,9); Stroke(14,10,12,13);
                Stroke(14,4,18,8); Fill(18,9,1,3); Stroke(18,12,14,16); break;
            case "lift":
                Outline(3,4,14,14); Fill(6,1,3,2); Fill(11,1,3,2); Fill(10,5,1,12,shade);
                Fill(7,8,1,6); Fill(6,9,3,1); Fill(5,10,5,1);
                Fill(13,8,1,6); Fill(12,13,3,1); Fill(11,12,5,1); break;
            case "bolt":
                for (int i=0;i<10;i++) Fill(10-i/2,1+i,5,1);
                Fill(5,9,11,2); for (int i=0;i<8;i++) Fill(10-i/3,11+i,Math.Max(1,5-i/2),1); break;
            case "dining":
                // Fork and a steaming cup on a saucer.
                for (int x = 1; x <= 5; x += 2) Fill(x, 2, 1, 5, bright);
                Fill(1, 7, 5, 1); Fill(2, 8, 3, 1);
                Fill(3, 9, 1, 9); Fill(4, 12, 1, 6, shade);
                Outline(14, 9, 5, 4);
                Fill(7, 8, 9, 5); Fill(8, 13, 7, 1); Fill(9, 14, 5, 1, shade);
                Fill(7, 8, 9, 1, bright); Fill(14, 9, 2, 4, shade);
                Fill(6, 16, 12, 1, bright); Fill(8, 17, 8, 1, shade);
                foreach (int x in new[] { 9, 12 }) { Fill(x, 4, 1, 2); Fill(x+1, 2, 1, 2, bright); }
                break;
            case "barbell":
                Fill(0,9,20,2,shade); Fill(0,9,20,1,bright);
                foreach (int x in new[] {2,16}) { Fill(x,6,2,8); Fill(x,6,2,2,bright); }
                foreach (int x in new[] {5,12}) { Fill(x,3,3,14); Fill(x,3,3,2,bright); Fill(x,15,3,2,shade); }
                break;
            case "gamepad":
                Fill(4,4,12,9); Fill(2,6,16,7); Fill(3,5,14,1,bright);
                Fill(1,10,5,5); Fill(14,10,5,5); Fill(2,15,3,1,shade); Fill(15,15,3,1,shade);
                Fill(4,9,5,1,shade); Fill(6,7,1,5,shade);
                Disc(12,10,1,shade); Disc(15,8,1,shade);
                break;
            case "sky-wheel":
                Stroke(10,8,5,18,bright); Stroke(10,8,15,18,bright); Fill(4,18,13,1);
                var cabins = new (int X,int Y)[] { (10,2), (15,4), (17,9), (15,14), (10,16), (5,14), (3,9), (5,4) };
                for (int i = 0; i < cabins.Length; i++)
                {
                    var (x,y) = cabins[i];
                    var next = cabins[(i+1) % cabins.Length];
                    Stroke(10,9,x,y,shade); Stroke(x,y,next.X,next.Y);
                }
                foreach (var cabin in cabins) Fill(cabin.X-1,cabin.Y-1,3,2,bright);
                Disc(10,9,2,bright); Fill(10,9,1,1,shade);
                break;
            case "film":
                Outline(1, 3, 18, 14);
                Fill(2, 4, 16, 2, shade); Fill(2, 14, 16, 2, shade);
                for (int x = 3; x <= 15; x += 4) { Fill(x, 4, 2, 1, bright); Fill(x, 15, 2, 1, bright); }
                Triangle(8, 6, 4);
                break;
            case "cup":
                Outline(2,7,13,7); Outline(15,8,3,4); Fill(4,14,9,1);
                Fill(2,16,14,1); Fill(6,3,1,3); Fill(10,2,1,3); break;
            case "clinic":
                Fill(7,2,6,16,shade); Fill(2,7,16,6,shade);
                Fill(8,3,4,14); Fill(3,8,14,4); Fill(8,3,1,5,bright); break;
            case "book":
                Fill(1,5,18,12,shade); Fill(2,3,7,12); Fill(11,3,7,12,bright);
                Fill(9,4,2,12); Fill(10,4,1,13,shade);
                foreach (int y in new[] {6,9,12})
                { Fill(3,y,5,1,shade); Fill(12,y,5,1,shade); }
                break;
            case "parcel":
                Roof(2,bright); Fill(2,7,16,10,shade); Fill(3,8,8,8);
                Fill(5,10,4,2,bright); Stroke(7,4,13,7); Fill(12,7,2,4,bright); break;
            case "service":
                Fill(2,15,16,2); Fill(4,13,12,1); Fill(4,9,1,5); Fill(15,9,1,5);
                Stroke(4,9,7,6); Stroke(12,6,15,9); Fill(7,6,6,1); Fill(9,3,2,3);
                Fill(7,8,1,3,bright); break;
            case "plant":
                Fill(9,6,2,8); Fill(3,2,5,2); Fill(4,4,6,3); Fill(6,7,4,1);
                Fill(13,4,5,3); Fill(11,6,6,3); Fill(11,9,4,1); Fill(5,12,10,2,bright);
                Fill(6,14,8,4); Fill(7,18,6,1,shade); break;
            case "people":
                foreach (int x in new[] {4,15}) { Disc(x,7,2,shade); Fill(x-3,11,7,5,shade); }
                Disc(10,6,3,bright); Fill(6,11,9,6); Fill(5,13,11,4); Fill(8,10,5,1); break;
            case "dollar": case "cash":
                if (name == "cash") { Outline(1,3,18,14); Fill(15,12,4,5,shade); }
                Fill(9,3,2,14); Fill(7,5,7,2); Fill(6,6,2,4); Fill(7,9,6,2);
                Fill(12,10,2,4); Fill(6,13,7,2); break;
            case "smile":
                Disc(10,10,8);
                Fill(6,7,2,2,Colors.Transparent); Fill(12,7,2,2,Colors.Transparent);
                Fill(5,11,10,2,Colors.Transparent); Fill(7,13,6,1,Colors.Transparent); break;
            case "status": Disc(10,10,6); Disc(9,8,2,bright); break;
            case "star":
                for (var y=1; y<8; y++) Fill(10-y/2,y,1+2*(y/2),1);
                for (var y=0;y<6;y++) Fill(1+y,7+y,19-2*y,1);
                for (var y=0;y<6;y++) { Fill(6-y/2,12+y,6-y,1); Fill(9+y,12+y,6-y/2,1); }
                break;
            case "sun": case "settings":
                Disc(10,10,name == "sun" ? 5 : 7);
                foreach (var (dx,dy) in new[] {(-1,0),(1,0),(0,1),(0,-1),(-1,-1),(1,-1),(1,1),(-1,1)})
                {
                    int k=dx*dy==0 ? 8 : 6;
                    Fill(9+k*dx,9+k*dy,2,2);
                }
                if (name=="settings") Disc(10,10,3,Colors.Transparent);
                break;
            case "moon":
                Disc(10,10,8); Disc(13,7,6,Colors.Transparent); break;
            case "bell":
                Disc(10,8,5); Fill(5,8,11,6); Fill(3,13,15,2); Fill(9,16,3,2); Fill(9,1,3,2);
                Disc(15,5,3,new Color("ed524c")); break;
            case "chart":
                Fill(3,13,3,5); Fill(8,10,3,8); Fill(13,7,3,11);
                Stroke(2,10,7,5); Stroke(7,5,10,7); Stroke(10,7,16,1); Fill(13,1,4,1); Fill(16,1,1,4); break;
            case "layers":
                Roof(2,bright);
                foreach (int y in new[] {10,14}) { Stroke(2,y,10,y+4); Stroke(10,y+4,18,y); } break;
            case "expand":
                foreach(int i in new[] {2,13}) foreach(int j in new[] {2,13})
                { Fill(i,j==2 ? 2 : 16,5,2); Fill(i==2 ? 2 : 16,j,2,5); }
                break;
            case "pause": Fill(4,3,4,14); Fill(12,3,4,14); break;
            case "play": Triangle(6,3,7); break;
            case "fast": Triangle(3,4,6); Triangle(10,4,6); break;
            case "fastest": Triangle(1,5,5); Triangle(7,5,5); Triangle(13,5,5); break;
            case "home":
                Stroke(2,10,10,2); Stroke(10,2,18,10); Fill(5,9,11,9); Fill(9,12,3,6,Colors.Transparent); break;
            case "office":
                Fill(3,2,14,16); Fill(8,14,4,4,Colors.Transparent);
                foreach(int x in new[] {5,9,13}) foreach(int y in new[] {4,7,10}) Fill(x,y,2,2,Colors.Transparent); break;
            case "subway":
                Fill(5,1,10,1,bright); Fill(3,2,14,12,shade); Fill(4,2,12,11);
                Fill(7,3,6,1,bright); Fill(5,5,10,5,shade); Fill(6,5,3,4,bright); Fill(11,5,3,4,bright);
                Fill(5,11,2,2,new Color("ffe6a2")); Fill(13,11,2,2,new Color("ffe6a2"));
                Fill(4,14,12,1,shade); Stroke(7,15,3,18); Stroke(12,15,16,18);
                Fill(5,16,10,1); Fill(3,18,14,1,shade);
                break;
            case "bus":
                Fill(4,3,12,13); Fill(5,2,10,1); Fill(6,5,8,6,Colors.Transparent);
                foreach(int x in new[]{6,12}) { Fill(x,13,2,2,Colors.Transparent); Fill(x,16,2,2); } break;
            case "wrench": case "edit":
                Disc(13,6,4); Fill(14,2,4,4,Colors.Transparent);
                for(int i=0;i<11;i++) Fill(2+i,15-i,3,3); break;
            case "upgrade":
                for(int i=0;i<7;i++) Fill(10-i,2+i,1+2*i,1);
                Fill(7,9,7,8); break;
            case "trash":
                Fill(3,5,14,2); Fill(7,2,6,2); Fill(5,8,10,10);
                Fill(7,9,2,7,Colors.Transparent); Fill(11,9,2,7,Colors.Transparent); break;
            case "search":
                Disc(8,8,6); Disc(8,8,4,Colors.Transparent);
                for(int i=0;i<6;i++) Fill(12+i,12+i,2,2); break;
            default: Outline(3,3,14,14); break;
        }
        pixels.Resize(size, size, Image.Interpolation.Nearest);
        return HudTextures[key] = ImageTexture.CreateFromImage(pixels);
    }
}
