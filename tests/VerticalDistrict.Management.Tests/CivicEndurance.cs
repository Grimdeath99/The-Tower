using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

public static partial class Program
{
    private static void CivicTenDays()
    {
        var game = new GameSession(Catalog, Rules, Locations, LocationCatalog.CivicCenterId);
        Build(game, "lobby", 26, 0);
        Succeed(game.World.BuildFloorSpan(1, 0, ConstructionWorld.LegacyWidth));
        Succeed(game.Transport.InstallBank(new BankDefinition(1, 8, 0, 1, [0, 1]), Rules.ElevatorCostMinor));
        foreach (var x in new[] { 12, 17, 22, 27 }) Build(game, "office", x, 1);
        Build(game, "utility-room", 22, 0);
        Build(game, "service-room", 19, 0);
        Build(game, "cafe", 15, 0);
        Build(game, "public-restroom", 13, 0);
        Until(game, () => game.Transport.Metrics.Waiting > 0, 3 * 3600, "Opening commute never reached the lift.");
        var duringRush = game.Serialize();
        var resumed = Restore(game);
        Check(duringRush == resumed.Serialize(), "Reload lost early passengers, queue or cash.");
        game.Advance(15 * 60);
        resumed.Advance(15 * 60);
        Check(game.Serialize() == resumed.Serialize(), "Opening commute diverged after reload.");
        game = resumed;
        Succeed(game.Transport.BuildStair(0, 25, Rules.StairCostMinor));
        Succeed(game.BuildFloorSpan(1, 32, 42));
        foreach (var x in new[] { 0, 5, 32, 37 }) Build(game, "office", x, 1);
        for (var day = 1; day <= 10; day++)
        {
            game.Advance(checked((int)(game.Billing.NextDueTick - game.Tick - 1)));
            var beforeMidnight = Restore(game);
            game.Step();
            beforeMidnight.Step();
            Check(game.Serialize() == beforeMidnight.Serialize(), $"Billing diverged across the day {day} boundary.");
            game = Restore(beforeMidnight);
            Check(game.Billing.LastSettledDay == day && game.PendingBillingPeriods == 0 && game.Reports.Count == day
                && game.World.Ledger.Count(e => e.Category == "Billing.Settlement") == day,
                $"Day {day} posted an incomplete or duplicate settlement.");
            Check(game.World.CashMinor == game.LifetimeFinances.OpeningCashMinor + game.LifetimeFinances.NetCashFlowMinor,
                $"Day {day} lost money on reload.");
            var people = game.People.Select(p => p.Id).ToHashSet();
            Check(people.Count == game.People.Count && game.Transport.Journeys.All(j => people.Contains(j.PersonId)),
                $"Day {day} duplicated a person or lost a journey's owner.");
            Check(game.World.CashMinor >= 0, $"The district went into debt on day {day}.");
        }
        Check(game.World.Rank >= 2 && game.CivicObjective() == CivicMilestone.Complete &&
            game.LifetimeFinances.OperatingProfitMinor > 0, "The alternative opening did not sustain the district.");
        Console.WriteLine($"Civic Center after 10 settlements: rank {game.World.Rank}, " +
            $"cash {game.World.CashMinor / 100m:N0}, operating profit {game.LifetimeFinances.OperatingProfitMinor / 100m:N0}, " +
            $"{game.CompletedTrips} completed trips.");
    }
}
