namespace VerticalDistrict.Core.Simulation;

public enum RoomEdit { Price, Offering, Staff, Open, EndLease, Repurchase, Insulation, Maintenance, Film, Event }

/// <summary>Transient form guard. Only the gameplay command result belongs in a save.</summary>
public sealed class RoomEditDraft
{
    // Capture only state relevant to the terms, never a list position or an entire room snapshot.
    internal sealed record Terms(bool Open, long Price, int Staff, string? Product, int Film,
        long? Lease, TenancyStatus? Tenancy, long? RenewalDay, long? Rent,
        long? Title, CondoOwnershipStatus? Ownership, long? Buyback,
        long? Booking, HotelBookingStatus? Stay, ServiceTaskKind? Work, long EventTick);

    public long RoomId { get; }
    public RoomEdit Edit { get; }
    internal object SourceIdentity { get; }
    internal Terms Before { get; }
    internal bool Submitted { get; set; }

    internal RoomEditDraft(GameSession source, long roomId, RoomEdit edit, Terms before)
    {
        SourceIdentity = source.RuntimeIdentity;
        RoomId = roomId;
        Edit = edit;
        Before = before;
    }
}

public sealed partial class GameSession
{
    public IReadOnlyList<RoomEdit> RoomEdits(long id)
    {
        if (Room(id) is not { } room || OperationFor(id) is not { } op || Rules.For(room.DefinitionId) is not { } rule)
            return [];
        var choices = new List<RoomEdit>();
        var owner = rule.Model == "Condo" ? OwnershipFor(id) : null;
        var lease = rule.Model is "Office" or "Home" ? TenantFor(id) : null;
        if (rule.Model is "Office" or "Home" or "Food" or "Shop" or "Hotel" or "Parking" or "Cinema" or "Event" or "Leisure" or "LocalLeisure" or "Advertising"
            || rule.Model == "PublicService" && rule.PriceMinor > 0
            || rule.Model == "Condo" && owner?.Status is null or CondoOwnershipStatus.PendingSale)
            choices.Add(RoomEdit.Price);
        if (rule.Model is "Food" or "Shop" && Rules.ProductsForFacility(room.DefinitionId).Count > 1) choices.Add(RoomEdit.Offering);
        if (rule.Staff > 0 && rule.Model is not ("Office" or "Home" or "Condo")) choices.Add(RoomEdit.Staff);
        if (owner?.Status is not (CondoOwnershipStatus.Owned or CondoOwnershipStatus.Evacuating) &&
            (rule.Model != "Condo" || !OwnershipAwaitingExit(id))) choices.Add(RoomEdit.Open);
        if (rule.Model == "Cinema") choices.Add(RoomEdit.Film);
        if (rule.Model == "Event" && op.Open && !op.EventPrepared && op.NextEventTick <= Tick && ReservedCapacity(id) == 0)
            choices.Add(RoomEdit.Event);
        if (lease?.Status is TenancyStatus.Active or TenancyStatus.Notice) choices.Add(RoomEdit.EndLease);
        if (owner?.Status == CondoOwnershipStatus.Owned) choices.Add(RoomEdit.Repurchase);
        if (CanInsulateModel(rule.Model) && !op.Insulated) choices.Add(RoomEdit.Insulation);
        if ((NeedsCleaning(op) || NeedsMaintenance(op)) && RoomCareFor(id) == null)
            choices.Add(RoomEdit.Maintenance);
        return choices;
    }

    public RoomEditDraft? PrepareRoomEdit(long id, RoomEdit edit)
    {
        if (!RoomEdits(id).Contains(edit) || OperationFor(id) is not { } op) return null;
        var lease = TenantFor(id);
        var owner = OwnershipFor(id);
        // Rate changes apply to future bookings, so check-in needn't invalidate the rate form.
        var booking = edit == RoomEdit.Open ? HotelBookingFor(id) : null;
        return new(this, id, edit, new(op.Open, op.PriceMinor, op.Staff, ProductForRoom(id)?.Id, op.Film,
            lease?.Id, lease?.Status, lease?.RenewalDay, lease?.AgreedRentMinor,
            owner?.Id, owner?.Status, owner?.AgreedPriceMinor, booking?.Id, booking?.Status,
            edit == RoomEdit.Maintenance ? NeededServiceKind(op) : null, op.NextEventTick));
    }

    public bool CanAffordAskingTerms(long id, long price) =>
        Room(id) is { } room && (OfficeCatalog.Find(room.DefinitionId) is { } d
            ? CompanyBudget(d, price) : CanAffordContract(Rules.For(room.DefinitionId)!.Model, price));

    /// <summary>Recheck identity and terms, then dispatch once on the same simulation thread.</summary>
    public CommandResult ApplyRoomEdit(RoomEditDraft draft, long value = 0, string productId = "")
    {
        if (draft.SourceIdentity != RuntimeIdentity || draft.Submitted) return new(false, "This edit has expired. Open a new edit.");
        draft.Submitted = true;
        long id = draft.RoomId;
        if (OperationFor(id) == null) return new(false, "This room has been removed. No change was made.");
        if (PrepareRoomEdit(id, draft.Edit)?.Before != draft.Before)
            return new(false, "Room or agreement changed. Review the current details before editing again.");
        var before = draft.Before;
        return draft.Edit switch
        {
            RoomEdit.Price => SetPrice(id, value),
            RoomEdit.Offering => SetProduct(id, productId),
            RoomEdit.Open => SetOpen(id, !before.Open),
            RoomEdit.Staff when value is >= 0 and <= 20 => SetStaff(id, (int)value),
            RoomEdit.Film when value is >= 0 and <= 2 => SetFilm(id, (int)value),
            RoomEdit.EndLease => EndTenancy(id),
            RoomEdit.Repurchase => BuyBackCondo(id),
            RoomEdit.Insulation => InstallInsulation(id),
            RoomEdit.Event => ScheduleEvent(id),
            RoomEdit.Maintenance => SubmitMaintenance(id),
            _ => new(false, "Invalid management action or value.")
        };
    }

    private CommandResult SubmitMaintenance(long id)
    {
        var dispatch = RepairRoom(id);
        // A blocked request exists even when immediate dispatch was impossible.
        return RoomCareFor(id) is { } task
            ? new(true, $"Task #{task.Id} · {task.Status}. {task.Reason}") : dispatch;
    }
}
