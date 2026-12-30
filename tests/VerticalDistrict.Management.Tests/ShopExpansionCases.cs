using System.Diagnostics;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

public static partial class Program
{
    private static void RegisterShopExpansion(Action<string, Action> test)
    {
        test("Shops expansion: unique catalogue and complete purchase lifecycle", ShopRollCall);
        test("Convenience Store: train arrivals fill all 18 places and shoppers check out",
            () => StoreCapacity("shop", 18, 12 * 60));
        test("Electronics Store: train arrivals fill all 30 places and shoppers check out",
            () => StoreCapacity("electronics", 30, 9 * 60 + 9));
        test("Video Game Store: train arrivals fill all 20 places and shoppers check out",
            () => StoreCapacity("video-games", 20, 17 * 60 + 9));
        test("Sporting Goods Store: train arrivals fill all 25 places and shoppers check out",
            () => StoreCapacity("sporting-goods", 25, 17 * 60 + 9));
        test("Computer Store: train arrivals fill all 25 places and shoppers check out",
            () => StoreCapacity("computer-store", 25, 18 * 60 - 1));
        test("Clothing Store: train arrivals fill all 25 places and shoppers check out",
            () => StoreCapacity("clothing-store", 25, 18 * 60 - 1));
        test("Shoe Store: train arrivals fill all 25 places and shoppers check out",
            () => StoreCapacity("shoe-store", 25, 18 * 60 - 1));
        test("Children's Clothing Store: train arrivals fill all 20 places and shoppers check out",
            () => StoreCapacity("childrens-clothing", 20, 9 * 60 + 9));
        test("Bags & Luggage Shop: train arrivals fill all 20 places and shoppers check out",
            () => StoreCapacity("bags-luggage", 20, 9 * 60 + 9));
        test("Shops expansion: browsing, queue, frozen terms, overtime and cancellation", ShopStages);
        test("Shops expansion: shared household allowance and rebuild cooldown", ShopHouseholds);
        test("Shops expansion: location gates, upstairs access and real late shift", ShopAccess);
        test("Shops expansion: two needs draw from one household limit", HouseholdBasketLimit);
        test("Shops expansion: four demand mixes and competition", ShopBalance);
    }

    private static GameSession Mall(SimulationRules? rules = null)
    {
        var g = new GameSession(Catalog, rules ?? Rules, Locations, sandbox: true);
        Succeed(g.BuildLobby(0, 0, 6, 1));
        return g;
    }

    private static void StoreCapacity(string type, int places, int startMinute)
    {
        var g = new GameSession(Catalog, Rules, Locations, "tokyo", "transit", sandbox: true);
        g.Advance(startMinute * 60 - g.ClockOriginSeconds);
        Succeed(g.BuildLobby(0, 0, 8, 1));
        bool byLift = type is "clothing-store" or "shoe-store" or "childrens-clothing" or "bags-luggage";
        for (int floor = -1; floor >= -3; floor--)
        {
            Succeed(g.BuildFloorSpan(floor, 0, 32));
            if (!byLift) Succeed(g.Transport.BuildStair(floor, 2, Rules.StairCostMinor));
        }
        if (byLift)
            Succeed(g.Transport.InstallBank(new BankDefinition(1, 2, -3, 0, [-3, -2, -1, 0], 6), Rules.ElevatorCostMinor));
        Build(g, "subway", 6, -3);
        var store = Build(g, type, 8, 0);
        g.Advance(60);
        Check(g.PresentationFor(store).Capacity == places && g.ReservedCapacity(store) == places && g.RetailOrders.Count == places,
            $"The train reserved {g.ReservedCapacity(store)} of {places} expected places in {type}.");
        int peak = 0;
        for (int tick = 0; tick < 600; tick++)
        {
            g.Step();
            int present = type == "shop" ? g.Occupancy(store) : g.PresentationFor(store).VisitorsInside;
            if (byLift && present == places && peak < places)
                Check(g.PresentationFor(store).Workload == 0, type + " should fill before the first checkout.");
            peak = Math.Max(peak, present);
        }
        Check(peak == places && g.RetailPerformanceFor(store)!.Completed > 0,
            $"{type} did not fill all {places} places and complete a sale.");
    }

