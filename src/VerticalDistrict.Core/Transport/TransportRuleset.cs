using System.Text.Json.Serialization;

namespace VerticalDistrict.Core.Transport;

/// <summary>Purpose of this journey, never inferred from a permanent occupation.</summary>
public enum TransportActivity { Public, StaffCommute, SecurityDuty, HousekeepingDuty, WasteDuty, MaintenanceDuty }
public enum TransportFamily { Stair, Escalator, PublicElevator, ServiceElevator }
public sealed record TransportAccessRule([property: JsonRequired] TransportFamily Family,
    [property: JsonRequired] TransportActivity[] Activities);
public sealed record TransportPlacementRule([property: JsonRequired] TransportFamily Family,
    [property: JsonRequired] int WidthBays = 1, [property: JsonRequired] bool AllowsRooms = true,
    [property: JsonRequired] bool SharesAdjacentLandings = false, [property: JsonRequired] int HorizontalClearanceBays = 0,
    // Omit zero for the exact rules fingerprint of districts saved before transit spacing.
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] int MinimumTransitGapBays = 0);

/// <summary>
/// Selected reference profile with explicitly provisional timing. Geometry, price and progression
/// remain in their existing authoritative definitions; this slice does not invent historical limits.
/// </summary>
public sealed record TransportRuleset
{
    private TransportAccessRule[] _access = DefaultAccess();
    private TransportPlacementRule[] _placement = DefaultPlacement();
    public const int PrototypeElevatorCapacity = 8, PrototypeTravelTicksPerFloor = 2, PrototypeDoorTicks = 2;
    [JsonRequired] public string Id { get; init; } = "yoot-windows-activity-v1";
    [JsonRequired] public string TargetEdition { get; init; } = "Yoot Tower, English Windows (provisional reference)";
    [JsonRequired] public string Provenance { get; init; } = "User-specified activity matrix, 2026-10-03. Timings are retained Vertical District tuning, not verified original values.";
    [JsonRequired] public TransportAccessRule[] Access
    {
        get => CopyAccess(_access);
        init => _access = CopyAccess(value);
    }
    [JsonRequired] public int StairTravelTicks { get; init; } = 8;
    [JsonRequired] public int EscalatorTravelTicks { get; init; } = 8;
    [JsonRequired] public int WalkTicksPerBay { get; init; } = 1;
    [JsonRequired] public int ExpectedElevatorWaitTicks { get; init; } = 10;
    [JsonRequired] public int DefaultElevatorCapacity { get; init; } = PrototypeElevatorCapacity;
    [JsonRequired] public int DefaultTravelTicksPerFloor { get; init; } = PrototypeTravelTicksPerFloor;
    [JsonRequired] public int DefaultDoorTicks { get; init; } = PrototypeDoorTicks;
    [JsonRequired] public TransportPlacementRule[] Placement
    {
        get => _placement?.ToArray()!;
        init => _placement = value?.ToArray()!;
    }
    [JsonRequired] public bool LocalStopsAtEveryFloor { get; init; } = true;
    [JsonRequired] public bool ExpressStopsAtEveryFloor { get; init; }
    // The Windows reference does not settle lane count. Omit the single-lane
    // default when hashing profiles to keep existing districts compatible.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool EscalatorIncludesReturnLane { get; init; }
    public bool CanTraverse(StairDefinition link, int direction) =>
        direction is 1 or -1 && (link.Direction == 0 || link.Direction == direction || EscalatorIncludesReturnLane);
    public TransportPlacementRule PlacementFor(TransportFamily family)
        => _placement.Single(rule => rule.Family == family);

