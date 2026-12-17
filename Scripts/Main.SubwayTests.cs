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
                SubwayArt.Closed(id).GetSize()==new Vector2(645,184) &&
                SubwayArt.Handrails(id).GetSize()==SubwayArt.Platform(id).GetSize(),id);
            for (int step=0; step<4; step++)
                Check(SubwayArt.Cars(id,step,0).GetSize()==new Vector2(1008,38) &&
                    SubwayArt.Edge(id,step).GetSize()==new Vector2(645,38) &&
                    SubwayArt.Lights(id,step).GetSize()==new Vector2(645,113),id+" animation");
        }
        Check(SubwayArt.TrainOffset(0)==SubwayArt.TrainOffset(140) && SubwayArt.TrainOffset(360)>=645 &&
            SubwayArt.TrainOffset(430)<=-1008 && SubwayArt.TrainOffset(599)==SubwayArt.TrainOffset(0),"Train cycle");
        for (int t = 0; t < SubwayArt.Cycle; t++)
            Check(SubwayArt.DoorStep(t) == 0 || SubwayArt.TrainOffset(t) == -182, "Moving train with open doors");
        Check(Enumerable.Range(0, SubwayArt.Cycle).Select(SubwayArt.DoorStep).Distinct().Count() == 4,
            "Missing door positions");
        Check(SubwayArt.AtDistance(81) == (327, 49, false) &&
            SubwayArt.AtDistance(169) == (415, 113, false) &&
            SubwayArt.AtDistance(203) == (449, 113, false) &&
            SubwayArt.AtDistance(291) == (537, 177, true) &&
            SubwayArt.AtDistance(792) == (36, 177, false) &&
            SubwayArt.AtDistance(880) == (124, 113, false) &&
            SubwayArt.AtDistance(914) == (158, 113, false), "Stair and landing alignment");
        for (int d = 0; d < SubwayArt.Circuit; d++)
        {
            var a = SubwayArt.AtDistance(d);
            var b = SubwayArt.AtDistance((d + 1) % SubwayArt.Circuit);
            Check(Math.Abs(a.X - b.X) == 1 && Math.Abs(a.Y - b.Y) <= 3 &&
                a.Y is >= 49 and <= 177, "Passenger path continuity");
        }
        GD.Print("SUBWAY_ANIMATION_PASS: ten local night scenes, four door positions, cycle and passenger path.");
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
        var subwayRule = _rules.For("subway")!;
        Check(subwayRule.Capacity == 1300 && Catalog.Get("subway").Operations.Capacity == 1300 &&
            Session.PresentationFor(idRoom).Capacity == 1300 && SubwayCapacity(subwayRule) == "1,300 people",
            "Station capacity across the catalogue, operating rules and presentation");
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
        Refresh();
        await Layout();
        Check(_propertyMetrics[0].Value.Text == SubwayCapacity(subwayRule), "Inspector station capacity");
        Check(op.LastSubwayArrivals is > 0 and <= 1300 &&
            _propertySignals.Text.Contains($"Last train {op.LastSubwayArrivals}") &&
            _propertySignals.Text.Contains("Rush hour") && _propertySignals.Text.Contains($"At station {SubwayLoad(idRoom)}"), "Live rush-hour inspector");
        GD.Print($"SUBWAY_DEMAND_PASS: {op.LastSubwayArrivals} tower visitors on the latest train, {SubwayFlow(subwayRule)}.");
        if(capture)
        {
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var image=GetViewport().GetTexture().GetImage();
            Check(image.SavePng("res://artifacts/subway-game.png")==Error.Ok,"Game capture");

            // Open a large shopping district just before the next train. Capture
            // the actual arrivals on the platform before the first walking step.
            Session.Advance((int)(op.LastArrivalTick + subwayRule.ArrivalIntervalSeconds - Session.Tick - 1));
            for (int i = 0; i < 7; i++) Build(World.BuildRoom("utility-room", 44 + 4 * i, 0));
            for (int floor = 1; floor <= 5; floor++)
            {
                Build(World.BuildFloorSpan(floor, 0, 224));
                Build(Session.Transport.BuildStair(floor - 1, 2, _rules.StairCostMinor));
                for (int x = 8; x < 224; x += Catalog.Get("cafe").Width)
                    Build(World.BuildRoom("cafe", x, floor));
            }
            Session.SynchronizeConstruction();
            Session.Advance(1);
            Refresh();
            await Layout();
            Check(Session.SubwayPassengers(idRoom) == subwayRule.Capacity &&
                _propertySignals.Text.Contains("Last train 1,300") && _propertySignals.Text.Contains("At station 1,300"),
                $"Full station inspector {_propertySignals.Text}");
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var full=GetViewport().GetTexture().GetImage();
            Check(full.SavePng("res://artifacts/subway-full.png")==Error.Ok,"Full station capture");
            GD.Print($"SUBWAY_FULL_PASS: {_propertySignals.Text}");
        }
        GD.Print("SUBWAY_SMOKE_PASS: 1,300 people, ten local networks, three-level placement, demolition, undo, arrivals and save replay.");
    }
}
