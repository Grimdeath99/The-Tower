using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Transport;

internal static class TransportSkyCases
{
    public static void Register(List<(string, Action)> cases, ContentCatalog catalog)
    {
        cases.Add(("Skybridge: express to local via real ports, no deck endpoints or atrium stops", Transfer));
        cases.Add(("Skybridge: opposing visitors finish after closure and reload, a second crossing stays open", Closure));
        cases.Add(("Skybridge: incomplete approach leaves a closed hall safely and retries after reopening", ClosedApproach));
        cases.Add(("Skybridge: pending removal, cancellation, safe arrival and accurate crossing credit", Removal));
        cases.Add(("Skybridge: 250-storey, three-wing rush counts each completed traversal once", Rush));
        cases.Add(("Skybridge: current and legacy snapshots reject obstructed installations and phantom walks", InvalidSaves));
        cases.Add(("Sky Lobby: lift stops, stairs and paired escalators share tall halls and respect closures", SharedTransport));

        ConstructionWorld Site(int top = 25, bool third = false)
        {
            var world = new ConstructionWorld(catalog, startingCash: 2_500_000_000, rank: 7);
            Good(world.BuildLobby(0, 0, 8, 1));
            for (int level = 1; level <= top; level++)
            {
                Good(world.BuildFloorSpan(level, 0, 16));
                Good(world.BuildFloorSpan(level, 24, third ? 48 : 40));
                if (third) Good(world.BuildFloorSpan(level, 56, 72));
            }
            return world;
        }

        void Transfer()
        {
            var world = Site();
            for (int level = 26; level <= 30; level++) Good(world.BuildFloorSpan(level, 32, 40));
            var network = new TransportSystem(world);
            Good(network.InstallBank(new(1, 2, 0, 25, [0, 25], TypeId: "express")));
            Good(network.InstallBank(new(2, 35, 25, 30, [25, 26, 27, 28, 29, 30])));
            Good(world.BuildSkyLobby(25, 8, 16, 3));
            Good(world.BuildSkyLobby(25, 24, 32, 2));
            Check(!network.CanReach(25, 2, 25, 15), "Unfinished hall admitted travellers");
            Finish(world);
            Check(network.CanReach(25, 2, 25, 15) && !network.CanReach(0, 2, 30, 35), "Standalone transfer hall");
            Good(network.ValidateBank(new(3, 10, 0, 25, [0, 25])));
            Good(network.ValidateStair(24, 9));
            Good(network.ValidateEscalator(24, 9, 1));
            var bridge = Id(world.BuildSkybridge(25, 24, 15));
            Check(!network.CanReach(0, 2, 30, 35), "Unfinished deck provided access");
            Finish(world);
            Check(network.SkyRouteOpen(bridge) && network.CanTravelStepFree(0, 2, 30, 35)
                && network.CanAccessAny(0, 2, 35, [25], TransportActivity.Public), "Missing transfer");
            Check(network.NearestArrival(0, 2, 25, 32, TransportActivity.Public) is { BankId: 2 },
                "Nearest local arrival ignored an open deck");
            Check(!network.CanReach(0, 2, 25, 18) && !network.CanReach(0, 2, 26, 24)
                && !network.CanReach(0, 2, 26, 8) && !network.CanReach(0, 2, 27, 8), "Walking on air");
            var route = network.DiagnoseRoute(0, 2, 30, 35).Route;
            Check(route.Count(l => l.Kind == RouteKind.Elevator) == 2 &&
                route.Contains(new RouteLeg(RouteKind.Walk, 25, 15, 25, 24)), "No explicit port-to-port walk");
            Good(network.RequestJourney(1, 0, 2, 30, 35));
            Good(network.RequestJourney(2, 30, 35, 0, 2));
            Advance(network, 500);
            Check(world.SkyById(bridge)!.Crossings == 2 && network.Journeys.All(j =>
                j.State == JourneyState.Arrived && j.TransferCount == 1), "Express transfer count");
            Good(network.SetBankOutOfService(2, true));
            Check(!network.CanReach(0, 2, 30, 35), "Disabled onward lift offered a journey");
            Check(network.NearestArrival(0, 2, 25, 32, TransportActivity.Public) is { BankId: 1 },
                "Lost the express lift on the opposite side");
        }

        void Closure()
        {
            var world = Site();
            var first = Span(world, 25);
            var second = Span(world, 24);
            var network = new TransportSystem(world);
            Good(network.BuildStair(24, 2));
            Good(network.BuildStair(24, 35));
            Good(network.RequestJourney(1, 25, 15, 25, 35));
            Good(network.RequestJourney(2, 25, 24, 25, 2));
            Advance(network, 4);
            Check(network.SkyOccupancy(first.Id) == 2 && network.SkyOccupancy(first.LeftLobbyId) == 0 &&
                world.SkyById(first.Id)!.Crossings == 0, "Early credit or duplicated population");
            Good(world.SetSkyClosed(first.RightLobbyId, true));
            Check(!network.SkyRouteOpen(first.Id) && network.SkyRouteOpen(second.Id) &&
                !network.CanReach(25, 2, 25, 24), "Closed landing still accessible");
            Good(network.RequestJourney(3, 25, 2, 25, 35));
            Check(network.JourneyFor(3)!.RemainingRoute!.Contains(new RouteLeg(RouteKind.Walk, 24, 15, 24, 24)),
                "New passenger ignored detour");
            network = Reload(ref world, network);
            Check(network.SkyOccupancy(first.Id) == 2 && !network.CancelJourney(1).Success, "Lost committed crossing");
            Advance(network, 5);
            Check(world.SkyById(first.Id)!.Crossings == 2 && !network.SkyBusy(first.Id), "Landing credit timing");
            network = Reload(ref world, network);
            Advance(network, 100);
            Check(network.Journeys.All(j => j.State == JourneyState.Arrived) &&
                world.SkyById(second.Id)!.Crossings == 1, "Closed landing stranded a committed passenger");
            Good(world.SetSkyClosed(first.RightLobbyId, false));
            Check(network.DiagnoseRoute(25, 2, 25, 35).Route.Contains(new RouteLeg(RouteKind.Walk, 25, 15, 25, 24)),
                "Reopened landing did not restore shortest path");
        }

        void ClosedApproach()
        {
            var world = Site();
            var span = Span(world, 25);
            var network = new TransportSystem(world);
            Good(network.RequestJourney(1, 25, 2, 25, 35));
            Advance(network, 8);
            Good(world.SetSkyClosed(span.LeftLobbyId, true));
            Advance(network, 5);
            Check(!network.CrossingSkybridge(1) && network.SkyBusy(span.LeftLobbyId),
                "A walker entered the deck after the near side closed");
            network = Reload(ref world, network);
            Advance(network, 8);
            Check(network.JourneyFor(1) is { State: JourneyState.Unreachable, X: 7 }
                && !network.SkyBusy(span.LeftLobbyId), "Visitor was trapped inside the closed hall");
            Good(world.SetSkyClosed(span.LeftLobbyId, false));
            Advance(network, 40);
            Check(network.JourneyFor(1)!.State == JourneyState.Arrived && world.SkyById(span.Id)!.Crossings == 1,
                "Reopened landing did not recover its old journey");
        }

        void Removal()
        {
            var world = Site();
            var span = Span(world, 25);
            var network = new TransportSystem(world, new() { WalkTicksPerBay = 2 });
            Good(network.RequestJourney(1, 25, 15, 25, 24));
            Check(network.SkyBusy(span.Id) && network.SkyOccupancy(span.Id) == 0,
                "First step should reserve the span before actual entry");
            Advance(network, 5);
            Good(world.SetSkyPending(span.Id, true));
            Check(!network.CanReach(25, 15, 25, 24), "Span admitted people during removal");
            Good(world.SetSkyPending(span.Id, false));
            Check(network.CanReach(25, 15, 25, 24), "Cancellation failed to restore path");
            Good(world.SetSkyPending(span.Id, true));
            network = Reload(ref world, network);
            Advance(network, 12);
            Check(network.SkyBusy(span.Id) && world.SkyById(span.Id)!.Crossings == 0, "Partial crossing credited");
            Advance(network, 1);
            Check(!network.SkyBusy(span.Id) && world.SkyById(span.Id)!.Crossings == 1, "Completed crossing omitted");
            Good(world.RemoveSky(span.Id));
            network = Reload(ref world, network);
            Check(!network.CanReach(25, 15, 25, 24), "Orphaned crossing after demolition");
        }

        void InvalidSaves()
        {
            var world = Site();
            for (int level = 1; level < 25; level++) Good(world.BuildFloorSpan(level, 16, 24));
            var profile = new TransportRuleset();
            profile = profile with
            {
                Placement = profile.Placement.Select(p => p with { HorizontalClearanceBays = 1 }).ToArray()
            };
            // Both the shaft and its landing clearance may share a Sky Lobby.
            // Neither may overlap the attached bridge.
            var before = new TransportSystem(world, profile);
            Good(before.InstallBank(new(1, 7, 0, 25, [0, 25])));
            Good(before.InstallBank(new(2, 11, 0, 25, [0, 25])));
            Good(before.BuildStair(24, 25));
            Good(before.BuildEscalator(24, 30, 1));
            var snapshot = before.CaptureSnapshot();
            var span = Span(world, 25);
            void Reject(TransportSnapshot data)
            {
                try { TransportSystem.RestoreSnapshot(world, data, profile); }
                catch (ArgumentException error) when (error.Message.Contains("Sky Lobby") || error.Message.Contains("Skybridge") ||
                    error.Message.Contains("floor coverage")) { return; }
                throw new InvalidOperationException("Accepted impossible saved geometry");
            }
            foreach (int schema in new[] { 3, 4 })
            {
                foreach (var bank in snapshot.Banks)
                {
                    var saved = schema == 4 ? bank : bank with { Definition = bank.Definition with { Landings = null } };
                    var valid = snapshot with { SchemaVersion = schema, Banks = [saved], Stairs = [] };
                    TransportSystem.RestoreSnapshot(world, valid, profile);
                    foreach (int bay in new[] { 15, 16 })
                        Reject(valid with { Banks = [saved with { Definition = saved.Definition with { X = bay } }] });
                }
                foreach (var stair in snapshot.Stairs)
                {
                    var valid = snapshot with { SchemaVersion = schema, Banks = [], Stairs = [stair] };
                    TransportSystem.RestoreSnapshot(world, valid, profile);
                    Reject(valid with { Stairs = [stair with { X = 16 }] });
                }
            }
            var network = new TransportSystem(world, profile);
            Good(network.RequestJourney(1, 25, 15, 25, 24));
            var live = network.CaptureSnapshot();
            var bad = live.Journeys[0] with { X = 14, Route = [new(RouteKind.Walk, 25, 14, 25, 24)] };
            Reject(live with { Journeys = [bad] });
            Reject(live with { Journeys = [live.Journeys[0] with { LegDuration = 1, RemainingTicks = 1 }] });
            Good(world.SetSkyClosed(span.Id, true));
            Reject(live with { Journeys = [bad] });
            Good(world.RemoveSky(span.Id));
            Reject(live);
        }

        void SharedTransport()
        {
            foreach (int height in new[] { 1, 2, 3 })
            foreach (bool paidUpperFloors in new[] { false, true })
            {
                int roof = 25 + height;
                var world = Site(paidUpperFloors ? roof : 25);
                var hall = Id(world.BuildSkyLobby(25, 0, 16, height));
                Finish(world);
                if (!paidUpperFloors) Good(world.BuildFloorSpan(roof, 0, 16));
                var network = new TransportSystem(world);
                Check(!network.SkyLandingConnected(hall, true), "Isolated wing gained a transfer");
                Good(network.InstallBank(new(1, 2, 0, roof, [0, 25, roof], TypeId: "express")));
                Check(network.SkyLandingConnected(hall, true) && network.CanTravelStepFree(0, 2, roof, 2),
                    "Lift failed to serve the hall and roof");
                for (int floor = 26; floor < roof; floor++)
                {
                    Check(!network.Banks.Single().Definition.Landings!.Contains(floor) &&
                        !network.ValidateBank(new(2, 4, 25, roof, [25, floor, roof])).Success,
                        "A paid or empty atrium became a lift stop");
                }
                foreach (var (x, direction) in new[] { (6, 0), (11, 1) })
                {
                    Check(network.StairRunHeight(25, x, direction) == height, "Incorrect automatic sky run height");
                    var result = network.BuildStairRun(25, x, height, 100, direction);
                    Good(result);
                    Check(result.CostMinor == height * 100, "Stack charged the wrong number of flights");
                }
                Check(network.SkySupportRequired(world.SkyById(hall)!) == (height > 1 && !paidUpperFloors),
                    "Removal ignored the underlying slab");
                network = Reload(ref world, network);
                Check(network.Stairs.Count == 2 * height && network.CanReach(25, 12, roof, 12)
                    && network.CanReach(roof, 12, 25, 12), "Lost two-way linkage");
                if (height > 1)
                    Check(!network.CanReach(25, 6, 26, 9), "Unsupported gap between flights became a corridor");
                Good(network.RequestJourney(1, 25, 6, roof, 6));
                Good(network.RequestJourney(2, 25, 11, roof, 11));
                Good(network.RequestJourney(3, 25, 2, 0, 2));
                Advance(network, 2);
                Good(world.SetSkyClosed(hall, true));
                Check(!network.CanReach(25, 6, roof, 6) && !network.CanReach(0, 2, 25, 2)
                    && network.CanReach(0, 2, roof, 2), "Closure blocked express through service or admitted a new trip");
                network = Reload(ref world, network);
                Advance(network, 40);
                Check(network.JourneyFor(1)!.State == JourneyState.Arrived &&
                    network.JourneyFor(2)!.State == JourneyState.Arrived, "Travellers stuck inside a closed atrium");
                Good(world.SetSkyClosed(hall, false));
                Check(network.CanReach(25, 6, roof, 6) && network.CanReach(0, 2, 25, 2), "Reopening failed");
            }
        }

        void Rush()
        {
            var world = Site(249, true);
            var a = Span(world, 249);
            var b = Span(world, 249, 32);
            var network = new TransportSystem(world);
            for (int id = 1; id <= 256; id++)
                Good(network.RequestJourney(id, 249, id % 2 == 0 ? 2 : 68, 249, id % 2 == 0 ? 68 : 2));
            Advance(network, 75);
            foreach (var id in new[] { a.Id, b.Id })
                Check(world.SkyById(id) is { Crossings: 256, CrossingsToday: 256 } && network.SkyOccupancy(id) == 0,
                    "Incorrect totals under load");
            world.ResetSkyDaily();
            Check(world.SkyById(a.Id) is { Crossings: 256, CrossingsToday: 0 }, "Day reset discarded lifetime totals");
        }
    }

