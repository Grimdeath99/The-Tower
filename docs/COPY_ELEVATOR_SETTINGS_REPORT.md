# Copying elevator settings within a shaft

The [player guide](ELEVATOR_MANAGEMENT.md#copy-settings-within-a-shaft) explains how to select a source and keep individual groups. The [in-game review](lift-management-copy.png) shows what happens to seven recipients when Car 6 closes overnight.

## Integration

This project runs the existing `Scenes/Main.tscn` in Godot 4.7.2 .NET. The brief referenced a separate Godot 4.8 GDScript package and four test scripts. Those files were absent, so the feature uses the project's C# simulation, F10 window, utility grid, worker pool and save browser.

Use the source's `BankId` and `CarId` from `session.Transport.ManagedCars`. A slot is a display number that can repeat in the next shaft. Preview and commit each resolve the installed roster by physical shaft. A removed slot stays vacant.

```csharp
var review = session.Transport.PreviewCopyCarSettings(source.BankId, source.CarId);
if (review.Success && confirmed)
{
    var result = session.CopyCarSettings(source.BankId, source.CarId);
    // Show result.Message and keep the original selection.
}
```

Omit the third argument to copy everything. For a partial copy, pass the same nonempty, unique subset of `"stops"`, `"standby"` and `"service"` to preview and commit. For example, `["stops", "standby"]` preserves recipients' operating hours. The review returns recipient slots and, for each period, a count of cars, the distinct floors served and the lost floors.

- `Scripts/Main.LiftCopy.cs` implements the four service switches, group choices, source summary and coverage review. Changes stay in the local draft until confirmation.
- `TransportCopySettings.cs` assembles the proposed preferences for each recipient and validates every period before applying them. Arrays are detached and schedules of immutable values can be replaced independently. The operation has no construction cost.
- `StopSchedule.cs` finishes accepted trips, releases outstanding assignments and preserves request age for the same next landing. The route report keeps intended `Stops` separate from `RunningStops`. Repositioning uses the closest valid stop with a lower-floor tie break.
- `TransportSystem.cs` updates service at the tower clock boundary before metering and assignment. Off cars complete occupied trips or the current empty segment. A parked Off car skips standby movement and new drive demand. Turning service back on preserves manual suspension and power checks.
- `TransportPersistence.cs` uses transport schema 6 for service switches or pending all-day lists. Saves without either continue to use an earlier compatible transport schema. Reload reconstructs the active period from tower time. Pending fixed lists are cleared when the car joins its new route.

## Verification

The native checks cover the scenarios from the brief. Run these from the project root using the installed Godot .NET executable for `godot`.

```powershell
dotnet build VerticalDistrict.Game.csproj -c Debug
godot --headless --path . --import
dotnet run --project tests/VerticalDistrict.Transport.Tests -c Release
dotnet run --project tests/VerticalDistrict.Persistence.Tests -c Release
godot --headless --path . -- --construction-smoke --lift-management-smoke
```

| Check | Result |
|---|---|
| Car 6 in an eight-car shaft | The review lists 1, 2, 3, 4, 5, 7 and 8. Coverage is 6, 12, 10 and 0 floors. Keeping each recipient's hours restores seven cars at night. |
| Partial copy | Keeping a standby on F3 that the new Lunch list skips blocks confirmation. No settings change. All three groups also work individually. |
| Scope | A second full shaft, a missing slot, a one-car shaft, a suspended source and an Off source keep their correct identities and availability. |
| Moving cars | Local, service and high-capacity cars complete accepted trips. Copying an intended route preserves physical movement and the remaining door cycle. |
| Traffic | The same 792 people arrived in the same order with identical ticks and waits under serial and four-worker dispatch. No one abandoned a journey. |
| Session persistence | Manual and automatic saves with people aboard retain arrival time. Tests cover invalid records, pending fixed routes, closures at midnight and adjacent supported Express Large Capacity stops. |
| Godot window | The F10 scenario passed at 1920 × 1080 and 1280 × 720, including keyboard confirmation, Escape, cancellation, 175% interface scale and 130% text. |

All eight .NET Release projects passed. The 827 cases comprise 168 transport, 128 simulation, 156 persistence, 274 management, 18 finance, 23 geography and 60 core tests. Progression passed 1,839 additional checks. Ten transport cases and six persistence cases specifically exercise copying.

An additional local stress run varied passenger demand, source routes, scheduled closures and bank shutdowns over four runs of 1,800 ticks. The local and large elevator scenarios made 420 copies in total. All 2,680 comparisons of snapshots before and after reload were identical.

All 25 Windows scene checks passed in an isolated profile. All 124 references across the five related guide pages resolved. All 411 files in the [Windows ZIP](../artifacts/VerticalDistrict-Copy-Elevator-Settings-Windows-x64.zip) matched the published release by SHA-256.
