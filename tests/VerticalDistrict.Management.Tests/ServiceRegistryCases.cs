using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

public static partial class Program
{
    private static void ServicesPermits()
    {
        foreach (var location in Locations.Locations)
        foreach (var site in location.Sites)
        {
            var game = new GameSession(Catalog, Rules, Locations, location.Id, site.Id);
            Check(!game.BuildRoom("first-aid-room", 4, 0).Success, "Missing lobby permitted a service visit.");
            Succeed(game.BuildLobby(0, 0, 4, 1));
            Succeed(game.BuildFloorSpan(1, 0, 24));
            Succeed(game.BuildFloorSpan(2, 0, 24));
            foreach (var room in ServiceCatalog.Rooms)
                Check(game.ValidateRoom(room.Id, 10, 0).Success == (room.Rank == 1),
                    $"Incorrect rank 1 permit for {room.Id} in {location.Id}/{site.Id}.");
            Succeed(game.World.PromoteRank(7));
            foreach (var room in ServiceCatalog.Rooms) Succeed(game.ValidateRoom(room.Id, 10, 0));
        }

        var tower = NewGame();
        Build(tower, "lobby", 0, 0);
        long cash = tower.World.CashMinor;
        var crew = Build(tower, "service-room", 10, 0);
        var security = Build(tower, "security-room", 15, 0);
        Check(tower.World.CashMinor == cash - 2_800_000 && tower.OperationFor(crew)?.Staff == 2 &&
            tower.OperationFor(security)?.Staff == 1, "Original depot construction cost or initial staffing changed.");
        Check(tower.ManagementDirectory(new("Operations", "janitor_station")).Rows.Single().RoomId == crew &&
            tower.ManagementDirectory(new("Operations", "Security Office")).Rows.Single().RoomId == security,
            "An existing depot is missing or duplicated in the new directory.");
        var aid = Build(tower, "first-aid-room", 22, 0);
        Check(tower.ManagementDirectory(new("Operations", "first-aid-room")).Rows.Single().RoomId == aid,
            "Public service missing from operations.");
    }

    private static void ServicesPlacement()
    {
        var game = new GameSession(Catalog, Rules, Locations, sandbox: true);
        Succeed(game.BuildLobby(0, 0, 4, 1));
        for (int level = 1; level <= 4; level++) Succeed(game.BuildFloorSpan(level, 0, 45));
        const string center = "tower-service-center";
        void Reject(string id, int x, int floor)
        {
            var before = game.Serialize();
            Check(!game.ValidateRoom(id, x, floor).Success && !game.BuildRoom(id, x, floor).Success &&
                before == game.Serialize(), $"{id}: rejecting {x} on {floor} changed the tower.");
        }
        Reject(center, 8, 1);
        Succeed(game.Transport.BuildEscalator(0, 2, 1, Rules.EscalatorCostMinor));
        Succeed(game.ValidateRoom(center, 8, 1));
        Succeed(game.Transport.BuildStair(0, 6, Rules.StairCostMinor));
        Succeed(game.Transport.BuildStair(3, 16, Rules.StairCostMinor));
        Succeed(game.Transport.BuildEscalator(3, 23, 1, Rules.EscalatorCostMinor));
        Succeed(game.Transport.InstallBank(new(1, 30, 3, 4, [3, 4]), Rules.ElevatorCostMinor));
        Build(game, "office", 37, 3);
        foreach (int bay in new[] { 16, 23, 30 }) Succeed(game.ValidateRoom(center, bay, 1));
        Reject(center, 37, 1);
        long cash = game.World.CashMinor;
        var id = Build(game, center, 8, 1);
        Check(game.IsAccessible(id) && !game.Transport.CanReach(1, 8, 3, 8) &&
            game.World.CashMinor == cash - Catalog.Get(center).CostMinor, "Expected one base entrance and one commission.");
        Reject("office", 8, 3);
        Succeed(game.Transport.BuildStair(3, 6, Rules.StairCostMinor));
        Succeed(game.Transport.BuildEscalator(3, 12, 1, Rules.EscalatorCostMinor));
        Succeed(game.Transport.InstallBank(new BankDefinition(2, 10, 0, 3, [0, 1, 2, 3], ServiceOnly: true), Rules.ElevatorCostMinor));
        Check(game.Transport.CanReach(0, 0, 3, 8, service: true) && !game.Transport.CanReach(0, 0, 3, 8)
            && Restore(game).Serialize() == game.Serialize(), "Sharing the service center changed elevator permissions or persistence.");
        Succeed(game.DemolishRoom(id));
        Build(game, "office", 8, 3);
        game = NewGame();
        Build(game, "lobby", 0, 0);
        for (int n = 1; n < game.UtilityCapacity; n++) Build(game, "public-restroom", 6 + n * 2, 0);
        Reject("first-aid-room", 52, 0);
        Build(game, "utility-room", 40, 0);
        Check(game.HasUtilities(Build(game, "first-aid-room", 52, 0)), "Missing utility supply.");
    }

