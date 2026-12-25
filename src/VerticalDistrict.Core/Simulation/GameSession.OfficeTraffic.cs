namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    // Employers reserve a contiguous block of persistent actor IDs. Indexing
    // this block is independent of the order in which the employees arrive.
    public int OfficeMemberIndex(long personId)
        => TenantForPerson(personId) is { Status: not TenancyStatus.Ended } t && _offices.ContainsKey(t.RoomId)
            ? (int)(personId - t.MemberIds[0]) : -1;
    private RoomInstance WorkerOrigin(RoomInstance room, long personId)
    {
        if (!_offices.ContainsKey(room.Id) || OfficeMemberIndex(personId) is not (>= 0 and var slot)) return room;
        var marker = OfficeLayout.For(OfficeCatalog.Find(room.DefinitionId)!).Markers[slot];
        return room with { Floor = room.Floor + marker.FloorOffset };
    }

    private void ScheduleOfficeWorkers()
    {
        foreach (var s in _offices.Values)
        {
            if (!AutoVisits(s.RoomId) || s.TenantId == 0 || _tenants[s.TenantId] is not { Status: TenancyStatus.Active } t) continue;
            var d = s.Design;
            if (Hour != d.OpenHour || !d.WorksOn(Day) || !_operations[s.RoomId].Open) continue;
            var room = Room(s.RoomId)!;
            int window = _legacyTiming ? 60 : 46;
            if (Minute >= window) continue;
            int first = (Minute * d.Capacity + window - 1) / window;
            int end = ((Minute + 1) * d.Capacity + window - 1) / window;
            for (int i = first; i < end; i++)
            {
                long id = t.MemberIds[i];
                int shift = ((d.CloseHour - Hour) * 60 - Minute - (i * 37 % 46)) * 60;
                if (_people.ContainsKey(id)) continue;
                if (Spawn(room, "Worker", shift, memberId: id) == null)
                    s.Levels[OfficeLayout.For(d).Markers[i].FloorOffset].Missed++;
                else _tenants[t.Id] = t = t with { LastArrivalDay = Day };
            }
        }
    }

    private OfficeCounters? OfficeTrip(long id)
    {
        if (TenantForPerson(id) is not { } t || !_offices.TryGetValue(t.RoomId, out var s)) return null;
        return s.Levels[OfficeLayout.For(s.Design).Markers[(int)(id - t.MemberIds[0])].FloorOffset];
    }
    private void RecordOfficeEntry(PersonState person, bool returning)
    {
        if (!_offices.TryGetValue(person.RoomId, out var s) || OfficeTrip(person.Id) is not { } counter) return;
        s.Arrivals[Hour]++;
        counter.Trips++;
        if (returning) return;
        if (Tick - person.CreatedAt > 300) counter.Late++;
        // Request a single batch for the whole workplace. Repeat entries after
        // lunch cannot generate another load or another security call.
        int arrivals = ++s.Commuters;
        if (arrivals == 8 && _facilities.Values.Any(f => f.DefinitionId == "recycling-center"))
            BufferOrder(s.RoomId, ServiceTaskKind.Recycling);
        if (arrivals == 60 && _facilities.Values.Any(f => f.DefinitionId is "security-room" or "tower-service-center"))
            BufferOrder(s.RoomId, ServiceTaskKind.Assistance);
    }
}
