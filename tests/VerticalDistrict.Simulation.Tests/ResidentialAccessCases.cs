using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;

internal static class ResidentialAccessCases
{
    public static void Run(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
    {
        static void Check(bool success, string reason)
        {
            if (!success) throw new InvalidOperationException(reason);
        }
        static CommandResult Must(CommandResult result)
        {
            Check(result.Success, result.Message);
            return result;
        }

        var game = new GameSession(catalog, rules, locations, sandbox: true);
        Must(game.BuildRoom("lobby", 0, 0));
        Must(game.BuildRoom("service-room", 12, 0));
        Must(game.BuildRoom("office", 17, 0));
        Must(game.BuildFloorSpan(1, 0, 24));
        Must(game.BuildFloorSpan(2, 0, 24));
        const string home = "compact-maisonette";
        void RejectEntrance()
        {
            var before = game.Serialize();
            var preview = game.ValidateRoom(home, 10, 1);
            Check(!preview.Success && preview.Message.Contains("floor 1") &&
                !game.BuildRoom(home, 10, 1).Success && before == game.Serialize(),
                "A disconnected entrance allowed a purchase or lost a payment.");
        }
        RejectEntrance();
        Must(game.Transport.BuildEscalator(0, 3, 1, rules.EscalatorCostMinor));
        Must(game.ValidateRoom(home, 10, 1));
        Must(game.Transport.BuildStair(0, 7, rules.StairCostMinor));
        long id = Must(game.BuildRoom(home, 10, 1)).EntityId!.Value;
        long townhouse = Must(game.BuildRoom("tower-townhouse", 13, 1)).EntityId!.Value;
        Must(game.SetPrice(id, 1));
        Must(game.SetPrice(townhouse, 1));
        Check(game.IsAccessible(id) && game.Transport.CanReach(2, 0, 2, 23)
            && !game.Transport.CanReach(1, 10, 2, 10) && !game.Transport.CanReach(2, 10, 1, 10, service: true),
            "The internal stair changed the public corridor or connected unrelated floors.");

        game.Advance(600);
        var commuter = game.People.First(p => p.Role == "Worker");
        Check(!game.CanUsePrivateStair(id, commuter.Id), "An unrelated office worker gained stair access.");
        game.Advance(10 * 3600);
        var resident = game.People.First(p => p.RoomId == id && p.Role == "Resident" && p.Activity == PersonActivity.Visiting);
        var owner = game.People.First(p => p.RoomId == townhouse && p.Role == "Owner" && p.Activity == PersonActivity.Visiting);
        Check(game.CanUsePrivateStair(id, resident.Id) && game.CanUsePrivateStair(townhouse, owner.Id)
            && !game.CanUsePrivateStair(townhouse, resident.Id) && !game.CanUsePrivateStair(id, owner.Id),
            "Stair access must follow the lease or title of each household.");
        Check(!game.QuoteDemolition(townhouse).Check.Success, "Both floors of an owned home need buyback protection.");
        for (int i = 0; i < 6 * 3600 && !game.IsRoomBeingServiced(id); i++) game.Step();
        var task = game.ServiceTaskForRoom(id);
        Check(task?.Status == ServiceTaskStatus.InProgress && task.WorkerPersonId.HasValue,
            "A cleaning task did not physically reach the lower entrance.");
        long cleaner = task!.WorkerPersonId!.Value;
        Check(game.CanUsePrivateStair(id, cleaner) && !game.CanUsePrivateStair(townhouse, cleaner)
            && game.CanUsePrivateStair(id, resident.Id)
            && game.Occupancy(id) == game.ContractedOccupancy(id),
            "An on-site cleaner needs stair access without joining the household.");
        var saved = game.Serialize();
        game = GameSession.Deserialize(catalog, rules, locations, saved);
        Check(game.Serialize() == saved && game.CanUsePrivateStair(id, cleaner)
            && game.CanUsePrivateStair(id, resident.Id), "Reload changed stair permissions.");
        game.Advance(checked((int)(task.WorkDueTick!.Value - game.Tick)));
        Check(!game.CanUsePrivateStair(id, cleaner), "The cleaner retained access after completing the task.");
    }
}
