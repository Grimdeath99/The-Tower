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
        Check(_roomList.GetChildCount()==26,"New and classic venue count " + _roomList.GetChildCount());
        foreach (var group in LeisureCatalog.Groups)
        {
            await ClickPlacementControl(_leisureTabs[group.ToLowerInvariant()]);
            Check(_roomList.GetChildCount()==6,group+" tab");
            foreach (var v in LeisureCatalog.Venues.Where(v=>v.Group==group))
            {
                Check(Card(v.Id).FindChild("Preview",true,false)==null, v.Name+" has an extra preview button");
                var d=Catalog.Get(v.Id);
                foreach(var state in new[]{"construction","vacant","closed","quiet","some","busy"})
                    Check(LeisureArt.Preview(d,0,state).GetSize()==new Vector2(40*v.Width,48*v.Height),v.Name+" dimensions");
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
        for (int f=1;f<=3;f++) Build(Session.BuildFloorSpan(f,0,36));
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
        foreach (var (id,x,f) in new (string,int,int)[] {
            ("multiplex-cinema",16,0),("climbing-gym",22,0),("badminton-court",27,0),
            ("cardio-club",0,1),("board-game-room",0,2),("video-arcade",16,2),
            ("yoga-studio",20,2),("photo-studio",24,2),("mini-golf",27,2),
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
