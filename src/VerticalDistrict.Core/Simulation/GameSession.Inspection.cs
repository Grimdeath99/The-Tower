using System.Globalization;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

/// <summary>
/// A view of one existing person, with no simulation advancement or reservations. CurrentWaitTicks
/// is zero outside Waiting. NextActionTick is an absolute deadline only for Visiting or Working;
/// an arriving person's ActionAt is an internal duration and is never presented as a deadline.
/// </summary>
public sealed record PersonInspection(PersonState Person, JourneyView Journey, int PatienceTicks,
    long CurrentWaitTicks, string DestinationLabel, string LocationLabel, long? NextActionTick);

public sealed record HallCallInspection(int Floor, int Direction, int WaitingCount, long OldestWaitTicks);
public sealed record BankInspection(BankView Bank, CarView Car, IReadOnlyList<HallCallInspection> HallCalls,
    IReadOnlyList<int> PassengerStops, IReadOnlyList<CarView> Cars);

public sealed partial class GameSession
{
    /// <summary>Explains entrance-to-room access without advancing or retrying any journey.</summary>
    public RouteDiagnostic DiagnoseRoomAccess(long roomId, bool service = false)
        => DiagnoseRoomAccess(roomId, service ? TransportActivity.MaintenanceDuty : TransportActivity.Public);
    public RouteDiagnostic DiagnoseRoomAccess(long roomId, TransportActivity activity)
    {
        if (Room(roomId) is not { } room) return new(RouteStatus.Disconnected, "The destination facility no longer exists.", []);
        if (Entrance is not { } entrance) return new(RouteStatus.Disconnected, "Build or reopen a ground-floor lobby to provide an entrance.", []);
        if (activity == TransportActivity.Public && BlockedOfficeFloor(roomId) is int level)
        {
            var leg = Transport.DiagnoseRoute(entrance.Floor, entrance.X, level, room.X, activity);
            if (leg.Status == RouteStatus.Reachable)
                leg = Transport.DiagnoseRoute(level, room.X, entrance.Floor, entrance.X, activity);
            return leg with { Reason = OfficeAccessWarning(level, room.X) + " " + leg.Reason };
        }
        var outbound = Transport.DiagnoseRoute(entrance.Floor, entrance.X, room.Floor, room.X, activity);
        if (outbound.Status != RouteStatus.Reachable || activity != TransportActivity.Public ||
            !World.Catalog.Get(room.DefinitionId).RequiresReturnRoute(room)) return outbound;
        var back = Transport.DiagnoseRoute(room.Floor, room.X, entrance.Floor, entrance.X, activity);
        return back.Status == RouteStatus.Reachable ? outbound
            : back with { Reason = "Return to the lobby blocked. " + back.Reason };
    }

    /// <summary>Duty access starts at a staffed depot reachable by commuting staff, not at the public entrance.</summary>
    public RouteDiagnostic DiagnoseServiceAccess(long roomId, TransportActivity activity = TransportActivity.HousekeepingDuty)
    {
        if (!TransportRuleset.IsDuty(activity) && activity != TransportActivity.SecurityDuty) throw new ArgumentException("Choose a service-duty activity.", nameof(activity));
        if (Room(roomId) is not { } target) return new(RouteStatus.Disconnected, "The destination facility no longer exists.", []);
        var depots = World.Rooms.Where(room => ServiceCatalog.Find(room.DefinitionId) is { IsOperations: true } && ServiceActivityMatches(room.DefinitionId, activity)
            && OperationFor(room.Id) is { Open: true, Staff: > 0 } && IsAccessible(room.Id, TransportActivity.StaffCommute)).OrderBy(room => room.Id);
        var routes = depots.Select(depot => Transport.DiagnoseRoute(depot.Floor, depot.X, target.Floor, target.X, activity)).ToArray();
        if (routes.Length == 0) return new(RouteStatus.Disconnected, "No duty route: provide an open staffed depot with a permitted staff-commute route from the lobby.", []);
        return routes.OrderBy(route => route.Status switch { RouteStatus.Reachable => 0, RouteStatus.TemporarilyUnavailable => 1,
            RouteStatus.AccessDenied => 2, _ => 3 }).First();
    }

    /// <summary>Returns null once the stable ID has departed; reading never retries or creates a journey.</summary>
    public PersonInspection? InspectPerson(long id)
    {
        if (!_people.TryGetValue(id, out var person) || Transport.JourneyFor(id) is not { } journey) return null;
        var wait = journey.State == JourneyState.Waiting ? Math.Max(0, Tick - journey.WaitSinceTick) : 0;
        long? nextAction = person.Activity is PersonActivity.Visiting or PersonActivity.Working ? person.ActionAt : null;
        return new PersonInspection(person, journey, journey.PatienceTicks, wait,
            InspectionDestination(person, journey), InspectionLocation(person, journey), nextAction);
    }

    /// <summary>Hall calls and passenger requests are derived from current logical ownership, including transfer legs.</summary>
    public BankInspection? InspectBank(int id) => ReadElevators(id, null);

