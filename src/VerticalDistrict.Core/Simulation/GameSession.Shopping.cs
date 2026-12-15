namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    // One small per-buyer index over completed receipts. Its keys are person
    // IDs, never room IDs. Closing or removing a shop cannot renew demand.
    private sealed record PurchaseMemory(long Tick, long Amount, string Need, long Next, bool Luxury);
    private readonly Dictionary<long, List<PurchaseMemory>> _shoppingHistory = new();

    private ShopProfile? Merchandise(string productId)
    {
        if (Rules.ProductFor(productId)?.Model != "Shop") return null;
        return World.Catalog.TryGet(productId, out var item) && item?.Shop is { } shop
            ? shop : World.Catalog.Get("shop").Shop;
    }

    private static string NeedFor(ShopProfile shop, string productId) =>
        productId == "shop-gifts" ? "gifts" : shop.Need;

    private void RememberPurchase(long personId, string productId, long price, long tick)
    {
        // Departing street customers have one journey and never get recycled IDs.
        if (!RetainsWallet(personId) && _people.GetValueOrDefault(personId)?.Role != "Guest") return;
        if (Merchandise(productId) is not { } shop) return;
        long next = tick + shop.CooldownHours * 3600L;
        if (next <= Tick && tick < Tick - (Tick + ClockOriginSeconds) % 86400) return;
        if (!_shoppingHistory.TryGetValue(personId, out var history)) _shoppingHistory[personId] = history = [];
        history.Add(new(tick, price, NeedFor(shop, productId), next, shop.Basket == "Luxury"));
    }

    // Receipts outlive the bounded order log and demolished rooms. Rebuild
    // once on load from the same numbered sale format used by OrderReceipt.
    private void RestoreShoppingHistory()
    {
        const string buyer = ", customer #";
        foreach (var e in World.Ledger)
        {
            if (e.Category != "Sales.Shop" || !e.Description.StartsWith("Order #", StringComparison.Ordinal)) continue;
            var text = e.Description.AsSpan();
            int split = text.IndexOf(buyer, StringComparison.Ordinal);
            if (split < 0) continue;
            text = text[(split + buyer.Length)..];
            int colon = text.IndexOf(": ", StringComparison.Ordinal);
            if (colon < 1 || !long.TryParse(text[..colon], out var personId)) continue;
            text = text[(colon + 2)..];
            int end = text.IndexOf(' ');
            if (end > 0) RememberPurchase(personId, text[..end].ToString(), e.AmountMinor, e.TimestampTicks);
        }
    }

    private void TrimShoppingHistory()
    {
        long today = Tick - (Tick + ClockOriginSeconds) % 86400;
        foreach (var id in _shoppingHistory.Keys.ToArray())
        {
            var list = _shoppingHistory[id];
            list.RemoveAll(p => p.Tick < today && p.Next <= Tick);
            if (list.Count == 0 || !RetainsWallet(id) && !_people.ContainsKey(id)) _shoppingHistory.Remove(id);
        }
    }

    // Personal wallets still pay the price. Members of one residential
    // assignment additionally share one shopping allowance and need clock.
    private bool ShoppingFundsAvailable(long id, string productId, long price)
    {
        if (Merchandise(productId) is not { } target) return true;
        var family = TenantForPerson(id) is { Kind: "Home" } tenant ? tenant.MemberIds :
            OwnershipForResident(id)?.ResidentIds;
        string need = NeedFor(target, productId);
        long left = family == null ? long.MaxValue : CurrentTuning.ResidentAllowanceMinor;
        long today = Tick - (Tick + ClockOriginSeconds) % 86400;
        foreach (long member in family ?? [id])
        {
            if (_shoppingHistory.TryGetValue(member, out var history))
                foreach (var item in history)
                {
                    if (item.Next > Tick && (item.Need == need || item.Luxury && target.Basket == "Luxury")) return false;
                    if (item.Tick >= today) left -= item.Amount;
                }
            if (member == id || FoodForPerson(member) is not { } hold ||
                hold.Status is FoodOrderStatus.Completed or FoodOrderStatus.Abandoned ||
                Merchandise(hold.ProductId) is not { } pending) continue;
            if (NeedFor(pending, hold.ProductId) == need || pending.Basket == "Luxury" && target.Basket == "Luxury") return false;
            left -= hold.AgreedPriceMinor;
        }
        return price <= left;
    }

    // This is a stable preference roll, independent of render timing, storefront
    // count, room ID and iteration order. A missed street attempt still advances
    // the demand cursor, even when no person was admitted.
    private static int Preference(long person, long occasion, string key)
    {
        unchecked
        {
            uint h = (uint)person * 2654435761u ^ (uint)occasion * 2246822519u;
            foreach (char c in key) h = (h ^ c) * 16777619u;
            h ^= h >> 16;
            return (int)(h % 100);
        }
    }

    private int ShoppingScore(RoomInstance room, long personId, string role, int originX, int originFloor)
    {
        var score = DemandFor(room.Id).Score;
        if (score <= 0 || World.Catalog.Get(room.DefinitionId).Shop is not { } shop) return score;
        var op = _operations[room.Id];
        string product = ProductForRoom(room.Id)!.Id;
        if (!ShoppingFundsAvailable(personId, product, op.PriceMinor)) return 0;
        var rule = Rules.For(room.DefinitionId)!;
        long occasion = role is "Customer" or "Tourist" ? Tick / 60 : Day;
        string need = NeedFor(shop, product);
        int appeal = shop.AppealPercent;
        bool local = role is "Owner" or "Resident";
        bool visitor = role is "Customer" or "Tourist" or "Guest";
        if (shop.HasTag("resident")) appeal += local ? 16 : -12;
        if (shop.HasTag("worker") && role == "Worker") appeal += 18;
        if (shop.HasTag("traveller"))
        {
            if (!visitor) return 0;
            if (role != "Customer") appeal += 15;
        }
        if (need == "takeaway") appeal += Hour is 7 or 8 or 9 or 12 or 13 or 17 or 18 ? 12 : -30;
        if (shop.Basket == "Luxury" && (op.Cleanliness < 80 || op.Condition < 80 || op.Staff < rule.Staff)) return 0;
        if (Preference(personId, occasion, need) >= appeal) return 0;
        int distance = Math.Abs(originX - room.X) + 4 * Math.Abs(originFloor - room.Floor);
        int wait = RetailQueueCount(room.Id) * rule.ServiceSeconds / Math.Max(1, op.Staff);
        int interest = Preference(personId, occasion, shop.Icon);
        int fit = 85 + interest / 4 + (local && shop.HasTag("household") ? 15 : 0)
            + (role == "Guest" && shop.HasTag("guest") ? 20 : 0);
        // Keep the original short, unqueued walk-in neutral for old towers.
        if (room.DefinitionId == "shop" && distance < 32 && wait == 0) return score;
        return Math.Clamp(score * fit / (100 + distance / 2 + wait / 5), 1, 100);
    }

    private bool WantsCheckout(FoodOrder order, BusinessRule rule)
    {
        var shop = World.Catalog.Get(rule.Id).Shop!;
        long reference = Math.Max(1, Rules.ProductFor(order.ProductId)!.PriceFor(rule));
        int over = (int)Math.Clamp((order.AgreedPriceMinor - reference) * 100 / reference, 0, 100);
        int wait = RetailQueueCount(order.RoomId) * rule.ServiceSeconds / Math.Max(1, _operations[order.RoomId].Staff);
        int expectation = shop.Basket == "Luxury" ? 3 : shop.Basket == "Premium" ? 2 : 1;
        int probability = 85 + shop.AppealPercent / 8 - over / 2 - wait * expectation / 12;
        return Preference(order.PersonId, order.CreatedAt, order.ProductId) < probability;
    }
}
