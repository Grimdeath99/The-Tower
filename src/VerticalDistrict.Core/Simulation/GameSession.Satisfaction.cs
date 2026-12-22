using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    private readonly SortedDictionary<long, RoomExperience> _experiences = new();
    private readonly List<ComplaintState> _complaints = new();
    private readonly List<SatisfactionSample> _satisfactionHistory = new();
    private long _nextComplaintId = 1;
    public IReadOnlyList<ComplaintState> Complaints => _complaints.ToArray();
    public IReadOnlyList<SatisfactionSample> SatisfactionHistory => _satisfactionHistory.ToArray();
    public IReadOnlyList<ComplaintState> ActiveComplaints => _complaints.Where(c => c.ResolvedTick == null).ToArray();

    private void SynchronizeSatisfaction()
    {
        foreach (var id in _operations.Keys)
            _experiences.TryAdd(id, new RoomExperience(id, Reputation, 0, 100));
        foreach (var id in _experiences.Keys.Where(id => !_operations.ContainsKey(id)).ToArray()) _experiences.Remove(id);
        _complaints.RemoveAll(c => !_operations.ContainsKey(c.RoomId));
    }

    /// <summary>Pure assessment: actual conditions plus the last completed commute and activity outcomes.</summary>
    public DemandAssessment DemandFor(long roomId) => AssessDemand(roomId, null);

    private long? CommittedRate(RoomOperation op, string model) => model switch
    {
        "Office" when op.ContractActive && _offices.TryGetValue(op.RoomId, out var suite) =>
            _tenants.GetValueOrDefault(suite.TenantId)?.AgreedRentMinor,
        "Office" or "Home" when op.ContractActive => TenantFor(op.RoomId)?.AgreedRentMinor,
        "Hotel" when op.ReservationPersonId is long guest => BookingForPerson(guest)?.AgreedNightlyPriceMinor,
        "Condo" => OwnershipFor(op.RoomId)?.AgreedPriceMinor,
        _ => null
    };

    private DemandAssessment AssessDemand(long roomId, long? proposedRent)
    {
        if (Room(roomId) is not { } room || OperationFor(roomId) is not { } op || Rules.For(room.DefinitionId) is not { } rule)
            return new(0, 0, [], ["Unknown room."]);
        var experience = _experiences.GetValueOrDefault(roomId) ?? new(roomId, Reputation, 0, 100);
        var product = ProductForRoom(roomId);
        var referencePrice = product == null ? rule.PriceMinor : ProductSuggestedPrice(roomId);
        // Price previews concern the next decision. Current occupants keep their agreed terms.
        long? agreed = proposedRent == null ? CommittedRate(op, rule.Model) : null;
        long price = proposedRent ?? agreed ?? op.PriceMinor;
        var priceLabel = agreed != null ? rule.Model switch
        {
            "Hotel" => "Value at booked rate",
            "Condo" => "Value at agreed sale price",
            _ => "Value at signed rent"
        } : product == null ? "Value at asking price" : "Value at offering price";
        var ratio = referencePrice == 0 ? 1m : (decimal)price / referencePrice;
        var value = Math.Clamp(100 - (int)Math.Min(100, Math.Max(0, ratio - 1) * 50), 0, 100);
        var accessible = IsAccessible(roomId);
        var available = op.Open && accessible && HasUtilities(roomId) && op.Staff >= rule.Staff && !op.Dirty;
        var travel = Math.Clamp(100 - (int)Math.Min(100, Math.Max(0, experience.LastTravelSeconds - Rules.Management.TravelComfortSeconds) / 6), 0, 100);
        var waiting = _demandWaits?.GetValueOrDefault(roomId) ?? Transport.Journeys.Where(j => j.State == JourneyState.Waiting
            && _people.TryGetValue(j.PersonId, out var person) && person.RoomId == roomId && person.Role != "Staff")
            .Select(j => Tick - j.WaitSinceTick).DefaultIfEmpty(0).Max();
        travel = Math.Min(travel, Math.Clamp(100 - (int)Math.Min(100, Math.Max(0, waiting - Rules.Management.TravelComfortSeconds) / 6), 0, 100));
        var factors = new SatisfactionFactor[] {
            new(priceLabel, value), new("Cleanliness", op.Cleanliness), new("Condition", op.Condition),
            new("Service and access", available ? 100 : 0), new("Travel and elevator waits", travel), new("Completed activities", experience.CompletionScore)
        };
        var securityCapacity = World.Rooms.Where(r => r.DefinitionId == "security-room" && IsAccessible(r.Id)
            && _operations.TryGetValue(r.Id, out var security) && security.Open && security.Staff > 0 && OnShift(_facilities[r.Id]))
            .Sum(r => Rules.For(r.DefinitionId)!.Capacity);
        var securityCovered = PeakPopulation <= 16 || securityCapacity >= PeakPopulation;
        if (!securityCovered) factors = [.. factors, new("Security coverage", 50)];
        var reasons = new List<string>();
        if (!op.Open) reasons.Add("Closed by manager.");
        if (!accessible) reasons.Add("No route from a ground lobby.");
        if (op.Staff < rule.Staff) reasons.Add("Insufficient staff for service.");
        if (!HasUtilities(roomId)) reasons.Add("Utility capacity exceeded.");
        if (Metered && op.Open && ReadGrid() is {} meter &&
            meter.Output.TryGetValue(meter.Branches.At(room.Floor,room.X),out var branch) &&
            branch.Consumers.TryGetValue(roomId,out var supply))
        {
            void CheckCoverage(string label,UtilityFlow flow)
            {
                if (flow.Served) return;
                factors=[..factors,new(label,(int)Math.Clamp(100*flow.Delivered/flow.Demand,0,100))];
                reasons.Add("Utility service · "+flow.Reason);
            }
            CheckCoverage("Fresh air",supply.Air);
            CheckCoverage("Heating",supply.Heating);
            CheckCoverage("Cooling",supply.Cooling);
            CheckCoverage("Network",supply.Data);
            CheckCoverage("Local applications",supply.Apps);
            CheckCoverage("Waste collection",supply.Waste);
        }
        if (op.Dirty || op.Cleanliness < 70) reasons.Add("Room is awaiting cleaning.");
        if (op.Condition < 70) reasons.Add("Room condition needs maintenance.");
        if ((op.Dirty || op.Cleanliness < 70 || op.Condition < 70)
            && DiagnoseServiceAccess(roomId, ServiceActivity(NeededServiceKind(op))).Status != RouteStatus.Reachable)
            reasons.Add("Maintenance cannot reach this floor.");
        if (value < 75) reasons.Add("Price is high relative to current demand.");
        if (travel < 80) reasons.Add("Long journeys or elevator waits.");
        if (experience.CompletionScore < 75) reasons.Add("Recent activities could not be completed.");
        if (!securityCovered) reasons.Add("Security coverage is below peak demand.");
        var neighborhood = AssessNeighborhood(room, rule.Model);
        if (neighborhood.Noise.Points >= 8) reasons.Add(NoiseComplaint);
        var location = Locations.Get(LocationId).Demand;
        var modifier = rule.Model switch { "Office" => location.Office, "Home" or "Condo" => location.Residential, "Hotel" => location.Hotel, _ => location.Retail };
        // Price has a direct effect as well as its slower effect through satisfaction.
        var score = (int)Math.Clamp((100m - Math.Max(0, ratio - 1) * 45) * modifier
            * (.5m + experience.Satisfaction / 200m) * Math.Min(op.Cleanliness, op.Condition) / 100m
            * ProductDemandMultiplier(roomId) / 100m + neighborhood.NetPoints, 0, 100);
        if (rule.Model == "Food" && HasRestroomService(roomId)) score = Math.Min(100, score + 12);
        if (!available || op.Condition < 30 || op.Cleanliness < 35) score = 0;
        return new(score, experience.Satisfaction, Array.AsReadOnly(factors), reasons.AsReadOnly(), neighborhood);
    }

    private void RecordTravelExperience(PersonState person)
    {
        if (!_experiences.TryGetValue(person.RoomId, out var current)) return;
        var seconds = Math.Clamp(Tick - person.CreatedAt, 0, 86400);
        _experiences[person.RoomId] = current with { LastTravelSeconds = seconds };
    }

    private void RecordManagementOutcome(long roomId, bool completed)
    {
        if (_experiences.TryGetValue(roomId, out var current))
            _experiences[roomId] = current with { CompletionScore = Math.Clamp(current.CompletionScore + (completed ? 8 : -15), 0, 100) };
    }

    // Only private, short-lived scoring readers have this index. The serial
    // simulation keeps its direct lookup as the reference implementation.
    private IReadOnlyDictionary<long, long>? _demandWaits;

    private void EvaluateDemand(int count, Action<GameSession, int> score)
    {
        int chunks = Math.Min(TowerWorkers.Count, count / 16);
        if (chunks < 2)
        {
            for (int i = 0; i < count; ++i) score(this, i);
            return;
        }

        // All eligible candidates need the same supply reading and queue snapshot.
        // Finish any lazy measurement here, before freezing the owner for the batch.
        if (Metered) _ = ReadGrid();
        var waits = new Dictionary<long, long>();
        foreach (var journey in Transport.Journeys)
            if (journey.State == JourneyState.Waiting &&
                _people.TryGetValue(journey.PersonId, out var person) && person.Role != "Staff")
                waits[person.RoomId] = Math.Max(waits.GetValueOrDefault(person.RoomId), Tick - journey.WaitSinceTick);
        var routes = Transport.RouteReaders(chunks);
        TowerWorkers.For(chunks, chunk =>
        {
            // A read-only view lasts only until For joins. The owner performs no
            // writes meanwhile. Route caches and result slots are private per range.
            var reader = (GameSession)MemberwiseClone();
            reader.Transport = routes[chunk];
            reader._demandWaits = waits;
            reader._presentations = null;
            int end = count * (chunk + 1) / chunks;
            for (int i = count * chunk / chunks; i < end; ++i) score(reader, i);
        }, minimumBatch: 1);
    }

    private void UpdateSatisfaction()
    {
        SynchronizeSatisfaction();
        var rooms = _experiences.Keys.ToArray();
        DemandAssessment[]? estimates = null;
        if (TowerWorkers.Count > 1 && rooms.Length >= 32)
        {
            estimates = new DemandAssessment[rooms.Length];
            EvaluateDemand(rooms.Length, (reader, i) => estimates[i] = reader.DemandFor(rooms[i]));
        }
        // Assessments only depend on their own room's prior experience. Apply
        // scores and allocate complaint IDs in the original stable room order.
        for (int index = 0; index < rooms.Length; ++index)
        {
            var id = rooms[index];
            var assessment = estimates?[index] ?? DemandFor(id);
            if ((Tick + ClockOriginSeconds) % 3600 == 0)
            {
                var current = _experiences[id];
                var target = Math.Clamp((int)assessment.Factors.Average(f => f.Score) + assessment.Neighborhood.NetPoints, 0, 100);
                var step = Math.Clamp(target - current.Satisfaction, -Rules.Management.SatisfactionStepPerHour, Rules.Management.SatisfactionStepPerHour);
                _experiences[id] = current with { Satisfaction = current.Satisfaction + step };
            }
            var causes = assessment.Reasons.ToHashSet(StringComparer.Ordinal);
            foreach (var complaint in _complaints.Where(c => c.RoomId == id && c.ResolvedTick == null).ToArray())
                if (!causes.Contains(complaint.Message)) _complaints[_complaints.IndexOf(complaint)] = complaint with { ResolvedTick = Tick };
            foreach (var reason in causes.Order(StringComparer.Ordinal))
                if (!_complaints.Any(c => c.RoomId == id && c.Message == reason && c.ResolvedTick == null))
                    _complaints.Add(new ComplaintState(_nextComplaintId++, id, ComplaintCode(reason), reason, Tick, null));
        }
        var resolved = _complaints.Where(c => c.ResolvedTick != null).OrderByDescending(c => c.ResolvedTick).Skip(Rules.Management.ComplaintHistoryLimit).Select(c => c.Id).ToHashSet();
        _complaints.RemoveAll(c => resolved.Contains(c.Id));
        if ((Tick + ClockOriginSeconds) % 3600 == 0)
        {
            Reputation = _experiences.Count == 0 ? 75 : (int)_experiences.Values.Average(e => e.Satisfaction);
            _satisfactionHistory.Add(new(Tick, Reputation));
            if (_satisfactionHistory.Count > Rules.Management.SatisfactionHistoryHours) _satisfactionHistory.RemoveAt(0);
        }
    }

    private static string ComplaintCode(string message) => message switch {
        _ when message.StartsWith("Utility service · ",StringComparison.Ordinal) => "Utilities",
        "Closed by manager." => "Closed", "No route from a ground lobby." => "Access",
        "Insufficient staff for service." => "Staff", "Utility capacity exceeded." => "Utilities",
        "Room is awaiting cleaning." => "Cleaning", "Room condition needs maintenance." => "Condition",
        "Maintenance cannot reach this floor." => "ServiceRoute", "Price is high relative to current demand." => "Price",
        "Long journeys or elevator waits." => "Travel", "Recent activities could not be completed." => "Completion",
        "Security coverage is below peak demand." => "Security", NoiseComplaint => "NeighborhoodNoise", _ => "Unknown"
    };

    private SatisfactionSnapshot CaptureSatisfaction() => new(_nextComplaintId, _experiences.Values.ToArray(), _complaints.ToArray(), _satisfactionHistory.ToArray());
    private void RestoreSatisfaction(SatisfactionSnapshot state)
    {
        Require(state != null && state.Experiences != null && state.Complaints != null && state.History != null && state.NextComplaintId > 0, "Missing satisfaction state.");
        _experiences.Clear(); _complaints.Clear(); _satisfactionHistory.Clear();
        foreach (var item in state.Experiences)
        {
            Require(item != null && _operations.ContainsKey(item.RoomId) && !_experiences.ContainsKey(item.RoomId)
                && item.Satisfaction is >= 0 and <= 100 && item.CompletionScore is >= 0 and <= 100 && item.LastTravelSeconds is >= 0 and <= 86400, "Invalid room experience.");
            _experiences.Add(item.RoomId, item);
        }
        Require(_experiences.Count == _operations.Count, "Missing room experience.");
        var ids = new HashSet<long>(); var active = new HashSet<(long, string)>();
        foreach (var item in state.Complaints)
        {
            Require(item != null && item.Id > 0 && item.Id < state.NextComplaintId && ids.Add(item.Id) && _operations.ContainsKey(item.RoomId)
                && item.CreatedTick >= 0 && item.CreatedTick <= Tick && (item.ResolvedTick == null || item.ResolvedTick >= item.CreatedTick && item.ResolvedTick <= Tick)
                && !string.IsNullOrWhiteSpace(item.Message) && item.Message.Length <= 200 && item.Code != "Unknown" && item.Code == ComplaintCode(item.Message), "Invalid complaint.");
            Require(item.ResolvedTick != null || active.Add((item.RoomId, item.Code)), "Duplicate active complaint.");
            _complaints.Add(item);
        }
        Require(_complaints.Count(c => c.ResolvedTick != null) <= Rules.Management.ComplaintHistoryLimit && active.Count <= _operations.Count * 12, "Complaint history exceeds limits.");
        long lastTick = -1;
        foreach (var sample in state.History)
        {
            Require(sample != null && sample.Tick > lastTick && sample.Tick <= Tick && (sample.Tick + ClockOriginSeconds) % 3600 == 0
                && (lastTick < 0 || sample.Tick - lastTick == 3600) && sample.Score is >= 0 and <= 100, "Invalid satisfaction history.");
            _satisfactionHistory.Add(sample); lastTick = sample.Tick;
        }
        Require(state.History.Length <= Rules.Management.SatisfactionHistoryHours, "Satisfaction history exceeds limits.");
        _nextComplaintId = state.NextComplaintId;
    }
}
