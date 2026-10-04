# Transport construction correction

The existing Godot project now has complete stair/escalator placement, vertical elevator dragging, in-place extent editing, compact car addition, independent room/transport selection and safe save migration. This correction preserves the activity permissions, physical journeys, dispatch, management and toolchain from the [preceding activity slice](TRANSPORT_ACCESS.md). It does not complete every later transport behavior or certify identical Yoot Tower placement.

The target is **English Windows Yoot Tower / Tower II**. The [placement reference ledger](TRANSPORT_PLACEMENT_REFERENCE.md) records primary manual pages, accepted/rejected reference action descriptions and unresolved cases. No original executable was played during this audit. Historical facts and the project's chosen defaults are separate.

## Player controls

Use the left **Transport construction** selector, then **Use transport tool**. The active tool appears above the cutaway. The Transport window also opens construction and extent tools.

| Tool | Action and result |
| --- | --- |
| Stairs | Click the **lower landing**. One transaction creates both landings and the bidirectional adjacent-floor connection. The tool stays selected. |
| Escalator · up / down | Click the lower floor. One transaction creates one complete directed unit, including its two endpoints. Direction does not change its construction footprint. Reference lane pairing is unresolved. |
| Local / Express / Service elevator | Press on a starting floor, drag vertically in either direction and release. X stays locked to the starting bay. One installation receives a stable ID, type, extent, landing opportunities, stops and initial car. |
| Edit shaft extent | Press an existing installation's labeled top or bottom handle and drag that endpoint. The preview quotes only added physical extent. Existing stops and active cars remain unchanged. |
| Inspect transport / Inspect room | Explicitly select the intended layer when rooms and transport share a location. A selected connection shows both endpoints and direction. The bank inspector separates extent, landings and enabled stops. |
| Remove transport | Remove just the targeted complete connection or elevator. Occupied/unsafe removals are rejected. The legally overlapping room is preserved. |
| Add car in this installation | In the selected bank's Transport controls, add an independent car inside its existing primary column. Extent editing and car management are separate actions. |

Escape or right-click cancels construction. A released drag outside the cutaway cancels. Opening a modal panel cancels an unfinished drag and prevents construction behind that panel. New/edited transport uses the same pointer-to-grid conversion as the ordinary cutaway, including camera pan, zoom and interface scaling.

Both structural slabs must exist for a floor link; every crossed slab must exist for a shaft. No floors are created automatically. Bounds remain ground 0, floors 0–249 and basements −1 through −10, with existing progression/support restrictions. An elevator may start above or below ground. There is no new 15-floor transfer grid or sky-lobby requirement.

Mint previews indicate valid geometry; coral previews explain rejection. Amber **Access warning** text is separate from validity: supported but presently disconnected transport can be built while the district is under construction. A quote includes the relevant construction price. Commit revalidates against current state.

## Geometry, transactions and live edits

[TransportPlacement.cs](../src/VerticalDistrict.Core/Transport/TransportPlacement.cs) separates structural support, tenant occupancy, transport bodies and landing/access footprints. Drawing bounds are not authoritative collision rectangles. Room placement checks the same per-family compatibility in the opposite construction order. Legal overlap keeps the room's ID, footprint, capacity, operation, contract and occupants.

Each transport family has its own immutable placement rule in [simulation.rules.json](../Data/simulation.rules.json): width, room compatibility, lateral clearance and adjacent-landing sharing. Current values are **provisional**:

| Family | Width | Rooms may share | Extra lateral clearance | Shared landing exception |
| --- | --- | --- | --- | --- |
| Stairs | 1 project bay | Yes | 0 bays | Same family/X on successive floor pairs |
| Escalator | 1 project bay | Yes | 0 bays | Same family/X on successive floor pairs |
| Public elevator | 1 bay per distinct physical X | Yes | 0 bays | None |
| Service elevator | 1 bay per distinct physical X | Yes | 0 bays | None |

**The manual establishes lateral separation but does not establish a conversion into this grid. Default zero extra clearance does not reproduce that reference rule.** Configured nonzero clearance and room exclusion are implemented and tested, including a real-input one-bay-clearance fixture. The original room overlap and stacked-unit exceptions remain unverified. Logical escalator direction is separate from its footprint; the current complete construction unit is one directed lane, pending original lane-count evidence.

Transport/transport body and landing intersections are rejected outside the declared sharing exception. Initial local/service stops cover all supported landing opportunities; express stops start at the endpoints. `LocalStopsAtEveryFloor` and `ExpressStopsAtEveryFloor` are configurable initialization policies. A stop is a subset of landing opportunities, which are distinct from shaft extent and car count.

