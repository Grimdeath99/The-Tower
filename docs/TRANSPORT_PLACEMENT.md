# Building and editing transport

Use **Build → Transport** in the regular game. To try the tools in a small paused district, open [TransportPlacement.tscn](../Scenes/TransportPlacement.tscn) in Godot 4.7.2 .NET and run the current scene with **F6**. It instances the game's Main scene, starts on the stairs tool and uses `user://placement-test-saves` for saves.

The reference is **English Windows Yoot Tower / Tower II**. The [reference ledger](TRANSPORT_PLACEMENT_REFERENCE.md) records each layout, attempted action, original result where known, and Vertical District comparison. It separates the manual, published gameplay observations and Japanese examples. No direct original-game input test was available. The project controls and dimensions below are implementation choices.

## Controls

| Tool or control | Action |
| --- | --- |
| Stairs | Click the **leftmost bay on the lower floor**. One flight spans three bays and connects adjacent levels in both directions. In a double or triple lobby, the preview can offer the entire run from G in one click. |
| Escalator · 3 bays | Click the **leftmost bay on the lower floor** to build both lanes together. One click on G can span a two- or three-floor lobby. |
| All five elevator models | Press at either end and drag vertically. The initial bay remains fixed. Release to buy one installation with one car. Solid squares show enabled stops and hollow squares show available landings. |
| Edit shaft extent | Drag the labeled top or bottom handle. The other end stays fixed. Use the elevator build tool to start a separate installation. |
| Inspect transport | Click an installation. At a shared landing, the unit **starting** on that floor takes priority. Hover to check the highlighted floor pair. Click the lower landing of the unit below to select that one. |
| Inspect room | Temporarily hide transport and click the tenant behind it. Escape returns to ordinary selection. |
| Hide shaft / Show shaft | In the selected bank's inspector, hide just that shaft's structure to see the room behind it. Cars remain visible. Editing, inspecting or removing transport reveals the shafts. Visibility resets on load. |
| Floor numbers | Click a floor in the inspector to change a shared stop for the whole bank, including [high-capacity elevators](HIGH_CAPACITY_ELEVATORS.md#extend-a-shaft-and-add-stops). For individual routes, the change applies to the selected car and displayed period. **×** marks a skipped landing. Leave at least two stops enabled. |
| Configure bank | Edit shared stops or choose **Serve all landings**. Add cars separately from height changes. Additional cars can share the original physical column. |
| Remove transport | Hover to confirm the exact pair or elevator and click to remove it. A legally overlapping room stays in place. |

**Escape** or right-click cancels. Release a drag outside the cutaway or over a sidebar to cancel it. A modal also cancels a held draft. Transport purchases are live construction actions. Finish or discard any pending blueprint before editing transport.

**Mint** means the placement is valid. **Coral** explains a hard failure. An **amber placement warning** indicates a valid purchase without a current route from the lobby to a boarding point. For example, an escalator on a detached wing may have landings on two floors but no public approach from G. Access checks use the permitted activity and enabled stops, including intermediate floors. People can detour between disconnected wings using other levels. Direct walking requires continuous support from slabs or stair and escalator landings.

## Building stairs

Choose **Build → Transport → Stairs**. Point at bay 7 on the lower floor to cover bays 7–9 on both levels. Leave one bay between those landings and another transport installation. You can place a lift at bay 11, leaving bay 10 free of transport. To continue upstairs, click bay 7 on the next floor. Aligned flights share the middle landing. The open stair artwork keeps the room, furniture and occupants visible.

## Building escalators

Choose **Build → Transport → Escalator · 3 bays**. A single **3 × 1** installation carries people in both directions. The **$7,000** price covers both lanes for one floor. All escalators have red handrails, clear glass sides and silver treads. Ordinary floors show the two lanes from the side on mirrored diagonals. Only lobby floors show them from the front, with passengers riding up on the left and down on the right.

Click bay 7 on the lower floor to cover bays 7–9. Leave bay 10 clear of transport if you want to place a lift at bay 11. Maintenance, housekeeping and waste crews still need stairs or a service elevator for duty journeys.

## Double and triple lobbies

1. Build the first regular floor over the lobby. Cover at least three bays where the top landing will go.
2. Select **Stairs** or **Escalator · 3 bays**. On **G**, point at the leftmost of three bays inside the same lobby. Check the full height and total price in the preview.
3. Click once to buy all flights together. In a tall lobby, two front-facing escalator lanes run continuously between red handrails. Each intermediate landing gives people three walkable bays and leaves the rest of the opening clear.

| Lobby | Top landing | Size | Stairs | Escalator with both lanes |
| --- | --- | --- | ---: | ---: |
| Gallery | 02 | 3 × 2 | $7,000 | $14,000 |
| Grand | 03 | 3 × 3 | $10,500 | $21,000 |

If the floor above is missing or part of the stack already exists, build individual flights at the same left bay. The last flight needs a supported floor at the top. **Inspect transport** and **Remove transport** still act on one flight at a time. To fill a gap, select the same tool and click the lower landing of the missing flight. Replacing an escalator flight restores both lanes for $7,000.

## Inside any room

[See the six-floor example](FEATURES.md#transport-through-any-room). Public and service elevators, stairs and escalators can share any room in either construction order. Their travel permissions still apply. For example, a service elevator can run through a hotel but guests need a public route. Separate decorations still reserve the bays they occupy.

The catalogue test builds each of the 206 room definitions before and after each of the four transport families. It checks room operations, access, occupancy on every level, save restoration and direction of travel. Custom transport rules can still exclude rooms for a specific family.

## Inside a multi-storey room

[See the five-floor headquarters example](FEATURES.md#transport-through-multi-storey-rooms). Each supported floor can host an elevator stop or a stair or escalator landing. Place the route first when the room needs it for construction. Adding another route later leaves the lease, staff and furnishings intact. A marked landing on an intermediate level serves that floor even if the room itself uses a different entrance.

The Godot scene check runs with `--construction-smoke --passage-smoke`. It builds a headquarters over stairs and checks access in both directions, a middle elevator stop and separate inspection of the room and flight. A second tower places single-floor offices, venues and services along the three routes and tests a downward elevator drag, escalators and stair replacement. Add `--passage-capture` in a graphical run to write `artifacts/passage-game.png` and `artifacts/all-rooms-game.png`.

## Geometry and charges

Build the [floor slabs](FLOOR_CONSTRUCTION.md) first. Inside a tall lobby, stairs and escalators support their own three-bay landings. Any extra landing clearance still needs a slab. The landings add no floor area for rooms. An elevator shaft may pass through that opening between supported endpoints, with no intermediate stops. Transport never buys slabs automatically.

The standard site has [256 bays](WIDE_SITES.md), B10 through B1, G and 01 through 249, subject to permits. Elevators can start away from G. There is no forced 15-floor transfer grid.

The [placement validator](../src/VerticalDistrict.Core/Transport/TransportPlacement.cs) keeps structure, tenants, installations and landing space separate. The renderer draws rooms, transport, routes, people and previews in separate passes. The old panel's search for a room-free column could skip legal placements. Suggestions now use the same validation as the cutaway. Buildings retain their rooms, operations, contracts, capacity and occupants in both construction orders.

- New stairs and escalators occupy **three bays**. Local, Express and Service shafts occupy one bay each. Large Capacity shafts use two bays and Express Large Capacity shafts use three. New games require **one bay between separate installations on a shared floor**. The shaded side bays show this spacing. They may contain compatible rooms. The gap ends at a building edge.
- Each family in [simulation.rules.json](../Data/simulation.rules.json) controls width, room compatibility, the minimum gap, exclusive landing margin and shared landings. The larger of the two gap values applies. A landing margin adds separately supported, exclusive space on both sides. It defaults to zero. See the [family table](TRANSPORT_PLACEMENT_REFERENCE.md#geometry-for-new-games).
- Aligned consecutive stairs or aligned consecutive escalators may share their middle landing. Duplicates, mixed-family intersections and other conflicts fail. A drawing extending beyond its logical footprint does not reserve a bay.
- Both escalator lanes share one footprint, construction charge, access policy and removal action. Passengers can board at either end. Removing a flight closes both lanes between those two levels.
- Local and service lifts initially stop at all landings. Express lifts start with the two ends enabled. See `localStopsAtEveryFloor` and `expressStopsAtEveryFloor`. The construction price comes from the current simulation rules.
- [Extent edits](../src/VerticalDistrict.Core/Transport/TransportResize.cs) charge per **added level per physical shaft**. Local, Express and Service use the floor construction rate. Large Capacity and Express Large Capacity use their respective shaft rates. Shared cars do not multiply this cost. Repeating an extent has no charge. Shortening gives no refund.
- Existing enabled stops survive extension. New landings start disabled. Shortening requires deactivating stops outside the remaining extent, stopped empty cars within it and no waiting or approaching assignments. Demolition protects occupied connections and required onward transfers. An alternative counts only if it can be reached from the passenger's actual position or committed exit.
- Preview and commit use the same rules. Commit repeats the checks, including current funds and geometry. A paid purchase adds one ledger entry and invalidates routes. A failed edit leaves the authoritative state intact. Lobby reachability is cached by origin, activity, structural version and transport version.

## Saves

Existing stairs and escalators keep their original width when you load an older tower. Every existing escalator gains two-way service at no extra cost, even if it occupies one bay. New stairs and escalators use three bays, including replacements after demolition. Saved installations retain their IDs, types, extents, landings, enabled stops, car lanes, journeys and independent rooms. [Matching older profiles](../src/VerticalDistrict.Core/Simulation/GameSession.Persistence.cs) keep their zero-gap rules through subsequent saves, so adjacent legacy installations remain legal. A different unrelated tuning change still fails fingerprint validation.

The [schema-8 fixture](../tests/VerticalDistrict.Persistence.Tests/Fixtures/schema8-separate-shafts-active.json) includes separate shaft columns, an escalator, stairs, four rooms, twenty waiting journeys and four riders. Migration infers types and landings while keeping those columns, people and accounts. See [fixture provenance](../tests/VerticalDistrict.Persistence.Tests/Fixtures/README.md) and [persistence tests](../tests/VerticalDistrict.Persistence.Tests/PlacementPersistenceCases.cs) for the older save paths and rejection checks.

## Repeatable manual checks

The [fixture](../Scripts/Main.TransportPlacement.cs) has B1 through 03, an occupied office on 03, an office and shop on 04, and an elevator at bay 28 from G through 03. Floors 04 and 05 have two wings, bays 1–9 and 21–32. Bay labels in the game and this checklist start at 1. Leave time paused unless instructed to run it.

1. At bay 3 on 03, hover and click **Stairs**. Confirm the preview covers bays 3–5 on 03–04, cash drops once and the office stays at 8/8. Click the same spot again. It should reject the duplicate. Click bay 3 on 04 to continue to 05. Inspect each link and the room, then use **Remove transport** at 03. The office and upper unit should remain.
2. Try stairs from 03 at bay 15, where 04 has no slab. Then try bay 29 beside the existing shaft. Both should fail without charging. Bay 30 should succeed, covering bays 30–32. Leave the right wing of 05 disconnected until step 3.
3. Select **Escalator · 3 bays**. On 04 at bay 25, check that the preview covers bays 25–27. Click once. Confirm a single $7,000 charge and inspect the link between 04 and 05. Passengers can travel both ways.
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
| B–C | One click builds both escalator lanes for one charge. Consecutive flights share a landing. Passengers can travel in both directions and resume a return trip after loading. |
| D | Rooms before and after transport retain their full footprints. Occupied office identity, tenant, population and occupancy survive the purchase. Restrictive profiles work in either order. |
| E | Missing slabs, crossed installations, insufficient gaps and landing margins fail. Changes in funds or geometry after the initial quote are detected on release. |
| F | Upward local and downward express drags retain their bay and correct initial stops. A start at a supported roof works. Two vertically adjacent installations remain independent. Both drag directions cross a tall lobby without intermediate landings. |
| G | Both ends extend while a car carries riders. Existing car and journey snapshots survive. Removing, shortening and changing stops while occupied fail. An empty car can be shortened safely. |
| H–I | Escape, modal dialogs, sidebars and outside releases prevent purchases. Placement stays aligned after panning, zooming and text scaling. |
| J | Isolated supported transit shows an access warning and can be bought. Gaps, available landings and middle stops affect reachability. |
| K | Clicking a floor changes service. Hiding one shaft changes only the view. Separate selection and demolition retain the overlapping room. |
| L | An extended, occupied installation reloads and continues identically for 400 more simulation ticks. The split roof, co-located rooms, transport and rules also round-trip. |

The focused renderer checks for 14 fresh images in `artifacts`, including [stairs](../artifacts/placement-stairs-preview.png), [missing support](../artifacts/placement-split-roof.png), [shaft extension](../artifacts/placement-extension-preview.png), [moving riders](../artifacts/placement-extension-built.png) and [the revealed storefront](../artifacts/placement-behind-shaft.png). The [focused run log](../artifacts/placement-scene.log) records the input markers. These tests do not establish original-game behavior or cover every desktop interaction.

## Reference limits

The manual establishes separation, adjacent-floor links, adjustable shafts and stop controls. Exact dimensions, clearance conversion, room-specific exceptions, shared landing exceptions, escalator lane count, initial stop patterns, gearbox layout, original prices and Windows drag gestures remain open. Vertical District includes two lanes in one escalator purchase. No mirror gesture is inferred. See [R01–R15](TRANSPORT_PLACEMENT_REFERENCE.md#reference-action-cases) for the corresponding accepted, rejected and unknown outcomes.

[Earlier export records](EXPORT.md) and [activity tests](TRANSPORT_ACCESS.md) describe their own builds. A fresh source verification does not update a previously exported Windows package.
