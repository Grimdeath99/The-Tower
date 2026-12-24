using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

public static partial class Program
{
    private static void ForkConstruction()
    {
        var source = new ConstructionWorld(Catalog, 2_500_000_000, rank: 7);
        Succeed(source.BuildLobby(0, 0, 8, 1));
        Succeed(source.BuildFloorSpan(1, 0, 16));
        Succeed(source.BuildFloorSpan(1, 24, 40));
        Succeed(source.BuildSkyLobby(1, 8, 16, 1));
        Succeed(source.BuildSkyLobby(1, 24, 32, 1));
        int ticks = source.SkyStructures.Max(s => s.WorkRemaining);
        for (int i = 0; i < ticks; i++) source.StepSkyWork();
        var original = new TransportSystem(source);
        Succeed(source.BuildSkybridge(1, 15, 24));
        var deck = source.SkyStructures.Single(s => s.IsBridge);
        Check(!original.CanReach(1, 2, 1, 35), "Construction allowed an early crossing.");
        var before = JsonSerializer.Serialize(source.CaptureSnapshot());
        var world = source.ForkForSimulation();
        var network = original.ForkForSimulation(world);
        Check(JsonSerializer.Serialize(original.CaptureSnapshot()) == JsonSerializer.Serialize(network.CaptureSnapshot()),
            "Fork observed the unfinished structure before the next tick.");
        for (int i = 0; i < deck.WorkRemaining; i++) world.StepSkyWork();
        network.Step(1);
        Check(network.CanReach(1, 2, 1, 35), "Completed work did not invalidate the cached route.");
        for (int id = 1; id <= 72; id++) Succeed(network.RequestJourney(id, 1, 15, 1, 24));
        Succeed(world.SetSkyClosed(deck.Id, true));
        Check(!network.CanReach(1, 2, 1, 35), "Closing the new deck did not invalidate access.");
        using var pool = new TowerWorkerPool(4);
        pool.TryCoordinate(() =>
        {
            for (int tick = 2; tick <= 15; tick++) network.Step(tick);
            Check(world.SkyById(deck.Id)!.Crossings == 72, "A committed crossing was lost or counted twice.");
        })!.GetAwaiter().GetResult();
        Succeed(world.BuildFloorSpan(2, 0, 4));
        Succeed(world.BuildRoom("office", 0, 1));
        Check(JsonSerializer.Serialize(source.CaptureSnapshot()) == before && !original.CanReach(1, 2, 1, 35),
            "Changing a fork altered the published layout, construction timer, finances or routes.");
        var committed = JsonSerializer.Serialize(world.CaptureSnapshot());
        Succeed(source.ApplyOperatingTransaction(77, 0, "Test", null, "Separate deposit"));
        Check(JsonSerializer.Serialize(world.CaptureSnapshot()) == committed, "New deposit leaked into the fork.");
    }

    private static void ForkTransport()
    {
        var world = new ConstructionWorld(Catalog);
        Succeed(world.BuildFloor(1));
        var source = new TransportSystem(world);
        Succeed(source.InstallBank(new(1, 1, 0, 1, [0, 1], Capacity: 1)));
        for (int i = 1; i <= 5; i++) Succeed(source.RequestJourney(i, 0, 1, 1, 1));
        for (int i = 0; i < 50 && source.Cars[0].State != CarState.Traveling; i++) source.Step(source.CurrentTick + 1);
        Check(source.Metrics is { Riding: 1, Waiting: 4 }, "Missing live lift or hall queue.");
        string State(TransportSystem network) => JsonSerializer.Serialize(network.CaptureSnapshot());
        var before = State(source);
        int events = 0;
        source.TrafficObserved += (_, _, _, _) => events++;
        var copy = source.ForkForSimulation(world.ForkForSimulation());
        void Run(TransportSystem network)
        {
            Succeed(network.AddCar(1, 2));
            for (int i = 0; i < 100; i++) network.Step(network.CurrentTick + 1);
        }
        using var pool = new TowerWorkerPool(1);
        var work = pool.TryCoordinate(() => Run(copy))!;
        for (int x = 1; x < 32; x++)
            Check(source.CanReach(0, x, 1, x), "Concurrent inspection lost its route.");
        work.GetAwaiter().GetResult();
        Check(events == 0 && State(source) == before, "A car, rider, queue assignment or traffic callback leaked.");
        Run(source);
        Check(events > 0 && State(copy) == State(source), "Traffic diverged after independent advances.");
    }

    private static void ParallelTransport()
    {
        var world = new ConstructionWorld(Catalog, startingCash: 2_500_000_000, rank: 7);
        for (int level = 1; level <= 5; level++) Succeed(world.BuildFloor(level));
        var serial = new TransportSystem(world);
        Succeed(serial.InstallBank(new(1, 1, 0, 5, [0, 5], Capacity: 3, AdditionalShafts: [new(2, 1)])));
        Succeed(serial.InstallBank(new(2, 25, 0, 5, [0, 5], Capacity: 3, AdditionalShafts: [new(2, 25)])));
        Succeed(serial.BuildStair(0, 8));
        Succeed(serial.BuildEscalator(0, 16, 1));
        for (int id = 1; id <= 160; id++)
        {
            int x = (id % 4) switch { 0 => 1, 1 => 25, 2 => 8, _ => 16 };
            Succeed(serial.RequestJourney(id, 0, x, x is 1 or 25 ? 5 : 1, x, patienceTicks: 71));
        }
        Check(serial.Metrics.Waiting == 80 && serial.Journeys.Count(j => j.State == JourneyState.Walking) == 80,
            "Rush did not exercise both queues and both walking connections.");
        Succeed(world.BuildFloor(6)); // Invalidates all paths at the first worker step.
        var parallel = serial.ForkForSimulation(world.ForkForSimulation());
        var expected = new List<(TrafficEvent, long, int, int)>();
        var actual = new List<(TrafficEvent, long, int, int)>();
        serial.TrafficObserved += (kind, id, floor, wait) => expected.Add((kind, id, floor, wait));
        parallel.TrafficObserved += (kind, id, floor, wait) => actual.Add((kind, id, floor, wait));
        using var pool = new TowerWorkerPool(4);
        for (int tick = 1; tick <= 90; tick++)
        {
            if (tick is 4 or 14)
            {
                Succeed(serial.SetBankOutOfService(2, tick == 4));
                Succeed(parallel.SetBankOutOfService(2, tick == 4));
            }
            serial.Step(tick);
            pool.TryCoordinate(() => parallel.Step(tick))!.GetAwaiter().GetResult();
            Check(expected.SequenceEqual(actual), $"Traffic events reordered on tick {tick}.");
            Check(JsonSerializer.Serialize(serial.CaptureSnapshot()) == JsonSerializer.Serialize(parallel.CaptureSnapshot()),
                $"Passenger, lift, queue or layout mismatch on tick {tick}.");
        }
        Check(actual.Any(e => e.Item1 == TrafficEvent.Abandoned) && actual.Any(e => e.Item1 == TrafficEvent.CompletedRide),
            "Rush did not exercise queue expiry and completed rides.");
    }
}
