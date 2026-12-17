# Building and editing transport

Use **Build → Transport** in the regular game. To try the tools in a small paused district, open [TransportPlacement.tscn](../Scenes/TransportPlacement.tscn) in Godot 4.7.2 .NET and run the current scene with **F6**. It instances the game's Main scene, starts on the stairs tool and uses `user://placement-test-saves` for saves.

The reference is **English Windows Yoot Tower / Tower II**. The [reference ledger](TRANSPORT_PLACEMENT_REFERENCE.md) records each layout, attempted action, original result where known, and Vertical District comparison. It separates the manual, published gameplay observations and Japanese examples. No direct original-game input test was available. The project controls and dimensions below are implementation choices.

## Controls

| Tool or control | Action |
| --- | --- |
| Stairs | Hover over the **lower** floor. The two labels identify the landings. Click once to create one bidirectional connection. Click on the next floor to continue. |
| Escalator · up / down | Click the lower landing for either direction. Each click buys one complete directed installation. The down version boards on the upper floor. |
| Local / Express / Service elevator | Press at either end and drag vertically. The initial bay remains fixed. Release to buy one installation with one car. Solid squares show enabled stops and hollow squares show available landings. |
| Edit shaft extent | Drag the labeled top or bottom handle. The other end stays fixed. Use the elevator build tool to start a separate installation. |
| Inspect transport | Click an installation. At a shared landing, the unit **starting** on that floor takes priority. Hover to check the highlighted floor pair. Click the lower landing of the unit below to select that one. |
| Inspect room | Temporarily hide transport and click the tenant behind it. Escape returns to ordinary selection. |
| Hide shaft / Show shaft | In the selected bank's inspector, hide just that shaft's structure to see the room behind it. Cars remain visible. Editing, inspecting or removing transport reveals the shafts. Visibility resets on load. |
| Floor numbers | In the same inspector, click to change stops once the cars are stopped and unloaded. **×** marks a skipped landing. Leave at least two stops enabled. |
| Configure bank | Add cars separately from height changes. Additional cars can share the original physical column. |
| Remove transport | Hover to confirm the exact pair or elevator and click to remove it. A legally overlapping room stays in place. |

**Escape** or right-click cancels. Release a drag outside the cutaway or over a sidebar to cancel it. A modal also cancels a held draft. Transport purchases are live construction actions. Finish or discard any pending blueprint before editing transport.

**Mint** means the placement is valid. **Coral** explains a hard failure. **Amber** indicates a valid purchase without a current route from the lobby to a boarding point. For example, reaching the exit of a down escalator from below does not give access to its entrance. Access checks use the permitted activity and enabled stops, including intermediate floors. People can detour between disconnected wings using other levels. Direct walking requires a continuous floor span.

## Inside any room

