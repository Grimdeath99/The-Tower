# Utilities integration notes

[Player guide and illustrated example](UTILITIES.md)

## Data and room art

The available brief included the room specifications. Its companion JSON, PNG and scene files were absent. This project supplies its own [catalogue](../vd_utilities/catalogue.json), 30 equipment sheets and 30 card images. The six starter profiles use new balance values. The existing Utility Plant, Public Restroom and Service Room keep their original definitions. The construction catalogue now has 286 definitions.

The core project embeds the JSON once. `UtilityCatalog` checks IDs, counts, grouping and dimensions at load time. The game uses hyphenated IDs internally and resolves underscore spellings at the pack boundary. Give each new card a unique stable ID. A functional change to throughput also requires a matching change to the dispatch rules and tests. The solver currently defines its physical limits in C#.

The game renders PNG strips using its existing room clock. A card uses 40 × 48 pixels per bay. The tower uses a 27 × 64 grid and reserves trim for walls and floor edges. Each cutaway frame is 56 pixels high and three pixels narrower than its grid span. Frames 0–3 show operating equipment, 4–7 show a shutdown and 8–11 show construction. `TowerCanvas.UtilityArt.cs` selects the frame and technician markers. The people sprites represent assigned staff. Service jobs have their own travel and work state.

## Simulation and saves

- `GameSession.UtilityGrid.cs` builds branch membership, samples demand, and caches a read-only projection. A forecast runs the same dispatch with a candidate machine. Only the operating interval commits reserves, electricity charges and work.
- `GameSession.UtilityPlacement.cs` validates special sites and compares coverage. A booster suggestion requires a physically available placement and enough simulated flow for that customer. Relocation uses the host's demolition and replacement transactions. The new shell receives a new room ID. Its equipment retains reserves, priority, condition, closure and pending deliveries. The original ledger entries retain the old ID.
- `UtilitySolver*.cs` handles resource allocation and inventories. One game minute advances stores by 1/60 hour. Rates remain distinct from balances. Electricity costs 16 cents per imported kWh. Fractional cents carry into the next bill.
- `GameSession.UtilityOperations.cs` restores equipment, inventory, bridge connections, outstanding delivery times, dispatch settings and billing state. Maintenance uses the normal service queue. Save migration can read the previous catalogue fingerprint. Towers without specialist equipment, connected utility trunks or isolated supplies retain the earlier municipal rules.
- The Utilities catalogue filter and service map selector are profile preferences stored alongside favorites. Opening a report from a warning can temporarily change the active view. These choices do not modify the tower save.

## Where more game data would help

| System | Current rule | Data that could replace it |
|---|---|---|
| Distribution | Connected slabs and the first split between wings determine service zones. Street lobby columns carry utilities. Sky atriums interrupt them. Each completed Skybridge has one optional, free trunk for all systems. | Individual feeder, riser, duct, telecom and waste paths, per-system bridge connections and construction tariffs |
| Site limits | Import and fibre limits use site width and connected wing share. Supply isolation switches apply tower-wide. | Site-specific contracts and individual utility outage events |
| Demand | Room use, staffing, presence, size, local time and the district's weather profile determine loads. Daylight and precipitation use the scenery forecast even with animation disabled. | Metered demand profiles, ambient temperatures, roof shading and measured rainfall by site |
| Emergency service | Dispatch reserves power for occupied lifts, controls and essential pumps. Lift wear responds to the assigned machine room. Lift movement still follows transport rules. | Motor loads, stalled-car rescue and emergency dispatch policies from the transport simulation |
| Logistics | The service queue handles repairs. Fuel and parts orders use a timed delivery with access and funds checks. Collection uses mass and volume balances by room. | Physical delivery vehicles, loading dock schedules, separate batch IDs and municipal collection contracts |

## Verification

Run the existing Core, Simulation, Management, Finance, Geography, Transport and Persistence test projects in Release mode. The focused cases live in `tests/VerticalDistrict.Simulation.Tests/UtilitySolverCases.cs`, `GameSessionUtilityCases.cs` and `tests/VerticalDistrict.Management.Tests/UtilityMaintenanceCases.cs`.

The following switches run the integrated scenes in an existing build. They create isolated test towers.

```powershell
.\VerticalDistrict.exe --headless -- --construction-smoke --utility-smoke
.\VerticalDistrict.exe --headless -- --construction-smoke --rooms-smoke
```

The Windows export script checks for both success markers. For screenshots, launch the project from the editor build of Godot with `--resolution 1672x940 -- --construction-smoke --utility-smoke --utility-capture`. The output goes to the project's `artifacts` directory.
