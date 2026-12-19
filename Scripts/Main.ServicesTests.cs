using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task ServicesSmoke()
    {
        bool capture = OS.GetCmdlineUserArgs().Contains("--services-capture") && DisplayServer.GetName() != "headless";
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("Services: " + detail);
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
            Check(image.SavePng($"res://artifacts/services-{name}.png") == Error.Ok, name);
        }
        _runner.SetSpeed(0);
        if (capture) await SaveServicesGallery();
        foreach (var service in ServiceCatalog.Rooms)
        {
            var d = Catalog.Get(service.Id);
            foreach (var state in new[] { "construction", "vacant", "closed", "quiet", "some", "busy" })
                Check(ServiceArt.Preview(d, 0, state).GetSize() == new Vector2(40*d.Width, 48*d.Height), d.Id + state);
            if (!service.IsOperations)
            {
                var slots = Enumerable.Range(0, service.Capacity).Select(i => ServiceArt.Marker(d,i)).ToArray();
                Check(slots.Distinct().Count() == slots.Length && slots.All(p =>
                    new Rect2(0,0,40*d.Width,48*d.Height).HasPoint(p)), d.Id + " marker");
            }
        }
        Check(ServiceCatalog.Rooms.Count == 24,"Unique registry");
        GD.Print("SERVICES_ART_PASS: 24 rooms, six preview states and distinct visitor markers.");

        Session = new GameSession(Catalog,_rules,_locations,sandbox:true);
        Build(Session.BuildLobby(0,0,6,1));
        for (int f=1;f<=3;f++) Build(Session.BuildFloorSpan(f,0,32));
        ResetSessionView();
        ShowSidebarHome(false);
        _runner.SetSpeed(0);
        FramePlacement(12,1);
        await ClickPlacementControl(_sidebarChoices["Utilities"].Row);
        await ClickPlacementControl(_utilityTabs["operations"]);
        await Layout();
        await ClickPlacementControl(_roomList.GetNode<Button>("tower-service-center"));
        await PointerClick(8,0);
        Check(RoomAt(8,0)?.DefinitionId == "tower-service-center", "Construct a crew depot from Utilities");
        var hub = RoomAt(12,2)!.Id;
        Check(hub == RoomAt(8,0)?.Id,"Triple-height identity");
        SetTool("demolish");
        var before=Session.Serialize();
        await PointerClick(12,2);
        Check(RoomAt(8,0)==null && CanUndoRoom,"Removal from the top floor");
        UndoLeisure();
        Check(before==Session.Serialize(),"Exact paused undo");
        SetTool("select");
        Build(Session.BuildRoom("medical-center",14,0));
        long clinic=RoomAt(14,1)!.Id;
        Session.Advance(20);
        await VerifyServicesUi(clinic,hub);
        for (int f=0;f<3;f++) Build(Session.Transport.BuildStair(f,7,_rules.StairCostMinor));
        foreach (var (id,x,f) in new (string,int,int)[] {
            ("family-clinic",0,1), ("parcel-lockers",0,2), ("security-room",3,2),
            ("dental-office",20,0), ("information-desk",24,0), ("laundromat",20,1),
            ("daycare",14,2), ("post-office",19,2), ("bank-branch",23,2),
            ("tutoring-room",8,3), ("office",12,3), ("office",17,3), ("art-school",22,3)
        }) Build(Session.BuildRoom(id,x,f));
        Session.Advance(10*3600+21*60-Session.ClockOriginSeconds);
        Build(Session.RequestServiceJob(clinic,ServiceTaskKind.Assistance));
        Session.Advance(60);
        var active=Session.Serialize();
        Check(active==GameSession.Deserialize(Catalog,_rules,_locations,active).Serialize(),"Restore");
        Canvas.ChangeZoom(1.38f / Canvas.Zoom);
        FramePlacement(16,1);
        SetTool("select");
        ShowBuildCategory("Services");
        await Layout();
        await ClickPlacementControl(_serviceTabs["healthcare"]);
        Canvas.VerifyOccupantAnchors();
        await Capture("menu");
        ShowBuildCategory("Operations");
        await Layout();
        await Capture("crews");
        OpenServiceControls(clinic);
        await Capture("operations");
        OpenServicesReport();
        await Capture("report");
        Check(Session.ServiceTasks.Any(t=>t.Kind==ServiceTaskKind.Assistance) &&
            World.Ledger.Any(e=>e.Category=="Sales.Services"), "Missing jobs or receipts");
        GD.Print("SERVICES_SMOKE_PASS: service visits, routed crew, inspection, paused undo, revenue and save replay.");
    }
}