    private static void ShopRollCall()
    {
        var retail = Catalog.Definitions.Where(d => d.Local == null && d.Operations.Model == "Shop").ToArray();
        Check(retail.Length == 32 && retail.Select(r => r.Id).Distinct().Count() == 32 &&
            retail.Select(r => r.Shop!.Group).Distinct().Count() == 7 &&
            retail.Select(r => r.Shop!.LocalizationKey).Distinct().Count() == 32, "Duplicate or missing shop.");
        Check(Catalog.Get("shop") is { Name: "Convenience Store", Width: 8, Height: 1, Operations.Capacity: 18 }
            && Rules.For("shop")!.Capacity == 18, "Convenience Store catalogue and live capacity must agree.");
        Check(Catalog.Get("electronics") is { Name: "Electronics Store", Width: 12, Height: 1, Operations.Capacity: 30 }
            && Rules.For("electronics")!.Capacity == 30, "Electronics Store catalogue and live capacity must agree.");
        Check(Catalog.Get("video-games") is { Name: "Video Game Store", Width: 8, Height: 1, Operations.Capacity: 20 }
            && Rules.For("video-games")!.Capacity == 20, "Video Game Store catalogue and live capacity must agree.");
        Check(Catalog.Get("sporting-goods") is { Name: "Sporting Goods Store", Width: 10, Height: 1, Operations.Capacity: 25 }
            && Rules.For("sporting-goods")!.Capacity == 25, "Sporting Goods Store catalogue and live capacity must agree.");
        Check(Catalog.Get("computer-store") is { Name: "Computer Store", Width: 10, Height: 1, Operations.Capacity: 25 }
            && Rules.For("computer-store")!.Capacity == 25, "Computer Store catalogue and live capacity must agree.");
        foreach (string type in new[] { "clothing-store", "shoe-store" })
            Check(Catalog.Get(type) is { Width: 10, Height: 1, Operations.Capacity: 25 }
                && Rules.For(type)!.Capacity == 25, type + " catalogue and live capacity must agree.");
        foreach (string type in new[] { "childrens-clothing", "bags-luggage" })
            Check(Catalog.Get(type) is { Width: 8, Height: 1, Operations.Capacity: 20 }
                && Rules.For(type)!.Capacity == 20, type + " catalogue and live capacity must agree.");
        int checkedOut = 0;
        foreach (var d in retail.OrderBy(d => d.Shop!.BrowseSeconds))
        {
            var g = Mall();
            var id = Build(g, d.Id, 7, 0);
            var rule = Rules.For(d.Id)!;
            Check(g.PresentationFor(id)!.Profile.Activity == RoomActivityPolicy.Counter && g.RetailPerformanceFor(id) != null,
                d.Id + " did not have a sales counter.");
            Check(!g.SetProduct(id, d.Id == "shop" ? "bookshop" : "shop-gifts").Success, "Unrelated merchandise accepted.");
            if (d.Shop!.Basket == "Luxury")
            {
                Check(!g.AffordableForVisitor(id), "Luxury freely affordable to all arrivals.");
                for (int j = 0; j < 11; j++) Build(g, "hotel-room", 20 + j * 4, 0);
            }
            // Advance in blocks so the test doesn't allocate history for every second.
            for (int i = 0; i < 36 * 60 && !g.World.Ledger.Any(e => e.Category == "Sales.Shop"); i++) g.Advance(60);
            var order = g.RetailOrders.FirstOrDefault(o => o.Status == FoodOrderStatus.Completed);
            Check(order != null, d.Id + " never sold a basket.");
            var receipt = g.World.Ledger.Single(e => e.Category == "Sales.Shop" && e.Description.StartsWith($"Order #{order!.Id},"));
            var goods = g.World.Ledger.Single(e => e.Category == "Operations.Goods" && e.Description.StartsWith($"Order #{order!.Id},"));
            Check(receipt.TimestampTicks == order!.FinishedAt && receipt.AmountMinor == rule.PriceMinor &&
                goods.TimestampTicks == receipt.TimestampTicks && goods.AmountMinor == -(rule.PriceMinor * d.Shop.GoodsPercent + 99) / 100,
                d.Id + " payment, rounding or supply mismatch.");
            Check(order.QueuedAt > order.CreatedAt && order.ServiceStartedAt >= order.QueuedAt &&
                order.FinishedAt - order.ServiceStartedAt >= order.AgreedServiceSeconds &&
                (d.Id == "shop" || order.BrowseUntil > order.CreatedAt && order.BrowseUntil <= order.QueuedAt),
                d.Id + " missing a physical stage.");
            var restored = Restore(g);
            Check(g.Serialize() == restored.Serialize(), d.Id + " changed on load.");
            Succeed(restored.SetOpen(id, false));
            Check(restored.PresentationFor(id)!.State == RoomVisualState.Closed, "Closure not visible.");
            restored.Advance(600);
            Succeed(restored.DemolishRoom(id, restored.QuoteDemolition(id)));
            Check(Restore(restored).OperationFor(id) == null, d.Id + " survived demolition.");
            checkedOut++;
        }
        Console.WriteLine($"SHOP_CHECKOUTS {checkedOut} different shops settled and removed.");
    }