[TransportResize.cs](../src/VerticalDistrict.Core/Transport/TransportResize.cs) extends the existing installation without resetting cars, current travel, passengers, requests or settings. Added levels become landing opportunities with their stops **disabled**. The existing floor-cost amount is charged per added level per distinct physical column; this is a provisional transport charge and creates no slab. Cars sharing a compact column do not multiply the extent charge. Repeating the same extent is a no-op.

Shortening requires external stops to be disabled first, stopped empty cars within the retained extent and no waiting/approaching assignments. Unsafe edits return an explanation and preserve state. Removal does not silently delete passengers. Existing explicit recovery controls remain separate.

Preview and commit share pure validation, including support, boundaries, compatibility, funds and transaction/topology limits. Rejection and cancellation leave cash, ledger, rooms, passengers and topology unchanged. Successful commands charge once and invalidate route caches once; hovering does not rebuild the navigation graph. Route reachability queries for access warnings remain read-only. Rendering draws rooms, installations, people and previews in distinct passes; physical shaft segments and landing marks do not require a stretched sprite or a room per floor.

## Save compatibility

Current saves use **session schema 9 / transport schema 4**. Banks persist stable IDs, type, physical extents, landing opportunities, enabled stops and car lanes. Current rules fingerprints cover placement parameters. Co-located rooms remain independent saved room objects.

Schema-8 migration infers local/service type and landing opportunities from the old extent while retaining old separate-column X coordinates, car IDs, riders, queues, room data, cash and ledger. Schemas 2–7 retain their earlier validated migration paths and activity-access transition behavior. Invalid footprints, stops outside landings, conflicting geometry, unknown types and corrupt candidate state are rejected before replacing the current session or last-good save.

The [schema-8 fixture](../tests/VerticalDistrict.Persistence.Tests/Fixtures/schema8-separate-shafts-active.json) was produced and reloaded with the preserved previous binary, rather than fabricated by editing a new save. It contains separate shaft columns, an escalator and stairs, four rooms, twenty waiting journeys and four riders. [Fixture provenance](../tests/VerticalDistrict.Persistence.Tests/Fixtures/README.md) records its source hash. New compact cars and legacy separate columns both retain exact saved continuation.

## Automated and rendered acceptance

The first complete stair workflow was connected and passed before expanding to elevators: [first-workflow log](../artifacts/placement-stair-acceptance.log). The focused [placement input run](../artifacts/placement-input-acceptance.log) drives real Godot viewport mouse/key events through construction gestures; fixture setup uses validated commands. It does not substitute direct object spawning for the construction actions under test.

| User case | Executed acceptance |
| --- | --- |
| A | One real click places a complete stair over an occupied office, charges once and immediately supplies a duty route. Duplicate click is rejected without state change. |
| B | Up/down escalator clicks create configured complete directed units and immediate connections. |
| C | Successive units share the configured landing; conflicting other-family units fail. |
| D | Room-before-transport and transport-before-room coexistence pass. Occupied-office identity, operation, occupants and capacity are preserved. Core/session tests also exercise restrictive family profiles in both orders. |
| E | Existing transport overlap, missing support, configured lateral clearance, boundaries and funds are rejected atomically. A nonzero-clearance fixture also accepts a sufficiently separated unit. |
| F | Upward local and downward express drags lock the original X, create one bank/charge and initialize the correct landing/stop sets, including a start above ground. |
| G | Both endpoint drags extend an installation while a car travels with riders. IDs, car/journey snapshots and enabled stops stay intact; only added geometry is charged. Unsafe shortening/removal fail unchanged. |
| H | Escape and modal input handling cancel non-authoritative drafts, with byte-identical snapshot comparisons. Outside-cutaway release is implemented and included in the manual checklist. |
| I | Actual construction remains aligned after camera pan/zoom and an interface text-size change. |
| J | A supported isolated service elevator previews an amber access warning and builds successfully. Warning inspection is pure. |
| K | Explicit transport and room selection target the correct object. Removing the co-located stair preserves the office and its tenant. Core/session tests also cover elevator removal. |
| L | Co-located layout reloads exactly; an occupied, extended installation saves/reloads and continues identically for 400 more simulated seconds. Genuine schema-8 migration and corrupt-candidate rejection are covered separately. |

Build and run all suites plus the combined Godot scene:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\verify.ps1
```

Run just the actual-input placement scene, or render its twelve captures:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\review-transport-placement.ps1 -Headless
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\review-transport-placement.ps1
```

