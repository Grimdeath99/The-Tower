using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

if (args.Length != 2) throw new ArgumentException("Use output.json and data-directory arguments from repository root.");
const int measuredTicks = 86400, continuedTicks = 3600, sampleInterval = 60;
const double stepP95TargetMilliseconds = 16.67;
var catalog = ContentCatalog.Load(File.ReadAllText(Path.Combine(args[1], "construction.catalog.json")));
var rules = SimulationRules.Load(File.ReadAllText(Path.Combine(args[1], "simulation.rules.json")), catalog);
var locations = LocationCatalog.Load(File.ReadAllText(Path.Combine(args[1], "locations.json")));

GameSession Fixture(int floors)
{
    var game = new GameSession(catalog, rules, locations, sandbox: true);
    for (var floor = 1; floor < floors; floor++) Must(game.World.BuildFloor(floor));
    var mid = floors / 2 - 1; var top = floors - 1;
    Must(game.BuildRoom("lobby", 0, 0)); Must(game.BuildRoom("service-room", 6, 0));
    Must(game.BuildRoom("utility-room", 10, 0)); Must(game.BuildRoom("security-room", 15, 0));
    Must(game.BuildRoom("lobby", 16, mid));
    // Four offices per row reserve physical bays for both permitted transport networks.
    for (var row = 0; row < 3; row++)
        for (var office = 0; office < 4; office++) Must(game.BuildRoom("office", office * 5, top - row));
    for (var home = 0; home < 3; home++) Must(game.BuildRoom("studio", home * 4, top - 3));
    for (var hotel = 0; hotel < 3; hotel++) Must(game.BuildRoom("hotel-room", hotel * 3, top - 4));
    Must(game.BuildRoom("cafe", 0, top - 5)); Must(game.BuildRoom("shop", 5, top - 5));
    var upperStops = Enumerable.Range(top - 5, 6).Prepend(mid).ToArray();
    // Four public cars and two duty cars, all with distinct real shafts and a required transfer.
    Must(game.Transport.InstallBank(new BankDefinition(1, 24, 0, mid, [0, mid], 16, 1, 2), rules.ElevatorCostMinor));
    Must(game.Transport.AddCar(1, 2, 25, rules.ElevatorCostMinor));
    Must(game.Transport.InstallBank(new BankDefinition(2, 26, mid, top, upperStops, 16, 1, 2), rules.ElevatorCostMinor));
    Must(game.Transport.AddCar(2, 2, 27, rules.ElevatorCostMinor));
    Must(game.Transport.InstallBank(new BankDefinition(3, 28, 0, mid, [0, mid], 4, 1, 2, ServiceOnly: true), rules.ElevatorCostMinor));
    Must(game.Transport.InstallBank(new BankDefinition(4, 30, mid, top, upperStops, 4, 1, 2, ServiceOnly: true), rules.ElevatorCostMinor));
    Require(game.Transport.CanReach(0, 0, top, 0, TransportActivity.Public), "Fixture lost public access.");
    Require(game.Transport.CanReach(0, 6, top, 0, TransportActivity.HousekeepingDuty), "Fixture lacks an actual duty route.");
    return game;
}

