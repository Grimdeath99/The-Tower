# Copying elevator settings between shafts

See the [F10 player guide](ELEVATOR_MANAGEMENT.md#copy-to-shafts) for the controls, the [sparse roster example](lift-management-shaft-sparse.png) for matching and the [single-car example](lift-management-shaft-template.png) for coverage warnings.

## Runtime integration

Vertical District runs `Scenes/Main.tscn` in Godot 4.7.2 .NET. The Godot 4.8 GDScript runtime and five GDScript test files in the brief were absent. This implementation uses the existing C# management window, transport simulation, save browser and worker pool.

- `Scripts/Main.LiftShaftCopy.cs` lists occupied destinations by bank, shaft, wing, bay, model and floor span. It shares the COPY and KEEP controls, coverage rows and confirmation with `Main.LiftCopy.cs`.
- `src/VerticalDistrict.Core/Transport/TransportCopySettings.cs` resolves sources and recipients from the current roster. The default `matching` mode joins equal slot numbers. In `one_to_all`, the selected stable car ID must belong to the specified source shaft.
- The ordinary game session command re-reads both rosters and rebuilds the preview before applying anything. One invalid route or standby floor stops the entire operation. The only copied values are passenger stops, standby choices and service switches. Each car retains its equipment, capacity, identity, manual availability, location, wiring and riders.

### Examples using the native C# API

Use the bank ID, physical shaft ID and stable car ID from `session.Transport.ManagedCars`. Shaft and slot numbers start at one. A car ID can differ from its displayed slot.

```csharp
var review = session.Transport.PreviewCopyShaftSettings(
    source.BankId, source.ShaftId, destination.BankId, destination.ShaftId);
if (review.Success && confirmed)
{
    var result = session.CopyShaftSettings(
        source.BankId, source.ShaftId, destination.BankId, destination.ShaftId);
    // Show result.Message in the management window.
}
```

For one car's operating hours, use these same arguments for both preview and confirmation.

```csharp
var review = session.Transport.PreviewCopyShaftSettings(
    source.BankId, source.ShaftId, destination.BankId, destination.ShaftId,
    mode: "one_to_all", carId: source.CarId, fields: ["service"]);
```

Omit `fields` to select all three groups. Otherwise pass a nonempty, unique subset of `"stops"`, `"standby"` and `"service"`. A preview returns recipient slots, untouched destination slots, unmatched source slots and four coverage records. Each record includes the number of scheduled cars, sorted distinct floors and lost floors. Coverage accounts for suspended cars and unchanged destination cars. It describes the destination alone.

## Landings, travel and recovery

The native map uses signed physical floor numbers for every bank. Ground is zero. Basement levels are negative. Each request checks that exact level with `AvailableCarLandings` at the receiving car's bay. The map contains no unnumbered legacy nodes. The original installation remains available when a car's stops are narrowed. A valid bypass becomes a car stop only after the batch passes. Express Large Capacity accepts consecutive supported stops, consistent with the player's chosen F10 rule.

The transition code applies the saved route, including pending all-day stops. The destination's own timing determines its future trips. Existing riders complete their accepted rides. Empty cars reposition to the nearest supported stop once service resumes.

A displaced hall request keeps its original time if it needs to wait for service. The simulation retries when network availability changes and gives a reopened call time for pickup. Transport schema 7 stores a held call or its resumption tick when needed. The loader still accepts earlier saves. No source-to-destination link survives confirmation.

## Reproduce the checks

Use the installed Godot .NET executable in place of `godot` when it is outside the shell search path.

```powershell
dotnet build VerticalDistrict.Game.csproj -c Debug
godot --headless --path . --import
dotnet run --project tests/VerticalDistrict.Transport.Tests -c Release
dotnet run --project tests/VerticalDistrict.Persistence.Tests -c Release
godot --headless --path . -- --construction-smoke --lift-management-smoke
```

| Check | Result |
|---|---|
| Full and sparse rosters | Eight independent plans transfer in one confirmation. Source slots 1, 3 and 6 match destination slots 1 and 3, keep 2 and 8, and report 6 as unmatched. The Car 6 template reaches all four. |
| Invalid route on Car 8 | An unsupported Night landing blocks the complete batch. Earlier cars and available landings remain unchanged. |
| Wings and elevator types | Signed floors, new express doors, consecutive approved landings and destination travel times survive transfer. |
| Passenger traffic | 1,056 riders across two banks reached their destinations with identical arrival times and waits in serial and four-worker runs. |
| Service gap | A held hall call kept its original age through a closure longer than the ordinary timeout. A real office commuter survived full game saves during closure and after reopening. |
| Clock and saves | An occupied car completed its trip across the Lunch switch. Basement routes and service switches survived midnight, the next Morning and independent edits. |
| F10 | The Godot game passed at 1920 × 1080 and 1280 × 720, including keyboard navigation, cancellation, conflict handling and confirmation at 175% interface scale and 130% text. |

All eight .NET Release projects passed. The 842 cases comprise 178 transport, 161 persistence, 128 simulation, 274 management, 18 finance, 23 geography and 60 core cases. Progression passed 1,839 additional checks. Ten transport cases and five full-session persistence cases specifically exercise the transfer between shafts.

A separate local stress run varied demand and operating hours in two 2,400-tick simulations using local, large and express equipment across the Lunch boundary. It completed 282 transfers. All 1,788 comparisons of serialized state before and after reload were identical.

All 25 Windows scene checks passed in an isolated profile. All 129 references across the five related guide pages resolved. Every one of the 414 files in the [Windows ZIP](../artifacts/VerticalDistrict-Copy-Elevator-Shaft-Windows-x64.zip) matched the published release by SHA-256.
