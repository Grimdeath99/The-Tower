using System.Numerics;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

/// <summary>Regional starts use normal purchases, access checks and staffing defaults.</summary>
public static class LocalTowerScenario
{
    public const int DeckWidth = 40;

    public static GameSession LobbyOnly(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations,
        string locationId, string siteId, bool sandbox)
    {
        var game = new GameSession(catalog, rules, locations, locationId, siteId, sandbox) { HasStarterDeck = true };
        if (game.World.SiteWidth < DeckWidth) throw new InvalidOperationException("The starter deck requires 40 bays.");
        Build(game.BuildLobby(0, 16, 24, 1));
        return game;
    }

    public static GameSession Furnished(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations,
        string locationId = "tokyo", string siteId = "central")
    {
        var game = new GameSession(catalog, rules, locations, locationId, siteId, sandbox: true);
        Build(game.BuildLobby(0, 11, 26, 1));
        for (int level = 1; level <= 8; level++) Build(game.BuildFloorSpan(level, 0, 44));

        // Keep the lift core clear of local interiors, including the express drive on 8.
        int[] levels = Enumerable.Range(0, 9).ToArray();
        Build(game.Transport.InstallBank(new BankDefinition(1, 16, 0, 7, [0, 7],
            rules.Transport.SeatsFor("express"), Landings: levels[..8], TypeId: "express"), rules.ElevatorCostMinor));
        Build(game.Transport.InstallBank(new BankDefinition(2, 18, 0, 8, levels,
            rules.Transport.SeatsFor("local")), rules.ElevatorCostMinor));
        Build(game.Transport.InstallBank(new BankDefinition(3, 20, 0, 8, levels,
            rules.Transport.SeatsFor("freight"), ServiceOnly: true, TypeId: "freight"), rules.ElevatorCostMinor));
        for (int level = 0; level < 8; level++)
            Build(game.Transport.BuildStair(level, 31, rules.StairCostMinor));

        Build(game.BuildRoom("utility-room", 0, 0));
        Build(game.BuildRoom("service-room", 34, 0));
        Build(game.BuildRoom("security-room", 37, 0));
        Build(game.BuildRoom("public-restroom", 4, 0));
        Build(game.BuildRoom("public-restroom", 28, 2));
        Build(game.BuildRoom("public-restroom", 28, 7));

        // Keep the original pairs on their own city floors. New designs and
        // eligible imports are player choices, even with sandbox permits.
        var local = LocalRoomCatalog.ForLocation(locationId)
            .Where(room => room.OriginId == locationId && room.Collection is "Original" or "Second")
            .ToLookup(room => room.Role);
        string[] floors = ["Service", "Café", "Restaurant", "Leisure", "Residential", "Hotel", "Decor room", "Shop", "Office"];
        for (int level = 0; level < floors.Length; level++)
        {
            var pair = local[floors[level]].ToArray();
            if (pair.Length != 2)
                throw new InvalidOperationException($"Expected two {floors[level]} designs for {locationId}.");
            Build(game.BuildRoom(pair[0].Id, (level == 0 ? 11 : 16) - pair[0].Width, level));
            Build(game.BuildRoom(pair[1].Id, level == 0 ? 26 : 21, level));
        }
        // The combined office and dining rush can exceed the first crew's 40-person coverage.
        Build(game.BuildRoom("security-room", 40, 0));
        return game;
    }

    private static void Build(CommandResult result)
    {
        if (!result.Success) throw new InvalidOperationException(result.Message);
    }
}

public sealed partial class GameSession
{
    public bool HasStarterDeck { get; internal init; }

    // The starter deck develops the first 40 street bays without limiting the
    // permanent foundation. Later construction extends the same visible facade.
    public BigInteger GroundFrontage()
    {
        var frontage = World.FloorMask(1);
        if (HasStarterDeck) frontage |= ConstructionWorld.SpanMask(0, LocalTowerScenario.DeckWidth);
        foreach (var room in World.Rooms)
            if (room.Floor == 0)
                frontage |= ConstructionWorld.SpanMask(room.X, room.X + World.RoomWidth(room));
        return frontage;
    }
}
