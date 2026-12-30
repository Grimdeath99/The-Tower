using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class LocalTowerCases
{
    public static void Register(List<(string Name, Action Test)> cases, ContentCatalog catalog,
        SimulationRules rules, LocationCatalog locations)
    {
        cases.Add(("Local towers: lobby-only starts keep the selected mode and site", () =>
        {
            foreach (bool sandbox in new[] { false, true })
            {
                var game = LocalTowerScenario.LobbyOnly(catalog, rules, locations, "hawaii", "waterfront", sandbox);
                Check(game.Sandbox == sandbox && game.World.Rank == (sandbox ? 7 : 1), "Wrong lobby mode.");
                Check(game.LocationId == "hawaii" && game.SiteId == "waterfront", "Wrong lobby site.");
                Check(game.HasGroundLobby && game.World.Rooms.Count == 1 && game.World.Floors.Count == 1 &&
                    game.Transport.Banks.Count == 0, "Lobby-only layout contains other construction.");
                var lobby = game.World.Rooms.Single();
                var deck = ConstructionWorld.SpanMask(0, 40);
                Check(lobby.X == 16 && game.World.RoomWidth(lobby) == 8 && game.GroundFrontage() == deck &&
                    game.ForkForSimulation().GroundFrontage() == deck, "Lobby-only ground deck geometry.");
                Check(TowerPreview.Capture(game).Parts.Any(part => part is { Type: TowerPreview.Kind.Slab, Floor: 0, X: 0, Width: 40 }),
                    "Save preview lost the ground deck.");
                game = GameSession.Deserialize(catalog, rules, locations, game.Serialize());
                Check(game.GroundFrontage() == deck, "Save lost the starter deck.");
                Check(game.BuildFloorSpan(1, 0, 44).Success, "Cannot build above the lobby.");
                Check(game.GroundFrontage() == ConstructionWorld.SpanMask(0, 44), "Upper slab did not extend the deck.");
            }
        }));
        cases.Add(("Local towers: Tokyo lobby accepts the guide's home and imported restaurants", () =>
        {
            var game = LocalTowerScenario.LobbyOnly(catalog, rules, locations, "tokyo", "central", sandbox: true);
            var bar = LocalRoomCatalog.All.Single(room => room.Name == "Canal Takoyaki Bar");
            var cafe = LocalRoomCatalog.All.Single(room => room.Name == "Cloud Cake Café");
            Check(game.BuildRoom(bar.Id, 0, 0).Success && game.BuildRoom(cafe.Id, 35, 0).Success,
                "The example five-bay food counters could not use both ends of G.");
            var saved = game.Serialize();
            var loaded = GameSession.Deserialize(catalog, rules, locations, saved);
            Check(loaded.Serialize() == saved && loaded.GroundFrontage() == ConstructionWorld.SpanMask(0, 40),
                "The imported café or deck changed on reload.");
            Check(loaded.BuildRoom(bar.Id, 40, 0).Success && loaded.GroundFrontage() == ConstructionWorld.SpanMask(0, 45),
                "Building next to the starter deck should extend the frontage.");
            var plain = new GameSession(catalog, rules, locations);
            Check(plain.GroundFrontage() == 0 && !plain.Serialize().Contains("hasStarterDeck"),
                "Ordinary foundations acquired a starter deck.");
        }));
        cases.Add(("Local towers: all 13 furnished layouts have a usable route, utilities and staff", () =>
        {
            foreach (var city in locations.Locations)
            {
                var game = LocalTowerScenario.Furnished(catalog, rules, locations, city.Id, city.Sites[0].Id);
                Check(game.Sandbox && game.World.Rank == 7 && game.LocationId == city.Id, city.Name);
                Check(game.World.Floors.Count == 9 && Enumerable.Range(1, 8).All(floor =>
                    game.World.FloorMask(floor) == ConstructionWorld.SpanMask(0, 44)), "Wrong slabs in " + city.Name);
                Check(game.Transport.Banks.Any(bank => bank.Definition.TypeId == "express" &&
                    bank.Definition.Stops.SequenceEqual([0, 7])), "Missing shopping express in " + city.Name);
                var rooms = game.World.Rooms.Where(room => catalog.Get(room.DefinitionId).Local != null).ToArray();
                Check(rooms.Length == 18 && rooms.Select(room => room.DefinitionId).Distinct().Count() == 18,
                    "Incomplete local selection in " + city.Name);
                foreach (var room in rooms)
                {
                    var design = catalog.Get(room.DefinitionId).Local!;
                    Check(design.OriginId == city.Id && !design.IsNew, design.Name + " is outside the starter set.");
                    Check(design.Role != "Office" || room.Floor == 8, "Office floor " + design.Name);
                    Check(design.Role != "Shop" || room.Floor == 7, "Shopping floor " + design.Name);
                    Check(game.IsAccessible(room.Id) && game.IsAccessible(room.Id, service: true) &&
                        game.HasUtilities(room.Id), "Missing connection for " + design.Name);
                    Check(game.OperationFor(room.Id) is { Open: true } op && op.Staff >= rules.For(design.Id)!.Staff &&
                        op.PriceMinor == design.PriceMinor, "Operating defaults for " + design.Name);
                }
            }
        }));
        cases.Add(("Local towers: occupied legacy elevator saves continue across all 13 furnished locations", () =>
        {
            foreach (var city in locations.Locations)
            {
                var game = LocalTowerScenario.Furnished(catalog, rules, locations, city.Id, city.Sites[0].Id);
                var local = game.Transport.Banks.Single(b => b.Definition.TypeId == "local").Definition;
                var express = game.Transport.Banks.Single(b => b.Definition.TypeId == "express").Definition;
                var freight = game.Transport.Banks.Single(b => b.Definition.TypeId == "freight").Definition;
                Check(local.Capacity == 12 && express.Capacity == 20 && freight.Capacity == 10, city.Name);
                // Recreate a prior installation at the save boundary. Its original
                // equipment predates the new fixed capacities and freight access.
                var previous = game.CaptureSnapshot();
                for (int i = 0; i < previous.Transport.Banks.Length; i++)
                {
                    var original = previous.Transport.Banks[i];
                    var d = original.Definition;
                    previous.Transport.Banks[i] = original with { Definition = d with
                        { Capacity = 8, TypeId = d.ServiceOnly ? "service" : d.TypeId } };
                }
                game = GameSession.Deserialize(catalog, rules, locations, JsonSerializer.Serialize(previous, SimulationRules.JsonOptions));
                local = game.Transport.Banks.Single(b => b.Definition.TypeId == "local").Definition;
                // Generate a real occupied G–8F leg and its timers with just the endpoints
                // enabled. The earlier dispatcher saved this same direct trip on all-stop cars.
                Check(game.Transport.ConfigureBank(local with { Stops = [0, 8] }).Success, city.Name);
                CarView Car(GameSession session) => session.Transport.Cars.Single(c => c.BankId == local.Id);
                for (int tick = 0; tick < 3600 && Car(game) is not
                     { State: CarState.Traveling, Floor: 0, TargetFloor: 8, PassengerCount: > 0 }; tick++) game.Step();
                var snapshot = game.CaptureSnapshot();
                int index = Array.FindIndex(snapshot.Transport.Banks, b => b.Definition.Id == local.Id);
                var bank = snapshot.Transport.Banks[index];
                var ride = bank.Car;
                Check(ride is { State: CarState.Traveling, Floor: 0, TargetFloor: 8, Passengers.Length: > 0, Stops: null },
                    $"No occupied local departure in {city.Name}");
                snapshot.Transport.Banks[index] = bank with { Definition = local };
                var legacy = JsonSerializer.Serialize(snapshot, SimulationRules.JsonOptions);
                var resumed = GameSession.Deserialize(catalog, rules, locations, legacy);
                resumed.Step();
                var moving = Car(resumed);
                Check(moving.Capacity == 8 && moving.Stops.SequenceEqual(Enumerable.Range(0, 9)) &&
                    moving.TargetFloor == 8 && moving.RemainingTicks == ride.Timer - 1 &&
                    moving.PassengerIds.SequenceEqual(ride.Passengers), $"Legacy ride changed in {city.Name}");

                string saved = resumed.Serialize();
                var copy = GameSession.Deserialize(catalog, rules, locations, saved);
                Check(copy.Serialize() == saved, $"Occupied elevator changed on reload in {city.Name}");
                int throughUnload = moving.RemainingTicks + local.DoorTicks + 1;
                resumed.Advance(throughUnload);
                copy.Advance(throughUnload);
                Check(ride.Passengers.All(id => copy.Transport.JourneyFor(id) is { Floor: 8, State: not JourneyState.Riding }),
                    $"Original riders did not unload on 8F in {city.Name}");
                resumed.Advance(120);
                copy.Advance(120);
                Check(copy.Serialize() == resumed.Serialize(), $"Elevator continuation diverged in {city.Name}");
            }
        }));
        cases.Add(("Local towers: a visiting design survives an active furnished save", () =>
        {
            var game = LocalTowerScenario.Furnished(catalog, rules, locations, "tokyo", "transit");
            string id = LocalRoomCatalog.ForLocation("tokyo").First(room => room.OriginId == "osaka" && room.Role == "Office").Id;
            var result = game.BuildRoom(id, 34, 8);
            Check(result.Success, result.Message);
            game.Advance(600);
            var saved = game.Serialize();
            var loaded = GameSession.Deserialize(catalog, rules, locations, saved);
            var office = loaded.World.Rooms.Single(room => room.Id == result.EntityId);
            Check(loaded.LocationId == "tokyo" && loaded.SiteId == "transit" && office.DefinitionId == id &&
                catalog.Get(office.DefinitionId).Local?.OriginId == "osaka", "Lost the visiting design.");
            Check(loaded.Serialize() == saved, "Active furnished save changed on reload.");
        }));
        cases.Add(("Local towers: cleaning and utilities support a full day in Tokyo", () =>
        {
            var game = LocalTowerScenario.Furnished(catalog, rules, locations);
            var local = game.World.Rooms.Where(room => catalog.Get(room.DefinitionId).Local != null)
                .Select(room => room.Id).ToHashSet();
            for (int hour = 0; hour < 24; hour++)
            {
                game.Advance(3600);
                Check(local.All(game.HasUtilities), "Local room lost utilities at " + game.ClockText);
                Check(local.All(id => game.OperationFor(id)!.Cleanliness >= 35),
                    "Cleaning backlog closed a room at " + game.ClockText);
            }
            Check(game.ServiceTasks.Any(task => local.Contains(task.RoomId) && task.Status == ServiceTaskStatus.Completed &&
                task.Kind is ServiceTaskKind.Cleaning or ServiceTaskKind.CleaningAndMaintenance), "No completed cleaning.");
            Check(game.CompletedTrips > 0, "No guests or employees traveled.");
            var saved = game.Serialize();
            Check(GameSession.Deserialize(catalog, rules, locations, saved).Serialize() == saved,
                "Furnished save changed after a full day.");
        }));
    }

    private static void Check(bool success, string detail)
    {
        if (!success) throw new InvalidOperationException(detail);
    }
}