static void Must(CommandResult result) { if (!result.Success) throw new InvalidOperationException(result.Message); }
static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
Fixture(20).Advance(1800);
var measurements = new List<object>();
foreach (var floors in new[] { 20, 100, 250 })
{
    var game = Fixture(floors); var banks = game.Transport.Banks.ToDictionary(bank => bank.Definition.Id);
    var durations = new double[measuredTicks];
    var peaks = new int[4]; var publicRiderObservations = 0; var dutyRiderObservations = 0;
    string? activeCheckpoint = null, expectedCheckpoint = null;
    long activeCheckpointTick = -1; var activeCheckpointRiders = 0;
    GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
    var process = Process.GetCurrentProcess(); var managedBefore = GC.GetTotalMemory(false);
    var allocatedBefore = GC.GetAllocatedBytesForCurrentThread(); var elapsed = Stopwatch.StartNew();
    for (var second = 0; second < measuredTicks; second++)
    {
        var started = Stopwatch.GetTimestamp(); game.Step(); durations[second] = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        if (second % sampleInterval == 0)
        {
            var journeys = game.Transport.Journeys; var duty = journeys.Where(j => TransportRuleset.IsDuty(j.Activity)).ToArray();
            var publicRiders = journeys.Count(j => !TransportRuleset.IsDuty(j.Activity) && j.State == JourneyState.Riding);
            var dutyRiders = duty.Count(j => j.State == JourneyState.Riding);
            publicRiderObservations += publicRiders; dutyRiderObservations += dutyRiders;
            peaks[0] = Math.Max(peaks[0], game.PhysicalPopulation);
            peaks[1] = Math.Max(peaks[1], journeys.Count(j => j.State == JourneyState.Waiting));
            peaks[2] = Math.Max(peaks[2], duty.Length);
            peaks[3] = Math.Max(peaks[3], duty.Count(j => j.State == JourneyState.Waiting));
            foreach (var rider in journeys.Where(j => j.State == JourneyState.Riding))
            {
                var family = banks[rider.BankId!.Value].Definition.ServiceOnly ? TransportFamily.ServiceElevator : TransportFamily.PublicElevator;
                Require(rules.Transport.Allows(rider.Activity, family) && !rider.LegacyTraversalAdmission,
                    "New traffic boarded a forbidden bank or used a migration admission.");
            }
            if (activeCheckpoint == null && dutyRiders > 0 && game.Tick + continuedTicks <= measuredTicks)
            {
                activeCheckpointTick = game.Tick; activeCheckpointRiders = dutyRiders;
                activeCheckpoint = game.Serialize();
            }
        }
        if (activeCheckpoint != null && game.Tick == activeCheckpointTick + continuedTicks) expectedCheckpoint = game.Serialize();
    }
    elapsed.Stop(); var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
    process.Refresh(); var workingSetAtMeasuredBoundary = process.WorkingSet64;
    var managedAfter = GC.GetTotalMemory(false); Array.Sort(durations);
    Require(publicRiderObservations > 0 && dutyRiderObservations > 0, "The fixture did not exercise both physical transport networks.");
    Require(activeCheckpoint != null && expectedCheckpoint != null, "No in-transit duty checkpoint was captured.");
    var completedTasks = game.ServiceTasks.Where(task => task.Status == ServiceTaskStatus.Completed).ToArray();
    var upperRooms = game.World.Rooms.Where(room => room.Floor > floors / 2 - 1).Select(room => room.Id).ToHashSet();
    var upperCompleted = completedTasks.Count(task => upperRooms.Contains(task.RoomId));
    Require(upperCompleted > 0, "No service worker physically reached and completed upper-tower work.");
    var timedTrips = game.CompletedTrips; var timedAbandoned = game.Transport.Metrics.AbandonedTrips;
    var timedSales = game.World.Ledger.Count(row => row.Category is "Sales.Food" or "Sales.Shop" or "Sales.Hotel");
    var serializeTimer = Stopwatch.StartNew(); var snapshot = game.Serialize(); serializeTimer.Stop();
    var loadTimer = Stopwatch.StartNew(); var resumed = GameSession.Deserialize(catalog, rules, locations, snapshot); loadTimer.Stop();
    Require(resumed.Serialize() == snapshot, "Day-boundary save changed during loading.");
    game.Advance(continuedTicks); resumed.Advance(continuedTicks);
    Require(game.Serialize() == resumed.Serialize(), "Day-boundary resumed hour diverged.");
    var activeTimer = Stopwatch.StartNew(); var activeResumed = GameSession.Deserialize(catalog, rules, locations, activeCheckpoint!);
    Require(activeResumed.Serialize() == activeCheckpoint, "In-transit duty save changed during loading.");
    activeResumed.Advance(continuedTicks); activeTimer.Stop();
    Require(activeResumed.Serialize() == expectedCheckpoint, "In-transit duty resumed hour diverged from the measured original run.");
    var measurement = new
    {
        floors, rooms = game.World.Rooms.Count, scheduledOfficeWorkers = 96, publicCars = 4, dutyCars = 2,
        measuredLogicalSeconds = measuredTicks, continuationLogicalSeconds = continuedTicks,
        wallMilliseconds = elapsed.Elapsed.TotalMilliseconds, meanStepMilliseconds = durations.Average(),
        p95StepMilliseconds = durations[(int)Math.Ceiling(measuredTicks * .95) - 1], maxStepMilliseconds = durations[^1],
        stepP95TargetMilliseconds, stepP95TargetMet = durations[(int)Math.Ceiling(measuredTicks * .95) - 1] < stepP95TargetMilliseconds,
        allocatedBytesIncludingSampling = allocated, managedBeforeBytes = managedBefore, managedAfterBytes = managedAfter,
        workingSetBytes = workingSetAtMeasuredBoundary, sampleEveryLogicalSeconds = sampleInterval,
        peakPhysicalPeopleSampled = peaks[0], peakWaitingSampled = peaks[1], peakDutyPeopleSampled = peaks[2], peakDutyWaitingSampled = peaks[3],
        publicRiderSampleObservations = publicRiderObservations, dutyRiderSampleObservations = dutyRiderObservations,
        timedCompletedTrips = timedTrips, timedAbandonedTrips = timedAbandoned,
        timedRetainedCompletedServices = completedTasks.Length, timedRetainedUpperCompletedServices = upperCompleted, timedSaleReceipts = timedSales,
        finalPhysicalPeopleAfterContinuation = game.PhysicalPopulation, finalCashMinorAfterContinuation = game.World.CashMinor,
        dayBoundarySaveBytes = Encoding.UTF8.GetByteCount(snapshot), serializeMilliseconds = serializeTimer.Elapsed.TotalMilliseconds,
        loadMilliseconds = loadTimer.Elapsed.TotalMilliseconds, dayBoundaryContinuationMatches = true,
        activeCheckpointTick, activeCheckpointDutyRiders = activeCheckpointRiders,
        activeCheckpointSaveBytes = Encoding.UTF8.GetByteCount(activeCheckpoint!), activeCheckpointRestoreAndHourMilliseconds = activeTimer.Elapsed.TotalMilliseconds,
        activeDutyContinuationMatches = true
    };
    measurements.Add(measurement); Console.WriteLine(JsonSerializer.Serialize(measurement));
}
var output = Path.GetFullPath(args[0]); Directory.CreateDirectory(Path.GetDirectoryName(output)!);
File.WriteAllText(output, JsonSerializer.Serialize(new
{
    measuredUtc = DateTimeOffset.UtcNow, operatingSystem = RuntimeInformation.OSDescription,
    runtime = RuntimeInformation.FrameworkDescription, processArchitecture = RuntimeInformation.ProcessArchitecture.ToString(),
    processor = Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER"), logicalProcessors = Environment.ProcessorCount,
    harnessBuild = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration,
    coreBuild = typeof(GameSession).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration,
    coreSha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(typeof(GameSession).Assembly.Location))),
    dataSha256 = new
    {
        construction = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(args[1], "construction.catalog.json")))),
        simulation = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(args[1], "simulation.rules.json")))),
        locations = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(args[1], "locations.json"))))
    },
    transportProfile = rules.Transport,
    fixture = "25 paid sandbox rooms:12 offices/96 workers across3 rows,3 studios,3 hotels,cafe,shop,two lobbies,depot,utility,security. Four16-seat public cars and two4-seat duty cars in6 distinct shafts; both networks require a middle-floor transfer. Existing business demand/staffing/patience unchanged.",
    differencesFromAdvancedTransportHarness = "Dedicated lower/upper duty banks added; offices spread across3 rows to keep their shafts clear; upper stops cover6 facility floors; public shaft columns changed. The prior 4-shaft before/after comparison is not reused or compared numerically.",
    scope = "One unthrottled authoritative simulated day perheight plus exact day-boundary and active-duty checkpoint continuation. Tick timings exclude sampling and checkpoint serialization; walltime/allocations include them. Sampled rider observations are not unique passengers or lifetime counts. Service history is bounded. No renderer/audio/frame/FPS measurement; one runperheight is not statistical regression certification.",
    measurements
}, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine("Recorded " + output);
