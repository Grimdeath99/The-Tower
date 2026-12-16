using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

// Keep the station on the canvas pixel grid. The three deck pitches match the
// tower exactly, so the stairs, passengers and platforms never drift apart.
internal static partial class SubwayArt
{
    internal const int Width = 24 * 27 - 3, Height = 3 * 64 - 8;
    private const int CompactWidth = 8 * 27 - 3, CompactHeight = 64 - 8;
    private static readonly Dictionary<(string City, string Layer), Texture2D> Layers = [];
    private sealed record Station(string Name, string Route, string Code, string Line, string Trim,
        string Wall, string Floor, string Pillar, string Seat, string Shop, string Bound);
    private static readonly Dictionary<string, Station> Network = new()
    {
        ["tokyo"] = new("GINZA", "Ginza Line", "G09", "ff9018", "2566a7", "ebeee7", "c4c6c5", "cabe91", "fa89ab", "KIOSK", "ASAKUSA"),
        ["osaka"] = new("UMEDA", "Midosuji Line", "M16", "e62645", "9e2948", "fff0ce", "c6ad9e", "e8d1b3", "d75248", "UMEDA MART", "NAMBA"),
        ["seoul"] = new("GANGNAM", "Line 2", "222", "10aa69", "147266", "d5ece6", "a6bcc0", "dbebe3", "7c9fa7", "K MART", "JAMSIL"),
        ["dubai"] = new("BURJUMAN", "Red Line", "R19", "ee3247", "18accb", "89c7de", "cde7e8", "f9ce79", "56c6d9", "OASIS", "EXPO"),
        ["new-york"] = new("42 ST", "A train", "A", "2362cc", "304d81", "e7e1ca", "938d89", "39605e", "b77842", "NEWS STAND", "UPTOWN"),
        ["shanghai"] = new("LUJIAZUI", "Line 2", "2", "88c733", "3e9257", "e5f3f5", "bfccd3", "8ba6b8", "bfd1cc", "MART", "PUDONG"),
        ["hong-kong"] = new("CENTRAL", "Tsuen Wan Line", "TW", "ff3244", "811836", "bc2335", "a9b5b4", "df2540", "b2b4c1", "DAILY", "TSUEN WAN"),
        ["beijing"] = new("TIANANMEN EAST", "Line 1", "1", "be292b", "a32b2e", "f7e3bd", "bfae96", "cf3834", "db8b44", "BOOKS", "XIDAN"),
        ["san-francisco"] = new("POWELL ST", "BART Yellow Line", "Y", "ffd148", "1576b4", "c0bdb4", "a69881", "adaea3", "ed813a", "MARKET", "ANTIOCH"),
        ["chicago"] = new("WASHINGTON", "Blue Line", "BL", "189ee7", "225b87", "e1e9ed", "9fa7ae", "365179", "70adc6", "LOOP NEWS", "O HARE")
    };

    internal static string LineColor(string locationId) => Network.TryGetValue(locationId, out var s) ? s.Line : "8cdbff";
    internal static string LineName(string locationId) => Network.TryGetValue(locationId, out var s) ? s.Route : "Subway";
    internal static bool HasStation(string locationId) => Network.ContainsKey(locationId);
    internal static Texture2D Preview(string locationId) => Layer(locationId, "station");
    internal static Texture2D Compact(string locationId) => Layer(locationId, "compact");
    internal static Texture2D Platform(string locationId) => Layer(locationId, "platform");
    internal static Texture2D Handrails(string locationId) => Layer(locationId, "rails");

    private static Texture2D Layer(string city, string layer)
    {
        if (!Network.ContainsKey(city)) city = "tokyo"; // Detached catalogue artwork
        if (Layers.TryGetValue((city,layer),out var saved)) return saved;
        bool small = layer == "compact";
        using var px = new TowerCanvas.PixelArt(small ? CompactWidth : Width, small ? CompactHeight : Height);
        var painter = new StationPainter(px,city,Network[city]);
        if (small) painter.OldConcourse();
        else if (layer == "rails") painter.Rails();
        else
        {
            if (layer == "station") painter.Halls();
            painter.Edge();
            if (layer == "station") painter.Rails();
        }
        return Layers[(city,layer)] = px.Finish();
    }