    private static void ShopStages()
    {
        var game = Mall();
        var room = Build(game, "bookshop", 7, 0);
        long late = game.ShopExtensionCost(room), before = game.World.CashMinor;
        Succeed(game.ExtendShopHours(room));
        Check(late > 0 && !game.ExtendShopHours(room).Success && game.World.CashMinor == before - late &&
            Restore(game).ShopCloseHour(room) == 24, "Late shift duplicated, free or lost.");
        Succeed(game.SetStaff(room, 0));
        game.Advance(3900);
        Check(game.RetailOrders.Count == 0, "Unstaffed shop admitted shoppers.");
        Succeed(game.SetStaff(room, 1));
        Until(game, () => game.RetailOrders.Any(o => o.Status == FoodOrderStatus.Browsing), 18000, "Never browsed.");
        var browse = game.RetailOrders.Single(o => o.Status == FoodOrderStatus.Browsing);
        Check(game.Occupancy(room) == 1 && game.RetailPerformanceFor(room)!.Browsing == 1 &&
            !game.World.Ledger.Any(e => e.Category == "Sales.Shop"), "Premature sale or missing browser.");
        var cancelled = Restore(game);
        Succeed(cancelled.SetOpen(room, false));
        cancelled = Restore(cancelled);
        cancelled.Advance(1000);
        Check(!cancelled.World.Ledger.Any(e => e.Category is "Sales.Shop" or "Operations.Goods") &&
            cancelled.RetailOrders.Single().Status == FoodOrderStatus.Abandoned, "Closure took money.");
        var removed = Restore(game);
        Succeed(removed.DemolishRoom(room, removed.QuoteDemolition(room)));
        removed = Restore(removed);
        removed.Advance(900);
        Check(!removed.World.Ledger.Any(e => e.Category is "Sales.Shop" or "Operations.Goods"), "Demolition took money.");
        var twin = Restore(game);
        int delta = (int)(browse.BrowseUntil - game.Tick);
        game.Advance(delta); twin.Advance(delta);
        Check(twin.Serialize() == game.Serialize(), "Reload changed purchase decision.");
        Until(game, () => game.RetailOrders.Any(o => o.Status == FoodOrderStatus.Serving), 12000, "No service.");
        var serving = game.RetailOrders.Single(o => o.Status == FoodOrderStatus.Serving);
        Succeed(game.SetStaff(room, 0)); game.Step();
        Check(game.RetailQueueCount(room) == 1, "Staff cut failed to queue an unpaid customer.");
        game = Restore(game);
        Succeed(game.SetStaff(room, 1)); Succeed(game.SetPrice(room, 99999)); game.Step();
        var active = Restore(game);
        game.Advance(serving.AgreedServiceSeconds); active.Advance(serving.AgreedServiceSeconds);
        Check(game.Serialize() == active.Serialize() && game.World.Ledger.Single(e => e.Category == "Sales.Shop").AmountMinor ==
            serving.AgreedPriceMinor, "Changed or repeated a frozen quote.");
        game.Advance((int)(86400 - game.ClockOriginSeconds - game.Tick));
        Check(Restore(game).ShopCloseHour(room) == 22, "Late shift repeated the following day.");
    }

