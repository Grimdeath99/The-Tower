using Godot;
using System.Security.Cryptography;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private void VerifyBroadcastOfficeSprites(FacilityDefinition d, RoomPresentation fixture, Action<bool, string> check)
    {
        var office = d.Office!;
        var cells = new HashSet<(Texture2D, Rect2)>();
        var artwork = new HashSet<string>();
        bool inspectPixels = OS.HasFeature("editor") && DisplayServer.GetName() != "headless";
        void CheckAnimation(Texture2D frame, string label)
        {
            var region = (AtlasTexture)frame;
            check(cells.Add((region.Atlas, region.Region)), $"Repeated broadcast frame in {label}.");
            // External PNG replacements may intentionally contain identical frames.
            if (!inspectPixels) return;
            using var image = frame.GetImage();
            check(artwork.Add(Convert.ToHexString(SHA256.HashData(image.GetData()))),
                $"Repeated broadcast artwork in {label}.");
        }

        (RoomVisualState Visual, string Key)[] states = [
            (RoomVisualState.Construction, "construction"), (RoomVisualState.Vacant, "vacant"),
            (RoomVisualState.Closed, "closed"), (RoomVisualState.Quiet, "quiet"),
            (RoomVisualState.SomePeople, "some"), (RoomVisualState.Busy, "busy")
        ];
        for (int style = 0; style < 5; style++)
        {
            int x = style * d.Width;
            var room = fixture.Room with { X = x, Floor = 0 };
            check(OfficeArt.Style(office, x, 0) == style &&
                Canvas.RoomPreview(d, x, 0) == OfficeArt.Interior(office, 0, "quiet", style),
                $"Broadcast placement preview at bay {x}.");
            foreach (var (visual, key) in states)
            {
                var live = Canvas.RoomArtwork(fixture with { Room = room, State = visual });
                bool matches = false;
                for (int phase = 0; phase < 4; phase++)
                {
                    var tower = OfficeArt.Interior(office, phase, key, style);
                    var menu = OfficeArt.Preview(d, phase, key, style);
                    check(tower.GetSize() == new Vector2(267, 120) && menu.GetSize() == new Vector2(400, 96),
                        $"Broadcast dimensions for layout {style}, {key}, phase {phase}.");
                    if (key == "quiet") CheckAnimation(tower, $"tower layout {style}, phase {phase}");
                    if (key == "busy") CheckAnimation(menu, $"menu layout {style}, phase {phase}");
                    matches |= live == tower;
                }
                check(matches, $"Broadcast layout {style} lost its live {key} sprite.");
            }
        }
        check(Canvas.RoomPreview(d, 0, 1) == Canvas.RoomPreview(d, 2 * d.Width, 0) &&
            Canvas.RoomPreview(d, 5 * d.Width, 0) == Canvas.RoomPreview(d, 0, 0),
            "Broadcast preview floor offset and wrapping.");
        GD.Print("BROADCAST_OFFICE_SPRITES_PASS: five layouts, six room states and four animation phases in both sizes.");
    }

    private async Task SaveBroadcastOfficeGallery()
    {
        var d = Catalog.Get("office-media-duplex");
        string[] names = ["Newsroom", "Weather", "Sports", "Finance", "World Desk"];
        const int margin = 30, gap = 24, top = 120, towerWidth = 267 * 2, rowHeight = 120 * 2;
        const int right = margin + towerWidth + gap, width = right + 400 * 2 + margin;
        const int label = rowHeight - 96 * 2;
        int height = top + names.Length * (rowHeight + gap) - gap + margin;
        using var sheet = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        sheet.Fill(new Color("081422"));
        sheet.FillRect(new(margin, 68, width - margin * 2, 2), new Color("35536c"));
        static int Y(int i) => top + i * (rowHeight + gap);
        void Place(Texture2D texture, int x, int y)
        {
            using var art = texture.GetImage();
            art.Resize(art.GetWidth() * 2, art.GetHeight() * 2, Image.Interpolation.Nearest);
            sheet.BlitRect(art, new(Vector2I.Zero, art.GetSize()), new(x, y));
        }
        for (int i = 0; i < names.Length; i++)
        {
            Place(OfficeArt.Interior(d.Office!, 2, "quiet", i), margin, Y(i));
            sheet.FillRect(new(right, Y(i), width - right - margin, label), new Color("12273e"));
            Place(OfficeArt.Preview(d, 2, "busy", i), right, Y(i) + label);
        }
        await SaveCaptionedSheet(sheet, "broadcast-offices.png", caption =>
        {
            caption("BROADCAST OFFICE", margin, 6, 54, "fff5df");
            const string brand = "VERTICAL DISTRICT";
            caption(brand, width - margin - Mathf.CeilToInt(PixelHeading.GetStringSize(brand, fontSize: 36).X),
                17, 36, "75deef");
            caption("TOWER   /   WITHOUT STAFF", margin, 78, 28, "a9c7e4");
            caption("BUILD MENU   /   FULL STAFF", right, 78, 28, "a9c7e4");
            for (int i = 0; i < names.Length; i++)
            {
                caption($"{i + 1:00}", right + 14, Y(i) + 7, 30, "75deef");
                caption(names[i], right + 57, Y(i) + 3, 36, "e3f1ff");
            }
        });
    }

    // Optional screenshot fixture. This runs only at the end of the room test.
    private async Task CaptureBroadcastDistrict()
    {
        static void Build(CommandResult result)
        {
            if (!result.Success) throw new InvalidOperationException(result.Message);
        }
        Session = new GameSession(Catalog, _rules, _locations, sandbox: true);
        Build(Session.BuildLobby(0, 0, 18, 1));
        Build(Session.BuildRoom("cafe", 18, 0));
        Build(Session.BuildRoom("shop", 22, 0));
        Build(Session.BuildRoom("service-room", 26, 0));
        Build(Session.BuildRoom("service-room", 29, 0));
        Build(Session.BuildRoom("utility-room", 32, 0));
        for (int level = 1; level <= 6; level++)
        {
            Build(Session.BuildFloorSpan(level, 0, 36));
            Build(Session.Transport.BuildStair(level - 1, 4, _rules.StairCostMinor));
        }
        Build(Session.Transport.InstallBank(new BankDefinition(1, 2, 0, 6, Enumerable.Range(0, 7).ToArray()),
            _rules.ElevatorCostMinor));
        foreach (int floor in new[] { 1, 5 })
            for (int x = 6; x < 36; x += 10)
                Build(Session.BuildRoom("office-media-duplex", x, floor));
        for (int floor = 3; floor <= 4; floor++)
            for (int x = 6; x < 36; x += 5)
                Build(Session.BuildRoom("office", x, floor));
        ResetSessionView();
        _runner.SetSpeed(0);
        Session.Advance(86400 + 6 * 3600 + 40 * 60 - Session.ClockOriginSeconds);
        ShowSidebarHome(false);
        SetTool("select");
        SelectedId = RoomAt(6, 5)!.Id;
        Canvas.ChangeZoom(1.0f / Canvas.Zoom);
        Canvas.Pan(new Vector2(Canvas.Size.X * .44f, Canvas.Size.Y * .49f) - Canvas.CellCenter(18, 3));
        _statusPanel.Hide();
        Refresh();
        for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        _statusPanel.Hide();
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        using var image = GetViewport().GetTexture().GetImage();
        if (image.SavePng("res://artifacts/broadcast-tower.png") != Error.Ok)
            throw new InvalidOperationException("Broadcast tower capture failed.");
    }
}
