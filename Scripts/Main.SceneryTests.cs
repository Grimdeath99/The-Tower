using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
namespace VerticalDistrict.Game;

public partial class Main
{
    private delegate void SceneryCaption(string text,int x,int y,int size,string ink);

    private async Task SaveCaptionedSheet(Image captures, string file, Action<SceneryCaption> annotate)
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
        annotate(Caption);
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        using var image = sheet.GetTexture().GetImage();
        if (image.SavePng("res://artifacts/"+file)!=Error.Ok) throw new IOException("Gallery output");
        sheet.QueueFree();
    }

    private static void CaptionSceneryPhases(SceneryCaption caption,int x,int y,int stride,int size)
    {
        string[] labels = ["Morning   08:12","Midday   12:30","Local sunset","Night   22:00"];
        string[] colors = ["bbddfa","fff1b1","ffad80","bcbfff"];
        for (int i=0;i<labels.Length;i++) caption(labels[i],x+i*stride,y,size,colors[i]);
    }

    // Keep the 52 captures identifiable when the comparison sheet is viewed on its own.
    private Task SaveSceneryGallery(Image captures, SceneryProfile[] rows)
    {
        string file = rows.Length == 3 ? "scenery-pilot.png" : "scenery-gallery.png";
        return SaveCaptionedSheet(captures,file,Caption =>
        {
            Caption("VERTICAL",16,11,30,"cbebff");
            Caption("DISTRICT",16,36,30,"79d9ff");
            CaptionSceneryPhases(Caption,208,24,422,31);
            for (int i=0;i<rows.Length;i++)
            {
                int y = 80+i*164;
                Caption((i+1).ToString("00"),16,y+47,22,"77bbeb");
                Caption(_locations.Get(rows[i].Id).Name,16,y+70,27,"e5f3ff");
            }
        });
    }

    // Use the two actual in-game renders with the foreground and shader intact.
    // Every close-up is enlarged by the same integer factor.
    private async Task SaveResortGallery(Image strip,int edge)
    {
        (string Name,string Height,int Left,int Width)[] resorts = [
            ("Excalibur","261 FT",307,143),
            ("New York-New York","529 FT",450,199),
            ("Rio Las Vegas","423 / 242 FT",999,134),
            ("Treasure Island","368 FT",1587,108),
            ("Trump International","622 FT",TowerCanvas.TrumpX-55,110),
            ("SAHARA Las Vegas","254 / 151 FT",2415,122)
        ];
        const int pad = 4, title = 40, height = 212;
        int width = pad + resorts.Sum(r => r.Width+pad);
        using var details = Image.CreateEmpty(width,title+2*(height+pad),false,Image.Format.Rgb8);
        details.Fill(new Color("0d1d30"));
        int x = pad;
        foreach (var resort in resorts)
        {
            for (int i=0;i<2;i++)
                details.BlitRect(strip,new Rect2I(resort.Left-edge,596-height+i*600,resort.Width,height),
                    new Vector2I(x,title+i*(height+pad)));
            x += resort.Width+pad;
        }
        details.Resize(width*2,details.GetHeight()*2,Image.Interpolation.Nearest);
        await SaveCaptionedSheet(details,"scenery-las-vegas-resorts.png",caption =>
        {
            int u = pad*2;
            foreach (var resort in resorts)
            {
                caption(resort.Name,u+6,7,30,"e5f3ff");
                caption(resort.Height,u+6,43,22,"77bbeb");
                u += (resort.Width+pad)*2;
            }
        });
    }

    // Record a full display cycle from the Las Vegas viewport. At normal
    // speed five simulated seconds per sample gives 12 frames per second.
    private async Task CheckDisplay(string name, bool record, Rect2I cropArea, int shows, params Rect2I[] screens)
    {
        async Task<byte[]> Frame()
        {
            Canvas.SynchronizeScenery();
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var whole = GetViewport().GetTexture().GetImage();
            var origin = (Vector2I)Canvas.GlobalPosition.Round();
            using var crop = whole.GetRegion(new Rect2I(origin+cropArea.Position,cropArea.Size));
            crop.Convert(Image.Format.Rgb8);
            return crop.GetData();
        }

        // Restrict comparisons to screen interiors so passing cars cannot
        // masquerade as animation. The test runner keeps the session paused.
        int Changes(byte[] a, byte[] b, Rect2I screen)
        {
            int changes = 0;
            for (int y=screen.Position.Y;y<screen.End.Y;y++)
            for (int x=screen.Position.X;x<screen.End.X;x++)
            {
                int i=(cropArea.Size.X*y+x)*3;
                if (Math.Abs(a[i]-b[i])+Math.Abs(a[i+1]-b[i+1])+Math.Abs(a[i+2]-b[i+2])>16) changes++;
            }
            return changes;
        }
        void Stable(byte[] a, byte[] b, int tolerance, string action)
        {
            foreach(var screen in screens)
                if(Changes(a,b,screen)>tolerance)
                    throw new InvalidOperationException($"{name} changed {action} on {screen}");
        }
        var original=Session.Serialize();
        var first=await Frame();
        Stable(first,await Frame(),0,"while paused");
        Canvas.SceneryEffectsDisabled=true;
        var still=await Frame();
        Session.Advance(120);
        Stable(still,await Frame(),4,"in still mode");
        Canvas.SceneryEffectsDisabled=false;
        Session=GameSession.Deserialize(Catalog,_rules,_locations,original);
        Stable(first,await Frame(),0,"on reload");

        string path=$"res://artifacts/{name}-reel.rgb";
        using var output=record ? Godot.FileAccess.Open(path,Godot.FileAccess.ModeFlags.Write) : null;
        if (record && output==null) throw new IOException("Cannot create "+path);
        for (int show=0;show<shows;show++)
        {
            byte[] start=await Frame();
            for(int seconds=0;seconds<600;seconds+=record ? 5 : 120)
            {
                byte[] frame=seconds==0 ? start : await Frame();
                if (seconds==120)
                    foreach(var screen in screens)
                        if (Changes(start,frame,screen)<Math.Min(200,screen.Size.X*screen.Size.Y/12))
                            throw new InvalidOperationException($"Static {name} programme {show} on {screen}");
                output?.StoreBuffer(frame);
                Session.Advance(record ? 5 : 120);
            }
        }
        Session=GameSession.Deserialize(Catalog,_rules,_locations,original);
        Canvas.SynchronizeScenery();
        GD.Print($"{name.ToUpperInvariant().Replace('-','_')}_PASS: {shows} programmes, {screens.Length} screen(s), pause, still mode, load and replay.");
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
        Check(TowerCanvas.SphereShow(0,true)==TowerCanvas.SphereShow(86400,true) &&
            TowerCanvas.SphereShow(2280,true)==0 && TowerCanvas.SphereShow(0,false)<0,"Sphere clock");
        Check(TowerCanvas.ResortsFrame(0,true)==TowerCanvas.ResortsFrame(86400,true) &&
            TowerCanvas.ResortsFrame(1799,true)==359 && TowerCanvas.ResortsFrame(1800,true)==0 &&
            TowerCanvas.ResortsFrame(600,true)==120 && TowerCanvas.ResortsFrame(600,false)==0,"Resorts World clock");
        Check(TowerCanvas.VegasSignFrame(0,true)==0 && TowerCanvas.VegasSignFrame(4,true)==0 &&
            TowerCanvas.VegasSignFrame(5,true)==1 && TowerCanvas.VegasSignFrame(120,true)==24 &&
            TowerCanvas.VegasSignFrame(599,true)==119 && TowerCanvas.VegasSignFrame(600,true)==0 &&
            TowerCanvas.VegasSignFrame(86400,true)==0 && TowerCanvas.VegasSignFrame(120,false)==-1,
            "Las Vegas welcome sign clock");
        Check(TowerCanvas.GuitarShow(0,true)==TowerCanvas.GuitarShow(86400,true) &&
            TowerCanvas.GuitarShow(600,true)==1 && TowerCanvas.GuitarShow(1200,true)==2 &&
            TowerCanvas.GuitarShow(1799,true) is > 2.99f and < 3f && TowerCanvas.GuitarShow(1800,true)==0 &&
            TowerCanvas.GuitarShow(600,false)<0,"Hard Rock clock");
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
        const int stripWidth = TowerCanvas.StripWidth;
        const int stripEdge = TowerCanvas.StripEdge - TowerCanvas.WelcomeSpan;
        using var strip = capture && !pilot ? Image.CreateEmpty(stripWidth,1196,false,Image.Format.Rgb8) : null;
        // Keep all four lighting phases on one native grid before enlarging.
        const int hotelWidth = 128, hotelHeight = 252, gap = 4, title = 22;
        // Use the very same crop as the animated preview for the four light phases.
        var signArea = new Rect2I(2,461,128,160);
        using var welcome = strip == null ? null : Image.CreateEmpty(
            4*(signArea.Size.X+gap)+gap,title+signArea.Size.Y+gap,false,Image.Format.Rgb8);
        welcome?.Fill(new Color("0d1d30"));
        using var fontainebleau = strip == null ? null : Image.CreateEmpty(
            4*(hotelWidth+gap)+gap,title+hotelHeight+gap,false,Image.Format.Rgb8);
        fontainebleau?.Fill(new Color("0d1d30"));
        strip?.Fill(new Color("0d1d30"));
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
                if (welcome != null && rows[count].Id=="las-vegas")
                    welcome.BlitRect(pixels,signArea,new Vector2I(gap+column*(signArea.Size.X+gap),title));
                if (fontainebleau != null && rows[count].Id=="las-vegas")
                    fontainebleau.BlitRect(pixels,new Rect2I(TowerCanvas.FontainebleauX-stripEdge-hotelWidth/2,
                        638-hotelHeight,hotelWidth,hotelHeight),new Vector2I(gap+column*(hotelWidth+gap),title));
                if (strip != null && column is 1 or 3 && rows[count].Id=="las-vegas")
                {
                    strip.BlitRect(pixels,new Rect2I(0,42,stripWidth,596),new Vector2I(0,600*(column/2)));
                    // Compare the beam with the sky beside it, using the same snapped
                    // coordinates as the shader. Test the cap and the sky above the art.
                    var material = (ShaderMaterial)Canvas.Backdrop.Material;
                    var layout = material.GetShaderParameter("layout_px").AsVector4();
                    float dx = material.GetShaderParameter("shift_x").AsVector4().Z;
                    Check(pixels.GetWidth()==stripWidth && Mathf.IsEqualApprox(layout.W,1f)
                        && Mathf.Abs(dx-TowerCanvas.WelcomeSpan*.5f)<.5f,"Strip projection no longer aligned to the native grid");
                    int ScreenX(int pixel) => Mathf.FloorToInt((layout.X*.5f+(pixel+.5f-TowerCanvas.StripPlateWidth*.5f+dx)*layout.W)*scale.X);
                    int ScreenY(int height) => Mathf.FloorToInt((layout.Z-(height+13.5f)*layout.W)*scale.Y);
                    // The wraparound crown stays legible above the cobalt wing.
                    var initial = pixels.GetPixel(ScreenX(TowerCanvas.FontainebleauX-5),ScreenY(217));
                    var glass = pixels.GetPixel(ScreenX(TowerCanvas.FontainebleauX+38),ScreenY(184));
                    var curved = pixels.GetPixel(ScreenX(TowerCanvas.FontainebleauX-44),ScreenY(184));
                    Check(initial.R>.78f && initial.R>glass.R+.4f,"Fontainebleau roof sign in "+name);
                    if (column==1) Check(curved.R>glass.R+.24f,"Fontainebleau reflection in "+name);
                    // The T is dark on silver by day and backlit at night.
                    int letterY = ScreenY(187-5);
                    float letter = pixels.GetPixel(ScreenX(TowerCanvas.TrumpX-1),letterY).R;
                    float silver = pixels.GetPixel(ScreenX(TowerCanvas.TrumpX-3),letterY).R;
                    Check(column==1 ? silver-letter>.25f : letter-silver>.25f,"Trump crown contrast in "+name);
                    // The STRAT's red beacon is 25 pixels above the old plate.
                    var tip = pixels.GetPixel(ScreenX(TowerCanvas.StratX),ScreenY(345));
                    Check(tip.R>tip.B+.1f,"STRAT antenna missing in "+name);
                    // Each beam must start above its own string. Compare with
                    // the half-pitch gap next to it, independent of hue.
                    for (int stringX = TowerCanvas.GuitarX - 10; stringX <= TowerCanvas.GuitarX + 10; stringX += 4)
                    {
                        int beamY = ScreenY(198+15);
                        var ray = pixels.GetPixel(ScreenX(stringX),beamY);
                        var gap = pixels.GetPixel(ScreenX(stringX+2),beamY);
                        float gain = ray.R+ray.G+ray.B-gap.R-gap.G-gap.B;
                        Check(column==1 ? Mathf.Abs(gain)<.12f : gain>.38f,"Hard Rock beam at "+stringX+" in "+name);
                    }
                    int x = ScreenX(TowerCanvas.LuxorX);
                    foreach (int rise in new[] { 1, 60, 270 })
                    {
                        int y = ScreenY(105+rise);
                        float beam = pixels.GetPixel(x,y).B-pixels.GetPixel(x+20,y).B;
                        Check(column==1 ? beam<.1f : beam>.13f,"Luxor beam at "+rise+" pixels in "+name);
                    }
                }
                if (rows[count].Id=="las-vegas")
                {
                    pixels.Crop(stripWidth,638);
                    const int height = (418*638+stripWidth/2)/stripWidth;
                    pixels.Resize(418,height,Image.Interpolation.Lanczos);
                    gallery!.BlitRect(pixels,new Rect2I(0,0,418,height),new Vector2I(192+422*column,80+(160-height)/2+164*count));
                    return;
                }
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
            if (capture && p.Id=="las-vegas") { window.Size = new(stripWidth,940); await Layout(); }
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
            if (capture && p.Id=="las-vegas")
            {
                // At the native street scale, sample the star, silver dollars and border
                // separately so road traffic cannot satisfy either motion check.
                await CheckDisplay("vegas-sign",flags.Contains("--vegas-sign-reel"),signArea,1,
                    new Rect2I(44,24,8,7),new Rect2I(26,44,32,12),new Rect2I(59,91,10,5));
                await CheckDisplay("sphere",flags.Contains("--sphere-reel"),new(TowerCanvas.SphereX-stripEdge-104,502,208,136),4,
                    new Rect2I(65,38,77,59));
                await CheckDisplay("resorts-world",flags.Contains("--resorts-reel"),new(TowerCanvas.ResortsX-stripEdge-112,404,224,240),3,
                    new Rect2I(15,66,95,76),new Rect2I(199,40,17,85));
                // Sample each string separately so one dead string cannot hide
                // behind its neighbours. The final crop covers the bass wing.
                await CheckDisplay("hard-rock",flags.Contains("--hard-rock-reel"),new(TowerCanvas.GuitarX-stripEdge-92,364,184,280),3,
                    new Rect2I(82,63,1,80),new Rect2I(86,63,1,80),new Rect2I(90,63,1,80),
                    new Rect2I(94,63,1,80),new Rect2I(98,63,1,80),new Rect2I(102,63,1,80),
                    new Rect2I(45,169,32,50));
                window.Size = new(1672,940); await Layout();
                _analyticsSidebar.Show(); _analyticsProperty.Show(); Canvas.Show();
                Canvas.ResetView(); Refresh(); await Layout();
                await Shot("las-vegas-game");
                Canvas.Pan(new Vector2(-Canvas.Zoom*6080,0)); await Layout();
                await Shot("las-vegas-north");
                Canvas.ChangeZoom(.15f/Canvas.Zoom); await Layout();
                await Shot("las-vegas-overview");
                _analyticsSidebar.Hide(); _analyticsProperty.Hide(); Canvas.Hide();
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
        if (strip != null)
        {
            Check(strip.SavePng("res://artifacts/scenery-las-vegas.png")==Error.Ok,"Las Vegas output");
            await SaveResortGallery(strip,stripEdge);
        }
        if (welcome != null)
        {
            welcome.Resize(welcome.GetWidth()*3,welcome.GetHeight()*3,Image.Interpolation.Nearest);
            await SaveCaptionedSheet(welcome,"scenery-vegas-sign-day.png",caption =>
                CaptionSceneryPhases(caption,20,13,(signArea.Size.X+gap)*3,34));
        }
        if (fontainebleau != null)
        {
            fontainebleau.Resize(fontainebleau.GetWidth()*3,fontainebleau.GetHeight()*3,Image.Interpolation.Nearest);
            await SaveCaptionedSheet(fontainebleau,"scenery-fontainebleau.png",caption =>
                CaptionSceneryPhases(caption,20,13,(hotelWidth+gap)*3,34));
        }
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
