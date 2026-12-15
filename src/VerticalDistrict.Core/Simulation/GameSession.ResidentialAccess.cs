namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    // The aligned stair joins activity points inside one room. It never creates a
    // public transport edge or a second entrance, even during a service visit.
    public bool CanUsePrivateStair(long roomId, long personId)
    {
        if (!_people.TryGetValue(personId, out var person) || person.IsDisplaced ||
            Room(roomId) is not { } room ||
            World.Catalog.Get(room.DefinitionId) is not { Residential: not null, Height: 2 })
            return false;
        if (person.Role == "Staff")
            return person.ServiceTargetId == roomId && person.Activity == PersonActivity.Working &&
                ServiceTaskForRoom(roomId) is { Status: ServiceTaskStatus.InProgress } task &&
                task.WorkerPersonId == personId;
        if (person.RoomId != roomId || person.Activity != PersonActivity.Visiting || _outings.ContainsKey(personId))
            return false;
        return person.Role switch
        {
            "Resident" => TenantForPerson(personId) is { Status: TenancyStatus.Active or TenancyStatus.Notice } tenant &&
                tenant.RoomId == roomId,
            "Owner" => OwnershipForResident(personId) is { Status: CondoOwnershipStatus.Owned } ownership &&
                ownership.RoomId == roomId,
            _ => false
        };
    }
}
