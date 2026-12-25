using System.Text.Json.Serialization;

namespace VerticalDistrict.Core.Transport;

/// <summary>A null schedule means the car is scheduled to run all day.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ServiceSchedule(
    [property: JsonRequired] bool Morning,
    [property: JsonRequired] bool Lunch,
    [property: JsonRequired] bool Evening,
    [property: JsonRequired] bool Night)
{
    public bool For(StandbyPeriod period) => period switch
    {
        StandbyPeriod.Morning => Morning,
        StandbyPeriod.Lunch => Lunch,
        StandbyPeriod.Evening => Evening,
        StandbyPeriod.Night => Night,
        _ => throw new ArgumentOutOfRangeException(nameof(period))
    };
}

public sealed record CarCopyCoverage(StandbyPeriod Period, int Cars, int[] Floors, int[] LostFloors);
public sealed record CarCopyPreview(bool Success, string Message, int ShaftId, int SourceSlot,
    int[] RecipientSlots, CarCopyCoverage[] Coverage);

public sealed record ShaftCopyPreview(bool Success, string Message, int[] RecipientSlots, int[] KeptSlots,
    int[] UnmatchedSlots, CarCopyCoverage[] Coverage);

public sealed record ShaftCopyReview(int BankId, int ShaftId, ShaftCopyPreview Preview);
public sealed record MultiShaftCopyPreview(bool Success, string Message, int RecipientCount, ShaftCopyReview[] Reviews);

public sealed partial class TransportSystem
{
    private readonly record struct CarEdit(Bank Bank, Car Car, Preferences Settings);

    // Only preferences cross the lane boundary. Mechanical state and calls belong to the recipient.
    private sealed record Preferences(int[] FixedStops, StopSchedule? Routes, int? FixedStandby,
        StandbySchedule? Standby, ServiceSchedule? Service)
    {
        public int[] StopsAt(StandbyPeriod period) => Routes?.For(period) ?? FixedStops;
        public int? StandbyAt(StandbyPeriod period) => Standby == null ? FixedStandby : Standby.For(period);
        public bool Runs(StandbyPeriod period) => Service?.For(period) ?? true;

        public static Preferences Read(Car car) => new(car.PendingStops ?? car.Stops, car.StopSchedule,
            car.StandbySchedule == null ? car.StandbyFloor : null, car.StandbySchedule, car.ServiceSchedule);

        public Preferences WithGroupsFrom(Preferences source, string[] fields)
        {
            var floors = fields.Contains("stops") ? source : this;
            var standby = fields.Contains("standby") ? source : this;
            return new(floors.FixedStops.ToArray(), floors.Routes?.Detached(), standby.FixedStandby,
                standby.Standby, fields.Contains("service") ? source.Service : Service);
        }
    }

    public MultiShaftCopyPreview PreviewCopyShaftsSettings(int sourceBankId, int sourceShaftId,
        (int BankId, int ShaftId)[]? destinations, string mode = "matching", int? carId = null, string[]? fields = null) =>
        PlanShaftCopies(sourceBankId, sourceShaftId, destinations, mode, carId, fields, out _);

    public CommandResult CopyShaftsSettings(int sourceBankId, int sourceShaftId,
        (int BankId, int ShaftId)[]? destinations, string mode = "matching", int? carId = null, string[]? fields = null)
    {
        // Never trust a preview as a write request. Floors, permissions and installed
        // slots can change while a player is looking at a previous report.
        var review = PlanShaftCopies(sourceBankId, sourceShaftId, destinations, mode, carId, fields, out var changes);
        if (!review.Success) return Fail(review.Message);
        CommitCopy(changes);
        int shafts = review.Reviews.Length, cars = review.RecipientCount;
        return Ok($"Copied settings to {cars} {(cars == 1 ? "car" : "cars")} in {shafts} {(shafts == 1 ? "shaft" : "shafts")}.");
    }

    private MultiShaftCopyPreview PlanShaftCopies(int sourceBankId, int sourceShaftId,
        (int BankId, int ShaftId)[]? destinations, string mode, int? carId, string[]? fields,
        out List<CarEdit> changes)
    {
        changes = [];
        static MultiShaftCopyPreview Invalid(string message) => new(false, message, 0, []);
        if (destinations is not { Length: > 0 }) return Invalid("Select at least one destination shaft.");
        var ordered = new SortedSet<(int BankId, int ShaftId)>();
        foreach (var target in destinations)
        {
            if (target.BankId <= 0 || target.ShaftId <= 0) return Invalid("Choose a valid bank and shaft.");
            if (!ordered.Add(target)) return Invalid($"Bank {target.BankId} · Shaft {target.ShaftId} is selected twice.");
        }

        // Stable bank, physical shaft and slot order also keeps the release of
        // assigned hall calls independent of checkbox order and worker count.
        var reviews = new List<ShaftCopyReview>(ordered.Count);
        string? error = null;
        foreach (var (bankId, shaftId) in ordered)
        {
            var preview = PlanShaftCopy(sourceBankId, sourceShaftId, bankId, shaftId, mode, carId, fields, out var batch);
            reviews.Add(new(bankId, shaftId, preview));
            if (!preview.Success) error ??= $"Bank {bankId} · Shaft {shaftId} · {preview.Message}";
            changes.AddRange(batch);
        }
        return new(error == null, error ?? "", changes.Count, [.. reviews]);
    }

