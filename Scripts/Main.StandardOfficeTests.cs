using Godot;
using System.Security.Cryptography;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task VerifyStandardOfficeSprites(RoomPresentation office, Action<bool, string> check)
    {
        bool graphical = DisplayServer.GetName() != "headless";
        var cells = new HashSet<(Texture2D, Rect2)>();
        var images = new HashSet<string>();

        AtlasTexture Frame(string key)
        {
            var frame = (AtlasTexture)RoomSprites.Get("office", key);
            check(frame.GetSize() == new Vector2(132, 56) && cells.Add((frame.Atlas, frame.Region)),
                $"Wrong size or reused Standard Office region for {key}.");
            // External sheets in a player's installation may intentionally repeat artwork.
            if (graphical && OS.HasFeature("editor"))
            {
                using var image = RoomSprites.GetImage("office", key);
                check(images.Add(Convert.ToHexString(SHA256.HashData(image.GetData()))),
                    $"Repeated Standard Office artwork for {key}.");
            }
            return frame;
        }

        // All five desk sets share the four window and blind configurations.
        var vacancies = Enumerable.Range(0, 4).Select(i => Frame($"vacant-{i}")).ToArray();
        var definition = Catalog.Get("office");
        for (int i = 0; i < 20; i++)
        {
            var sample = office with { Room = office.Room with { Floor = 0, X = i * 5 } };
            var day = Frame($"day-{i}");
            check(Canvas.RoomArtwork(sample) == day && Canvas.RoomPreview(definition, i * 5, 0) == day,
                $"Standard Office layout at bay {sample.Room.X}.");
            var bare = (AtlasTexture)Canvas.RoomArtwork(sample with { State = RoomVisualState.Vacant });
            check(bare.Region == vacancies[i % 4].Region && bare.Atlas == vacancies[i % 4].Atlas,
                $"Standard Office vacancy at bay {sample.Room.X}.");
        }
        check(Canvas.RoomPreview(definition, 0, 1) == RoomSprites.Get("office", "day-7") &&
            Canvas.RoomPreview(definition, 0, -1) == RoomSprites.Get("office", "day-13"),
            "Standard Office previews above and below ground.");
        GD.Print("STANDARD_OFFICE_SPRITES_PASS: 20 furnished layouts and 4 shared window backgrounds.");
        if (graphical && OS.GetCmdlineUserArgs().Contains("--standard-office-captures"))
            await SaveStandardOfficeGallery();
    }

    private async Task SaveStandardOfficeGallery()
    {
        string[] finishes = ["Pearl", "Cloud", "Graphite", "Birch", "Walnut"];
        string[] layouts = ["Row", "Pairs", "Back to back", "Inward"];
        const int columns = 4, rows = 5, margin = 30, gap = 24, top = 84, label = 38;
        const int artWidth = 132 * 3, artHeight = 56 * 3;
        const int width = margin * 2 + columns * (artWidth + gap) - gap;
        const int height = top + rows * (label + artHeight + gap) - gap + margin;
        using var sheet = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        sheet.Fill(new Color("081422"));
        sheet.FillRect(new(margin, 67, width - margin * 2, 2), new Color("35536c"));
        static int X(int i) => margin + i % columns * (artWidth + gap);
        static int Y(int i) => top + i / columns * (label + artHeight + gap);
        for (int i = 0; i < columns * rows; i++)
        {
            using var art = RoomSprites.GetImage("office", $"day-{i}");
            art.Resize(artWidth, artHeight, Image.Interpolation.Nearest);
            sheet.BlitRect(art, new(Vector2I.Zero, art.GetSize()), new(X(i), Y(i) + label));
        }
        await SaveCaptionedSheet(sheet, "standard-offices.png", caption =>
        {
            caption("STANDARD OFFICE", margin, 6, 54, "fff5df");
            const string brand = "VERTICAL DISTRICT";
            caption(brand, width - margin - Mathf.CeilToInt(PixelHeading.GetStringSize(brand, fontSize: 36).X),
                17, 36, "75deef");
            for (int i = 0; i < columns * rows; i++)
            {
                caption($"{i + 1:00}", X(i), Y(i) + 2, 27, "75deef");
                caption($"{finishes[i / columns]}  /  {layouts[i % columns]}", X(i) + 38, Y(i), 31, "e3f1ff");
            }
        });
    }
}
