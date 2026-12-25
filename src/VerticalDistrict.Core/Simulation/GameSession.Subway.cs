namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    // Riders already belong to their destination and have exactly one journey.
    // Count their physical presence instead of creating a second station booking.
    public int SubwayPassengers(long stationId)
    {
        if (Room(stationId) is not { DefinitionId: "subway" } station) return 0;
        int right = station.X + World.RoomWidth(station);
        int top = station.Floor + World.RoomHeight(station);
        int present = 0;
        foreach (var person in _people.Values)
        {
            if (person.Role != "Tourist" || person.Activity != PersonActivity.Arriving) continue;
            if (Transport.TryGetCorridorBay(person.Id, out var bay) &&
                bay.Floor >= station.Floor && bay.Floor < top && bay.Bay >= station.X && bay.Bay < right)
                present++;
        }
        return present;
    }

    private int ReceiveTrain(RoomInstance station, BusinessRule rule)
    {
        int present = SubwayPassengers(station.Id);
        if (present >= rule.Capacity) return 0;

        // Snapshot the shared demand once. Running the street walk-in lottery
        // over every business for every seat would make a full train quadratic.
        var stores = new List<(RoomInstance Room, int Free, int Score)>();
        long demand = 0, storeWeight = 0;
        bool services = false, leisure = false;
        foreach (var room in World.Rooms.OrderBy(r => r.Id))
        {
            if (!ExternalDemand(room.Id)) continue;
            var business = Rules.For(room.DefinitionId);
            if (business?.Model is not ("Food" or "Shop" or "Leisure" or "PublicService")) continue;
            if (business.Model == "PublicService" && (ServiceCatalog.Find(room.DefinitionId)!.IsOperations ||
                room.DefinitionId == "daycare")) continue;
            int free = business.Capacity - ReservedCapacity(room.Id);
            if (free <= 0 || !Ready(room, _operations[room.Id], business) || !CanAffordVisit(_nextPersonId, room) ||
                !Transport.CanReach(station.Floor, station.X, room.Floor, room.X) ||
                !Transport.CanReach(room.Floor, room.X, station.Floor, station.X)) continue;
            int score = DemandFor(room.Id).Score;
            if (score == 0) continue;
            demand += free * score;
            if (business.Model == "PublicService") services = true;
            else if (business.Model == "Leisure") leisure = true;
            else
            {
                stores.Add((room, free, score));
                storeWeight += free * score;
            }
        }

        if (demand == 0) return 0;
        int requests = SubwayDemand.Requests(rule, Hour, demand, present);
        int admitted = 0;
        for (int i = 0; i < requests; i++)
        {
            if (_nextPersonId == long.MaxValue || !services && !leisure && storeWeight == 0) break;
            if (services && ServiceCustomer(station) || leisure && LeisureCustomer(station) || TryStore())
            {
                admitted++;
                continue;
            }

            // Preferences are seeded by person ID. One uninterested shopper
            // must not turn away the rest of the train. No booking or wallet
            // is created for a passenger who stays on the railway side.
            _nextPersonId++;
        }
        return admitted;

        bool TryStore()
        {
            if (storeWeight == 0) return false;
            long draw = RandomValue() % storeWeight;
            int first = 0;
            while ((draw -= stores[first].Free * stores[first].Score) >= 0) first++;

            // A particular passenger may prefer a different shop, or a kitchen
            // may have filled since the doors opened. Try each at most once.
            for (int offset = 0; offset < stores.Count; offset++)
            {
                int index = (first + offset) % stores.Count;
                var (room, free, score) = stores[index];
                int fit = Rules.For(room.DefinitionId)!.Model == "Shop"
                    ? ShoppingScore(room, _nextPersonId, "Tourist", station.X, station.Floor)
                    : FoodFit(room, _nextPersonId, "Tourist", station, 3 * 3600, null);
                if (fit <= 0 || !Spawn(room, "Tourist", 1200, station.Floor, station.X).HasValue) continue;

                storeWeight -= score;
                if (free == 1) stores.RemoveAt(index);
                else stores[index] = (room, free - 1, score);
                return true;
            }
            return false;
        }
    }
}