The full graphical workflow is `tools/review-management.ps1`: twelve placement views plus eighteen existing management, ownership, retail and transport views. Captures include [stair preview](../artifacts/placement-stairs-preview.png), [selected co-located stair](../artifacts/placement-stairs-built.png), [stacked units](../artifacts/placement-stacked.png), [escalators](../artifacts/placement-escalators.png), [conflict](../artifacts/placement-rejected.png), [new shaft preview](../artifacts/placement-elevator-preview.png), [constructed elevators](../artifacts/placement-elevators-built.png), [extension preview](../artifacts/placement-extension-preview.png), [extended installation](../artifacts/placement-extension-built.png), [access warning](../artifacts/placement-disconnected.png), [configured clearance](../artifacts/placement-clearance.png) and [insufficient funds](../artifacts/placement-unaffordable.png). A retained tool immediately previews a duplicate after placement; its red rejection does not indicate that the preceding build failed.

The final [combined verifier](../artifacts/placement-verification.log) passed **301/301 cases**: 23 construction, 54 transport, 80 persistence, 22 geography, 33 simulation, 18 finance and 71 management. The solution built with zero warnings/errors. The complete Godot scene passed all placement, activity, transfer, retail and construction markers. The first full run exposed one stale simulation assertion requiring blanket room exclusion; its [failure log](../artifacts/placement-verification-stale-exclusion.log) is preserved. The updated regression now checks coexistence and restrictive profiles in both orders, room preservation and independent transport removal.

The final [graphical workflow](../artifacts/placement-graphical-review.log) passed and all **30 views** were reviewed. Review corrections aligned tool captions, construction guidance and one-based bay numbers across the cutaway, inspector and Transport panel. The final adapter correction was followed by a [clean solution build](../artifacts/placement-final-build.log), successful complete graphical/input rerun and fresh export; the unchanged core retains the 301-case result above. Refreshed bank and extension images confirm consistent coordinates and eight riders still aboard. Longer inspectors retain intended scrolling. The sole accepted engine diagnostic is the known Windows certificate-store warning on the offline path.

The fresh [Windows executable](../artifacts/windows/VerticalDistrict.exe) exported on the first attempt and passed the same complete scene outside the editor, including real placement input. Keep the entire **189-file / 190,051,490-byte** `artifacts/windows` folder together. [Export workflow](../artifacts/placement-export-workflow.log), [ExportRelease build](../artifacts/export-build.log), [standalone smoke](../artifacts/export-smoke-process.log) and [package hash check](../artifacts/placement-package-check.json) record the result. The packaged core matches the newly built ExportRelease core; normal project asset [restore](../artifacts/placement-normalize-restore.log) succeeded afterward. No engine or SDK version changed, and no downloads were needed. [EXPORT.md](EXPORT.md) retains prior package evidence separately.

Passing project tests establishes the disclosed rules, not the unknown original-game outcomes in reference cases R05–R11. Headless scene acceptance and screenshots do not establish rendered FPS or exhaustive interactive Windows release acceptance. Previous scale measurements in the activity handoff retain their previous source hash; no placement performance measurement is claimed.

## Manual acceptance

1. Start **New district → Office commute scenario**, pause after workers arrive, and add a stair using the left palette across an occupied office's floor and the slab below. Inspect transport, then inspect the room. Confirm unchanged occupancy and independent selection; remove just the stairs.
2. Add successive stairs and directed escalators on consecutive floor pairs. Try a conflicting transport unit and missing upper slab. Check the highlighted endpoints and specific error, then cancel; cash must stay unchanged.
3. Drag a local elevator upward and an express elevator downward on supported floors. Move the pointer sideways during each drag. Verify one fixed-X installation and the different initial stop sets.
4. Open the selected elevator's Transport panel, add a car, and confirm the visible physical column does not widen. Add supported floor slabs above/below, then use **Edit shaft extent** while passengers ride. Verify the same bank/car IDs, retained stops and new disabled landing opportunities; enable new stops separately when safe.
5. Attempt shortening/removal while occupied. The operation must explain rejection and preserve riders. Later, clear riders/assignments and external stops before safely shortening an idle installation.
6. Start another drag; press Escape. Repeat and release outside the cutaway or open a modal. Check no charge or partial object. Change text size, pan and zoom, then place another unit and compare preview to result.
7. Build a supported installation away from the current entrance network. Verify an access warning permits construction. Save with an occupied extended installation, load, and observe continued movement. Repeat with the included genuine old-save fixture through the persistence tests.

These are repeatable desktop instructions. The automated input coverage above is executed; this checklist does not claim a separate exhaustive human playthrough.

## Remaining fidelity and scope limits

Exact original widths, clearance units, per-room overlap permissions, stacking exceptions, escalator lane pairing and Windows gestures require direct reference action evidence. The original manual's automatic-floor policy is not implemented: prebuilt full-width slabs are the explicit project policy. Segmented wings are not represented, so no separate-wing bridging behavior is claimed. Compact cars retain the existing independent simulation; authentic car collision/passing behavior is unresolved. Escalator continuous-flow admission, broader operating controls and later transport behavior remain backlog. This correction adds no subway/dock workflow, unrelated business system or transport-AI rewrite.
