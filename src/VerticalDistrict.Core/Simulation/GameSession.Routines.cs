using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

// RoomId on a person points to their current destination. The original room retains
// its assignment and the original end of the shift, night or stay during an outing.
public sealed record Outing(long PersonId, long OriginRoomId, long DestinationRoomId,
    string Purpose, long ResumeUntil, bool Returning, long? OrderId, long StartedAt)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public DecorMarker? Decor { get; init; }
}

public sealed partial class GameSession
{
    private readonly SortedDictionary<long, Outing> _outings = new();
    public Outing? OutingFor(long personId) => _outings.GetValueOrDefault(personId);
    private long AssignmentRoom(PersonState person) => OutingFor(person.Id)?.OriginRoomId ?? person.RoomId;
    public int FacilityCapacity(long id) => Room(id)?.DefinitionId switch
    {
        null => 0,
        "public-restroom" => CurrentTuning.RestroomCapacity,
        "lobby" or "atrium" => PiecesFor(id).Sum(p => DecorCatalog.Get(p.DefinitionId).Seats),
        var type => Rules.For(type)!.Capacity
    };

    private string? ScheduledNeed(string role) => role switch
    {
        "Worker" when Hour == CurrentTuning.WorkerLunchHour => "Food",
        "Worker" when Hour == 16 => "Shop",
        "Resident" or "Owner" or "Guest" when Hour == CurrentTuning.ResidentShopHour => "Shop",
        "Resident" or "Guest" when Hour == CurrentTuning.GuestMealHour => "Food",
        "Worker" or "Guest" when Hour == CurrentTuning.RestroomHour => "Restroom",
        _ => null
    };

    private string? OutingPurpose(PersonState person)
    {
        if (person.Role == "Worker" && OfficeMemberIndex(person.Id) is >= 0 and var slot)
        {
            if (Hour is 11 or 12) return Hour == 11 + slot % 2 && Minute == 30 + slot / 2 % (_legacyTiming ? 20 : 16) ? "Food" : null;
            if (Hour == CurrentTuning.WorkerLunchHour) return null;
        }
        if (person.Role != "Driver")
            return Minute == person.Id % CurrentTuning.ErrandWindowMinutes
                ? ScheduledNeed(person.Role) ?? (BreakNeed(person.Role) != null &&
                    World.Rooms.Any(r => World.Catalog.Get(r.DefinitionId).Dining?.Need == BreakNeed(person.Role)) ? "Food" : null)
                : null;
        // A parked vehicle stays reserved. Offer one shopping trip in the first
        // minute after parking, and leave the departure fee in the wallet.
        long sinceParked = Tick - (person.ActionAt - Rules.For("parking")!.VisitSeconds);
        if (sinceParked is < 0 or >= 60) return null;
        return World.Rooms.Any(r => Rules.For(r.DefinitionId)?.Model == "Shop"
            && Ready(r, _operations[r.Id], Rules.For(r.DefinitionId)!)) ? "Shop" : "Food";
    }

    // Each ID gets a single minute in the decision window. A reload or a change
    // of speed cannot roll the choice again. Busy people skip this opportunity.
    private void ScheduleOutings()
    {
        foreach (var person in _people.Values.ToArray())
        {
            if (!AutoVisits(person.RoomId) || person.Activity != PersonActivity.Visiting || person.ActionAt <= Tick + 60 ||
                _outings.ContainsKey(person.Id) || _serviceVisits.ContainsKey(person.Id) ||
                person.Role == "Guest" && HotelTrayFor(person.Id) != null || OutingPurpose(person) is not { } purpose ||
                BusinessActorMustLeave(person) || OwnershipActorMustLeave(person)) continue;
            var origin = WorkerOrigin(Room(person.RoomId)!, person.Id);
            var targets = World.Rooms.Where(r => AutoVisits(r.Id) && (purpose == "Restroom" ? r.DefinitionId == "public-restroom"
                : Rules.For(r.DefinitionId)?.Model == purpose)).ToArray();
            if (!_legacyTiming && person.Role == "Worker" && purpose == "Food" && Hour is 11 or 12 &&
                !targets.Any(r => Ready(r, _operations[r.Id], Rules.For(r.DefinitionId)!) &&
                    ReservedCapacity(r.Id) < FacilityCapacity(r.Id) && CanAffordVisit(person.Id, r)))
            {
                purpose = "Shop";
                targets = World.Rooms.Where(r => AutoVisits(r.Id) && Rules.For(r.DefinitionId)?.Model == "Shop").ToArray();
            }
            if (targets.Length == 0) continue;
            CountCandidate();
            var eligible = targets.Where(r => Ready(r, _operations[r.Id], Rules.For(r.DefinitionId)!)
                && ReservedCapacity(r.Id) < FacilityCapacity(r.Id)
                && (purpose == "Restroom" || CanAffordVisit(person.Id, r)))
                .Select(r => (Room: r, Score: purpose == "Shop"
                    ? ShoppingScore(r, person.Id, person.Role, origin.X, origin.Floor)
                    : purpose == "Food" ? FoodFit(r, person.Id, person.Role, origin, BreakBudget(person),
                        person.Role == "Driver" ? null : BreakNeed(person.Role) ?? "Meal")
                    : DemandFor(r.Id).Score))
                .Where(c => purpose != "Food" || c.Score > 0)
                .Where(c => purpose != "Shop" || c.Score > 0 && person.ActionAt - Tick >
                    World.Catalog.Get(c.Room.DefinitionId).Shop!.BrowseSeconds + ProductServiceSeconds(c.Room.Id))
                .OrderByDescending(c => c.Score)
                .ThenBy(c => Math.Abs(c.Room.Floor - origin.Floor)).ThenBy(c => c.Room.Id)
                .Select(c => c.Room);
            foreach (var target in eligible)
            {
                if (purpose != "Restroom" && _nextFoodOrderId == long.MaxValue) break;
                bool accessible = person.Role == "Guest" && BookingForPerson(person.Id)?.StepFree == true;
                var route = Transport.PrepareDiversion(person.Id, target.Floor, target.X,stepFree:accessible);
                if (route == null || !HotelRoute(target,origin,accessible))
                { NoteBlock(target.Id, "No round trip from the assigned room."); continue; }
                route();
                var order = purpose == "Restroom" ? (long?)null : _nextFoodOrderId;
                _outings.Add(person.Id, new(person.Id, origin.Id, target.Id, purpose, person.ActionAt, false, order, Tick));
                _people[person.Id] = person with { RoomId = target.Id, Activity = PersonActivity.Arriving, ActionAt = 0 };
                if (order.HasValue) CreateFoodOrder(target, person.Id, origin, BreakBudget(person));
                break;
            }
        }
        ScheduleDecorBreaks();
    }

