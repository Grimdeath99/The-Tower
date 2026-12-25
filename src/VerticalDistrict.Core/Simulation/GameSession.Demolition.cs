using System.Globalization;

namespace VerticalDistrict.Core.Simulation;

/// <summary>A read-only offer for one entire facility. A blocked offer never moves money.</summary>
public sealed record RoomDemolitionQuote(long RoomId, string Name, CommandResult Check, string Detail, bool NeedsConfirmation)
{
    public long NetMinor => Check.Success ? -Check.CostMinor : 0;
    public long DepartureMinor { get; init; }
    public long SalvageMinor => NetMinor - DepartureMinor;
    internal string Scope { get; init; } = "";
}

public sealed partial class GameSession
{
    public RoomDemolitionQuote QuoteDemolition(long id) => PrepareDemolition(id, out _, out _);

    // All placement, contract, route and payment checks run against the same simulation tick.
    // The returned movement plan contains only preflighted operations, never cursor coordinates.
    private RoomDemolitionQuote PrepareDemolition(long id, out Action movePeople, out Action settleParking)
    {
        settleParking = () => { };
        movePeople = () => { };
        var room = Room(id);
        var name = room == null ? "Room" : World.Catalog.Get(room.DefinitionId).Name;
        RoomDemolitionQuote Block(string reason) => new(id, name, new(false, reason, EntityId: id), reason, false);
        var check = World.ValidateDemolishRoom(id);
        if (!check.Success || room == null) return Block(check.Message);
        if (OwnershipDemolitionBlocker(id) is { } ownership)
        {
            if (OwnershipFor(id) is { Status: CondoOwnershipStatus.Owned } sale)
            {
                var cost = (sale.AgreedPriceMinor / 100m).ToString("N2", CultureInfo.InvariantCulture);
                return Block($"Buy back the condo for ${cost} first. " + (sale.AgreedPriceMinor > World.CashMinor
                    ? "Insufficient cash for repayment." : "Wait for the owners to leave."));
            }
            return Block(ownership);
        }
        if (_operations.TryGetValue(id, out var op) && op.CondoSold) return Block("Buy back the condominium before demolition.");
        if (_pendingBilling.Any(batch => batch.Obligations.Any(bill => bill.RoomId == id)))
            return Block("Settle the unpaid billing period before removing this room.");
        if (room.LobbyHeight is > 1)
            for (int level = room.Floor + 1; level < room.Floor + World.RoomHeight(room); level++)
                for (int x = room.X; x < room.X + World.RoomWidth(room); x++)
                    if (Transport.Occupies(x, level))
                        return Block("Reroute the transport passing through this lobby first.");
        if (room.DefinitionId == "lobby" && room.Floor == 0 && World.SkyStructures.Count > 0
            && !World.Rooms.Any(r => r.DefinitionId == "lobby" && r.Floor == 0 && r.Id != room.Id))
            return Block("Keep a ground entrance while elevated public halls remain.");
        if (room.DefinitionId == "lobby" && _people.Count > 0)
            return Block("The entrance must stay while people remain in the tower.");
        if (DisplacementBlocker(id, out movePeople) is { } blocked) return Block(blocked);

        var affected = _people.Values.Where(p => p.RoomId == id || p.ServiceTargetId == id || OutingFor(p.Id)?.OriginRoomId == id).ToArray();
        // Drivers pay on departure. Settle only physical stays, never future arrivals or
        // drivers who paid on a previous tick. Record each sale before the structural entry.
        var parked = affected.Where(p => p.Role == "Driver" && AssignmentRoom(p) == id
            && (p.Activity == PersonActivity.Visiting || _outings.ContainsKey(p.Id))).ToArray();
        long departures = 0;
        if (parked.Length != 0 && op != null)
        {
            if (parked.Any(p => !_wallets.TryGetValue(p.Id, out var wallet) || wallet.AdmissionQuoteMinor == null
                || wallet.BalanceMinor < wallet.AdmissionQuoteMinor))
                return Block("A parked vehicle has no valid funded parking quote.");
            var charges = parked.Select(p => new FinancialPosting(id, _wallets[p.Id].AdmissionQuoteMinor!.Value,
                "Parking.Departure", $"Parking stay completed by vehicle #{p.Id}.")).ToArray();
            if (!PrepareBatch(charges, out var post, -check.CostMinor))
                return Block("Final parking charges and salvage exceed the supported accounting range.");
            settleParking = () =>
            {
                var sequence = (long)World.Ledger.Count + 1;
                post();
                for (int i = 0; i < parked.Length; i++)
                    DebitWallet(parked[i].Id, sequence + i, charges[i].Amount);
            };
            departures = charges.Sum(charge => charge.Amount);
        }
        if (_offices.TryGetValue(id, out var state) && state.TenantId > 0 &&
            _tenants[state.TenantId] is { Status: TenancyStatus.Active } lease)
        {
            departures = AccruedOffice(state, lease) / 86400;
            if (departures > 0 && !PrepareBatch([new FinancialPosting(id, departures, "Lease.Office",
                    $"Tenant #{lease.Id}, final rent.")], out settleParking, -check.CostMinor))
                return Block("Final office rent and salvage exceed the supported accounting range.");
        }
        var attached = PiecesFor(id).ToArray();
        long furnishingRefund = attached.Sum(PieceRefund);
        if (attached.Length > 0 && (World.Ledger.Count >= int.MaxValue - attached.Length
            || World.CashMinor > long.MaxValue - furnishingRefund + check.CostMinor))
            return Block("Combined room and decoration salvage exceeds the supported accounting range.");
        var care = DaycareSlots(id).Length;
        var confirm = care > 0 || attached.Length > 0 || affected.Length != 0 || HasDemolitionObligations(id);
        var detail = DescribeDemolitionObligations(id);
        if (state != null && departures > 0) detail += $" Collect ${departures / 100m:N2} in final rent.";
        if (care > 0) detail += $" Cancel {care} care blocks and notify guardians. No fee will be taken.";
        if (attached.Length > 0)
            detail = (detail + $" Remove {attached.Length} attached piece(s) and recover 50% of their cost.").Trim();
        if (parked.Length > 0)
            detail = (detail + $" Collect ${(departures / 100m).ToString("N2", CultureInfo.InvariantCulture)} in final parking fees.").Trim();
        if (affected.Length != 0)
            detail += (detail.Length == 0 ? "" : " ") + (affected.Length == 1
                ? "1 person will reroute." : $"{affected.Length} people will reroute.");
        if (World.Catalog.Get(room.DefinitionId) is { Residential: not null, Height: 2 })
            detail = ("Remove both levels of this home. Keep both floors. " + detail).TrimEnd();
        if ((_leisure.ContainsKey(id) || _facilities.ContainsKey(id)) && World.RoomHeight(room) > 1)
            detail = ($"Remove all {World.RoomHeight(room)} levels of this venue. Keep the floor slabs. " + detail).TrimEnd();
        if (OfficeCatalog.Find(room.DefinitionId) is { } office)
        {
            var scopeText = office.Height == 1 ? "this office" : $"all {office.Height} levels of this office";
            int workers = ContractedOccupancy(id);
            detail = ($"Remove {scopeText}. Keep the floor slabs. "
                + (workers > 0 ? $"Release {workers} employee positions. " : "") + detail).TrimEnd();
        }
        if (room.DefinitionId == "subway" && !room.LegacySubway)
            detail = ("Remove all three levels of this station. Keep the floor slabs. " + detail).TrimEnd();
        if (detail.Length == 0)
            detail = room.DefinitionId == "lobby" ? "Remove the entire lobby. Existing slabs stay." : "Remove the entire room. Keep the floor.";

        // Reconfirm a changed agreement or destination even if its price and headcount match.
        // Changes to unrelated rooms and normal animation do not invalidate this decision.
        var scope = confirm ? string.Join("|", TenantFor(id)?.Id, HotelBookingFor(id)?.Id, op?.NextEventTick,
            string.Join(",", affected.Select(p => $"{p.Id}/{p.Activity}/{p.ServiceTargetId}")),
            string.Join(",", _foodOrders.Values.Where(o => o.RoomId == id && o.Status is FoodOrderStatus.Traveling
                or FoodOrderStatus.Browsing or FoodOrderStatus.Queued or FoodOrderStatus.Serving).Select(o => $"{o.Id}/{o.Status}")),
            string.Join(",", _serviceTasks.Values.Where(t => (t.RoomId == id || t.DepotRoomId == id) && !ServiceTaskIsTerminal(t))
                .Select(t => $"{t.Id}/{t.Status}"))) : "";
        if (confirm) scope += "|" + string.Join(",", _hotelBookings.Values.Where(b => b.RoomId == id && b.Status == HotelBookingStatus.Scheduled).Select(b => b.Id));
        if (care > 0) scope += "|" + string.Join(",", _serviceVisits.Values.Where(v => v.RoomId == id).Select(v => v.Id));
        if (attached.Length > 0) scope += "|" + string.Join<DecorPiece>(",", attached);
        return new(id, name, check with { CostMinor = check.CostMinor - departures - furnishingRefund }, detail, confirm)
            { Scope = scope, DepartureMinor = departures };
    }

