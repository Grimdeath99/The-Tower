using VerticalDistrict.Core;
using Godot;

namespace VerticalDistrict.Game;

/// <summary>Original two-tone architectural pictograms. Each texture is shared across the HUD.</summary>
internal static class DistrictIcons
{
    private static readonly Dictionary<string, Texture2D> Cache = new();

    public static Texture2D For(string id)
    {
        if (Cache.TryGetValue(id, out var cached)) return cached;
        if (TowerCanvas.DiningIcon(id) is { } dining) return Cache[id] = dining;
        var image = Image.CreateEmpty(32, 32, false, Image.Format.Rgba8);
        image.Fill(Colors.Transparent);
        var ink = new Color("b4d7d1");
        var fill = new Color("42646c");
        var warm = new Color("f5c27e");
        void Block(int x, int y, int w, int h, Color tone) => image.FillRect(new Rect2I(x, y, w, h), tone);
        void Frame(int x, int y, int w, int h)
        {
            Block(x,y,w,h,ink);
            Block(x+1,y+1,w-2,h-2,fill);
        }
        void Windows(int x, int y, int columns, int rows)
        {
            for (var c=0; c<columns; c++)
                for (var r=0; r<rows; r++)
                    Block(x+c*4,y+r*5,2,3,(c+r)%3 == 0 ? warm : ink);
        }
        switch (id)
        {
            case "district":
                Block(2,17,7,12,ink); Block(11,10,7,19,ink); Block(20,3,9,26,warm);
                for (int y=7; y<26; y+=4) Block(22,y,5,1,fill);
                Block(1,30,29,1,ink); break;
            case "office":
                Frame(5,7,22,18); Block(3,25,26,2,ink); Windows(8,10,5,3); break;
            case "home": case "studio": case "condo":
                for (var row=0;row<8;row++) Block(15-row*1,5+row,2+row*2,1,warm);
                Frame(7,13,18,14); Block(14,18,5,9,ink); Block(9,16,3,4,warm); break;
            case "cafe":
                Frame(5,13,17,10); Frame(21,14,5,6); Block(7,23,13,2,ink); Block(3,26,25,1,ink);
                Block(10,6,2,4,warm); Block(16,4,2,6,warm); break;
            case "shop":
                Frame(6,12,20,14); Block(4,8,24,6,ink);
                for (var x=6;x<26;x+=6) Block(x,8,3,6,warm);
                Block(9,17,7,5,ink); Block(18,16,5,10,fill); break;
            case "hotel-room" or HotelRoomTypes.Double or HotelRoomTypes.Twin:
                Frame(3,17,25,6); Block(3,12,2,15,ink); Block(26,21,2,6,ink);
                Block(7,13,5,3,warm); Block(14,13,12,4,ink); break;
            case "lobby": case "atrium":
                Block(4,7,24,2,warm); Block(3,10,26,2,ink); Block(4,25,24,2,ink);
                foreach (var x in new[]{6, 14, 23}) Block(x,13,2,11,ink); break;
            case "service-room": case "utility-room": case "security-room": case "public-restroom":
                Frame(5,7,22,19); Block(8,11,16,2,ink); Block(8,16,9,2,ink); Block(8,20,11,2,ink);
                Block(22,16,2,6,warm); break;
            default:
                Frame(4,10,24,15); Block(7,7,18,2,warm); Windows(8,14,4,2); break;
        }
        return Cache[id] = ImageTexture.CreateFromImage(image);
    }
}
