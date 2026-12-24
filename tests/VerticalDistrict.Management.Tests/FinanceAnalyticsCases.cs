using VerticalDistrict.Core.Simulation;

public static partial class Program
{
    private static void RegisterFinanceAnalytics(Action<string, Action> test)
    {
        test("Finance analytics: a fresh district has no settled days and no invented baseline", () =>
        {
            var game = NewGame();
            var today = game.FinancialAnalytics(new());
            var yesterday = game.FinancialAnalytics(new(Days: 1));
            Check(today.Available && today.NetCashFlowMinor == 0 && today.PreviousProfitMinor == null,
                "An empty current ledger should show zero cash movement with no previous comparison.");
            Check(!yesterday.Available && yesterday.Trend.All(p => p.Value is null),
                "A day before district creation was represented as zero profit.");
            Check(today.Trend.Take(7).All(p => p.Value == null) && today.Trend[7].Value == 0 &&
                today.Trend.Skip(8).All(p => p.Value == null), "Unobserved hours received made-up zeroes.");
        });

        test("Finance analytics: midnight cash, profit, loss buckets and partial windows reconcile to the books", () =>
        {
            var game = InhabitedScenario.Create(Catalog, Rules, Locations);
            game.Advance(86400 - game.ClockOriginSeconds);
            var closed = game.FinancialHistory.Single();
            Build(game, "shop", 24, 0);
            var saved = game.Serialize();
            foreach (var days in new[] { 1, 7, 30 })
            {
                var report = game.FinancialAnalytics(new(Days: days));
                Check(report.Available && report.OperatingRevenueMinor == closed.OperatingRevenueMinor &&
                    report.OperatingExpensesMinor == closed.OperatingExpensesMinor && report.OperatingProfitMinor == closed.OperatingProfitMinor
                    && report.OpeningCashMinor == closed.OpeningCashMinor && report.ClosingCashMinor == closed.ClosingCashMinor &&
                    report.NetCashFlowMinor == closed.NetCashFlowMinor && report.Breakdown.SequenceEqual(closed.Breakdown),
                    $"The {days}-day report disagrees with the settled ledger.");
                Check(report.Breakdown.Any(c => c.Category == "Sales.Condo" && c.Kind == FinancialFlowKind.CapitalReceipt)
                    && report.Breakdown.Any(c => c.Category == "Lease.Office" && c.Kind == FinancialFlowKind.OperatingRevenue),
                    "One-off sales and recurring income were not separated.");
                Check(report.Transactions.Select(t => t.Entry).SequenceEqual(game.FinanceTransactions(1).Reverse())
                    && report.Transactions[0].TimeLabel == "D1 close", "Midnight shifted a settled payment into a different period.");
                Check(Math.Round(report.Trend.Sum(p => p.Value ?? 0) * 100) == closed.OperatingProfitMinor &&
                    report.PreviousProfitMinor == null, "Trend disagrees with profit or shows a fictional previous period.");
                if (days == 1) Check(report.Trend.Any(p => p.Value < 0), "All losses vanished from the hourly chart.");
                else Check(report.Trend.Count == days && report.Trend.Count(p => p.Value.HasValue) == 1,
                    "A partial period was padded with made-up observations.");
            }
            var today = game.FinancialAnalytics(new());
            Check(today.OpeningCashMinor == closed.ClosingCashMinor && today.ClosingCashMinor == game.World.CashMinor &&
                today.Transactions.Single().TimeLabel == "D2 00:00:00" && today.OperatingProfitMinor == 0 &&
                today.NetCashFlowMinor < 0, "A purchase after settlement leaked across the day boundary.");
            Check(game.Serialize() == saved, "Viewing analytics while paused modified the simulation.");
        });

        test("Finance analytics: a removed shop keeps its real receipts, floor and category after a rebuild and save", () =>
        {
            var game = NewGame(2);
            Build(game, "lobby", 0, 0);
            var shop = Build(game, "shop", 6, 0);
            game.Advance(86400 - game.ClockOriginSeconds);
            var sales = game.FinanceTransactions(1).Where(e => e.Category == "Sales.Shop").Sum(e => e.AmountMinor);
            Check(sales > 0, "The fixture received no actual purchases.");
            Succeed(game.DemolishRoom(shop, game.QuoteDemolition(shop)));
            var successor = Build(game, "shop", 6, 0);
            var loaded = Restore(game);
            var history = loaded.FinancialAnalytics(new(0, "Shop", 1));
            Check(history.OperatingRevenueMinor == sales && history.OpeningCashMinor == null && history.ClosingCashMinor == null
                && history.Transactions.All(t => t.RoomId == shop && t.Floor == 0 && t.Model == "Shop" && !t.CanLocate &&
                    t.Label.Contains($"{Catalog.Get("shop").Name} #{shop}") && t.Label.Contains("removed")),
                "The old operator was dropped, linked to a replacement, or assigned the tower's cash.");
            Check(history.Transactions.SequenceEqual(game.FinancialAnalytics(new(0, "Shop", 1)).Transactions) &&
                history.Transactions.Sum(r => r.Entry.AmountMinor) == history.NetCashFlowMinor &&
                loaded.FinancialAnalytics(new(1, "Shop", 1)).Transactions.Count == 0 &&
                loaded.FinancialAnalytics(new(0, "Office", 1)).Transactions.Count == 0,
                "Filtering or reloading changed the original ledger.");
            var changes = loaded.FinancialAnalytics(new(0, "Shop")).Transactions;
            Check(changes.Count == 2 && changes[0].RoomId == successor && changes[0].CanLocate
                && changes[1].RoomId == shop && !changes[1].CanLocate, "Removed facilities became live navigation targets.");
        });

        test("Finance analytics: a partial day compares only equivalent elapsed hours of the preceding day", () =>
        {
            var game = NewGame();
            Build(game, "lobby", 0, 0);
            Build(game, "office", 6, 0);
            game.Advance(2 * 86400 - game.ClockOriginSeconds + 8 * 3600 + 1800);
            var rent = game.FinanceTransactions(2).Single(e => e.Category == "Lease.Office");
            Check(game.FinancialAnalytics(new()).PreviousProfitMinor == 0, "Yesterday's later rent leaked into the morning.");
            Check(game.FinancialAnalytics(new(Days: 1)).PreviousProfitMinor == null,
                "The partial opening day was used as a full-day baseline.");
            game.Advance(1800);
            Check(game.FinancialAnalytics(new()).PreviousProfitMinor == rent.AmountMinor,
                "Comparison at 09:00 omitted a real 09:00 receipt or counted future closing bills.");
            var history = game.FinancialHistory;
            var week = game.FinancialAnalytics(new(Days: 7));
            Check(week.Trend.Take(5).All(p => p.Value is null) &&
                week.Trend.TakeLast(2).Select(p => Math.Round((p.Value ?? double.NaN) * 100))
                    .SequenceEqual(history.Select(d => (double)d.OperatingProfitMinor)) &&
                week.OperatingProfitMinor == history.Sum(d => d.OperatingProfitMinor) &&
                week.NetCashFlowMinor == history.Last().ClosingCashMinor - history.First().OpeningCashMinor,
                "A rolling window included today's transactions or combined distinct settled days.");
        });
    }
}
