using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    // Opt-in --shop-gallery. The catalogue uses the exact native textures seen
    // during placement. The final row comes from real bookshop activity.
    private async Task CaptureShopGallery()
    {
        const int rows = 8, rowHeight = 151, left = 28, gap = 18;
        var shops = Catalog.Definitions.Where(d => d.Operations.Model == "Shop").ToArray();
        if (shops.Length != 32 || shops.Select(d => d.Id).Distinct().Count() != 32)
            throw new InvalidOperationException("The shops sheet expects 32 unique businesses.");
        var shelves = Enumerable.Range(0, rows).Select(_ => new List<FacilityDefinition>()).ToArray();
        // Fit four stores into each 24-bay strip at one common pixel scale.
        var remaining = shops.OrderByDescending(d => d.Width).ToList();
        foreach (var line in shelves)
        {
            int free = 24;
            while (line.Count < 4)
            {
                int limit = free - (3 - line.Count) * 4;
                var d = remaining.First(d => d.Width <= limit);
                line.Add(d);
                free -= d.Width;
                remaining.Remove(d);
            }
        }

        int sheetWidth = 2 * left + 3 * gap + shelves.Max(s => s.Sum(d => 2 * (27 * d.Width - 3)));
        var sheet = new SubViewport { Size = new(sheetWidth, 74 + rows * rowHeight + 239), Disable3D = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled };
        AddChild(sheet);
        sheet.AddChild(new ColorRect { Color = new("09172a"), Size = sheet.Size });
        void Title(string text, int x, int y, int size, string ink)
        {
            var label = new Label { Text = text, Position = new(x,y) };
            label.AddThemeFontOverride("font", PixelHeading);
            label.AddThemeFontSizeOverride("font_size", size);
            label.AddThemeColorOverride("font_color", new Color(ink));
            sheet.AddChild(label);
        }
        Title("VERTICAL  DISTRICT    /    SHOPS", left, 13, 36, "8cdbff");
        Title("32 STORES    /    2X", sheetWidth - left - 175, 19, 26, "efbf7b");
        var original = Session;
        bool processing = IsProcessing();
        try
        {
            SetProcess(false);
            Session = new GameSession(Catalog, _rules, _locations, "tokyo", "transit", sandbox: true);
            int y = 61;
            foreach (var line in shelves)
            {
                int x = left;
                foreach (var d in line)
                {
                    var texture = Canvas.HandDrawnRoom(d);
                    var size = texture.GetSize() * 2;
                    if (size != new Vector2((27 * d.Width - 3) * 2,112)) throw new InvalidOperationException(d.Name);
                    Title(d.Name, x, y, d.Name.Length >= 21 ? 19 : 23, "e3f1ff");
                    sheet.AddChild(new TextureRect { Texture = texture, Position = new(x, y + 26),
                        Size = size, TextureFilter = TextureFilterEnum.Nearest });
                    x += (int)size.X + gap;
                }
                y += rowHeight;
            }

            // The test fixture uses the same commands and purchase flow as play.
            static void Must(CommandResult result)
            {
                if (!result.Success) throw new InvalidOperationException(result.Message);
            }
            Must(Session.BuildLobby(0, 0, 6, 1));
            Must(Session.BuildRoom("bookshop", 12, 0));
            Must(Session.BuildFloorSpan(-1, 0, 18));
            Must(Session.BuildRoom("subway", 1, -1));
            Must(Session.Transport.BuildStair(-1, 10, _rules.StairCostMinor));
            long shop = World.Rooms.Single(r => r.DefinitionId == "bookshop").Id;
            Title("BOOKSHOP   /   OPENING SHIFT", left, y + 9, 29, "8cdbff");
            for (int i = 0; i < 4; i++)
            {
                bool Ready() => i switch
                {
                    0 => Session.PresentationFor(shop).State == RoomVisualState.Closed,
                    1 => Session.PresentationFor(shop).State == RoomVisualState.Quiet,
                    2 => Session.RetailOrders.Any(o => o.Status == FoodOrderStatus.Browsing),
                    _ => Session.RetailOrders.Any(o => o.Status == FoodOrderStatus.Serving)
                };
                while (!Ready() && Session.Tick < 43000) Session.Step();
                if (!Ready()) throw new InvalidOperationException("Missing bookshop activity at " + i);
                var view = Session.PresentationFor(shop);
                var snap = new SubViewport { Size = new(318, 112), Disable3D = true,
                    RenderTargetUpdateMode = SubViewport.UpdateMode.Once };
                AddChild(snap);
                Canvas.VerifyOccupantAnchors();
                Canvas.QueueRedraw();
                var panel = new Control { Size = snap.Size, TextureFilter = TextureFilterEnum.Nearest };
                panel.Draw += () => Canvas.DrawRoomPortrait(panel, view);
                snap.AddChild(panel);
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                using var frame = snap.GetTexture().GetImage();
                int x = left + i * ((sheetWidth - 2 * left - 318) / 3);
                sheet.AddChild(new TextureRect { Texture = ImageTexture.CreateFromImage(frame), Position = new(x, y + 54) });
                snap.QueueFree();
                string activity = i switch { 2 => "Browsing", 3 => "At checkout", _ => view.Label };
                Title($"{Session.ClockText}   /   {activity}", x, y + 172, 23, "91e2c3");
                GD.Print($"SHOP_SAMPLE {Session.ClockText} {activity} / {view.Inside} inside, {view.OutsideQueue} waiting");
            }
            sheet.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = sheet.GetTexture().GetImage();
            if (image.SavePng("res://artifacts/shops-gallery.png") != Error.Ok)
                throw new IOException("Could not save shop gallery.");
        }
        finally
        {
            Session = original;
            SetProcess(processing);
            sheet.QueueFree();
        }
    }
}
