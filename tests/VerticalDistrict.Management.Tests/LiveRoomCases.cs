using System.Diagnostics;
using VerticalDistrict.Core.Simulation;

public static partial class Program
{
    private static void RegisterLiveRoomCases(Action<string, Action> test)
    {
        test("Live rooms: a lease, a passing commuter and a worker at a desk are distinct", () =>
        {
            var game = InhabitedScenario.Create(Catalog, Rules, Locations);
            long office = game.World.Rooms.Single(r => r.DefinitionId == "office").Id;
            long lobby = game.World.Rooms.Single(r => r.DefinitionId == "lobby").Id;
            Check(game.RoomActivity()[office] is { State: "vacant", Present: 0 }, "Missing office vacancy.");
            game.Advance(300);
            var rush = game.RoomActivity();
            Check(game.PresentationFor(lobby).Inside > 0 && rush[lobby].Present == 0 &&
                rush[office] is { State: "quiet", Present: 0, Capacity: 8 }, "Passengers filled a room before arrival.");
            Until(game, () => game.PresentationFor(office).VisitorsInside == 8, 750, "Missing office workers.");
            var full = game.RoomActivity();
            var view = game.PresentationFor(office);
            Check(full[office] == view.LiveActivity && view.LiveActivity is { State: "busy", Present: 8, StaffInside: 0 }
                && rush[office].Present == 0, "Published snapshots changed or diverged.");
            for (int n = 0; n <= 8; n++)
            {
                var room = view with { Occupants = view.Occupants.Take(n).ToArray() };
                Check(room.LiveActivity.State == (n == 0 ? "quiet" : n < 6 ? "some" : "busy") &&
                    (room.SpriteState == RoomVisualState.Busy) == (n >= 6), "Busy threshold disagrees with sprite state.");
            }
            var reader = game.ForkForSimulation();
            Check(ReferenceEquals(full, reader.RoomActivity()), "Detached report repeated an unchanged snapshot.");
            Succeed(game.SetOpen(office, false));
            Check(game.RoomActivity()[office] is { State: "closed", Present: 8 }
                && reader.RoomActivity()[office] == full[office] && Restore(game).RoomActivity()[office] == game.RoomActivity()[office],
                "A paused edit leaked to the report reader or lost an occupant.");
        });

        test("Live rooms: empty shop, disabled supply and demolition invalidate the right snapshot", () =>
        {
            var game = InhabitedScenario.Create(Catalog, Rules, Locations);
            long shop = game.World.Rooms.Single(r => r.DefinitionId == "shop").Id;
            game.Advance(7500);
            string saved = game.Serialize();
            var before = game.RoomActivity();
            Check(before[shop] is { State: "quiet", Present: 0, Capacity: 18 }
                && game.Serialize() == saved, "A quiet store gained customers or a snapshot mutated play.");
            Succeed(game.SetUtilitySupply("Grid", false));
            Check(game.RoomActivity()[shop] is { State: "closed", Present: 0 }, "A power loss left the store open.");
            Succeed(game.SetUtilitySupply("Grid", true));
            Check(game.RoomActivity()[shop] == before[shop], "Power restoration kept the outage snapshot.");
            Succeed(game.SetOpen(shop, false));
            Check(game.RoomActivity()[shop] is { State: "closed", Present: 0 }, "The closed store is still open.");
            Succeed(game.DemolishRoom(shop, game.QuoteDemolition(shop)));
            Check(!game.RoomActivity().ContainsKey(shop) && before[shop].State == "quiet", "Demolition kept a stale binding.");
        });

        test("Live rooms: serial and coordinated batches publish the same people and room states", () =>
        {
            GameSession Run(int workers)
            {
                var game = InhabitedScenario.Create(Catalog, Rules, Locations);
                game.Advance(290);
                using var pool = new TowerWorkerPool(workers);
                using var lane = new SimulationLane(new FixedStepRunner(Rules), pool);
                var watch = Stopwatch.StartNew();
                for (int i = 0; i < 32; ++i)
                {
                    game = lane.Advance(game, .25);
                    while (lane.Pending && watch.Elapsed.TotalSeconds < 20)
                    {
                        Thread.Yield();
                        game = lane.Advance(game, 0);
                    }
                    Check(!lane.Pending && lane.Failure == null, lane.Failure ?? "Publication timed out.");
                    var detached = game.ForkForSimulation().RoomActivity();
                    Check(ReferenceEquals(game.RoomActivity(), detached)
                        && detached.All(pair => pair.Value == game.PresentationFor(pair.Key).LiveActivity),
                        "A batch skipped or published stale activity.");
                }
                return game;
            }
            var serial = Run(0);
            var parallel = Run(4);
            Check(serial.Serialize() == parallel.Serialize() &&
                serial.RoomActivity().OrderBy(r => r.Key).SequenceEqual(parallel.RoomActivity().OrderBy(r => r.Key)),
                "Worker count changed the published tower.");
        });
    }
}
