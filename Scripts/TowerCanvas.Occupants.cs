using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private enum PersonPose
    {
        Stand, Walk, Wait, Type, File, Read, Watch, Order, Dine, Cup, Eat, AwaitPlate, Browse, Compare, InspectDevice, Consult, Checkout, Wash, Sweep, Repair,
        ShopPhone, ShopLaptop, ShopController, ShopBall, ShopShoe, ShopCompareShoes, ShopShirt, ShopKidsOutfit,
        ShopSuitcase, ShopBasket, ShopBox, ShopPay, ShopWalk,
        Sleep, Keys, Cook, Sketch, Water, Cycle, Tinker, Stretch, Weights, Climb, Racquet, Pool, Dance, Bowl, Play, Sing, Golf, Parcel, Linen, Recycle, Spectator, DecorSeat, DecorView, EscalatorUp, EscalatorDown
    }

    // Local x coordinates in the room sprite's native pixels. The first seats are the
    // furnished ones, followed by standing positions in the foreground aisle.
    private static ReadOnlySpan<int> OccupantPosts(string id) => id switch
    {
        "office" => [26, 58, 90, 122, 10, 42, 74, 106],
        "hotel-room" => [29],
        "cafe" => [29, 17, 41, 63, 88, 52, 75, 97],
        "cinema" => [70, 89, 108, 127, 146, 165, 184, 203],
        "event-hall" => [80, 95, 111, 126, 142, 157, 173, 188, 64, 203],
        "parking" => [46, 92, 138, 184],
        "public-restroom" => [27, 13],
        _ => []
    };

    // Reserve the first bay for the angled left wall, door and mat, including
    // the shopper's eight-pixel half-width. The counter is anchored at the right.
    private const int StoreAisleStart = Bay + 8;
    internal static int StoreQueueX(int width, int rank, int capacity)
    {
        int front = width - 46;
        return front - rank * (front - StoreAisleStart) / (capacity - 1);
    }

    private readonly record struct OccupantPost(long RoomId, PersonActivity Activity, int Slot);
    private Dictionary<long, OccupantPost> _posts = [], _previousPosts = [];
    private readonly HashSet<long> _boundRooms = [];
    private object? _postWorld;
    private long _postTick;

    private void BeginOccupantPass()
    {
        (_previousPosts, _posts) = (_posts, _previousPosts);
        _posts.Clear();
        _boundRooms.Clear();
        if (_postWorld != OwnerGame.Session.RuntimeIdentity) _previousPosts.Clear();
        _postWorld = OwnerGame.Session.RuntimeIdentity;
        _postTick = OwnerGame.Session.Tick;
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
            int first = view.Profile.Activity == RoomActivityPolicy.Counter && actor.Activity == PersonActivity.Visiting ? 2 : 0;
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
        if (person.Activity is PersonActivity.Visiting or PersonActivity.BeingServed &&
            LocalRoomCatalog.Find(room.DefinitionId) is { Role: "Hotel" or "Office" or "Leisure" or "Service" or "Decor room" } local)
            return LocalPost(local, view, person, focus, out position, out pose, out left);
        if (HotelCatalog.Find(room.DefinitionId) is { } hotel)
            return HotelPost(hotel, view, person, focus, out position, out pose, out left);
        if (person.Activity != PersonActivity.Working && LeisureCatalog.IsVenue(room.DefinitionId))
            return LeisurePost(view, person, out position, out pose, out left);
        if (person.Activity != PersonActivity.Working && ServiceCatalog.IsRoom(room.DefinitionId))
            return ServicePost(view, person, out position, out pose, out left);
        if (person.Activity != PersonActivity.Working && OfficeCatalog.Find(room.DefinitionId) is { } suite)
            return OfficePost(view, person, suite, out position, out pose, out left);
        if (OwnerGame.Session.DecorMarkerFor(person.Id) is { } marker && marker.RoomId == room.Id)
            return DecorPost(room, marker, out position, out pose, out left);
        int width = OwnerGame.Session.World.RoomWidth(room) * Bay - 3;
        int x, inset = 8;
        position = default;
        pose = PersonPose.Stand;
        left = false;
        if (view.Profile.Activity == RoomActivityPolicy.Household)
            return TryHomePost(view, person, out position, out pose, out left);
        if (person.Activity != PersonActivity.Working &&
            OwnerGame.Catalog.Get(room.DefinitionId).Dining is { } dining &&
            OwnerGame.Session.DiningOrderFor(person.Id) is { } order)
        {
            if (order.Seat >= 0 && (order.AtTable || order.Stage == "Eating"))
            {
                // Seats share table modules in depth. A held counter seat stays
                // empty until the order changes to Eating at handoff.
                (x, inset, left) = DiningArt.Place(width, order.Seat);
                pose = order.Stage != "Eating" ? PersonPose.AwaitPlate :
                    dining.Need == "Drink" ? PersonPose.Dine : PersonPose.Eat;
            }
            else if (person.Activity == PersonActivity.WaitingForService)
            {
                int rank = 0;
                while (rank < view.OutsideQueue && view.WaitingOutside[rank].Id != person.Id) rank++;
                if (rank == view.OutsideQueue) return false;
                x = 12 + rank * 11;
                if (x > width - 8 && focus != person.Id) return false;
                pose = PersonPose.Wait;
                inset = 5;
            }
            else
            {
                bool handoff = order.Stage == "Ready";
                int rank = 0;
                foreach (var actor in view.Occupants)
                {
                    if (actor.Id == person.Id) break;
                    if (OwnerGame.Session.DiningOrderFor(actor.Id) is { AtTable: false } other &&
                        other.Stage == order.Stage) rank++;
                }
                // The four waiting positions are clear of the pickup pass.
                x = handoff ? 48 + 11 * rank : 39 - 10*(rank%4);
                inset = handoff ? 8 : 9 + 5*(rank/4);
                left = handoff;
                pose = handoff ? PersonPose.Order : PersonPose.Stand;
            }
        }
        else if (person.Activity == PersonActivity.WaitingForService)
        {
            // The corridor overlays the footprint in this world. Keep the queue at
            // its front edge, with the head of the line at the actual entrance bay.
            int rank = 0;
            while (rank < view.OutsideQueue && view.WaitingOutside[rank].Id != person.Id) rank++;
            if (rank == view.OutsideQueue) return false;
            // Stand clear of the service counter. The café till is on the left,
            // the shop till on the right, with the head of the queue facing it.
            bool cafe = room.DefinitionId == "cafe";
            x = HasStoreVariants(room.DefinitionId) ? StoreLineX(HasTwinRegisters(room.DefinitionId) ? width - 10 : width, rank, view.OutsideQueue)
                : cafe ? 42 + 12 * rank : width - 47 - 12 * rank;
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
                "hotel-room" => 45,
                "office" => 18,
                "cafe" => 33,
                _ when view.Profile.Activity == RoomActivityPolicy.Counter => width - 8,
                "cinema" or "event-hall" => 48,
                "utility-room" or "service-room" => 30,
                "public-restroom" => 40,
                "lobby" => Math.Min(58, width / 2),
                _ => width / 2
            };
            left = true;
            if (OwnerGame.Session.ServiceTaskForWorker(person.Id) is not { Status: ServiceTaskStatus.InProgress } job ||
                job.RoomId != room.Id) return false;
            pose = ServicePose(job.Kind);
            var definition = OwnerGame.Catalog.Get(room.DefinitionId);
            if (definition.Service != null) x = ServiceAisle(definition, width, job.Kind);
            else if (job.Kind == ServiceTaskKind.Assistance)
                x = HasStoreVariants(room.DefinitionId) ? StoreAisleStart : 10;
            else if (job.Kind == ServiceTaskKind.Linen) x = width - 10;
            else if (job.Kind == ServiceTaskKind.Recycling) x = width / 3;
        }
        else
        {
            var posts = OccupantPosts(room.DefinitionId);
            bool retail = view.Profile.Activity == RoomActivityPolicy.Counter && room.DefinitionId != "cafe";
            // Keep two checkout slots separate so everyone can browse before the first sale.
            bool store = HasStoreVariants(room.DefinitionId);
            int count = store ? view.Capacity + 2 : retail ? 3 + (width - 56) / 14 : posts.Length;
            if (count == 0) return false;
            if (_boundRooms.Add(room.Id)) BindOccupants(view, count, focus);
            if (!_posts.TryGetValue(person.Id, out var post)) return false;
            int slot = post.Slot;
            if (Zoom < .35f && slot >= 2 && slot % 2 != 0 && focus != person.Id) return false;
            x = !retail ? posts[slot] : slot switch
            {
                0 => width - 33, 1 => width - 15,
                _ => width - 48 - (slot - 2) * 14
            };
            if (store)
            {
                if (slot < 2)
                {
                    // Each customer stands just left of the cashier, in front of the desk.
                    x = width - (HasTwinRegisters(room.DefinitionId) ? 44 - slot * 20 : 32);
                    (pose, left) = (PersonPose.ShopPay, false);
                }
                else (x, inset, pose, left) = BrowseStore(view, person.Id, width, slot);
            }
            else if (room.DefinitionId == "office")
            {
                // Each office sprite column has its own desk arrangement. Keep
                // the aisle post opposite the same workstation.
                int desk = slot % 4;
                bool facesRight = (StandardOfficeStyle(room.X, room.Floor) % 4) switch
                {
                    1 => desk is 0 or 2,
                    2 => desk is 1 or 3,
                    3 => desk < 2,
                    _ => false
                };
                if (facesRight) x = posts[(slot + 4) % 8];
                left = (slot < 4) != facesRight;
                pose = slot >= 4 ? PersonPose.File :
                    view.Powered && view.State != RoomVisualState.Closed ? PersonPose.Type : PersonPose.Read;
            }
            else (pose, left) = room.DefinitionId switch
            {
                "hotel-room" => (PersonPose.Read, false),
                _ when retail && person.Activity == PersonActivity.BeingServed =>
                    (room.DefinitionId is "jewelry-store" or "watch-boutique" or "furniture-showroom"
                        or "designer-fashion" ? PersonPose.Consult : PersonPose.Checkout, slot == 1),
                "bookshop" => (PersonPose.File, slot % 2 == 1),
                "mobile-accessories" => (PersonPose.InspectDevice, slot % 2 == 1),
                "cosmetics" or "jewelry-store" or "watch-boutique" or "music-records" or "designer-fashion" =>
                    (PersonPose.Compare, slot % 2 == 1),
                _ when retail => (PersonPose.Browse, slot % 2 == 1),
                "cafe" when person.Activity == PersonActivity.BeingServed => (PersonPose.Order, slot != 1),
                "cafe" when slot < 5 => (PersonPose.Dine, slot != 2),
                "cafe" => (PersonPose.Cup, slot % 2 == 0),
                "cinema" => (PersonPose.Watch, true),
                "event-hall" => (slot < 8 ? PersonPose.Watch : PersonPose.Stand, true),
                "public-restroom" when slot == 0 => (PersonPose.Wash, false),
                _ => (PersonPose.Stand, false)
            };
            if (room.DefinitionId == "hotel-room" && x < 40)
                inset += 6; // Bed edge, above the sofa seat.
        }
        position = new Vector2(room.X * Bay + 2 + Math.Clamp(x, 8, width - 8), -room.Floor * Story - inset);
        return true;
    }

    // The local PNGs contain no people. Use the same positions and feet baseline
    // in the inspector and tower, reserving existing slots while others come and go.
    private bool LocalPost(LocalRoom design, RoomPresentation view, PersonState person, long? focus,
        out Vector2 position, out PersonPose pose, out bool left)
    {
        var room = view.Room;
        int width = design.Width * Bay - 3;
        position = new(room.X * Bay + 2, -room.Floor * Story - 8);
        pose = PersonPose.Stand;
        left = false;
        if (_boundRooms.Add(room.Id)) BindOccupants(view, design.Capacity, focus);
        if (!_posts.TryGetValue(person.Id, out var post)) return false;
        int slot = post.Slot;
        int x, lift = 0;
        if (design.Role == "Office")
        {
            // One monitor and chair per module plus two staggered aisles.
            int desks = design.Width - 2;
            int center = 22 + (2 * (slot % desks) + 1) * (width - 26) / (2 * desks);
            int row = slot / desks;
            x = center + (row == 0 ? 5 : row == 1 ? -9 : 0);
            lift = row == 2 ? 10 : row == 1 ? 4 : 0;
            left = row == 0;
            pose = row != 0 ? PersonPose.File : view.Powered ? PersonPose.Keys : PersonPose.Read;
        }
        else if (design.Role == "Hotel")
        {
            // As in the homes, the last bays hold double beds, with a single
            // before them for odd parties. Keep companions on separate pillows.
            int odd = design.Capacity % 2, first = design.Width - (design.Capacity + 1) / 2;
            int Edge(int bay) => 15 + (width - 15) * bay / design.Width;
            if (HomeBedtime)
            {
                int bay = first + (slot + odd) / 2;
                left = (slot + odd) % 2 != 0;
                x = (Edge(bay) + Edge(bay + 1)) / 2 + (slot < odd ? 0 : left ? 5 : -5);
                lift = 3;
                pose = PersonPose.Sleep;
            }
            else
            {
                x = 26 + slot * (Edge(first) - 33) / Math.Max(1, design.Capacity - 1);
                left = slot % 2 != 0;
                pose = slot == 0 ? PersonPose.Read : PersonPose.Stand;
            }
        }
        else
        {
            int columns = (width - 24) / 14;
            int row = slot / columns;
            x = 24 + slot % columns * 14 + (row % 2) * 5;
            lift = row * 7;
            left = x > width / 2;
            pose = design.Role switch
            {
                "Service" => PersonPose.Consult,
                "Decor room" => PersonPose.DecorView,
                _ => PersonPose.Watch
            };
        }
        position += new Vector2(x, -lift);
        return true;
    }
}
