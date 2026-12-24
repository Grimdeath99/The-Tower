using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class CivicCenterCases
{
    public static void Register(List<(string Name, Action Test)> cases, ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
    {
        cases.Add(("Civic Center: two real commutes, close of day and resume", () =>
        {
            var game = new GameSession(catalog, rules, locations, LocationCatalog.CivicCenterId);
            void Expect(CivicMilestone expected)
            {
                if (game.CivicObjective() != expected)
                    throw new Exception($"Expected {expected}, found {game.CivicObjective()} at {game.ClockText}.");
            }
            void Build(string id, int x, int floor) => Must(game.BuildRoom(id, x, floor));
            void AdvanceUntil(Func<bool> done, int seconds)
            {
                for (var i = 0; i < seconds && !done(); i++) game.Step();
                if (!done()) throw new Exception($"Time limit at {game.ClockText}, goal {game.CivicObjective()}.");
            }
            if (game.Hour != 6 || game.Minute != 0 || game.World.CashMinor != 35_000_000
                || game.Billing.NextDueTick != 18 * 3600 || locations.Locations.Count != 13)
                throw new Exception("Invalid tutorial starting profile.");
            Expect(CivicMilestone.Lobby);
            Build("lobby", 0, 0); Expect(CivicMilestone.UpperFloor);
            Must(game.World.BuildFloorSpan(1, 0, ConstructionWorld.LegacyWidth)); Expect(CivicMilestone.Elevator);
            Must(game.Transport.InstallBank(new BankDefinition(1, 25, 0, 1, [0, 1]), rules.ElevatorCostMinor));
            Expect(CivicMilestone.Offices);
            for (int i = 0; i < 4; i++) Build("office", i * 5, 1);
            Expect(CivicMilestone.Utility);
            Build("utility-room", 6, 0); Expect(CivicMilestone.Maintenance);
            Build("service-room", 10, 0); Expect(CivicMilestone.Cafe);
            Build("cafe", 13, 0); Expect(CivicMilestone.Restroom);
            Build("public-restroom", 17, 0); Expect(CivicMilestone.MorningRush);
            AdvanceUntil(() => game.Transport.Metrics.Waiting > 0, 3 * 3600);
            var rush = game.Serialize();
            game = GameSession.Deserialize(catalog, rules, locations, rush);
            if (game.Serialize() != rush) throw new Exception("Paused rush resume diverged.");
            game.Advance(15 * 60); Expect(CivicMilestone.StairRoute);
            Must(game.Transport.BuildStair(0, 2, rules.StairCostMinor)); Expect(CivicMilestone.Income);
            if (game.World.CashMinor <= 0) throw new Exception("Tutorial required overspending.");
            AdvanceUntil(() => game.Hour == 10, 3 * 3600);
            Expect(CivicMilestone.Promotion);
            Must(game.BuildFloorSpan(1, 32, 40));
            for (int i = 4; i < 8; i++) Build("office", i * 5, 1);
            AdvanceUntil(() => game.CivicCommuteHistory!.Latest.Day > 1 && game.CivicCommuteHistory.Latest.Arrivals == 64, 24 * 3600);
            Expect(CivicMilestone.Promotion);
            AdvanceUntil(() => game.Billing.LastSettledDay == 2, 24 * 3600);
            if (game.EarnedRank != 1) throw new Exception("One day of 64 workers earned a two-day permit.");
            AdvanceUntil(() => game.EarnedRank == 2, 24 * 3600);
            Expect(CivicMilestone.Complete);
            var commute = game.CivicCommuteHistory!;
            if (commute.First.Arrivals != 32 || commute.Latest.MeanMinutes >= commute.First.MeanMinutes
                || game.Reports.First().ProfitMinor <= 0) throw new Exception("Stairs did not shorten real commutes or first day was unprofitable.");
            var settled = game.Serialize();
            var loaded = GameSession.Deserialize(catalog, rules, locations, settled);
            if (loaded.Serialize() != settled || loaded.CivicCommuteHistory != commute || loaded.CivicObjective() != CivicMilestone.Complete)
                throw new Exception("Completed district lost its commute history or tutorial progress.");
            Console.WriteLine($"Civic Center · {commute.First.Arrivals} workers, {commute.First.MeanMinutes:0.00} to {commute.Latest.MeanMinutes:0.00} game min, day-one result {game.Reports.First().ProfitMinor / 100m:0}.");
        }));
        cases.Add(("Civic Center: amenity frontage, closure and reopening affect cafe demand", () =>
        {
            var game = new GameSession(catalog, rules, locations);
            Must(game.BuildRoom("lobby", 0, 0));
            long cafe = Must(game.BuildRoom("cafe", 6, 0)).EntityId!.Value;
            Must(game.BuildRoom("public-restroom", 18, 0));
            Must(game.World.BuildFloorSpan(1, 0, ConstructionWorld.LegacyWidth));
            Must(game.Transport.BuildStair(0, 2, rules.StairCostMinor));
            Must(game.BuildRoom("public-restroom", 6, 1));
            if (game.HasRestroomService(cafe)) throw new Exception("A distant or other-floor restroom counted.");
            int before = game.DemandFor(cafe).Score;
            var near = Must(game.BuildRoom("public-restroom", 16, 0)).EntityId!.Value;
            if (!game.HasRestroomService(cafe) || game.DemandFor(cafe).Score != Math.Min(100, before + 12))
                throw new Exception("Local restroom had no demand effect.");
            Must(game.SetOpen(near, false));
            if (game.HasRestroomService(cafe) || game.DemandFor(cafe).Score != before) throw new Exception("Closed restroom retained its bonus.");
            Must(game.SetOpen(near, true));
            if (!game.HasRestroomService(cafe)) throw new Exception("Reopened restroom failed to restore coverage.");
        }));
    }

    private static CommandResult Must(CommandResult result) => result.Success ? result : throw new Exception(result.Message);
}
