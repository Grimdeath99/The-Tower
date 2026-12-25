namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    // One finite allowance for each type of need, on the same wallet used for spending.
    private void FulfilNeed(FoodOrder order, string need) => FulfilNeed(order.PersonId,need,order.ProductId);

    private void FulfilNeed(long personId, string need, string productId)
    {
        if (!_wallets.TryGetValue(personId, out var wallet)) return;
        var prior = wallet.Dining is { } n && n.Day == Day ? n : new DiningNeeds(Day, false, false, false);
        _wallets[personId] = wallet with { Dining = new(Day, prior.Meal || need == "Meal",
            prior.Drink || need == "Drink" || productId == "breakfast-cafe-1",
            prior.Snack || need == "Snack") };
    }

    public bool DiningNeedMet(long personId, string need)
    {
        if (_wallets.GetValueOrDefault(personId)?.Dining is not { } n || n.Day != Day) return false;
        return need switch { "Drink" => n.Drink, "Snack" => n.Snack, _ => n.Meal };
    }

    private string? BreakNeed(string role) => (role, Hour) switch
    {
        ("Worker" or "Guest", 10) => "Drink",
        ("Worker" or "Guest", 14) => "Snack",
        ("Owner" or "Resident", 20) => "Snack",
        _ => null
    };

    // An optimistic bound using the actual public route in each direction.
    public static bool DiningVisitFits(long available, int travel, int wait, int preparation, int eating) =>
        (long)travel + wait + preparation + eating <= available;

    private sealed record VisitPlan(string Channel, int Seat, int Score);

    private VisitPlan? PlanDining(RoomInstance room, long personId, string role, RoomInstance origin, long remaining)
    {
        var venue = World.Catalog.Get(room.DefinitionId).Dining!;
        if (DiningNeedMet(personId, venue.Need)) return null;
        var there = Transport.PublicTripSeconds(origin.Floor, origin.X, room.Floor, room.X);
        var back = Transport.PublicTripSeconds(room.Floor, room.X, origin.Floor, origin.X);
        if (!there.HasValue || !back.HasValue) return null;
        int travel = there.Value + back.Value;
        int seat = FreeSeat(room.Id, venue);
        var op = _operations[room.Id];
        int ahead = LiveDining(room.Id).Count(o => o.Status is FoodOrderStatus.Traveling or FoodOrderStatus.Queued);
        long due = op.KitchenNext - Tick * venue.PrepPerHour;
        int wait = (int)((Math.Max(0, due) + ahead * 3600L + venue.PrepPerHour - 1) / venue.PrepPerHour);
        bool table = venue.Mode == "Table";
        if (table) wait += 30;
        if (there.Value >= Rules.Management.FoodPatienceSeconds || wait >= Rules.Management.FoodPatienceSeconds) return null;
        int prep = ProductServiceSeconds(room.Id) + HandoffSeconds(table);
        int seatedSeconds = Math.Max(0, venue.CycleMinutes * 60 - ClearSeconds - (table ? prep : 0));
        bool canSit = seat >= 0 && DiningVisitFits(remaining, travel, wait, prep, seatedSeconds);
        int taste = Preference(personId, Day, room.DefinitionId);
        bool sit = canSit && (venue.Mode != "Mixed" || taste >= (role == "Worker" ? 65 : 28));
        if (!sit && (venue.Mode is "Counter" or "Table" || !DiningVisitFits(remaining, travel, wait, prep, 0))) return null;
        int appeal = 85 + taste / 4 + (venue.HasTag(role) ? 12 : 0);
        if (venue.Need == "Meal" && Hour is 11 or 12 or 13 or 18 or 19) appeal += 12;
        if (venue.Need == "Drink" && Hour < 11) appeal += 10;
        if (venue.Need == "Snack" && Hour is >= 14 and < 18) appeal += 12;
        int interest = DemandFor(room.Id).Score * appeal / (100 + travel / 8 + wait / 12 + prep / 80);
        return new(sit ? "DineIn" : "Pickup", sit ? seat : -1, Math.Clamp(interest, 0, 100));
    }

    private int FoodFit(RoomInstance room, long personId, string role, RoomInstance origin, long available, string? need)
    {
        var profile = World.Catalog.Get(room.DefinitionId).Dining;
        if (need != null && (profile?.Need ?? "Meal") != need) return 0;
        if (profile == null) return DiningNeedMet(personId, "Meal") ? 0 : DemandFor(room.Id).Score;
        return PlanDining(room, personId, role, origin, available)?.Score ?? 0;
    }

    private long BreakBudget(PersonState person) => person.Role == "Worker"
        ? Math.Min((!_legacyTiming && Hour is 11 or 12 ? 45 : 30) * 60, person.ActionAt - Tick) : person.ActionAt - Tick;

    // Extra walk-ins form a single shared pool. The number of built kitchens
    // cannot multiply demand. No additional random draws in pre-expansion towers.
    private void DiningRush()
    {
        int interval = Hour is 8 or 12 or 13 or 18 or 19 ? 2 : 4;
        if (Minute % interval != 0 || Minute % 10 == 0) return;
        var venues = World.Rooms.Where(r => ExternalDemand(r.Id) && World.Catalog.Get(r.DefinitionId) is { Dining: not null, Local: null }).ToArray();
        if (venues.Length == 0) return;
        var need = Hour switch
        {
            6 or 7 or 8 or 9 or 10 => "Drink",
            14 or 15 or 16 or 21 or 22 => "Snack",
            _ => "Meal"
        };
        CountCandidate();
        var pool = venues.Where(r => World.Catalog.Get(r.DefinitionId).Dining!.Need == need &&
            Ready(r, _operations[r.Id], Rules.For(r.DefinitionId)!)).ToArray();
        if (ChooseCustomerDestination(pool.Length == 0 ? venues : pool) is { } selected)
            Spawn(selected, "Customer", Rules.For(selected.DefinitionId)!.VisitSeconds);
    }
}
