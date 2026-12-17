using System.Text.Json.Serialization;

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

public enum HotelBookingStatus { Reserved, CheckedIn, CheckedOut, Cancelled, Scheduled }
public enum HotelReadiness { Available, Reserved, Occupied, Dirty, Cleaning, Maintenance, Unavailable }
public sealed record HotelBooking(long Id, long RoomId, long PersonId, long ReservedAt, long AgreedNightlyPriceMinor,
    int Nights, long CheckInDeadline, long CheckedInAt, long CheckoutAt, HotelBookingStatus Status,
    long ChargedMinor, long FinishedAt, string EndReason)
{
    // Old single-guest saves need no plan. All party members get stable consecutive
    // person IDs at reservation time, even if they reach the lobby on a later day.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public HotelStayPlan? Plan { get; init; }
    [JsonIgnore] public int PartySize => Plan?.PartySize ?? 1;
    [JsonIgnore] public long ArrivalDay => Plan?.ArrivalDay ?? 0;
    [JsonIgnore] public long DepartureDay => ArrivalDay + Nights;
    [JsonIgnore] public bool SeparateBeds => Plan?.SeparateBeds == true;
    [JsonIgnore] public bool StepFree => Plan?.StepFree == true;
    [JsonIgnore] public bool Club => Plan?.Club == true;
    [JsonIgnore] public bool Breakfast => Plan?.Breakfast == true;
    [JsonIgnore] public long? DeskRoomId => Plan?.DeskRoomId;
    [JsonIgnore] public long? LuggageRoomId => Plan?.LuggageRoomId;
    [JsonIgnore] public long DeskArrivedAt => Plan?.DeskArrivedAt ?? 0;
    [JsonIgnore] public string DeskStatus => DeskRoomId == null ? "" : DeskArrivedAt == 0 ? "Going to reception"
        : Plan!.DeskDueAt == 0 ? "Desk busy" : Status == HotelBookingStatus.CheckedOut ? "Returning keys" : "Collecting keys";
    [JsonIgnore] public IEnumerable<long> Members => Enumerable.Range(0, PartySize).Select(offset => PersonId + offset);
}

public sealed record HotelStayPlan(long ArrivalDay, int PartySize, bool SeparateBeds, bool StepFree, bool Club, bool Breakfast,
    long? DeskRoomId = null, long DeskArrivedAt = 0, long DeskDueAt = 0, long? LuggageRoomId = null, long WaitSince = 0,
    long WaitSeconds = 0, long? OriginalRoomId = null, long SelfReadyAt = 0);
