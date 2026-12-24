using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class CpuCommerceCases
{
    internal static void Blackout(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
    {
        static void Check(bool value, string message)
        {
            if (!value) throw new Exception(message);
        }
        static CommandResult Must(CommandResult result)
        {
            Check(result.Success, result.Message);
            return result;
        }
        var game = new GameSession(catalog, rules, locations, sandbox: true);
        Must(game.BuildRoom("lobby", 0, 0));
        Must(game.BuildRoom("service-room", 16, 0));
        long shop = Must(game.BuildRoom("shop", 6, 0)).EntityId!.Value;
        for (int i = 0; i < 5 * 3600 && game.RetailOrders.Count == 0; i++) game.Step();
        var quote = game.RetailOrders.Single();
        long person = quote.PersonId;
        Check(quote.Status == FoodOrderStatus.Traveling && game.Transport.JourneyFor(person)?.State == JourneyState.Walking,
            "The customer must be walking to a real shop");
        long? wallet = game.WalletBalance(person);
        Check(wallet >= quote.AgreedPriceMinor, "Customer cannot afford the quote");
        FoodOrder Order(GameSession session) => session.RetailOrders.Single(o => o.Id == quote.Id);
        GameSession Reload(GameSession session) => GameSession.Deserialize(catalog, rules, locations, session.Serialize());
        static LedgerEntry[] Postings(GameSession session) => session.World.Ledger
            .Where(e => e.Category is "Sales.Shop" or "Operations.Goods").ToArray();

        // Discover the arrival tick from a powered run so the live outage starts
        // exactly one step before checkout, independent of walking speed.
        var powered = Reload(game);
        for (int i = 0; i < 60 && Order(powered).Status == FoodOrderStatus.Traveling; i++) powered.Step();
        Check(Order(powered).Status == FoodOrderStatus.Queued && Postings(powered).Length == 0,
            "Powered shopper failed to queue or paid on entry");
        game.Advance(checked((int)(powered.Tick - game.Tick - 1)));
        Must(game.SetUtilitySupply("Grid", false));
        Check(!game.HasUtilities(shop) && game.IsAccessible(shop) && Order(game).Status == FoodOrderStatus.Traveling,
            "Fixture must isolate a power failure on a reachable shop");
        var restored = Reload(game);
        game.Step();
        restored.Step();
        Check(game.Tick == powered.Tick && Order(game).Status == FoodOrderStatus.Abandoned &&
            Order(game).FinishedAt == game.Tick && game.People.Single(p => p.Id == person).Activity == PersonActivity.Leaving,
            "Blackout arrival should cancel the purchase and send the shopper back");
        Check(game.WalletBalance(person) == wallet && Postings(game).Length == 0 && game.Serialize() == restored.Serialize(),
            "Blackout arrival spent money, consumed goods or changed across a save");

        // A power restoration cannot replay the failed visit or alter an accepted quote.
        foreach (var run in new[] { game, restored })
        {
            Must(run.SetUtilitySupply("Grid", true));
            run.Advance(quote.AgreedServiceSeconds + 10);
            Check(Order(run).Status == FoodOrderStatus.Abandoned && Postings(run).Length == 0 &&
                run.People.All(p => p.Id != person), "Restoring power resurrected a cancelled quote or stranded a customer");
        }
        Check(game.Serialize() == restored.Serialize(), "Reload changed recovery from the outage");
        powered.Advance(quote.AgreedServiceSeconds + 10);
        var paid = Postings(powered);
        Check(Order(powered).Status == FoodOrderStatus.Completed && paid.Length == 2 &&
            paid[0].AmountMinor == quote.AgreedPriceMinor && paid[1].AmountMinor < 0 &&
            paid[0].TimestampTicks == Order(powered).FinishedAt && paid[1].TimestampTicks == paid[0].TimestampTicks,
            "Powered checkout must post the agreed price and goods cost together exactly once");
    }
}
