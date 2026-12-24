using System.Diagnostics;
using System.Text;
using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal sealed class SaveContinuationCases(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
{
    public void Register(List<(string Name, Action Test)> cases)
    {
        cases.Add(("Save checkpoint: moving lift with a queue", Lift));
        cases.Add(("Save checkpoint: work in progress and people crossing on floor 25", Bridge));
        cases.Add(("Save checkpoint: checked-in hotel guest", Hotel));
        cases.Add(("Save checkpoint: pending charges settle once on retry", Billing));
        cases.Add(("Save checkpoint: preview reflects occupied bays, basement, lift and tall lobby", Preview));
        cases.Add(("Save checkpoint: 20, 100 and 250 floor capture and restore benchmark", Benchmark));
    }

    private static void Check(bool success, string message)
    {
        if (!success) throw new InvalidOperationException(message);
    }

    private static void Must(CommandResult result) => Check(result.Success, result.Message);
    private static string Encode(SessionSnapshot snapshot) => JsonSerializer.Serialize(snapshot, SimulationRules.JsonOptions);
    private GameSession Restore(string json) => GameSession.Deserialize(catalog, rules, locations, json);

    private sealed class Files(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations) : IDisposable
    {
        private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("vd-checkpoint-");
        public readonly string TowerId = Guid.NewGuid().ToString("N");
        public string Folder => _directory.Name;
        public SaveLibrary Open() => new(_directory.FullName, Path.Combine(_directory.FullName, "legacy"),
            catalog, rules, locations);

        public void Dispose()
        {
            foreach (var file in _directory.EnumerateFiles()) file.Delete();
            _directory.Delete();
        }
    }

    // Both branches get identical inputs after capture. Compare every tick, including
    // intermediate states where a misplaced rider or duplicated payment could disappear.
    private void Compare(GameSession live, Action<GameSession>? input = null)
    {
        using var files = new Files(catalog, rules, locations);
        var frozen = live.CaptureSnapshot();
        var original = live.Serialize();
        files.Open().NewManual(frozen, files.TowerId, 2, "Checkpoint");
        var reopened = files.Open();
        var loaded = reopened.Load(reopened.Discover().Entries.Single());
        Check(loaded.TowerId == files.TowerId && loaded.Speed == 2, "Tower or simulation speed changed.");
        var copy = loaded.Game;
        Check(copy.Serialize() == original, "Restored state differs at the save boundary.");
        input?.Invoke(live);
        input?.Invoke(copy);
        for (int i = 0; i < 200; i++)
        {
            live.Step();
            copy.Step();
            Check(live.Serialize() == copy.Serialize(), $"Restored session diverged at tick {live.Tick}.");
        }
        Check(Encode(frozen) == original, "Delayed encoding saw changes made after capture.");
    }

    private void Lift()
    {
        var game = OfficeCommuteScenario.Create(catalog, rules, locations);
        bool Moving() => game.Transport.Cars.Any(c => c.State == CarState.Traveling && c.PassengerCount > 0)
            && game.Transport.Metrics.Waiting > 0;
        for (int i = 0; i < 900 && !Moving(); i++) game.Step();
        Check(Moving(), "The fixture missed the morning rush.");
        Compare(game);
    }

    private void Bridge()
    {
        var game = new GameSession(catalog, rules, locations, sandbox: true);
        Must(game.BuildLobby(0, 6, 18, 1));
        for (int level = 1; level <= 28; level++)
        {
            Must(game.BuildFloorSpan(level, 6, 26));
            Must(game.BuildFloorSpan(level, 34, 54));
        }
        Must(game.Transport.InstallBank(new(1, 12, 0, 25, [0, 25], TypeId: "express"), rules.ElevatorCostMinor));
        Must(game.Transport.InstallBank(new(2, 45, 25, 28, [25, 28]), rules.ElevatorCostMinor));
        Must(game.BuildSkyLobby(25, 18, 26, 3));
        Must(game.BuildSkyLobby(25, 34, 42, 2));
        game.Advance(catalog.SkyRates.LobbyWorkTicks);
        using var files = new Files(catalog, rules, locations);
        var library = files.Open();
        var before = library.NewManual(game.CaptureSnapshot(), files.TowerId, 0, "Before the skybridge");
        library.NewManual(game.CaptureSnapshot(), files.TowerId, 0, "Same title");
        var balance = game.World.CashMinor;
        Must(game.BuildSkybridge(25, 25, 34));
        game.Advance(4);
        var bridge = game.World.SkyAt(28, 25)!;
        Check(bridge.WorkRemaining > 0, "Expected unfinished work.");
        var building = TowerPreview.Capture(game);
        Check(building.Parts.Single(p => p.Type == TowerPreview.Kind.Bridge)
            is { X: 26, Floor: 25, Width: 8, Building: true }, "Construction preview lost the bridge span.");
        Compare(game);
        Check(game.SkyStatus(bridge.Id) == "Open", "Construction never completed.");
        Must(game.BuildRoom("office", 48, 28));
        for (int i = 0; i < 3600 && game.SkyPeople(bridge.Id) == 0; i++) game.Step();
        int people = game.SkyPeople(bridge.Id);
        Check(people > 0, "No passenger crossed the deck.");
        var connected = library.NewManual(game.CaptureSnapshot(), files.TowerId, 1, "Floor 25 connected");
        Check(before.Preview != null && !before.Preview.Parts.Any(p => p.Type == TowerPreview.Kind.Bridge)
            && before.Preview.Parts.Count(p => p.Type == TowerPreview.Kind.SkyLobby) == 2,
            "The original preview changed after building the bridge.");
        Check(connected.Preview != null && connected.Preview.Parts.Single(p => p.Type == TowerPreview.Kind.Bridge)
            is { X: 26, Floor: 25, Width: 8, Building: false }, "The preview did not show the completed span.");
        library.NewManual(game.CaptureSnapshot(), files.TowerId, 1, "Same title");
        RunFreshProcess(files.Folder);
        var reopened = files.Open();
        var listing = reopened.Discover().Entries;
        Check(listing.Count == 4 && before.Id != connected.Id && listing.All(s => s.TowerId == files.TowerId),
            "The two checkpoints were not independent saves of the same tower.");
        Check(Equals(before.Preview, listing.Single(s => s.Id == before.Id).Preview)
            && Equals(connected.Preview, listing.Single(s => s.Id == connected.Id).Preview),
            "Discovery reconstructed a different picture.");
        var newGame = reopened.Load(listing.Single(s => s.Name == "Floor 25 connected")).Game;
        var oldGame = reopened.Load(listing.Single(s => s.Name == "Before the skybridge")).Game;
        Check(newGame.SkyPeople(bridge.Id) == people && newGame.Serialize() == game.Serialize(),
            "Reopening the later save changed passengers on the bridge.");
        Check(oldGame.World.SkyAt(28, 25) == null && oldGame.World.CashMinor == balance,
            "Building the connection changed the earlier save.");
        Compare(game);
        Check(game.World.SkyById(bridge.Id)!.Crossings > 0, "Completed crossing was lost.");
    }

    private static void RunFreshProcess(string folder)
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, CreateNoWindow = true };
        // The runner can be started via dotnet <dll> or directly as an apphost.
        if (Path.GetFileNameWithoutExtension(start.FileName).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
            start.ArgumentList.Add(typeof(SaveContinuationCases).Assembly.Location);
        start.ArgumentList.Add("--reopen-bridge");
        start.ArgumentList.Add(folder);
        using var child = Process.Start(start)!;
        if (!child.WaitForExit(30000))
        {
            child.Kill();
            throw new TimeoutException("Timed out reopening floor 25 in a fresh process.");
        }
        Check(child.ExitCode == 0, "Fresh process failed to open the saved towers.");
    }

    // This process starts with fresh content registries and no cached session or slot IDs.
    public void ReopenBridge(string folder)
    {
        Check(folder == Path.GetFileName(folder) && folder.StartsWith("vd-checkpoint-", StringComparison.Ordinal),
            "Expected an isolated checkpoint directory.");
        var path = Path.Combine(Path.GetTempPath(), folder);
        var library = new SaveLibrary(path, Path.Combine(path, "legacy"), catalog, rules, locations);
        var listing = library.Discover().Entries;
        Check(listing.Count == 4 && listing.Select(e => e.Id).Distinct().Count() == 4, "Expected four independent IDs.");
        var before = library.Load(listing.Single(e => e.Name == "Before the skybridge")).Game;
        var after = library.Load(listing.Single(e => e.Name == "Floor 25 connected")).Game;
        Check(before.World.SkyAt(28, 25) == null && after.World.SkyAt(28, 25) is { IsBridge: true } span
            && after.SkyPeople(span.Id) > 0, "Missing saved crossing.");
        var duplicates = listing.Where(e => e.Name == "Same title").Select(e => library.Load(e).Game.Serialize());
        Check(duplicates.ToHashSet().SetEquals([before.Serialize(), after.Serialize()]), "Duplicate titles lost a checkpoint.");
    }

    private void Hotel()
    {
        var game = new GameSession(catalog, rules, locations, sandbox: true);
        Must(game.BuildRoom("lobby", 0, 0));
        Must(game.BuildRoom("hotel-room", 8, 0));
        var room = game.World.Rooms.Single(r => r.DefinitionId == "hotel-room").Id;
        for (int i = 0; i < 28800 && game.Occupancy(room) == 0; i++) game.Step();
        var paid = game.OperationFor(room)!.GrossRevenueMinor;
        Check(game.Occupancy(room) == 1 && paid > 0, "No paid stay.");
        Compare(game);
        Check(game.OperationFor(room)!.GrossRevenueMinor == paid, "Stay was charged twice.");
    }

    private void Preview()
    {
        var game = new GameSession(catalog, rules, locations, sandbox: true);
        Check(TowerPreview.Capture(game).Parts.Count == 0, "Vacant parcels have no facade.");
        Must(game.BuildLobby(0, 94, 103, 3));
        Must(game.BuildFloorSpan(-1, 94, 103));
        Must(game.BuildFloorSpan(3, 94, 103));
        Must(game.BuildRoom("office", 94, 3));
        Must(game.Transport.InstallBank(new(1, 101, -1, 3, [-1, 0, 3]), rules.ElevatorCostMinor));
        string original = game.Serialize();
        var preview = TowerPreview.Capture(game);
        Check(preview.LocationId == game.LocationId && preview.SiteId == game.SiteId
            && preview.Seconds == game.Tick + game.ClockOriginSeconds, "Incorrect city or local clock.");
        Check(preview.Parts.Single(p => p.Type == TowerPreview.Kind.Lobby) is { X: 94, Width: 9, Height: 3 },
            "The lobby footprint should retain the full height and width.");
        Check(preview.Parts.Where(p => p.Type == TowerPreview.Kind.Slab).Select(p => p.Floor).SequenceEqual([-1, 0, 3])
            && preview.Parts.All(p => p.X >= 94 && p.X + p.Width <= 103), "Basement or open lobby geometry changed.");
        Check(preview.Parts.Single(p => p.Type == TowerPreview.Kind.Room).ColorHex == catalog.Get("office").ColorHex
            && preview.Parts.Single(p => p.Type == TowerPreview.Kind.Shaft) is { Floor: -1, X: 101, Height: 5 }
            && preview.Parts.Single(p => p.Type == TowerPreview.Kind.Car).X == 101, "Missing office or lift detail.");
        Check(original == game.Serialize(), "Taking a picture changed the simulation.");
    }

    private void Billing()
    {
        var game = new GameSession(catalog, rules, locations);
        Must(game.BuildRoom("lobby", 0, 0));
        Must(game.BuildRoom("studio", 6, 0));
        var cafe = game.BuildRoom("cafe", 10, 0);
        Must(cafe);
        Must(game.SetOpen(cafe.EntityId!.Value, false));
        game.Advance(checked((int)game.Billing.NextDueTick - 1));
        // Same range fault as Finance.Tests. Hold the real invoice over midnight,
        // then free cash range on both branches so the next tick retries settlement.
        Must(game.World.ApplyOperatingTransaction(long.MaxValue - game.World.CashMinor, game.Tick,
            "Test.RangeInjection", null, "Hold invoice at the supported cash limit."));
        game.Step();
        var expected = game.PendingBills.Single().Obligations.Select(o => (o.RoomId, o.AmountMinor, o.Category));
        int first = game.World.Ledger.Count + 1;
        Compare(game, g => Must(g.World.ApplyOperatingTransaction(-200_000_000, g.Tick,
            "Test.RangeInjection", null, "Free cash range for settlement.")));
        var posted = game.World.Ledger.Skip(first).Select(e => (e.EntityId, e.AmountMinor, e.Category));
        Check(game.PendingBillingPeriods == 0 && posted.SequenceEqual(expected), "Wrong invoice postings or order.");
    }

    // Same mix and transfer layout as the transport reference workload. Keep
    // population fixed so the effect of longer towers and shafts stays visible.
    private GameSession MixedTower(int floors)
    {
        var game = new GameSession(catalog, rules, locations, sandbox: true);
        int top = floors - 1, mid = floors / 2 - 1;
        Must(game.BuildRoom("lobby", 0, 0));
        for (int floor = 1; floor <= top; floor++) Must(game.BuildFloorSpan(floor, 0, ConstructionWorld.LegacyWidth));
        Must(game.BuildRoom("service-room", 6, 0));
        Must(game.BuildRoom("utility-room", 10, 0));
        Must(game.BuildRoom("security-room", 15, 0));
        Must(game.BuildRoom("lobby", 16, mid));
        for (int i = 0; i < 12; i++) Must(game.BuildRoom("office", i % 4 * 5, top - i / 4));
        for (int i = 0; i < 3; i++)
        {
            Must(game.BuildRoom("studio", i * 4, top - 3));
            Must(game.BuildRoom("hotel-room", i * 3, top - 4));
        }
        Must(game.BuildRoom("cafe", 0, top - 5));
        Must(game.BuildRoom("shop", 5, top - 5));
        int[] stops = [mid, .. Enumerable.Range(top - 5, 6)];
        Must(game.Transport.InstallBank(new(1, 22, 0, mid, [0, mid], 16, 1, 2), rules.ElevatorCostMinor));
        Must(game.Transport.AddCar(1, 2, 23, rules.ElevatorCostMinor));
        Must(game.Transport.InstallBank(new(2, 25, mid, top, stops, 16, 1, 2), rules.ElevatorCostMinor));
        Must(game.Transport.AddCar(2, 2, 26, rules.ElevatorCostMinor));
        Must(game.Transport.InstallBank(new(3, 28, 0, mid, [0, mid], 4, 1, 2, ServiceOnly: true), rules.ElevatorCostMinor));
        Must(game.Transport.InstallBank(new(4, 30, mid, top, stops, 4, 1, 2, ServiceOnly: true), rules.ElevatorCostMinor));
        game.Advance(480);
        Check(game.PhysicalPopulation > 0 && game.World.Floors.Count == floors, "Invalid benchmark workload.");
        return game;
    }

    private void Benchmark()
    {
        const int trials = 7;
        foreach (int floors in new[] { 20, 100, 250 })
        {
            using var files = new Files(catalog, rules, locations);
            var library = files.Open();
            var game = MixedTower(floors);
            var reference = game.Serialize();
            var warmup = library.NewManual(game.CaptureSnapshot(), files.TowerId, 1, "Warmup");
            Check(library.Load(warmup).Game.Serialize() == reference, "Benchmark warmup did not round-trip.");
            var capture = new double[trials];
            var encode = new double[trials];
            var load = new double[trials];
            var write = new double[trials];
            var read = new double[trials];
            for (int i = 0; i < trials; i++)
            {
                var timer = Stopwatch.StartNew();
                var checkpoint = game.CaptureSnapshot();
                capture[i] = timer.Elapsed.TotalMilliseconds;
                timer.Restart();
                var json = Encode(checkpoint);
                encode[i] = timer.Elapsed.TotalMilliseconds;
                timer.Restart();
                var copy = Restore(json);
                load[i] = timer.Elapsed.TotalMilliseconds;
                Check(copy.Serialize() == reference, "Benchmark restore diverged.");
                timer.Restart();
                var entry = library.NewManual(checkpoint, files.TowerId, 1, "Trial");
                write[i] = timer.Elapsed.TotalMilliseconds;
                timer.Restart();
                var loaded = library.Load(entry);
                read[i] = timer.Elapsed.TotalMilliseconds;
                Check(loaded.Game.Serialize() == reference, "Portable file restore diverged.");
            }
            static double Median(double[] samples) => samples.Order().ElementAt(samples.Length / 2);
            Console.WriteLine($"{floors} floors, {game.World.Rooms.Count} rooms, {game.PhysicalPopulation} people, " +
                $"{Encoding.UTF8.GetByteCount(reference)} session JSON bytes. Median of {trials} trials (ms) " +
                $"capture {Median(capture):F2}, JSON encode {Median(encode):F2}, validate + restore {Median(load):F2}, " +
                $"portable save after capture {Median(write):F2}, portable load {Median(read):F2}.");
        }
    }
}
