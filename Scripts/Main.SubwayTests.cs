using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task SubwaySmoke()
    {
        bool capture = OS.GetCmdlineUserArgs().Contains("--subway-capture") && DisplayServer.GetName()!="headless";
        static void Check(bool success,string detail)
        {
            if (!success) throw new InvalidOperationException("Subway: "+detail);
        }
        static void Build(CommandResult result) => Check(result.Success,result.Message);
        async Task Layout()
        {
            for(int i=0;i<4;i++) await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        }
        _runner.SetSpeed(0);
        var cities = _locations.Locations.Where(l=>l.HasOperatingSubway).ToArray();
        Check(cities.Length==10 && _locations.Locations.All(l=>l.HasOperatingSubway==SubwayArt.HasStation(l.Id)),
            "Local artwork must match subway availability");
        foreach(var city in cities)
        {
            var id=city.Id;
            Check(SubwayArt.Preview(id).GetSize()==new Vector2(645,184) &&
                SubwayArt.Compact(id).GetSize()==new Vector2(213,56) &&
                SubwayArt.Train(id,true,0).GetSize()==new Vector2(1008,38) &&
                SubwayArt.Train(id,false,1).GetSize()==new Vector2(1008,38) &&
                SubwayArt.Handrails(id).GetSize()==SubwayArt.Platform(id).GetSize(),id);
        }
        Check(SubwayArt.TrainOffset(0)==SubwayArt.TrainOffset(140) && SubwayArt.TrainOffset(360)>=645 &&
            SubwayArt.TrainOffset(430)<=-1008 && SubwayArt.TrainOffset(599)==SubwayArt.TrainOffset(0),"Train cycle");
        if (capture) await SaveSubwayGallery();
        Session=new GameSession(Catalog,_rules,_locations,"tokyo","transit",sandbox:true);
        Build(Session.BuildLobby(0,0,8,1));
        for(int f=-1;f>=-3;f--)
        {
            Build(Session.BuildFloorSpan(f,0,38));
            Build(Session.Transport.BuildStair(f,2,_rules.StairCostMinor));
        }
        ResetSessionView();
        ShowSidebarHome(false);
        _runner.SetSpeed(0);
        ShowBuildCategory("Transport");
        FramePlacement(18,-2);
        await Layout();
        await ClickPlacementControl(_roomList.GetNode<Button>("subway"));
        Check(Session.ValidateRoom("subway",6,-3).Success,Session.ValidateRoom("subway",6,-3).Message);
        await PointerClick(6,-3);
        var station=RoomAt(6,-3);
        Check(station?.DefinitionId=="subway" && RoomAt(29,-1)==station && RoomAt(12,-2)==station,"Click placement");
        long idRoom=station!.Id;
        SetTool("demolish");
        var save=Session.Serialize();
        await PointerClick(13,-1);
        Check(RoomAt(6,-3)==null && CanUndoRoom,"Removal via top floor");
        UndoLeisure();
        Check(save==Session.Serialize(),"Paused undo");
        SetTool("select");
        Build(Session.SetOpen(idRoom,false));
        Check(Session.PresentationFor(idRoom).State==RoomVisualState.Closed,"Closed station");
        Build(Session.SetOpen(idRoom,true));
        int bay=8;
        foreach (var shop in new[]{"bakery-shop","cafe","souvenir-shop","shop","cafe"})
        {
            Build(Session.BuildRoom(shop,bay,0));
            bay+=Catalog.Get(shop).Width;
        }
        Session.Advance(700);
        var op=Session.OperationFor(idRoom)!;
        Check(op.LastArrivalTick>=0 && Session.PresentationFor(idRoom).State!=RoomVisualState.Closed,
            "No service: "+Session.PresentationFor(idRoom).ClosureReason);
        save=Session.Serialize();
        Check(GameSession.Deserialize(Catalog,_rules,_locations,save).Serialize()==save,"Arrival save");
        Canvas.ChangeZoom(1.46f/Canvas.Zoom);
        FramePlacement(18,-2);
        await PointerClick(18,-2);
        Check(SelectedId==idRoom,"Inspection via middle floor");
        if(capture)
        {
            Refresh();
            await Layout();
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var image=GetViewport().GetTexture().GetImage();
            Check(image.SavePng("res://artifacts/subway-game.png")==Error.Ok,"Game capture");
        }
        GD.Print("SUBWAY_SMOKE_PASS: ten local networks, three-level placement, demolition, undo, arrivals and save replay.");
    }
}
