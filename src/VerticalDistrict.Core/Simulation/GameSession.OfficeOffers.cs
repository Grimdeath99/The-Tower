using System.Globalization;
using System.Text.RegularExpressions;

namespace VerticalDistrict.Core.Simulation;

/// <summary>The original office offer now represents one parent unit in any price list.
/// Source session, clock, operation and contract identity participate in record equality.
/// No views retain a writable reference to a household or booking.</summary>
public sealed record OfficeOffer
{
    internal GameSession Source { get; private init; }
    internal long CapturedTick { get; }
    internal RoomOperation Operation { get; }
    internal TenancyStatus? Tenancy { get; }
    public long RoomId => Operation.RoomId;
    public string Category { get; }
    public string Model { get; }
    public string DefinitionId { get; }
    public string Name { get; }
    public int X { get; }
    public int Floor { get; }
    public long? TenantId { get; }
    public long? AgreementId { get; }
    public string Company { get; } = "";
    public string Occupant { get; } = "";
    public string Status { get; }
    public string Event { get; }
    public long BaseMinor { get; }
    public long AskingMinor => Operation.PriceMinor;
    public long? SignedMinor { get; }
    public bool IsLeased => Model is "Home" or "Office" && SignedMinor.HasValue;
    public bool Editable { get; }
    public long DueTick { get; }
    public string Unit => Model switch { "Hotel" => "room", "Condo" => "condo", "Home" => "home", _ => "office" };
    public string Period => Model switch { "Hotel" => "night", "Condo" => "sale", _ => "day" };
    public int Chance => Source.RoomProspect(RoomId, AskingMinor).Chance;
    public string Reason => Editable ? Source.RoomProspect(RoomId, AskingMinor).Reason : "Owned condos have no active listing.";

    // Same-tick forks retain the operation and runtime identity. A load or any
    // intervening clock or terms change must still invalidate the original quote.
    internal bool Matches(OfficeOffer current) =>
        Source.RuntimeIdentity == current.Source.RuntimeIdentity &&
        ReferenceEquals(Operation, current.Operation) &&
        (Source == current.Source ? Equals(current) : (this with { Source = current.Source }).Equals(current));

    internal OfficeOffer(GameSession session, RoomInstance room, BusinessRule rule, RoomOperation op, TenantContract? tenant)
    {
        Source = session;
        CapturedTick = session.Tick;
        Operation = op;
        Model = rule.Model;
        Category = GameSession.PriceCategory(Model)!;
        DefinitionId = room.DefinitionId;
        Name = session.World.Catalog.Get(DefinitionId).Name;
        X = room.X;
        Floor = room.Floor;
        BaseMinor = rule.PriceMinor;
        Editable = session.RoomEdits(room.Id).Contains(RoomEdit.Price) && !op.CondoSold;
        DueTick = Model == "Office" ? session.OfficeProspect(room.Id, op.PriceMinor).DueTick : session.RoomPriceDue(room.Id);
        if (Model == "Hotel")
        {
            var stay = session.HotelBookingFor(room.Id);
            AgreementId = stay?.Id;
            SignedMinor = stay?.AgreedNightlyPriceMinor;
            if (stay != null) Occupant = $"Guest #{stay.PersonId}";
            Status = stay?.Status switch
            {
                HotelBookingStatus.CheckedIn => "Occupied", HotelBookingStatus.Reserved => "Reserved",
                _ => session.HotelStateFor(room.Id).ToString()
            };
            Event = stay?.Status switch
            {
                HotelBookingStatus.CheckedIn => "Checkout", HotelBookingStatus.Reserved => "Check in by", _ => "Booking"
            };
        }
        else if (Model == "Condo")
        {
            var sale = session.OwnershipFor(room.Id);
            AgreementId = sale?.Id;
            SignedMinor = sale?.AgreedPriceMinor;
            bool pending = sale?.Status == CondoOwnershipStatus.PendingSale;
            if (sale != null) Occupant = (pending ? "Buyer #" : "Owner #") + sale.OwnerId;
            Status = sale?.Status switch
            {
                CondoOwnershipStatus.Owned => "Owned", CondoOwnershipStatus.Evacuating => "Moving out",
                CondoOwnershipStatus.PendingSale => "Pending sale", _ => "For sale"
            };
            Event = pending ? "Offer expires" : Editable ? "Intake" : "Off market";
        }
        else
        {
            Tenancy = tenant?.Status;
            AgreementId = TenantId = tenant?.Id;
            if (tenant != null)
            {
                if (Model == "Office") Company = session.CompanyName(tenant.CompanyId);
                Occupant = Model == "Office" ? Company : $"Household #{tenant.Id}";
                if (tenant.Status is TenancyStatus.Active or TenancyStatus.Notice) SignedMinor = tenant.AgreedRentMinor;
            }
            Status = Tenancy switch
            {
                TenancyStatus.Departing => "Moving out", TenancyStatus.Notice => "Notice",
                TenancyStatus.Active => "Leased", _ => "Vacant"
            };
            Event = IsLeased ? "Review" : Model == "Home" ? "Intake" : "Offer";
        }
    }
}

