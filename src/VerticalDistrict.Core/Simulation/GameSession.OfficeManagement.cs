namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    public CommandResult QuoteOfficeMove(long roomId, long targetId)
    {
        if (!_offices.TryGetValue(roomId, out var from) || !_tenants.TryGetValue(from.TenantId, out var lease)
            || lease.Status != TenancyStatus.Active) return new(false, "Select a signed office lease.");
        var d = OfficeCatalog.Find(Room(roomId)!.DefinitionId)!;
        if (!_offices.TryGetValue(targetId, out var to) || to.TenantId != 0 ||
            Room(targetId) is not { } target || target.DefinitionId != d.Id)
            return new(false, "Choose another vacant suite of the same design.");
        if (lease.MemberIds.Any(_people.ContainsKey) || d.WorksOn(Day) && Hour >= d.OpenHour && Hour < d.CloseHour)
            return new(false, "Move outside working hours once all employees have left.");
        if (OfficeFitting(targetId) || !Ready(target, _operations[targetId], Rules.For(d.Id)!, false))
            return new(false, "The destination must be finished, open, serviced and accessible.");
        return new(true, $"Move {CompanyName(lease.CompanyId)} to #{targetId} with the current lease and proposed rent. Relist #{roomId}.", EntityId: targetId);
    }

    public CommandResult MoveOffice(long roomId, long targetId)
    {
        var quote = QuoteOfficeMove(roomId, targetId);
        if (!quote.Success) return quote;
        var from = _offices[roomId];
        var to = _offices[targetId];
        if (!SettleOffice(from, _tenants[from.TenantId])) return new(false, "Cannot settle current rent.");
        var lease = _tenants[from.TenantId];
        _tenants[lease.Id] = lease with { RoomId = targetId };
        to.TenantId = from.TenantId;
        to.RenewalTick = from.RenewalTick;
        _companyByRoom.Remove(roomId);
        _companyByRoom.Add(targetId, lease.CompanyId);
        to.AccountedAt = Tick;
        to.SearchSeconds = 0;
        // Transfer contract fractions. Whole cents stay in each room's own ledger.
        (to.RentFraction, from.RentFraction) = (from.RentFraction, to.RentFraction);
        ClearOfficeLease(from);
        SetOp(_operations[roomId] with { ContractActive = false });
        SetOp(_operations[targetId] with { ContractActive = true, PriceMinor = _operations[roomId].PriceMinor });
        return new(true, $"{CompanyName(lease.CompanyId)} moved to #{targetId}. Suite #{roomId} is available.", EntityId: targetId);
    }

    public CommandResult QuoteOfficeRenovation(long roomId)
    {
        if (!_offices.ContainsKey(roomId) || OfficeFitting(roomId)) return new(false, "Select a finished office.");
        if (_people.Values.Any(p => AssignmentRoom(p) == roomId) ||
            _serviceTasks.Values.Any(t => t.RoomId == roomId && ServiceTaskIsClaimed(t)))
            return new(false, "Wait until the office is empty and work crews have returned.");
        var op = _operations[roomId];
        if (op.Cleanliness == 100 && op.Condition == 100 && !op.Dirty) return new(false, "Already in excellent condition.");
        long cost = OfficeCatalog.Find(Room(roomId)!.DefinitionId)!.CostMinor / 10;
        if (World.CashMinor < cost) return new(false, "Insufficient renovation funds.", cost);
        return new(true, $"Restore all levels to full condition and cleanliness for ${cost / 100m:N0}. Keep the lease.", cost, roomId);
    }

    public CommandResult RenovateOffice(long roomId)
    {
        var quote = QuoteOfficeRenovation(roomId);
        if (!quote.Success) return quote;
        if (!Post(roomId, -quote.CostMinor, "Maintenance.Repair", $"Renovated office #{roomId}."))
            return new(false, "Unable to fund this renovation.");
        SetOp(_operations[roomId] with { Condition = 100, Cleanliness = 100, Dirty = false });
        if (RoomCareFor(roomId) is { } task) FinishServiceTask(task, ServiceTaskStatus.Cancelled, "Resolved by renovation.");
        return new(true, "Office renovated. Lease terms unchanged.", quote.CostMinor, roomId);
    }
}
