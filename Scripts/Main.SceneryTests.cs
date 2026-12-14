using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
namespace VerticalDistrict.Game;

public partial class Main
{
    // Keep the 52 captures identifiable when the comparison sheet is viewed on its own.
    private async Task SaveSceneryGallery(Image captures, SceneryProfile[] rows)
    {
        var sheet = new SubViewport
        {
            Size = captures.GetSize(), Disable3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Always
        };
        AddChild(sheet);
        using var texture = ImageTexture.CreateFromImage(captures);
        sheet.AddChild(new TextureRect { Texture = texture });
        void Caption(string text, int x, int y, int size, string ink)
        {
            var label = new Label { Text = text, Position = new(x,y) };
            label.AddThemeFontOverride("font",PixelHeading);
            label.AddThemeFontSizeOverride("font_size",size);
            label.AddThemeColorOverride("font_color",new Color(ink));
            sheet.AddChild(label);
        }
        Caption("VERTICAL",16,11,30,"cbebff");
        Caption("DISTRICT",16,36,30,"79d9ff");
        string[] labels = ["Morning   08:12","Midday   12:30","Local sunset","Night   22:00"];
        for (int i=0;i<labels.Length;i++)
            Caption(labels[i],208+i*422,24,31,new[]{"bbddfa","fff1b1","ffad80","bcbfff"}[i]);
        for (int i=0;i<rows.Length;i++)
        {
            int y = 80+i*164;
            Caption((i+1).ToString("00"),16,y+47,22,"77bbeb");
            Caption(_locations.Get(rows[i].Id).Name,16,y+70,27,"e5f3ff");
        }
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        using var image = sheet.GetTexture().GetImage();
        string file = rows.Length == 3 ? "scenery-pilot.png" : "scenery-gallery.png";
        if (image.SavePng("res://artifacts/"+file)!=Error.Ok) throw new IOException("Gallery output");
        sheet.QueueFree();
    }

