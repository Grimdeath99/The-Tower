using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private int LeisureFrame(FacilityDefinition d) => RoomMotion ? LeisureArt.PreviewFrame(d, _decorSeconds) : 0;

    private int ClosedCinemaFrame(RoomPresentation view)
    {
        if (!RoomMotion || !view.Powered) return LeisureArt.CinemaDark;
        // A newly visible or reloaded auditorium that is already closed starts
        // in the dark loop. Only a witnessed change of state plays the closure.
        double? start = EntranceFor(view, true).MotionStart;
        return LeisureArt.CinemaClosedFrame(start is double time ? _decorSeconds - time : _decorSeconds + 2);
    }

    private Texture2D LeisureInterior(FacilityDefinition d, RoomPresentation view)
    {
        if (OwnerGame.Session.VenueFittingProgress(view.Room) is double progress)
        {
            int frame = d.Id == "multiplex-cinema" && !view.Room.LegacyCinema
                ? LeisureArt.CinemaBuildFrame(progress, RoomMotion) : 0;
            return LeisureArt.Interior(d.Leisure!, frame, "construction", 0, view.Room.LegacyCinema);
        }
        string state = view.SpriteState switch
        {
            RoomVisualState.Closed => "closed",
            RoomVisualState.Busy => "busy",
            RoomVisualState.SomePeople => "some",
            _ => "quiet"
        };
        if (state == "closed" && d.Id == "multiplex-cinema" && !view.Room.LegacyCinema)
            return LeisureArt.Interior(d.Leisure!, ClosedCinemaFrame(view), state, 0);
        int staff = OwnerGame.Session.OperationFor(view.Room.Id)?.Staff ?? 0;
        return LeisureArt.Interior(d.Leisure!, LeisureFrame(d), state, staff, view.Room.LegacyCinema);
    }

    private bool LeisurePost(RoomPresentation view, PersonState person, out Vector2 position, out PersonPose pose, out bool left)
    {
        var room = view.Room;
        var d = OwnerGame.Catalog.Get(room.DefinitionId);
        int bays = OwnerGame.World.RoomWidth(room), floors = OwnerGame.World.RoomHeight(room);
        int width = bays * Bay - 3, height = floors * Story - 8;
        var origin = new Vector2(room.X * Bay + 2, -(room.Floor+floors)*Story + 3);
        if (OwnerGame.Session.LeisureSlotFor(person.Id) is int slot)
        {
            if (d.Id == "multiplex-cinema")
            {
                position = origin + CinemaAudience.Seat(slot, room.LegacyCinema);
                left = true;
                pose = PersonPose.Spectator;
                return true;
            }
            var foot = LeisureArt.Marker(d, slot, LeisureFrame(d), true);
            position = (origin + foot * new Vector2(width, height) / (Vector2)LeisureArt.PreviewSize(d)).Round();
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
