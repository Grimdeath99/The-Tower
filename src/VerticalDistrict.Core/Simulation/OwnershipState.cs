namespace VerticalDistrict.Core.Simulation;

public enum CondoOwnershipStatus { PendingSale, Owned, Evacuating, Reacquired, Cancelled }
public enum CondoAvailability { Available, PendingSale, Owned, Evacuating, Unavailable }

/// <summary>One accepted purchase and its durable household. Financial terms never follow later asking-price edits.</summary>
public sealed record CondoOwnership(long Id, long RoomId, long OwnerId, long[] ResidentIds,
    long AgreedPriceMinor, long OfferedAtTick, long OfferExpiresAtTick, long? PurchasedAtTick,
    long? SaleLedgerSequence, long? ReacquiredAtTick, long? BuybackLedgerSequence,
    long LastArrivalDay, CondoOwnershipStatus Status, string EndReason)
{
    // External purchase funds stay separate from the daily shopping allowance. The
    // sale and buyback receipts are the sole debits and credits, including on load.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public long? PurchaseBudgetMinor { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public long? BuyerBalanceMinor => PurchaseBudgetMinor - (SaleLedgerSequence.HasValue && !BuybackLedgerSequence.HasValue ? AgreedPriceMinor : 0);
    [System.Text.Json.Serialization.JsonIgnore]
    public long ReservedMinor => Status == CondoOwnershipStatus.PendingSale ? AgreedPriceMinor : 0;
}