    public ShaftCopyPreview PreviewCopyShaftSettings(int sourceBankId, int sourceShaftId,
        int destinationBankId, int destinationShaftId, string mode = "matching", int? carId = null, string[]? fields = null) =>
        PlanShaftCopy(sourceBankId, sourceShaftId, destinationBankId, destinationShaftId, mode, carId, fields, out _);

    public CommandResult CopyShaftSettings(int sourceBankId, int sourceShaftId,
        int destinationBankId, int destinationShaftId, string mode = "matching", int? carId = null, string[]? fields = null)
    {
        // Re-read both rosters and the live landing map, even if a preview was already shown.
        var preview = PlanShaftCopy(sourceBankId, sourceShaftId, destinationBankId, destinationShaftId,
            mode, carId, fields, out var changes);
        if (!preview.Success) return Fail(preview.Message);
        CommitCopy(changes);
        return Ok($"Copied settings to {changes.Count} {(changes.Count == 1 ? "car" : "cars")} in Bank {destinationBankId} · Shaft {destinationShaftId}.");
    }

    private static Car[] ShaftRoster(Bank bank, int shaftId) =>
        bank.Cars.Values.Where(c => c.ShaftId == shaftId).OrderBy(c => c.Slot).ToArray();

    private ShaftCopyPreview PlanShaftCopy(int sourceBankId, int sourceShaftId,
        int destinationBankId, int destinationShaftId, string mode, int? carId, string[]? fields,
        out List<CarEdit> changes)
    {
        changes = [];
        static ShaftCopyPreview Invalid(string message) => new(false, message, [], [], [], []);
        if (sourceBankId == destinationBankId && sourceShaftId == destinationShaftId)
            return Invalid("Select a different destination shaft.");
        if (!_banks.TryGetValue(sourceBankId, out var sourceBank) ||
            ShaftRoster(sourceBank, sourceShaftId) is not { Length: > 0 } source)
            return Invalid("Choose a source shaft with installed cars.");
        if (!_banks.TryGetValue(destinationBankId, out var destinationBank) ||
            ShaftRoster(destinationBank, destinationShaftId) is not { Length: > 0 } destination)
            return Invalid("Choose a destination shaft with installed cars.");

        if (carId.HasValue && !source.Any(c => c.Id == carId))
            return Invalid("Select an installed car in the source shaft.");

        // Slots are visible car numbers, independent of bank-local handles and list order.
        Dictionary<int, Preferences> templates;
        int[] unmatched = [];
        if (mode == "matching")
        {
            templates = source.ToDictionary(c => c.Slot, Preferences.Read);
            unmatched = templates.Keys.Except(destination.Select(c => c.Slot)).Order().ToArray();
        }
        else if (mode == "one_to_all")
        {
            var selected = source.FirstOrDefault(c => c.Id == carId);
            if (selected == null) return Invalid("Select an installed car in the source shaft.");
            var template = Preferences.Read(selected);
            templates = destination.ToDictionary(c => c.Slot, _ => template);
        }
        else return Invalid("Choose Match car numbers or one car to all.");

        return PrepareCopy(destinationBank, destination, templates, unmatched, fields, out changes);
    }

    public CarCopyPreview PreviewCopyCarSettings(int bankId, int carId, string[]? fields = null) =>
        PlanCarCopy(bankId, carId, fields, out _);

    public CommandResult CopyCarSettings(int bankId, int carId, string[]? fields = null)
    {
        // Resolve the live roster again. A preview is never an authority to write a stale plan.
        var preview = PlanCarCopy(bankId, carId, fields, out var changes);
        if (!preview.Success) return Fail(preview.Message);
        CommitCopy(changes);
        return Ok($"Copied settings from Car {preview.SourceSlot} to {changes.Count} {(changes.Count == 1 ? "car" : "cars")} in Shaft {preview.ShaftId}.");
    }

    private CarCopyPreview PlanCarCopy(int bankId, int carId, string[]? fields,
        out List<CarEdit> changes)
    {
        changes = [];
        if (!_banks.TryGetValue(bankId, out var bank) || !bank.Cars.TryGetValue(carId, out var source))
            return new(false, "Select an installed source car.", 0, 0, [], []);

        var fleet = ShaftRoster(bank, source.ShaftId);
        if (fleet.Length == 1)
            return new(false, "Install another car in this shaft first.", source.ShaftId, source.Slot, [], []);

        var template = Preferences.Read(source);
        var templates = fleet.Where(c => c != source).ToDictionary(c => c.Slot, _ => template);
        var review = PrepareCopy(bank, fleet, templates, [], fields, out changes);
        return new(review.Success, review.Message, source.ShaftId, source.Slot, review.RecipientSlots, review.Coverage);
    }