    private void DetachOrder(long personId)
    {
        if (FoodForPerson(personId) is not { } order) return;
        AbandonFoodOrder(order);
        _foodByPerson.Remove(personId);
    }

    private void ReturnFromOuting(PersonState person, Outing outing, Action? planned = null)
    {
        // A seat is released even when a blocked passenger has to retry their return.
        if (outing.Decor != null) outing = outing with { Decor = null };
        var origin = WorkerOrigin(Room(outing.OriginRoomId)!, person.Id);
        var redirect = planned ?? Transport.PrepareDiversion(person.Id, origin.Floor, origin.X,
            stepFree:person.Role == "Guest" && BookingForPerson(person.Id)?.StepFree == true);
        DetachOrder(person.Id);
        if (redirect == null)
        {
            NoteBlock(origin.Id, "Return route interrupted. Retrying in two minutes.");
            // Keep the car or stair leg alive. Never replace a trip by an assumed arrival.
            if (Transport.JourneyFor(person.Id)?.State != JourneyState.Riding)
                _people[person.Id] = person with { Activity = PersonActivity.Stranded, ActionAt = Tick + 120 };
            _outings[person.Id] = outing with { OrderId = null };
            return;
        }
        redirect();
        _outings[person.Id] = outing with { Returning = true, DestinationRoomId = origin.Id, OrderId = null };
        _people[person.Id] = person with { RoomId = origin.Id, Activity = PersonActivity.Arriving, ActionAt = 0 };
    }

    private void ResolveOuting(PersonState person, Outing outing, JourneyView journey)
    {
        if (person.Activity == PersonActivity.Stranded && Tick < person.ActionAt) return;
        var origin = _operations[outing.OriginRoomId];
        if (Tick >= outing.ResumeUntil || !origin.Open || OwnershipActorMustLeave(person) ||
            TenantForPerson(person.Id)?.Status is TenancyStatus.Departing or TenancyStatus.Ended)
        {
            DetachOrder(person.Id);
            if (journey.State == JourneyState.Riding) { _outings[person.Id] = outing with { OrderId = null, Decor = null }; return; }
            _outings.Remove(person.Id);
            BeginLeave(person with { RoomId = outing.OriginRoomId,
                Activity = person.Role == "Driver" ? PersonActivity.Visiting : person.Activity });
            return;
        }
        if (person.Activity == PersonActivity.Stranded || TripFailed(journey))
        {
            ReturnFromOuting(person, outing);
            return;
        }
        if (outing.Returning)
        {
            if (journey.State != JourneyState.Arrived) return;
            CompletedTrips++;
            Activity = Activity with { Reached = Activity.Reached + 1 };
            _outings.Remove(person.Id);
            RecordOfficeEntry(person, true);
            _people[person.Id] = person with { Activity = PersonActivity.Visiting, ActionAt = outing.ResumeUntil };
            return;
        }
        if (outing.Purpose == "HotelService") { ResolveHotelBenefit(person, outing, journey); return; }
        if (outing.Purpose is "Leisure" or "Service") { ReturnFromOuting(person, outing); return; }
        if (outing.Purpose == "Decor")
        {
            ResolveDecorBreak(person, outing, journey);
            return;
        }
        if (!_operations[person.RoomId].Open || (outing.Purpose != "Restroom" &&
            FoodForPerson(person.Id) is null or { Status: FoodOrderStatus.Abandoned }))
        { ReturnFromOuting(person, outing); return; }
        if (person.Activity == PersonActivity.Visiting)
        {
            if (Tick >= person.ActionAt)
            {
                if (outing.Purpose == "Restroom") CountService();
                ReturnFromOuting(person, outing);
            }
            return;
        }
        if (person.Activity != PersonActivity.Arriving || journey.State != JourneyState.Arrived) return;
        CompletedTrips++;
        Activity = Activity with { Reached = Activity.Reached + 1 };
        var room = Room(person.RoomId)!;
        var op = _operations[room.Id];
        if (!Ready(room, op, Rules.For(room.DefinitionId)!) || Occupancy(room.Id) >= FacilityCapacity(room.Id))
        { ReturnFromOuting(person, outing); return; }
        RecordTravelExperience(person with { CreatedAt = outing.StartedAt });
        SetOp(op with { Cleanliness = Math.Max(0, op.Cleanliness - (outing.Purpose == "Restroom" ? 1 : 2)) });
        if (outing.Purpose == "Restroom")
            _people[person.Id] = person with { Activity = PersonActivity.Visiting, ActionAt = Tick + CurrentTuning.RestroomSeconds };
        else QueueFoodOrder(person);
    }
}
