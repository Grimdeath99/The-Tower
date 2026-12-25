# Elevator standby schedules

The [player guide](ELEVATOR_MANAGEMENT.md#daily-standby-schedules) includes the four time windows, a screenshot of Car 6 at 12:30 and a complete eight-car example.

## Runtime integration

Vertical District runs the main Godot scene and simulation in C#. The workspace contained elevator artwork in `vd_world/art`. The separate GDScript runtime and test scripts named in the brief were absent. This implementation uses the existing F10 window, passenger dispatcher, sprite renderer, worker pool and save browser.

| Component | Responsibility |
|---|---|
| `Scripts/Main.LiftSchedule.cs` and `Main.LiftManagement*.cs` | Edit one car in the paused window, constrain menus to its draft stops, highlight the current period and restore the previous speed on close. |
| `src/VerticalDistrict.Core/Transport/StandbySchedule.cs` | Define the immutable choices, derive the period from the clock and format the displayed time. |
| `TransportCarSettings.cs` and `TransportSystem.cs` | Validate before applying, preserve active service and use the incoming tick for each movement step. |
| `TransportModels.cs` and `TransportPersistence.cs` | Expose choices through car reports, capture schedules, validate the restored preference against the clock and retain trips. |
| `Simulation/GameSession.cs`, `GameSession.ElevatorManagement.cs` and `GameSession.Persistence.cs` | Supply the world clock on creation and restore, and apply the same commands to older and high-capacity cars. |

One game day lasts 86,400 simulation seconds. Tokyo starts at 07:55 and Civic Center starts at 06:00. The transport clock reduces the incoming tick modulo the configured day length, scales the elapsed fraction to seconds and adds the location’s clock origin. Each call to `Step` resolves the period once. Fast-forward processes every step. Simulation forks retain the origin, day length and immutable schedule. Route workers finish reading the bank state before movement updates the cars.

## Configure a car

Use the stable bank and car IDs from the current report. Slot numbers are display labels. Floors are integer IDs in this project. G is zero, negative values are basements, and a null destination means Hold.

```csharp
var car = session.Transport.ManagedCars.Single(c =>
    c.BankId == bankId && c.ShaftId == shaftId && c.Slot == 6);
var schedule = new StandbySchedule(Morning: 0, Lunch: 18, Evening: 24, Night: null);
var result = session.ConfigureCar(car.BankId, car.CarId, car.Stops, null, schedule);
```

Check `result.Success` before updating the display. This example requires the car to serve G, 18 and 24. A three-argument route edit retains the existing choices if still valid. Passing just a fourth argument sets all-day mode, including an explicit null for Hold. Editing a schedule alone preserves the route version, passengers, timers, queue assignments and remaining travel.

Read `session.Transport.StandbyTime` and `ActiveStandbyPeriod` alongside the car’s `StandbySchedule` and effective `StandbyFloor`. The effective floor can differ from the car’s current travel target. A pending passenger trip has priority, and a moving car finishes its current segment.

## Save format

Only scheduled cars write `standbySchedule`. For Car 6 at lunch, these fields appear in the existing car record.

```json
{
  "standbyFloor": 18,
  "standbySchedule": { "morning": 0, "lunch": 18, "evening": 24, "night": null }
}
```

All four keys must be present. Hold retains a null period value and omits the effective floor when active. Loading rejects missing or extra keys, invalid types, unserved floors and discrepancies between the effective floor and the saved time. A car without a schedule retains its fixed floor or Hold.

## Reproduce the checks

From the repository root, use the matching Godot .NET executable for the final two commands.

```sh
dotnet run --project tests/VerticalDistrict.Transport.Tests -c Release
dotnet run --project tests/VerticalDistrict.Persistence.Tests -c Release
dotnet build VerticalDistrict.Game.csproj -c Debug
godot --headless --path . --import
godot --headless --path . -- --construction-smoke --lift-management-smoke
```

For the illustrated example, replace `--headless` in the last command with `--windowed --resolution 1920x1080` and append `--lift-management-captures`. The game writes the images under `artifacts/`.
