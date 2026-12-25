using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

public static partial class Program
{
    private static void RegisterDining(Action<string, Action> test)
    {
        test("Dining: a timed break includes the return, queue and meal", () =>
        {
            Check(GameSession.DiningVisitFits(1800,720,300,180,0), "20-minute espresso rejected.");
            Check(!GameSession.DiningVisitFits(1800,720,300,180,1500), "45-minute outing accepted.");
        });
        test("Dining: kiosk, pizza and tasting menu followed by all 64 physical purchases", DiningRollCall);
        test("Dining: seats, payment, unfinished handoff, eating, closure and clearing survive reload", DiningTransitions);
        test("Dining: office workers share one meal need across competing counters", DiningCompetition);
        test("Dining: one shared oven spaces starts and permits simultaneous preparation", DiningKitchen);
    }

    private static (GameSession g, long room) OpenKitchen(string definition)
    {
        var g = new GameSession(Catalog, Rules, Locations, "tokyo", "transit", sandbox: true);
        Succeed(g.BuildLobby(0, 0, 6, 1));
        var rule = Rules.For(definition)!;
        g.Advance(Math.Max(0, rule.OpenHour * 3600 - g.ClockOriginSeconds));
        long id = Build(g, definition, 8, 0);
        return (g, id);
    }

    private static void DiningRollCall()
    {
        string[] first = ["espresso-kiosk", "pizza-kitchen", "chefs-tasting-room"];
        var venues = first.Concat(Catalog.Definitions.Where(d => d.Local == null && d.Dining != null).Select(d => d.Id).Except(first));
        int count = 0;
        foreach (var id in venues)
        foreach (var product in Rules.ProductsForFacility(id))
        {
            var (game, room) = OpenKitchen(id);
            Succeed(game.SetProduct(room, product.Id));
            var amount = product.PriceFor(Rules.For(id)!);
            Until(game, () => game.FoodOrders.Any(o => o.Dining?.Stage == "Ready"), 7200, id + " never took payment.");
            var paid = game.FoodOrders.Single(o => o.Dining?.Stage == "Ready");
            var receipt = game.World.Ledger.Single(e => e.Category == "Sales.Food" && e.EntityId == room);
            var cost = game.World.Ledger.Single(e => e.Category == "Operations.Ingredients" && e.EntityId == room);
            var meal = paid.Dining!;
            Check(receipt.AmountMinor == amount && paid.ProductId == product.Id && paid.AgreedPriceMinor == amount
                && cost.AmountMinor == -(amount * 30 + 99) / 100 && paid.FinishedAt - meal.PrepAt == paid.AgreedServiceSeconds,
                "Invalid quote, payment or ingredients at " + id);
            var profile = Catalog.Get(id).Dining!;
            Check(meal.Channel == "Pickup" ? meal.Seat == -1 : meal.Seat >= 0 && meal.Seat < profile.Seats, id + " seat mismatch");
            var reporting = game.DiningReport(room);
            Check(reporting.Completed == 1 && reporting.Diners == 0 && reporting.GrossMinor == amount
                && reporting.ContributionMinor == receipt.AmountMinor + cost.AmountMinor
                && (reporting.SeatUsePercent == null) == (profile.Seats == 0), "Paid handoff " + id);
            var restored = Restore(game);
            Check(restored.Serialize() == game.Serialize(), id + " changed on load");
            long? balance = restored.WalletBalance(paid.PersonId);
            game.Advance(30);
            for (int i = 0; i < 30; i++) { _ = restored.PresentationFor(room); restored.Step(); }
            Check(game.Serialize() == restored.Serialize(), id + " on/off screen diverged");
            var complete = game.DiningReport(room);
            Check(complete.Diners == 1 && complete.DineIn + complete.Pickup == 1 && complete.AverageWaitSeconds > 0
                && complete.Completed == 1 && (game.WalletBalance(paid.PersonId) ?? balance) == balance,
                "Collection charged twice at " + id);
            count++;
        }
        Check(count == 64, "Incomplete offerings.");
    }

