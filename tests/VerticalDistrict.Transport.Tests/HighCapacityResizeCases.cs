using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Transport;

internal static class HighCapacityResizeCases
{
    internal static void Register(List<(string, Action)> cases, ContentCatalog catalog)
    {
        foreach (var model in new[] { HighCapacityLift.Large, HighCapacityLift.ExpressLarge })
        {
            cases.Add(($"Resize: {model.Name} extends at either end while carrying passengers", () =>
            {
                const int x = 8;
                int lastBay = x + 2 * model.Width - 1;
                var world = new ConstructionWorld(catalog, 2_500_000_000, 7);
                Good(world.BuildLobby(0, 7, 17, 3));
                for (int f = 3; f <= 20; f++) Good(world.BuildFloorSpan(f, 7, 17));
                Good(world.BuildFloorSpan(21, 7, lastBay)); // The second shaft lacks one bay.
                var t = new TransportSystem(world);
                var plan = model.Definition(1, x, 5, 15, 2, [8], carsPerShaft: 2);
                Check(!t.ValidateInstallBank(plan with { Stops = [5, 8], Landings = [5, 8] }).Success &&
                    !t.ValidateInstallBank(plan with { Stops = [8, 15], Landings = [8, 15] }).Success,
                    "A new bank omitted an end stop.");
                Good(t.InstallBank(plan));
                Good(t.ConfigureCar(1, 1, [5, 15], 5));
                Good(t.RequestJourney(1, 5, x, 15, x));
                while (t.CurrentTick < model.DoorTicks + 10) t.Step(t.CurrentTick + 1);
                Check(t.Cars.Any(c => c is { State: CarState.Traveling, PassengerCount: 1 }), "Expected a live ride.");

                long rate = catalog.FloorConstructionCostMinor;
                long cash = world.CashMinor;
                var before = JsonSerializer.Serialize(t.CaptureSnapshot());
                Check(!t.ResizeBank(1, 5, 21, rate).Success && !t.ResizeBank(1, 2, 15, rate).Success &&
                    world.CashMinor == cash && before == JsonSerializer.Serialize(t.CaptureSnapshot()),
                    "An unsupported shaft end or a lobby void was accepted or changed the bank.");
                var cars = JsonSerializer.Serialize(t.Cars);
                var riders = JsonSerializer.Serialize(t.Journeys);
                foreach (int bottom in new[] { 5, 0 })
                {
                    before = JsonSerializer.Serialize(t.CaptureSnapshot());
                    var draft = t.GetResizeDefinition(1, bottom, 20);
                    Check(draft != null && draft.TypeId == model.Id && draft.MinFloor == bottom &&
                        draft.MaxFloor == 20 && t.PhysicalShafts(draft).Length == 2, "Incorrect resize preview.");
                    var quote = t.ValidateResizeBank(1, bottom, 20, rate);
                    Good(quote);
                    Check(quote.CostMinor == 5 * 2 * model.ShaftLevelMinor && world.CashMinor == cash &&
                        before == JsonSerializer.Serialize(t.CaptureSnapshot()), "Preview mutated or mispriced the bank.");
                    Good(t.ResizeBank(1, bottom, 20, rate));
                    cash -= quote.CostMinor;
                    Check(world.CashMinor == cash && t.Occupies(lastBay, bottom) && t.Occupies(lastBay, 20) &&
                        t.MachineryAt(lastBay, 16) == null && t.MachineryAt(lastBay, 21)?.Definition.Id == 1,
                        "Extension price, shaft footprint or drive location disagreed with the preview.");
                }

                t = TransportSystem.RestoreSnapshot(world, t.CaptureSnapshot());
                Check(cars == JsonSerializer.Serialize(t.Cars) && riders == JsonSerializer.Serialize(t.Journeys),
                    "Extension or reload changed car settings, position or passengers.");
                int[] available = [0, .. Enumerable.Range(3, 18)];
                Check(!t.CanReach(5, x, 20, x) && !t.CanReach(0, x, 5, x) &&
                    t.Cars.All(c => t.AvailableCarLandings(1, c.CarId).SequenceEqual(available)),
                    "New landings served automatically or exposed lobby voids.");
                int idle = t.Cars.First(c => c.State == CarState.Idle).CarId;
                Good(t.ConfigureCar(1, idle, [0, 5, 15, 16, 20]));
                t = TransportSystem.RestoreSnapshot(world, t.CaptureSnapshot());
                Check(t.CanReach(0, x, 20, x) && t.CanReach(15, x, 16, x),
                    "The extended shaft could not serve both new ends and an adjacent stop.");
            }));

            cases.Add(($"Resize: {model.Name} shortens only after the last scheduled stop is removed", () =>
            {
                var world = new ConstructionWorld(catalog, 2_500_000_000, 7);
                for (int floor = 1; floor <= 5; floor++) Good(world.BuildFloorSpan(floor, 0, 12));
                var t = new TransportSystem(world);
                Good(t.InstallBank(model.Definition(1, 2, 0, 5, 2, [])));
                Good(t.RemoveManagedCar(1, 2));
                var routes = new StopSchedule([0, 5], [0, 3], [0, 3], [0, 3]);
                Good(t.ConfigureCar(1, 1, routes.For(t.ActiveStandbyPeriod), null, stopSchedule: routes));
                var cash = world.CashMinor;
                Check(!t.ResizeBank(1, 0, 4, world.FloorCostMinor).Success, "Removed a scheduled landing.");
                routes = routes with { Morning = [0, 3] };
                Good(t.ConfigureCar(1, 1, [0, 3], null, stopSchedule: routes));
                Good(t.ResizeBank(1, 0, 4, world.FloorCostMinor));
                t = TransportSystem.RestoreSnapshot(world, t.CaptureSnapshot());
                Check(world.CashMinor == cash && t.MachineryAt(2, 5)?.Definition.Id == 1
                    && t.Cars.Single().Stops.SequenceEqual([0, 3]), "Shortening changed a route or gave a refund.");
                Good(t.AddManagedCar(1, 2));
                Check(t.Cars.Single(c => c.ShaftId == 2).Stops.All(f => f <= 4), "Refit kept a removed landing.");
            }));
        }
    }

    private static void Good(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool success, string message) { if (!success) throw new InvalidOperationException(message); }
}
