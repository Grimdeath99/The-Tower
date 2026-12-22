using System.Runtime.InteropServices;
using Godot;
using VerticalDistrict.Core.Persistence;
using Kind = VerticalDistrict.Core.Persistence.TowerPreview.Kind;

namespace VerticalDistrict.Game;

/// <summary>Paint a small architectural cutaway without touching the live camera or scene.</summary>
internal static class TowerThumbnail
{
    private const int Width = ThumbnailPng.Width * 2, Height = ThumbnailPng.Height * 2;
    private static readonly Color Ink = new("101e34"), Steel = new("345572"), Glass = new("86e2ec"),
        Warm = new("ffd687"), White = new("e6ffff");
    private static readonly SceneryCatalog Scenery = SceneryCatalog.Load();
    private static readonly Bitmap Canvas = new();

    // Called on the scene thread. Batch the pixel work in managed memory and
    // upload once, even for towers with hundreds of individually paid slabs.
    internal static byte[] Capture(TowerPreview preview)
    {
        Canvas.Paint(preview);
        return MemoryMarshal.AsBytes(Canvas.Pixels.AsSpan()).ToArray();
    }

    internal static Texture2D Render(TowerPreview preview, byte[]? png)
    {
        if (png != null)
        {
            using var cached = new Image();
            if (cached.LoadPngFromBuffer(png) == Error.Ok) return ImageTexture.CreateFromImage(cached);
        }
        // Imported, older and uncached files can regenerate the image from the validated tower.
        // Paint covers the entire image, so all rows can share one scratch buffer.
        Canvas.Paint(preview);
        using var image = Image.CreateFromData(Width, Height, false, Image.Format.Rgba8,
            MemoryMarshal.AsBytes(Canvas.Pixels.AsSpan()));
        return ImageTexture.CreateFromImage(image);
    }

    private sealed class Bitmap
    {
        internal readonly uint[] Pixels = new uint[Width * Height];

        private void Rect(int x, int y, int w, int h, Color color)
        {
            int left = Math.Max(0, x), right = Math.Min(Width, x + w);
            if (right <= left || h <= 0) return;
            uint rgba = BitConverter.IsLittleEndian ? color.ToAbgr32() : color.ToRgba32();
            for (int row = Math.Max(0, y); row < Math.Min(Height, y + h); row++)
                Pixels.AsSpan(row * Width + left, right - left).Fill(rgba);
        }

        internal void Paint(TowerPreview preview)
        {
            int first = int.MaxValue, end = 0, above = 1, below = 0;
            foreach (var part in preview.Parts)
            {
                first = Math.Min(first, part.X);
                end = Math.Max(end, part.X + part.Width);
                above = Math.Max(above, part.Floor + part.Height);
                below = Math.Max(below, -part.Floor);
            }
            // Fit only developed bays. Cap basement depth and give tall, narrow
            // towers enough horizontal pixels to keep the separate wings legible.
            float basement = Math.Min(14f, Math.Min(30f / Math.Max(1, below), 125f / (above + below)));
            int street = Height - Math.Max(17, 7 + Mathf.RoundToInt(below * basement));
            float story = Math.Min(23f, (street - 11f) / above);
            float span = Math.Max(1, end - first);
            float bay = Math.Min(Math.Min(16f, (Width - 36) / span), Math.Max(94f / span, story * .66f));
            int X(int x) => Mathf.RoundToInt(Width / 2f + (x - first - span / 2) * bay);
            int Y(int floor) => street - Mathf.RoundToInt(floor * (floor < 0 ? basement : story));
            City(preview, street);
            if (preview.Parts.Count == 0)
            {
                // A vacant site still has a street-level construction pad.
                Rect(67, street - 4, 154, 5, Steel);
                Rect(68, street - 4, 152, 2, Glass);
                for (int x = 70; x < 220; x += 16) Rect(x, street - 8, 3, 5, Warm);
                return;
            }
            foreach (var part in preview.Parts)
            {
                int x = X(part.X), y = Y(part.Floor + part.Height);
                int w = Math.Max(1, X(part.X + part.Width) - x), h = Math.Max(1, Y(part.Floor) - y);
                switch (part.Type)
                {
                    case Kind.Slab:
                        Rect(x - 1, y - 1, w + 2, h + 1, Ink);
                        var shell = part.Floor < 0 ? new Color("475166") : Steel;
                        Rect(x, y, w, Math.Max(1, h - 1), shell);
                        if (h >= 3 || part.Floor % 4 == 0)
                            Rect(x, y, w, 1, shell.Lightened(.31f));
                        for (int i = 3; i < w && h >= 4; i += Math.Max(5, (int)bay))
                            Rect(x + i, y + 1, 1, h - 2, Ink);
                        break;
                    case Kind.Room:
                    case Kind.Lobby:
                    case Kind.SkyLobby:
                    case Kind.Bridge:
                        Facade(part, x, y, w, h);
                        break;
                    case Kind.Shaft:
                        Rect(x, y, Math.Max(2, w), h, Ink);
                        Rect(x, y, 1, h, Steel.Lightened(.22f));
                        if (w >= 4) Rect(x + w - 1, y, 1, h, Glass);
                        break;
                    case Kind.Car:
                        Rect(x, y, Math.Max(2, w), Math.Max(2, h - 1), Warm);
                        if (h >= 5) Rect(x, y + 1, w, 2, White);
                        break;
                }
            }
        }

