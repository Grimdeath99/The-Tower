using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    internal void SampleRoomClock(double seconds) => _decorSeconds = seconds;
}

public partial class Main
{
    // Opt-in gallery. Capture the inspector renderer with actual occupants
    // held in place while the room animation clock runs for three seconds.
    private async Task CaptureRoomMotion()
    {
        SetProcess(false);
        Canvas.SetProcess(false);
        Session = LocalTowerScenario.Furnished(Catalog, _rules, _locations);
        _runner.SetSpeed(0);
        const string cafe = "local-seoul-cafe-1", office = "local-tokyo-office-1",
            store = "local-tokyo-shop-1", hotel = "local-tokyo-hotel-1",
            install = "local-osaka-restaurant-1", home = "studio";
        RoomPresentation View(string id) =>
            Session.PresentationFor(World.Rooms.Single(r => r.DefinitionId == id).Id);
        static void Build(CommandResult result)
        {
            if (!result.Success) throw new InvalidOperationException(result.Message);
        }
        Build(Session.BuildRoom(cafe, 6, 1));
        Build(Session.SetOpen(View(store).Room.Id, false));
        Session.Advance(9 * 3600 - Session.ClockOriginSeconds);
        while ((View(office).SpriteState != RoomVisualState.Busy ||
                View(cafe).SpriteState != RoomVisualState.SomePeople) && Session.Hour < 13)
            Session.Advance(30);
        Build(Session.BuildRoom(home, 0, 3));
        Build(Session.BuildRoom(install, 6, 2));
        Canvas.ChangeZoom(1.7f / Canvas.Zoom);
        FramePlacement(12, 4);
        Refresh();
        Canvas.QueueRedraw();
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);

        var sheet = new SubViewport { Size = new(1080, 770), Disable3D = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled };
        AddChild(sheet);
        void Box(int x, int y, int w, int h, string color) =>
            sheet.AddChild(new ColorRect { Color = new(color), Position = new(x,y), Size = new(w,h) });
        void Title(string text, int x, int y, int size, string ink, bool right = false)
        {
            var label = new Label { Text = text, Position = new(x - (right ?
                HeadingFont.GetStringSize(text, fontSize: size).X : 0), y) };
            label.AddThemeFontOverride("font", HeadingFont);
            label.AddThemeFontSizeOverride("font_size", size);
            label.AddThemeColorOverride("font_color", new Color(ink));
            sheet.AddChild(label);
        }
        Box(0,0,1080,770,"0b1725");
        Box(24,21,6,29,"62e0be");
        Title("VERTICAL DISTRICT", 42, 13, 30, "f3f5ff");
        Title("ROOM ANIMATIONS", 1056, 21, 20, "a4c5dc", true);
        var panels = new List<Control>();
        void Card(string id, RoomVisualState state, string status, string tint)
        {
            var view = View(id);
            // Extend the brief fit-out pose to the full length of this loop.
            if (id == install) view = view with { State = RoomVisualState.Construction };
            GD.Print($"MOTION_SAMPLE {id} {Session.ClockText} {view.SpriteState} {view.Inside} inside");
            if (view.SpriteState != state) throw new InvalidOperationException($"Expected {state} in {id}.");
            int x = 24 + panels.Count % 2 * 524, y = 68 + panels.Count / 2 * 230;
            Box(x, y, 508, 218, "15293d");
            Title(Catalog.Get(id).Name, x + 15, y + 6, 19, "e3eef7");
            Title(status, x + 493, y + 8, 16, tint, true);
            int width = (Catalog.Get(id).Width * 27 - 3) * 3;
            var panel = new Control { Position = new(x + (508-width)/2, y + 38), Size = new(width,168),
                TextureFilter = TextureFilterEnum.Nearest };
            panel.Draw += () => Canvas.DrawRoomPortrait(panel, view);
            sheet.AddChild(panel);
            panels.Add(panel);
        }
        Card(office, RoomVisualState.Busy, "BUSY", "7febbc");
        Card(cafe, RoomVisualState.SomePeople, "SOME PEOPLE", "84d5f8");
        Card(install, RoomVisualState.Construction, "CONSTRUCTION", "f9be70");
        Card(store, RoomVisualState.Closed, "CLOSED", "f49992");
        Card(hotel, RoomVisualState.Vacant, "VACANT", "c6b5fb");
        Card(home, RoomVisualState.Vacant, "VACANT", "c6b5fb");

        string folder = ProjectSettings.GlobalizePath("res://.build/motion-proof");
        Directory.CreateDirectory(folder);
        for (int i = 0; i < 36; i++)
        {
            Canvas.SampleRoomClock(i / 12d + .001);
            foreach (var panel in panels) panel.QueueRedraw();
            sheet.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = sheet.GetTexture().GetImage();
            if (image.SavePng(Path.Combine(folder, $"frame-{i:D2}.png")) != Error.Ok)
                throw new IOException("Unable to capture room animation.");
        }
        sheet.QueueFree();
        GD.Print("ROOM_MOTION_CAPTURE_PASS: 36 frames, six rooms and five states.");
    }
}
