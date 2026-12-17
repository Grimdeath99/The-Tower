namespace VerticalDistrict.Core.Simulation;

public sealed record FinanceRow(LedgerEntry Entry, long Day, string TimeLabel, long? RoomId,
    int? Floor, string? Model, string Label, bool CanLocate);

public sealed record FinanceReport(bool Available, string Coverage, long OperatingRevenueMinor,
    long OperatingExpensesMinor, long OperatingProfitMinor, long NetCashFlowMinor,
    long? OpeningCashMinor, long? ClosingCashMinor, long? PreviousProfitMinor,
    IReadOnlyList<FinancialCategoryTotal> Breakdown, IReadOnlyList<FinanceRow> Transactions,
    IReadOnlyList<AnalyticsPoint> Trend);

public sealed partial class GameSession
{
    private sealed record FinancePlace(int Floor, string? Model, string Label, bool Live);

    /// <summary>
    /// Use the same sequence boundaries as recurring billing. The settlement and
    /// subsequent player commands can have identical timestamps on different days.
    /// No reports or projections are persisted separately from the account books.
    /// </summary>
    public FinanceReport FinancialAnalytics(AnalyticsScope scope, long? roomId = null)
    {
        if (scope.Days is not (0 or 1 or 7 or 30)) throw new ArgumentOutOfRangeException(nameof(scope));
        var lastDay = scope.LastDay(Day);
        var firstDay = scope.FirstDay(Day);
        var dates = _financialPeriods.ToDictionary(p => p.Day);
        // A failed settlement leaves an open period spanning two calendar days.
        // Never present that combined balance as "today".
        if (_billing.LastSettledDay == Day - 1)
            dates.Add(Day, new(Day, _currentPeriodFirstSequence, World.Ledger.Count));
        var selected = dates.Values.Where(p => p.Day >= firstDay && p.Day <= lastDay).OrderBy(p => p.Day).ToArray();
        if (selected.Length == 0)
            return MissingFinance(lastDay < 1 ? "History begins on day 1" : "Awaiting settlement");

        var priorStart = firstDay - Math.Max(scope.Days, 1);
        // Day 1 starts in the morning. Its partial hours cannot substitute for
        // midnight-to-now on day 2 or for a full previous day.
        var prior = priorStart > 1 && selected.Length == Math.Max(1, scope.Days)
            ? dates.Values.Where(p => p.Day >= priorStart && p.Day < firstDay).OrderBy(p => p.Day).ToArray()
            : [];
        var places = FinancialPlaces(prior.FirstOrDefault()?.FirstSequence ?? selected[0].FirstSequence, selected[^1].LastSequence);
        FinancePlace? Place(LedgerEntry e) => FinanceRoomId(e) is long id ? places.GetValueOrDefault(id) : null;
        bool Includes(LedgerEntry e, FinancePlace? place) =>
            (roomId == null || FinanceRoomId(e) == roomId) &&
            (scope.Floor == null || scope.Floor == (place?.Floor ?? e.Floor))
            && (scope.Model == null || scope.Model == place?.Model);

        var rows = new List<FinanceRow>();
        var interval = (Tick + ClockOriginSeconds) % 86400;
        var hourly = scope.Days <= 1;
        var buckets = new decimal[hourly ? 24 : scope.Days];
        var hasLateSettlement = false;
        foreach (var period in selected)
        {
            foreach (var entry in Entries(period.FirstSequence, period.LastSequence))
            {
                var place = Place(entry);
                if (!Includes(entry, place)) continue;
                var timestamp = World.UsesSimulationTimestamp(entry);
                long time = entry.TimestampTicks + ClockOriginSeconds;
                long relative = time - (period.Day - 1) * 86400;
                string stamp = !timestamp ? "Time unknown" : relative == 86400 ? $"D{period.Day} close"
                    : $"D{time / 86400 + 1} {time / 3600 % 24:00}:{time / 60 % 60:00}:{time % 60:00}";
                string label = place?.Label ?? (entry.Floor.HasValue ? "Floor structure" : "Tower");
                if (CompanyName(CompanyForPayment(entry)) is { Length: > 0 } employer) label = $"{employer} · {label}";
                rows.Add(new(entry, period.Day, stamp, FinanceRoomId(entry), place?.Floor ?? entry.Floor,
                    place?.Model, label, place?.Live == true));

                if (!IsOperating(entry)) continue;
                if (!hourly) buckets[period.Day - firstDay] += entry.AmountMinor;
                else if (!timestamp || relative is < 0 or > 86400) hasLateSettlement = true;
                else buckets[Math.Min(23, relative / 3600)] += entry.AmountMinor;
            }
        }

        long? comparable = null;
        if (prior.Length == Math.Max(scope.Days, 1) && !hasLateSettlement)
        {
            decimal total = 0;
            bool comparableTime = true;
            foreach (var period in prior)
                foreach (var entry in Entries(period.FirstSequence, period.LastSequence))
                {
                    if (!IsOperating(entry) || !Includes(entry, Place(entry))) continue;
                    var elapsed = entry.TimestampTicks + ClockOriginSeconds - (period.Day - 1) * 86400;
                    if (!World.UsesSimulationTimestamp(entry) || elapsed is < 0 or > 86400) comparableTime = false;
                    if (scope.Days != 0 || elapsed <= interval) total += entry.AmountMinor;
                }
            if (comparableTime && total is >= long.MinValue and <= long.MaxValue) comparable = (long)total;
        }

        var coverage = hourly ? $"Day {firstDay}" : $"{selected.Length} of {scope.Days} days";
        if (selected[0].Day == 1) coverage += (hourly ? " · from " : " · D1 from ") + TimeOfDay(ClockOriginSeconds);
        if (hasLateSettlement) coverage += " · hourly timing unavailable";
        var trend = new List<AnalyticsPoint>(buckets.Length);
        for (int i = 0; i < buckets.Length; ++i)
        {
            if (!hourly)
            {
                long day = firstDay + i;
                trend.Add(new(day < 1 ? "Before opening" : $"Day {day}", dates.ContainsKey(day) ? (double)(buckets[i] / 100m) : null));
                continue;
            }
            var begin = Math.Max(firstDay == 1 ? ClockOriginSeconds : 0, i * 3600);
            var end = Math.Min((i + 1) * 3600, scope.Days == 0 ? interval : 86400);
            bool measured = !hasLateSettlement && begin <= end && begin < (i + 1) * 3600;
            var label = measured ? $"{TimeOfDay(begin)}–{TimeOfDay(end)}" : $"{i:00}:00";
            trend.Add(new(label, measured ? (double)(buckets[i] / 100m) : null));
        }

        try
        {
            var categories = rows.GroupBy(r => (r.Entry.Category, Kind: FinanceClassification.Classify(r.Entry.Category, r.Entry.AmountMinor)))
                .OrderBy(g => g.Key.Kind).ThenBy(g => g.Key.Category, StringComparer.Ordinal)
                .Select(g => new FinancialCategoryTotal(g.Key.Category, g.Key.Kind, checked((long)g.Sum(r => (decimal)r.Entry.AmountMinor)), g.Count()))
                .ToArray();
            long income = categories.Where(c => c.Kind == FinancialFlowKind.OperatingRevenue).Sum(c => c.AmountMinor);
            long expense = checked(-categories.Where(c => c.Kind == FinancialFlowKind.OperatingExpense).Sum(c => c.AmountMinor));
            long change = checked((long)categories.Sum(c => (decimal)c.AmountMinor));
            bool tower = roomId == null && scope.Floor == null && scope.Model == null;
            long Balance(long sequence) => sequence == 0 ? World.StartingCashMinor : World.Ledger[checked((int)sequence - 1)].BalanceAfterMinor;
            rows.Reverse();
            return new(true, coverage, income, expense, checked(income - expense), change,
                tower ? Balance(selected[0].FirstSequence - 1) : null, tower ? Balance(selected[^1].LastSequence) : null,
                comparable, categories, rows, trend);
        }
        catch (OverflowException)
        {
            return MissingFinance("Amount exceeds display range");
        }
    }

