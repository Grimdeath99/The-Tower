# Passenger stop schedules

See the [F10 player guide](ELEVATOR_MANAGEMENT.md#passenger-stops-by-time) for the controls and the 28-floor example. The [12:30 screenshot](lift-management-stops.png) shows all eight cars, Lunch selected, 12 passenger stops and standby on floor 18.

## Integration

This repository runs Vertical District through the existing Godot 4.7.2 .NET main scene. The separate Godot 4.8 GDScript implementation and named test scripts were absent. The native implementation uses the same bank identities, pathfinder, movement code, worker pool, power system and save browser as the rest of the tower.

- `Scripts/Main.LiftStopSchedule.cs` owns the four route drafts, tab labels, coverage warnings and common standby choices. `Main.LiftSchedule.cs` maintains the separate standby draft.
- `src/VerticalDistrict.Core/Transport/TransportCarSettings.cs` checks the whole day before publishing any change. Every list needs at least two distinct supported stops. Express Large Capacity accepts consecutive supported floors in either mode.
- `StopSchedule.cs` coordinates handoffs. Physical running stops remain separate from the current plan. Dispatch excludes changing cars. Accepted passengers continue with the existing door and travel times. A car that cannot join its new route at its current floor travels empty to the closest stop. A tie favors the lower floor.
- `TransportSystem.cs`, `TransportBanks.cs` and `TransportParallel.cs` change availability before new calls are scored. A passenger changing banks to reach the same next floor keeps the original queue time during the walk. A blocked trip retains its destination and retries when service changes. The session can check future connectivity without making those future cars available for current trips.
- `TransportFleet.cs` copies all four lists into a newly purchased car. Standby starts at all-day Hold. The installation still uses the original shaft width, prices, seat counts and operating costs.

## Commands and reports

Select a car by the stable bank and car IDs in `session.Transport.ManagedCars`. Floor numbers are signed integers, with zero for G and negative values for basements. Each car report returns detached arrays.

```csharp
var car = session.Transport.ManagedCars.Single(c =>
    c.BankId == bankId && c.ShaftId == shaftId && c.Slot == 6);
var stops = new StopSchedule(
    Morning: [0, 6, 12, 18, 24, 27],
    Lunch: [0, 6, 12, 15, 16, 17, 18, 19, 20, 21, 24, 27],
    Evening: [0, 12, 18, 21, 22, 23, 24, 25, 26, 27],
    Night: [0, 12, 24, 27]);
var standby = new StandbySchedule(0, 18, 24, null);
var current = stops.For(session.Transport.ActiveStandbyPeriod);
var result = session.ConfigureCar(bankId, car.CarId, current, null, standby, stops);
```

Check `result.Success` before updating the display. The current list must match the tower clock even when another tab is being edited. Omitting `stopSchedule` keeps an existing timetable. Pass `allDayStops: true` to replace it with a fixed route. Fixed route edits still require a clear, stationary car on a retained landing.

| Car report field | Meaning |
|---|---|
| `Stops` | Passenger stops planned for the current period |
| `StopSchedule` | Four independent lists, or null for all day |
| `RunningStops` | Physical route used for travel and shaft doors |
| `Changing` | Unavailable for new calls during a route change |
| `Positioning` | Moving empty with closed doors to join the new route |
| `StandbySchedule`, `StandbyFloor` | Independent standby plan and current preference |

## Saves

Transport schema 5 stores the timetable and current planned stops alongside the physical route, motion, riders, outstanding queue age and any unfinished change. It also protects a passenger walking to a replacement bank. Older clients reject this version. All-day towers without a pending queue transfer keep transport schema 4. Existing saves load with the original stops and standby settings.

The loader rejects incomplete or extra periods, invalid landings, unsorted or duplicate stops, mismatched active lists, unserved standby floors and inconsistent motion flags. Save validation takes place before publishing the replacement session.

## Verification commands

Run the following from the project root using the installed Godot .NET executable.

```sh
dotnet run --project tests/VerticalDistrict.Transport.Tests -c Release
dotnet run --project tests/VerticalDistrict.Persistence.Tests -c Release
dotnet build VerticalDistrict.Game.csproj -c Debug
godot --headless --path . --import
godot --headless --path . -- --construction-smoke --lift-management-smoke
godot --headless --path . -- --construction-smoke --high-lifts-smoke
```

For illustrated output, run the F10 scenario with `--windowed --resolution 1920x1080` in place of `--headless` and append `--lift-management-captures`. The output is under `artifacts/`.

## Results

The Godot 4.7.2 .NET headless import succeeded. The Debug and Windows ExportRelease builds each completed with zero warnings and zero errors. Graphical F10 tests passed at 1920 × 1080 and 1280 × 720, including keyboard navigation with 175% interface scale and 130% text size.

All eight .NET Release projects passed. The 811 cases include 158 transport, 128 simulation, 150 persistence, 274 management, 18 finance, 23 geography and 60 core cases. Progression passed 1,839 additional checks.

| Scenario | Verified result |
|---|---|
| Morning, Lunch, Evening, Night and midnight | Individual steps and fast-forward resolve the correct list, including uneven day lengths. |
| Eight cars in each of two shafts | Serial execution and four workers produce identical snapshots for a rush of 528 passengers. |
| Edit during boarding | Previously accepted riders keep the existing door and travel times. Waiting riders can change cars. |
| Walk to a replacement bank | A save during the walk retains the original queue time. Time is counted once on boarding. |
| Service gap | A commuter retains the office destination across save and reload. An unserved trip can resume through a newly available transfer. |
| Empty handoff | The lower of two equally near landings wins. Empty travel remains closed to riders, including through outages. |
| Timed Express Large Capacity | Adjacent supported stops work in the F10 editor, the inspector and a reloaded tower. Invalid or inaccessible future landings still fail. |
| Older elevators | Local, express, deluxe and service cars retain the original ride timing and door behavior. |

All 25 Windows scene checks passed in an isolated profile. All 117 references in the five related guide pages resolved. All 410 files in the [Windows ZIP](../artifacts/VerticalDistrict-Stop-Schedules-Windows-x64.zip) matched the published release by SHA-256.