    /// <summary>Limit the roster, hall calls and destinations to the selected car's physical shaft.</summary>
    public BankInspection? InspectShaft(int bankId, int carId) => ReadElevators(bankId, carId);

    private BankInspection? ReadElevators(int id, int? carId)
    {
        var bank = Transport.Banks.FirstOrDefault(view => view.Definition.Id == id);
        var cars = Transport.Cars.Where(view => view.BankId == id).ToArray();
        var car = carId.HasValue ? cars.FirstOrDefault(c => c.CarId == carId) : cars.FirstOrDefault();
        if (bank is null || car is null) return null;
        if (carId.HasValue) cars = cars.Where(c => c.ShaftId == car.ShaftId).ToArray();
        var hallCalls = Transport.ElevatorQueue().Where(q => q.BankId == id && (!carId.HasValue || q.X == car.X))
            .GroupBy(q => (q.Floor, q.Direction))
            .OrderBy(group => group.Key.Floor).ThenBy(group => group.Key.Direction)
            .Select(group => new HallCallInspection(group.Key.Floor, group.Key.Direction, group.Count(),
                group.Max(q => q.Seconds))).ToArray();
        var stops = cars.SelectMany(Transport.PassengerStops).Distinct()
            .OrderBy(floor => car.Direction < 0 ? -floor : floor).ToArray();
        return new BankInspection(bank, car, Array.AsReadOnly(hallCalls), Array.AsReadOnly(stops), Array.AsReadOnly(cars));
    }

    // A worker or departing visitor can still be heading for the original door when the
    // lobby expands left. Only a documented former entrance remains a valid destination.
    private bool IsRoomDoor(RoomInstance room, int x) => room.X == x || room.LobbyWidth.HasValue
        && x > room.X && x < room.X + World.RoomWidth(room)
        && World.Ledger.Any(e => e.EntityId == room.Id && e.PreviousLobbyMask is { } prior
            && ConstructionWorld.FirstBay(prior) == x);

    private string InspectionDestination(PersonState person, JourneyView journey)
    {
        if (person.IsDisplaced)
        {
            var destination = person.Activity == PersonActivity.Stranded
                ? "Waiting for a route to the exit" : $"Exit via lobby #{person.RoomId}";
            return $"{destination} · Room #{person.DisplacedFromRoomId} removed";
        }
        if (person.Activity == PersonActivity.Stranded) return person.Role == "Staff"
            ? "Return to service depot when a route becomes available" : "Exit when a route becomes available";
        if (person.Activity == PersonActivity.Leaving)
        {
            var actualExit = World.Rooms.FirstOrDefault(room => room.DefinitionId == "lobby"
                && room.Floor == journey.DestinationFloor && IsRoomDoor(room, journey.DestinationX));
            return actualExit is not null ? "Exit via " + InspectionRoomLabel(actualExit)
                : $"Exit at floor {journey.DestinationFloor}, column {journey.DestinationX}";
        }
        if (person.Activity == PersonActivity.Returning)
            return Room(person.RoomId) is { } depot ? "Return to " + InspectionRoomLabel(depot) : "Service depot unavailable";
        if (person.Role == "Staff" && person.ServiceTargetId is { } serviceTarget)
            return Room(serviceTarget) is { } target ? "Service at " + InspectionRoomLabel(target) : "Service destination unavailable";
        return Room(person.RoomId) is { } room ? InspectionRoomLabel(room, journey.DestinationFloor)
            : $"Floor {journey.DestinationFloor}, column {journey.DestinationX}";
    }

    private string InspectionLocation(PersonState person, JourneyView journey)
    {
        var floor = journey.DrawFloor.ToString("0.00", CultureInfo.InvariantCulture);
        if (journey.State == JourneyState.Riding)
        {
            var car = Transport.Cars.FirstOrDefault(c => c.BankId == journey.BankId && c.CarId == journey.CarId);
            var shaft = car is { ShaftId: > 1 } ? $", shaft #{car.ShaftId}" : "";
            return $"Bank #{journey.BankId}{shaft}, car #{car?.Slot ?? journey.CarId}, floor {floor}";
        }
        if (journey.State == JourneyState.Waiting)
            return $"Floor {journey.Floor}, waiting for elevator #{journey.BankId}";
        if (person.Activity is PersonActivity.Visiting or PersonActivity.Working)
        {
            var occupiedId = person.Role == "Staff" ? person.ServiceTargetId ?? person.RoomId : person.RoomId;
            if (Room(occupiedId) is { } occupied) return "Inside " + InspectionRoomLabel(occupied, journey.Floor);
        }
        return $"Floor {floor}, column {journey.X.ToString("0.0", CultureInfo.InvariantCulture)}";
    }

    private string InspectionRoomLabel(RoomInstance room, int? actualFloor = null)
    {
        int floor = actualFloor.HasValue && OfficeCatalog.IsRoom(room.DefinitionId) ? actualFloor.Value : room.Floor;
        return $"{World.Catalog.Get(room.DefinitionId).Name} #{room.Id} (floor {floor})";
    }
}