public sealed partial class GameSession
{
    public static string? PriceCategory(string model) => model switch
    {
        "Office" => "Offices", "Home" or "Condo" => "Residential", "Hotel" => "Hotel", _ => null
    };

    // Alerts refresh during play. Locate the next lease from its saved clock.
    public OfficeOffer? NextOfficeRenewal() => UpcomingRenewal(false);
    public OfficeOffer? NextRoomRenewal() => UpcomingRenewal(true);
    private OfficeOffer? UpcomingRenewal(bool includeHomes)
    {
        var next = _tenants.Values.Where(t => (t.Kind == "Office" || includeHomes && t.Kind == "Home") &&
                t.Status is TenancyStatus.Active or TenancyStatus.Notice)
            .MinBy(t => (t.Kind == "Home" ? RoomPriceDue(t.RoomId) :
                _offices.TryGetValue(t.RoomId, out var state) ? state.RenewalTick : StandardOfficeDue(t), t.RoomId));
        if (next == null || Room(next.RoomId) is not { } room) return null;
        return new(this, room, Rules.For(room.DefinitionId)!, _operations[room.Id], next);
    }

    public IReadOnlyList<OfficeOffer> OfficeOffers() => RoomOffers("Offices");

    /// <summary>Always read the tower's parent placements, regardless of UI search and floor filters.</summary>
    public IReadOnlyList<OfficeOffer> RoomOffers(string category)
    {
        var tenants = _tenants.Values.Where(t => t.Status != TenancyStatus.Ended).ToDictionary(t => t.RoomId);
        var offers = new List<OfficeOffer>();
        foreach (var room in World.Rooms)
        {
            if (Rules.For(room.DefinitionId) is not { } rule || PriceCategory(rule.Model) is not { } tab ||
                tab != category || !_operations.TryGetValue(room.Id, out var op)) continue;
            offers.Add(new(this, room, rule, op, tenants.GetValueOrDefault(room.Id)));
        }
        return offers.OrderByDescending(row => row.Editable).ThenByDescending(row => row.SignedMinor.HasValue)
            .ThenBy(row => row.DueTick < 0 ? long.MaxValue : row.DueTick).ThenBy(row => row.RoomId).ToArray();
    }

    public static bool TryParseOfficeRent(string? text, out long minor) => TryParseRoomPrice(text, out minor);
    public static bool TryParseRoomPrice(string? text, out long minor)
    {
        minor = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        string amount = text.Trim();
        if (amount.StartsWith('$')) amount = amount[1..];
        if (!Regex.IsMatch(amount, @"\A(?:[0-9]+|[0-9]{1,3}(?:,[0-9]{3})+)(?:\.[0-9]{1,2})?\z")
            || !decimal.TryParse(amount, NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands,
                CultureInfo.InvariantCulture, out decimal dollars)
            || dollars > long.MaxValue / 100m) return false;
        minor = (long)(dollars * 100m);
        return true;
    }

    public CommandResult ApplyOfficeOffer(IReadOnlyList<OfficeOffer> snapshot, long roomId, long askMinor, bool allOfType) =>
        snapshot.Any(o => o.RoomId == roomId && o.Model == "Office")
            ? ApplyRoomOffer(snapshot,roomId,askMinor,allOfType) : new(false,"Select an office in this tower.");

    /// <summary>Compare the complete eligible set and captured terms before the first write.
    /// The simulation thread owns these records. No callbacks or time steps occur between writes.</summary>
    public CommandResult ApplyRoomOffer(IReadOnlyList<OfficeOffer> snapshot, long roomId, long askMinor, bool allOfType)
    {
        if (askMinor < 0) return new(false,"Enter a nonnegative amount.");
        var selected = snapshot.FirstOrDefault(row => row.RoomId == roomId);
        if (selected == null || selected.Source.RuntimeIdentity != RuntimeIdentity || !selected.Editable)
            return new(false,"Select an editable listing in this tower.");
        bool InScope(OfficeOffer row) => row.Editable && row.Category == selected.Category &&
            (allOfType ? row.DefinitionId == selected.DefinitionId : row.RoomId == roomId);
        var preview = snapshot.Where(InScope).Distinct().OrderBy(row => row.RoomId).ToArray();
        var targets = RoomOffers(selected.Category).Where(InScope).OrderBy(row => row.RoomId).ToArray();
        // A same-tick edit and reversal has equal values but a new immutable operation.
        if (targets.Length == 0 || preview.Length != targets.Length ||
            preview.Where((old,i) => !old.Matches(targets[i])).Any())
            return new(false,"The matching units or terms changed. Review the refreshed list. No prices changed.");

        foreach (var row in targets)
            if (row.AskingMinor != askMinor) SetOp(row.Operation with { PriceMinor = askMinor });
        string unit = selected.Unit + (targets.Length == 1 ? "" : "s");
        string amount = FormattableString.Invariant($"${askMinor / 100m:N2}");
        return new(true,$"Saved {amount} per {selected.Period} for {targets.Length} {unit}.",EntityId:roomId);
    }
}
