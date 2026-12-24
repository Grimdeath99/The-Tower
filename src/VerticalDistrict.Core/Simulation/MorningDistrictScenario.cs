using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

/// <summary>Playable opening view of Tokyo Central, built and opened through ordinary game commands.</summary>
public static class MorningDistrictScenario
{
    public static GameSession Create(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
    {
        var game = new GameSession(catalog, rules, locations, "tokyo", "central");
        game.World.InheritedLevels = 20;
        game.World.AuthoringLayout = true;
        for (int level = -1; level >= -3; level--) Build(game.World.BuildFloorSpan(level, 0, ConstructionWorld.LegacyWidth));
        // The wider retail podium steps back above the first three floors.
        for (int level = 1; level <= 11; level++)
            Build(game.World.BuildFloorSpan(level, 0, level switch { 1 => 44, 2 or 3 => 36, _ => ConstructionWorld.LegacyWidth }));
        var stops = Enumerable.Range(-3, 15).ToArray();
        Build(game.Transport.InstallBank(new BankDefinition(1, 5, -3, 11, stops, 12, 2, 2), rules.ElevatorCostMinor));
        for (var floor = -3; floor < 11; floor++) Build(game.Transport.BuildStair(floor, 26, rules.StairCostMinor));

        // Leave the lift and stair cores clear, with the busiest offices close to each landing.
        (int Floor, int Bay, string Room)[] rooms = [
            (0, 7, "lobby"), (0, 13, "lobby"), (0, 19, "lobby"),
            (6, 12, "office"), (6, 7, "office"), (6, 17, "office"),
            (-3, 0, "utility-room"), (-3, 7, "parking"), (-3, 15, "parking"), (-3, 28, "service-room"),
            (-2, 0, "service-room"), (-2, 7, "parking"), (-2, 15, "utility-room"), (-2, 19, "utility-room"),
            (-1, 0, "security-room"), (-1, 7, "parking"), (-1, 15, "parking"), (-1, 28, "utility-room"),
            (0, 28, "shop"), (0, 0, "security-room"),
            (1, 32, "shop"), (1, 7, "shop"), (1, 0, "cafe"), (1, 15, "shop"), (1, 29, "security-room"), (1, 23, "public-restroom"),
            (2, 0, "cafe"), (2, 7, "cafe"), (2, 11, "studio"), (2, 15, "shop"), (2, 28, "cafe"), (2, 23, "public-restroom"),
            (3, 0, "service-room"), (3, 7, "event-hall"), (3, 15, "cinema"), (3, 23, "public-restroom"),
            (4, 0, "studio"), (4, 7, "office"), (4, 12, "office"), (4, 17, "office"), (4, 22, "service-room"),
            (5, 0, "security-room"), (5, 7, "office"), (5, 12, "office"), (5, 17, "office"), (5, 22, "security-room"),
            (6, 0, "studio"), (6, 22, "security-room"), (6, 28, "service-room"),
            (7, 0, "hotel-room"), (7, 7, "hotel-room"), (7, 10, "hotel-room"), (7, 13, "hotel-room"),
            (7, 16, "hotel-room"), (7, 19, "hotel-room"), (7, 22, "hotel-room"), (7, 28, "security-room"),
            (8, 0, "studio"), (8, 7, "studio"), (8, 11, "condo"), (8, 16, "studio"), (8, 20, "condo"),
            (9, 0, "studio"), (9, 7, "condo"), (9, 12, "studio"), (9, 16, "condo"), (9, 21, "studio"),
            (10, 0, "hotel-room"), (10, 7, "studio"), (10, 11, "studio"), (10, 15, "condo"), (10, 20, "condo"),
            (11, 0, "service-room"), (11, 7, "cafe"), (11, 11, "event-hall"), (11, 19, "cafe"), (11, 23, "public-restroom"),
            (1, 40, "cafe"), (3, 28, "shop"), (4, 28, "studio"), (5, 28, "service-room"),
            (8, 28, "studio"), (9, 28, "hotel-room"), (10, 28, "studio"), (11, 28, "security-room")
        ];
        foreach (var room in rooms) Build(game.BuildRoom(room.Room, room.Bay, room.Floor));
        game.Advance(600);
        game.World.AuthoringLayout = false;
        return game;
    }

    private static void Build(CommandResult result)
    {
        if (!result.Success) throw new InvalidOperationException(result.Message);
    }
}