        private void Facade(TowerPreview.Part part, int x, int y, int w, int h)
        {
            bool link = part.Type is Kind.SkyLobby or Kind.Bridge;
            bool hall = part.Type is Kind.Lobby or Kind.SkyLobby;
            if (link) h = Math.Max(4, h);
            var accent = part.Building ? Warm : link ? Glass : new Color(part.ColorHex!);
            if (part.Floor < 0) accent = accent.Darkened(.22f);
            Rect(x, y, w, h, Ink);
            Rect(x, y, Math.Max(1, w - 1), Math.Max(1, h - 1), accent);
            if (h < 3 || w < 3) return;
            Rect(x, y, w, 1, accent.Lightened(.55f));
            int pane = Math.Clamp(w / part.Width, 3, 8);
            for (int i = 1; i < w - 1; i += pane)
            {
                int width = Math.Min(pane - 1, w - i - 1);
                var tint = (i / pane + part.Floor) % 3 == 0 ? accent.Lightened(.42f) : accent;
                Rect(x + i, y + 1, width, h - 2, tint);
                Rect(x + i - 1, y + 1, 1, h - 2, accent.Lerp(Ink, .6f));
                if (h >= 7) Rect(x + i, y + h - 3, width, 2, accent.Lerp(Steel, .6f));
                if (h >= 11) Rect(x + i, y + 2, width, 2, hall ? White : Warm);
            }
            if (hall && h >= 7 && w >= 10)
            {
                Rect(x + w / 2 - 4, y + h / 3, 8, h - h / 3, Ink);
                Rect(x + w / 2 - 3, y + h / 3 + 1, 6, h - h / 3 - 2, Glass);
                Rect(x + w / 2, y + h / 3, 1, h - h / 3, Steel);
            }
            if (part.Type == Kind.Bridge || part.Building)
                for (int i = 0; i < w; i++)
                    Rect(x + i, y + 1 + Math.Abs(i % 6 - 3) * (h - 3) / 3, 1, 1, Ink);
        }

        private void City(TowerPreview preview, int street)
        {
            var id = preview.LocationId == "civic-center" ? "beijing" : preview.LocationId;
            var profile = Scenery.Profiles.FirstOrDefault(p => p.Id == id) ?? Scenery.Profiles[0];
            int seed = SceneryCatalog.Seed(profile, preview.SiteId);
            var sky = Scenery.Sample(profile, seed, preview.Seconds, motion: false, weather: true);
            var random = new Random(seed);
            int water = (int)(profile.Water / 5), shore = street - water - 4;
            for (int y = 0; y < street; y += 2)
                Rect(0, y, Width, 2, sky.Top.Lerp(sky.Horizon, Math.Min(1f, 1.25f * y / street)));
            // Stars fade through dawn without changing the seeded city layout.
            for (int i = 0; i < 50; i++)
            {
                int x = random.Next(Width), y = random.Next(shore);
                if (i < sky.Atmosphere.W * 50) Rect(x, y, 1, 1, White);
            }
            bool moon = sky.Celestial.Y > sky.Celestial.X;
            float arc = moon ? sky.Celestial.W : sky.Celestial.Z;
            int cx = 33 + (int)(arc * 220), cy = 15 + (int)((1 - Mathf.Sin(arc * Mathf.Pi)) * 36);
            var orb = moon ? White : new Color("fff3bf");
            for (int dy = -9; dy <= 9; dy++)
            {
                int dx = (int)Math.Sqrt(81 - dy * dy);
                Rect(cx - dx, cy + dy, 2 * dx + 1, 1, orb);
            }
            for (int i = 0; i < 6; i++)
            {
                int x = random.Next(-16, Width), y = random.Next(9, 55);
                var cloud = sky.Clouds.Lerp(sky.Top, .35f);
                Rect(x, y, 36, 2, cloud);
                Rect(x + 7, y - 2, 22, 3, cloud);
                Rect(x + 14, y - 4, 10, 2, cloud);
            }
            for (int layer = 0; layer < 2; layer++)
            {
                var baseColor = sky.Horizon.Lerp(Ink, layer == 0 ? .31f : .52f);
                for (int x = -6; x < Width;)
                {
                    int w = random.Next(8, 23), h = random.Next(9, layer == 0 ? 58 : 38);
                    var wall = baseColor.Lerp(sky.Horizon, random.NextSingle() * .24f);
                    Rect(x, shore - h, w, h, wall);
                    Rect(x + w - 4, shore - h, 4, h, wall.Darkened(.1f));
                    Rect(x + 2, shore - h - 3, w / 2, 3, wall);
                    if (h > 42) Rect(x + 4, shore - h - 11, 1, 9, wall);
                    for (int row = 3; row < h; row += 5)
                        for (int col = 2; col < w - 3; col += 4)
                            if (random.Next(3) != 0)
                                Rect(x + col, shore - h + row, 2, 2,
                                    wall.Lerp(Warm, .09f + sky.Light.X * .42f));
                    x += w + random.Next(3);
                }
            }
            Rect(0, shore, Width, water, sky.Water);
            for (int i = 0; i < water * 4; i++)
                Rect(random.Next(Width), shore + random.Next(water), random.Next(3, 12), 1, sky.Water.Lightened(.22f));
            Rect(0, street - 4, Width, 4, Steel);
            Rect(0, street, Width, Height - street, Ink);
            Rect(0, street + 2, Width, 8, new Color("263d54"));
            for (int x = 2; x < Width; x += 18) Rect(x, street + 6, 9, 1, new Color("7590a6"));
            for (int x = 10; x < Width; x += 26)
            {
                int y = street - random.Next(10, 18);
                Rect(x, y, 2, street - y, Ink);
                Rect(x - 5, y, 11, 6, new Color("275961"));
                Rect(x - 3, y - 3, 7, 5, new Color("448478"));
            }
        }
    }
}
