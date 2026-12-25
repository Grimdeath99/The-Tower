# Live tower simulation integration

The [Tower Activity guide](TOWER_ACTIVITY.md) covers the F4 overview, room list and F10 handoff.

## Runtime and time

The installed Godot MCP session reports Vertical District, `res://Scenes/Main.tscn`, Godot 4.7.2 .NET. This checkout includes Godot assets under `vd_world/art` and a C# save browser. It has no `vd_sim` runtime or `vd_world/tests` GDScript harness. The existing `GameSession` owns the simulation. All seven ranks, the save location, the building catalogue and the host's agreements, hotel calendar, pricing, dispatch and billing remain in use.

`GameSession.Step` advances the clock and transport once per game second. The transport period is shared by the F4 cards, standby schedules, stopping floors and operating hours. The simulation publishes room activity after settlement. No UI timer advances the world. The UI refresh delay only limits how often it asks for another snapshot.

## Connecting demand

The native map addresses each door by its room ID and physical floor and bay. The default entrance is the first open ground lobby. A multi-floor office uses each employee’s actual assigned floor. Routes include walking to landings, corridors, traversable cross-wing bridges and transfers. Floor numbers alone do not connect wings.

Existing catalogue businesses already have an outside market, group check-ins and accepted move-in appointments. Those sources continue to supply their own demand. An explicit visitor window replaces the outside market for that room. Internal lunch visits still use the host's suitability, prices, opening, stock and route checks. A successful visit can only charge through the existing wallet transaction. Staff and checked-in guests retain their normal service and booking lifecycles.

Use stable room and roster IDs from the active session. Check each command’s `Success` and `Message`. Run edits on the owner through the normal simulation command boundary.

| C# call | Effect |
|---|---|
| `session.SetDailyTraffic(lobbyId)` | Use a ground lobby for new visits and enable staggered timing on an older tower. |
| `session.SetDailyTraffic(null)` | Stop new managed intake. Existing people retain their exits. |
| `session.SetAutoVisits(roomId, false)` | Leave this room's incoming traffic to the host. |
| `session.SetDailyVisitors(roomId)` | Schedule eight outside opportunities between 09:00 and 20:00. |
| `session.SetDailyVisitors(roomId, 36, 420, 1200)` | Request 36 opportunities between 07:00 and 20:00. Minutes can cross midnight. Equal boundaries cover a full day. |
| `session.SetDailyVisitors(roomId, 0)` | Stop external intake at that venue while retaining internal demand. A null count restores the market. |
| `session.SetCounterStock(roomId, 12)` | Cap a counter at 12 purchases. Zero means out of stock. Null restores procurement on purchase. |
| `session.SetMemberLink(residentId, employeeId)` | Link existing contract handles into one identity and prevent overlapping trips. A null employee removes the link. |
| `session.RoomActivity()[roomId]` | Read state, headcount, capacity and staff inside from the same observation as the room renderer. |
| `session.TowerActivity(includeRooms: true)` | Read the four periods, actual transport loads, income and room list. |

Registered and reserved member slots plus configured visitor slots are limited to 100,000. Manual passenger IDs are retained even if the same ID occurs on a roster. The host's pre-arranged first appointments are preserved when using its automatic lobby. Choosing an explicit lobby also staggers initial standard office intake. Established ordinary shifts start from 08:00 and end from 17:00. Specialty offices retain their working calendars.

## Reports and persistence

- `TransportDispatch.cs` indexes eligible boarding floors. It evaluates real pickup walks, exit walks, dwell, motion, direction, passenger destinations, reservations and capacity. Equivalent requests share the same offers. Stable call age and person ID determine commitment order.
- `TransportActivityReport.cs` looks up actual physical shafts, including empty shafts, and checks each car's service, riders and electrical feeder. Demand is shown separately from unmet power. A finishing car can have riders and draw power without taking more calls.
- `GameSession.LiveActivity.cs` observes committed boardings and completed requests. The wait average uses all boardings in that period. Reboarding during the same journey adds a transfer. The daily sales card reads successful shop and food receipts. Income comes from the existing operating ledger.
- `Main.TowerActivity.cs` permits one outstanding refresh on the shared worker pool. Only the main thread touches Godot controls. Changes to the world generation, command boundary, open page, simulation day or period invalidate stale results. A paused world remains queryable.
- `GameSession.DailyTraffic.cs` and `GameSession.Persistence.cs` save demand, finite stock, original exits, roster links, manual IDs and the optional daily counters. Old saves can be opened and saved without inserting guessed data. Missing counters begin on the next tick. Midnight clears the daily cards and preserves longer-term progression.
- `GameSession.Presentation.cs` and the existing sprite renderer resolve room IDs directly. The snapshot excludes people walking past and waiting outside. Construction, cleaning, vacancy and closure take priority over occupancy. The busy threshold is 75%. Art marker limits affect how many people can be drawn.

## Reproduce the checks

Use the installed Godot .NET executable in place of `godot`. Run from the project root.

```powershell
dotnet build VerticalDistrict.Game.csproj -c Debug
godot --headless --path . --import
dotnet run --project tests/VerticalDistrict.Transport.Tests -c Release
dotnet run --project tests/VerticalDistrict.Simulation.Tests -c Release -- "Daily traffic"
dotnet run --project tests/VerticalDistrict.Simulation.Tests -c Release -- "Live tower"
dotnet run --project tests/VerticalDistrict.Management.Tests -c Release -- "Live rooms"
dotnet run --project tests/VerticalDistrict.Persistence.Tests -c Release
godot --headless --path . -- --construction-smoke --activity-smoke
godot --headless --path . -- --construction-smoke --rooms-smoke
godot --windowed --resolution 1280x720 --path . -- --construction-smoke --activity-smoke
```

The C# integration checks cover the six scenarios in the brief and the installed sprite packs. The corresponding GDScript files were absent.

| Check | Result |
|---|---|
| Mixed-use day | 12 offices, six homes, eight hotel units, four counters and two public venues. Eight cars in four shafts. One express shaft supplied two others. Full saves and reports were identical after 86,400 ticks in serial and four-worker runs with two reloads. |
| Passenger routes | A real transfer produced two boardings and one completed trip. A disconnected passenger stayed outside the hall queue. An offline shaft reported zero power and service. |
| Commerce and residents | Tests covered a missed closing-time visit, utility outage, broken route, last item sold once, manual journey, changed lobby, a worker linked to a home and lunch with street demand disabled. |
| Room artwork | Godot checked 25 office, 24 leisure, 24 service and 42 decor designs. The broader room check covered 286 definitions, 683 sheets and 15,478 named frames. |
| Scaled F4 | 1920 × 1080 and 1280 × 720 passed, including 175% interface scale and 130% text, an empty world, the room list, arrival controls and F10 opening the second shaft of a parallel bank. |
| Additional local stress check | 180 concurrent reports and full serial comparisons agreed across 21,600 ticks, 585 published batches, four reloads and worker widths from zero through four. |

The final .NET Release runs passed 872 cases across transport (191), simulation (138), persistence (165), management (277), finance (18), geography (23) and core (60). Progression passed 1,839 additional checks. The Godot editor build completed without warnings or errors. A later set of menu icon changes in the workspace also passed the 1280 × 720 activity check after the staged Windows build had been compiled.

All 26 checks of the exported Windows game passed. All 138 references in the six checked guide pages resolved. The 420 files in the [Windows ZIP](../artifacts/VerticalDistrict-Live-Simulation-Windows-x64.zip) matched the published export by SHA-256.
