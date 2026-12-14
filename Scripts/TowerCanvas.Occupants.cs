using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private enum PersonPose
    {
        Stand, Walk, Wait, Type, File, Read, Watch, Order, Dine, Cup, Browse, Checkout, Wash, Sweep, Repair
    }

    // Local x coordinates in PaintInterior's native pixels. The first seats are the
    // furnished ones, followed by standing positions in the foreground aisle.
    private static ReadOnlySpan<int> OccupantPosts(string id) => id switch
    {
        "office" => [26, 58, 90, 122, 10, 42, 74, 106],
        "studio" => [28, 72],
        "condo" => [65, 27],
        "hotel-room" => [29],
        "cafe" => [29, 17, 41, 63, 88, 52, 75, 97],
        "shop" => [72, 87, 57, 42, 27, 12],
        "cinema" => [70, 89, 108, 127, 146, 165, 184, 203],
        "event-hall" => [80, 95, 111, 126, 142, 157, 173, 188, 64, 203],
        "parking" => [46, 92, 138, 184],
        "public-restroom" => [27, 13],
        _ => []
    };

    private readonly record struct OccupantPost(long RoomId, PersonActivity Activity, int Slot);
    private Dictionary<long, OccupantPost> _posts = [], _previousPosts = [];
    private readonly HashSet<long> _boundRooms = [];
    private ConstructionWorld? _postWorld;

    private void BeginOccupantPass()
    {
        (_previousPosts, _posts) = (_posts, _previousPosts);
        _posts.Clear();
        _boundRooms.Clear();
        if (_postWorld != OwnerGame.Session.World) _previousPosts.Clear();
        _postWorld = OwnerGame.Session.World;
    }

    private void BindOccupants(RoomPresentation view, int count, long? focus)
    {
        var room = view.Room;
        // Reserve existing positions before seating arrivals. Leaving, changing tasks,
        // removing a room or culling it drops the binding without touching an agent.
        Span<long> used = stackalloc long[count];
        used.Clear();
        foreach (var actor in view.Occupants)
        {
            if (!_previousPosts.TryGetValue(actor.Id, out var saved) ||
                saved.RoomId != room.Id || saved.Activity != actor.Activity || saved.Slot >= count) continue;
            used[saved.Slot] = actor.Id;
            _posts[actor.Id] = saved;
        }
        foreach (var actor in view.Occupants)
        {
            if (actor.Activity is not (PersonActivity.Visiting or PersonActivity.BeingServed) ||
                _posts.ContainsKey(actor.Id)) continue;
            // Café patrons leave the counter for the tables once their order is ready.
            int first = room.DefinitionId == "cafe" && actor.Activity == PersonActivity.Visiting ? 2 : 0;
            int slot = first;
            while (slot < count && used[slot] != 0) slot++;
            if (slot == count)
            {
                if (focus != actor.Id) continue;
                // A full house has more people than distinct seats at cutaway scale.
                // Always include the followed patron in the representative sample.
                slot = count - 1;
                _posts.Remove(used[slot]);
            }
            used[slot] = actor.Id;
            _posts[actor.Id] = new(room.Id, actor.Activity, slot);
        }
    }

    private bool TryOccupantPost(RoomPresentation view, PersonState person, long? focus,
        out Vector2 position, out PersonPose pose, out bool left)
    {
        var room = view.Room;
        int width = OwnerGame.Session.World.RoomWidth(room) * Bay - 3;
        int x, inset = 8;
        position = default;
        pose = PersonPose.Stand;
        left = false;
        if (person.Activity == PersonActivity.WaitingForService)
        {
            // The corridor overlays the footprint in this world. Keep the queue at
            // its front edge, with the head of the line at the actual entrance bay.
            int rank = 0;
            while (rank < view.OutsideQueue && view.WaitingOutside[rank].Id != person.Id) rank++;
            if (rank == view.OutsideQueue) return false;
            // Stand clear of the service counter. The café till is on the left,
            // the shop till on the right, with the head of the queue facing it.
            bool cafe = room.DefinitionId == "cafe";
            x = cafe ? 42 + 12 * rank : 58 - 12 * rank;
            if (x > width - 8 || x < 8) x = 10 + 12 * (rank % 2);
            inset = 5;
            pose = PersonPose.Wait;
            left = cafe;
        }
        else if (person.Activity == PersonActivity.Working)
        {
            // A service worker belongs to the job site even when it is vacant or closed.
            x = room.DefinitionId switch
            {
                "hotel-room" or "studio" or "condo" => 45,
                "office" => 18,
                "cafe" => 33,
                "shop" => 97,
                "cinema" or "event-hall" => 48,
                "utility-room" or "service-room" => 30,
                "public-restroom" => 40,
                "lobby" => Math.Min(58, width / 2),
                _ => width / 2
            };
            left = true;
            pose = view.Service?.Kind == ServiceTaskKind.Maintenance ? PersonPose.Repair : PersonPose.Sweep;
        }
        else
        {
            var posts = OccupantPosts(room.DefinitionId);
            if (posts.IsEmpty) return false;
            if (_boundRooms.Add(room.Id)) BindOccupants(view, posts.Length, focus);
            if (!_posts.TryGetValue(person.Id, out var post)) return false;
            int slot = post.Slot;
            if (Zoom < .35f && slot >= 2 && slot % 2 != 0 && focus != person.Id) return false;
            x = posts[slot];
            (pose, left) = room.DefinitionId switch
            {
                "office" when slot < 4 => (view.Powered && view.State != RoomVisualState.Closed
                    ? PersonPose.Type : PersonPose.Read, true),
                "office" => (PersonPose.File, false),
                "studio" when slot == 1 => (PersonPose.File, true),
                "hotel-room" or "studio" or "condo" => (PersonPose.Read, slot == 1),
                "shop" when person.Activity == PersonActivity.BeingServed && slot < 2 => (PersonPose.Checkout, slot == 1),
                "shop" => (PersonPose.Browse, false),
                "cafe" when person.Activity == PersonActivity.BeingServed => (PersonPose.Order, slot != 1),
                "cafe" when slot < 5 => (PersonPose.Dine, slot != 2),
                "cafe" => (PersonPose.Cup, slot % 2 == 0),
                "cinema" => (PersonPose.Watch, true),
                "event-hall" => (slot < 8 ? PersonPose.Watch : PersonPose.Stand, true),
                "public-restroom" when slot == 0 => (PersonPose.Wash, false),
                _ => (PersonPose.Stand, false)
            };
            if (room.DefinitionId is "hotel-room" or "studio" or "condo" && x < 40)
                inset += 6; // Bed edge, above the sofa seat.
        }
        position = new Vector2(room.X * Bay + 2 + Math.Clamp(x, 8, width - 8), -room.Floor * Story - inset);
        return true;
    }
}
