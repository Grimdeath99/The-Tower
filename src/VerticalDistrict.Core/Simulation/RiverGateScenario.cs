using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

/// <summary>Two public cars above a shared escalator landing in Tokyo Central.</summary>
public static class RiverGateScenario
{
    public const int LiftX = 16;

    public static GameSession Create(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
    {
        var game = new GameSession(catalog, rules, locations, "tokyo", "central", sandbox: true);
        game.SetTowerName("River Gate");
        Build(game.BuildLobby(0, 9, 23, 1));
        for (int level = 1; level <= 8; level++) Build(game.BuildFloorSpan(level, 0, 32));
        Build(game.BuildFloorSpan(-1, 0, 32));
        for (int x = 0; x < 24; x += 4) Build(game.BuildRoom("utility-room", x, -1));
        Build(game.Transport.BuildStair(-1, 27, rules.StairCostMinor));
        Build(game.Transport.BuildEscalator(0, 12, 1, rules.EscalatorCostMinor));
        // The initial transfer is on 1. G is a supported bypass the player can
        // enable to compare a direct lobby ride with the escalator transfer.
        Build(game.BuildLargeBank(HighCapacityLift.Large.Definition(1, LiftX, 0, 8, 1, [], carsPerShaft: 2)));
        var bank = game.Transport.Banks.Single().Definition;
        var stops = Enumerable.Range(1, 8).ToArray();
        Build(game.Transport.ConfigureBank(bank with { Stops = stops }));
        var cars = game.Transport.Cars.OrderBy(c => c.Slot).ToArray();
        Build(game.ConfigureCar(1, cars[0].CarId, stops, null, new StandbySchedule(1, 1, 7, null)));
        Build(game.ConfigureCar(1, cars[1].CarId, stops, null, new StandbySchedule(5, 4, 8, null)));
        Build(game.Transport.InstallBank(new(2, 20, -1, 8, Enumerable.Range(-1, 10).ToArray(),
            rules.Transport.SeatsFor("freight"), ServiceOnly: true, TypeId: "freight"), rules.ElevatorCostMinor));
        Build(game.BuildRoom("service-room", 24, 0));
        Build(game.BuildRoom("security-room", 28, 0));
        Build(game.BuildRoom("cafe", 2, 0));
        Build(game.BuildRoom("shop", 5, 1));
        Build(game.BuildRoom("cafe", 21, 1));
        Build(game.BuildRoom("public-restroom", 28, 1));
        for (int floor = 2; floor <= 4; floor++)
        {
            Build(game.BuildRoom("studio", 4, floor));
            Build(game.BuildRoom("condo", 9, floor));
            Build(game.BuildRoom("hotel-room", 22, floor));
            Build(game.BuildRoom("hotel-room", 25, floor));
            Build(game.BuildRoom("public-restroom", 28, floor));
        }
        for (int floor = 5; floor <= 8; floor++)
        {
            foreach (int x in new[] { 1, 6, 11, 21, 26 }) Build(game.BuildRoom("office", x, floor));
        }
        return game;
    }

    private static void Build(CommandResult result)
    {
        if (!result.Success) throw new InvalidOperationException("River Gate · " + result.Message);
    }
}