[See the six-floor example](FEATURES.md#transport-through-any-room). Public and service elevators, stairs and escalators can share any room in either construction order. Their travel permissions still apply. For example, a service elevator can run through a hotel but guests need a public route. Separate decorations still reserve the bays they occupy.

The catalogue test builds each of the 206 room definitions before and after each of the four transport families. It checks room operations, access, occupancy on every level, save restoration and direction of travel. Custom transport rules can still exclude rooms for a specific family.

## Inside a multi-storey room

[See the five-floor headquarters example](FEATURES.md#transport-through-multi-storey-rooms). Each supported floor can host an elevator stop or a stair or escalator landing. Place the route first when the room needs it for construction. Adding another route later leaves the lease, staff and furnishings intact. A marked landing on an intermediate level serves that floor even if the room itself uses a different entrance.

The Godot scene check runs with `--construction-smoke --passage-smoke`. It builds a headquarters over stairs, removes one flight, checks that up escalators alone cannot carry people home and connects the return trip by elevator. It also checks a middle stop and separate inspection of the room and flight. A second tower places single-floor offices, venues and services along the three routes and tests a downward elevator drag, down escalators and stair replacement. Add `--passage-capture` in a graphical run to write `artifacts/passage-game.png` and `artifacts/all-rooms-game.png`.

## Geometry and charges

Build the [floor slabs](FLOOR_CONSTRUCTION.md) first. Both ends of a connection and all boarding points need real slabs, including any configured landing margin. A shaft needs support along its full height, with one exception. It can pass through the open interior of a multi-level lobby between supported endpoints. The open volume receives no floors, stops or landings. No hidden slab purchase occurs. This differs from the original manual's automatic floor policy. The standard site has [256 bays](WIDE_SITES.md), B10 through B1, G and 01 through 249, subject to permits. Elevators can start away from G. There is no forced 15-floor transfer grid.

The [placement validator](../src/VerticalDistrict.Core/Transport/TransportPlacement.cs) keeps structure, tenants, installations and landing space separate. The renderer draws rooms, transport, routes, people and previews in separate passes. The old panel's search for a room-free column could skip legal placements. Suggestions now use the same validation as the cutaway. Buildings retain their rooms, operations, contracts, capacity and occupants in both construction orders.

- New games assign a one-bay body to each family and require **one bay between different transit bodies on a shared floor**. The shaded side bays show this spacing. They may contain compatible rooms. The gap ends at a building edge.
- Each family in [simulation.rules.json](../Data/simulation.rules.json) controls width, room compatibility, the minimum gap, exclusive landing margin and shared landings. The larger of the two gap values applies. A landing margin adds separately supported, exclusive space on both sides. It defaults to zero. See the [family table](TRANSPORT_PLACEMENT_REFERENCE.md#geometry-for-new-games).
- Aligned consecutive stairs or aligned consecutive escalators may share their middle landing. Duplicates, mixed-family intersections and other conflicts fail. A drawing extending beyond its logical footprint does not reserve a bay.
- The default `escalatorIncludesReturnLane` is false. An experimental profile can set it to true to test an alternative interpretation. The palette then offers one escalator pair. Both directions share a footprint, price, admission policy and removal action. The trip and placement tests check the return direction separately. This option is not a finding about the original game.
- Local and service lifts initially stop at all landings. Express lifts start with the two ends enabled. See `localStopsAtEveryFloor` and `expressStopsAtEveryFloor`. The construction price comes from the current simulation rules. [Extent edits](../src/VerticalDistrict.Core/Transport/TransportResize.cs) use one existing floor-cost amount per **added level per distinct physical column**. Shared cars do not multiply this cost. Repeating an extent has no charge. Shortening gives no refund.
- Existing enabled stops survive extension. New landings start disabled. Shortening requires deactivating stops outside the remaining extent, stopped empty cars within it and no waiting or approaching assignments. Demolition protects occupied connections and required onward transfers. An alternative counts only if it can be reached from the passenger's actual position or committed exit.
- Preview and commit use the same rules. Commit repeats the checks, including current funds and geometry. A paid purchase adds one ledger entry and invalidates routes. A failed edit leaves the authoritative state intact. Lobby reachability is cached by origin, activity, structural version and transport version.

## Saves

Session schema **9** and transport schema **4** retain IDs, types, extents, landings, enabled stops, car lanes, direction, journeys and the independent rooms. Geometry is reproduced from the installation data and validated rules fingerprint. [Matching older profiles](../src/VerticalDistrict.Core/Simulation/GameSession.Persistence.cs) keep their zero-gap rules through subsequent saves, so adjacent legacy installations remain legal. A different unrelated tuning change still fails fingerprint validation.

The [schema-8 fixture](../tests/VerticalDistrict.Persistence.Tests/Fixtures/schema8-separate-shafts-active.json) includes separate shaft columns, an escalator, stairs, four rooms, twenty waiting journeys and four riders. Migration infers types and landings while keeping those columns, people and accounts. See [fixture provenance](../tests/VerticalDistrict.Persistence.Tests/Fixtures/README.md) and [persistence tests](../tests/VerticalDistrict.Persistence.Tests/PlacementPersistenceCases.cs) for the older save paths and rejection checks.

## Repeatable manual checks

The [fixture](../Scripts/Main.TransportPlacement.cs) has B1 through 03, an occupied office on 03, an office and shop on 04, and an elevator at bay 28 from G through 03. Floors 04 and 05 have two wings, bays 1–9 and 21–32. Bay labels in the game and this checklist start at 1. Leave time paused unless instructed to run it.

1. At bay 3 on 03, hover and click **Stairs**. Confirm the preview covers 03–04, cash drops once and the office stays at 8/8. Click the same spot again. It should reject the duplicate. Click on 04 to continue to 05. Inspect each link and the room, then use **Remove transport** at 03. The office and upper unit should remain.
2. Try stairs from 03 at bay 15, where 04 has no slab. Then try bay 27 beside the existing shaft. Both should fail without charging. Bay 26 should succeed. Avoid building above bay 26 until step 3.
3. On 04 at bay 30, select **Escalator · down**. The accessible lower exit does not supply an entrance on 05 in this wing. Confirm the amber warning, then click once. Inspect the down direction. Build the up unit at bay 32. Confirm both connections remain.
4. Drag **Local elevator** from bay 23 on 05 down to 03, moving sideways before release. It should stay at bay 23 through the shop. Choose **Inspect transport**, hide and show the shaft, then click **05** to skip it. Select **Edit extent**. Drag the top down to 04 and back to 05. Confirm the original ID, one level of extension cost and a skipped 05. Click **05** again to restore service.
5. Drag an **Express elevator** from G to 02 at bay 23. Both installations should stay distinct and the express should skip 01. Drag its top to 03 with **Edit shaft extent**. It should reject the conflict. Add a car from **Configure bank** and check the shaft width. Remove the upper elevator and inspect the shop and lower elevator.
6. Start a vertical drag and press Escape. Repeat and release over a sidebar. Neither attempt should cost money. Pan with middle drag, zoom with the wheel, change text size and place a connection. Confirm the preview aligns with the purchase.
7. Restart the fixture. Close the occupied office and run time until riders board elevator #1. Pause while moving. Extend its top from 03 to 04 and its bottom from G to B1. Check car and passenger IDs, unchanged stops, new skipped landings and incremental prices. Try shortening and removal while occupied. Save, reload and run until passengers arrive.

## Automated checks

The December 12, 2026 [verification run](../artifacts/transport-placement-verification.log) passed **357/357** cases across seven suites, including 71 transport and 95 persistence cases. The integrated scene and focused headless and rendered tests passed in the shared project. The run logged the offline Windows certificate-store diagnostic and a nullable warning in the concurrent title tests. The final solution build reported zero warnings and zero errors. Godot MCP was also used for a live stair purchase over an occupied office. The longer checklist above is provided for repeatable manual review.

From the repository root, build and run the seven suites plus the integrated Godot smoke test. The next two commands exercise the focused scene headlessly and with rendering respectively.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\verify.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\review-transport-placement.ps1 -Headless
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\review-transport-placement.ps1
```

[Viewport checks](../Scripts/Main.TransportPlacement.cs) use Godot mouse and key events for the sidebar, inspector and cutaway. Validated commands set up fixtures, create demand and simulate a changing world during a drag. [Core placement](../tests/VerticalDistrict.Transport.Tests/TransportPlacementCases.cs), [split floors](../tests/VerticalDistrict.Transport.Tests/TransportFloorSpanCases.cs) and [transfer safety](../tests/VerticalDistrict.Transport.Tests/TransportRemovalCases.cs) provide additional coverage.

| Case | Expected and observed result |
| --- | --- |
| A | One stair click over an occupied office creates both landings, one charge and immediate duty access. A duplicate leaves the snapshot unchanged. |
| B–C | One click builds a directed escalator. Its boarding direction is enforced. Consecutive pairs of the same family stack. The alternate lane profile allows both directions for one charge and resumes a return trip after loading. |
| D | Rooms before and after transport retain their full footprints. Occupied office identity, tenant, population and occupancy survive the purchase. Restrictive profiles work in either order. |
| E | Missing slabs, crossed installations, insufficient gaps and landing margins fail. Changes in funds or geometry after the initial quote are detected on release. |
| F | Upward local and downward express drags retain their bay and correct initial stops. A start at a supported roof works. Two vertically adjacent installations remain independent. Both drag directions cross a tall lobby without intermediate landings. |
| G | Both ends extend while a car carries riders. Existing car and journey snapshots survive. Removing, shortening and changing stops while occupied fail. An empty car can be shortened safely. |
| H–I | Escape, modal dialogs, sidebars and outside releases prevent purchases. Placement stays aligned after panning, zooming and text scaling. |
| J | Isolated supported transit shows an access warning and can be bought. Gaps, one-way boarding and middle stops affect reachability. |
| K | Clicking a floor changes service. Hiding one shaft changes only the view. Separate selection and demolition retain the overlapping room. |
| L | An extended, occupied installation reloads and continues identically for 400 more simulation ticks. The split roof, co-located rooms, transport and rules also round-trip. |

The focused renderer checks for 14 fresh images in `artifacts`, including [stairs](../artifacts/placement-stairs-preview.png), [missing support](../artifacts/placement-split-roof.png), [shaft extension](../artifacts/placement-extension-preview.png), [moving riders](../artifacts/placement-extension-built.png) and [the revealed storefront](../artifacts/placement-behind-shaft.png). The [focused run log](../artifacts/placement-scene.log) records the input markers. These tests do not establish original-game behavior or cover every desktop interaction.

## Reference limits

The manual establishes separation, adjacent-floor links, adjustable shafts and stop controls. Exact dimensions, clearance conversion, room-specific exceptions, shared landing exceptions, escalator lane count, initial stop patterns, gearbox layout, original prices and Windows drag gestures remain open. The default profile keeps one directed lane per escalator purchase. No mirror gesture is inferred. See [R01–R15](TRANSPORT_PLACEMENT_REFERENCE.md#reference-action-cases) for the corresponding accepted, rejected and unknown outcomes.

[Earlier export records](EXPORT.md) and [activity tests](TRANSPORT_ACCESS.md) describe their own builds. A fresh source verification does not update a previously exported Windows package.
