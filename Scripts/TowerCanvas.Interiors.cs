using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    public Texture2D HandDrawnRoom(FacilityDefinition definition) => Art("room-" + definition.Id,
        definition.Width * Bay - 3, definition.Height * Story - 8, p => PaintInterior(p, definition));

    private void DrawRoom(RoomInstance room, FacilityDefinition definition)
    {
        if (room.LobbyHeight.HasValue)
        {
            DrawLobby(room);
            return;
        }
        int x = room.X * Bay + 2, y = -(room.Floor + definition.Height) * Story + 3;
        int w = definition.Width * Bay - 3, h = definition.Height * Story - 8;
        var frame = new Rect2(x, y, w, h);
        if (!DrawIllustratedInterior(room, frame))
            DrawTexture(HandDrawnRoom(definition), frame.Position);
        DrawRect(new Rect2(x, y, w, 2), new Color("12171b90"));
        DrawRect(new Rect2(x + w - 1, y + 1, 1, h - 1), C("17191b"));
        DrawRect(new Rect2(x, y + h - 2, w, 2), new Color("231f1aa6"));
        bool lounge = definition.Id == "cafe" && room.Floor >= 5 && room.Floor == OwnerGame.World.Floors.Max()
            && !OwnerGame.World.Rooms.Any(r => r.Floor == room.Floor && r.DefinitionId == "cafe" && r.X < room.X);
        if (lounge)
        {
            Rect(x + 7, y + 4, 79, 16, "242529"); Rect(x + 7, y + 19, 79, 1, "b69c67");
            Caption(new Vector2(x + 10, y + 16), "SKY LOUNGE", 12, C("ffe3a2"));
        }
        else if (Zoom > 1.35f || OwnerGame.SelectedId == room.Id)
        {
            string name = definition.Id switch
            {
                "studio" => "Studio", "hotel-room" => "Hotel", "security-room" => "Security",
                "service-room" => "Depot", "public-restroom" => "WC", "utility-room" => "Utilities",
                "lobby" => "Lobby", "cafe" => "Café", "event-hall" => "Event hall",
                "atrium" => "Atrium", "condo" => "Condo", "subway" => "Subway", "dock" => "Dock",
                _ => definition.Name
            };
            int font = 10;
            float labelWidth = Math.Min(w - 6, 8 + OwnerGame.Theme.DefaultFont.GetStringSize(name, fontSize: font).X);
            DrawRect(new Rect2(x + 2, y + 1, labelWidth, 12), new Color(C("263c3a"), .92f));
            Caption(new Vector2(x + 5, y + 11), name, font, C("f2ead4"), w - 10);
        }
        if (OwnerGame.SelectedId == room.Id)
            DrawRect(new Rect2(x - 1, y - 1, w + 2, h + 2), C(OwnerGame.Managing ? "5be4ff" : "ffcd77"), false, OwnerGame.Managing ? 3 / Zoom : 2);
    }

    private static void Wallpaper(PixelArt p, string wall, string floor, bool windows = true)
    {
        int w = p.Width, h = p.Height;
        p.R(0, 0, w, h, wall);
        p.R(0, 0, w, 3, "696e60");
        if (windows)
            for (int x = 7; x < w - 20; x += 32) Window(p, x, 12, 24, Math.Min(25, h - 24));
        p.R(0, h - 9, w, 2, "817866"); p.R(0, h - 7, w, 7, floor);
        for (int x = 3; x < w; x += 16) p.R(x, h - 3, 1, 2, "938773");
    }

    private static void Window(PixelArt p, int x, int y, int w, int h)
    {
        p.R(x, y, w, h, "586e6b"); p.R(x + 1, y + 1, w - 2, h - 3, "a9c1b4");
        p.R(x + 2, y + 2, w / 3, h - 5, "c4d2bb"); p.R(x + w / 2, y, 1, h - 1, "7a8f80");
        p.R(x, y + h - 2, w, 2, "dbd1b3");
    }

    private static void Plant(PixelArt p, int x, int bottom, int scale = 1)
    {
        p.R(x - 3 * scale, bottom - 6 * scale, 7 * scale, 6 * scale, "b88868");
        p.R(x - 4 * scale, bottom - 7 * scale, 9 * scale, 2 * scale, "d2a27b");
        p.R(x, bottom - 15 * scale, scale, 9 * scale, "577866");
        p.Oval(x - 3 * scale, bottom - 13 * scale, 3 * scale, 3 * scale, "698e70");
        p.Oval(x + 3 * scale, bottom - 16 * scale, 3 * scale, 4 * scale, "81a17a");
        p.Oval(x, bottom - 19 * scale, 2 * scale, 4 * scale, "76986c");
    }

    private static void Pendant(PixelArt p, int x, int y, int length)
    {
        p.R(x, y, 1, length, "6d6758"); p.R(x - 3, y + length, 7, 2, "ad8256");
        p.R(x - 5, y + length + 2, 11, 2, "d3a66f"); p.R(x - 4, y + length + 4, 9, 1, "fff2c0");
    }

    private static void Desk(PixelArt p, int x, int b, int width, bool chair = true)
    {
        p.R(x, b - 14, width, 3, "d8ae7e"); p.R(x + 1, b - 11, width - 2, 2, "927458");
        p.R(x + 2, b - 10, 2, 10, "625e54"); p.R(x + width - 4, b - 10, 2, 10, "625e54");
        p.R(x + 5, b - 26, 13, 9, "354d4f"); p.R(x + 6, b - 25, 11, 6, "83aeb0");
        p.R(x + 7, b - 24, 6, 1, "bfcec0"); p.R(x + 10, b - 17, 3, 3, "536363");
        if (chair)
        {
            p.R(x + width - 11, b - 15, 7, 8, "456b6e"); p.R(x + width - 13, b - 7, 9, 3, "507e7f");
            p.R(x + width - 9, b - 4, 2, 4, "4c5653"); p.R(x + width - 12, b - 1, 8, 1, "4c5653");
        }
    }

    private static void Sofa(PixelArt p, int x, int b, int w, string back, string seat)
    {
        p.R(x + 2, b - 17, w - 4, 10, back); p.R(x + 3, b - 16, w / 2 - 4, 6, seat);
        p.R(x, b - 12, 4, 9, back); p.R(x + w - 4, b - 12, 4, 9, back);
        p.R(x + 4, b - 9, w - 8, 4, seat); p.R(x + 3, b - 5, w - 6, 3, back);
        p.R(x + 4, b - 2, 2, 2, "6b6255"); p.R(x + w - 6, b - 2, 2, 2, "6b6255");
    }

    private static void Bed(PixelArt p, int x, int b, int w, string quilt, string fold)
    {
        p.R(x, b - 23, 3, 23, "805f4d"); p.R(x + 3, b - 15, w, 10, "f3e5c4");
        p.R(x + 4, b - 18, 9, 4, "fff2d6"); p.R(x + 13, b - 16, w - 10, 10, quilt);
        p.R(x + 15, b - 16, 5, 10, fold); p.R(x + 3, b - 6, w, 3, "ad8767");
        p.R(x + 4, b - 3, 2, 3, "715f50"); p.R(x + w, b - 3, 2, 3, "715f50");
    }

    private static void ArtPrint(PixelArt p, int x, int y, int w = 15, int h = 16)
    {
        p.R(x, y, w, h, "886b56"); p.R(x + 1, y + 1, w - 2, h - 2, "f4e3bf");
        p.R(x + 3, y + 3, w - 6, h - 6, "a9b5a0");
        p.Oval(x + w / 2 + 1, y + h / 2 - 2, 2, 2, "d6a168");
        for (int i = 3; i < w - 3; i++)
            p.R(x + i, y + h - 4 - (i * 3 / w), 1, (i * 3 / w) + 1, "6f9184");
    }

    private static void PaintInterior(PixelArt p, FacilityDefinition definition)
    {
        int w = p.Width, h = p.Height, b = h - 3;
        switch (definition.Id)
        {
            case "lobby":
                Wallpaper(p, "d9bb8c", "bead91", false);
                for (int x = 9; x < w - 30; x += 24)
                    Window(p, x, 9, 21, 33);
                p.R(8, b - 17, 45, 17, "a17e59");
                for (int x = 10; x < 51; x += 4) p.R(x, b - 15, 1, 13, "c69d70");
                p.R(6, b - 19, 49, 3, "efe1bb"); p.R(18, b - 27, 11, 7, "435b59");
                p.R(20, b - 26, 7, 4, "87a4a0"); p.R(23, b - 20, 2, 2, "435b59");
                Sofa(p, w - 59, b, 27, "6b8876", "94a98c"); Plant(p, w - 17, b);
                Pendant(p, 63, 2, 12); Pendant(p, 75, 2, 9);
                break;
            case "office":
                Wallpaper(p, "b3c5b5", "a49d88");
                for (int x = 5; x < w - 30; x += 32) Desk(p, x, b, 29);
                p.R(w - 14, b - 23, 11, 22, "828f83");
                for (int i = 0; i < 3; i++) p.R(w - 11, b - 20 + i * 7, 5, 1, "bfc1a6");
                p.R(44, 5, 28, 2, "e6e2b9"); p.R(45, 7, 26, 1, "fff1be");
                break;
            case "studio":
            case "hotel-room":
            case "condo":
                bool hotel = definition.Id == "hotel-room";
                bool condo = definition.Id == "condo";
                Wallpaper(p, hotel ? "c3aba0" : condo ? "cfb99f" : "c4b5a4", "b19a7b", false);
                Window(p, 8, 10, 29, 22);
                p.R(6, 8, 4, 26, hotel ? "998388" : "a48c7e"); p.R(36, 8, 4, 26, hotel ? "998388" : "a48c7e");
                Bed(p, 5, b, hotel ? 34 : 33, hotel ? "9e94a8" : "829d8b", hotel ? "bdb1be" : "a5bba0");
                if (condo) Sofa(p, 49, b, 29, "af887e", "cc9d89");
                int tableX = hotel ? w - 19 : w - 24;
                ArtPrint(p, tableX - 2, 13, 14, 14); p.R(tableX, b - 12, 17, 11, "a48165");
                p.R(tableX - 1, b - 13, 19, 2, "e4c59b"); p.R(tableX + 7, b - 20, 2, 7, "8c785f");
                p.R(tableX + 4, b - 24, 8, 5, "f2d394"); p.R(tableX + 3, b - 20, 10, 1, "fff0bc");
                if (!hotel && !condo) Plant(p, 53, b);
                break;
            case "cafe":
                Wallpaper(p, "d6af87", "b19777", false);
                p.R(3, 16, w - 6, 2, "b78e70");
                p.R(6, 12, 23, 17, "b2916c"); p.R(8, 14, 19, 13, "50645b");
                for (int i = 0; i < 3; i++) p.R(10, 16 + i * 3, 11 - i, 1, "d7d2ab");
                p.R(5, b - 15, 31, 15, "98735b"); p.R(3, b - 17, 35, 3, "e0c596");
                p.R(11, b - 24, 13, 7, "7c8580"); p.R(12, b - 24, 10, 2, "c9cfb8");
                p.R(15, b - 21, 6, 4, "4e625c"); p.R(28, b - 21, 4, 4, "ede3c1");
                Window(p, 41, 12, 19, 22); Window(p, 65, 12, 20, 22);
                for (int x = 44; x < w - 17; x += 25)
                {
                    Pendant(p, x + 7, 2, 9); p.R(x, b - 13, 17, 3, "e2bc8c"); p.R(x + 8, b - 10, 2, 10, "84745a");
                    p.R(x - 3, b - 11, 3, 10, "a16c57"); p.R(x + 18, b - 11, 3, 10, "a16c57");
                    p.R(x + 6, b - 16, 3, 3, "f2e5bf");
                }
                break;
            case "shop":
                Wallpaper(p, "b2b69a", "a99c81", false);
                for (int xx = 5; xx < w - 32; xx += 23)
                {
                    p.R(xx, b - 30, 21, 30, "8a8167");
                    for (int row = 0; row < 3; row++)
                    {
                        int yy = b - 28 + row * 9;
                        for (int item = 0; item < 3; item++)
                        {
                            string color = ((row + item) % 3) switch { 0 => "c48162", 1 => "cfb470", _ => "87a59a" };
                            p.R(xx + 2 + item * 6, yy + (item % 2), 4, 6, color);
                            p.R(xx + 3 + item * 6, yy + 3, 3, 1, "dfcfaa");
                        }
                        p.R(xx, yy + 7, 21, 2, "cab797");
                    }
                }
                Desk(p, w - 29, b, 25, false);
                break;
            case "service-room":
            case "utility-room":
                bool utility = definition.Id == "utility-room";
                Wallpaper(p, utility ? "879b95" : "a2b3a5", "899489", false);
                p.R(2, 12, w - 4, 2, "d2bd8e"); p.R(5, 14, 2, 18, "bcab82");
                for (int xx = 10; xx < w - 18; xx += 22)
                {
                    p.R(xx, b - 29, 19, 29, "738a84"); p.R(xx + 1, b - 28, 16, 26, "aeb7a6");
                    if (utility)
                    {
                        p.R(xx + 3, b - 25, 12, 7, "4f6664"); p.R(xx + 5, b - 23, 3, 2, "e7c37f");
                        p.R(xx + 10, b - 23, 3, 2, "a9ce9d");
                        for (int i = 0; i < 4; i++) p.R(xx + 4, b - 14 + i * 3, 10, 1, "718881");
                    }
                    else
                    {
                        p.Oval(xx + 9, b - 12, 6, 7, "758881"); p.Oval(xx + 9, b - 12, 4, 5, "507077");
                        p.R(xx + 3, b - 24, 3, 2, "e3d3a9"); p.R(xx + 7, b - 24, 7, 2, "728e87");
                    }
                }
                break;
            case "public-restroom":
                Wallpaper(p, "bac5ae", "939c8b", false);
                for (int x = 0; x < w; x += 7) p.R(x, 15, 1, 29, "d3d6c1");
                for (int y = 16; y < 44; y += 7) p.R(0, y, w, 1, "d3d6c1");
                p.R(5, 16, 15, 31, "739992"); p.R(7, 18, 11, 26, "8eaba0"); p.R(15, 31, 2, 1, "eee1bc");
                p.R(25, 16, 12, 12, "7b978f"); p.R(26, 17, 10, 10, "b6c8bc");
                p.R(24, 34, 15, 4, "f3e6ca"); p.R(27, 38, 9, 4, "d2d2b9"); p.R(31, 42, 2, 6, "939c8b");
                break;
            case "atrium":
                Wallpaper(p, "b0c1a8", "afa58c", false);
                for (int x = 5; x < w - 25; x += 27) Window(p, x, 8, 26, h - 30);
                p.R(0, h - 28, w, 3, "8d9f88"); Plant(p, 22, b, 3); Plant(p, w - 20, b, 2);
                Sofa(p, w / 2 - 17, b, 35, "81907c", "a2a989"); Pendant(p, w / 2, 1, 23);
                break;
            case "cinema":
                Wallpaper(p, "6b666c", "726a66", false);
                p.R(8, 12, 49, 27, "4c5556"); p.R(10, 14, 45, 22, "b9c9b9"); p.R(12, 29, 41, 6, "8da9a7");
                p.Oval(32, 21, 4, 4, "eddbad");
                for (int x = 65; x < w - 12; x += 19)
                {
                    p.R(x, b - 14, 12, 13, "9e6d6c"); p.R(x + 1, b - 14, 10, 3, "bd8a7c");
                    p.R(x - 3, b - 6, 13, 3, "bd8a7c"); p.R(x + 4, b - 3, 2, 3, "534e4e");
                }
                break;
            case "event-hall":
                Wallpaper(p, "baa78c", "b19778", false);
                p.R(6, 13, 54, 29, "7c6f61"); p.R(6, 12, 54, 3, "b08366");
                p.R(5, 15, 6, 29, "a07562"); p.R(54, 15, 6, 29, "a07562");
                p.R(4, b - 6, 58, 6, "93765d"); p.R(20, b - 21, 13, 15, "ba9570");
                for (int x = 78; x < w - 17; x += 31) { Pendant(p, x, 1, 8); Sofa(p, x - 5, b, 26, "879283", "a1aa94"); }
                break;
            case "security-room":
                Wallpaper(p, "9caaa2", "91998a", false);
                for (int x = 8; x < w - 15; x += 18)
                {
                    p.R(x, 15, 15, 12, "435d60"); p.R(x + 1, 16, 13, 9, "81a4a4");
                    p.R(x + 4, 21, 5, 2, "b6c8b2"); p.R(x + 8, 20, 3, 2, "acc0ad");
                }
                Desk(p, 11, b, 34); p.R(w - 14, b - 22, 10, 22, "778b80");
                break;
            case "billboard":
                Wallpaper(p, "859b95", "8ba092", false);
                p.R(7, 9, w - 14, 31, "6d7468"); p.R(9, 11, w - 18, 27, "daa476");
                p.Oval(23, 22, 7, 7, "f3db9f"); p.R(35, 17, 20, 3, "f7e5bb"); p.R(35, 23, 16, 2, "f4d8a6");
                p.R(15, 40, 3, b - 40, "596e66"); p.R(w - 18, 40, 3, b - 40, "596e66");
                break;
            case "parking":
                Wallpaper(p, "8c9d97", "89938a", false);
                for (int x = 7; x < w - 33; x += 46)
                {
                    p.R(x + 4, 12, 24, 2, "e9dab1"); p.R(x, b - 12, 34, 9, x % 2 == 0 ? "ab796b" : "6a8790");
                    p.R(x + 7, b - 18, 19, 7, "698589"); p.R(x + 9, b - 17, 7, 5, "b0beb0");
                    p.R(x + 18, b - 17, 6, 5, "b0beb0"); p.Oval(x + 6, b - 4, 3, 3, "455358");
                    p.Oval(x + 27, b - 4, 3, 3, "455358"); p.R(x + 31, b - 10, 3, 2, "efdbad");
                }
                break;
            case "subway":
                Wallpaper(p, "97a9a0", "949e8d", false);
                p.R(0, 15, w, 3, "bda76c"); p.R(0, b - 5, w, 5, "797f73");
                for (int x = 9; x < w - 22; x += 31)
                { p.R(x, 21, 20, 13, "68888a"); p.R(x + 2, 23, 16, 9, "c2cbb1"); Sofa(p, x, b, 20, "688580", "91a797"); }
                break;
            case "dock":
                Wallpaper(p, "a8c0b5", "a89578", false);
                p.R(2, 24, w - 4, 20, "81a69e"); p.R(5, 29, w - 10, 2, "a8c4ac");
                for (int x = 12; x < w - 12; x += 31)
                { p.R(x, b - 20, 3, 17, "8f8067"); p.R(x - 1, b - 22, 5, 3, "d1b994"); p.R(x, b - 12, 31, 2, "c2b591"); }
                break;
            default:
                Wallpaper(p, "b6bba4", "a99f83"); Plant(p, w / 2, b);
                break;
        }
        p.R(0, 0, 2, h, "8b8b76"); p.R(w - 2, 0, 2, h, "9a9680");
        p.R(1, h - 1, w - 2, 1, "e2cfa9");
    }
}