    private sealed partial class StationPainter(TowerCanvas.PixelArt p, string city, Station s)
    {
        private const string Black = "111626", Shade = "34394a", Smoke = "62677a", Steel = "8892a4",
            Silver = "b9c4cb", Glass = "74b3c2", Ice = "caf7fc", White = "fffff0", Lemon = "ffda36";
        private static string Dark(string hex, float amount=.3f) => new Color(hex).Darkened(amount).ToHtml(false);
        private static string Light(string hex, float amount=.3f) => new Color(hex).Lightened(amount).ToHtml(false);
        private void R(int x,int y,int w,int h,string c) => p.R(x,y,w,h,c);
        private void L(int x,int y,int u,int v,string c) => p.Line(x,y,u,v,c);
        private void Box(int x,int y,int w,int h,string fill,string border=Black)
        {
            R(x,y,w,h,border);
            R(x+1,y+1,w-2,h-2,fill);
        }
        private void Text(string text,int x,int y,string ink)
        {
            TowerCanvas.DecorLettering(p,text,x,y,ink);
            int left = x-(text.Length*4-1)/2;
            foreach(char c in text)
            {
                if(char.IsAsciiDigit(c))
                {
                    string bits = Digits[c-'0'];
                    for(int j=0;j<5;j++) for(int i=0;i<3;i++)
                        if ((bits[j] & (4>>i))!=0) R(left+i,y+j,1,1,ink);
                }
                left+=4;
            }
        }
        private static readonly string[] Digits = ["75557","26227","71747","71717","55711","74717","64757","71122","75757","75713"];

        internal void Halls()
        {
            // The train runs behind two shadowed tunnel reveals and the platform furniture.
            R(0,0,Width,Height,Black);
            for (int x=0;x<Width;x+=43)
            {
                R(x,121,42,45,"222636");
                R(x+2,130,38,28,"121628");
                R(x+4,131,32,1,"474553");
                R(x+4,150,32,3,"272938");
                R(x,125,5,39,"4e5060");
                R(x+1,125,1,39,"716b68");
                R(x-2,126,9,4,"5c5b61");
                R(x+8,137,6,9,"685639");
                R(x+9,138,4,6,"e2a04b");
            }
            R(0,155,Width,2,"555669");
            R(0,158,Width,1,"a6abb5");
            R(0,162,Width,2,"444766");
            Hall(0); Hall(64);

            for (int side=0;side<2;side++)
            {
                int start = side==0 ? 37 : 531;
                if(city is "new-york" or "chicago" or "san-francisco") Turnstiles(start,47,5);
                else Machines(start,47,4);
                Column(side==0 ? 20 : 624,0);
                Column(side==0 ? 125 : 519,0);
                Portal(side==0 ? 171 : 426);
            }
            Wayfinding(74,5,"EXIT",true);
            Wayfinding(568,5,"TICKETS",false);
            NameBoard(322,5);
            RouteMap(245,15,32,29);
            RouteMap(368,15,32,29);
            TicketBooth(292,49);
            TicketBooth(331,49);
            Emergency(19,111);
            if(city is "new-york" or "chicago" or "san-francisco") Machines(40,111,3);
            else Lockers(43,111);
            RouteMap(94,76,33,31);
            Kiosk(229,112);
            Vending(303,112,"f1ede0",0);
            Vending(326,112,city=="tokyo" ? "ec2437" : s.Trim,1);
            Vending(349,112,"1d74b9",2);
            Turnstiles(383,112,3);
            Wayfinding(401,69,"IN",false);
            Turnstiles(522,112,5);
            Wayfinding(556,69,"GATES",false);
            Column(617,64);
            Clock(82,77);
            Clock(596,77);
        }

        internal void Edge()
        {
            // The railcar is visible through this opening. Repaint the lip and
            // stairs in front of it, even when only the last carriage is in view.
            R(0,163,Width,18,s.Floor);
            R(0,163,Width,1,White);
            R(0,164,Width,1,Steel);
            for(int x=0;x<Width;x+=18) L(x,164,x-6,177,Dark(s.Floor,.17f));
            R(0,169,Width,1,Light(s.Floor));
            R(0,176,Width,1,Smoke);
            R(0,181,Width,3,Black);
            Tactile(0,177,Width);
            if(city is "shanghai" or "dubai" or "hong-kong" or "seoul") Screens();
            foreach(int x in new[]{24,181,463,620}) Column(x,124);
            Bench(211,175,5);
            Bench(374,175,5);
            Bench(116,175,3);
            Bench(494,175,3);
            NextTrain(322);
            for(int i=0;i<2;i++)
            {
                int x = i==0 ? 146 : 498;
                R(x-17,123,1,5,Smoke); R(x+17,123,1,5,Smoke);
                Box(x-23,127,47,10,Black,Silver);
                R(x-21,129,3,6,s.Line);
                Text(s.Bound,x+3,129,White);
            }
            for(int level=0;level<2;level++) for(int side=0;side<2;side++)
                StairFlight(side,level,false);
            R(0,0,2,Height,Black); R(Width-2,0,2,Height,Black);
        }

        internal void Rails()
        {
            for(int level=0;level<2;level++) for(int side=0;side<2;side++)
                StairFlight(side,level,true);
        }

        internal void OldConcourse()
        {
            Hall(0);
            Machines(5,47,2);
            NameBoard(107,8);
            Turnstiles(165,49,3);
            Bench(80,51,4);
            Column(45,0);
            Column(156,0);
        }
    }
}
