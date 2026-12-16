using Godot;
using VerticalDistrict.Core;
using BigInteger = System.Numerics.BigInteger;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // Paint each static motif once at its native pixel resolution. The canvas only transforms
    // textures when the camera moves, and all hit testing continues to use the construction grid.
    private readonly Dictionary<string, ImageTexture> _art = new();

    internal sealed class PixelArt(int width, int height) : IDisposable
    {
        private readonly Image _image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        public int Width { get; private set; } = width;
        public int Height { get; private set; } = height;

        public void R(int x, int y, int w, int h, string color)
        {
            int left = Math.Max(0, x), top = Math.Max(0, y);
            int right = Math.Min(Width, x + w), bottom = Math.Min(Height, y + h);
            if (right > left && bottom > top)
                _image.FillRect(new Rect2I(left, top, right - left, bottom - top), C(color));
        }

        public void Line(int x1, int y1, int x2, int y2, string color)
        {
            int steps = Math.Max(1, Math.Max(Math.Abs(x2 - x1), Math.Abs(y2 - y1)));
            for (int step = 0; step <= steps; step++)
                R(x1 + (x2 - x1) * step / steps, y1 + (y2 - y1) * step / steps, 1, 1, color);
        }

        public void Oval(int cx, int cy, int rx, int ry, string color)
        {
            for (int dy = -ry; dy <= ry; dy++)
            {
                int dx = (int)Math.Round(rx * Math.Sqrt(Math.Max(0, 1 - dy * dy / (double)(ry * ry))));
                R(cx - dx, cy + dy, 2 * dx + 1, 1, color);
            }
        }

        // Blend small pools of light into the painted detail when the texture is first made.
        public void Glow(int cx, int cy, int rx, int ry, string color)
        {
            var light = C(color);
            for (int y = Math.Max(0, cy - ry); y <= Math.Min(Height - 1, cy + ry); y++)
            for (int x = Math.Max(0, cx - rx); x <= Math.Min(Width - 1, cx + rx); x++)
            {
                float dx = (float)(x - cx) / rx, dy = (float)(y - cy) / ry;
                float strength = 1 - dx * dx - dy * dy;
                if (strength > 0)
                    _image.SetPixel(x, y, _image.GetPixel(x, y).Lerp(light, .62f * strength * strength));
            }
        }

        internal void ShadeOffice()
        {
            using var shade=Image.CreateEmpty(Width,Height,false,Image.Format.Rgba8);
            shade.Fill(new Color("050e2385"));
            _image.BlendRect(shade,new Rect2I(0,0,Width,Height),Vector2I.Zero);
        }

        public ImageTexture Finish() => ImageTexture.CreateFromImage(_image);
        // Project a completed cutaway before the first upload. Animated
        // fixtures never require a synchronous GPU readback in play.
        internal void Resize(int targetWidth, int targetHeight)
        {
            _image.Resize(targetWidth, targetHeight, Image.Interpolation.Nearest);
            Width = targetWidth;
            Height = targetHeight;
        }
        public void Dispose() => _image.Dispose();
    }

    private ImageTexture Art(string name, int width, int height, Action<PixelArt> paint)
    {
        if (_art.TryGetValue(name, out var texture)) return texture;
        using var pixels = new PixelArt(width, height);
        paint(pixels);
        return _art[name] = pixels.Finish();
    }

    private ConstructionWorld? _frontageWorld;
    private int _frontageVersion;
    private BigInteger _frontage;

    // The permanent street provides structural support on every bay. Only developed
    // frontage gets a facade and a roof, so vacant land stays clear between wings.
    private BigInteger GroundFrontage()
    {
        var world = OwnerGame.World;
        if (_frontageWorld == world && _frontageVersion == world.TopologyVersion) return _frontage;
        _frontageWorld = world;
        _frontageVersion = world.TopologyVersion;
        _frontage = world.FloorMask(1);
        foreach (var room in world.Rooms)
            if (room.Floor == 0)
                _frontage |= ConstructionWorld.SpanMask(room.X, room.X + world.RoomWidth(room));
        return _frontage;
    }

    private void DrawShell(int y, int width, int floor, BigInteger coverage)
    {
        int module = Bay * 3;
        bool basement = floor < 0;
        var shell = Art(basement ? "foundation-bay" : "steel-bay", module, Story, p =>
        {
            p.R(0, 0, module, Story, "202528");
            p.R(0, 3, module, 51, basement ? "515759" : "797c78");
            p.R(0, 5, module, 3, basement ? "6b6d67" : "a7997b");
            for (int xx = 0; xx < module; xx += Bay)
            {
                if (basement)
                {
                    p.R(xx + 3, 10, 21, 31, "555b59"); p.R(xx + 3, 11, 21, 1, "7e8178");
                    p.R(xx + 5, 14, 14, 23, "606967"); p.R(xx + 20, 15, 2, 22, "444c4d");
                    p.R(xx + 9, 18, 8, 2, "3b4749"); p.R(xx + 9, 22, 8, 2, "465050");
                    p.R(xx + 3, 43, 21, 3, "696e64");
                }
                else
                {
                    p.R(xx + 2, 11, 23, 31, "535a58"); p.R(xx + 4, 12, 19, 28, "7f9092");
                    p.R(xx + 5, 12, 8, 25, "94a2a3"); p.R(xx + 5, 13, 8, 6, "abb0a8");
                    p.R(xx + 16, 24, 5, 14, "697d80"); p.R(xx + 7, 30, 6, 8, "849498");
                    p.R(xx + 14, 12, 2, 29, "4c5859"); p.R(xx + 3, 41, 22, 2, "b5afa2");
                    p.R(xx + 4, 44, 20, 4, "8e8879"); p.R(xx + 7, 48, 14, 1, "736f65");
                }
                p.R(xx, 3, 2, 54, "4e5454"); p.R(xx + 2, 4, 1, 50, "9a9684");
            }
            p.R(0, 50, module, 7, basement ? "70716a" : "a59c88");
            p.R(0, 55, module, 2, basement ? "8a8a78" : "c2b9a2");
            p.R(0, 58, module, 6, "151b20"); p.R(0, 58, module, 1, "9a9b91");
            p.R(0, 60, module, 1, "42484a"); p.R(0, 63, module, 1, "080d12");
            p.R(0, 0, module, 3, "151b20");
            p.R(8, 4, 27, 1, "cfceaf"); p.R(10, 5, 23, 1, "eee3bd");
            if (basement)
            {
                p.R(0, 8, module, 2, "737d7a"); p.R(0, 9, module, 1, "454e50");
                p.R(module - 10, 12, 2, 35, "87928a"); p.R(module - 7, 14, 1, 35, "454d4e");
            }
        });
        foreach (var (first, lastExclusive) in ConstructionWorld.Runs(coverage))
        {
            int left = first * Bay, right = lastExclusive * Bay;
            if (!VisibleSpan(left, right)) continue;
            // Anchor the tile pattern to the site so extending or joining spans never moves existing detail.
            int visibleRight = Math.Min(right, _visibleEnd * Bay);
            for (int x = Math.Max(left, _visibleFirst * Bay); x < visibleRight;)
            {
                int sourceX = x % module;
                int length = Math.Min(module - sourceX, visibleRight - x);
                DrawTextureRectRegion(shell, new Rect2(x, y, length, Story), new Rect2(sourceX, 0, length, Story));
                x += length;
            }
            // The original facade projects beyond the buildable site. Internal end caps stay inside their bay.
            int faceLeft = left == 0 ? -5 : left;
            int faceRight = right == width ? right + 5 : right;
            Rect(faceLeft + 1, y, 4, Story, "1c242c"); Rect(faceRight - 5, y, 4, Story, "1d262c");
            Rect(faceLeft, y, 1, Story, "a9b1ad"); Rect(faceRight - 1, y, 1, Story, "758084");
            Rect(faceLeft, y - 1, faceRight - faceLeft, 2, "161d21");
        }
        if (floor > 0) DrawEdgeBalconies(y, width, floor);
        if (floor < 0) return;
        var above = floor == ConstructionWorld.MaxFloor ? BigInteger.Zero : OwnerGame.World.FloorMask(floor + 1);
        // The tall lobby has its own exposed roof. No roof equipment belongs inside it.
        if (floor == 0) above |= OwnerGame.World.LobbyVoidMask(1);
        foreach (var (first, lastExclusive) in ConstructionWorld.Runs(coverage & ~above))
            if (first < _visibleEnd && lastExclusive > _visibleFirst)
                DrawRoof(y, first * Bay, lastExclusive * Bay, width);
    }

    private void DrawRoof(int y, int left, int right, int siteWidth)
    {
        int edgeLeft = left == 0 ? -8 : left;
        int edgeRight = right == siteWidth ? siteWidth + 8 : right;
        Rect(edgeLeft, y - 5, edgeRight - edgeLeft, 5, "242a2c");
        Rect(edgeLeft, y - 6, edgeRight - edgeLeft, 2, "a6aeaa");
        if (OwnerGame.World.Rooms.Count == 0) return;
        var plant = Art("roof-equipment", 107, 31, p =>
        {
            p.R(2, 22, 38, 9, "73847a"); p.R(1, 20, 39, 3, "afb49c");
            for (int x = 5; x < 35; x += 4) p.R(x, 24, 2, 5, "4c6666");
            p.R(46, 26, 13, 5, "76857a"); p.R(47, 21, 9, 6, "99a08a"); p.R(46, 20, 11, 2, "c1bba1");
            p.R(71, 8, 22, 17, "a69071"); p.R(73, 7, 19, 1, "cfb691");
            p.R(71, 10, 4, 14, "c8ad83"); p.R(89, 8, 4, 17, "8a7f69");
            p.R(70, 12, 24, 2, "727a68"); p.R(70, 21, 24, 2, "727a68");
            p.R(74, 25, 2, 6, "526760"); p.R(89, 25, 2, 6, "526760");
            p.Line(75, 30, 89, 25, "526760"); p.Line(75, 25, 89, 30, "526760");
            p.R(72, 6, 20, 2, "8d8a73"); p.R(75, 4, 14, 2, "a09a7d"); p.R(79, 2, 6, 2, "b3a68a");
            p.R(99, 14, 2, 17, "768779"); p.R(96, 13, 8, 2, "a5a68e");
        });
        int spanWidth = right - left;
        if (spanWidth >= plant.GetWidth() && VisibleSpan(right - 154, right))
            DrawTexture(plant, new Vector2(Math.Max(left, right - 154), y - 36));
        if (OwnerGame.World.Floors.Max() >= 5)
        {
            var tree = ActiveProfile?.Palms == true ? Art("street-palm", 44, 60, PaintPalm) : Art("street-tree", 44, 60, PaintTree);
            int skip = Math.Max(0, _visibleFirst * Bay - left - 10) / 74;
            int visibleRight = Math.Min(right, _visibleEnd * Bay);
            for (int x = left + 10 + skip * 74; x < Math.Min(right - 190, visibleRight); x += 74)
            {
                if ((x - left) / 74 % 3 != 1)
                    DrawTextureRect(tree, new Rect2(x + 11, y - 36, 24, 31), false);
                DrawTexture(RoofPlanter(), new Vector2(x, y - 20));
            }
            int firstPost = left + Math.Max(0, _visibleFirst * Bay - left) / 24 * 24;
            for (int x = firstPost; x < visibleRight; x += 24) Rect(x, y - 17, Math.Min(2, right - x), 11, "4c5766");
            Rect(left, y - 18, spanWidth, 2, "55626f");
            Rect(left, y - 19, spanWidth, 1, "bfc9df");
        }
    }

    private void DrawPlot(int width)
    {
        // A continuous foundation strip shows where ground-level building is possible.
        // Repeat the pavement at native bay spacing, independent of the site's extent.
        if (Origin.Y >= 0 && Origin.Y - 6 * Zoom <= Size.Y)
        {
            var curb = Art("street-curb", Bay * 8, 6, p =>
            {
                p.R(0, 0, p.Width, 6, "1a2731");
                p.R(0, 1, p.Width, 3, "718181");
                p.R(0, 4, p.Width, 1, "40505a");
                for (int x = 0; x < p.Width; x += Bay)
                {
                    p.R(x + 1, 0, Bay - 1, 1, "d2ceb0");
                    p.R(x, 1, 1, 2, "455861");
                }
            });
            DrawSiteStrip(curb, -6);
        }
        if (OwnerGame.ActiveTool == "select") return;
        var color = new Color(C("83d3f0"), .72f);
        float top = Math.Max(-Origin.Y / Zoom, -(ConstructionWorld.MaxFloor + 1) * Story);
        float bottom = Math.Min((Size.Y - Origin.Y) / Zoom, -ConstructionWorld.MinFloor * Story);
        if (top >= bottom) return;
        foreach (int x in new[] { 0, width })
            if (VisibleSpan(x - 1, x + 1))
                DrawDashedLine(new Vector2(x, top), new Vector2(x, bottom), color, 1 / Zoom, 5 / Zoom);
    }

    private void DrawSiteStrip(Texture2D strip, int y, Color? color = null)
    {
        int step = strip.GetWidth();
        int end = _visibleEnd * Bay;
        for (int x = _visibleFirst * Bay / step * step; x < end; x += step)
        {
            int length = Math.Min(step, end - x);
            DrawTextureRectRegion(strip, new Rect2(x, y, length, strip.GetHeight()),
                new Rect2(0, 0, length, strip.GetHeight()), color ?? Colors.White);
        }
    }

    private void DrawPlanningGrid(int y, int width)
    {
        var line = new Color(C("526f74"), .31f);
        DrawLine(new Vector2(0, y + Story), new Vector2(width, y + Story), line);
        var marks = Art("bay-ticks", Bay * 16, 4, p =>
        {
            for (int x = 0; x < p.Width; x += Bay) p.R(x, 0, 1, 4, "ffffff");
        });
        DrawSiteStrip(marks, y + Story - 2, line);
    }

    private ImageTexture RoofPlanter() => Art("terrace-planter", 49, 16, p =>
    {
        p.R(2, 10, 45, 5, "414c4b"); p.R(1, 10, 47, 2, "c1bba4"); p.R(3, 13, 43, 2, "6c6d60");
        for (int x = 4; x < 42; x += 7)
        {
            int y = 7 - (x % 3);
            p.Oval(x + 2, y, 4, 4, "405b38"); p.Oval(x, y - 2, 3, 4, "5e7949");
            p.R(x - 1, y - 5, 3, 2, "94a465");
        }
    });

    private void DrawEdgeBalconies(int y, int width, int floor)
    {
        if (floor % 3 != 1) return;
        foreach (bool right in new[] { false, true })
        {
            int bay = right ? OwnerGame.World.SiteWidth - 1 : 0;
            if (bay < _visibleFirst || bay >= _visibleEnd) continue;
            if (OwnerGame.RoomAt(bay, floor) is not { } edge ||
                edge.DefinitionId is not ("hotel-room" or "atrium") && OwnerGame.Catalog.Get(edge.DefinitionId).Residential == null) continue;
            int x = right ? width + 4 : -16;
            Rect(x, y + Story - 6, 12, 4, "222e33"); Rect(x, y + Story - 8, 12, 2, "bfc0b2");
            DrawRect(new Rect2(x + 1, y + Story - 24, 10, 15), new Color("99c8d580"));
            Rect(x, y + Story - 26, 12, 2, "bcc7c6"); Rect(x, y + Story - 23, 1, 15, "81999e");
        }
    }

    private void DrawFloorMarker(int y, int floor, bool built)
    {
        string label = floor == 0 ? "G" : floor < 0 ? "B" + -floor : floor.ToString();
        int x = _visibleFirst == 0 ? -57 : OwnerGame.World.SiteWidth * Bay + 12;
        if (x * Zoom + Origin.X >= Size.X) return;
        var plate = new Rect2(x, y + 1, 45, Story - 2);
        DrawRect(plate, C(built ? "18212a" : "303e4a"));
        Rect(plate.Position.X, y + 1, plate.Size.X, 2, "60666a");
        Rect(plate.Position.X + plate.Size.X - 2, y + 4, 2, plate.Size.Y - 5, "0b121a");
        DrawString(Main.PixelHeading, plate.Position + new Vector2(0, 39), label, HorizontalAlignment.Center,
            plate.Size.X, 29, C(built ? "e2e8ec" : "9bacb9"));
    }

    private void DrawEarth(float left, float right, float height)
    {
        Rect(left, 0, right - left, height, "252a30");
        var earth = Art("earth", 160, 64, p =>
        {
            p.R(0, 0, 160, 64, "252a30");
            var random = new Random(589);
            for (var i = 0; i < 125; i++)
            {
                int x = random.Next(160), y = random.Next(64);
                p.R(x, y, random.Next(1, 7), i % 8 == 0 ? 2 : 1, i % 3 == 0 ? "393c3e" : "1c232a");
            }
            p.Line(0, 27, 38, 29, "36393b"); p.Line(38, 29, 68, 23, "36393b");
            p.Line(68, 23, 116, 22, "36393b"); p.Line(116, 22, 159, 27, "36393b");
        });
        float top = Math.Max(0, -Origin.Y / Zoom);
        for (int y = (int)Math.Floor(top / 64) * 64; y < height; y += 64)
            for (int x = (int)Math.Floor(left / 160) * 160; x < right; x += 160)
                DrawTexture(earth, new Vector2(x, y));
        Rect(left, 0, right - left, 5, "d3c5a5");
        Rect(left, 5, right - left, 4, "7c8576");
        Rect(left, 9, right - left, 4, "545e57");
    }

    private static void PaintTree(PixelArt p)
    {
        p.R(20, 20, 4, 38, "5b6253"); p.R(20, 27, 1, 29, "a49170");
        p.Line(21, 40, 10, 28, "606453"); p.Line(23, 36, 33, 22, "606453");
        p.Oval(20, 28, 17, 12, "456e60"); p.Oval(12, 22, 11, 11, "58806a");
        p.Oval(28, 20, 13, 13, "60876c"); p.Oval(20, 13, 12, 13, "78a07b");
        p.Oval(12, 15, 7, 8, "84a982"); p.Oval(29, 14, 7, 6, "719572");
        p.Oval(20, 25, 6, 5, "6b9474"); p.R(9, 12, 4, 2, "9bb48c"); p.R(23, 7, 4, 2, "9bb48c");
        p.R(5, 56, 32, 2, "788471"); p.R(4, 58, 34, 2, "b5af91");
    }
}
