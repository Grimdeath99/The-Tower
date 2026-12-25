namespace VerticalDistrict.Core.Simulation;

public sealed record ActivityCounters(long Candidates, long Admitted, long Reached, long Served,
    long Payments, long Departures, long Blocked, string LastBlock);

public sealed partial class GameSession
{
    public ActivityCounters Activity { get; private set; } = new(0, 0, 0, 0, 0, 0, 0, "");
    public int RegisteredPopulation =>
        _tenants.Values.Where(t => t.Status is TenancyStatus.Active or TenancyStatus.Notice).Sum(t => t.MemberIds.Length)
        + _ownerships.Values.Where(o => o.Status == CondoOwnershipStatus.Owned).Sum(o => o.ResidentIds.Length) - _residentByWorker.Count;
    private void CountService() => Activity = Activity with { Served = Activity.Served + 1 };
    private void CountCandidate() => Activity = Activity with { Candidates = Activity.Candidates + 1 };
    private void NoteBlock(long roomId, string reason) => Activity = Activity with {
        Blocked = Activity.Blocked + 1, LastBlock = $"{ClockText} · Room {roomId} · {reason}" };

    public string PersonalRoutine(long personId)
    {
        if (!_people.TryGetValue(personId, out var p)) return "Outside the tower";
        if (p.IsDisplaced) return "Leaving after demolition";
        var shift = p.Role switch
        {
            "Worker" when !_legacyTiming => $"Office #{AssignmentRoom(p)} · Scheduled shift · Lunch 11:30–12:45",
            "Worker" => $"Office #{AssignmentRoom(p)} · Shift 08–18 · Lunch {CurrentTuning.WorkerLunchHour:00}:00",
            "Resident" => $"Home #{AssignmentRoom(p)} · Returns from 18:00",
            "Owner" => $"Owned home #{AssignmentRoom(p)} · Out 08–18",
            "Guest" => $"Hotel #{AssignmentRoom(p)} · Checkout 11:00",
            "Staff" => p.ServiceTargetId is { } job ? $"Service call · Room #{job}" : "Returning to service depot",
            "Driver" => "Parking · Pays on departure",
            "Attendee" or "Audience" => "Ticketed visit",
            _ => "Visitor"
        };
        if (OutingFor(personId) is { } outing)
            shift += outing.Returning ? " · Returning from " + outing.Purpose.ToLowerInvariant() : " · " + outing.Purpose;
        if (p.Activity == PersonActivity.Stranded) shift += " · Waiting for a route";
        return shift;
    }

    public string DemandExplanation(long id)
    {
        if (Room(id) is not { } room || OperationFor(id) is not { } op) return "Awaiting commissioning";
        var model = Rules.For(room.DefinitionId)!.Model;
        if (ServiceFor(id) is { } service) return service.Reason;
        if (model == "Leisure" && LeisureFor(id) is { } venue) return venue.Reason;
        if (model == "Hotel" && op.ReservationPersonId.HasValue) return "Hotel · " + HotelStateFor(id);
        var warning = OperatingWarning(id);
        if (warning == "Outside opening hours")
            return LocalRoomCatalog.Find(room.DefinitionId) is { HasVisitors: true } local
                ? $"Opens at {ClockMinute(local.OpenMinute)}"
                : $"Opens at {Rules.For(room.DefinitionId)!.OpenHour:00}:00";
        if (warning != "Operating") return warning;
        if (TenantFor(id) is { } tenant)
            return tenant.BadDays > 0 ? $"Notice {tenant.BadDays}/{Rules.Management.TenantGraceDays} · {tenant.DepartureReason}"
                : $"Lease #{tenant.Id} · Renewal day {tenant.RenewalDay}";
        if (model == "Office")
        {
            var quote = OfficeProspect(id, op.PriceMinor);
            if (quote.Chance == 0) return quote.Reason;
            long seconds = quote.DueTick + ClockOriginSeconds;
            return $"Next application · Day {seconds / 86400 + 1} {seconds / 3600 % 24:00}:{seconds / 60 % 60:00}";
        }
        if (model is "Home" or "Condo")
        {
            if (OwnershipFor(id) is { } sale) return $"Household #{sale.Id} · {sale.Status}";
            if (!CanAffordContract(model, op.PriceMinor)) return "Above the applicant budget";
            if (DemandFor(id).Score < Rules.Management.MinContractDemand) return "Demand too low for a contract";
            return "Housing applications at 18:00";
        }
        if (LocalRoomCatalog.Find(room.DefinitionId) is { HasVisitors: true } destination)
            return $"{destination.Demand} scheduled visits per day · peak {destination.Peak} ({destination.PeakPercent}%)";
        if (model is "Food" or "Shop" or "Cinema" or "Event" or "Hotel" or "Parking")
        {
            if (!AffordableForVisitor(id)) return model == "Shop" ? "Above street budget · guests may afford it" : "Above the visitor budget";
            if (model == "Hotel") return "Hotel · " + HotelStateFor(id);
            if (ReservedCapacity(id) >= FacilityCapacity(id)) return "All places reserved";
            if (model == "Event" && !op.EventPrepared) return "Schedule an event to attract visitors";
            if (model == "Cinema") return "Screenings every even hour";
            return $"Open · Demand {DemandFor(id).Score}/100";
        }
        return "Operating";
    }
}
