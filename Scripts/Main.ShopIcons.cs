using Godot;

namespace VerticalDistrict.Game;

public partial class Main
{
    // Each merchandise mark is drawn once. The guide, catalogue and inspector
    // share the same texture even when the corresponding business is closed.
    private readonly Dictionary<string, Texture2D> _shopIcons = new();

    private TextureRect ShopMark(string id, int size) => new()
    {
        Name = "Merchandise", Texture = ShopIcon(id), CustomMinimumSize = new(size, size),
        MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter,
        TextureFilter = TextureFilterEnum.Nearest, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
    };

    private Texture2D ShopIcon(string id)
    {
        if (_shopIcons.TryGetValue(id, out var cached)) return cached;
        using var p = new TowerCanvas.PixelArt(32,32);
        const string white="e1f4ff", gold="f7c275", sky="71cfff", green="82e0aa", pink="ff90aa",
            shadow="263956", red="db596c", blue="4681c9", lilac="c0a3ff";
        void B(int x, int y, int w, int h, string c) => p.R(2*x,2*y,2*w,2*h,c);
        void Disk(int x, int y, int r, string c) => p.Oval(2*x,2*y,2*r,2*r,c);
        void Boxed(int x, int y, int w, int h, string c)
        {
            B(x,y,w,h,c);
            B(x+1,y+1,w-2,h-2,shadow);
        }
        void Bottle(int x,int y,string c)
        {
            B(x+1,y,2,2,white);
            B(x,y+2,4,12-y,c);
            B(x,y+4,4,2,white);
            B(x+1,y+2,1,2,white);
        }
        switch (id)
        {
            case "shop":
                Boxed(3,5,10,9,white); B(5,9,3,3,sky); B(9,9,2,5,blue);
                B(2,3,12,4,white);
                for(int i=2;i<14;i+=4) B(i,3,2,4,red);
                break;
            case "supermarket":
                B(1,2,3,2,white); B(3,4,1,6,white); Boxed(4,5,10,6,sky);
                B(5,4,3,5,green); B(9,3,2,6,gold); B(11,6,2,3,pink);
                Disk(5,13,1,white); Disk(12,13,1,white); break;
            case "household-essentials":
                Bottle(3,2,green); Boxed(8,7,6,7,white); B(9,8,4,1,sky); B(9,10,3,3,white); break;
            case "discount-variety":
                B(2,4,11,9,red); B(3,3,9,11,red); B(13,5,1,7,pink);
                Disk(5,6,1,white); Disk(10,11,1,white);
                for (int i=0;i<6;i++) B(5+i,11-i,1,1,gold);
                break;
            case "bakery-shop":
                B(2,6,12,6,gold); B(3,5,10,8,gold); B(5,4,6,1,white);
                for(int i=4;i<13;i+=3) { B(i,5,1,2,white); B(i-1,7,1,1,white); }
                B(3,11,10,2,"c97446"); break;
            case "clothing-store": case "childrens-clothing": case "designer-fashion":
                bool small = id=="childrens-clothing", designer = id=="designer-fashion";
                int y = small ? 5 : 3;
                string fabric = small ? gold : designer ? lilac : sky;
                B(4,y,8,13-y,fabric); B(2,y+1,12,3,fabric); B(6,y,4,1,shadow); B(7,y+1,2,1,shadow);
                if (designer) { B(7,5,2,8,shadow); B(4,9,8,1,gold); B(10,5,1,2,white); }
                else if (small) { B(4,9,8,2,pink); B(4,12,8,1,white); }
                else { B(4,12,8,1,blue); B(9,6,2,2,white); }
                break;
            case "shoe-store":
                B(2,5,3,6,pink); B(5,6,3,5,red); B(8,7,2,4,pink);
                B(10,8,2,3,red); B(12,9,2,2,pink); B(2,11,12,2,white); B(4,9,5,1,white); break;
            case "bags-luggage":
                Boxed(5,1,6,5,white); B(3,4,10,9,gold); B(4,5,1,7,white); B(9,4,2,9,red);
                B(4,13,2,2,sky); B(10,13,2,2,sky); break;
            case "cosmetics":
                Disk(6,7,4,pink); Disk(6,7,3,white); B(5,10,2,4,pink); B(10,8,4,6,lilac);
                B(11,4,2,4,red); B(12,3,1,2,pink); B(10,8,4,1,gold); break;
            case "bath-body":
                Bottle(2,3,lilac); Bottle(7,6,pink); Disk(12,4,2,sky); Disk(12,4,1,white); break;
            case "home-textiles":
                for (int i=0;i<3;i++)
                {
                    B(2,4+i*3,12,3,i==0?pink:i==1?sky:lilac);
                    B(4,4+i*3,2,3,white); B(2,6+i*3,12,1,blue);
                }
                break;
            case "kitchenware":
                B(6,3,4,2,gold); B(3,5,10,1,white); B(1,8,14,2,gold); B(3,7,10,6,sky);
                B(4,7,2,5,white); B(4,12,8,1,blue); break;
            case "furniture-showroom":
                B(3,4,10,7,green); B(7,4,1,4,shadow); B(1,7,3,5,sky); B(12,7,3,5,sky);
                B(4,8,8,1,white); B(3,10,10,2,blue); B(2,12,2,2,gold); B(12,12,2,2,gold); break;
            case "plant-shop": case "florist":
                B(7,4,1,7,green); B(3,5,4,3,green); B(8,4,4,3,"51b788");
                if(id=="florist")
                {
                    Disk(5,6,2,pink); Disk(8,4,2,red); Disk(11,6,2,gold);
                    B(5,8,6,3,white); B(6,11,4,3,pink);
                }
                else { B(6,2,2,4,green); B(4,9,8,2,gold); B(5,11,6,3,"ce744d"); }
                break;
            case "bookshop":
                B(1,3,6,10,white); B(8,3,6,10,white); B(7,4,1,10,sky); B(10,3,2,5,red);
                B(1,12,6,1,blue); B(8,12,6,1,blue);
                for(int v=5;v<11;v+=2) B(2,v,4,1,sky);
                break;
            case "stationery":
                B(3,3,8,11,sky); B(4,4,6,9,white); B(5,6,4,1,blue); B(5,8,4,1,blue);
                B(12,2,2,10,gold); B(12,2,2,2,pink); B(12,12,1,2,white); break;
            case "art-craft":
                Disk(8,8,6,gold); Disk(11,12,3,shadow); Disk(4,8,1,red); Disk(6,5,1,blue);
                Disk(10,5,1,green); Disk(8,10,1,white); break;
            case "toy-shop":
                Disk(4,5,2,gold); Disk(12,5,2,gold); Disk(8,8,5,gold);
                B(6,7,1,1,shadow); B(9,7,1,1,shadow); B(6,9,4,2,white); B(7,9,2,1,shadow);
                B(5,12,6,2,pink); break;
            case "electronics":
                Boxed(1,3,14,9,sky); B(7,11,2,2,white); B(4,13,8,1,white);
                B(3,5,4,1,white); B(3,7,2,1,blue); B(10,4,3,7,blue); break;
            case "mobile-accessories":
                Boxed(4,1,8,14,white); B(5,3,6,9,blue); B(6,4,4,4,sky); B(7,13,2,1,sky); break;
            case "video-games":
                B(2,5,12,6,lilac); B(1,7,3,6,lilac); B(12,7,3,6,lilac);
                B(3,7,3,1,shadow); B(4,6,1,3,shadow); B(10,8,1,1,red); B(12,6,1,1,green); break;
            case "sporting-goods":
                Disk(8,8,6,gold); B(2,8,12,1,shadow); B(8,2,1,12,shadow);
                for(int i=-4;i<=4;i++) { B(5-i*i/8,8+i,1,1,shadow); B(11+i*i/8,8+i,1,1,shadow); }
                break;
            case "computer-store":
                Boxed(3,3,10,8,sky); B(1,11,14,2,white); B(5,5,2,1,green); B(6,6,2,1,green);
                B(5,7,2,1,green); B(8,8,3,1,white); break;
            case "souvenir-shop":
                B(1,3,14,10,white); B(2,4,12,8,sky); B(2,9,12,3,blue);
                B(4,6,2,5,shadow); B(7,5,1,5,shadow); B(9,7,2,3,shadow); Disk(12,6,1,gold); break;
            case "pet-supplies":
                Disk(8,10,4,gold); Disk(3,7,2,white); Disk(6,4,2,white); Disk(10,4,2,white); Disk(13,7,2,white); break;
            case "music-records":
                Disk(8,8,6,lilac); Disk(8,8,5,shadow); Disk(8,8,2,pink); B(8,8,1,1,white);
                B(4,6,1,3,blue); B(11,7,1,3,blue); break;
            case "jewelry-store":
                B(3,4,10,3,sky); B(2,6,12,1,white);
                for(int i=0;i<5;i++) { B(3+i,7+i,10-2*i,1,blue); B(6+i/2,7+i,4-i/2,1,sky); }
                B(5,3,6,1,white); B(7,3,2,3,white); break;
            case "watch-boutique":
                B(6,1,4,14,gold); Disk(8,8,5,gold); Disk(8,8,4,shadow); B(8,5,1,4,white); B(8,8,3,1,white); break;
            case "gourmet-gifts":
                B(3,6,10,8,red); Boxed(4,2,4,4,gold); Boxed(8,2,4,4,gold);
                B(2,5,12,3,pink); B(7,5,2,9,gold); break;
            default: return DistrictIcons.For("shop");
        }
        return _shopIcons[id] = p.Finish();
    }
}
