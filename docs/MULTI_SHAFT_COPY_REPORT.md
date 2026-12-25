# Copy elevator schedules to multiple shafts

The [F10 player guide](ELEVATOR_MANAGEMENT.md#copy-to-shafts) shows how to [match car numbers](lift-management-multi.png), [give 18 cars the same plan](lift-management-multi-template.png) and [resolve a conflict](lift-management-multi-conflict.png).

## Project integration

This checkout runs `Scenes/Main.tscn` with Godot 4.7.2 .NET. The Godot 4.8 GDScript runtime and six `vd_world/tests` scripts named in the brief are absent. The F10 window, copy command and tests use the existing C# project.

- `Scripts/Main.LiftShaftCopy.cs` records checked destinations separately from the shaft being inspected. The player can review a conflict without checking the shaft. Only checked shafts participate in confirmation.
- `Scripts/Main.LiftCopy.cs` shares the group controls and four-period forecast with **Copy to all cars**. The forecast includes unchanged cars and excludes manual suspensions. A lost floor describes that shaft alone.
- `src/VerticalDistrict.Core/Transport/TransportCopySettings.cs` prepares all edits in bank, physical shaft and car slot order. Validation uses the current roster, pending routes and approved landings. Confirmation repeats the checks and applies every change together. Failed requests leave the saved tower unchanged.
- `src/VerticalDistrict.Core/Simulation/GameSession.ElevatorManagement.cs` exposes one command for the entire selection. The existing `CopyCarSettings` and `CopyShaftSettings` remain available.

### Calling the C# API

Use the IDs from `session.Transport.ManagedCars`. Shaft and slot numbers start at one. The stable car ID can differ from its displayed slot. The example uses Bank 1, Shaft 1 as the source, a parallel shaft in Bank 1 and two shafts in Bank 2.

```csharp
(int BankId, int ShaftId)[] targets = [(1, 2), (2, 1), (2, 2)];
var preview = session.Transport.PreviewCopyShaftsSettings(1, 1, targets);
if (preview.Success && confirmed)
{
    var result = session.CopyShaftsSettings(1, 1, targets);
    // Display result.Message. Keep the selection open if result.Success is false.
}
```

The default `matching` mode skips vacant slots without renumbering. To copy only operating hours from one selected car, supply that car's ID for both calls.

```csharp
var preview = session.Transport.PreviewCopyShaftsSettings(
    1, 1, targets, mode: "one_to_all", carId: source.CarId, fields: ["service"]);
if (preview.Success && confirmed)
{
    var result = session.CopyShaftsSettings(
        1, 1, targets, mode: "one_to_all", carId: source.CarId, fields: ["service"]);
}
```

Omit `fields` for all three groups. An explicit selection must contain one or more distinct values from `stops`, `standby` and `service`. Each recipient keeps its own values for omitted groups. A template can reach every installed car even if its own slot is vacant at the destination.

## Safety and simulation

The map uses signed physical levels for all lifts, including the original local and service models. Ground is zero. Basements are negative. Each stop must be approved at the receiving car's bay through `AvailableCarLandings`. The current map has no legacy lift nodes without physical levels. The transport network derives shared landings from the approved routes. No display names or floor labels participate in matching.

Routes require at least two distinct stops. Express Large Capacity accepts consecutive supported stops under the existing F10 rule chosen by the player. A fixed standby floor must work all day. A scheduled standby floor must work in its own period, even during a service closure. Hold is always valid.

Mutable schedules are copied per recipient. The normal handoff preserves riders and dispatch keeps the age of reassigned calls. A change to active routes or service advances the transport version once for the batch, refreshing the grid through its existing version check. Changes limited to future periods preserve the current network. The operation has no construction cost, repeating job or continuing link. It needs no new save format.

## Reproduce the checks

Use the installed Godot .NET executable for `godot`. Run these commands from the project root.

```powershell
dotnet build VerticalDistrict.Game.csproj -c Debug
godot --headless --path . --import
dotnet run --project tests/VerticalDistrict.Transport.Tests -c Release
dotnet run --project tests/VerticalDistrict.Persistence.Tests -c Release
godot --path . --windowed --resolution 1920x1080 -- --construction-smoke --lift-management-smoke
godot --path . --windowed --resolution 1280x720 -- --construction-smoke --lift-management-smoke
```

For a focused UI run, append `--multi-shaft-only` after `--lift-management-smoke`. The full suite includes keyboard and pointer interaction at 175% interface scale and 130% text size.

## Verification

Seven new transport cases and four full-session save cases cover the following scenarios alongside the F10 checks.

| Scenario | Observed result |
|---|---|
| Three eight-car destinations | A single command changed 24 recipients. Later edits stayed independent. Cash, equipment and manual suspensions were preserved. |
| A shorter fourth shaft | A Night stop on F10 failed for Car 8. The entire saved tower stayed identical. Removing that shaft or copying only hours succeeded. |
| Permission changed during review | Withdrawing an express landing blocked the whole batch. Restoring it allowed a retry. |
| Sparse car numbers | Matching kept gaps. The Car 6 template reached all 18 installed cars across shafts with 8, 6 and 4 cars. |
| Occupied and waiting passengers | All 792 riders arrived with the same waits and arrival ticks in serial and four-worker runs with reversed selections. The 24 waiting calls retained their original tick. Powered drives fell from 24 to 8 after unloading. |
| Overnight restart | The game preserved Night and Morning routes, closures and standby through midnight and an outage. |
| Small viewport | At 1280 × 720, End reached the twelfth shaft and a pointer click selected it. Reviewing the row's status preserved the selection. Failed confirmation allowed correction and retry. |

An additional local stress run varied passenger demand, source routes, closures and bank outages over two 2,400-tick simulations using original local, large and express equipment. It completed 282 transfers and rejected 188 incompatible selections without changing the saved state. All 1,788 comparisons before and after reload were identical.

All eight .NET Release projects passed. The 853 cases comprise 185 transport, 128 simulation, 165 persistence, 274 management, 18 finance, 23 geography and 60 core cases. Progression passed 1,839 additional checks. Both full Godot F10 runs passed at 1920 × 1080 and 1280 × 720.

All 25 exported Windows checks passed in an isolated profile, including the full F10 flow. All 131 local references across five packaged guide pages resolved. The 417 files in the [Windows ZIP](../artifacts/VerticalDistrict-Multi-Shaft-Copy-Windows-x64.zip) matched the published build by SHA-256.
