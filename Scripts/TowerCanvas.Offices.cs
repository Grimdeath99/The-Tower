using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    internal static double OfficeAspect(int width,int height) =>
        (width/OfficeCatalog.BayPixels*Bay-3)*(double)height /
        ((height/OfficeCatalog.FloorPixels*Story-8)*width);

    private Texture2D OfficeInterior(FacilityDefinition d, RoomPresentation view)
    {
        string state = view.State switch
        {
            RoomVisualState.Construction => "construction",
            RoomVisualState.Vacant => "vacant",
            RoomVisualState.Closed => "closed",
            _ => "quiet"
        };
        int phase=RoomMotion ? OfficeArt.PreviewFrame(d,_decorSeconds) : 0;
        return OfficeArt.Interior(d.Office!,phase,state);
    }

    private bool OfficePost(RoomPresentation view, PersonState person, OfficeDefinition office,
        out Vector2 position, out PersonPose pose, out bool left)
    {
        position=default;
        pose=PersonPose.Stand;
        left=false;
        if (person.Activity!=PersonActivity.Visiting) return false;
        int index=OwnerGame.Session.OfficeMemberIndex(person.Id);
        if ((uint)index>=office.Capacity) return false;
        var marker=OfficeLayout.For(office).Markers[index];
        // Art uses hips for chairs. The host actor sheet places both standing
        // and seated sprites by their feet, with the same whole-room transform.
        var room=view.Room;
        var local=new Vector2(marker.X,marker.FeetY) *
            new Vector2(office.Width*Bay-3,office.Height*Story-8) /
            new Vector2(office.Width*OfficeCatalog.BayPixels,office.Height*OfficeCatalog.FloorPixels);
        position=new Vector2(room.X*Bay+2,-(room.Floor+office.Height)*Story+3)+local.Round();
        left=marker.FaceLeft;
        pose=marker.Activity switch
        {
            "Meeting" => PersonPose.Read,
            "Draft" => PersonPose.Play,
            "Lounge" => PersonPose.Dine,
            "Coffee" => PersonPose.Cup,
            "Briefing" => PersonPose.Consult,
            "Files" => PersonPose.File,
            _ => view.Powered ? PersonPose.Keys : PersonPose.Read
        };
        return true;
    }
}
