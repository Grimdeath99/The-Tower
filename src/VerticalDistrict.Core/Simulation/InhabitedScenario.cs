using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

/// <summary>
/// A reproducible Tokyo Central sandbox. Start at the normal 07:55 with the session's default seed.
/// All capacity, arrivals, prices, hours and billing come from the installed content.
/// </summary>
public static class InhabitedScenario
{
    public static GameSession Create(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
    {
        var game = new GameSession(catalog, rules, locations, sandbox: true);
        Must(game.BuildLobby(0, 8, 15, 1));
        for (int level = 1; level <= 3; level++) Must(game.BuildFloorSpan(level, 8, level == 1 ? 26 : 24));

        Must(game.BuildRoom("service-room", 18, 0));
        Must(game.BuildRoom("security-room", 21, 0));
        Must(game.BuildRoom("public-restroom", 8, 1));
        Must(game.BuildRoom("cafe", 10, 1));
        Must(game.BuildRoom("shop", 18, 1));
        Must(game.BuildRoom("office", 9, 2));
        Must(game.BuildRoom("hotel-room", 18, 2));
        Must(game.BuildRoom("hotel-room", 21, 2));
        Must(game.BuildRoom("studio", 10, 3));
        Must(game.BuildRoom("condo", 18, 3));

        // The entire morning shift cannot fit in one trip. No stairs bypass the queue.
        Must(game.Transport.InstallBank(new BankDefinition(1, 15, 0, 3, [0, 1, 2, 3], Capacity: 4), rules.ElevatorCostMinor));
        Must(game.Transport.InstallBank(new BankDefinition(2, 17, 0, 3, [0, 1, 2, 3], ServiceOnly: true), rules.ElevatorCostMinor));
        return game;
    }

    private static void Must(CommandResult result)
    {
        if (!result.Success) throw new InvalidOperationException(result.Message);
    }
}
