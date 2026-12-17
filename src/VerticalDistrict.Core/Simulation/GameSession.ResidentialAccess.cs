namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    // The aligned stair joins activity points inside one room. It never creates a
    // public transport edge or a second entrance, even during a service visit.
    public bool CanUsePrivateStair(long roomId, long personId)
    {
        if (!_people.TryGetValue(personId, out var person) || person.IsDisplaced ||
            Room(roomId) is not { } room ||
            (World.Catalog.Get(room.DefinitionId) is not { Residential: not null, Height: 2 } &&
             HotelCatalog.Find(room.DefinitionId) is not { IsSuite: true, Height: 2 }))
            return false;
        if (person.Role == "Staff")
            return person.ServiceTargetId == roomId && person.Activity == PersonActivity.Working &&
                ServiceTaskForWorker(personId) is { Status: ServiceTaskStatus.InProgress } task &&
                task.RoomId == roomId;
        if (person.RoomId != roomId || person.Activity != PersonActivity.Visiting || _outings.ContainsKey(personId))
            return false;
        return person.Role switch
        {
            "Guest" => BookingForPerson(personId) is { Status: HotelBookingStatus.CheckedIn } stay && stay.RoomId == roomId,
            "Resident" => TenantForPerson(personId) is { Status: TenancyStatus.Active or TenancyStatus.Notice } tenant &&
                tenant.RoomId == roomId,
            "Owner" => OwnershipForResident(personId) is { Status: CondoOwnershipStatus.Owned } ownership &&
                ownership.RoomId == roomId,
            _ => false
        };
    }
}
