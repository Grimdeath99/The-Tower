using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private int LeisureFrame(FacilityDefinition d) => RoomMotion ? LeisureArt.PreviewFrame(d, _decorSeconds) : 0;

    private Texture2D LeisureInterior(FacilityDefinition d, RoomPresentation view)
    {
        if (OwnerGame.Session.FittingVenue(view.Room.Id))
            return LeisureArt.Interior(d.Leisure!, 0, "construction", 0);
        string state = view.State == RoomVisualState.Closed ? "closed" : view.VisitorsInside == 0 ? "quiet" : "some";
        int staff = OwnerGame.Session.OperationFor(view.Room.Id)?.Staff ?? 0;
        return LeisureArt.Interior(d.Leisure!, LeisureFrame(d), state, staff);
    }

    private bool LeisurePost(RoomPresentation view, PersonState person, out Vector2 position, out PersonPose pose, out bool left)
    {
        var room = view.Room;
        var d = OwnerGame.Catalog.Get(room.DefinitionId);
        int width = d.Width * Bay - 3, height = d.Height * Story - 8;
        var origin = new Vector2(room.X * Bay + 2, -(room.Floor+d.Height)*Story + 3);
        if (OwnerGame.Session.LeisureSlotFor(person.Id) is int slot)
        {
            var foot = LeisureArt.Marker(d, slot, LeisureFrame(d), true);
            position = (origin + foot * new Vector2(width, height) /
                new Vector2(d.Width * LeisureCatalog.BayPixels, d.Height * LeisureCatalog.FloorPixels)).Round();
            left = LeisureArt.FaceLeft(d.Id,slot);
            pose = d.Id switch
            {
                "cardio-club" or "mirror-maze" => PersonPose.Walk,
                "cycling-studio" => PersonPose.Cycle,
                "yoga-studio" => PersonPose.Stretch,
                "strength-gym" => PersonPose.Weights,
                "climbing-gym" => PersonPose.Climb,
                "badminton-court" => PersonPose.Racquet,
                "video-arcade" or "observation-deck" => PersonPose.Order,
                "billiards-hall" => PersonPose.Pool,
                "rhythm-arcade" => PersonPose.Dance,
                "bowling-club" => PersonPose.Bowl,
                "esports-arena" or "board-game-room" => PersonPose.Play,
                "karaoke-room" when slot == 0 => PersonPose.Sing,
                "mini-golf" => PersonPose.Golf,
                _ when LeisureArt.Seated(d.Id,slot) => PersonPose.Watch,
                _ => PersonPose.Stand
            };
            return true;
        }

        return CutawayQueue(view,person,width,height,origin,out position,out pose,out left);
    }
}
