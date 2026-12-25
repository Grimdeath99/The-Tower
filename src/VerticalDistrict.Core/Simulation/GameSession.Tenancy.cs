namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    private readonly SortedDictionary<long, TenantContract> _tenants = new();
    private readonly Dictionary<long, long> _tenantMembers = new();
    private long _nextTenantId = 1;
    public IReadOnlyList<TenantContract> Tenants => _tenants.Values.Select(CloneTenant).ToArray();
    private static TenantContract CloneTenant(TenantContract tenant) => tenant with { MemberIds = tenant.MemberIds.ToArray() };
    public TenantContract? TenantFor(long roomId)
        => _tenants.Values.LastOrDefault(t => t.RoomId == roomId && t.Status != TenancyStatus.Ended) is { } tenant ? CloneTenant(tenant) : null;
    public int ContractedOccupancy(long roomId) => TenantFor(roomId)?.MemberIds.Length ?? 0;
    private TenantContract? TenantForPerson(long personId)
        => _tenantMembers.TryGetValue(personId, out var id) ? _tenants.GetValueOrDefault(id) : null;

    public CommandResult EndTenancy(long roomId)
    {
        if (TenantFor(roomId) is not { } tenant) return new(false, "This room has no active tenancy.");
        RequestTenantDeparture(tenant, "The manager ended this tenancy.");
        return new(true, "Tenancy ended. Members inside will leave through their physical routes.");
    }
    private void RequestTenantDeparture(TenantContract tenant, string reason)
    {
        if (tenant.Status is TenancyStatus.Departing or TenancyStatus.Ended) return;
        if (_offices.TryGetValue(tenant.RoomId, out var state))
        {
            if (!SettleOffice(state, tenant)) return;
            tenant = _tenants[tenant.Id];
        }
        foreach (long id in tenant.MemberIds) ClearRoleLink(id);
        _tenants[tenant.Id] = tenant with { Status = TenancyStatus.Departing, DepartureReason = reason };
        foreach (var member in tenant.MemberIds) if (!_people.ContainsKey(member)) CloseWallet(member);
        if (_operations.TryGetValue(tenant.RoomId, out var operation)) SetOp(operation with { ContractActive = false });
        Notice($"Tenant #{tenant.Id} is leaving room {tenant.RoomId}: {reason}", "Tenancy", tenant.CompanyId);
        FinishTenantDeparture(tenant.Id);
    }
    private void FinishTenantDeparture(long tenantId)
    {
        if (!_tenants.TryGetValue(tenantId, out var tenant) || tenant.Status != TenancyStatus.Departing
            || tenant.MemberIds.Any(_people.ContainsKey)) return;
        _tenants[tenantId] = tenant with { Status = TenancyStatus.Ended, EndedAtTick = Tick };
        if (tenant.CompanyId != 0) _companyByRoom.Remove(tenant.RoomId);
        if (_offices.TryGetValue(tenant.RoomId, out var state)) ClearOfficeLease(state);
        foreach (var member in tenant.MemberIds) CloseWallet(member);
        TrimBusinessHistory();
    }
    private int LeaseTerm(string id) =>
        LocalRoomCatalog.Find(id)?.Demand ?? OfficeCatalog.Find(id)?.TermDays ?? Rules.Management.LeaseDays;

    private void UpdateTenancies()
    {
        foreach (var tenant in _tenants.Values.ToArray())
        {
            if (tenant.Status == TenancyStatus.Ended) continue;
            if (tenant.Status == TenancyStatus.Departing) { FinishTenantDeparture(tenant.Id); continue; }
            if (_offices.ContainsKey(tenant.RoomId)) continue;
            var room = Room(tenant.RoomId); var op = OperationFor(tenant.RoomId);
            if (room == null || op == null) continue;
            var rule = Rules.For(room.DefinitionId)!;
            var current = tenant;
            // The first appointment holds the entire unit. If nobody made it
            // inside and the arrival window has closed, release an unused hold.
            if (current.LastOccupiedDay == 0 && current.MemberIds.All(id => !_people.ContainsKey(id)) &&
                (current.StartDay < Day || Hour > (current.Kind == "Office" ? 8 : 18)))
            {
                RequestTenantDeparture(current, "Nobody reached the room during the first move-in window.");
                continue;
            }
            if (current.LastReviewDay < Day)
            {
                var healthy = Ready(room, op, rule, false) && DemandFor(room.Id).Satisfaction >= 35;
                var badDays = healthy ? 0 : current.BadDays + 1;
                current = current with { LastReviewDay = Day, BadDays = badDays,
                    Status = healthy ? TenancyStatus.Active : TenancyStatus.Notice,
                    DepartureReason = healthy ? "" : OperatingWarning(room.Id) == "Operating" ? "Satisfaction remains low." : OperatingWarning(room.Id) };
                _tenants[current.Id] = current;
                if (badDays >= Rules.Management.TenantGraceDays)
                { RequestTenantDeparture(current, $"Unresolved service/access complaints for {badDays} daily reviews."); continue; }
            }
            // Renew at the normal arrival hour, after midnight has captured the final old-term home rent.
            if (Day >= current.RenewalDay && Hour == (current.Kind == "Office" ? 8 : 18))
            {
                bool accepted = current.Kind == "Office"
                    ? OfficeProspect(room.Id, op.PriceMinor).Chance == 100
                    : AcceptHomeRenewal(room, op, rule, current, op.PriceMinor);
                if (!accepted)
                { RequestTenantDeparture(current, "The proposed renewal price or service conditions were not accepted."); continue; }
                current = current with { AgreedRentMinor = op.PriceMinor, RenewalDay = Day + LeaseTerm(rule.Id) };
                _tenants[current.Id] = current;
                Notice($"Tenant #{current.Id} renewed room {room.Id} at ${op.PriceMinor / 100m:N2} per day.", "Tenancy", current.CompanyId);
            }
            if (!Ready(room, op, rule, false)) continue;
            var arrivalHour = current.Kind == "Office" ? 8 : 18;
            if (Hour == arrivalHour && current.LastArrivalDay != Day && AutoVisits(room.Id))
            {
                foreach (var member in current.MemberIds)
                {
                    if (_people.ContainsKey(member)) continue;
                    bool office = current.Kind == "Office";
                    int stagger = _legacyTiming ? 0 : (int)(member % (office ? 46 : 22));
                    if (Minute < stagger) continue;
                    int finish = _legacyTiming ? 18 * 60 : 17 * 60 + (int)((member % 46) * 17 % 46);
                    Spawn(room, office ? "Worker" : "Resident",
                        office ? (finish - Hour * 60 - Minute) * 60 : HomeVisitSeconds(member), memberId: member);
                }
                if (current.MemberIds.All(_people.ContainsKey))
                    _tenants[current.Id] = current = current with { LastArrivalDay = Day };
            }
            if (current.Kind == "Office" && Hour >= 9 && Hour < 18 && current.LastOccupiedDay > 0 && current.LastPaidDay < Day)
            {
                if (current.AgreedRentMinor == 0 ||
                    Post(room.Id, current.AgreedRentMinor, "Lease.Office", $"Day {Day}: tenant #{current.Id} office lease, agreed daily rent."))
                {
                    _tenants[current.Id] = current with { LastPaidDay = Day };
                    SetOp(_operations[room.Id] with { LastRentDay = Day, ContractActive = true });
                }
            }
        }
        if (Hour == 8)
        {
            // New listings follow the prior agreements' reviews and departures.
            // No staff, IDs, payments or contracts are issued by scoring workers.
            var offices = World.Rooms.Where(room => Rules.For(room.DefinitionId)?.Model == "Office"
                && AutoVisits(room.Id) && !_offices.ContainsKey(room.Id) && _operations.ContainsKey(room.Id) && TenantFor(room.Id) == null)
                .OrderBy(room => room.Id).ToArray();
            var accepted = new bool[offices.Length];
            EvaluateDemand(offices.Length, (reader, i) =>
            {
                var room = offices[i];
                accepted[i] = reader.OfficeProspect(room.Id, reader._operations[room.Id].PriceMinor).Chance != 0;
            });
            for (int i = 0; i < offices.Length; i++)
            {
                var room = offices[i];
                if (accepted[i]) OfferLease(room, _operations[room.Id], "Office", Rules.For(room.DefinitionId)!.Capacity);
            }
        }
        if (Hour == 18 && Minute % 15 == 0) MatchHouseholds("Home");
    }

    private void OfferLease(RoomInstance room, RoomOperation op, string model, int size, long? rentBudget = null, OfficeDefinition? office = null)
    {
        if (!AutoVisits(room.Id) || AllocatedSlots() + size > TrafficSlotLimit ||
            _nextPersonId > long.MaxValue - size || _nextTenantId == long.MaxValue) return;
        var nextMemberId = checked(_nextPersonId + size);
        var nextTenantId = checked(_nextTenantId + 1);
        var members = Enumerable.Range(0, size).Select(index => _nextPersonId + index).ToArray();
        var tenant = new TenantContract(_nextTenantId, room.Id, model, Day, Day + LeaseTerm(room.DefinitionId),
            op.PriceMinor, members, 0, 0, 0, Day, 0, TenancyStatus.Active, "", 0) { RentBudgetMinor = rentBudget };
        if (model == "Office") tenant = SignCompany(room, tenant);
        _nextPersonId = nextMemberId; _nextTenantId = nextTenantId;
        _tenants.Add(tenant.Id, tenant);
        foreach (var member in members) _tenantMembers.Add(member, tenant.Id);
        SetOp(op with { ContractActive = true });
        if (office != null) { StartOffice(office, tenant); return; }
        if (model == "Office") Notice($"Signed an office lease for room #{room.Id}.", "Tenancy", tenant.CompanyId);
        // Keep the host's coordinated first appointment for existing commute
        // scenarios. Explicitly connected entrances can stagger the first group too.
        foreach (var member in members)
        {
            bool stagger = model == "Office" && (_trafficLobby.HasValue || LocalRoomCatalog.Find(room.DefinitionId) != null) && !_legacyTiming;
            if (stagger && Minute < member % 46) continue;
            int finish = stagger ? 17 * 60 + (int)((member % 46) * 17 % 46) : 18 * 60;
            Spawn(room, model == "Office" ? "Worker" : "Resident",
                model == "Office" ? (finish - Hour * 60 - Minute) * 60 : HomeVisitSeconds(member), memberId: member);
        }
        if (members.All(_people.ContainsKey)) _tenants[tenant.Id] = tenant with { LastArrivalDay = Day };
    }
    private long HomeVisitSeconds(long memberId) => _legacyTiming ? 18 * 3600 :
        ((24 - Hour + 7) * 60 + (memberId % 46) * 17 % 46 - Minute) * 60;
    private void RecordTenantArrival(PersonState person)
    {
        if (TenantForPerson(person.Id) is { } tenant)
            _tenants[tenant.Id] = tenant with { LastOccupiedDay = Day };
    }
    private BillingObligation? HomeRentObligation(long roomId, long day)
    {
        var tenant = TenantFor(roomId); var room = Room(roomId); var op = OperationFor(roomId);
        if (tenant == null || tenant.Kind != "Home" || tenant.Status is TenancyStatus.Departing or TenancyStatus.Ended
            || tenant.LastOccupiedDay == 0 || tenant.LastPaidDay >= day || room == null || op == null
            || !Ready(room, op, Rules.For(room.DefinitionId)!, false)) return null;
        return new BillingObligation(roomId, tenant.AgreedRentMinor, "Lease.Home", $"Day {day}: tenant #{tenant.Id} residential lease due at midnight.", tenant.Id);
    }
    private void RecordHomeRentPaid(BillingObligation obligation, long day)
    {
        var tenant = obligation.TenantId.HasValue ? _tenants.GetValueOrDefault(obligation.TenantId.Value) : TenantFor(obligation.RoomId!.Value);
        if (tenant != null) _tenants[tenant.Id] = tenant with { LastPaidDay = Math.Max(day, tenant.LastPaidDay) };
    }
}
