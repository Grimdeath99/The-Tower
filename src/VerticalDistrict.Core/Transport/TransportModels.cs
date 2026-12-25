namespace VerticalDistrict.Core.Transport;

public enum CarState { Idle, Traveling, Opening, Unloading, Boarding, Closing, OutOfService }
public enum JourneyState { Walking, Waiting, Riding, Arrived, Unreachable, Abandoned }
public enum RouteKind { Walk, Stair, Elevator }

/// <summary>A stable independent car lane. Equal X values share an installation footprint.</summary>
public sealed record ShaftDefinition(int Id, int X);
/// <summary>The primary shaft/car is ID 1 at X. All coordinated cars share stops and operating policy.</summary>
public sealed record BankDefinition(int Id, int X, int MinFloor, int MaxFloor, int[] Stops,
    int Capacity = TransportRuleset.PrototypeElevatorCapacity,
    int TravelTicksPerFloor = TransportRuleset.PrototypeTravelTicksPerFloor,
    int DoorTicks = TransportRuleset.PrototypeDoorTicks, bool ServiceOnly = false,
    ShaftDefinition[]? AdditionalShafts = null, int[]? Landings = null, string TypeId = "local")
{
    // Construction input only. After purchase the installed cars are authoritative.
    [System.Text.Json.Serialization.JsonIgnore]
    public int CarsPerShaft { get; init; } = 1;
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public long LegacyCarCents { get; init; }
    /// <summary>The drive sits above the physical shaft, even when its top landing is disabled.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public int MachineryFloor => MaxFloor + 1;
}
/// <summary>Direction 0 means stairs. +1/-1 preserves the primary escalator lane. Both lanes always operate.</summary>
public sealed record StairDefinition(int LowerFloor, int X, int Direction = 0)
{
    // Historical installations retain their paid footprint, even when a wider
    // flight could fit. Rebuilding always uses the current placement rule.
    [System.Text.Json.Serialization.JsonInclude]
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool LegacyNarrow { get; internal init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool PowerLost { get; init; }
}
public sealed record RouteLeg(RouteKind Kind, int FromFloor, int FromX, int ToFloor, int ToX, int BankId = 0, int CarId = 0);
public sealed record BankView(BankDefinition Definition, bool IsOutOfService, int WaitingCount,
    int CarCount = 1, int AvailableCarCount = 1);
public sealed record CarView(int BankId, CarState State, int Floor, double DrawFloor, int TargetFloor,
    int Direction, int PassengerCount, int Capacity, IReadOnlyList<long> PassengerIds,
    int CarId = 1, int ShaftId = 1, int X = 0, bool IsOutOfService = false, bool PowerLost = false,
    int RemainingTicks = 0)
{
    public int[] Stops { get; init; } = [];
    public int[] RunningStops { get; init; } = [];
    public StopSchedule? StopSchedule { get; init; }
    public ServiceSchedule? ServiceSchedule { get; init; }
    public bool ScheduledOff { get; init; }
    public bool DriveEnabled => !IsOutOfService && (!ScheduledOff || PassengerCount > 0 || State == CarState.Traveling);
    public bool Changing { get; init; }
    public bool Positioning { get; init; }
    public int? StandbyFloor { get; init; }
    public StandbySchedule? StandbySchedule { get; init; }
    public bool Returning { get; init; }
    public bool Suspended { get; init; }
    public int AssignedCount { get; init; }
    public int Slot { get; init; } = 1;
}
/// <summary>
/// Read-only presentation values. DrawFloor follows the actual car or walking leg. WaitSinceTick
/// is meaningful only while Waiting and is zero in other states; TotalWaitTicks retains completed
/// waits. NextStopFloor is the current elevator leg's stop, which can be a transfer floor.
/// </summary>
public sealed record JourneyView(long PersonId, JourneyState State, int Floor, double DrawFloor, double X,
    int DestinationFloor, int DestinationX, int? BankId, long WaitSinceTick, int TotalWaitTicks, bool Service,
    int? NextStopFloor = null, int PatienceTicks = 0, int? CarId = null, int TransferCount = 0,
    IReadOnlyList<RouteLeg>? RemainingRoute = null, TransportActivity Activity = TransportActivity.Public,
    bool LegacyTraversalAdmission = false);
public enum RouteStatus { Reachable, TemporarilyUnavailable, AccessDenied, Disconnected }
public sealed record RouteDiagnostic(RouteStatus Status, string Reason, IReadOnlyList<RouteLeg> Route);
public sealed record TransportMetrics(double AverageWaitTicks, int P95WaitTicks, int WaitSampleCount,
    long AbandonedTrips, double Utilization, IReadOnlyList<int> OverloadedFloors, int Waiting, int Riding);

public sealed record CarSnapshot(int BankId, CarState State, int Floor, int TargetFloor, int TravelStartFloor,
    int Direction, int Timer, int Duration, long[] Passengers, int CarId = 1, bool IsOutOfService = false)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool PowerLost { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int[]? Stops { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? StandbyFloor { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool Returning { get; init; }
    private readonly ServiceSchedule? _serviceSchedule;
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ServiceSchedule? ServiceSchedule
    {
        get => _serviceSchedule;
        init => _serviceSchedule = value ?? throw new System.Text.Json.JsonException("A saved service schedule must contain all four switches.");
    }
    private readonly int[]? _pendingStops;
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int[]? PendingStops
    {
        get => _pendingStops;
        init => _pendingStops = value ?? throw new System.Text.Json.JsonException("A pending fixed route must contain valid landings.");
    }
    private readonly StopSchedule? _stopSchedule;
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public StopSchedule? StopSchedule
    {
        get => _stopSchedule;
        init => _stopSchedule = value ?? throw new System.Text.Json.JsonException("A saved stop schedule must contain all four routes.");
    }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int[]? PlannedStops { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool Changing { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool Positioning { get; init; }
    private readonly StandbySchedule? _schedule;
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public StandbySchedule? StandbySchedule
    {
        get => _schedule;
        init => _schedule = value ?? throw new System.Text.Json.JsonException("A saved schedule must contain all four periods.");
    }
    // Older records use the original shaft ID as the first car's handle.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int ShaftId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int Slot { get; init; }
}
public sealed record BankSnapshot(BankDefinition Definition, bool IsOutOfService, CarSnapshot Car,
    CarSnapshot[]? AdditionalCars = null)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public LiftMaintenance? LiftMaintenance { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int[]? EmptyLanes { get; init; }
}
public sealed record JourneySnapshot(long PersonId, JourneyState State, int Floor, int X,
    int DestinationFloor, int DestinationX, bool Service, int PatienceTicks, RouteLeg[] Route,
    int LegIndex, int RemainingTicks, int LegDuration, long WaitSinceTick, int TotalWaitTicks, int RouteVersion,
    int? AssignedCarId = null, int CompletedRides = 0, TransportActivity Activity = TransportActivity.Public,
    bool LegacyTraversalAdmission = false)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool StepFree { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool RejoiningQueue { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? HeldAtVersion { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public long? ResumedAtTick { get; init; }
}
public sealed record TransportSnapshot(int SchemaVersion, long CurrentTick, int TopologyVersion,
    int ObservedWorldTopologyVersion, BankSnapshot[] Banks, StairDefinition[] Stairs,
    JourneySnapshot[] Journeys, int[] WaitSamples, long AbandonedTrips, long OccupiedCarTicks,
    long AvailableSeatTicks);