    private void CommitCopy(List<CarEdit> changes)
    {
        // No route readers run inside a command. Publish once, after all cars
        // have released obsolete calls and retained their physical trips.
        bool changed = false;
        foreach (var (bank, car, settings) in changes)
            changed |= ApplyPreferences(bank, car, settings);
        if (changed) Changed();
    }

    private ShaftCopyPreview PrepareCopy(Bank bank, Car[] fleet, Dictionary<int, Preferences> templates,
        int[] unmatched, string[]? fields, out List<CarEdit> changes)
    {
        changes = [];
        var slots = fleet.Where(c => templates.ContainsKey(c.Slot)).Select(c => c.Slot).ToArray();
        var kept = fleet.Where(c => !templates.ContainsKey(c.Slot)).Select(c => c.Slot).ToArray();
        fields ??= ["stops", "standby", "service"];
        string? error = null;
        if (slots.Length == 0) error = "No car numbers match. Choose one car to copy to all.";
        else if (fields.Length == 0) error = "Choose at least one group to copy.";
        else if (fields.Length > 3 || fields.Any(f => f is not ("stops" or "standby" or "service")) ||
            fields.Distinct().Count() != fields.Length) error = "Choose each valid settings group at most once.";
        if (_topologyVersion == int.MaxValue) error = "The transport topology counter is exhausted.";

        var before = fleet.Select(Preferences.Read).ToArray();
        var after = before.ToArray();
        for (int i = 0; i < fleet.Length; i++)
        {
            var car = fleet[i];
            if (!templates.TryGetValue(car.Slot, out var template)) continue;
            var merged = after[i] = before[i].WithGroupsFrom(template, fields);
            changes.Add(new(bank, car, merged));
            // The host stores a signed physical level in every route. Re-resolve
            // that exact level at this car's bay, including bypassed express floors.
            var allowed = AvailableCarLandings(bank.Definition.Id, car.Id).ToHashSet();
            foreach (var period in Periods)
            {
                var stops = merged.StopsAt(period);
                string? issue = RouteIssue(bank.Definition, stops, null, allowed);
                if (issue != null)
                {
                    var invalid = stops.Where(f => !allowed.Contains(f)).Select(DisplayStop).FirstOrDefault();
                    error ??= invalid == null ? $"Car {car.Slot} · {period} · {issue}"
                        : $"Car {car.Slot} · {period} · {invalid} has no supported landing here. Keep stopping floors or choose another shaft.";
                }
                else if (merged.StandbyAt(period) is int floor && !stops.Contains(floor))
                    error ??= $"Car {car.Slot} · {period} · Standby {DisplayStop(floor)} is not served. Copy both floor groups.";
            }
        }

        // Planned coverage excludes manual suspensions and the bank's own shutdown.
        // Power, passengers and repositioning are transient conditions.
        var coverage = Periods.Select(period =>
        {
            var oldFloors = new SortedSet<int>();
            var newFloors = new SortedSet<int>();
            int count = 0;
            for (int i = 0; i < fleet.Length; i++)
            {
                if (bank.OutOfService || fleet[i].OutOfService) continue;
                if (before[i].Runs(period)) oldFloors.UnionWith(before[i].StopsAt(period));
                if (!after[i].Runs(period)) continue;
                newFloors.UnionWith(after[i].StopsAt(period));
                count++;
            }
            oldFloors.ExceptWith(newFloors);
            return new CarCopyCoverage(period, count, [.. newFloors], [.. oldFloors]);
        }).ToArray();
        return new(error == null, error ?? "", slots, kept, unmatched, coverage);
    }

    private static string DisplayStop(int floor) => floor == 0 ? "G" : floor < 0 ? $"B{-floor}" : $"F{floor}";

    private bool ApplyPreferences(Bank bank, Car car, Preferences settings)
    {
        _scheduledNetworks = null;
        var period = ActiveStandbyPeriod;
        car.ServiceSchedule = settings.Service;
        car.StandbySchedule = settings.Standby;
        car.StandbyFloor = settings.StandbyAt(period);
        car.StopSchedule = settings.Routes;
        var planned = settings.StopsAt(period);
        car.PendingStops = settings.Routes == null && (car.Changing || !car.Stops.AsSpan().SequenceEqual(planned))
            ? planned : null;
        bool serviceChanged = UpdateServiceHours(bank, car, period);
        bool routeChanged = ReconcileService(bank, car, planned);
        return serviceChanged || routeChanged;
    }
}
