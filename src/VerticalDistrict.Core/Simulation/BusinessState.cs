namespace VerticalDistrict.Core.Simulation;

public enum TenancyStatus { Active, Notice, Departing, Ended }
public sealed record TenantContract(long Id, long RoomId, string Kind, long StartDay, long RenewalDay,
    long AgreedRentMinor, long[] MemberIds, long LastArrivalDay, long LastPaidDay, long LastOccupiedDay,
    long LastReviewDay, int BadDays, TenancyStatus Status, string DepartureReason, long EndedAtTick)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public long CompanyId { get; init; }
    // Older agreements use the saved district-wide cap. Reduced applicant budgets travel with the household.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public long? RentBudgetMinor { get; init; }
}

public enum FoodOrderStatus { Traveling, Queued, Serving, Completed, Abandoned, Browsing }
public sealed record FoodOrder(long Id, long RoomId, long PersonId, long CreatedAt, long AgreedPriceMinor,
    FoodOrderStatus Status, long QueuedAt, long ServiceStartedAt, long CompletesAt, long PatienceUntil, long FinishedAt,
    string ProductId = "", int AgreedServiceSeconds = 0)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool MemberVisit { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public long BrowseUntil { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public DiningOrder? Dining { get; init; }
}

public enum HotelBookingStatus { Reserved, CheckedIn, CheckedOut, Cancelled }
public enum HotelReadiness { Available, Reserved, Occupied, Dirty, Cleaning, Maintenance, Unavailable }
public sealed record HotelBooking(long Id, long RoomId, long PersonId, long ReservedAt, long AgreedNightlyPriceMinor,
    int Nights, long CheckInDeadline, long CheckedInAt, long CheckoutAt, HotelBookingStatus Status,
    long ChargedMinor, long FinishedAt, string EndReason);
