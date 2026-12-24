using System.Text.Json;
using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class WalletCases
{
    internal static void Register(Action<string, Action> test, ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
    {
        static void Check(bool success, string detail) { if (!success) throw new InvalidOperationException(detail); }
        static void Buy(CommandResult result) => Check(result.Success, result.Message);
        static void Until(GameSession game, Func<bool> done, int seconds = 18000)
        {
            for (int i = 0; i < seconds && !done(); i++) game.Step();
            Check(done(), "Timed out waiting for the scheduled visit.");
        }
        GameSession New(WalletTuning tuning)
        {
            var json = JsonSerializer.SerializeToNode(rules, SimulationRules.JsonOptions)!;
            json["wallets"] = JsonSerializer.SerializeToNode(tuning, SimulationRules.JsonOptions);
            var game = new GameSession(catalog, SimulationRules.Load(json.ToJsonString(), catalog), locations, sandbox: true);
            Buy(game.BuildRoom("lobby", 0, 0));
            return game;
        }
        long Add(GameSession game, string kind, int x, int floor = 0)
        {
            var result = game.BuildRoom(kind, x, floor);
            Buy(result);
            return result.EntityId!.Value;
        }
        GameSession Resume(GameSession game) => GameSession.Deserialize(catalog, rules, locations, game.Serialize());

        test("Wallet: rejected quotes reserve no capacity, a lower price attracts the same demand stream", () =>
        {
            var request = rules.For("shop")!.PriceMinor;
            var game = New(rules.Wallets with { VisitorBudgetMinor = request - 1 });
            var shop = Add(game, "shop", 8);
            game.Advance(4 * 3600);
            Check(game.RetailOrders.Count == 0 && !game.AffordableForVisitor(shop) && game.People.Count == 0
                && game.World.Ledger.All(e => e.Category is not ("Sales.Shop" or "Operations.Goods")),
                "An unaffordable quote consumed money, goods or a service slot.");
            var restored = Resume(game);
            Check(!restored.AffordableForVisitor(shop), "Reload silently increased the external budget.");
            Buy(restored.SetPrice(shop, request - 1));
            Until(restored, () => restored.RetailOrders.Any(o => o.Status == FoodOrderStatus.Serving));
            var order = restored.RetailOrders.First(o => o.Status == FoodOrderStatus.Serving);
            Check(restored.WalletBalance(order.PersonId) == request - 1, "The service hold was treated as payment.");
            restored.Advance(checked((int)(order.CompletesAt - restored.Tick)));
            Check(restored.WalletBalance(order.PersonId) == 0, "The customer was not debited the agreed amount exactly once.");
            var cost = (request * rules.Wallets.GoodsPercent + 99) / 100;
            Check(restored.World.Ledger.Single(e => e.Category == "Operations.Goods").AmountMinor == -cost
                && restored.OperationFor(shop)!.CostsMinor == cost && restored.TodayProfitMinor == request - 1 - cost,
                "Product cost or daily margin did not match the ledger.");
            Check(Resume(restored).Serialize() == restored.Serialize(), "Loading rerolled the spent wallet.");
            void Reject(Action<JsonObject> tamper)
            {
                var node = JsonNode.Parse(restored.Serialize())!;
                tamper(node["population"]!["wallets"]!["accounts"]![0]!.AsObject());
                try { GameSession.Deserialize(catalog, rules, locations, node.ToJsonString()); }
                catch (SaveValidationException) { return; }
                throw new InvalidOperationException("Tampering with an exhausted wallet was accepted.");
            }
            Reject(w => w["balanceMinor"] = 1);
            Reject(w => w["receipts"] = new JsonArray());
            Reject(w => w["personId"] = 99999);
            Reject(w => w["admissionQuoteMinor"] = 4);
        });
        test("Wallet: cancelling an accepted service order releases personal spending without a goods charge", () =>
        {
            var game = New(rules.Wallets);
            var room = Add(game, "shop", 8);
            Until(game, () => game.RetailOrders.Any(o => o.Status == FoodOrderStatus.Serving));
            var buyer = game.RetailOrders.First(o => o.Status == FoodOrderStatus.Serving).PersonId;
            // Schema 9 had no wallet. An accepted order must survive without an extra
            // payment, even if the arriving customer's new configured budget is zero.
            var old = JsonNode.Parse(game.Serialize())!.AsObject();
            old["schemaVersion"] = 9;
            old.Remove("population");
            var tight = New(rules.Wallets with { VisitorBudgetMinor = 0 }).Rules;
            var migrated = GameSession.Deserialize(catalog, tight, locations, old.ToJsonString());
            var quote = game.RetailOrders.Single(o => o.PersonId == buyer);
            Check(migrated.WalletBalance(buyer) == quote.AgreedPriceMinor, "Legacy order lost its existing commitment.");
            migrated.Advance(checked((int)(quote.CompletesAt - migrated.Tick)));
            Check(migrated.WalletBalance(buyer) == 0 && migrated.World.Ledger.Count(e => e.Category == "Sales.Shop") == 1
                && Resume(migrated).Serialize() == migrated.Serialize(), "A legacy order lost or repeated its single payment.");
            Buy(game.SetOpen(room, false));
            game.Step();
            Check(game.WalletBalance(buyer) == rules.Wallets.VisitorBudgetMinor
                && game.World.Ledger.All(e => e.Category is not ("Operations.Goods" or "Sales.Shop")),
                "An abandoned purchase was debited.");
        });
        test("Wallet: housing, employer and purchase limits are independent of discretionary funds", () =>
        {
            var game = New(rules.Wallets with { HouseholdRentLimitMinor = 0, CompanyRentLimitMinor = 0, PurchaseLimitMinor = 0 });
            Add(game, "studio", 7);
            Add(game, "office", 13);
            Add(game, "condo", 20);
            game.Advance(12 * 3600);
            Check(game.Tenants.Count == 0 && game.Ownerships.Count == 0, "An unfunded contract was accepted.");
        });
        test("Wallet: parking freezes a funded quote across saves and settles that quote on demolition", () =>
        {
            var game = New(rules.Wallets);
            Buy(game.World.BuildFloor(-1));
            long parking = Add(game, "parking", 6, -1);
            Buy(game.Transport.InstallBank(new BankDefinition(1, 27, -1, 0, [-1, 0], 12), rules.ElevatorCostMinor));
            Until(game, () => game.Occupancy(parking) > 0);
            var id = game.People.First(p => p.Role == "Driver" && p.Activity == PersonActivity.Visiting).Id;
            Buy(game.SetPrice(parking, 0));
            var restored = Resume(game);
            var quote = restored.QuoteDemolition(parking);
            Buy(restored.DemolishRoom(parking, quote));
            var cost = rules.For("parking")!.PriceMinor;
            Check(restored.WalletBalance(id) == rules.Wallets.VisitorBudgetMinor - cost &&
                restored.World.Ledger.Single(e => e.Category == "Parking.Departure").AmountMinor == cost,
                "Parking was not settled at its original funded price.");
            Check(Resume(restored).Serialize() == restored.Serialize(), "Settled parking wallet failed to round-trip.");
        });
    }
}
