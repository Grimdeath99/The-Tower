namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    // Match the minute boundary used by UpdateBusinesses. No forecast draws from
    // the random stream, allocates a household or holds a guest's wallet.
    private long NextIntake()
    {
        long today = (Day - 1) * 86400 + 18 * 3600 - ClockOriginSeconds;
        if (Tick < today) return today;
        long slot = (Tick - today) / 900 + 1;
        return slot < 4 ? today + slot * 900 : today + 86400;
    }

    private long HotelPriceDue(RoomOperation op, BusinessRule rule)
    {
        if (op.ReservationPersonId is long guest && BookingForPerson(guest) is { } stay)
            return stay.Status == HotelBookingStatus.CheckedIn ? stay.CheckoutAt : stay.CheckInDeadline;
        if (HotelStateFor(op.RoomId) != HotelReadiness.Available || op.Staff < rule.Staff) return -1;
        long next = Math.Max(Tick + 1, op.LastArrivalTick + rule.ArrivalIntervalSeconds);
        next = (next + 59) / 60 * 60;
        long start = (next + ClockOriginSeconds) / 86400 * 86400 - ClockOriginSeconds;
        if (next >= start + rule.CloseHour * 3600) start += 86400;
        return Math.Max(next, start + rule.OpenHour * 3600);
    }

    /// <summary>Absolute tick of the next price-related event. A negative value means on hold.</summary>
    public long RoomPriceDue(long roomId)
    {
        if (Room(roomId) is not { } room || OperationFor(roomId) is not { } op
            || Rules.For(room.DefinitionId) is not { } rule) return -1;
        if (rule.Model == "Office") return OfficeProspect(roomId, op.PriceMinor).DueTick;
        if (rule.Model == "Hotel") return HotelPriceDue(op, rule);
        if (rule.Model == "Home" && TenantFor(roomId) is { } lease)
            return lease.Status == TenancyStatus.Departing ? -1
                : (lease.RenewalDay - 1) * 86400 + 18 * 3600 - ClockOriginSeconds;
        if (rule.Model == "Condo" && OwnershipFor(roomId) is { } owner)
            return owner.Status == CondoOwnershipStatus.PendingSale ? owner.OfferExpiresAtTick : -1;
        return op.Open && rule.Model is "Home" or "Condo" ? NextIntake() : -1;
    }

    private int BookingChance(RoomInstance room, BusinessRule rule, long nightly)
    {
        // Compare by division before ever multiplying a player-entered amount.
        if (_nextPersonId == long.MaxValue || _nextBookingId == long.MaxValue
            || nightly > PartyBudget(rule.Capacity) / rule.StayDays) return 0;
        return AssessDemand(room.Id, nightly).Score;
    }

    private bool AcceptHomeRenewal(RoomInstance room, RoomOperation op, BusinessRule rule,
        TenantContract lease, long price) =>
        Ready(room, op, rule, false) && CanAffordContract("Home", price)
        && price <= (lease.RentBudgetMinor ?? long.MaxValue)
        && AssessDemand(room.Id, price).Score >= Rules.Management.MinContractDemand;

    /// <summary>Project the next decision at current conditions without changing the saved listing.</summary>
    public OfficeQuote RoomProspect(long roomId, long askMinor)
    {
        if (askMinor < 0 || Room(roomId) is not { } room || OperationFor(roomId) is not { } op
            || Rules.For(room.DefinitionId) is not { } rule)
            return new(0, -1, "Invalid room or price.");
        if (rule.Model == "Office") return OfficeProspect(roomId, askMinor);
        long due = RoomPriceDue(roomId);
        if (rule.Model == "Hotel")
        {
            if (askMinor > PartyBudget(rule.Capacity) / rule.StayDays)
                return new(0, due, "Above the guest budget for this stay.");
            if (due < 0) return new(0, due, "Booking paused until the room is available.");
            int chance = BookingChance(room, rule, askMinor);
            return new(chance, due, op.ReservationPersonId.HasValue
                ? "When available. Current booking keeps its rate."
                : $"At current demand for a {rule.StayDays}-night booking.");
        }
        if (rule.Model is not ("Home" or "Condo")) return new(0, -1, "No listing for this room.");
        if (rule.Model == "Home" && TenantFor(roomId) is { } lease)
        {
            if (lease.Status == TenancyStatus.Departing)
                return new(0, due, "Applications resume after move-out.");
            if (!CanAffordContract("Home", askMinor) || askMinor > lease.RentBudgetMinor)
                return new(0, due, "Above this household’s rent budget.");
            return AcceptHomeRenewal(room, op, rule, lease, askMinor)
                ? new(100, due, "This household can renew at this rate.")
                : new(0, due, "Demand or living conditions are too low to renew.");
        }
        if (rule.Model == "Condo" && OwnershipFor(roomId) is { } buyer)
            return new(0, due, buyer.Status switch
            {
                CondoOwnershipStatus.PendingSale => "Accepted purchase stays fixed. New price applies if relisted.",
                CondoOwnershipStatus.Owned => "Already sold. The owner keeps the agreed price.",
                _ => "Waiting for residents to leave after buyback."
            });
        if (due < 0) return new(0, due, "Listing paused while closed.");
        if (!CanAffordContract(rule.Model, askMinor))
            return new(0, due, "Above the household budget.");
        if (AvailableHome(room, rule.Model, askMinor) == null)
            return new(0, due, "No eligible listing at current demand and conditions.");
        bool matched = HouseholdMatches(rule.Model, due, roomId, askMinor).Any(m => m.Offer.Room.Id == roomId);
        return new(matched ? 100 : 0, due, matched
            ? "Matched in the next intake at today’s demand."
            : "No match in the next intake at today’s demand.");
    }
}
