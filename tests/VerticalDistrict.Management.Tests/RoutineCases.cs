using System.Text.Json.Nodes;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

public static partial class Program
{
    private static void MissedMoveIn()
    {
        var (game, room) = TenantTower("office");
        game.Advance(300);
        Check(game.TenantFor(room) is { } initial && initial.MemberIds.Length == 8
            && game.Occupancy(room) == 0, "No first appointment.");
        Succeed(game.Transport.SetBankOutOfService(1, true));
        game.Advance(4000);
        Check(game.TenantFor(room) == null && game.ReservedCapacity(room) == 0
            && !game.World.Ledger.Any(e => e.Category == "Lease.Office"), "A failed first move-in retained its claim.");
        game = Restore(game);
        Succeed(game.Transport.SetBankOutOfService(1, false));
        Until(game, () => game.Occupancy(room) == 8, 86400, "Restored access never attracted a new company.");
        Check(game.Tenants.Count == 2, "The original failed agreement was billed or duplicated.");
    }

    private static void ParkingVisit()
    {
        var game = new GameSession(Catalog, Rules, Locations, sandbox: true);
        Succeed(game.BuildLobby(0, 0, 6, 1));
        Succeed(game.BuildFloorSpan(-1, 0, 20));
        long lot = Build(game, "parking", 6, -1);
        long cafe = Build(game, "cafe", 14, 0);
        Succeed(game.Transport.InstallBank(new BankDefinition(1, 18, -1, 0, [-1, 0], Capacity: 4), Rules.ElevatorCostMinor));
        Until(game, () => game.People.Any(p => p.Role == "Driver" && game.OutingFor(p.Id)?.DestinationRoomId == cafe),
            7200, "No motorist walked to the café.");
        var person = game.People.First(p => p.Role == "Driver" && game.OutingFor(p.Id)?.DestinationRoomId == cafe);
        var order = game.FoodOrders.Single(o => o.PersonId == person.Id);
        long start = game.WalletBalance(person.Id)!.Value;
        Check(game.ReservedCapacity(lot) > game.Occupancy(lot), "A driver's temporary absence released the parking space.");
        Check(game.PresentationFor(lot) is { } view && view.Workload > view.VisitorsInside
            && view.Occupants.All(p => p.Id != person.Id), "Shopping driver duplicated or parked vehicle disappeared.");
        game = Restore(game);
        Until(game, () => game.OutingFor(person.Id) == null, 3000, "The driver did not return to the car.");
        Check(game.WalletBalance(person.Id) == start - order.AgreedPriceMinor &&
            game.People.Single(p => p.Id == person.Id).RoomId == lot, "The café did not settle once.");
        game = Restore(game);
        Succeed(game.SetPrice(lot, 0));
        Until(game, () => !game.People.Any(p => p.Id == person.Id), 14400, "Driver failed to depart.");
        Check(game.World.Ledger.Single(e => e.Category == "Parking.Departure" &&
            e.Description.EndsWith($"#{person.Id}.")).AmountMinor == Rules.For("parking")!.PriceMinor,
            "The original quote did not survive the driver's café payment.");
    }

    private static void ServiceBreak()
    {
        var game = InhabitedScenario.Create(Catalog, Rules, Locations);
        game.Advance(7 * 3600);
        Until(game, () => game.People.Any(p => p.Role == "Worker" && p.Activity == PersonActivity.Visiting &&
            game.OutingFor(p.Id) is { Purpose: "Restroom", Returning: false }), 3600, "No physical restroom visit.");
        var worker = game.People.First(p => p.Role == "Worker" && p.Activity == PersonActivity.Visiting &&
            game.OutingFor(p.Id) is { Purpose: "Restroom", Returning: false });
        var origin = game.OutingFor(worker.Id)!.OriginRoomId;
        Check(game.PresentationFor(worker.RoomId).Capacity == Rules.Wallets.RestroomCapacity
            && game.RoomForPerson(worker.Id)?.Room.Id == worker.RoomId
            && game.PresentationFor(origin).Occupants.All(p => p.Id != worker.Id), "Worker counted in two rooms.");
        Check(game.FacilityCapacity(worker.RoomId) == Rules.Wallets.RestroomCapacity &&
            game.Occupancy(worker.RoomId) <= game.FacilityCapacity(worker.RoomId)
            && game.ReservedCapacity(origin) == 8 && game.Occupancy(origin) < 8, "Absence or capacity counted twice.");
        var saved = game.Serialize();
        var invalid = JsonNode.Parse(saved)!;
        invalid["population"]!["outings"]![0]!["originRoomId"] = worker.RoomId;
        try { GameSession.Deserialize(Catalog, Rules, Locations, invalid.ToJsonString()); throw new Exception("Forged assignment accepted."); }
        catch (SaveValidationException) { }
        game = Restore(game);
        Succeed(game.SetOpen(worker.RoomId, false));
        Until(game, () => game.OutingFor(worker.Id) == null, 900, "Restroom closure stranded a worker.");
        Check(game.People.Single(p => p.Id == worker.Id).RoomId == origin &&
            game.World.Ledger.All(e => e.EntityId != worker.RoomId || e.AmountMinor <= 0),
            "Free visit produced a receipt or lost an office assignment.");
    }

    private static void BreakDisplacement()
    {
        var game = InhabitedScenario.Create(Catalog, Rules, Locations);
        game.Advance(4 * 3600);
        Until(game, () => game.FoodOrders.Any(o => o.MemberVisit && o.Status == FoodOrderStatus.Serving),
            3600, "No worker went to lunch.");
        var order = game.FoodOrders.First(o => o.MemberVisit && o.Status == FoodOrderStatus.Serving);
        var office = game.OutingFor(order.PersonId)!.OriginRoomId;
        var quote = game.QuoteDemolition(office);
        Succeed(game.DemolishRoom(office, quote));
        game = Restore(game);
        Check(game.FoodOrders.Single(o => o.Id == order.Id).Status == FoodOrderStatus.Abandoned
            && game.OutingFor(order.PersonId) == null && game.RegisteredPopulation == 0,
            "An ended assignment retained a break or purchase.");
        Until(game, () => !game.People.Any(p => p.Id == order.PersonId), 1800, "A displaced worker never reached the lobby.");
        Check(game.World.Ledger.All(e => !e.Description.StartsWith($"Order #{order.Id},")), "Abandoned meal settled.");
    }
}
