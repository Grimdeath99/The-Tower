using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private static readonly Dictionary<string, Texture2D> UtilityCards = [];
    internal static Texture2D UtilityThumbnail(string id)
    {
        if (UtilityCards.TryGetValue(id,out var card)) return card;
        return UtilityCards[id]=GD.Load<Texture2D>($"res://vd_utilities/sprites/{id}-card.png");
    }

    private Texture2D UtilityFrame(RoomPresentation view)
    {
        int row = view.State switch
        {
            RoomVisualState.Construction => 8, RoomVisualState.Closed => 4, _ => 0
        };
        int speed = view.State switch
        {
            RoomVisualState.Busy => 3, RoomVisualState.Construction or RoomVisualState.SomePeople => 7, _ => 23
        };
        return RoomSprites.Get(view.Room.DefinitionId,"utility-"+(row+RoomPhase(view.Room.Id,speed,4)));
    }

    private void PlantTechnicians(CanvasItem surface, int x,int y,int width,RoomPresentation view, UtilityDefinition d)
    {
        if (view.State is RoomVisualState.Closed or RoomVisualState.Construction) return;
        int workers=Math.Min(d.Staff,OwnerGame.Session.OperationFor(view.Room.Id)?.Staff??0);
        for(int i=0;i<workers;i++)
        {
            long key=view.Room.Id+i;
            int marker=width*(i+1)/(workers+1);
            var sprite=ResidentSprite(new((int)(key%Wardrobe.Length),true,PersonPose.Consult,RoomPhase(key,17,4)));
            surface.DrawTexture(sprite,new(x+marker-8,y+14));
        }
    }
}