    private static void ConcurrentRoomCare()
    {
        var game = NewGame();
        Build(game, "lobby", 0, 0);
        var room = Build(game, "office", 10, 0);
        Succeed(game.SetOpen(room, false));
        game.Advance(16 * 3600);
        var guard = Build(game, "security-room", 16, 0);
        Succeed(game.RequestServiceJob(room, ServiceTaskKind.Assistance));
        Check(!game.RepairRoom(room).Success, "An officer claimed to be a cleaner.");
        var cleaner = Build(game, "service-room", 20, 0);
        Succeed(game.RepairRoom(room));
        var active = game.OpenServiceTasksFor(room).ToArray();
        Check(active.Length == 2 && game.RoomCareFor(room)?.DepotRoomId == cleaner &&
            active.Single(t => t.Kind == ServiceTaskKind.Assistance).DepotRoomId == guard,
            "The upkeep visit displaced assistance or stayed blocked.");
        foreach (var task in active)
            Check(task.WorkerPersonId is long person && game.ServiceTaskForWorker(person) == task,
                "Worker lookup pointed to a different order at the same address.");
        Check(Restore(game).Serialize() == game.Serialize(), "Concurrent worker journeys changed on save.");
    }

    private static void ServicesWorkDirectory()
    {
        var game = NewGame();
        Build(game, "lobby", 0, 0);
        var room = Build(game, "office", 10, 0);
        foreach (var kind in new[] { ServiceTaskKind.Assistance, ServiceTaskKind.Linen, ServiceTaskKind.Recycling })
            Succeed(game.RequestServiceJob(room, kind));
        game.Advance(Rules.Management.ServiceRetrySeconds + 1);
        var before = game.Serialize();
        var tasks = game.ManagementDirectory(new("Tasks")).Rows;
        Check(tasks.Length == 3 && tasks.Select(row => row.Key).Distinct().Count() == 3 &&
            tasks.Select(row => row.Address).Distinct().Count() == 1 && tasks.All(row => row.RoomId == room),
            "Multiple orders at the same address merged or changed the address.");
        Check(game.RoomCareFor(room) == null && game.OpenServiceTasksFor(room).Count() == 3 &&
            game.ManagementDirectory(new("Rooms", Status: "Under maintenance")).Rows.Length == 0,
            "An assistance or material order implied cleaning or repair.");
        var report = game.ConditionAnalytics(new());
        Check(report.Backlog == 3 && report.Blocked == 3 && report.Alerts.Count(a => a.Id.StartsWith("job:")) == 3,
            "Workload or alerts are missing concurrent orders.");
        Check(game.Serialize() == before && Restore(game).Serialize() == before,
            "Inspecting or reloading the shared address changed the work orders.");
    }
}