    private static void ShopHouseholds()
    {
        var g = Mall();
        var home = Build(g, "studio", 7, 0);
        Build(g, "service-room", 12, 0);
        g.Advance(18 * 3600 + 3300 - g.ClockOriginSeconds);
        var members = g.TenantFor(home)!.MemberIds;
        var a = Build(g, "clothing-store", 18, 0);
        var b = Build(g, "clothing-store", 28, 0);
        Succeed(g.SetPrice(b, 5200));
        Check(g.OperationFor(a)!.PriceMinor == 4900, "Room prices leaked across instances.");
        g.Advance(4200);
        var paid = g.RetailOrders.Where(o => members.Contains(o.PersonId) && o.Status == FoodOrderStatus.Completed).ToArray();
        Check(paid.Length == 1 && paid.Sum(o => o.AgreedPriceMinor) <= Rules.Wallets.ResidentAllowanceMinor,
            $"Household bought {paid.Length} duplicate baskets.");
        Succeed(g.DemolishRoom(a, g.QuoteDemolition(a)));
        Succeed(g.DemolishRoom(b, g.QuoteDemolition(b)));
        g = Restore(g);
        g.Advance(86400 - 4200);
        Build(g, "clothing-store", 18, 0);
        g.Advance(4200);
        Check(g.TenantFor(home)!.MemberIds.SequenceEqual(members) &&
            g.RetailOrders.All(o => !members.Contains(o.PersonId)), "Demolition or load reset household apparel demand.");
    }

    private static void ShopAccess()
    {
        foreach (var location in Locations.Locations)
        {
            var tower = new GameSession(Catalog, Rules, Locations, location.Id, sandbox: true);
            Succeed(tower.BuildLobby(0, 0, 6, 1));
            foreach (var shop in Catalog.Definitions.Where(d => d.Local == null && d.Shop != null))
                Check(tower.ValidateRoom(shop.Id, 8, 0).Success, $"{shop.Id} incorrectly restricted in {location.Id}.");
        }
        var g = Mall();
        Succeed(g.BuildFloorSpan(1, 0, 26));
        long id = Build(g, "stationery", 10, 1);
        g.Advance(3600);
        Check(!g.IsAccessible(id) && g.RetailOrders.Count == 0, "Inaccessible specialist store took reservations.");
        Succeed(g.Transport.BuildStair(0, 6, Rules.StairCostMinor));
        Succeed(g.SetPrice(id, Rules.Wallets.VisitorBudgetMinor + 1));
        g.Advance(3600);
        Check(g.IsAccessible(id) && !g.AffordableForVisitor(id) && g.RetailOrders.Count == 0,
            "An inaccessible or unaffordable order was accepted.");
        Succeed(g.SetPrice(id, Rules.For("stationery")!.PriceMinor));
        Until(g, () => g.RetailOrders.Any(o=>o.Status == FoodOrderStatus.Completed), 12000,
            "Connected upper sales floor never checked out.");
        g.Advance(19*3600 + 59*60 - g.ClockOriginSeconds - (int)g.Tick);
        var extended = Restore(g);
        Succeed(extended.ExtendShopHours(id));
        g.Advance(3600); extended.Advance(3600);
        Check(g.OperatingWarning(id) == "Outside opening hours" && extended.OperatingWarning(id) == "Operating" &&
            g.PresentationFor(id)!.State == RoomVisualState.Closed && extended.PresentationFor(id)!.State != RoomVisualState.Closed,
            "Extended trading did not affect the service window.");
    }

