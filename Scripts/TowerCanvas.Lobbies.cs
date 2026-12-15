using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // Wide lobbies reuse fixed-size sections. Only the first has an entrance and desk.
    // This also bounds the inspector thumbnail and the largest generated GPU texture.
    private const int LobbySection = 12;
    internal Texture2D LobbyArtwork(RoomInstance room) =>
        LobbyArtwork(room, Math.Min(OwnerGame.World.RoomWidth(room), LobbySection), true);

    private Texture2D LobbyArtwork(RoomInstance room, int bays, bool entrance)
    {
        int height = OwnerGame.World.RoomHeight(room);
        var style = OwnerGame.Catalog.GetLobby(height).VisualId;
        bool furnished = OwnerGame.Session.PiecesFor(room.Id).Any();
        return Art($"entrance-{style}-{height}-{bays}-{entrance}-{furnished}", bays * Bay, height * Story - 6,
            p => PaintLobby(p, bays, style, entrance, furnished));
    }

    private void DrawLobby(RoomInstance room, RoomPresentation view)
    {
        var world = OwnerGame.World;
        int top = room.Floor + world.RoomHeight(room), y = -top * Story;
        int first = room.X, end = first + world.RoomWidth(room);
        int x = first * Bay, w = (end - first) * Bay;
        // A newly paid upper slab replaces only the corresponding stretch of parapet.
        if (top > 1)
        {
            var exposed = ConstructionWorld.SpanMask(Math.Max(first, _visibleFirst), Math.Min(end, _visibleEnd))
                & ~world.FloorMask(top);
            foreach (var (left, right) in ConstructionWorld.Runs(exposed))
            {
                int length = (right - left) * Bay;
                Rect(left * Bay, y - 6, length, 6, "1e2936");
                Rect(left * Bay, y - 6, length, 1, "e6dcc1");
                Rect(left * Bay, y - 5, length, 2, "70808a");
                Rect(left * Bay, y - 2, length, 1, "485159");
            }
        }
        int section = first + Math.Max(0, _visibleFirst - first) / LobbySection * LobbySection;
        for (; section < Math.Min(end, _visibleEnd); section += LobbySection)
        {
            var texture = LobbyArtwork(room, Math.Min(LobbySection, end - section), section == first);
            DrawTexture(texture, new Vector2(section * Bay, y), RoomLight(view));
            if (section == first) DrawRoomDetails(this, x, y, w, texture.GetHeight(), view);
        }
        DrawPieces(this, view, Vector2.Zero);
        if (OwnerGame.SelectedId == room.Id)
            DrawRect(new Rect2(x + 1, y + 1, w - 2, -room.Floor * Story - y - 8), C(OwnerGame.Managing ? "5be4ff" : "ffcd77"), false, OwnerGame.Managing ? 3 / Zoom : 2);
    }

    internal static void PaintLobby(PixelArt p, int bays, string style, bool entrance = true, bool furnished = false)
    {
        bool grand = style == "grand", compact = style == "compact";
        int w = p.Width, h = p.Height;
        int foot = h - 4, ceiling = compact ? 8 : grand ? 16 : 11;
        LobbyGlass(p, ceiling, grand);
        // Long spans are divided into structural bays, with no full-height end wall at a joint.
        int groups = (bays + 5) / 6;
        for (int i = 0; i < groups; i++)
        {
            int left = ((bays * i + groups - 1) / groups) * Bay;
            int right = ((bays * (i + 1) + groups - 1) / groups) * Bay;
            int width = right - left, middle = (left + right) / 2;
            if (i > 0) LobbyPier(p, left, foot, grand);
            if (compact)
            {
                for (int x = left + 13; x < right; x += Bay)
                {
                    p.Glow(x, 9, 12, 10, "ffc276");
                    p.R(x - 5, 6, 11, 4, "d69b58");
                    p.R(x - 4, 7, 9, 2, "fff6c2");
                    p.R(x - 2, 9, 5, 1, "ffe9ac");
                }
            }
            else
            {
                // A stepped cove and a cascade of brass lanterns give the great hall its crown.
                for (int step = 0; step < (grand ? 5 : 2); step++)
                {
                    int span = Math.Min(width / 3, 5 * (step + 1));
                    int y = ceiling + (grand ? 4 : 1) * 3 - step * 3;
                    foreach (int start in new[] { left, right - span })
                    {
                        p.R(start, y - 3, span, 4, "665045");
                        p.R(start, y, span, 1, "f3c079");
                    }
                }
                if (furnished) continue;
                int lights = Math.Min(grand ? 7 : 3, Math.Max(1, (width - 13) / 26 * 2 + 1));
                int pitch = Math.Min(grand ? 16 : 21, (width - 20) / lights);
                for (int k = -lights / 2; k <= lights / 2; k++)
                {
                    int x = middle + k * pitch;
                    int drop = grand ? 74 - Math.Abs(k) * 12 : 42 - Math.Abs(k) * 11;
                    LobbyLantern(p, x, drop, grand);
                }
            }
        }
        // Concealed strip lights and a dark beam tie the end piers together above the glass.
        p.R(0, 0, w, ceiling - 2, "20232e");
        p.R(0, 3, w, ceiling - 5, grand ? "90573d" : "735744");
        p.R(0, 3, w, 1, "d89056");
        for (int x = 3; x < w; x += 6)
            p.R(x, 4, 2, ceiling - 6, "4c3940");
        p.R(0, ceiling - 2, w, 1, "edab64");
        p.R(0, ceiling - 1, w, 1, "fff3b2");
        LobbyPier(p, 0, foot, grand);
        LobbyPier(p, w, foot, grand);

        // Door and reception are both single installations. Subsequent modules are seating
        // and trees. All furniture uses ground-relative coordinates, even in the tallest hall.
        int seating = 0;
        if (entrance)
        {
            LobbyDoor(p, Bay / 2, foot);
            if (bays == 1) return;
            int deskBay = bays >= 5 ? 2 : 1;
            int deskBays = bays >= 4 ? 2 : 1;
            if (deskBay == 2 && !furnished) LobbyTree(p, Bay + Bay / 2, foot, !compact);
            LobbyReception(p, deskBay * Bay + 4, foot, deskBays * Bay - 8);
            seating = deskBay + deskBays;
        }
        if (furnished) return;
        for (int n = seating; n < bays; n++)
        {
            int center = n * Bay + Bay / 2;
            if (n == bays - 1 || n % 4 == 2) LobbyTree(p, center, foot, !compact);
            else if (n % 4 == 0 && n > 4)
            {
                p.R(center - 4, foot - 1, 9, 1, "674339");
                p.R(center - 1, foot - 10, 3, 10, "674339");
                p.R(center - 8, foot - 10, 17, 2, "c17847");
                p.R(center - 8, foot - 10, 17, 1, "fff4c4");
                p.R(center, foot - 20, 1, 10, "805139");
                p.Glow(center, foot - 21, 12, 13, "ffc873");
                for (int i = 0; i < 3; i++)
                    p.R(center - 4 - i, foot - 25 + i * 2, 9 + i * 2, 2, "ffe9a0");
                p.R(center - 6, foot - 19, 13, 1, "bf7247");
            }
            else
            {
                p.R(center - 11, foot, 22, 1, "83584a");
                Sofa(p, center - 10, foot, 21, "22404b", grand ? "27838a" : "4b9290");
                p.R(center - 7, foot - 15, 5, 5, "ef995d");
                p.R(center - 7, foot - 15, 5, 1, "f9c785");
            }
        }
    }

    private static void LobbyGlass(PixelArt p, int ceiling, bool grand)
    {
        int w = p.Width, sill = p.Height - 10;
        // Bands of reflected sky, a distant city seen through the glass and long highlights.
        string[] sky = grand
            ? ["17273e","1d3552","23415e","284c68","305a71","396780","45788b","59889a","729ba5","8ab0b5","abc4b9","d5ceae","f5d9a6","ffcb89"]
            : ["344d68","41617d","4a7490","5d8ca5","749eb1","8fb3bf","b4cdcb","d7daca","f3dfb8","ffca8d"];
        for (int y = ceiling; y <= sill; y++)
        {
            int band = (y - ceiling) * sky.Length / (sill - ceiling + 1);
            p.R(0, y, w, 1, sky[band]);
            if (band != (y + 1 - ceiling) * sky.Length / (sill - ceiling + 1) && y < sill)
                for (int x = y % 2; x < w; x += 2)
                    p.R(x, y, 1, 1, sky[band + 1]);
        }
        var random = new Random(710);
        for (int x = 0; x < w;)
        {
            int width = random.Next(6, 13);
            int top = sill - random.Next(8, Math.Min(38, sill / 2));
            p.R(x, top, width, sill - top, "667d8a");
            p.R(x, top, 3, sill - top, "839397");
            p.R(x + 2, top - 2, 4, 2, "73848b");
            for (int y = top + 2; y < sill; y += 4)
                for (int i = 1; i < width - 2; i += 4)
                    p.R(x + i, y, 2, 2, random.Next(4) == 0 ? "f6d5aa" : "a8bac0");
            x += width + 1;
        }
        for (int y = ceiling + 2; y < sill; y++)
        {
            for (int x = -(y * 2 / 3) % 86; x < w; x += 86)
            {
                p.R(x, y, 2, 1, y < sill / 2 ? "7193a5" : "c4d2ce");
                p.R(x + 5, y, 6, 1, sky[Math.Min(sky.Length - 1, 1 + (y - ceiling) * sky.Length / (sill - ceiling + 1))]);
            }
        }
        for (int x = 0; x < w; x += Bay)
        {
            p.R(x, ceiling, 2, sill - ceiling, "263447");
            p.R(x + 2, ceiling, 1, sill - ceiling, "dca766");
            p.R(x + Bay - 1, ceiling, 1, sill - ceiling, "5f595a");
            for (int y = ceiling + 34; y < sill - 20; y += 39)
            {
                p.R(x + 2, y, Bay - 3, 1, "34495a");
                p.R(x + 2, y + 1, Bay - 3, 1, "94abb0");
            }
        }
        // Honed travertine and short reflections, all below the walkable foot of the hall.
        p.R(0, sill - 2, w, 3, "382f36");
        p.R(0, sill, w, 2, "dfaa70");
        p.R(0, sill + 2, w, 8, "ad7c60");
        p.R(0, sill + 4, w, 4, "e7c495");
        p.R(0, sill + 8, w, 1, "fff1c8");
        p.R(0, sill + 9, w, 1, "694b43");
        for (int x = 0; x < w; x += Bay)
        {
            p.R(x + 2, sill + 6, 4, 2, "cb946e");
            p.R(x + 7, sill + 6, 12, 2, "ffe5ac");
            p.Line(x + 1, sill + 2, x - 1, sill + 8, "936c58");
        }
    }

    private static void LobbyPier(PixelArt p, int x, int foot, bool grand)
    {
        p.R(x - 4, 0, 8, foot, "292733");
        p.R(x - 3, 4, 6, foot - 4, grand ? "a77547" : "cead88");
        p.R(x - 2, 5, 2, foot - 5, "ffe7b0");
        p.R(x + 1, 5, 1, foot - 5, "edbb79");
        for (int y = 12; y < foot - 30; y += 24)
            p.R(x - 3, y, 6, 1, "af865c");
        p.R(x - 5, foot - 11, 10, 11, "3e3440");
        p.R(x - 5, foot - 11, 10, 2, "d69155");
        p.R(x - 3, foot - 9, 3, 8, "785343");
        p.R(x - 5, foot - 30, 10, 14, "8c5239");
        p.R(x - 4, foot - 29, 8, 11, "f2a452");
        p.R(x - 3, foot - 28, 6, 9, "fff6c8");
        p.R(x, foot - 30, 1, 13, "ab6e42");
    }

    private static void LobbyLantern(PixelArt p, int x, int y, bool grand)
    {
        int length = grand ? 16 : 9;
        p.Glow(x, y + length / 2, 12, length + 4, "ffb35f");
        p.R(x, 0, 1, y, "2c2932");
        p.R(x, y - 7, 1, 7, "ffcc79");
        p.R(x - 2, y - 3, 5, length + 8, "583733");
        p.R(x - 4, y - 1, 9, length + 3, "e38343");
        p.R(x - 3, y, 7, length + 1, "ffbd56");
        p.R(x - 2, y, 5, length, "fff3ab");
        p.R(x - 1, y + 1, 2, length - 2, "fffef4");
        p.R(x - 2, y + length + 2, 5, 1, "e8b776");
        p.R(x, y + length + 5, 1, 3, "ffe096");
        p.R(x - 1, y + length + 8, 3, 2, "f5bb6e");
    }

    private static void LobbyDoor(PixelArt p, int x, int foot)
    {
        p.R(x - 9, foot - 33, 19, 33, "142335");
        p.R(x - 9, foot - 33, 19, 1, "fbce84");
        p.R(x - 4, foot - 31, 9, 3, "28a38e");
        p.R(x - 2, foot - 30, 5, 1, "c1ffdb");
        foreach (int start in new[] { x - 8, x + 1 })
        {
            p.R(start, foot - 27, 8, 26, "a78e69");
            p.R(start + 1, foot - 26, 6, 24, "407085");
            p.R(start + 1, foot - 25, 2, 22, "6599a6");
            p.R(start + 1, foot - 8, 6, 5, "294656");
            p.Line(start + 1, foot - 18, start + 6, foot - 23, "becfbf");
        }
        p.R(x - 2, foot - 16, 1, 8, "fff2c3");
        p.R(x + 2, foot - 16, 1, 8, "fff2c3");
        p.R(x - 9, foot, 19, 2, "425b62");
    }

    private static void LobbyReception(PixelArt p, int x, int b, int w)
    {
        int mid = x + w / 2;
        p.R(x, b - 36, w, 35, "2d303c");
        p.R(x + 1, b - 35, w - 2, 1, "f8c87e");
        for (int i = 1; i < w - 2; i += 3)
            p.R(x + i, b - 33, 1, 22, "68453e");
        // The three stepped towers echo the district mark on the HUD.
        for (int i = -1; i <= 1; i++)
        {
            int height = i == 0 ? 11 : i < 0 ? 6 : 8;
            p.R(mid + i * 4 - 1, b - 21 - height, 3, height, "ffc465");
            p.R(mid + i * 4 - 1, b - 21 - height, 1, height, "fffae1");
        }
        p.R(mid - 7, b - 21, 15, 1, "ffdf97");
        p.R(x - 1, b - 13, w + 2, 13, "503231");
        p.R(x, b - 11, w, 8, "965537");
        for (int i = 0; i < w; i += 3)
            p.R(x + i, b - 11, 1, 8, "d58748");
        p.R(x - 2, b - 13, w + 4, 2, "ffedae");
        p.R(x, b - 2, w, 1, "fec268");
        p.R(x - 1, b, w + 2, 1, "795348");
        p.R(x + 2, b - 19, 9, 5, "162b3b");
        p.R(x + 3, b - 18, 7, 3, "548b9c");
        p.R(x + 5, b - 14, 3, 1, "384451");
        p.R(x + w - 7, b - 14, 6, 1, "ac6535");
        p.R(x + w - 6, b - 16, 4, 2, "ffca74");
    }

    private static void LobbyTree(PixelArt p, int x, int foot, bool tall)
    {
        int crown = foot - (tall ? 42 : 27);
        p.R(x - 7, foot, 15, 1, "87604b");
        p.R(x - 1, crown, 3, foot - crown, "463337");
        p.R(x, crown, 1, foot - crown, "a0714d");
        p.Line(x, crown + 16, x - 6, crown + 4, "534238");
        p.Line(x, crown + 11, x + 6, crown + 3, "534238");
        foreach (var (dx, dy) in new[] { (0, 7), (-5, 3), (5, 1), (-3, -3), (1, -6) })
        {
            p.Oval(x + dx, crown + dy, 5, 5, "123b37");
            p.Oval(x + dx - 1, crown + dy - 1, 4, 3, "2d6542");
            p.Oval(x + dx - 2, crown + dy - 2, 3, 2, "6a933c");
            p.R(x + dx - 3, crown + dy - 4, 3, 1, "c8c963");
            p.R(x + dx + 2, crown + dy, 2, 2, "81ac52");
        }
        p.R(x - 6, foot - 8, 13, 8, "394047");
        p.R(x - 5, foot - 7, 5, 6, "687071");
        p.R(x - 7, foot - 9, 15, 2, "f3b967");
        p.R(x - 5, foot - 1, 11, 1, "ca8c50");
    }
}