    private async Task VerifyScenery()
    {
        static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("District scenery · " + message);
        }
        async Task Layout()
        {
            for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Canvas.SynchronizeScenery();
        }
        var flags = OS.GetCmdlineUserArgs();
        bool capture = flags.Contains("--scenery-captures");
        bool pilot = flags.Contains("--scenery-pilot");
        var window = GetWindow();
        window.Size = new(1672,940);
        await Layout();
        Check(TowerCanvas.PlazaQuarter(17*3600+3599)==24 && TowerCanvas.PlazaQuarter(18*3600)==0 &&
            TowerCanvas.PlazaQuarter(18*3600+900)==1 && TowerCanvas.PlazaQuarter(23*3600+2700)==23 &&
            TowerCanvas.PlazaQuarter(86400)==0 && TowerCanvas.PlazaQuarter(6*3600+59)==0 &&
            TowerCanvas.PlazaQuarter(6*3600+60)==24,"Central Plaza quarter-hour clock");
        var catalog = Canvas.Backgrounds;
        var rows = catalog.Profiles.Where(p => !pilot || p.Id is "tokyo" or "dubai" or "hawaii").ToArray();
        using var gallery = capture ? Image.CreateEmpty(192+4*422,80+rows.Length*164,false,Image.Format.Rgb8) : null;
        gallery?.Fill(new Color("0d1d30"));
        using var landmarks = capture && !pilot ? Image.CreateEmpty(4*328,638,false,Image.Format.Rgb8) : null;
        using var seoul = capture && !pilot ? Image.CreateEmpty(3*480,638,false,Image.Format.Rgb8) : null;
        using var shanghai = capture && !pilot ? Image.CreateEmpty(3*480,638,false,Image.Format.Rgb8) : null;
        using var newYork = capture && !pilot ? Image.CreateEmpty(1672,1280,false,Image.Format.Rgb8) : null;
        using var bay = capture && !pilot ? Image.CreateEmpty(1672,1280,false,Image.Format.Rgb8) : null;
        bay?.Fill(new Color("0d1d30"));
        using var harbour = capture && !pilot ? Image.CreateEmpty(1672,1280,false,Image.Format.Rgb8) : null;
        harbour?.Fill(new Color("0d1d30"));
        newYork?.Fill(new Color("0d1d30"));
        shanghai?.Fill(new Color("0d1d30"));
        seoul?.Fill(new Color("0d1d30"));
        landmarks?.Fill(new Color("0d1d30"));
        int count = 0;
        async Task Shot(string name, bool sceneOnly = false)
        {
            if (!capture) return;
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var whole = GetViewport().GetTexture().GetImage();
            var scale=(Vector2)whole.GetSize()/GetViewportRect().Size;
            var rect = new Rect2I((Vector2I)(Canvas.GlobalPosition * scale).Round(),(Vector2I)(Canvas.Size*scale).Floor());
            using var pixels = sceneOnly ? whole.GetRegion(rect) : whole.GetRegion(new(Vector2I.Zero,whole.GetSize()));
            if (pixels.SavePng("res://artifacts/scenery-" + name + ".png") != Error.Ok)
                throw new IOException("Unable to capture " + name);
            int column = Array.IndexOf(new[]{"morning","noon","sunset","night"},name.Split('-')[^1]);
            if (column>=0 && count<rows.Length) {
                pixels.Convert(Image.Format.Rgb8);
                if (landmarks != null && column is 1 or 3 && rows[count].Id is "tokyo" or "shanghai")
                {
                    int panel = (rows[count].Id == "tokyo" ? 0 : 2) + column/2;
                    landmarks.BlitRect(pixels,new Rect2I(panel<2?175:117,0,324,638),new Vector2I(328*panel+2,0));
                }
                if (seoul != null && column>0 && rows[count].Id=="seoul")
                    seoul.BlitRect(pixels,new Rect2I(90,0,476,638),new Vector2I(480*(column-1)+2,0));
                if (shanghai != null && column>0 && rows[count].Id=="shanghai")
                    shanghai.BlitRect(pixels,new Rect2I(90,0,476,638),new Vector2I(480*(column-1)+2,0));
                if (newYork != null && column is 1 or 3 && rows[count].Id=="new-york")
                    newYork.BlitRect(pixels,new Rect2I(0,0,1672,638),new Vector2I(0,642*(column/2)));
                if (bay != null && column is 1 or 3 && rows[count].Id=="san-francisco")
                    bay.BlitRect(pixels,new Rect2I(0,0,1672,638),new Vector2I(0,642*(column/2)));
                if (harbour != null && column is 1 or 3 && rows[count].Id=="hong-kong")
                    harbour.BlitRect(pixels,new Rect2I(0,0,1672,638),new Vector2I(0,642*(column/2)));
                pixels.Resize(418,200,Image.Interpolation.Lanczos);
                gallery!.BlitRect(pixels,new Rect2I(0,0,418,160),new Vector2I(192+422*column,80+164*count));
            }
        }
        Check(catalog.Profiles.Length == _locations.Locations.Count && _locations.Locations.Where(l => l.Id != "civic-center")
            .All(l => catalog.Profiles.Count(p => p.Id == l.Id) == 1),"Missing location");
        Check(Canvas.Backdrop.MouseFilter == MouseFilterEnum.Ignore &&
            Canvas.Backdrop.GetIndex() < Canvas.GetIndex(),"Scenery overlaps tower input");
        _runner.SetSpeed(0);
        await Layout();
        await Shot("game");
        var populated = Session.Serialize();
        var original = Canvas.CurrentSky;
        var point = Canvas.CellCenter(3,3);
        Canvas.Pan(new(-80,120));
        await Layout();
        Check(Canvas.CurrentSky == original && point != Canvas.CellCenter(3,3),"Pause stopped projection or changed sky");
        Canvas.ResetView();
        await Layout();
        foreach (var view in _views.Keys) { SelectView(view); await Layout(); }
        SelectView("None");
        Check(populated == Session.Serialize(),"Overlay navigation mutated simulation");
        _analyticsSidebar.Hide(); _analyticsProperty.Hide();
        var shared = Canvas.Backdrop.Material;
        if (capture) Canvas.Hide(); // Leave only the district visible in the comparison sheet.
        foreach (var p in rows)
        {
            Session = new GameSession(Catalog,_rules,_locations,p.Id);
            Canvas.ResetView();
            Canvas.ChangeZoom(.77f / Canvas.Zoom,new Vector2(Canvas.Size.X * .492f,Canvas.Size.Y*.8f));
            Refresh(); await Layout();
            Check(Canvas.SceneryReady && Canvas.ActiveProfile == p,p.Id + " artwork missing or incorrectly selected");
            foreach (var site in _locations.Get(p.Id).Sites)
            {
                Check(_locations.ValidateDock(p.Id,site.Id,7).Success==(p.Id=="hawaii" && site.Waterfront),"Decorative water enabled a dock");
                Check(_locations.ValidateSubway(p.Id,site.Id,7).Success==(_locations.Get(p.Id).HasOperatingSubway && site.SubwayConnection),"Decorative rail affected eligibility");
            }
            int seed = SceneryCatalog.Seed(p,"central");
            foreach (var key in catalog.Phases)
            {
                long time = 86400 + (long)(p.TimeOf(key)*3600);
                var a = catalog.Sample(p,seed,time-1,true,true);
                var b = catalog.Sample(p,seed,time+1,true,true);
                Check((a.Horizon - b.Horizon).R is > -.01f and < .01f && a.Light.DistanceTo(b.Light)<.005f
                    && a.Climate.DistanceTo(b.Climate)<.005f,"Clock jump in " + p.Id + " " + key.Name);
            }
            foreach (var (hour,label) in new (float,string)[] { (8.2f,"morning"),(12.5f,"noon"),(p.Sunset,"sunset"),(22,"night") })
            {
                Session.Advance((int)(hour*3600)-Session.ClockOriginSeconds-(int)Session.Tick);
                Refresh(); await Layout();
                Check(Canvas.CurrentSky == catalog.Sample(p,seed,Session.Tick+Session.ClockOriginSeconds,true,true),p.Id + " wrong phase");
                if(label is "sunset" or "night")
                {
                    var before = Canvas.CurrentSky;
                    Session = GameSession.Deserialize(Catalog,_rules,_locations,Session.Serialize());
                    Canvas.SynchronizeScenery();
                    Check(Canvas.CurrentSky == before,"Reload shifted " + p.Id);
                }
                await Shot(p.Id+"-"+label,true);
            }
            count++;
            GD.Print($"SCENERY_PROFILE {p.Id} · 4 phases, saved sunset and night");
        }
        if (capture) { Canvas.Show(); await SaveSceneryGallery(gallery!,rows); }
        if (landmarks != null) Check(landmarks.SavePng("res://artifacts/scenery-towers.png")==Error.Ok,"Landmark output");
        if (seoul != null) Check(seoul.SavePng("res://artifacts/scenery-seoul.png")==Error.Ok,"Seoul output");
        if (shanghai != null) Check(shanghai.SavePng("res://artifacts/scenery-shanghai.png")==Error.Ok,"Shanghai output");
        if (newYork != null) Check(newYork.SavePng("res://artifacts/scenery-new-york.png")==Error.Ok,"New York output");
        if (bay != null) Check(bay.SavePng("res://artifacts/scenery-bay.png")==Error.Ok,"Golden Gate output");
        if (harbour != null) Check(harbour.SavePng("res://artifacts/scenery-hong-kong.png")==Error.Ok,"Hong Kong output");
        if (!pilot) Check(count == _locations.Locations.Count,"Missing art");
        Check(Canvas.Backdrop.GetParent().GetChildren().Count(n => n.Name == "DistrictScenery") == 1
            && Canvas.Backdrop.Material == shared,"Repeated loads accumulated scenery controls");
        Session = GameSession.Deserialize(Catalog,_rules,_locations,populated);
        ClearEntitySelection(); Canvas.ResetView(); Refresh(); await Layout();
        populated = Session.Serialize();
        var room = World.Rooms.First(r => r.DefinitionId=="office" && r.X==12);
        foreach (bool down in new[] {true,false})
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex=MouseButton.Left, Pressed=down,
                Position=Canvas.GlobalPosition+Canvas.CellCenter(room.X+1,room.Floor)-new Vector2(0,20*Canvas.Zoom) },true);
        await Layout();
        Check(SelectedId==room.Id,$"Room input resolved to room {SelectedId} person {SelectedPersonId} instead of room {room.Id}");
        Check(Session.Serialize()==populated,"Room selection changed gameplay");
        _analyticsSidebar.Show(); _analyticsProperty.Show();
        ShowSidebarHome(true);
        foreach (string view in _views.Keys) { SelectView(view); await Layout(); }
        ShowSidebarHome(false); SelectView("None");
        Check(Session.Serialize()==populated,"Directory or overlay changed the paused tower");
        await Layout();
        var frozen=Canvas.CurrentSky;
        Check(frozen==original,"A menu reshuffled the sky");
        using var paused = capture ? GetViewport().GetTexture().GetImage() : null;
        await Layout();
        if (capture)
        {
            using var next = GetViewport().GetTexture().GetImage();
            var sample = new Rect2I(229,105,154,499);
            using var a = paused!.GetRegion(sample);
            using var b = next.GetRegion(sample);
            Check(a.GetData().SequenceEqual(b.GetData()),"Paused environmental pixels changed");
        }
        foreach (int speed in new[] {1,2,4,0})
        {
            long start = Session.Tick;
            var stepper = new FixedStepRunner(_rules);
            stepper.SetSpeed(speed);
            stepper.Advance(1,Session.Step);
            await Layout();
            Check(Session.Tick-start == speed*_rules.GameSecondsPerRealSecond,"Unexpected time advance");
            Check((speed==0) == (Canvas.CurrentSky.Drift==frozen.Drift),"Wrong effect speed");
            frozen=Canvas.CurrentSky;
        }
        Check(ConstructionWorld.MaxFloor == 249 && World.SiteWidth==256,"Changed construction grid");
        // Exercise both plot extremes and two different above-ground heights, including
        // the highest buildable floor. Actual tower rendering and input continue normally.
        _analyticsSidebar.Hide(); _analyticsProperty.Hide();
        window.Size=new(2560,1080); await Layout();
        Canvas.ChangeZoom(.001f);
        Canvas.Pan(new(99999,0)); await Layout();
        Check(Canvas.Backdrop.Size.IsEqualApprox(Canvas.Size) && Canvas.SceneryGround==Canvas.GridCorner(0,0).Y,"Overview alignment");
        await Shot("overview",true);
        Canvas.ChangeZoom(100);
        Canvas.Pan(new(99999,0)); await Layout();
        float left=Canvas.GridCorner(0,0).X;
        await Shot("west",true);
        Canvas.Pan(new(-99999,0)); await Layout();
        Check(left-Canvas.GridCorner(0,0).X>256*27,"Horizontal boundary travel failed");
        await Shot("east",true);
        Canvas.Pan(new(0,-99999)); await Layout();
        Check(Canvas.SceneryGround<0 && !Canvas.Backdrop.Visible,"Sky visible from underground");
        await Shot("basement",true);
        window.Size=new(1280,720); await Layout();
        Canvas.ResetView();
        Canvas.Pan(new(0,107*64*Canvas.Zoom)); await Layout();
        Check(Canvas.SceneryGround>Canvas.Size.Y+900,"Floating city at 107F");
        await Shot("upper",true);
        Canvas.Pan(new(0,99999)); await Layout();
        Check(Canvas.SceneryGround>249*64*Canvas.Zoom && Canvas.CurrentSky==frozen,"Floor 250 alignment");
        await Shot("summit",true);
        window.Size=new(1672,940); await Layout();
        // Begin a real rainy period, advance across the weather blend, then pause
        // and move the camera. The forecast and motion phases must survive reloading.
        Session=new GameSession(Catalog,_rules,_locations,"tokyo");
        Canvas.ResetView();
        var tokyo=catalog.Profiles.First(p=>p.Id=="tokyo");
        int locationSeed=SceneryCatalog.Seed(tokyo,"central");
        int blend=Enumerable.Range(Session.ClockOriginSeconds/60,48*60)
            .First(n=>SceneryCatalog.Conditions(tokyo,locationSeed,n*60).Z is >.22f and <.85f);
        Session.Advance(blend*60-Session.ClockOriginSeconds);
        Refresh(); await Layout();
        var shower=Canvas.CurrentSky;
        var save=Session.Serialize();
        Canvas.Pan(new(-220,42)); await Layout();
        Check(shower==Canvas.CurrentSky,"Camera advanced rain");
        Session=GameSession.Deserialize(Catalog,_rules,_locations,save);
        Canvas.ResetView(); await Layout();
        Check(shower==Canvas.CurrentSky,"Weather blend failed to load");
        await Shot("rain",true);
        Canvas.SceneryEffectsDisabled=true;
        await Layout();
        Check(Canvas.CurrentSky.Climate.Z==0 && Canvas.CurrentSky.Drift==Vector4.Zero,"Disabled effects moved");
        Canvas.SceneryEffectsDisabled=false;
        await Layout();
        Check(shower==Canvas.CurrentSky,"Re-enabling effects changed the weather");
        // Same physical input in identical sessions with a static and a moving sky.
        string? reference = null;
        foreach (bool disabled in new[]{true,false})
        {
            Canvas.SceneryEffectsDisabled=disabled;
            Session=GameSession.Deserialize(Catalog,_rules,_locations,save);
            Check(Session.BuildRoom("lobby",0,0).Success,"Lobby placement failed");
            Session.Advance(120); await Layout();
            reference??=Session.Serialize();
            Check(Session.Serialize()==reference,"Scenery altered gameplay");
        }
        GD.Print($"SCENERY_SMOKE_PASS: {count} locations, day cycle, camera, pause, overlays, weather, repeated loads and gameplay isolation.");
    }
}
