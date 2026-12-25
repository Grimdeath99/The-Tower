namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    /// <summary>Stable across tick publications. A new game or a load always gets a new identity.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public object RuntimeIdentity { get; private set; } = new();

    /// <summary>
    /// Called by the current owner between ticks. Once returned, either session can advance
    /// independently. No save encoding, validation, RNG draws or gameplay commands occur here.
    /// </summary>
    public GameSession ForkForSimulation() => new(this);

    // Rules, catalogues and immutable records are shared. Collections belong to the
    // receiving session. Copy nested storage whenever play can mutate it in place.
    private GameSession(GameSession source)
    {
        RuntimeIdentity = source.RuntimeIdentity;
        _prestige = source._prestige.Copy();
        _prestigeEvents = source._prestigeEvents.Copy();
        _prestigeHotel = source._prestigeHotel.Copy();
        Rules = source.Rules;
        Locations = source.Locations;
        LocationId = source.LocationId;
        SiteId = source.SiteId;
        Sandbox = source.Sandbox;
        TowerName = source.TowerName;
        HasStarterDeck = source.HasStarterDeck;
        Tick = source.Tick;
        _randomState = source._randomState;
        Reputation = source.Reputation;
        CompletedTrips = source.CompletedTrips;
        PeakPopulation = source.PeakPopulation;
        CivicCommuteHistory = source.CivicCommuteHistory;
        Activity = source.Activity;
        _reports.AddRange(source._reports);
        _notices.AddRange(source._notices);

        World = source.World.ForkForSimulation();
        Transport = source.Transport.ForkForSimulation(World);
        Transport.MachineryWearByBank = AdjustLiftWear;
        if (source.Transport.ConflictsWithDecor != null) Transport.ConflictsWithDecor = ConflictsWithPiece;
        AttachTraffic();

        _operations = new(source._operations);
        _people = new(source._people);
        _nextPersonId = source._nextPersonId;
        _outings = new(source._outings);
        _wallets = new(source._wallets);
        _savedTuning = source._savedTuning;
        _experiences = new(source._experiences);
        _nextComplaintId = source._nextComplaintId;
        _complaints.AddRange(source._complaints);
        _satisfactionHistory.AddRange(source._satisfactionHistory);
        _todayRevenue = source._todayRevenue;
        _todayExpenses = source._todayExpenses;
        _todayArrivals = source._todayArrivals;
        _todayDepartures = source._todayDepartures;
        _todayAbandoned = source._todayAbandoned;
        ForkDailyTraffic(source);
        _liveDay = source.CaptureLiveActivity();
        _billing = source._billing;
        _currentPeriodFirstSequence = source._currentPeriodFirstSequence;
        _legacyFinanceThroughSequence = source._legacyFinanceThroughSequence;
        _financialPeriods.AddRange(source._financialPeriods);
        _pendingBilling.AddRange(source._pendingBilling);

        // Lease members, title holders, receipts, pending obligations and company
        // histories are immutable after issue. Public accessors return copies.
        _tenants = new(source._tenants);
        _tenantMembers = new(source._tenantMembers);
        _nextTenantId = source._nextTenantId;
        _nextOwnershipId = source._nextOwnershipId;
        _legacyOwnershipThroughId = source._legacyOwnershipThroughId;
        _ownerships = new(source._ownerships);
        _ownershipResidents = new(source._ownershipResidents);
        CompanySite = source.CompanySite;
        _companySeed = source._companySeed;
        _companies.AddRange(source._companies);
        _companyByLease = new(source._companyByLease);
        _companyByRoom = new(source._companyByRoom);
        _reservedNames.UnionWith(source._reservedNames);
        foreach (var (id, office) in source._offices) _offices.Add(id, office.Copy());

        _nextFoodOrderId = source._nextFoodOrderId;
        _foodOrders = new(source._foodOrders);
        _foodByPerson = new(source._foodByPerson);
        _activeFoodOrders.UnionWith(source._activeFoodOrders);
        _diningTimers.UnionWith(source._diningTimers);
        _diningToday = new(source._diningToday);
        _legacyRetailThroughOrderId = source._legacyRetailThroughOrderId;
        _selectedProducts = new(source._selectedProducts);
        foreach (var (kind, demand) in source._customerDemand) _customerDemand[kind] = demand;
        foreach (var (id, purchases) in source._shoppingHistory) _shoppingHistory.Add(id, new(purchases));

        _nextBookingId = source._nextBookingId;
        _hotelBookings = new(source._hotelBookings);
        _bookingByPerson = new(source._bookingByPerson);
        _activeHotelBookings.UnionWith(source._activeHotelBookings);
        _hotelNights.AddRange(source._hotelNights);
        _nextHotelOrder = source._nextHotelOrder;
        _hotelOrders = new(source._hotelOrders);
        _hotelWorkLeft = new(source._hotelWorkLeft);
        _hotelOrderByGuest = new(source._hotelOrderByGuest);
        _nextVisit = source._nextVisit;
        _visits = new(source._visits);
        foreach (var (id, venue) in source._leisure)
            _leisure.Add(id, venue with { ResetUntil = [.. venue.ResetUntil] });
        _decorBuiltAt = new(source._decorBuiltAt);
        _decorPieces = new(source._decorPieces);
        foreach (var (id, pieces) in source._piecesByHost) _piecesByHost.Add(id, new(pieces));
        _decorVisits = new(source._decorVisits);
        _pieceEdit = source._pieceEdit;

        _publicSites = source._publicSites;
        _facilities = new(source._facilities);
        _serviceVisits = new(source._serviceVisits);
        _serviceTasks = new(source._serviceTasks);
        _nextServiceTaskId = source._nextServiceTaskId;
        _careToday.UnionWith(source._careToday);
        _collectedToday.UnionWith(source._collectedToday);
        _supplies = new(source._supplies);
        _plant = new(source._plant);
        _stores = new(source._stores);
        _serviceLinks.UnionWith(source._serviceLinks);
        _plantDay = source._plantDay;
        _plantCosts = source._plantCosts;
        _powerFraction = source._powerFraction;
        GridOnline = source.GridOnline;
        WiredOnline = source.WiredOnline;
        AppsOnline = source.AppsOnline;
        // Keep the frozen minute's measurement, with private forecast and booster caches.
        _meterVersion = source._meterVersion;
        if (source._grid is { } grid)
            _grid = new(grid.Branches, grid.Inputs, grid.Output, grid.UnpoweredDrives);
        _lastOutages = source._lastOutages;

        _conditionSince = source._conditionSince;
        _conditionClocks = new(source._conditionClocks, StringComparer.Ordinal);
        _conditionDays = new(source._conditionDays);
        _conditionHours = new(source._conditionHours);
        _trafficCells = source._trafficCells;
        _trafficFromTick = source._trafficFromTick;
        _traffic = new(source._traffic);
        // RecordTraffic only appends to the current hour. Closed hours are sealed
        // and expire as whole buckets. The room-model lookup rebuilds on first use.
        if (source._traffic.TryGetValue(TrafficHour, out var current))
        {
            var rows = _traffic[TrafficHour] = new(current.Count);
            foreach (var (key, tally) in current)
            {
                var copy = new TrafficTally();
                copy.Merge(tally, includeHistogram: true);
                rows.Add(key, copy);
            }
        }
        _presentationRevision = source._presentationRevision;
        // Only sealed room activity values and immutable topology are shared.
        // Dynamic occupant indexes, mutable lists and busy history stay private.
        InheritPresentation(source);
    }
}
