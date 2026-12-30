# Transport activity correction

Historical handoff for the activity-access slice. The subsequent [construction correction](TRANSPORT_PLACEMENT.md) adds placement geometry, compact cars and in-place extent editing, advancing saves to session 9 / transport 4. Counts, measurements and package sizes below describe the preceding schema-8 source state.

The first corrective slice replaces the old “service staff may use public transport” shortcut with permissions for the **current journey activity**. The controlling contract and primary-document evidence are recorded in [TRANSPORT_REFERENCE_RULES.md](TRANSPORT_REFERENCE_RULES.md). This is working access validation and its necessary integrations; subsequent traversal, installation and operating-policy corrections remain open.

## Gameplay

| Mode | Public visits, staff commutes, security duties | Housekeeping, waste and maintenance duties |
| --- | --- | --- |
| Stairs | Allowed | Allowed |
| Escalators | Allowed | Denied |
| Public normal/express elevators | Allowed | Denied |
| Service duties only | Denied | Allowed |
| Maintenance / freight | Staff commutes and security only | Allowed |

New installations use the [fixed seats for each model](ELEVATOR_MANAGEMENT.md#elevator-models). The eight-seat setting in the original profile below remains available for compatibility. Saved installations retain their seat count and access policy.

**Every escalator carries passengers both ways.** The lanes move in opposite directions between red handrails. Ordinary floors show mirrored diagonals from the side. Only lobbies show the lanes from the front, with the up lane on the left and the down lane on the right. [Two- and three-floor lobby runs](TRANSPORT_PLACEMENT.md#double-and-triple-lobbies) extend the pair through the full height of the hall. Older towers retain their original escalator widths and gain both directions without a new purchase.

Every segment uses the profile when planning, entering a connection, assigning a car, boarding and replanning. Transfers cannot lend permission to another segment. Route caches include activity. Read-only queries do not advance people, reserve capacity or change cash. Floor stops, access permissions, capacity, physical walking, dispatch, outage handling and queue age remain authoritative.

General maintenance uses housekeeping permissions as an explicit project extension. Cleaning and combined cleaning/repair jobs use `HousekeepingDuty`; repair-only jobs use `MaintenanceDuty`. Maintenance and housekeeping permissions must agree in a valid profile because combined jobs use one worker. Workers retain duty access while returning to their depot. Security and waste activity categories have executable routing coverage; they do not add new patrol or waste-collection gameplay. Daily staff commute actors are not added: `StaffCommute` currently governs depot eligibility and explicit transport journeys.

A service depot must be open, staffed and reachable from the entrance by commuting staff. Actual service coverage starts **at that depot**, with the task's duty permissions. A public route from the entrance to a room is insufficient. An upstairs depot can therefore be reachable by a public elevator while its duty network starts upstairs. `DiagnoseServiceAccess` measures connectivity from eligible depots regardless of current workload; assignment separately checks available workers.

The room panel separates public access and duty access from a staffed depot. **F10 → Configure bank → Access** lists permitted activities. Choose **Service duties only**, then **Apply** and **Confirm** to change the bank's access. Person inspection shows current journey purpose. The staff panel identifies staff-commute connectivity. Existing queue lengths, oldest wait and recent boarding-wait samples remain distinct from lifetime completed journeys.

## Profile and safe persistence

[simulation.rules.json](../Data/simulation.rules.json) contains the single activity/timing profile, validated by [TransportRuleset.cs](../src/VerticalDistrict.Core/Transport/TransportRuleset.cs). Its stable ID is `yoot-windows-activity-v1`. Existing placed-bank capacity/timing overrides remain authoritative; new banks use profile defaults. Walking, stairs, escalators and route wait estimates consume the profile. Unsupported or missing definitions fail content validation.

Retained tuning is provisional: eight seats, two ticks/floor, two door ticks, eight ticks per stair/escalator link, one tick per horizontal bay and ten ticks estimated elevator wait. These are Vertical District values, **not verified Yoot Tower numbers**. The English manual contradicts itself on elevator capacity. Geometry, construction prices and progression retain their existing owners until later executable corrections; this first profile does not claim to implement every field in the full request.

Session schema **8**, transport schema **3** persist journey activity and the narrow legacy traversal exception. Current rules hashes include the transport profile. Schemas 2–7 validate against their historical rules projection before migration. Genuine schema-7 fixtures and the baseline binary hash are recorded in the [fixture provenance](../tests/VerticalDistrict.Persistence.Tests/Fixtures/README.md).

Legacy staff waiting for forbidden public transport must replan before entry. A staff member already riding a public elevator or traversing an escalator may finish that **current physical leg**, then obey current permissions; saving again preserves that transition. Migration does not clear queues, reset clocks, move people to the lobby or change money. Historical task kind selects the activity; current saves validate task/activity consistency and reject inconsistent passenger ownership or corrupt candidates. Last-good save preservation remains covered. New policy can intentionally change future service outcomes in an old district: add service elevators or stairs where duty workers previously depended on public lifts.

## Changed files

- Core profile, planning and admission: [TransportRuleset](../src/VerticalDistrict.Core/Transport/TransportRuleset.cs), [TransportAccess](../src/VerticalDistrict.Core/Transport/TransportAccess.cs), [TransportSystem](../src/VerticalDistrict.Core/Transport/TransportSystem.cs), [TransportBanks](../src/VerticalDistrict.Core/Transport/TransportBanks.cs), [TransportModels](../src/VerticalDistrict.Core/Transport/TransportModels.cs), and [SimulationRules](../src/VerticalDistrict.Core/Simulation/SimulationRules.cs).
- Services and inspection: [GameSession](../src/VerticalDistrict.Core/Simulation/GameSession.cs), [service dispatch](../src/VerticalDistrict.Core/Simulation/GameSession.Services.cs), [inspection](../src/VerticalDistrict.Core/Simulation/GameSession.Inspection.cs), and [existing satisfaction factors](../src/VerticalDistrict.Core/Simulation/GameSession.Satisfaction.cs).
- Saves: [transport persistence](../src/VerticalDistrict.Core/Transport/TransportPersistence.cs), session [persistence](../src/VerticalDistrict.Core/Simulation/GameSession.Persistence.cs), [transport migration](../src/VerticalDistrict.Core/Simulation/GameSession.TransportPersistence.cs) and [management validation](../src/VerticalDistrict.Core/Simulation/GameSession.ManagementPersistence.cs).
- Godot: [transport controls](../Scripts/TransportPanel.cs), [person/bank inspection](../Scripts/Main.Inspection.cs), [management views](../Scripts/Main.ManagementLoop.cs), [transfer acceptance](../Scripts/Main.Transfers.cs), [access acceptance](../Scripts/Main.TransportAccess.cs) and its [scene entry point](../Scripts/Main.cs). Existing scenes/resources and toolchain are reused.
- Acceptance: new [transport matrix cases](../tests/VerticalDistrict.Transport.Tests/TransportAccessCases.cs), [service cases](../tests/VerticalDistrict.Simulation.Tests/TransportActivityCases.cs), [migration cases](../tests/VerticalDistrict.Persistence.Tests/ActivityPersistenceCases.cs), genuine old fixtures, and existing management/simulation/finance/persistence fixtures corrected to build actual permitted service paths. Original assertions and normal construction charges are retained.

## Reproduce

From the repository root in PowerShell, with the established Godot 4.7.2 .NET / SDK 10.0.301 toolchain:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\verify.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\review-management.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\export-windows.ps1
dotnet restore VerticalDistrict.Game.csproj
& '.\artifacts\windows\VerticalDistrict.exe'
```

`verify.ps1` builds the solution, runs all seven test runners and launches the headless Godot scene. `review-management.ps1` executes actual Godot controls and captures eighteen views, including denied duty access and the service profile. Export builds a fresh staging package and only publishes after its standalone headless smoke passes. Downloads are unnecessary when the existing matching templates/runtime cache is available. The restore command normalizes project assets after export.

The [full verifier](../artifacts/transport-reference-verification.log) passed **281/281 cases**: 22 construction, 44 transport, 71 persistence, 22 geography, 33 simulation, 18 finance and 71 management. The solution built with zero warnings/errors. All four Godot markers passed: retail, transferred journeys/service work, the new activity-access flow and the complete construction/management scene. The untouched [260-case baseline](../artifacts/reference-transport-baseline.log) passed before implementation. The two [edge regressions](../tests/VerticalDistrict.Simulation.Tests/SimulationActivityEdgeCases.cs) additionally prove deep profile ownership cannot split live rules from the save fingerprint, and that busy reachable depots produce an honest blocked-task reason and later recover exactly once.

The [graphical run](../artifacts/transport-reference-graphical-review.log) passed with eighteen fresh captures, all reviewed for layout. The [denied-duty room](../artifacts/transport-access-blocked.png), [service controls](../artifacts/transport-access-service.png) and [duty rider](../artifacts/transport-service.png) show actual simulation state. Scrollbars expose longer panels' lower controls/history; a single screenshot does not establish every lower control. A final wording change from “Public visit” to “Public travel” was followed by a [clean solution rebuild](../artifacts/transport-reference-final-build.log), successful graphical rerun and fresh Release scale measurement. The only accepted engine startup diagnostic is the existing offline Windows certificate-store warning. Previous-slice evidence remains separately recorded in [ADVANCED_TRANSPORT.md](ADVANCED_TRANSPORT.md).

The fresh [Windows package](../artifacts/windows/VerticalDistrict.exe) exported successfully on its first attempt and passed all four smoke markers outside the editor. The distribution has **189 files / 189,972,514 bytes**; keep the whole folder together. [ExportRelease build](../artifacts/transport-reference-export-build.log) reported zero warnings/errors; [export workflow](../artifacts/transport-reference-export-workflow.log) and [standalone smoke](../artifacts/transport-reference-export-smoke-process.log) record the actual processes. Normal project restore then succeeded ([log](../artifacts/transport-reference-normalize-restore.log)). [EXPORT.md](EXPORT.md) describes the package and preserved prior evidence. Full interactive exported playtesting remains outside these automated checks.

## Manual acceptance

1. Start a normal empty district. Build a lobby and staffed service room on floor 0, an office on floor 1 and a public elevator serving both. Inspect the office: public access is connected; duty access is unavailable. When work is needed, it remains blocked without a permitted route and no worker is spawned through the public lift.
2. Build a second elevator and select **Service duties only**, or build stairs connecting both floors. The room's duty diagnostic becomes connected. Requested work uses the permitted path, completes, charges materials once and returns the worker physically to the depot. Public passengers continue to use their public route.
3. Inspect the worker in **People**. Its journey purpose is housekeeping or maintenance duty, including its return. Pause and open room/transport/person panels; state and queue ages do not advance. Controls must block clicks from constructing behind the panel.
4. Put a depot on floor 1 reachable by a public elevator. Connect that floor to an upper work room by a service elevator. Confirm staff commute access admits the depot and the duty route begins there; a separate service elevator from the street is unnecessary.
5. Save during waiting, walking or riding; reload and continue. Test a genuine old duty-rider fixture: the current ride finishes before corrected access applies to the next leg. Pausing or removing occupied infrastructure must retain the existing safe-edit rejection/drain behavior.
6. The two-bank transfer preset still starts with public cars. Its service jobs require stairs or a separate service network. Converting both banks to duty-only permits duty travel but removes that public route; use separate public and duty networks for simultaneous operation.

## Remaining correction work

Escalators connect adjacent floors, including the three-bay landings inside tall lobbies. A two-floor run takes two travel legs and a three-floor run takes three. Escalator admission queues, throughput limits, separate occupant state and drain controls remain incomplete. [Three-bay stairs](TRANSPORT_PLACEMENT.md#building-stairs) also carry housekeeping, waste and maintenance workers. Individual stair fatigue budgets remain planned.

The previous separate-shaft-per-car implementation is retained only as an interim behavior. Compact installations, distinct shaft/landing/enabled-stop definitions, shaft extension costs, reconciled normal/large/express content and additional operating controls are pending. Transport discomfort and longer-term history still use the existing satisfaction model; this slice only corrects its duty-access cause. No original executable was playtested, and no rendered-FPS or exhaustive interactive-export claim is made.

## Measured scale acceptance — 2026-10-03

The [activity-profile scale harness](../tools/VerticalDistrict.TransportReferenceBenchmarks/README.md) ran against the final verified **Release core and Release harness**, after other builds and review processes finished. It uses 20, 100 and 250 above-ground floors, 25 paid sandbox rooms and 96 scheduled office workers. Four sixteen-seat public cars and two four-seat duty cars occupy six distinct shafts; both networks require a real middle-floor transfer. Actual housekeeping/maintenance work uses the duty network. Business demand, staffing and patience are unchanged.

This fixture differs from the earlier advanced-transport workload: two dedicated duty shafts were added, offices occupy three upper rows instead of two, upper stops cover six facility floors, and public shaft columns changed to preserve clearance. Its numbers are **not a before/after comparison** with the old four-shaft fixture. The [JSON](../artifacts/transport-reference-performance.json) records the full profile, core/Data SHA256 hashes, environment and measurements; the [execution log](../artifacts/transport-reference-performance.log) records all three successful runs.

The measured environment was Windows build 26200, .NET 8.0.28, x64, Intel64 Family 6 Model 170 Stepping 4, with 22 logical processors. The exact CPU marketing name was unavailable through the permitted WMI query. After the final public-activity display-label correction, the Release core was rebuilt with zero warnings/errors and the same workload was measured again. Its final SHA256 was `903B0DEB86C2D216F1494445408FD8313281DC0F0DD5A97F717CF4241374DFA2`. The earlier run is preserved in [pre-label JSON](../artifacts/transport-reference-performance-prelabel.json) and [log](../artifacts/transport-reference-performance-prelabel.log); the tables below use only the final binary and are not a comparison between those runs.

Each height ran 86,400 logical seconds. The following counters stop at that measured day boundary; they exclude the subsequent continuation checks. Population and queues were sampled once per game minute, so shorter peaks can be missed. Completed service counts are retained bounded history, not lifetime totals.

| Floors | Mean step ms | p95 step ms | Maximum step ms | Peak people / waiting | Completed trips | Abandoned journeys | Upper-floor completed services |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 20 | 0.03580 | 0.1490 | 4.7265 | 108 / 39 | 541 | 0 | 52 |
| 100 | 0.02495 | 0.0462 | 6.2393 | 109 / 80 | 541 | 0 | 54 |
| 250 | 0.03069 | 0.0523 | 3.2070 | 110 / 88 | 545 | 2 | 56 |

| Measurement | 20 floors | 100 floors | 250 floors |
| --- | --- | --- | --- |
| Timed wall seconds | 3.216 | 2.167 | 2.666 |
| Process working set / managed heap after, MB | 77.76 / 14.06 | 87.04 / 9.93 | 87.11 / 17.06 |
| Cumulative thread allocations, GB | 2.832 | 2.838 | 2.920 |
| Day-boundary save, UTF-8 bytes | 242,278 | 268,959 | 319,646 |
| Serialize / validated load, ms | 4.52 / 92.53 | 0.88 / 11.10 | 1.24 / 13.07 |
| Active duty checkpoint tick / onboard duty riders | 5,281 / 1 | 5,101 / 1 | 5,881 / 1 |
| Exact resumed hour at both checkpoints | Yes | Yes | Yes |

All six comparisons matched the uninterrupted authoritative state exactly: an hour resumed from a checkpoint containing a duty rider and another hour resumed from the day boundary, at each height. Every sampled rider used a profile-permitted bank, no new journey used a migration admission, and all three towers completed actual service work above the transfer floor. The highest sampled duty population was two in every case.

The p95 target of 16.67 ms was declared before measurement and was met at all heights; it is not an every-step latency guarantee. The first height includes colder validation/runtime paths, and these single ordered runs do not establish a monotonic height-scaling relationship. Two journeys still abandoned under unchanged patience at 250 floors. Cumulative allocation figures are not resident memory. Step timings cover `GameSession.Step`; wall time and allocations additionally include minute sampling and checkpoint serialization. Rendering, audio, frame time and graphical FPS were not measured, and this workload does not represent a fully occupied 250-floor production district.

Reproduce after the Release test suites have built the verified core:

```powershell
dotnet run --project tools/VerticalDistrict.TransportReferenceBenchmarks -c Release -p:CoreAssembly=C:/Users/alexa/Documents/the-tower/src/VerticalDistrict.Core/bin/Release/net8.0/VerticalDistrict.Core.dll -- artifacts/transport-reference-performance.json Data
```