    private static CommandResult ValidateConsent(RoomDemolitionQuote current, RoomDemolitionQuote? accepted)
    {
        if (!current.Check.Success) return current.Check;
        if (accepted != null && current != accepted)
            return new(false, "This room or its obligations changed. Review it again before demolition.");
        if (current.NeedsConfirmation && accepted == null)
            return new(false, "Confirm demolition first. " + current.Detail);
        return current.Check;
    }

    public CommandResult ValidateDemolishRoom(long id) => ValidateConsent(QuoteDemolition(id), null);

    public CommandResult DemolishRoom(long id, RoomDemolitionQuote? accepted = null)
    {
        var current = PrepareDemolition(id, out var movePeople, out var settleParking);
        var check = ValidateConsent(current, accepted);
        if (!check.Success) return check;
        // The accepted quote preflights every element of this synchronous batch.
        settleParking();
        foreach (var piece in PiecesFor(id))
        {
            var sale = World.ApplyOperatingTransaction(PieceRefund(piece), Tick, "Decor.Remove", id,
                $"Salvaged {DecorCatalog.Get(piece.DefinitionId).Name} #{piece.Id} with its host.", piece);
            if (!sale.Success) throw new InvalidOperationException(sale.Message);
        }
        var result = World.DemolishRoom(id);
        if (!result.Success) return result;
        StopShowcase(id);
        _prestigeEvents.Landmarks.Remove(id);
        movePeople();
        foreach (var t in _visits.Values.Where(t => t.RoomId == id).ToArray()) _visits.Remove(t.PersonId);
        _leisure.Remove(id);
        RemoveService(id);
        ForgetDecorVisits(id);
        ForgetTrafficRoom(id);
        ResolveDecorAttachments(id);
        ResolveDemolitionObligations(id);
        _operations.Remove(id);
        ForgetUtility(id);
        SynchronizeSatisfaction();
        return result with { CostMinor = check.CostMinor };
    }
}