    private static void DiningTransitions()
    {
        foreach (var type in new[] { "noodle-bar", "chefs-tasting-room" })
        {
            var (game, room) = OpenKitchen(type);
            Until(game, () => game.DiningFor(room).Preparing > 0, 3600, "No kitchen start.");
            var order = game.FoodOrders.First(o => o.Dining?.Stage == "Preparing");
            bool tasting = type == "chefs-tasting-room";
            Check(tasting ? game.DiningFor(room).Seated == 1 : game.DiningFor(room).Held == 1, "Seat timing.");
            game = Restore(game);
            Succeed(game.SetProduct(room, type + "-2"));
            game.Advance((int)(order.CompletesAt - game.Tick));
            Check(game.DiningOrderFor(order.PersonId)?.Stage == "Ready" && !game.DiningNeedMet(order.PersonId, "Meal")
                && game.DiningReport(room).GrossMinor == order.AgreedPriceMinor, "Terms changed after commitment.");
            game = Restore(game);
            game.Advance(30);
            var served = game.DiningOrderFor(order.PersonId)!;
            Check(served.Stage == "Eating" && game.DiningNeedMet(order.PersonId, "Meal")
                && (!tasting || served.ClearAt - order.QueuedAt == 90 * 60), "Seat cycle or handoff failed.");
            game = Restore(game);
            Succeed(game.SetOpen(room, false));
            game.Step();
            Check(game.DiningFor(room).Clearing >= 1 && game.DiningFor(room).Seated == 0 &&
                game.FoodOrders.Single(o => o.Id == order.Id).Dining!.Stage == "Clearing",
                $"Clearing on closure {type} {game.DiningFor(room)}.");
            game = Restore(game);
            game.Advance(61);
            Check(!game.DiningOrdersFor(room).Any() && game.DiningReport(room).Completed == 1, "Lingering table or duplicate bill.");
        }
    }

    private static void DiningCompetition()
    {
        var game = Mall();
        Build(game, "office", 6, 0);
        Build(game, "office", 12, 0);
        Build(game, "service-room", 18, 0);
        game.Advance(11 * 3600 + 55 * 60 - game.ClockOriginSeconds);
        Build(game, "rice-bowl-counter", 24, 0);
        Build(game, "taco-counter", 29, 0);
        game.Advance(3600);
        var meals = game.FoodOrders.Where(o => o.MemberVisit && o.Dining?.ServedAt > 0).ToArray();
        Check(meals.Length > 0 && meals.GroupBy(o => o.PersonId).All(g => g.Count() == 1 &&
            game.DiningNeedMet(g.Key,"Meal")), "Missing worker or duplicate meal.");
        Check(Restore(game).Serialize() == game.Serialize(), "Break memory lost.");
    }

    private static void DiningKitchen()
    {
        var (game, room) = OpenKitchen("pizza-kitchen");
        for (int floor = -1; floor >= -3; floor--)
        {
            Succeed(game.World.BuildFloorSpan(floor, 0, 58));
            Succeed(game.Transport.BuildStair(floor, 8, Rules.StairCostMinor));
        }
        Build(game, "subway", 10, -3);
        Build(game, "subway", 34, -3);
        bool pressure = false;
        for (int i = 0; i < 3600; i++)
        {
            game.Step();
            if (i % 20 != 0) continue;
            var state = game.DiningFor(room);
            if (state.Waiting > 0 && state.Preparing > 1 && state.Constraint == "Kitchen at capacity" && state.Seated < 22)
            {
                if (!pressure) game = Restore(game);
                pressure = true;
            }
        }
        var started = game.FoodOrders.Where(o => o.ServiceStartedAt > 0).OrderBy(o => o.ServiceStartedAt).ToArray();
        Check(pressure && started.Select(o => o.Dining!.Channel).Distinct().Count() == 2 &&
            started.Zip(started.Skip(1)).All(p => p.Second.ServiceStartedAt - p.First.ServiceStartedAt >= 120),
            $"Invalid shared oven. Pressure {pressure}, started {started.Length}.");
    }
}
