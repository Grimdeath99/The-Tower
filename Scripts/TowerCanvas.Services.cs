using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private Texture2D ServiceInterior(FacilityDefinition d, RoomPresentation view)
    {
        long id = view.Room.Id;
        var service = d.Service!;
        if (OwnerGame.Session.FittingService(id))
            return ServiceArt.Interior(service, 0, "construction", 0, 0);
        // Only dependents belong to the background. The accompanying guardian
        // can return to work and is always rendered by the ordinary people pass.
        int stations = 0;
        if (d.Id == "daycare")
            foreach (int i in OwnerGame.Session.DaycareSlots(id)) stations |= 1 << i;
        else if (d.Id is "laundromat" or "parcel-lockers")
        {
            foreach (var actor in view.Occupants)
                if (OwnerGame.Session.ServiceSlotFor(actor.Id) is int slot) stations |= 1 << slot;
        }
        int work = service.IsOperations ? view.Workload : 0;
        int staff = Math.Max(0, (OwnerGame.Session.OperationFor(id)?.Staff ?? 0) - work);
        string state = view.SpriteState switch
        {
            RoomVisualState.Vacant => "vacant",
            RoomVisualState.Closed => "closed",
            RoomVisualState.Busy when !service.IsOperations => "busy",
            _ when work > 0 || stations != 0 || view.VisitorsInside > 0 => "some",
            _ => "quiet"
        };
        int frame = RoomMotion ? ServiceArt.PreviewFrame(d, _decorSeconds) : 0;
        return ServiceArt.Interior(service, frame, state, staff, work, stations);
    }

    private bool ServicePost(RoomPresentation view, PersonState person, out Vector2 position, out PersonPose pose, out bool left)
    {
        var room = view.Room;
        var d = OwnerGame.Catalog.Get(room.DefinitionId);
        int width = d.Width * Bay - 3, height = d.Height * Story - 8;
        var origin = new Vector2(room.X * Bay + 2, -(room.Floor+d.Height)*Story + 3);
        if (d.Id != "daycare" && OwnerGame.Session.ServiceSlotFor(person.Id) is int slot)
        {
            var foot = ServiceArt.Marker(d, slot);
            position = (origin + foot * new Vector2(width, height) /
                new Vector2(d.Width * ServiceCatalog.BayPixels, d.Height * ServiceCatalog.FloorPixels)).Round();
            left = false;
            pose = d.Id switch
            {
                "physiotherapy" => PersonPose.Stretch,
                "computer-lab" => PersonPose.Play,
                "tutoring-room" or "language-school" or "continuing-education" => PersonPose.Read,
                "art-school" => PersonPose.Sketch,
                "parcel-lockers" or "post-office" => PersonPose.Parcel,
                "laundromat" => PersonPose.Wash,
                "bank-branch" or "information-desk" => PersonPose.Consult,
                _ when ServiceArt.Seated(d.Id) => PersonPose.Watch,
                _ => PersonPose.Order
            };
            return true;
        }

        return CutawayQueue(view,person,width,height,origin,out position,out pose,out left);
    }

    // Visiting crews stand between workstations. This keeps them clear of
    // the in-house clerks at the two ends of the room and of occupied chairs.
    private static int ServiceAisle(FacilityDefinition d, int width, ServiceTaskKind kind)
    {
        int places = (d.Service!.Capacity + d.Height-1) / d.Height;
        int gap = kind switch
        {
            ServiceTaskKind.Assistance => 0,
            ServiceTaskKind.Linen => Math.Max(1, places-2),
            ServiceTaskKind.Recycling => places >= 4 ? 1 : -1,
            _ => places >= 5 ? 2 : places-1
        };
        int span = d.Width * ServiceCatalog.BayPixels;
        float start = gap < 0 ? 12 : ServiceArt.Marker(d,gap).X;
        float end = gap+1 >= places ? span-12 : ServiceArt.Marker(d,gap+1).X;
        if (places == 2 && gap == 1 && kind != ServiceTaskKind.Linen) return width-8;
        return Mathf.RoundToInt((start+end) * width / (2*span));
    }

    private static PersonPose ServicePose(ServiceTaskKind kind) => kind switch
    {
        ServiceTaskKind.HotelDelivery => PersonPose.Parcel,
        ServiceTaskKind.Assistance => PersonPose.Consult,
        ServiceTaskKind.Maintenance => PersonPose.Repair,
        ServiceTaskKind.Linen => PersonPose.Linen,
        ServiceTaskKind.Recycling => PersonPose.Recycle,
        _ => PersonPose.Sweep
    };
}
