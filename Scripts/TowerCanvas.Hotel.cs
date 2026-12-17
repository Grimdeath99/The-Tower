using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // The PNG sheet contains no people. The calendar locks a rate, the active
    // assignment leaves baggage, and physical journeys supply visible guests.
    private Texture2D HotelInterior(HotelDesign hotel, RoomPresentation view)
    {
        var session = OwnerGame.Session;
        bool night = session.Hour is >= 19 or < 6;
        string frame = night ? "night-0" : "day-0";
        if (hotel.IsService)
        {
            if (view.State != RoomVisualState.Closed && view.Powered && HotelActivity(view))
                frame = $"work-{RoomPhase(view.Room.Id, 15, 4)}";
        }
        else if (view.Hotel is HotelReadiness.Dirty or HotelReadiness.Cleaning ||
            session.OperationFor(view.Room.Id) is { Dirty: true })
        {
            // A dispatched cart does not make the bed before it reaches the room.
            frame = view.Service is { Status: ServiceTaskStatus.InProgress, WorkDueTick: long due } task &&
                task.Kind is ServiceTaskKind.Cleaning or ServiceTaskKind.CleaningAndMaintenance &&
                due - session.Tick <= session.Tick - task.UpdatedTick ? "turnover" : "dirty";
        }
        else if (view.Hotel == HotelReadiness.Occupied)
            frame = night ? "stay-night" : "stay-day";
        else if (view.Hotel == HotelReadiness.Reserved && !night)
            frame = "reserved";
        return RoomSprites.Get(hotel.Id, frame);
    }

    private bool HotelActivity(RoomPresentation view)
    {
        long id = view.Room.Id;
        var session = OwnerGame.Session;
        return view.Room.DefinitionId switch
        {
            "hotel-luggage" => session.HotelBookings.Any(b => b.LuggageRoomId == id),
            "hotel-pantry" => session.HotelBenefitOrders.Any(o => o.FacilityId == id && o.Status is "Preparing" or "Ready"),
            "hotel-laundry" or "hotel-housekeeping" => session.HotelServiceOccupancy(id) > 0,
            _ => view.VisitorsInside > 0
        };
    }

    // Staff at a counter are a staffing allocation. Subtract dispatched workers
    // before showing anyone here. Mobile staff are drawn by the journey pass.
    private void DrawHotelStaff(CanvasItem surface, HotelDesign hotel, RoomPresentation view, int x, int b, int w)
    {
        if (!view.Powered || view.State == RoomVisualState.Closed) return;
        long room = view.Room.Id;
        var session = OwnerGame.Session;
        int working = session.OperationFor(room)?.Staff ?? 0;
        if (hotel.Id is "hotel-pantry" or "hotel-housekeeping" or "hotel-laundry")
            working -= session.HotelServiceOccupancy(room);
        int count = Math.Min(working, hotel.Staff);
        if (count < 1) return;
        bool active = HotelActivity(view);
        for (int i = 0; i < count; i++)
        {
            int dx = hotel.Id switch
            {
                "hotel-reception" => 24 + i * 16,
                "hotel-breakfast" => i == 0 ? 9 : i == 1 ? w - 24 : w - 9,
                "hotel-lounge" => i == 0 ? 10 : w - 10,
                "hotel-concierge" => 13,
                "hotel-pantry" => i == 0 ? 10 : 40,
                _ => w * (2 * i + 1) / (2 * count)
            };
            var pose = !active ? PersonPose.Stand : hotel.Id switch
            {
                "hotel-housekeeping" or "hotel-laundry" => PersonPose.Linen,
                "hotel-luggage" => PersonPose.Parcel,
                "hotel-pantry" or "hotel-breakfast" => PersonPose.Cook,
                _ => PersonPose.Consult
            };
            int phase = active ? RoomPhase(room + i, 17, 4) : 0;
            var sprite = ResidentSprite(new((int)((room + i) % Wardrobe.Length), true, pose, phase));
            // Counter staff stand behind a solid front. Crop below the waist.
            if (hotel.Id is "hotel-reception" or "hotel-concierge" or "hotel-lounge")
                surface.DrawTextureRectRegion(sprite, new(x + dx - 8, b - 42, 16, 15), new(0, 0, 16, 15));
            else
                surface.DrawTexture(sprite, new(x + dx - 8, b - 36));
        }
    }

    private static ReadOnlySpan<int> SkyEdges => [2, Bay - 2, 2 * Bay - 2, 3 * Bay - 2, 95, 111, 127, 142, 157];
    private sealed record HotelPlan(HomePost[] Beds, HomePost[] Day, HomeBay? Stair);
    private readonly Dictionary<string, HotelPlan> _hotelPlans = [];

    private HotelPlan HotelPlanFor(HotelDesign design)
    {
        if (_hotelPlans.TryGetValue(design.Id, out var saved)) return saved;
        var beds = new List<HomePost>();
        var companions = new List<HomePost>();
        var day = new List<HomePost>();
        HomeBay? stair = null;
        var rows = design.LevelsBottomFirst;
        int w = design.Width * Bay - 3;
        // The Sky Suite reserves full physical bays 1 and 2. Interior art starts two pixels from the shell.
        int Start(int column, int count) => design.Id == HotelCatalog.Sky
            ? SkyEdges[column] : 2 + column * (w - 4) / count;
        // The beds are centered in design bays, inset by the two-pixel wall.
        // Every separate sleeping surface gets a guest before sharing a double.
        for (int level = 0; level < rows.Length; level++)
        {
            string row = rows[level];
            for (int i = 0; i < row.Length; i++)
            {
                int start = Start(i, row.Length);
                int width = Start(i + 1, row.Length) - start;
                int c = start + width / 2;
                switch (row[i])
                {
                    case 'U' when level == 0: stair = new('U', 0, start, width); break;
                    case 'X' or 'D':
                        beds.Add(new(c - 4, level, 2, PersonPose.Sleep));
                        companions.Add(new(c + 4, level, 2, PersonPose.Sleep, true));
                        break;
                    case 'S': beds.Add(new(c, level, 2, PersonPose.Sleep)); break;
                    case 'B':
                        beds.Add(new(c - 1, level, 2, PersonPose.Sleep));
                        beds.Add(new(c - 1, level, 21, PersonPose.Sleep));
                        break;
                    case 'L' or 'R' or 'G': day.Add(new(c, level, 0, PersonPose.Read)); break;
                    case 'T': day.Add(new(c, level, 0, PersonPose.Dine)); break;
                    case 'O': day.Add(new(c - 1, level, 0, PersonPose.Keys)); break;
                    case 'Y': day.Add(new(c, level, -1, PersonPose.Play)); break;
                    case 'K': day.Add(new(c - 2, level, 0, PersonPose.Cook)); break;
                }
            }
        }
        beds.AddRange(companions);
        foreach (var bed in beds)
            if (day.Count < design.Guests)
                day.Add(bed with { Pose = bed.Lift > 10 ? PersonPose.Stand : PersonPose.Read,
                    Lift = bed.Lift > 10 ? -2 : 5 });
        HomePost Fit(HomePost p) => p with { X = Math.Clamp(p.X, 8, w - 8) };
        return _hotelPlans[design.Id] = new(beds.Select(Fit).ToArray(), day.Select(Fit).ToArray(), stair);
    }

    private bool HotelPost(HotelDesign design, RoomPresentation view, PersonState person, long? focus,
        out Vector2 position, out PersonPose pose, out bool left)
    {
        var room = view.Room;
        var session = OwnerGame.Session;
        int w = design.Width * Bay - 3;
        position = new Vector2(room.X * Bay + 2, -room.Floor * Story - 8);
        left = false;
        pose = PersonPose.Stand;
        if (person.Activity == PersonActivity.Working)
        {
            if (session.ServiceTaskForWorker(person.Id) is not { Status: ServiceTaskStatus.InProgress } task ||
                task.RoomId != room.Id || person.ServiceTargetId != room.Id) return false;
            pose = ServicePose(task.Kind);
            bool upper = design.Height == 2 && task.Kind != ServiceTaskKind.HotelDelivery &&
                task.WorkDueTick is long due && due - session.Tick <= session.Tick - task.UpdatedTick &&
                session.CanUsePrivateStair(room.Id, person.Id);
            int workX = task.Kind == ServiceTaskKind.HotelDelivery ? 8 :
                upper ? HotelPlanFor(design).Beds.First(p => p.Level == 1).X : w / 2;
            if (design.Id == HotelCatalog.Sky && upper) workX = w - 10;
            position += new Vector2(workX, 2 - (upper ? Story : 0));
            left = true;
            return true;
        }
        if (design.IsService)
        {
            bool waiting = view.WaitingOutside.Contains(person);
            var visitors = waiting ? view.WaitingOutside : view.Occupants;
            int index = 0;
            foreach (var actor in visitors)
            {
                if (person.Id == actor.Id) break;
                if (actor.Role != "Staff") index++;
            }
            if (!visitors.Contains(person)) return false;
            int slots = design.Width >= 5 ? 7 : 3;
            // Sample the front row at cutaway scale and always include the
            // selected guest, even in a full twenty-four-seat breakfast room.
            if (index >= slots && person.Id != focus) return false;
            int slot = Math.Min(index, slots - 1);
            if (slot == slots - 1 && person.Id != focus && visitors.Skip(slots).Any(p => p.Id == focus)) return false;
            int px = design.Width >= 5 ? 22 + slot * 14 : 9 + slot * 16;
            pose = waiting ? PersonPose.Wait : design.Id switch
            {
                "hotel-breakfast" => PersonPose.Eat,
                "hotel-lounge" => slot % 2 == 0 ? PersonPose.Read : PersonPose.Cup,
                _ => PersonPose.Order
            };
            position += new Vector2(px, waiting ? 3 : 0);
            left = slot % 2 != 0;
            return true;
        }

        if (person.Activity != PersonActivity.Visiting || person.Role != "Guest" ||
            session.HotelBookingFor(room.Id) is not { Status: HotelBookingStatus.CheckedIn } stay ||
            !stay.Members.Contains(person.Id)) return false;
        int member = (int)(person.Id - stay.PersonId);
        var plan = HotelPlanFor(design);
        if (member < 0 || member >= plan.Beds.Length) return false;
        HomePost At(int halfHour) => halfHour is >= 44 or < 12 ? plan.Beds[member] :
            plan.Day[(member + halfHour) % plan.Day.Length];
        int period = session.Hour * 2 + session.Minute / 30;
        var post = At(period);
        if (plan.Stair is { } stair)
        {
            int elapsed = (int)((session.Tick + session.ClockOriginSeconds) % 1800);
            var previous = stay.CheckedInAt >= session.Tick - elapsed
                ? new HomePost(9 + member * 9, 0, 0, PersonPose.Stand)
                : At((period + 47) % 48);
            int seconds = elapsed - member * 16;
            if (!session.CanUsePrivateStair(room.Id, person.Id)) return false;
            if (previous.Level != post.Level && seconds < 16 && RoomMotion)
            {
                if (seconds < 0) post = previous;
                else
                {
                    int step = previous.Level == 0 ? seconds : 16 - seconds;
                    position += new Vector2(stair.StepX(step), -4 * step);
                    pose = PersonPose.Walk;
                    left = previous.Level == 0 ? step >= 8 : step < 8;
                    return true;
                }
            }
        }
        position += new Vector2(post.X, -post.Level * Story - post.Lift);
        pose = post.Pose;
        left = post.Left;
        return true;
    }
}