    private static void HouseholdBasketLimit()
    {
        var g = Mall();
        var home = Build(g, "studio", 7, 0);
        g.Advance(18 * 3600 + 3300 - g.ClockOriginSeconds);
        var members = g.TenantFor(home)!.MemberIds;
        Build(g, "shop", 12, 0);
        Build(g, "clothing-store", 20, 0);
        g.Advance(4200);
        var purchases = g.RetailOrders.Where(o => members.Contains(o.PersonId) && o.Status == FoodOrderStatus.Completed).ToArray();
        Check(purchases.Length == 1 && purchases.Sum(p=>p.AgreedPriceMinor) <= Rules.Wallets.ResidentAllowanceMinor,
            "Overlapping personal wallets spent one household allowance twice across two needs.");
    }

    private static void ShopBalance()
    {
        // A short, fixed-seed comparison. Count actual transactions and
        // operating postings, including midnight payroll, from identical starts.
        foreach (var (name, tenant, count) in new (string, string, int)[]
            { ("mixed","",0), ("residential","studio",5), ("office","office",4), ("visitors","hotel-room",8),
              ("solo","",0), ("pair","",0) })
        {
            var g = Mall();
            Build(g, "service-room", 7, 0);
            if (name == "mixed")
            {
                Build(g, "office", 42, 0); Build(g, "studio", 48, 0); Build(g, "hotel-room", 52, 0);
            }
            for (int j = 0; j < count; j++) Build(g, tenant, 42 + j * 7, 0);
            var ids = new List<long> { Build(g, "stationery", 11, 0) };
            if (name == "pair") ids.Add(Build(g, "stationery", 15, 0));
            if (name != "solo" && name != "pair")
            {
                ids.Add(Build(g, "supermarket", 15, 0));
                ids.Add(Build(g, "bookshop", 27, 0));
                ids.Add(Build(g, "watch-boutique", 34, 0));
            }
            var sw = Stopwatch.StartNew();
            int peak = 0;
            for (int hour = 0; hour < 24; hour++) { g.Advance(3600); peak = Math.Max(peak,g.PhysicalPopulation); }
            sw.Stop();
            var perf = ids.Select(id => g.RetailPerformanceFor(id)!).ToArray();
            int sales = g.World.Ledger.Count(e => e.Category == "Sales.Shop");
            Check(sales > 0 && g.World.Ledger.Count(e => e.Category == "Operations.Goods") == sales &&
                perf.Sum(p => p.RevenueMinor) == g.World.Ledger.Where(e => e.Category == "Sales.Shop").Sum(e => e.AmountMinor),
                "Retail postings failed to reconcile.");
            Check(Restore(g).Serialize() == g.Serialize(), "Mixed tower reload changed the simulation.");
            long opportunities = g.CustomerDemand.Single(d => d.Model == "Shop").Attempts;
            if (name is "solo" or "pair") Check(opportunities == 96 && sales <= opportunities, "Duplicated street demand.");
            Console.WriteLine($"SHOP_BALANCE {name} peak {peak}, {opportunities} opportunities, {sales} sales, " +
                $"room sales [{string.Join(',',perf.Select(p=>p.Completed))}], revenue {perf.Sum(p => p.RevenueMinor)}, " +
                $"goods {perf.Sum(p => p.GoodsMinor)}, expenses {perf.Sum(p => p.ExpensesMinor)}, " +
                $"net {perf.Sum(p => p.OperatingProfitMinor)}, {sw.ElapsedMilliseconds}ms");
        }
    }
}
