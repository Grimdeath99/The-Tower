namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private enum Terrain { Plain, Ridge, Dunes, Island, Hills }
    private sealed record DistrictScenery(int Seed, string Sky, string Haze, string Ridge,
        float Height, int Crown, Terrain Terrain, bool Palms = false);

    // Fictional parcels share an original set of architectural modules. Stable parameters keep
    // a saved site's terrain, skyline silhouette, masonry colour and street planting consistent.
    private static readonly Dictionary<string, DistrictScenery> SceneryByDistrict = new()
    {
        ["civic-center"] = new(7, "93b8bb", "e2cfad", "b6c0a9", .76f, 0, Terrain.Plain),
        ["tokyo"] = new(11, "7eb8c9", "e4ddbb", "abbeb7", 1f, 0, Terrain.Ridge),
        ["osaka"] = new(23, "89b6bf", "e5cbaa", "b4bcb0", .85f, 1, Terrain.Plain),
        ["seoul"] = new(31, "82b0c1", "d5dac4", "91aaa0", .91f, 2, Terrain.Ridge),
        ["dubai"] = new(43, "92bbca", "efd1a1", "cfb691", 1.15f, 1, Terrain.Dunes, true),
        ["abu-dhabi"] = new(53, "9ac6c5", "f0d7b6", "d2be9f", .82f, 2, Terrain.Dunes, true),
        ["new-york"] = new(67, "79aabc", "d7c6b1", "9eaeb0", 1.13f, 0, Terrain.Plain),
        ["shanghai"] = new(79, "94b8bf", "ddc7ba", "afbab7", 1.11f, 1, Terrain.Plain),
        ["hong-kong"] = new(89, "89b7bc", "d3cdc0", "85a29a", 1.08f, 2, Terrain.Island),
        ["beijing"] = new(97, "98b4bf", "e1cfb4", "a6af9d", .79f, 2, Terrain.Ridge),
        ["las-vegas"] = new(107, "91b5cc", "eed0b5", "c6a594", .83f, 1, Terrain.Dunes, true),
        ["san-francisco"] = new(127, "99b5bf", "d5d9c9", "99aaa0", .81f, 1, Terrain.Hills),
        ["chicago"] = new(137, "7eacbf", "d3d5bb", "a4b8af", 1.1f, 0, Terrain.Plain),
        ["hawaii"] = new(149, "79bebc", "e7d4af", "839e8a", .62f, 2, Terrain.Island, true)
    };

    private DistrictScenery Scenery => SceneryByDistrict[OwnerGame.Session.LocationId];

    private static void PaintTerrain(PixelArt p, DistrictScenery site)
    {
        var noise = new Random(site.Seed);
        int spacing = site.Terrain == Terrain.Hills ? 37 : 68;
        int peak = site.Terrain switch { Terrain.Island => 83, Terrain.Ridge => 71, Terrain.Hills => 39, _ => 22 };
        int start = peak / 2, from = start;
        for (int x = 0; x < p.Width; x += spacing)
        {
            int to = x + spacing >= p.Width ? start : noise.Next(5, peak);
            int span = Math.Min(spacing, p.Width - x);
            for (int dx = 0; dx < span; dx++)
            {
                double f = (double)dx / span;
                if (site.Terrain is Terrain.Dunes or Terrain.Hills) f = f * f * (3 - 2 * f);
                int height = (int)Math.Round(from + (to - from) * f);
                p.R(x + dx, p.Height - height, 1, height, site.Ridge);
            }
            from = to;
        }
    }

    private void DrawLandform(DistrictScenery site, float ground, float scale, float daylight)
    {
        if (site.Terrain == Terrain.Plain) return;
        var land = Art("terrain-" + site.Seed, 576, 88, p => PaintTerrain(p, site));
        float stride = land.GetWidth() * scale;
        float start = Godot.Mathf.PosMod(_pan.X * .035f, stride) - stride;
        var tint = C("526a83").Lerp(Godot.Colors.White, .2f + daylight * .8f);
        for (float x = start; x < Size.X; x += stride)
            DrawTextureRect(land, new Godot.Rect2(MathF.Floor(x), MathF.Floor(ground - 88 * scale), stride + .8f, 88 * scale), false, tint);
        if (ground < Size.Y)
            DrawRect(new Godot.Rect2(0, MathF.Floor(ground) - 1, Size.X, Size.Y - ground + 1), C(site.Ridge) * tint);
    }

    private void DrawWater(float horizon, float day)
    {
        var site = OwnerGame.Session.Locations.Get(OwnerGame.Session.LocationId).GetSite(OwnerGame.Session.SiteId);
        if (!site.Waterfront) return;
        float waterline = horizon - Math.Min(50, Size.Y * .075f);
        var stripe = Art("water", 160, 42, p =>
        {
            p.R(0, 0, p.Width, p.Height, "86a7a4"); p.R(0, 0, p.Width, 2, "c1c6aa");
            var random = new Random(2251);
            for (int i = 0; i < 72; i++)
                p.R(random.Next(160), random.Next(3, 42), random.Next(2, 20), 1, i % 3 == 0 ? "bed0ba" : "739899");
        });
        var tint = C("45617b").Lerp(Godot.Colors.White, .15f + day * .85f);
        if (waterline < Size.Y)
            DrawRect(new Godot.Rect2(0, waterline, Size.X, Size.Y - waterline), C("86a7a4") * tint);
        for (float x = Godot.Mathf.PosMod(_pan.X * .2f, 240) - 240; x < Size.X; x += 240)
            DrawTextureRect(stripe, new Godot.Rect2(MathF.Floor(x), MathF.Floor(waterline), 241, 63), false, tint);
    }

    private static void PaintPalm(PixelArt p)
    {
        for (int y = 16; y < 59; y++)
        {
            int x = 18 + (y - 16) / 8;
            p.R(x, y, 4, 1, y % 5 == 0 ? "9b9172" : "796f58"); p.R(x, y, 1, 1, "b5a17b");
        }
        foreach (var (end, drop) in new[] { (1, 11), (4, 1), (12, -9), (24, -10), (40, -2), (43, 9), (34, 15) })
        {
            for (int i = 0; i <= 16; i++)
            {
                double f = i / 16d;
                int x = (int)Math.Round(19 + (end - 19) * f);
                int y = 16 + (int)Math.Round(drop * f - 7 * Math.Sin(f * Math.PI));
                p.R(x, y, 2, 2, "759176");
                if (i > 3 && i < 15) p.R(x, y + 2, 1, Math.Min(5, (16 - i) / 2 + 1), "537d68");
            }
        }
        p.R(7, 57, 31, 2, "84917b"); p.R(5, 59, 34, 1, "bab496");
    }
}
