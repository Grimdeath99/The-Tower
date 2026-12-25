using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task LeisureSmoke()
    {
        bool capture = OS.GetCmdlineUserArgs().Contains("--leisure-capture") && DisplayServer.GetName() != "headless";
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("Leisure: " + detail);
        }
        static void Build(CommandResult result) => Check(result.Success, result.Message);
        async Task Layout()
        {
            for (int i=0;i<3;i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Capture(string name)
        {
            if (!capture) return;
            _sidebarScroll.ScrollVertical = 0;
            Refresh();
            await Layout();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            Check(image.SavePng($"res://artifacts/leisure-{name}.png") == Error.Ok, name);
        }
        Button Card(string id) => _roomList.GetNode<Button>(id);
        void Search(string query)
        {
            _search.Text = query;
            _search.EmitSignal(LineEdit.SignalName.TextChanged,query);
        }
        _runner.SetSpeed(0);
        if (capture) await SaveLeisureGallery();
        ShowSidebarHome(false);
        var original=Session.Serialize();
        await ClickPlacementControl(_sidebarChoices["Leisure"].Row);
        Check(_roomList.GetChildCount()==26 + ThemedRooms.Count(r => r.Role == "Leisure"),"New and classic venue count " + _roomList.GetChildCount());
        foreach (var group in LeisureCatalog.Groups)
        {
            await ClickPlacementControl(_leisureTabs[group.ToLowerInvariant()]);
            Check(_roomList.GetChildCount()==6,group+" tab");
            foreach (var v in LeisureCatalog.Venues.Where(v=>v.Group==group))
            {
                Check(Card(v.Id).FindChild("Preview",true,false)==null, v.Name+" has an extra preview button");
                var d=Catalog.Get(v.Id);
                foreach(var state in new[]{"construction","vacant","closed","quiet","some","busy"})
                    Check(LeisureArt.Preview(d,0,state).GetSize()==(Vector2)LeisureArt.PreviewSize(d),v.Name+" dimensions");
            }
        }
        await ClickPlacementControl(_leisureTabs["classic"]);
        Check(_roomList.GetChildCount()==2 && Card("cinema")!=null && Card("event-hall")!=null,"Legacy venues");
        await ClickPlacementControl(_leisureTabs["all"]);
        Search("badminton");
        Check(_roomList.GetChildCount()==1,"Search by name");
        Search("");
        await CheckLeisureCatalogueUi();
        Check(Session.Serialize()==original,"Browsing changed simulation");
        var court=Catalog.Get("badminton-court");
        Check(LeisureArt.Marker(court,0).X<120 && LeisureArt.Marker(court,1).X>120,"Players not opposite");
        var cinema=Catalog.Get("multiplex-cinema");
        Check(cinema is { Width:16, Height:3 } && LeisureArt.PreviewSize(cinema)==new Vector2I(429,184),"Cinema size");
        var seats=Enumerable.Range(0,CinemaAudience.Capacity).Select(i=>LeisureArt.Marker(cinema,i)).ToArray();
        Check(cinema.Leisure?.Capacity==230 && seats.Distinct().Count()==230 &&
            seats.Count(p=>p.Y<120)==80 && seats.All(p=>new Rect2(0,0,429,184).HasPoint(p)) &&
            Enumerable.Range(0,230).Select(i=>CinemaAudience.Seat(i,true)).Distinct().Count()==230,
            "Tier capacity or seat collision");
        Check(Enumerable.Range(0,230).Select(i=>CinemaAudience.Pose(43,i,230)).Distinct().Count()>5 &&
            Enumerable.Range(0,230).All(i=>CinemaAudience.Pose(-1,i,230)==0) &&
            Enumerable.Range(0,230).All(i=>CinemaAudience.Pose(43,i,10)<8), "Audience motion and reduced motion");
        Check(LeisureArt.Interior(cinema.Leisure!,0,"quiet",2,true).GetSize()==new Vector2(159,120),
            "Existing Cinema cutaway");
        var closures=Enumerable.Range(0,32).Select(frame=>
        {
            var art=LeisureArt.Interior(cinema.Leisure!,frame,"closed",2);
            Check(art.GetSize()==new Vector2(429,184),"Cinema live dimensions");
            using var image=art.GetImage();
            return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(image.GetData()));
        }).ToArray();
        Check(closures.Take(16).Distinct().Count()==16 && closures.Skip(16).Distinct().Count()==16 &&
            LeisureArt.CinemaClosedFrame(1.9)==15 && LeisureArt.CinemaClosedFrame(2)==16 &&
            LeisureArt.CinemaClosedFrame(6)==16,"Cinema should stay closed after the curtains meet");
        var construction=Enumerable.Range(0,48).Select(frame=>
        {
            var live=(AtlasTexture)LeisureArt.Interior(cinema.Leisure!,frame,"construction",2);
            var preview=LeisureArt.Preview(cinema,frame,"construction");
            Check(live.GetSize()==new Vector2(429,184) && preview.GetSize()==live.GetSize() &&
                live==RoomSprites.Get(cinema.Id,$"tower-construction-staff0-{frame}") &&
                preview==RoomSprites.Get(cinema.Id,$"catalog-construction-{frame}") &&
                LeisureArt.CinemaBuildFrame(frame/48d,true)==frame &&
                LeisureArt.CinemaBuildFrame(frame/48d,false)==16,"Construction frame "+frame);
            return (live.Atlas,live.Region);
        });
        Check(construction.Distinct().Count()==48 && LeisureArt.CinemaBuildFrame(1,true)==47 &&
            LeisureArt.Interior(cinema.Leisure!,47,"construction",2,true)==
                RoomSprites.Get(cinema.Id,"legacy-tower-construction-staff0-0"),"Cinema fitting art or legacy fallback");
        Check(CinemaFilms.Titles.Length==50 && CinemaFilms.Phase(6)==0,"Film count and loop");
        for (int i=0;i<50;i++)
        {
            var reel=Enumerable.Range(0,48).Select(phase=>(AtlasTexture)CinemaFilms.Frame(i,phase));
            Check(reel.Select(frame=>frame.Region).Distinct().Count()==48,"Missing frames for film "+i);
        }
        Check(Enumerable.Range(0,50).Select(n=>CinemaFilms.At(Session,7,
            (n/7)*86400+(10+n%7*2)*3600+900-Session.ClockOriginSeconds)).Distinct().Count()==50,
            "The scheduled programme should play all 50 films");
        var wheel=Catalog.Get("indoor-sky-wheel");
        for (int frame=0;frame<96;frame++)
        {
            var points=Enumerable.Range(0,8).Select(i=>LeisureArt.Marker(wheel,i,frame)).ToArray();
            Check(points.Distinct().Count()==8 && points.All(pt=>new Rect2(0,0,320,144).HasPoint(pt)),
                "Gondola "+frame);
        }
        Check(LeisureArt.Marker(wheel,0,0)!=LeisureArt.Marker(wheel,0,24) &&
              LeisureArt.Marker(wheel,0,96)==LeisureArt.Marker(wheel,0,0),"Wheel rotation");
        GD.Print("LEISURE_ART_PASS: 24 cutaways, six states, two court sides and 96 ride frames.");

        StartSite(false);
        ShowBuildCategory("Leisure");
        Card("grand-concert-hall").EmitSignal(BaseButton.SignalName.Pressed);
        Check(ActiveTool=="select","Rank 7 lock");
        _catalogueDialog.Hide();
        Session = new GameSession(Catalog,_rules,_locations,sandbox:true);
        Build(Session.BuildLobby(0,0,4,1));
        for (int f=1;f<=3;f++) Build(Session.BuildFloorSpan(f,0,52));
        ResetSessionView();
        ShowBuildCategory("Leisure");
        FramePlacement(8,0);
        Search("karaoke");
        await ClickPlacementControl(Card("karaoke-room"));
        long cash=World.CashMinor;
        Check(ActiveTool=="room" && PreviewAt(4,0).Success,"Karaoke placement");
        await PointerClick(4,0);
        Check(RoomAt(6,0)?.DefinitionId=="karaoke-room" && World.CashMinor==cash-115000 &&
            !PreviewAt(5,0).Success,"Bays 05 to 07, overlap and single charge");
        async Task Remove(int x,int f)
        {
            string before=Session.Serialize();
            SetTool("demolish");
            await PointerClick(x,f);
            Check(RoomAt(x,f)==null && CanUndoRoom,"Removal at "+f);
            UndoLeisure();
            Check(Session.Serialize()==before,"Exact paused undo");
        }
        await Remove(5,0);
        Build(Session.BuildRoom(wheel.Id,8,0));
        FramePlacement(13,1);
        await Remove(12,2);
        Check(RoomAt(11,0)?.Id==RoomAt(11,2)?.Id,"Triple-height identity");
        GD.Print("LEISURE_PLACEMENT_PASS: rank locks, overlap, single charge, tall room selection and undo.");

        for(int f=0;f<3;f++) Build(Session.Transport.BuildStair(f,7,_rules.StairCostMinor));
        long cinemaCash=World.CashMinor;
        Build(Session.BuildRoom(cinema.Id,16,0));
        FramePlacement(25,1);
        Check(RoomAt(16,0)?.Id==RoomAt(31,2)?.Id && RoomAt(31,2)?.DefinitionId==cinema.Id &&
            World.CashMinor==cinemaCash-cinema.CostMinor, "Cinema upper-right corner or cost");
        await Remove(31,2);
        Check(RoomAt(31,2)?.DefinitionId==cinema.Id, "Cinema undo");
        var auditorium=RoomAt(16,0)!;
        bool reduced=EnvironmentPreferences.ReducedMotion;
        Check(Session.VenueFittingProgress(auditorium)==0 &&
            Canvas.RoomArtwork(Session.PresentationFor(auditorium.Id))==
                LeisureArt.Interior(cinema.Leisure!,reduced || Canvas.Zoom<.55f ? 16 : 0,"construction",0),
            "Cinema fitting did not start at placement");
        var fitting=GameSession.Deserialize(Catalog,_rules,_locations,Session.Serialize());
        fitting.Advance(180);
        string halfway=fitting.Serialize();
        fitting=GameSession.Deserialize(Catalog,_rules,_locations,halfway);
        var restored=fitting.PresentationFor(auditorium.Id).Room;
        Check(fitting.Serialize()==halfway && fitting.VenueFittingProgress(restored)==.5 &&
            fitting.LeisureFor(restored.Id)?.State=="construction","Restored Cinema fitting progress");
        fitting.Advance(179);
        Check(fitting.VenueFittingProgress(restored) is double progress && LeisureArt.CinemaBuildFrame(progress,true)==47,
            "Cinema fitting ended early");
        fitting.Advance(1);
        Check(!fitting.FittingVenue(restored.Id) && fitting.VenueFittingProgress(restored)==null,
            "Cinema fitting did not finish in six game minutes");
        GD.Print("CINEMA_PASS: 16 by 3, top corner removal and undo, 230 seats, 32 closure frames and compact legacy art.");
        foreach (var (id,x,f) in new (string,int,int)[] {
            ("climbing-gym",32,0),("badminton-court",37,0),
            ("cardio-club",0,1),("board-game-room",0,2),("video-arcade",32,2),
            ("yoga-studio",36,2),("photo-studio",40,2),("mini-golf",43,2),
            ("bowling-club",8,3),("cycling-studio",14,3),("strength-gym",19,3)
        }) Build(Session.BuildRoom(id,x,f));
        Session.Advance(10*3600+16*60-Session.ClockOriginSeconds);
        var active=Session.Serialize();
        Check(active==GameSession.Deserialize(Catalog,_rules,_locations,active).Serialize(),"Restore");
        Canvas.ChangeZoom(1.38f / Canvas.Zoom);
        FramePlacement(17,1);
        SetTool("select");
        ClickAt(10,2);
        ShowBuildCategory("Leisure");
        Search("");
        await ClickPlacementControl(_leisureTabs["attractions"]);
        await Capture("venues");
        if (capture)
        {
            FocusBuildEntry("Leisure",cinema.Id);
            Canvas.ChangeZoom(1.86f / Canvas.Zoom);
            FramePlacement(24,1);
            ClickAt(24,1);
            await Capture("cinema");
        }
        OpenLeisurePreview(cinema);
        Check(_filmPicker.ItemCount==50 && _audienceSlider.Value==230 && SimulationPaused, "Cinema preview audience");
        _filmPicker.EmitSignal(OptionButton.SignalName.ItemSelected,18L);
        Check(_previewFilm==18 && _filmPicker.Selected==18,"Choose film 19");
        AdvanceLeisurePreview(.5);
        Check(_cinemaPreviewFrame==(EnvironmentPreferences.ReducedMotion ? 0 : 4),"Preview film clock");
        await Capture("cinema-preview");
        _audienceSlider.Value=73;
        SelectFilm(50);
        Check(_previewFilm==0 && _audienceSlider.Value==73,"Film selection changed the crowd");
        await Capture("cinema-audience");
        PreviewLeisureState("closed");
        Check(!_filmSurface.Visible && !_audienceBar.Visible, "Closed preview still running film");
        AdvanceLeisurePreview(1);
        Check(_cinemaPreviewFrame==(EnvironmentPreferences.ReducedMotion ? 16 : 8),"Curtain movement");
        AdvanceLeisurePreview(1.5);
        Check(_cinemaPreviewFrame>=16,"Closed animation did not settle");
        await Capture("cinema-closed");
        PreviewLeisureState("closed");
        Check(_cinemaPreviewFrame==(EnvironmentPreferences.ReducedMotion ? 16 : 0),"Replay closing");
        _leisurePreviewTabs["construction"].EmitSignal(BaseButton.SignalName.Pressed);
        Check(SimulationPaused && !_filmSurface.Visible && !_audienceBar.Visible &&
            _cinemaPreviewFrame==(reduced ? 16 : 0),"Start construction preview");
        AdvanceLeisurePreview(3);
        Check(_cinemaPreviewFrame==(reduced ? 16 : 24) &&
            _leisurePreviewPicture.Texture==LeisureArt.Preview(cinema,_cinemaPreviewFrame,"construction"),
            "Construction preview midpoint");
        await Capture("cinema-construction");
        AdvanceLeisurePreview(3);
        Check(_cinemaPreviewFrame==(reduced ? 16 : 47),"Finish construction preview");
        AdvanceLeisurePreview(6);
        Check(_cinemaPreviewFrame==(reduced ? 16 : 47),"Construction should hold on its final frame");
        _leisurePreviewTabs["construction"].EmitSignal(BaseButton.SignalName.Pressed);
        Check(_cinemaPreviewFrame==(reduced ? 16 : 0),"Replay construction");
        _leisurePreviewDialog.Hide();
        Check(active==Session.Serialize(),"Cinema preview must not change live attendance, clock or film");
        GD.Print("CINEMA_CONSTRUCTION_PASS: 48 frames, six game minutes, saved progress, preview replay and reduced motion.");
        if (capture)
        {
            Canvas.ChangeZoom(1.38f / Canvas.Zoom);
            FramePlacement(17,1);
            ClickAt(10,2);
        }
        GD.Print("CINEMA_PROGRAMME_PASS: 50 movies, 2400 frames, 230 individual seats, audience slider, closing, replay and idle.");
        OpenLeisurePreview(wheel);
        foreach (var state in new[]{"construction","vacant","closed","quiet","some","busy"})
        {
            PreviewLeisureState(state);
            Check(_leisurePreviewPicture.Texture!=null && SimulationPaused,"Preview "+state);
        }
        await Capture("preview");
        _leisurePreviewDialog.Hide();
        Check(active==Session.Serialize(),"Preview changed bookings or revenue");
        SetTool("select");
        ClickAt(10,2);
        ManageInspectedRoom();
        await Layout();
        await Capture("tickets");
        await CheckLeisureManageUi();
        Check(Session.LeisureVisits.Count>0 && World.Ledger.Any(e=>e.Category=="Sales.Leisure"),"Missing active visits or sales");
        GD.Print("LEISURE_SMOKE_PASS: tower visitors, admission receipts, inspection, paused previews, routes and save replay.");
    }
}
