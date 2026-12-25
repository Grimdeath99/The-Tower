# Elevator Management integration report

## Delivery

The production Godot scene remains `res://Scenes/Main.tscn`. Its VerticalDistrict control opens the editor from Manage → Transport, the elevator inspector, F10, the F9 Manage button and a double-click on a visible shaft. No HUD or map wiring remains. See the [player guide](ELEVATOR_MANAGEMENT.md) for shortcuts, prices, screenshots and an example route plan.

This repository uses C# and the existing Godot .NET session. The standalone `vd_world`, `vd_sim` and `vd_saves` packages and their test scripts were absent. The native implementation uses the same authoritative transport system for the world, previews, commands, routing, worker execution and save browser. Its bank and car IDs are stable and one-based. The car's settings and motion live in the simulation. The window holds only a draft and a pending action. The existing transport save format accepts older records that omit the new fields.

The game's current placement rules take precedence. Large and Express Large shafts use two and three bays respectively. Automatic drives sit one level above the physical shaft, including above the roof. Existing short routes can keep their stops. New Express Large stop edits require five levels between adjacent stops. This game's sandbox has a cash balance and pays the quoted prices.

## Changed files

Paths are relative to the project root. Godot also generated the four script UID sidecars for the new window and smoke test.

| Area | Paths |
|---|---|
| Production window and controls | `Scripts/Main.LiftManagement.cs`, `Main.LiftManagementInput.cs`, `Main.LiftManagementLayout.cs` |
| HUD, keyboard and pause in `Scripts/` | `DistrictInput.cs`, `Main.cs`, `Main.Cpu.cs`, `Main.Input.cs`, `Main.Manage.cs`, `Main.ManageOperations.cs`, `Main.LiftPicker.cs`, `Main.ElevatorControls.cs`, `Main.Inspection.cs`, `TransportPanel.cs` |
| Tower map in `Scripts/` | `Main.TransportConstruction.cs`, `TowerCanvas.cs`, `TowerCanvas.Inspection.cs`, `TowerCanvas.TransportArt.cs` |
| Car state, purchases, geometry and saves in `src/VerticalDistrict.Core/Transport/` | `TransportCarSettings.cs`, `TransportFleet.cs`, `TransportModels.cs`, `TransportPlacement.cs`, `TransportResize.cs`, `TransportPersistence.cs` |
| Dispatch, access and standby in the same folder | `TransportAccess.cs`, `TransportBanks.cs`, `TransportLargeCars.cs`, `TransportPower.cs`, `TransportSky.cs`, `TransportSystem.cs` |
| Session, accounting, saves and progression in `src/VerticalDistrict.Core/Simulation/` | `CivicCenter.cs`, `GameSession.ElevatorManagement.cs`, `GameSession.Finances.cs`, `GameSession.HighCapacityLifts.cs`, `GameSession.Persistence.cs`, `GameSession.PrestigeHotel.cs`, `GameSession.TrafficAnalytics.cs` |
| Test access and runner | `src/VerticalDistrict.Core/VerticalDistrict.Core.csproj`, `Scripts/Main.LiftManagementTests.cs`, `tools/verify.ps1`, `tools/export-windows.ps1` |
| Regression cases | `tests/VerticalDistrict.Transport.Tests/ManagementFleetCases.cs`, `ManagementMotionCases.cs`, `Program.cs`, `tests/VerticalDistrict.Simulation.Tests/HighLiftCases.cs` |
| Documentation | `README.md`, `docs/ELEVATOR_MANAGEMENT.md`, `docs/FEATURES.md`, `docs/HIGH_CAPACITY_ELEVATORS.md`, `docs/MANAGE.md`, `docs/lift-management.png`, `docs/lift-management-add.png` |

## Verification

The native tests exercise blocked and unaffordable purchases, paid refits, stable lane numbering with a vacant primary shaft, unsupported Sky Lobby doors, passenger and queue safety, suspension, power loss, standby interruption, legacy settings and save restoration mid-segment. The worker test compares the final snapshots from serial and four-worker dispatch. Midnight billing checks a suspended car and a vacant middle lane.

The graphical Godot test used a G–27 bank and a second ordinary elevator. It checked the F9 and F10 paths, selection of car 3 by double-click, the Manage page, editing a stop, coverage warnings, draft cancellation, a purchase, suspension, resumption, removal, refitting, restoration of running and paused speeds, keyboard focus, compact layout and the save round trip. Graphical runs passed at 1920 × 1080 and 1280 × 720.

To repeat just the integrated scene check after building the Debug assembly, run the .NET Godot executable with `--headless --path . -- --construction-smoke --lift-management-smoke`. The pass marker is `LIFT_MANAGEMENT_SMOKE_PASS`. For screenshots, omit `--headless` and append `--lift-management-captures`. The same check runs during Windows export.

The Debug editor build and the Windows ExportRelease build both completed with zero warnings and zero errors. All eight .NET Release test projects passed.

| Test project | Passed |
|---|---:|
| Transport | 125 / 125 |
| Simulation | 127 / 127 |
| Persistence | 139 / 139 |
| Management | 274 / 274 |
| Finance | 18 / 18 |
| Geography | 23 / 23 |
| Core | 60 / 60 |
| Progression | 1,839 checks |

## Packaged Windows game

All 25 exported scene checks passed using a separate profile. These covered title, settings, construction, transport maintenance and demolition, high-capacity placement, elevator management, interface sizing, prestige, shops, residential, hotels, dining, decor, room sprites, transport through rooms, sky transfers, utilities, company names, offices, subway, services, leisure, analytics, Manage and scenery.

All 403 files in the [Windows ZIP](../artifacts/VerticalDistrict-Elevator-Management-Windows-x64.zip) matched the published export by SHA-256. The packaged guide's local links and images resolved successfully. The archive is 243,502,016 bytes.

**Archive SHA-256** `96941B6345DC183F63C75F45139A6AC223BEB0A79EF690E385B9D2D9704C3E45`