    private static SkyStructure Span(ConstructionWorld world, int floor, int x = 0)
    {
        Good(world.BuildSkyLobby(floor, x + 8, x + 16, 1));
        Good(world.BuildSkyLobby(floor, x + 24, x + 32, 1));
        Finish(world);
        var id = Id(world.BuildSkybridge(floor, x + 15, x + 24));
        Finish(world);
        return world.SkyById(id)!;
    }
    private static void Finish(ConstructionWorld world)
    {
        int ticks = world.SkyStructures.Max(s => s.WorkRemaining);
        for (int i = 0; i < ticks; i++) world.StepSkyWork();
    }
    private static TransportSystem Reload(ref ConstructionWorld world, TransportSystem network)
    {
        var json = JsonSerializer.Serialize(network.CaptureSnapshot());
        world = ConstructionWorld.FromSnapshot(world.Catalog, world.CaptureSnapshot(), world.SiteWidth);
        return TransportSystem.RestoreSnapshot(world, JsonSerializer.Deserialize<TransportSnapshot>(json)!, network.Ruleset);
    }
    private static void Advance(TransportSystem network, int ticks)
    {
        for (int i = 0; i < ticks; i++) network.Step(network.CurrentTick + 1);
    }
    private static long Id(CommandResult result) { Good(result); return result.EntityId!.Value; }
    private static void Good(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool success, string message) { if (!success) throw new InvalidOperationException(message); }
}