    public static bool IsDuty(TransportActivity activity) => activity is TransportActivity.HousekeepingDuty
        or TransportActivity.WasteDuty or TransportActivity.MaintenanceDuty;
    public static string ActivityName(TransportActivity activity) => activity switch {
        TransportActivity.Public => "Public travel", TransportActivity.StaffCommute => "Staff commute",
        TransportActivity.SecurityDuty => "Security duty", TransportActivity.HousekeepingDuty => "Housekeeping duty",
        TransportActivity.WasteDuty => "Waste duty", TransportActivity.MaintenanceDuty => "Maintenance duty", _ => "Unknown activity" };
    public bool Allows(TransportActivity activity, TransportFamily family)
        => Enum.IsDefined(activity) && _access.Any(rule => rule.Family == family && rule.Activities.Contains(activity));
    public TransportRuleset DetachedCopy()
    {
        Validate();
        return this with { Access = _access, Placement = _placement };
    }
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(TargetEdition) || string.IsNullOrWhiteSpace(Provenance))
            throw new ContentValidationException("Transport profile needs an ID, target edition and provenance.");
        if (StairTravelTicks is < 1 or > 3600 || EscalatorTravelTicks is < 1 or > 3600
            || WalkTicksPerBay is < 1 or > 60 || ExpectedElevatorWaitTicks is < 0 or > 3600
            || DefaultElevatorCapacity is < 1 or > 256 || DefaultTravelTicksPerFloor is < 1 or > 120 || DefaultDoorTicks is < 1 or > 120)
            throw new ContentValidationException("Transport profile timing/capacity is outside supported implementation bounds; these are not reference-game limits.");
        if (_access is not { Length: 4 } || _access.Any(rule => rule == null || !Enum.IsDefined(rule.Family)
                || rule.Activities == null || rule.Activities.Any(activity => !Enum.IsDefined(activity))
                || rule.Activities.Distinct().Count() != rule.Activities.Length)
            || _access.Select(rule => rule.Family).Distinct().Count() != 4)
            throw new ContentValidationException("Transport access must explicitly define each family once with distinct valid activities.");
        if (_access.Any(rule => rule.Activities.Contains(TransportActivity.MaintenanceDuty)
                != rule.Activities.Contains(TransportActivity.HousekeepingDuty)))
            throw new ContentValidationException("This profile maps maintenance and combined jobs to housekeeping permissions; those duty permissions must agree.");
        if (_placement is not { Length: 4 } || _placement.Any(rule => rule == null || !Enum.IsDefined(rule.Family)
                || rule.WidthBays is < 1 or > 8 || rule.HorizontalClearanceBays is < 0 or > 4
                || rule.MinimumTransitGapBays is < 0 or > 4
                || rule.SharesAdjacentLandings && rule.Family is not (TransportFamily.Stair or TransportFamily.Escalator))
            || _placement.Select(rule => rule.Family).Distinct().Count() != 4)
            throw new ContentValidationException("Placement must define each family once with supported footprint and clearance dimensions.");
    }
    // Both incoming content arrays and outgoing inspection arrays are detached. Keep
    // malformed nulls until Validate can report a content error rather than a null crash.
    private static TransportAccessRule[] CopyAccess(TransportAccessRule[]? access)
        => access?.Select(rule => rule == null ? null! : rule with { Activities = rule.Activities?.ToArray()! }).ToArray()!;

    private static TransportAccessRule[] DefaultAccess() =>
    [
        new(TransportFamily.Stair, Enum.GetValues<TransportActivity>()),
        new(TransportFamily.Escalator, [TransportActivity.Public, TransportActivity.StaffCommute, TransportActivity.SecurityDuty]),
        new(TransportFamily.PublicElevator, [TransportActivity.Public, TransportActivity.StaffCommute, TransportActivity.SecurityDuty]),
        new(TransportFamily.ServiceElevator, [TransportActivity.HousekeepingDuty, TransportActivity.WasteDuty, TransportActivity.MaintenanceDuty])
    ];
    private static TransportPlacementRule[] DefaultPlacement() =>
    [
        new(TransportFamily.Stair, SharesAdjacentLandings: true, MinimumTransitGapBays: 1),
        new(TransportFamily.Escalator, SharesAdjacentLandings: true, MinimumTransitGapBays: 1),
        new(TransportFamily.PublicElevator, MinimumTransitGapBays: 1),
        new(TransportFamily.ServiceElevator, MinimumTransitGapBays: 1)
    ];
}
