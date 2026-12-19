# Horizontal floor construction

Updated 2026-12-12 · Godot 4.7.2 .NET · C# · [256 buildable bays](WIDE_SITES.md)

## Try a drag

**Build a lobby on G first.** This also applies to the first basement and to blueprints. The Tokyo morning scenario already has a street entrance. A tall lobby supports its first paid slab on 02 or 03 and reserves the space in between. See [Lobby construction](LOBBY_CONSTRUCTION.md).

For a [full stair or escalator run](TRANSPORT_PLACEMENT.md#double-and-triple-lobbies), build that slab across the three bays where the top landing will go. In **Build → Transport**, choose **Stairs** or **Escalator · 3 bays**. One escalator purchase covers both directions. Click the leftmost of those bays on G, keeping all three inside the lobby. The preview shows **3 × 2** for a Gallery Lobby and **3 × 3** for a Grand Lobby. Only the three bays of each intermediate landing become walkable inside the opening. The landings add no floor area or room support.

Select **New Game → Tokyo Central · Morning rush**, pause with **Space** and press **−** twice to show the roof of the Tokyo tower. Use **Build → Rooms → Floor** or press **F**. Choose level **12**, immediately above 11. Hold the left mouse button, drag from bay 2 to bay 4, and release. Extend from 2 to 6. The second drag adds bays 5 and 6 for $312.50. Repeat in reverse for a $0 overlap. A single click buys one bay.

Follow the **+** and **=** symbols for new and existing bays. A gold outline shows the anchor. An **X** marks a conflict. The width includes the two endpoint bays, including when you reverse direction. Escape or right click cancels the gesture. Releasing over the sidebar, inspector, active floating controls or outside the canvas also cancels it.

![A supported extension through an existing office and two elevator bays](floor-extend.png)

This extension adds 11 bays to an occupied section. The remaining gap to the second wing stays open. New space can be built before it has transport. The preview warns when there is no public approach from an open ground lobby.

![A rejected whole span with two unsupported bays above the edge of level 01](floor-unsupported.png)

Even if some bays show a green plus, **Blocked** rejects the entire selection. Extend the supporting level first or change your endpoints.

## Construction and saved state

The interaction baseline is the horizontal single-level drag specified in the supplied requirement. The preview symbols, cancellation, extension rules and pricing are Vertical District decisions.

- The UI displays bays 1–256 on the standard site. Commands take zero-based, half-open ranges. For example, visible bays 2–6 map to `[1, 6)`. The renderer, proposal and commit share this conversion. Floor 0 is the permanent foundation. Rank caps apply to upper levels through 249. Basement construction stops at −10.
- One nonnegative `BigInteger` mask in `ConstructionWorld` records each built level. Set bits represent supported bays. Sorted level keys retain the existing `Floors` API. Rooms, shafts, landings and multi-story interiors use separate placement checks. Stair and escalator landings across a lobby opening leave its floor mask unchanged. New construction writes only previously absent bits. It cannot replace a reserved opening or an occupied room.
- Each added bay must have support at the same horizontal position one level closer to G or on a lobby ceiling. There is no gap threshold, automatic room or shaft support purchase, or cantilever. Drafts replay the same commands and charge their actual accumulated costs.
- The price is the difference between the cumulative prices of the covered bay counts before and after the operation. Each cumulative price is the catalogue's 32-bay cost in minor units times the covered count divided by 32, rounded down. This also reconciles custom prices that do not divide evenly. Each new bay costs $156.25. A 32-bay section costs $5,000, and a complete 256-bay level costs $40,000.
- Release recomputes the proposal. Invalid and duplicate spans change neither cash nor topology. A purchase writes one `Construction.Floor` entry and advances structural topology once. The existing navigation cache observes this version. Same-level walks require a continuous run, including walks to elevator cars. Distinct wings may still have a real detour through another level.
- The world snapshot now records `siteWidth`. Older saves inherit the site setting. A purchase without a mask always covers the original bays 1–32. Construction schemas 3 and 4 use `addedFloorMask` to replay other spans from the ordered ledger, including purchases past bay 32. Reload checks support, continuity, costs, footprint reservations and active route geometry. Previews never enter the save. Old builds cannot read schema 3.
- **Build → Rooms → Remove floor** removes all sections of an empty outer level without a refund. The [Demolish hammer](DEMOLITION.md) only removes rooms and leaves existing floor coverage intact. Individual slab bays cannot be removed separately.

## Changed files

The following paths identify the floor-related work. Several transport and UI files also contain independent changes from the shared workspace.

| Area | Paths |
|---|---|
| Structure, quote, debit | `src/VerticalDistrict.Core/ConstructionWorld.cs`, `ConstructionWorld.Floors.cs` |
| Migration and history | `src/VerticalDistrict.Core/Persistence/ConstructionWorld.Persistence.cs`, `src/VerticalDistrict.Core/Simulation/GameSession.Persistence.cs` |
| Walking, shafts, support and saving journeys | Under `src/VerticalDistrict.Core/Transport/` — `TransportPlacement.cs`, `TransportSystem.cs`, `TransportBanks.cs`, `TransportAccess.cs`, `TransportPersistence.cs` |
| Nearby services and tutorial | Under `src/VerticalDistrict.Core/Simulation/` — `GameSession.Retail.cs`, `GameSession.Neighborhood.cs`, `CivicCenter.cs` |
| Controls and plans | Under `Scripts/` — `Main.cs`, `Main.FloorConstruction.cs`, `Main.BuildSidebar.cs`, `Main.Blueprints.cs`, `Main.CivicCenter.cs` |
| Canvas and hit testing | Under `Scripts/` — `TowerCanvas.cs`, `TowerCanvas.Floors.cs`, `TowerCanvas.Construction.cs`, `TowerCanvas.Scenery.cs`, `TowerCanvas.TransportArt.cs`, `TowerCanvas.Inspection.cs` |
| Automated checks | `Scripts/Main.FloorTests.cs`, `tests/VerticalDistrict.Core.Tests/FloorSpanTests.cs`, `tests/VerticalDistrict.Transport.Tests/TransportFloorSpanCases.cs`, `tests/VerticalDistrict.Persistence.Tests/FloorSpanPersistenceCases.cs` and their three `Program.cs` entry points |
| Documentation and export | `README.md`, `docs/FEATURES.md`, `docs/PROJECT_STATUS.md`, `docs/FEATURE_MATRIX.md`, `docs/GDD_COVERAGE.md`, this document, the two floor screenshots, and `tools/export-windows.ps1` |

## Reproduce the checks

From the repository root in PowerShell, with the existing local toolchain and restored packages, run the focused checks or the complete verifier. The last command requires the matching Windows export templates and runtime packages.

```powershell
dotnet build VerticalDistrict.Game.csproj --no-restore --nologo
dotnet run --project tests/VerticalDistrict.Core.Tests -c Release
dotnet run --project tests/VerticalDistrict.Transport.Tests -c Release --no-restore
dotnet run --project tests/VerticalDistrict.Persistence.Tests --no-restore -c Release
& 'I:\Program Files\Godot\Godot_v4.7.2-stable_mono_win64_console.exe' --headless --path . --log-file .build/floor-headless.log -- --construction-smoke --floor-smoke
& 'I:\Program Files\Godot\Godot_v4.7.2-stable_mono_win64.exe' --path . --audio-driver Dummy --log-file .build/floor-render.log -- --construction-smoke --floor-smoke --management-captures
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\verify.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\export-windows.ps1
```

The graphics run writes `artifacts/floor-extend.png` and `artifacts/floor-unsupported.png`. On this machine the sandboxed headless engine reports a Windows root certificate store warning. The offline checks do not use network certificates. The verifier records this diagnostic and fails on unexpected engine errors.

## Verification evidence

All 334 checks passed across seven suites. The integrated scene ran in Godot 4.7.2 .NET and in the Windows export. The floor checks also passed in a graphical Godot run with screenshot capture.

| Cases | What was exercised |
|---|---|
| A–F | Clicked the actual Floor button. Sent viewport press, movement and release events in both directions. Checked an identical saved transaction, reversal across the anchor, vertical motion, two-sided expansion, one-bay click, no-op overlap and saving mid-drag. |
| G–I | Sent Escape, right click, focus-loss notification, tool change and releases over the sidebar and inspector. The inspector covered otherwise buildable bays. Changed money and geometry before release. Tested whole-span rejection across an unsupported section and a negative bay. |
| J | Changed zoom, pan and text scaling while held. Checked grid boundaries around G and a negative level. Dragged edge to edge at the empty-site home camera. |
| K–L | Extended across a leased office, public lift and service lift during a live queue, ride and work assignment. Checked unchanged activity, saved and reloaded a genuine gap and joined it by dragging. Confirmed the newly reachable destination immediately. Core tests also compared 300 seconds of continued simulation. |
| M | Built through the viewport on B10 and 249 and checked rejected releases on −11 and 250. Core tests separately cover rank and width limits. |
| Plans | Staged two overlapping drags and a no-op, checked the exact quote and unchanged live world, undid the extension and bought the remaining span. |

Godot MCP also drove the standard main scene. With time paused, dragging from visible bay 6 to 15 while moving the cursor downward built ten bays on level 12 for $1,562.50. A second drag from 11 to 22 selected five existing and seven new bays for $1,093.75. Hovering over the completed end bay showed $0.

The focus test injected the Godot notification. A physical Alt+Tab, touchscreens and other operating systems were not exercised.
