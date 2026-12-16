using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private void DrawSubway(CanvasItem surface,int x,int y,RoomPresentation view)
    {
        if (view.Room.LegacySubway) return;
        var game=OwnerGame.Session;
        if (game.OperationFor(view.Room.Id) is not { } op || !view.Powered ||
            view.State==RoomVisualState.Closed) return;

        int interval=game.Rules.For("subway")!.ArrivalIntervalSeconds;
        long elapsed=op.LastArrivalTick>=0 ? game.Tick-op.LastArrivalTick : interval-60+game.Tick%60;
        int phase=(int)(elapsed%interval*600/interval);
        int density=game.Hour is >=7 and <10 or >=17 and <20 || view.State==RoomVisualState.Busy
            ? 3 : view.Inside>0 || phase<210 || game.Hour is >=9 and <21 ? 2 : 1;
        SubwayArt.Animate(surface,new(x,y),game.LocationId,phase,density,!RoomMotion,RoomLight(view));
    }
}

internal static partial class SubwayArt
{
    internal static readonly Color Night=new(.46f,.49f,.59f);
    private static readonly Dictionary<int,Texture2D> LedPanels=[];

    // One cycle per scheduled batch. A train approaches from the left,
    // brakes to a stop, exchanges passengers, then accelerates to the right.
    internal static int TrainOffset(int phase)
    {
        const int stop=-380;
        return phase switch
        {
            <145 => stop,
            <300 => stop+(Width-stop)*(phase-145)*(phase-145)/(155*155),
            <430 => Width,
            _ => stop-(1008+stop)*(600-phase)*(600-phase)/(170*170)
        };
    }

    private static Texture2D Indicator(int minutes)
    {
        if (LedPanels.TryGetValue(minutes,out var panel)) return panel;
        using var px=new TowerCanvas.PixelArt(23,7);
        px.R(0,0,23,7,"111626");
        new StationPainter(px,"tokyo",Network["tokyo"]).ArrivalDisplay(minutes);
        return LedPanels[minutes]=px.Finish();
    }

    private sealed partial class StationPainter
    {
        internal void ArrivalDisplay(int minutes) =>
            Text(minutes==0 ? "NOW" : $"{minutes} MIN",11,1,minutes==0?"a6fc97":"ffb938");
    }

    internal static void Animate(CanvasItem surface,Vector2 origin,string city,int phase,int busy,bool reduced,Color tint)
    {
        if (busy==0) return;
        int t=reduced ? 60 : phase;
        bool open=t<120;
        int x=TrainOffset(t), left=Math.Max(2,x), right=Math.Min(Width-2,x+1008);
        if (right>left)
        {
            var cars=Train(city,open,t/15);
            surface.DrawTextureRectRegion(cars,new(origin+new Vector2(left,126),new Vector2(right-left,37)),
                new Rect2(left-x,0,right-left,37),tint);
            surface.DrawTexture(Platform(city),origin,tint);
        }
        surface.DrawTexture(Indicator(open ? 0 : (600-t+59)/60),origin+new Vector2(335,154),tint);
        DrawTravellers(surface,origin,city,t,busy,reduced,tint);
    }
}
