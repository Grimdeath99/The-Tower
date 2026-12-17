using Godot;
using System.Security.Cryptography;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    internal void VerifyOfficeVariants(FacilityDefinition d, RoomPresentation fixture, Action<bool, string> check)
    {
        var office = d.Office!;
        var towerSize = new Vector2(d.Width * 27 - 3, d.Height * 64 - 8);
        var menuSize = new Vector2(d.Width * OfficeCatalog.BayPixels, d.Height * OfficeCatalog.FloorPixels);
        var regions = new HashSet<(Texture2D, Rect2)>();
        // Compare the same animation phase as the ghost. No texture readback is
        // needed to detect two layouts pointing at the same cell in a sheet.
        double saved = _decorSeconds;
        try
        {
            _decorSeconds = 0;
            for (int style = 0; style < 10; style++)
            {
                int x = style * d.Width;
                var room = fixture.Room with { X = x, Floor = 0 };
                var tower = (AtlasTexture)OfficeArt.Interior(office, 0, "quiet", style);
                var menu = (AtlasTexture)OfficeArt.Preview(d, 0, "busy", style);
                check(OfficeArt.Style(office, x, 0) == style &&
                    tower == RoomPreview(d, x, 0) &&
                    tower == RoomArtwork(fixture with { Room = room, State = RoomVisualState.Busy }),
                    $"{d.Name} layout {style + 1} differs from its placement preview.");
                check(tower.GetSize() == towerSize && menu.GetSize() == menuSize &&
                    regions.Add((tower.Atlas, tower.Region)) && regions.Add((menu.Atlas, menu.Region)),
                    $"{d.Name} layout {style + 1} has a missing, reused or incorrectly sized frame.");
            }
            check(RoomPreview(d, d.Width * 10, 0) == RoomPreview(d, 0, 0) &&
                RoomPreview(d, d.Width * 8, 1) == RoomPreview(d, d.Width, 0), $"{d.Name} layout wrap.");

            // Sample off-hours on the upper floor without loading every animation sheet.
            if (d.Id == "office-engineering")
            {
                var room = fixture.Room with { X = 3 * d.Width, Floor = 1 };
                check(RoomArtwork(fixture with { Room = room, State = RoomVisualState.Vacant }) ==
                    OfficeArt.Interior(office, 0, "vacant", 6), "Vacant engineering office.");
                check(RoomArtwork(fixture with { Room = room, State = RoomVisualState.Closed }) ==
                    OfficeArt.Interior(office, 0, "closed", 6), "Closed engineering office.");
            }
        }
        finally { _decorSeconds = saved; }
    }
}

public partial class Main
{
    private async Task SaveOfficeVariantGalleries()
    {
        await SaveOfficeVariantSheet("office-variants.png", "ENGINEERING FIRM",
            Enumerable.Range(0, 10).Select(i => ("office-engineering", i)).ToArray());
        await SaveOfficeVariantSheet("office-interiors.png", "MULTI-STOREY OFFICES",
        [
            ("office-games-studio", 0), ("office-data-science", 2),
            ("office-robotics", 4), ("office-energy", 5),
            ("office-tech-hq", 7), ("office-creative-hq", 9)
        ]);
    }

    private async Task SaveOfficeVariantSheet(string file, string title, (string Id, int Style)[] samples)
    {
        const int margin = 30, gap = 22, top = 88, scale = 2;
        bool single = samples.All(s => s.Id == samples[0].Id);
        int rail = single ? 64 : 0, band = single ? 0 : 44;
        var frames = samples.Select(s => OfficeArt.Interior(Catalog.Get(s.Id).Office!, 0, "quiet", s.Style)).ToArray();
        int columnWidth = rail + scale * frames.Max(t => t.GetWidth());
        int width = margin * 2 + columnWidth * 2 + gap;
        int height = top + margin - gap + frames.Chunk(2).Sum(pair => band + scale * pair.Max(t => t.GetHeight()) + gap);
        using var sheet = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        sheet.Fill(new Color("081422"));
        sheet.FillRect(new(margin, 67, width - margin * 2, 2), new Color("35536c"));
        var labels = new List<(string Text, int X, int Y, int Size, string Color)>();
        var seen = new HashSet<string>();
        int y = top;
        for (int i = 0; i < frames.Length; i++)
        {
            int x = margin + (i % 2) * (columnWidth + gap);
            using var art = frames[i].GetImage();
            if (!seen.Add(Convert.ToHexString(SHA256.HashData(art.GetData()))))
                throw new InvalidOperationException($"Repeated artwork in {file}, cell {i + 1}.");
            art.Resize(art.GetWidth() * scale, art.GetHeight() * scale, Image.Interpolation.Nearest);
            int h = art.GetHeight();
            sheet.FillRect(new(x, y, columnWidth, h + band), new Color("12273e"));
            sheet.BlitRect(art, new(Vector2I.Zero, art.GetSize()), new(x + (columnWidth + rail - art.GetWidth()) / 2, y + band));
            string number = (samples[i].Style + 1).ToString("00");
            if (single)
            {
                sheet.FillRect(new(x, y, 3, h), new Color("427793"));
                labels.Add((number, x + 12, y + h / 2 - 25, 41, "75deef"));
            }
            else
            {
                labels.Add((Catalog.Get(samples[i].Id).Name, x + 12, y + 2, 32, "e3f1ff"));
                labels.Add(($"Layout {number}", x + columnWidth - 123, y + 5, 28, "75deef"));
            }
            if (i % 2 == 1) y += h + band + gap;
        }
        await SaveCaptionedSheet(sheet, file, caption =>
        {
            caption(title, margin, 6, 54, "fff5df");
            const string brand = "VERTICAL DISTRICT";
            caption(brand, width - margin - Mathf.CeilToInt(PixelHeading.GetStringSize(brand, fontSize: 36).X),
                17, 36, "75deef");
            foreach (var t in labels) caption(t.Text, t.X, t.Y, t.Size, t.Color);
        });
    }
}
