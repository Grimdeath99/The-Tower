using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    // Sample one real fixed step per frame. The desktop capture path is opt-in,
    // separate from the headless checks and the player's district and saves.
    private async Task CaptureOpeningShift()
    {
        var saved = Session;
        var clock = _runner;
        bool processing = IsProcessing();
        try
        {
            SetProcess(false);
            Session = InhabitedScenario.Create(Catalog, _rules, _locations);
            _runner = new FixedStepRunner(_rules);
            Session.Advance(284);
            Canvas.ChangeZoom(2 / Canvas.Zoom);
            var store = World.Rooms.Single(r => r.DefinitionId == "shop");
            int rightEdge = store.X + World.RoomWidth(store);
            FramePlacement((8 + rightEdge) / 2, 1);
            var folder = ProjectSettings.GlobalizePath("res://artifacts/room-motion");
            Directory.CreateDirectory(folder);
            var seen = new HashSet<RoomVisualState>();
            var office = World.Rooms.Single(r => r.DefinitionId == "office");
            for (int i = 0; i < 128; i++)
            {
                if (i > 0) _runner.Advance(1d / _rules.GameSecondsPerRealSecond, Session.Step);
                seen.Add(Session.PresentationFor(office.Id).State);
                Refresh();
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                using var frame = GetViewport().GetTexture().GetImage();
                var scale = (Vector2)frame.GetSize() / GetViewportRect().Size;
                var corner = (Canvas.GlobalPosition + Canvas.GridCorner(8, 3)) * scale;
                var size = (Canvas.GridCorner(rightEdge, 0) - Canvas.GridCorner(8, 3)) * scale;
                using var cutaway = frame.GetRegion(new((Vector2I)corner.Round(), (Vector2I)size.Round()));
                if (cutaway.SavePng(Path.Combine(folder, $"frame-{i:D3}.png")) != Error.Ok)
                    throw new IOException("Opening shift frame capture failed.");
            }
            if (!seen.SetEquals([RoomVisualState.Vacant, RoomVisualState.Quiet, RoomVisualState.SomePeople, RoomVisualState.Busy]))
                throw new InvalidOperationException("The recorded office skipped an arrival state.");
            GD.Print("ROOM_MOTION_PASS: 128 frames from 07:59 through the first two elevator trips.");
        }
        finally
        {
            Session = saved;
            _runner = clock;
            SetProcess(processing);
            Canvas.ChangeZoom(1.8f / Canvas.Zoom);
            FramePlacement(15, 1);
        }
    }

    // Keep the gallery's stores and lobby on G. The station occupies three
    // supported basement levels with a separate public staircase to its door.
    private void BuildGallerySubway()
    {
        static void Must(CommandResult result)
        {
            if (!result.Success) throw new InvalidOperationException(result.Message);
        }
        var station = Catalog.Get("subway");
        const int door = 10;
        for (int level = -1; level >= -station.Height; level--)
        {
            Must(Session.BuildFloorSpan(level, 0, door + station.Width + 2));
            Must(Session.Transport.BuildStair(level, door - PlacementWidth("stair"), _rules.StairCostMinor));
        }
        Must(Session.BuildRoom(station.Id, door, -station.Height));
    }

    // Optional visual regression sheet. Every panel is sampled from an ordinary
    // session, with the same commands, arrival schedules and occupancy as gameplay.
    private async Task CaptureRoomGallery()
    {
        const int rowHeight = 209;
        // Keep all three one-floor interiors at the same integer pixel scale.
        int PanelWidth(string id) => (Catalog.Get(id).Width * 27 - 3) * 3;
        int shopX = 28 + PanelWidth("office") + 21;
        int cafeX = shopX + PanelWidth("shop") + 23;
        var sheet = new SubViewport { Size = new(cafeX + PanelWidth("cafe") + 54, 930), Disable3D = true,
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
        Title("VERTICAL  DISTRICT", 28, 12, 32, "8cdbff");
        Title("ROOM ACTIVITY", sheet.Size.X - 206, 15, 25, "efbf7b");
        ClearEntitySelection();
        var original = Session;
        try
        {
            foreach (string id in new[] { "office", "shop", "cafe" })
            {
                bool office = id == "office";
                int width = PanelWidth(id);
                int x = office ? 28 : id == "shop" ? shopX : cafeX;
                Title(Catalog.Get(id).Name, x, 54, 29, "edf4ff");
                if (office) Session = InhabitedScenario.Create(Catalog, _rules, _locations);
                else
                {
                    Session = new GameSession(Catalog, _rules, _locations, "tokyo", "transit", sandbox: true);
                    void Must(CommandResult result)
                    {
                        if (!result.Success) throw new InvalidOperationException(result.Message);
                    }
                    Must(Session.BuildLobby(0, 0, 6, 1));
                    Must(Session.BuildRoom(id, 12, 0));
                    BuildGallerySubway();
                }
                var room = World.Rooms.Single(r => r.DefinitionId == id);
                if (id == "cafe" && !Session.SetStaff(room.Id, 3).Success)
                    throw new InvalidOperationException("Unable to staff the café.");
                // Lower part of each column is the same business as people arrive.
                RoomVisualState[] wanted = [office ? RoomVisualState.Vacant : RoomVisualState.Closed,
                    RoomVisualState.Quiet, RoomVisualState.SomePeople, RoomVisualState.Busy];
                for (int i = 0; i < wanted.Length; i++)
                {
                    RoomPresentation view = Session.PresentationFor(room.Id);
                    bool Ready() => view.State == wanted[i] &&
                        (i != 3 || (office ? view.Inside == 8 : id == "cafe" ? view.Inside >= 5 : view.Inside + view.OutsideQueue >= 4)) &&
                        (i != 2 || view.Inside > 0 && view.OutsideQueue == 0);
                    while (!Ready() && Session.Tick < 43000)
                    {
                        Session.Step();
                        view = Session.PresentationFor(room.Id);
                    }
                    if (!Ready()) throw new InvalidOperationException($"No {wanted[i]} sample for {id}.");
                    GD.Print($"ROOM_SAMPLE {id} {Session.ClockText} {view.State} {view.Inside} + {view.OutsideQueue}");
                    Canvas.QueueRedraw();
                    await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                    int y = 93 + i * rowHeight;
                    var snap = new SubViewport { Size = new(width, 168), Disable3D = true,
                        RenderTargetUpdateMode = SubViewport.UpdateMode.Once };
                    AddChild(snap);
                    var panel = new Control { Size = snap.Size, TextureFilter = TextureFilterEnum.Nearest };
                    panel.Draw += () => Canvas.DrawRoomPortrait(panel, view);
                    snap.AddChild(panel);
                    await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                    using var frame = snap.GetTexture().GetImage();
                    sheet.AddChild(new TextureRect { Texture = ImageTexture.CreateFromImage(frame), Position = new(x, y) });
                    snap.QueueFree();
                    string line = view.Label + $"   /   {view.Inside} inside";
                    if (view.OutsideQueue > 0) line += $"   /   {view.OutsideQueue} waiting";
                    Title(line, x, y + 170, 23, i == 3 ? "80e5bc" : "c1d9ea");
                }
            }
            sheet.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = sheet.GetTexture().GetImage();
            if (image.SavePng("res://artifacts/rooms-gallery.png") != Error.Ok)
                throw new IOException("Could not save room gallery.");
        }
        finally { Session = original; sheet.QueueFree(); }
    }
}