    private static FinanceReport MissingFinance(string reason)
        => new(false, reason, 0, 0, 0, 0, null, null, null, [], [], []);

    private static string TimeOfDay(long seconds) =>
        $"{seconds / 3600:00}:{seconds / 60 % 60:00}" + (seconds % 60 == 0 ? "" : $":{seconds % 60:00}");

    private static bool IsOperating(LedgerEntry e) => FinanceClassification.Classify(e.Category, e.AmountMinor)
        is FinancialFlowKind.OperatingRevenue or FinancialFlowKind.OperatingExpense;

    private static long? FinanceRoomId(LedgerEntry e) =>
        e.Decor != null || FinanceClassification.IsBusinessPosting(e.Category) || e.Category is "Construction.Room" or
            "Construction.Lobby" or "Construction.LobbyExtension" or "Demolition.Room" ? e.EntityId : null;

    // Demolished facilities have no live room record. Their stable ID, original
    // floor and catalogue label survive in the demolition receipt. Never locate a
    // replacement at the same address or guess a model from its construction cost.
    private Dictionary<long, FinancePlace> FinancialPlaces(long first, long last)
    {
        var index = World.Rooms.ToDictionary(room => room.Id, room =>
        {
            var definition = World.Catalog.Get(room.DefinitionId);
            return new FinancePlace(room.Floor, Rules.For(room.DefinitionId)?.Model, $"{definition.Name} #{room.Id}", true);
        });
        var missing = new HashSet<long>();
        foreach (var entry in Entries(first, last))
            if (FinanceRoomId(entry) is long id && !index.ContainsKey(id)) missing.Add(id);
        for (int i = World.Ledger.Count - 1; i >= first - 1 && missing.Count > 0; --i)
        {
            var removal = World.Ledger[i];
            if (removal is not { Category: "Demolition.Room", Floor: int floor, EntityId: long id } || !missing.Remove(id)) continue;
            const string prefix = "Demolished ";
            var suffix = $" #{id}.";
            var name = removal.Description.StartsWith(prefix, StringComparison.Ordinal)
                && removal.Description.EndsWith(suffix, StringComparison.Ordinal) && removal.Description.Length > prefix.Length + suffix.Length
                ? removal.Description[prefix.Length..^suffix.Length] : null;
            var labels = World.Catalog.Definitions.Where(d => d.Name == name).Take(2).ToArray();
            var known = labels.Length == 1 ? labels[0] : null;
            index[id] = new(floor, known == null ? null : Rules.For(known.Id)?.Model,
                $"{name ?? "Room"} #{id} · removed", false);
        }
        return index;
    }
}
