using System.Text.Json.Nodes;
using VerticalDistrict.Core.Simulation;

public static partial class Program
{
    private static void RegisterNeighborhoodCases(Action<string, Action> test)
    {
        test("Neighborhood: nearby open cafés can win an office lease and identical amenities do not stack", () =>
        {
            // Hold the original premium asking price at this company's exact budget limit.
            // Both branches can afford the lease, leaving café access as the deciding factor.
            var asking = Rules.For("office")!.PriceMinor * 9 / 4;
            var content = JsonNode.Parse(File.ReadAllText(Path.Combine(Data, "simulation.rules.json")))!;
            content["wallets"]!["companyRentLimitMinor"] = asking;
            var game = new GameSession(Catalog, SimulationRules.Load(content.ToJsonString(), Catalog), Locations);
            Build(game, "lobby", 0, 0);
            var first = Build(game, "cafe", 6, 0);
            var office = Build(game, "office", 10, 0);
            var second = Build(game, "cafe", 15, 0);
            Succeed(game.SetPrice(office, asking));
            Check(game.DemandFor(office).Neighborhood == default, "Closed-hour cafés contributed before 08:00.");
            var without = Restore(game);
            Succeed(without.SetOpen(first, false));
            Succeed(without.SetStaff(second, 0));
            game.Advance(300);
            without.Advance(300);
            var benefit = game.DemandFor(office).Neighborhood.Amenity;
            Check(benefit.RoomId == first && benefit.Points == 12, "Equal amenities stacked or lost deterministic attribution.");
            Check(game.ContractedOccupancy(office) > 0 && without.ContractedOccupancy(office) == 0,
                "Local convenience did not change the actual lease decision.");
            Succeed(game.SetOpen(first, false));
            Check(game.DemandFor(office).Neighborhood.Amenity == new NearbyInfluence(second, 12), "Closing the first café did not expose the remaining one.");
        });

        test("Neighborhood: a plant disturbs homes by frontage and floor; complaints and recovery survive a save", () =>
        {
            var game = NewGame(3);
            Build(game, "lobby", 0, 0);
            var home = Build(game, "studio", 6, 0);
            var plant = Build(game, "utility-room", 10, 0);
            var distant = Build(game, "studio", 21, 0);
            for (var level = 1; level <= 2; level++)
            {
                Succeed(game.World.BuildFloor(level));
                Succeed(game.Transport.BuildStair(level - 1, 29, Rules.StairCostMinor));
            }
            var above = Build(game, "hotel-room", 10, 1);
            var higher = Build(game, "condo", 10, 2);
            Check(game.DemandFor(home).Neighborhood.Noise == new NearbyInfluence(plant, 10), "Adjacent room lost the noise source.");
            Check(game.DemandFor(above).Neighborhood.Noise == new NearbyInfluence(plant, 5), "Vertically adjacent noise did not attenuate.");
            Check(game.DemandFor(distant).Neighborhood == default && game.DemandFor(higher).Neighborhood == default, "Noise escaped its neighborhood.");
            game.Advance(60);
            var serialized = game.Serialize();
            var resumed = Restore(game);
            Check(resumed.ActiveComplaints.Any(c => c.RoomId == home && c.Code == "NeighborhoodNoise"), "The located warning did not survive load.");
            Check(resumed.DemandFor(home).Neighborhood == game.DemandFor(home).Neighborhood && game.Serialize() == serialized, "Inspection changed saved state.");
            Succeed(resumed.SetOpen(plant, false));
            Check(resumed.DemandFor(home).Score > game.DemandFor(home).Score, "Removing noise failed to improve demand.");
            game.Advance(6 * 3600);
            resumed.Advance(6 * 3600);
            Check(resumed.DemandFor(home).Satisfaction > game.DemandFor(home).Satisfaction, "Quietness never reached hourly satisfaction.");
            Check(resumed.Complaints.Any(c => c.RoomId == home && c.Code == "NeighborhoodNoise" && c.ResolvedTick.HasValue), "Warning did not resolve.");
        });

        test("Neighborhood: upper atrium frontage requires an accessible return route", () =>
        {
            var game = NewGame();
            Build(game, "lobby", 0, 0);
            Succeed(game.World.BuildFloor(1));
            var atrium = Build(game, "atrium", 6, 0);
            var office = Build(game, "office", 12, 1);
            Check(game.DemandFor(office).Neighborhood == default, "An inaccessible amenity counted.");
            Succeed(game.Transport.BuildStair(0, 29, Rules.StairCostMinor));
            Check(game.DemandFor(office).Neighborhood.Amenity == new NearbyInfluence(atrium, 10),
                "The two-storey atrium lost its upper frontage benefit.");
        });

        test("Neighborhood: insulation is a once-only capital purchase and cuts noise in an occupied room", () =>
        {
            var game = NewGame();
            Build(game, "lobby", 0, 0);
            var home = Build(game, "studio", 6, 0);
            var cinema = Build(game, "cinema", 10, 0);
            Check(game.DemandFor(home).Neighborhood.Noise == default, "An empty cinema produced audience noise.");
            Until(game, () => game.Occupancy(cinema) > 0, 5 * 3600, "The screening never began.");
            var noise = game.DemandFor(home).Neighborhood.Noise;
            Check(noise.RoomId == cinema && noise.Points == 20, "Live screening was not attributed.");
            var finances = game.LifetimeFinances;
            Succeed(game.InstallInsulation(home));
            var upgraded = game.LifetimeFinances;
            var stored = Restore(game);
            Check(stored.DemandFor(home).Neighborhood.Noise == new NearbyInfluence(cinema, 10), "Insulation or audience was lost after load.");
            Check(upgraded.OperatingProfitMinor == finances.OperatingProfitMinor &&
                upgraded.CapitalSpendingMinor - finances.CapitalSpendingMinor == GameSession.InsulationCostMinor, "Upgrade did not post as capital.");
            var before = stored.Serialize();
            Check(!stored.InstallInsulation(home).Success && !stored.InstallInsulation(cinema).Success && stored.Serialize() == before,
                "Repeat purchase or unsupported target mutated the district.");
        });
    }
}
