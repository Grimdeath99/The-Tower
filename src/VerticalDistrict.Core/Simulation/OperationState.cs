namespace VerticalDistrict.Core.Simulation;

public enum PersonActivity { Arriving, Visiting, Leaving, Working, Returning, Stranded, WaitingForService, BeingServed }
public sealed record PersonState(long Id, long RoomId, string Role, PersonActivity Activity,
    long ActionAt, long CreatedAt, int Satisfaction, long? ServiceTargetId = null)
{
    // During a demolition departure RoomId identifies the surviving exit. This optional
    // historical ID explains the departure without claiming capacity in either room.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public long? DisplacedFromRoomId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsDisplaced => DisplacedFromRoomId.HasValue;
}
public sealed record RoomOperation(long RoomId, long PriceMinor, bool Open, int Staff,
    int Cleanliness, int Condition, bool Dirty, long? ReservationPersonId, bool ContractActive,
    long LastRentDay, long LastArrivalTick, bool CondoSold, long CondoSaleMinor, int Film,
    long NextEventTick, bool EventPrepared, long GrossRevenueMinor, long CostsMinor,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    bool Insulated = false)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public long OvertimeDay { get; init; }
    // Null for a station that has not seen a train since the arrival report was introduced.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? LastSubwayArrivals { get; init; }
    // Logical seconds multiplied by the venue's preparation rate, preserving fractional start intervals.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public long KitchenNext { get; init; }
}
public sealed record DailyReport(long Day, long RevenueMinor, long ExpensesMinor, int Arrivals, int Departures,
    int Abandoned, int Satisfaction)
{
    public long ProfitMinor => RevenueMinor - ExpensesMinor;
}
public sealed record GameNotice(long Tick, string Text, string Kind)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public long CompanyId { get; init; }
}
