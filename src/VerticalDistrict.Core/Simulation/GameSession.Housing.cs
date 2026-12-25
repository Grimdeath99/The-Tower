namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    public long HousingBudgetLimit(string model) => model switch
    {
        "Home" => CurrentTuning.HouseholdRentLimitMinor,
        "Condo" => CurrentTuning.PurchaseLimitMinor,
        _ => throw new ArgumentOutOfRangeException(nameof(model))
    };

    // Use the member's position on the agreement, even if a housemate is away.
    public int ResidentialMemberIndex(long roomId, long personId)
    {
        if (TenantForPerson(personId) is { Kind: "Home", Status: not TenancyStatus.Ended } tenant && tenant.RoomId == roomId)
            return Array.IndexOf(tenant.MemberIds, personId);
        if (OwnershipForResident(personId) is { Status: CondoOwnershipStatus.Owned or CondoOwnershipStatus.Evacuating } title
            && title.RoomId == roomId) return Array.IndexOf(title.ResidentIds, personId);
        return -1;
    }

    private sealed record HomeOffer(RoomInstance Room, RoomOperation Operation, BusinessRule Rule,
        ResidentialProfile Layout, int TravelSeconds, DemandAssessment Demand);
    private readonly record struct Applicant(int People, long Budget, string Preference);

    private HomeOffer? AvailableHome(RoomInstance room, string tenure, long? proposed = null)
    {
        if (Rules.For(room.DefinitionId) is not { } rule || rule.Model != tenure
            || World.Catalog.Get(room.DefinitionId).Residential is not { } layout
            || OperationFor(room.Id) is not { Open: true, ContractActive: false, Dirty: false } op
            || !CanAffordContract(tenure, proposed ?? op.PriceMinor) || !Ready(room, op, rule)
            || (tenure == "Home" ? TenantFor(room.Id) != null : CondoStateFor(room.Id) != CondoAvailability.Available)
            || Entrance is not { } door
            || Transport.PublicTripSeconds(door.Floor, door.X, room.Floor, room.X) is not int seconds) return null;
        if (proposed.HasValue) op = op with { PriceMinor = proposed.Value };
        var demand = AssessDemand(room.Id, proposed);
        if (demand.Score < Rules.Management.MinContractDemand) return null;
        int previous = (int)(_experiences.GetValueOrDefault(room.Id)?.LastTravelSeconds ?? 0);
        return new(room, op, rule, layout, Math.Max(seconds, previous), demand);
    }

    private static int PreferenceScore(HomeOffer offer, Applicant applicant)
    {
        var area = offer.Demand.Neighborhood;
        int preference = applicant.Preference switch
        {
            "access" => -Math.Min(24, offer.TravelSeconds / 4),
            "quiet" => -area.Noise.Points,
            "shopping" => area.Amenity.Points,
            "services" => (offer.Operation.Cleanliness + offer.Operation.Condition - 200) / 5,
            _ => 0
        };
        // A larger flat remains eligible. Spare beds never increase demand or admissions.
        return offer.Demand.Score + preference + (offer.Layout.Prefers(applicant.Preference) ? 5 : 0)
            - 5 * (offer.Rule.Capacity - applicant.People)
            - (int)(12 * offer.Operation.PriceMinor / Math.Max(1L, applicant.Budget));
    }

    // Before the expansion the 18:00 intake generated a full household for every unit.
    // These cohorts are independent of bed counts. No actor, wallet or identity is
    // created until the household has selected a single feasible contract.
    private static readonly int[] HouseholdSizes = [2, 1, 4, 2, 1, 3, 5, 2, 6, 1, 3, 7];
    private static readonly string[] Preferences = ["access", "shopping", "quiet", "services"];

    private IEnumerable<(HomeOffer Offer, Applicant Family)> HouseholdMatches(
        string tenure, long intakeTick, long? editedRoom = null, long? proposed = null)
    {
        var homes = World.Rooms.Where(room => Rules.For(room.DefinitionId)?.Model == tenure).ToArray();
        var eligible = new HomeOffer?[homes.Length];
        EvaluateDemand(homes.Length, (reader, i) =>
        {
            var room = homes[i];
            eligible[i] = reader.AvailableHome(room, tenure, room.Id == editedRoom ? proposed : null);
        });
        // Select households sequentially. MatchHouseholds rechecks the winning
        // listing against the owner's current occupancy before each contract.
        var offers = eligible.OfType<HomeOffer>().OrderBy(o => o.Room.Id).ToList();
        long ceiling = HousingBudgetLimit(tenure);
        long time = intakeTick + ClockOriginSeconds;
        int first = (int)((time / 86400 * 5 + time % 3600 / 900 * 3) % HouseholdSizes.Length);
        for (int i = 0; i < 3 && offers.Count != 0; i++)
        {
            int index = (first + i) % HouseholdSizes.Length;
            var applicant = new Applicant(HouseholdSizes[index], ceiling * (i == 1 ? 80 : 100) / 100,
                Preferences[index % Preferences.Length]);
            var chosen = offers.Where(o => o.Rule.Capacity >= applicant.People && o.Operation.PriceMinor <= applicant.Budget)
                .MaxBy(o => PreferenceScore(o, applicant));
            if (chosen == null) continue;
            offers.Remove(chosen);
            yield return (chosen, applicant);
        }
    }

    private void MatchHouseholds(string tenure)
    {
        long ceiling = HousingBudgetLimit(tenure);
        foreach (var (chosen, applicant) in HouseholdMatches(tenure, Tick))
        {
            if (!AutoVisits(chosen.Room.Id) || AvailableHome(chosen.Room, tenure) is not { } live || live.Operation.PriceMinor > applicant.Budget
                || live.Rule.Capacity < applicant.People) continue;
            if (tenure == "Home") OfferLease(live.Room, live.Operation, tenure, applicant.People,
                applicant.Budget == ceiling ? null : applicant.Budget);
            else OfferPurchase(live.Room, live.Operation, applicant.People, applicant.Budget);
        }
    }

    public CommandResult PreviewHouseholdMove(long rentalRoomId, long destinationRoomId)
    {
        if (TenantFor(rentalRoomId) is not { Kind: "Home", Status: TenancyStatus.Active or TenancyStatus.Notice,
                LastOccupiedDay: > 0 } source)
            return new(false, "Select a household that has moved into a rental.");
        if (Hour is < 8 or >= 18 || source.MemberIds.Any(id => _people.ContainsKey(id) || _outings.ContainsKey(id)))
            return new(false, "Move between 08:00 and 18:00 once every member is outside the tower.");
        if (_pendingBilling.Any(b => b.Obligations.Any(o => o.TenantId == source.Id)))
            return new(false, "Settle outstanding rent before moving.");
        if (Room(destinationRoomId) is not { } room || Rules.For(room.DefinitionId) is not { Model: "Home" or "Condo" } rule)
            return new(false, "Choose a residential destination.");
        if (rule.Model == "Condo" && _nextOwnershipId == long.MaxValue)
            return new(false, "No further ownership IDs are available.");
        if (source.MemberIds.Length > rule.Capacity) return new(false, "The whole household must fit in the new home.");
        if (AvailableHome(room, rule.Model) is not { } offer || rule.Model == "Home" && offer.Operation.PriceMinor > source.RentBudgetMinor)
            return new(false, "The home needs an available listing, an affordable price, demand and a return route.");
        return new(true, rule.Model == "Home" ? "Replace the lease at the new daily rent." : "End the lease and complete the purchase now.",
            offer.Operation.PriceMinor, destinationRoomId);
    }

    // Moves are a single command between commutes. There are no in-flight jobs, reservations
    // or journeys to retarget. The household keeps its member IDs, wallets and receipts.
    public CommandResult MoveHousehold(long rentalRoomId, long destinationRoomId)
    {
        var check = PreviewHouseholdMove(rentalRoomId, destinationRoomId);
        if (!check.Success) return check;
        var lease = TenantFor(rentalRoomId)!;
        var target = _operations[destinationRoomId];
        if (Rules.For(Room(destinationRoomId)!.DefinitionId)!.Model == "Condo")
        {
            long next = checked(_nextOwnershipId + 1);
            var sale = new CondoOwnership(_nextOwnershipId, destinationRoomId, lease.MemberIds[0], lease.MemberIds,
                target.PriceMinor, Tick, NextOwnershipDeparture(Tick), null, null, null, null, 0,
                CondoOwnershipStatus.PendingSale, "") { PurchaseBudgetMinor = HousingBudgetLimit("Condo") };
            if (!SettlePurchase(sale, "household transfer"))
                return new(false, "The purchase could not be posted. The lease is unchanged.");
            _nextOwnershipId = next;
            _tenants.Remove(lease.Id);
            foreach (long member in lease.MemberIds)
            {
                _tenantMembers.Remove(member);
                _ownershipResidents.Add(member, sale.Id);
            }
        }
        else
        {
            _tenants[lease.Id] = new(lease.Id, destinationRoomId, "Home", Day, Day + LeaseTerm(Room(destinationRoomId)!.DefinitionId),
                target.PriceMinor, lease.MemberIds, 0, 0, 0, Day, 0, TenancyStatus.Active, "", 0)
                { RentBudgetMinor = lease.RentBudgetMinor };
            SetOp(target with { ContractActive = true });
        }
        SetOp(_operations[rentalRoomId] with { ContractActive = false });
        Notice($"Household of {lease.MemberIds.Length} moved from room #{rentalRoomId} to #{destinationRoomId}.", "Tenancy");
        return new(true, "Household transferred. Members return to the new home at 18:00.", EntityId: destinationRoomId);
    }
}
