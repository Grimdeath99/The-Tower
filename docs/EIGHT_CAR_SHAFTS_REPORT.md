# Eight-car shafts integration report

Open [Elevator Management](ELEVATOR_MANAGEMENT.md) for the controls, prices and a 28-level route plan. See [High-capacity elevators](HIGH_CAPACITY_ELEVATORS.md) for construction and machinery.

## Integration

The existing Godot .NET scene, HUD, tower camera, worker pool, utility grid, sprite sheets and save browser remain in use. The workspace contains the elevator art under `vd_world/art`. It did not contain the separate GDScript implementation or its tests. The feature runs in the existing C# simulation. All requested HUD and map entry points are connected.

The F9 plan has separate physical shaft and car counts. One to four shafts support one to eight cars each. The model bills shaft levels and machinery once per physical shaft, then bills each car. The original elevator widths remain two bays for Large Capacity and three for Express Large Capacity. Machinery appears automatically one level above each shaft. Sandbox games use the existing finite cash balance.

F10 lists each physical shaft independently, including empty shafts. A new car copies the selected car's applied stops and starts on Hold. An empty shaft uses its original construction stops. Legacy elevators keep their original first car. A new legacy car uses the model's default price or a positive per-car override.

Shaft and slot numbers start at one. In high-capacity banks the stable native car ID is `shaft + 4 × (slot − 1)`. The first shaft therefore uses 1, 5, 9, 13, 17, 21, 25 and 29. UI commands use the actual car ID. Historical cars retain their existing IDs. Extra cars save the shaft and slot along with their motion, assignments and service settings. Older co-located records migrate to distinct slots in a single shaft. Separate shafts keep their original positions.

The renderer draws a single shaft and drive with doors wherever any installed car stops. Each car has a separate band. The map uses the same position and band bounds for drawing and hit testing. At close zoom a number identifies each high-capacity car.

## Changed files

| Area | Files |
|---|---|
| Transport in `src/VerticalDistrict.Core/Transport/` | `HighCapacityLift.cs`, `TransportBanks.cs`, `TransportCarSettings.cs`, `TransportFleet.cs`, `TransportHighCapacityPlacement.cs`, `TransportModels.cs`, `TransportPersistence.cs`, `TransportPlacement.cs`, `TransportSystem.cs` |
| Session in `src/VerticalDistrict.Core/Simulation/` | `GameSession.Finances.cs`, `GameSession.HighCapacityLifts.cs`, `GameSession.Inspection.cs`, `GameSession.Persistence.cs`, `GameSession.TrafficAnalytics.cs` |
| Builder and management in `Scripts/` | `Main.LiftPicker.cs`, `Main.LiftManagement.cs`, `Main.LiftManagementLayout.cs`, `Main.LiftManagementInput.cs`, `Main.ManageOperations.cs`, `Main.AnalyticsDetails.cs`, `Main.ElevatorControls.cs`, `Main.Inspection.cs`, `Main.TransportConstruction.cs`, `TransportPanel.cs` |
| Rendering and selection in `Scripts/` | `HighLiftArt.cs`, `TowerCanvas.cs`, `TowerCanvas.Construction.cs`, `TowerCanvas.Inspection.cs` |
| Godot checks and packaging | `Scripts/Main.HighLiftTests.cs`, `Scripts/Main.LiftManagementTests.cs`, `Scripts/Main.Transfers.cs`, `tools/export-windows.ps1` |
| Regression tests | `tests/VerticalDistrict.Transport.Tests/EightCarTrafficCases.cs`, `ManagementFleetCases.cs`, `Program.cs`, `tests/VerticalDistrict.Simulation.Tests/HighLiftCases.cs`, `tests/VerticalDistrict.Persistence.Tests/PlacementPersistenceCases.cs` |
| Guides | `README.md`, `docs/ELEVATOR_MANAGEMENT.md`, `docs/HIGH_CAPACITY_ELEVATORS.md`, `docs/FEATURES.md`, `docs/MANAGE.md`, the `docs/high-lift-*.png` and `docs/lift-management*.png` screenshots |

## Acceptance checks

- The F9 test built at the last available bay, checked both model quotes and verified that one shaft remained one footprint as the car count changed.
- The F10 test configured the eight-car example, tested all eight map bands, blocked a ninth purchase, removed and replaced slot 4, kept a neighboring shaft independent, refitted a vacant shaft, and checked compact scaling, keyboard focus and the previous pause state.
- The express test sent 275 riders through one shaft. The first 256 boarded once. The remaining 19 waited for the next trip. All arrived. The test reloaded snapshots during boarding, travel and the empty return.
- The local test covered 192 passengers. A larger run compared serial and four-worker dispatch for 768 passengers across three shafts and included a power failure.
- The fleet and save tests checked one-cent funds, corrupt slots, missing front cars, original legacy IDs, two neighboring eight-car shafts, and mid-trip migration from co-located legacy records. The simulation tests checked the per-car electrical load, suspension and midnight upkeep.

After building the Debug assembly, run Godot with `--headless --path . -- --construction-smoke --high-lifts-smoke` for F9. Use `--headless --path . -- --construction-smoke --lift-management-smoke` for F10. The normal Windows export runs both checks.

## Results

The Debug and Windows ExportRelease builds succeeded with zero warnings and zero errors. All eight .NET Release projects passed. The transport, simulation, persistence, management, finance, geography and core suites passed 130, 128, 140, 274, 18, 23 and 60 cases respectively. The progression suite passed 1,839 checks. Prototype tests that expected an extra shaft for each car now validate slot identities and the migration of older data.

The graphical F9 and F10 checks passed at 1920 × 1080. The F10 check also passed at 1280 × 720. All 25 exported scene checks passed in an isolated profile, including the regular construction scenario, passenger transfers, shaft placement, management, interface sizing, utility supply and the location camera. All images and links in the two packaged elevator guides resolved.

All 406 archive files matched the tested Windows build by SHA-256. The [Windows ZIP](../artifacts/VerticalDistrict-Eight-Car-Shafts-Windows-x64.zip) is 244,884,029 bytes.

**Archive SHA-256** `ED3699589CB12326662CFC2AE70E54CAE53561C0DA915A10AF5AD4674AC478B0`
