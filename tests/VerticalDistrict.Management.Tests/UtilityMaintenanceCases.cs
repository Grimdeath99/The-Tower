using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

public static partial class Program
{
    private static void UtilityPartsWork()
    {
        var game = new GameSession(Catalog, Rules, Locations, sandbox: true);
        Build(game, "lobby", 0, 0);
        long depot = Build(game, "maintenance-shop", 8, 0);
        long store = Build(game, "spare-parts-store", 16, 0);
        long target = Build(game, "ventilation-unit", 42, 0);
        game.Advance(61);
        Check(game.InventoryFor(store).Stored == 20 && game.UtilityExpenseTodayMinor > 0, "Opening stores or electricity charges.");
        Succeed(game.RequestUtilityRepair(target));
        Check(!game.RequestUtilityRepair(target).Success && game.ServiceTasks.Count(t => t.RoomId == target) == 1
            && game.InventoryFor(store).Stored == 20, "Duplicate repair or a kit consumed before dispatch.");
        var assigned = game.RoomCareFor(target)!;
        Check(assigned.DepotRoomId == depot && !assigned.KitUsed, "A repair crew must bring the kit to the room.");
        Until(game, () => game.RoomCareFor(target)?.Status == ServiceTaskStatus.InProgress, 300, "Crew did not arrive.");
        var work = game.RoomCareFor(target)!;
        Check(work.KitUsed && work.UpdatedTick > assigned.CreatedTick && work.WorkDueTick - work.UpdatedTick == 30 * 45
            && game.InventoryFor(store).Stored == 19, "Kit must reduce only the thirty minutes of work by a quarter.");
        var loaded = Restore(game);
        Check(loaded.Serialize() == game.Serialize(), "Loading an active repair changed stock or ownership.");
        loaded.Advance(30 * 45 + 61);
        Check(loaded.InventoryFor(store).Stored == 19 && loaded.RoomCareFor(target) == null
            && loaded.ServiceTasks.Single(t => t.RoomId == target).Status == ServiceTaskStatus.Completed,
            "The same work order consumed another kit or did not finish.");
        Succeed(loaded.RequestUtilityDelivery(store));
        // Deliveries settle at the next plant dispatch after the 30-minute trip.
        loaded.Advance(1800 + 60);
        Check(loaded.InventoryFor(store).Stored == 20 && loaded.World.Ledger.Count(e =>
            e.EntityId == store && e.Category == "Operations.UtilitySupply" && e.AmountMinor == -1200) == 1,
            "One kit must cost $12 to replace.");
    }

    private static void UtilityLiftWear()
    {
        var game = new GameSession(Catalog, Rules, Locations, sandbox: true);
        Build(game, "lobby", 0, 0);
        Succeed(game.BuildFloorSpan(1, 0, 40));
        Succeed(game.Transport.InstallBank(new(1, 12, 0, 1, [0, 1]), Rules.ElevatorCostMinor));
        const string drive = "lift-machinery-room";
        Check(!game.ValidateRoom(drive, 12, 1).Success && !game.ValidateRoom(drive, 13, 1).Success,
            "A drive cannot replace a shaft or its separating bay.");
        var id = Build(game, drive, 14, 1);
        Check(!game.ValidateRoom(drive, 6, 1).Success && !game.Transport.ValidateBank(new(2, 15, 0, 1, [0, 1])).Success
            && !game.Transport.ValidateStair(0, 15).Success && !game.Transport.ValidateEscalator(0, 15, 1).Success,
            "Repeated drive or overlapping installation accepted.");
        game.Advance(61);
        for (int i = 0; i < 36; i++)
        {
            long rider = 10000 + i;
            Succeed(game.Transport.RequestJourney(rider, i % 2, 12, 1 - i % 2, 12));
            Until(game, () => game.Transport.JourneyFor(rider)?.State == JourneyState.Arrived, 300, "Lift failed to deliver rider.");
            Succeed(game.Transport.ForgetJourney(rider));
            if (i == 1) game = Restore(game);
            if (i == 3) Check(game.Transport.MaintenanceFor(1) is { Wear: 0, WearUnits: 3, WindowUsed: 4 },
                "Four short trips must save one wear unit across a reload.");
            if (i == 31)
            {
                Check(game.Transport.MaintenanceFor(1) is { Wear: 0, WearUnits: 12, WindowUsed: 16 },
                    "The machinery discount must apply to the capped amount even under continuous use.");
                Succeed(game.SetOpen(id, false));
                game.Advance(LiftMaintenance.WindowTicks);
            }
        }
        Check(game.Transport.MaintenanceFor(1) is { Wear: 1, WearUnits: 0, WindowUsed: 4 },
            "A closed drive continued to reduce wear or the next window lost the unfinished fraction.");
    }
}
