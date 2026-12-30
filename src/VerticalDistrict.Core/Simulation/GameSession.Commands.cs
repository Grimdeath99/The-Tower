using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    // ConstructionWorld also reconstructs historical ledgers and authors the built-in scenarios.
    // Apply the street-entrance prerequisite here, at the player command boundary, so loading a
    // tower that predates the rule never invents an entrance or changes its transaction history.
    public bool HasGroundLobby => World.Rooms.Any(r => r.DefinitionId == "lobby" && r.Floor == 0);
    public const string LobbyRequired = "Build a lobby on G first. Select Lobby and drag along street level.";

    public FloorProposal QuoteFloorSpan(int floor, int first, int lastExclusive)
    {
        var proposal = World.QuoteFloorSpan(floor, first, lastExclusive);
        if (!HasGroundLobby && proposal.Added != 0)
            return proposal with { Check = new(false, LobbyRequired, proposal.Check.CostMinor) };
        if (proposal.Added != 0 && ConstructionIssue(1, floor, floor) is { } problem)
            return proposal with { Check = new(false, problem) };
        if (proposal.Check.Success && proposal.Added!=0 && CoveredUtility(floor,first,lastExclusive) is { } roof)
            return proposal with { Check=new(false,$"Move {World.Catalog.Get(roof.DefinitionId).Name} #{roof.Id} before covering its roof.",proposal.Check.CostMinor) };
        return proposal;
    }

    public CommandResult BuildFloorSpan(int floor, int first, int lastExclusive)
    {
        var proposal = QuoteFloorSpan(floor, first, lastExclusive);
        if (!proposal.Check.Success || proposal.NoChange) return proposal.Check;
        return World.BuildFloorSpan(floor, first, lastExclusive);
    }

    public LobbyProposal QuoteLobby(int floor, int first, int lastExclusive, int height)
    {
        var quote = World.QuoteLobby(floor, first, lastExclusive, height);
        if (!quote.Check.Success || quote.NoChange) return quote;
        if (ConstructionIssue(1, floor, floor + height - 1) is { } problem)
            return quote with { Check = new(false, problem) };
        if (BlockedLobbyExtension(quote) is { } reason)
            return quote with { Check = quote.Check with { Success = false, Message = reason } };
        foreach (var (left, end) in ConstructionWorld.Runs(quote.Added))
        {
            var placement = Transport.ValidateRoomFootprint(left, floor, end - left, height);
            if (!placement.Success) return quote with { Check = placement with { CostMinor = quote.Check.CostMinor } };
        }
        return quote;
    }

    public CommandResult BuildLobby(int floor, int first, int lastExclusive, int height)
    {
        // Preflight both transport and structure on the command tick. A matching extension
        // retains the existing operation and every reference to its stable room ID.
        var quote = QuoteLobby(floor, first, lastExclusive, height);
        if (!quote.Check.Success || quote.NoChange) return quote.Check;
        var result = World.BuildLobby(floor, first, lastExclusive, height);
        if (result.Success && quote.Check.EntityId == null) SynchronizeConstruction();
        return result;
    }

    public CommandResult ValidateRoom(string id, int x, int floor)
    {
        if (LocalRoomCatalog.Find(id) is { } local && local.Country != LocalRoomCatalog.CountryFor(LocationId))
        {
            if (!local.Worldwide) return new(false, $"{local.Name} can only be built in {local.Country}.");
            if (!local.CanBuild(LocationId, World.Rank))
                return new(false, $"Requires rank {LocalRoomCatalog.ImportRank} · Global Icon for Worldwide imports.");
        }
        if (id == "subway")
        {
            var permit = Locations.ValidateSubway(LocationId, SiteId, World.Rank);
            if (!permit.Success) return permit;
        }
        var result = World.ValidateRoom(id, x, floor);
        if (!result.Success) return result;
        var d = World.Catalog.Get(id);
        if (ConstructionIssue(RequiredRank(d), floor, floor + d.Height - 1) is { } problem) return new(false, problem);
        if (id == HotelCatalog.Sky && (Transport.OverlapsInstallation(x+1,floor+1,2,1) ||
            Transport.Journeys.Any(j => j.Floor == floor+1 && j.X >= x+1 && j.X < x+3)))
            return new(false,"Keep the two upper Sky Suite void bays free of transport and crossings.",result.CostMinor);
        // Every room shares the transport layer. Report the first affected level
        // if a custom district restricts a particular transport family.
        for (int level = floor; level < floor + d.Height; level++)
        {
            var placement = Transport.ValidateRoomFootprint(x, level, d.Width, 1);
            if (!placement.Success) return placement with { Message = $"Floor {level}. {placement.Message}", CostMinor = result.CostMinor };
        }
        if (d.Utility is { } plant) return ValidatePlant(plant,x,floor,result);
        if (d.Office != null)
        {
            if (BlockedOfficeFloor(Entrance, x, floor, d.Height) is int blocked)
                return new(false, OfficeAccessWarning(blocked, x), result.CostMinor);
        }
        else
        {
            // Other upper rooms share the base entrance. The door needs public access in both
            // directions even when the tower uses one-way escalators. Structural replay
            // stays independent of routes that may have changed since construction.
            if ((d.Residential != null && d.Height > 1 || DecorCatalog.IsRoom(id) || d.RequiresConnectedSite()) &&
                (Entrance is not { } lobby || !Transport.CanReach(lobby.Floor, lobby.X, floor, x)
                    || !Transport.CanReach(floor, x, lobby.Floor, lobby.X)))
                return new(false, $"Connect the lower entrance on floor {floor} to an open ground lobby in both directions.", result.CostMinor);
        }
        if (d.RequiresConnectedSite() && id != "subway" && !Metered && World.Rooms.Count >= UtilityCapacity)
            return new(false, "Provide utility capacity by opening a staffed Utility Room.", result.CostMinor);
        if (id == "dock")
        {
            if (floor != 0) return new(false, "Boat terminals connect to the waterfront at ground level.");
            var permit = Locations.ValidateDock(LocationId, SiteId, World.Rank);
            return permit.Success ? result : permit;
        }
        if (id == "parking" && floor >= 0) return new(false, "This garage definition is restricted to basement floors.");
        return result;
    }
    public CommandResult BuildRoom(string id, int x, int floor)
    {
        var check = ValidateRoom(id, x, floor);
        if (!check.Success) return check;
        var result = World.BuildRoom(id, x, floor);
        if (result.Success) SynchronizeConstruction();
        return result;
    }
    public CommandResult ValidateDemolishFloor(int floor)
    {
        if (Enumerable.Range(0, World.SiteWidth).Any(x => Transport.Occupies(x, floor)))
            return new(false, "Remove or reconfigure transport on this floor first.");
        if (Transport.Journeys.Any(j => j.Floor == floor && j.State is not (JourneyState.Arrived or JourneyState.Abandoned)))
            return new(false, "A journey still uses this floor.");
        return World.ValidateDemolishFloor(floor);
    }
    public CommandResult DemolishFloor(int floor) => ValidateDemolishFloor(floor).Success ? World.DemolishFloor(floor) : ValidateDemolishFloor(floor);
    // Unaffordable room listings remain proposals. No contract is signed above the market limits.
    private bool ValidAskingPrice(long id, long price) =>
        price >= 0 && Room(id) is { } room &&
        (price == 0 || LocalRoomCatalog.Find(room.DefinitionId) is not { PriceMinor: 0 }) &&
        (price <= 100_000_000 || Rules.For(room.DefinitionId)?.Model is "Office" or "Home" or "Condo" or "Hotel");

    public CommandResult SetPrice(long id, long price)
    {
        if (!_operations.TryGetValue(id, out var op) || price < 0) return new(false, "Select a room and enter a non-negative amount.");
        if (_plant.ContainsKey(id)) return new(false,"Utility rooms have no rentable space.");
        if (price != 0 && Room(id) is { } host && LocalRoomCatalog.Find(host.DefinitionId) is { PriceMinor: 0 })
            return new(false, "Local services and decor are free.");
        if (op.CondoSold || OwnershipFor(id)?.Status is CondoOwnershipStatus.Owned or CondoOwnershipStatus.Evacuating)
            return new(false, "An owned condo has no active listing.");
        if (!ValidAskingPrice(id, price)) return new(false, "Choose a price from $0 to $1,000,000.");
        if (_facilities.TryGetValue(id, out var service) && ServiceCatalog.Find(service.DefinitionId)!.FeeMinor == 0 && price != 0)
            return new(false, "This service is always free.");
        SetOp(op with { PriceMinor = price }); return new(true, "Asking price updated. Existing leases, orders, hotel bookings and accepted ownership offers keep their agreed price; new decisions use this price.");
    }
    public CommandResult SetStaff(long id, int staff)
    {
        if (!_operations.TryGetValue(id, out var op) || staff is < 0 or > 20) return new(false, "Staff must be between 0 and 20.");
        if (_offices.ContainsKey(id) && staff != 0) return new(false, "The tenant employs its own workers.");
        if (staff < _people.Values.Count(p => p.RoomId == id && p.Role == "Staff")) return new(false, "Wait for routed service workers to return before reducing this allocation.");
        if (_facilities.TryGetValue(id, out var f))
        {
            var d = ServiceCatalog.Find(f.DefinitionId)!;
            if (d.Staff == 0 && staff != 0) return new(false, "This service is self-service.");
            int slots = ServiceCapacity(d, staff);
            if (staff > 0 && (ReservedCapacity(id) > slots || _people.Values.Count(p => p.RoomId == id && p.Role == "Staff") > slots))
                return new(false, "Wait for active requests to finish before reducing this shift.");
        }
        SetOp(op with { Staff = staff });
        if (staff == 0 && f != null && ServiceCatalog.Find(f.DefinitionId)!.Staff > 0) InterruptFacility(id);
        if (_leisure.ContainsKey(id) && staff < Rules.For(Room(id)!.DefinitionId)!.Staff) CancelLeisure(id);
        return new(true, "Staff allocation updated; salaries are charged daily.");
    }
    public CommandResult SetOpen(long id, bool open)
    {
        if (!_operations.TryGetValue(id, out var op)) return new(false, "Unknown room.");
        if (!open && OwnershipFor(id)?.Status == CondoOwnershipStatus.Owned) return new(false, "Owned homes must be bought back before closure.");
        if (open && (OwnershipFor(id)?.Status == CondoOwnershipStatus.Evacuating || OwnershipAwaitingExit(id)))
            return new(false, "Wait for the prior household to physically leave before reopening this unit.");
        SetOp(op with { Open = open });
        if (!open) { StopShowcase(id); CancelDecorBreaks(id); CancelLeisure(id); }
        if (!open) { CloseBusiness(id); CloseOwnershipOffer(id); InterruptFacility(id); }
        if (!open) Notice("Facility closed. Existing occupants will leave by their physical routes; prepaid guests retain their completed stay charge.");
        return new(true, open ? "Facility reopened." : "Facility closed; arrivals stopped and departures requested.");
    }
    public CommandResult SetFilm(long id, int film)
    {
        if (Room(id)?.DefinitionId != "cinema" || film is < 0 or > 2) return new(false, "Choose one of three original programs.");
        SetOp(_operations[id] with { Film = film }); return new(true, "Program updated for future screenings.");
    }
    public CommandResult ScheduleEvent(long id)
    {
        if (Room(id)?.DefinitionId != "event-hall") return new(false, "Select an event hall.");
        var op = _operations[id];
        if (op.NextEventTick > Tick || op.EventPrepared || ReservedCapacity(id) > 0) return new(false, "An event or preparation is already active.");
        var cost = Rules.EventPreparationCostMinor;
        if (World.CashMinor < cost) return new(false, $"Event preparation requires {cost / 100m:N0} currency units.");
        if (!Post(id, -cost, "Event.Preparation", "Prepared an original community event.")) return new(false, "Could not fund preparation.");
        SetOp(_operations[id] with { NextEventTick = Tick + 3600, EventPrepared = true });
        return new(true, "Event scheduled in one game hour. Staff and access are required at the scheduled time.");
    }
    public CommandResult BuyBackCondo(long id)
    {
        if (!_operations.ContainsKey(id) || OwnershipFor(id) is not { Status: CondoOwnershipStatus.Owned } ownership)
            return new(false, "No completed condominium ownership purchase to buy back here.");
        if (ownership.AgreedPriceMinor > 0 && World.CashMinor < ownership.AgreedPriceMinor) return new(false, "Insufficient cash to refund the recorded sale price.");
        if (!Post(id, -ownership.AgreedPriceMinor, "Condo.Buyback", $"Ownership #{ownership.Id}, owner #{ownership.OwnerId}: returned the original paid purchase price.")) return new(false, "Buyback failed.");
        foreach (long member in ownership.ResidentIds) ClearRoleLink(member);
        _ownerships[ownership.Id] = ownership with { Status = CondoOwnershipStatus.Evacuating, ReacquiredAtTick = Tick,
            BuybackLedgerSequence = World.Ledger[^1].Sequence, EndReason = "Ownership repurchased; assigned residents must physically leave." };
        SetOp(_operations[id] with { CondoSold = false, CondoSaleMinor = 0, ContractActive = false, Open = false });
        FinishOwnershipDeparture(ownership.Id);
        return new(true, "Ownership repurchased. Residents will depart; then demolition is available.");
    }
    public CommandResult RepairRoom(long id)
    {
        if (!_operations.TryGetValue(id, out var op)) return new(false, "Select a room.");
        if (!op.Dirty && op.Condition >= 85 && op.Cleanliness >= 85 && !UtilityRepairRequested(id))
            return new(false, "This room does not need cleaning or repair.");
        if (RoomCareFor(id) is { } existing && ServiceTaskIsClaimed(existing))
            return new(true, "A worker is already assigned to this room.");
        AssignServiceWork(id);
        if (RoomCareFor(id) is not { } work || !ServiceTaskIsClaimed(work))
            return new(false, "No available worker can reach this room. Check depot staffing, current jobs and service routes.");
        Notice($"A maintenance worker has been dispatched to room {id}.");
        return new(true, "Worker dispatched. Cleaning and repairs occur after travel and on-site work.");
    }
    public CommandResult TriggerLiftDisruption(int bankId)
    {
        var result = Transport.SetBankOutOfService(bankId, true);
        if (result.Success) Notice($"Elevator bank {bankId} is out of service. Choose Elevator Management → Configure bank → Restore service.", "Warning");
        return result;
    }
}
