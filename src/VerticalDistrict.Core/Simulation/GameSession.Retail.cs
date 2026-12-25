namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    private readonly SortedDictionary<long, string> _selectedProducts = new();
    private readonly SortedDictionary<string, RetailDemandState> _customerDemand = new(StringComparer.Ordinal)
    {
        ["Food"] = new("Food", 0, 0, 0), ["Shop"] = new("Shop", 0, 0, 0)
    };

    public IReadOnlyList<FoodOrder> RetailOrders => _foodOrders.Values.Where(order => OrderModel(order) == "Shop").ToArray();
    public IReadOnlyList<RetailDemandState> CustomerDemand => _customerDemand.Values.ToArray();
    public int RetailQueueCount(long roomId) => _foodOrders.Values.Count(order => order.RoomId == roomId && order.Status == FoodOrderStatus.Queued);
    private string? OrderModel(FoodOrder order) => Room(order.RoomId) is { } room ? Rules.For(room.DefinitionId)?.Model : null;
    public ProductRule? ProductForRoom(long roomId)
    {
        if (Room(roomId) is not { } room || Rules.For(room.DefinitionId)?.Model is not ("Food" or "Shop")) return null;
        return _selectedProducts.TryGetValue(roomId, out var id) ? Rules.ProductFor(id) : Rules.DefaultProductForFacility(room.DefinitionId);
    }
    private ProductRule? OfferedProduct(long roomId, string? productId)
    {
        var selected = ProductForRoom(roomId);
        if (productId == null) return selected;
        return selected != null && Room(roomId) is { } room
            ? Rules.ProductsForFacility(room.DefinitionId).FirstOrDefault(p => p.Id == productId) : null;
    }
    public long ProductSuggestedPrice(long roomId, string? productId = null)
        => OfferedProduct(roomId, productId) is { } product ? product.PriceFor(Rules.For(Room(roomId)!.DefinitionId)!) : 0;
    public int ProductServiceSeconds(long roomId, string? productId = null)
        => OfferedProduct(roomId, productId) is { } product ? product.ServiceSecondsFor(Rules.For(Room(roomId)!.DefinitionId)!) : 0;
    public int ProductDemandMultiplier(long roomId) => ProductForRoom(roomId) is { } product
        ? checked(product.DemandPercent * (Hour is >= 11 and < 14 ? product.LunchDemandPercent : 100) / 100) : 100;

    public CommandResult SetProduct(long roomId, string productId)
    {
        if (string.IsNullOrWhiteSpace(productId) || !_operations.TryGetValue(roomId, out var op) || OfferedProduct(roomId, productId) is not { } product)
            return new(false, "Select an offering supported by this food venue or shop.");
        var suggested = product.PriceFor(Rules.For(Room(roomId)!.DefinitionId)!);
        _selectedProducts[roomId] = product.Id;
        SetOp(op with { PriceMinor = suggested });
        return new(true, "Offering and its suggested asking price applied. Accepted purchases keep their product, price and service duration.");
    }

    public RetailPerformance? RetailPerformanceFor(long roomId)
    {
        if (ProductForRoom(roomId) == null) return null;
        var orders = _foodOrders.Values.Where(order => order.RoomId == roomId).ToArray();
        var serving = orders.Count(order => order.Status == FoodOrderStatus.Serving);
        var op = _operations[roomId]; var rule = Rules.For(Room(roomId)!.DefinitionId)!;
        var slots = op.Open && op.Staff >= rule.Staff ? op.Staff : 0;
        long revenue = 0, expenses = 0, goods = 0;
        foreach (var entry in World.Ledger.Where(entry => entry.EntityId == roomId))
        {
            if (entry.Category is "Operations.Goods" or "Operations.Ingredients") goods = checked(goods - entry.AmountMinor);
            var kind = FinanceClassification.Classify(entry.Category, entry.AmountMinor);
            if (kind == FinancialFlowKind.OperatingRevenue) revenue = checked(revenue + entry.AmountMinor);
            else if (kind == FinancialFlowKind.OperatingExpense) expenses = checked(expenses - entry.AmountMinor);
        }
        return new(roomId, orders.Length, orders.Count(order => order.BrowseUntil > 0 || order.QueuedAt > 0 || order.Status == FoodOrderStatus.Completed),
            orders.Count(order => order.Status == FoodOrderStatus.Completed), orders.Count(order => order.Status == FoodOrderStatus.Abandoned),
            orders.Count(order => order.Status == FoodOrderStatus.Traveling), orders.Count(order => order.Status == FoodOrderStatus.Queued),
            serving, slots, slots == 0 ? 0 : Math.Min(1, (double)serving / slots), revenue, expenses)
            { Browsing = orders.Count(o => o.Status == FoodOrderStatus.Browsing), GoodsMinor = goods };
    }

    public int CustomerArrivalInterval(string model) => Rules.Businesses.Where(rule => rule.Model == model)
        .Select(rule => rule.ArrivalIntervalSeconds).DefaultIfEmpty(86400).Min();

    public bool HasRestroomService(long roomId)
    {
        if (Room(roomId) is not { } target || Rules.For(target.DefinitionId)?.Model != "Food") return false;
        int right = target.X + World.RoomWidth(target);
        foreach (var room in World.Rooms)
        {
            if (room.DefinitionId != "public-restroom" || room.Floor != target.Floor) continue;
            var gap = Math.Max(room.X - right, target.X - room.X - World.RoomWidth(room));
            if (gap <= 6 && World.Covers(target.Floor, Math.Min(target.X, room.X), Math.Max(target.X, room.X) + 1)
                && _operations.TryGetValue(room.Id, out var op) && !op.Dirty
                && Ready(room, op, Rules.For(room.DefinitionId)!)) return true;
        }
        return false;
    }

    private void UpdateCustomerDemand()
    {
        DiningRush();
        ServiceCustomer();
        LeisureCustomer();
        CinemaArrivals();
        foreach (var model in new[] { "Food", "Shop" })
        {
            var cursor = _customerDemand[model];
            if (Tick < cursor.NextAttemptTick) continue;
            var rooms = World.Rooms.Where(room => ExternalDemand(room.Id) && Rules.For(room.DefinitionId)?.Model == model && LocalRoomCatalog.Find(room.DefinitionId) == null).OrderBy(room => room.Id).ToArray();
            if (rooms.Length == 0) continue;
            _customerDemand[model] = new(model, Tick, checked(Tick + CustomerArrivalInterval(model)), checked(cursor.Attempts + 1));
            CountCandidate();
            if (ChooseCustomerDestination(rooms) is { } selected) Spawn(selected, "Customer", Rules.For(selected.DefinitionId)!.VisitSeconds);
            else if (rooms.All(r => !IsAccessible(r.Id))) NoteBlock(rooms[0].Id, "No public route from an open lobby.");
        }
    }

    private RoomInstance? ChooseCustomerDestination(IEnumerable<RoomInstance> rooms, RoomInstance? terminal = null)
    {
        var origin = terminal ?? Entrance;
        if (origin == null) return null;
        var eligible = rooms.Where(r => ExternalDemand(r.Id)).Select(room => (Room: room, Rule: Rules.For(room.DefinitionId)!))
            .Where(candidate => Ready(candidate.Room, _operations[candidate.Room.Id], candidate.Rule)
                && CanAffordVisit(_nextPersonId, candidate.Room))
            .Select(candidate => (candidate.Room, candidate.Rule.Model, Free: candidate.Rule.Capacity - ReservedCapacity(candidate.Room.Id)))
            .Where(candidate => candidate.Free > 0).ToArray();
        if (eligible.Length == 0) return null;
        string role = terminal == null ? "Customer" : "Tourist";
        long personId = _nextPersonId;
        var scores = new int[eligible.Length];
        EvaluateDemand(eligible.Length, (reader, i) =>
        {
            var (room, model, _) = eligible[i];
            scores[i] = model == "Shop"
                ? reader.ShoppingScore(room, personId, role, origin.X, origin.Floor)
                : reader.FoodFit(room, personId, role, origin, 3 * 3600, null);
        });
        // Preserve the original draw order. Only Spawn can reserve and charge.
        var choices = eligible.Select((candidate, i) => (candidate.Room, Score: scores[i], candidate.Free))
            .Where(candidate => candidate.Score > 0).OrderBy(candidate => candidate.Room.Id).ToArray();
        if (choices.Length == 0 || RandomValue() % 100 >= choices.Max(candidate => candidate.Score)) return null;
        if (choices.Length == 1) return choices[0].Room;
        var total = choices.Sum(candidate => checked(candidate.Score * candidate.Free));
        var draw = (long)RandomValue() % total;
        foreach (var candidate in choices)
        {
            draw -= candidate.Score * candidate.Free;
            if (draw < 0) return candidate.Room;
        }
        return choices[^1].Room;
    }
}
