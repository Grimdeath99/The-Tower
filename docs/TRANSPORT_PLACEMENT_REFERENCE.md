# Transport placement reference

Research date: **2026-10-03**. Target: **English Windows Yoot Tower**, using the English Sega manual covering Windows 95/98. This record supports the user's construction correction; it does not certify that Vertical District reproduces every original placement rule. Runtime acceptance belongs in the construction handoff, separately from historical evidence.

## Source and confidence

The [archived manual](https://archive.org/download/yoottower/yoottowermanual.zip/) has a November 1998 introduction and [Windows installation instructions on printed p6](https://archive.org/download/yoottower/yoottowermanual.zip/03.jpg). It also covers Macintosh; some later control instructions mention Mac keys. Therefore a printed tool's existence is stronger evidence than assuming every modifier or screenshot belongs to Windows. No original executable version/hash was matched or run during this audit. SimTower, Japanese Tower II expansions, the iPad adaptation and Mac-only manuals were not substituted.

**Documented** below means primary printed evidence. **Reported observation** means another author's account, without our controlled reproduction. **Unknown** means no sufficient edition-specific evidence. **Provisional project rule** means an implementation choice authorized by the current request, not a historical discovery. Viewing a manual screenshot does not count as directly observing an accepted or rejected construction action.

The inspected spreads are cached under ignored `.build/transport-reference-manual`: `12.png` (pp23–24), `13.png` (pp25–26), `14.png` (pp27–28), `15.png` (pp29–30), `16.png` (pp31–32), `24.png` (pp47–48), `25.jpg` (pp49–50) and `29.jpg` (pp57–58). They are research material, not shipped art. Existing access/capacity findings remain in [TRANSPORT_REFERENCE_RULES.md](TRANSPORT_REFERENCE_RULES.md).

## Documented placement and editing rules

| ID | Primary finding | Confidence and implementation implication |
| --- | --- | --- |
| P01 | Building an item can automatically add its supporting floor; the floor cost is included. Transport receives additional floor area for access beyond the item's own size. [P23](https://archive.org/download/yoottower/yoottowermanual.zip/12.png) | High for the printed policy. No clearance width is supplied. Separate support, installation and access geometry. Explicit prebuilt slabs remain a disclosed project choice unless automatic support and its complete cost are implemented. |
| P02 | An item extending beyond the supporting floor below is rejected; insufficient funds including required floor construction also prevent placement. [P24](https://archive.org/download/yoottower/yoottowermanual.zip/12.png) | High. These support structural and financial validation, independently of current path access. They do not establish tenant/transport collision rules. |
| P03 | Transit installations sharing floors require lateral separation on both sides. Shafts crossing the same floors are an explicit example; placing another transit item too close shows the invalid-placement cursor. [P25](https://archive.org/download/yoottower/yoottowermanual.zip/13.png) | High for a separation rule, **unknown** exact distance and exceptions. This is transport-to-transport evidence, not a blanket tenant-room exclusion. |
| P04 | A separate elevator extension tool lengthens or shortens an existing shaft. Clicking its machine room with demolition removes the shaft's elevators. [P28](https://archive.org/download/yoottower/yoottowermanual.zip/14.png) | High for editable installations and distinct demolition targeting. Exact drag gesture, endpoint handles, pricing and occupied-edit behavior are unknown. |
| P05 | Stairs and escalators connect adjacent floors; the manual illustrates each as a diagonal item. [P30](https://archive.org/download/yoottower/yoottowermanual.zip/15.png) | High for adjacency. An illustration does not establish construction width, landing offset, lane count, direction, mirror support or a stacking exception. |
| P06 | Simple elevators permit multiple cars in one shaft; the prose gives six cars and a 15-floor range plus two gearbox floors. [P30](https://archive.org/download/yoottower/yoottowermanual.zip/15.png) | High transcription. Exact span counting, gearbox placement, car width and conversion to project bays remain unknown. Do not infer that each added car needs another visible shaft footprint. Capacity contradictions are already recorded in the earlier reference. |
| P07 | Hiding the shaft display reveals items behind it. Stops can be toggled independently in the elevator window. [P48](https://archive.org/download/yoottower/yoottowermanual.zip/24.png) | High. Supports separate visual layers and stop state. It does **not** prove every room type can occupy every shaft/landing coordinate or that both build orders are accepted. |

The first-person [PC guide by Mimu Bunnylin](https://gamefaqs.gamespot.com/pc/142965-yoot-tower/faqs/54898), version 1.3 dated 2011-05-02, explicitly identifies the English Windows edition and reports four reference steps of space on either side of transport. This is an **unreproduced observation**, not a verified numeric specification. Its block diagram and noise advice do not show the room/transport construction sequence. No executable build, measurement protocol or mapping to Vertical District bays is supplied. The number is recorded as a lead, not adopted as four project tiles. Conflicting numbers from forum recollections are not implementation authority.

## Reference action cases

These are reference-fidelity records, not passing Vertical District tests. “Documented accepted/rejected” records what the manual says; none of the following was replayed in the original executable. Unknown outcomes must not become invented expected results.

| Case | Starting reference layout and attempted action | Original result / resulting geometry | Equivalent Vertical District requirement |
| --- | --- | --- | --- |
| R01 | Supported tower with an un-floored extension; place an affordable item. | **Documented accepted**, subject to support limits; underlying floor is added, with extra access area for transit. P01. Exact transit extent unknown. | Declare whether support is prebuilt or generated. Preview all generated geometry and cost; no hidden additions. |
| R02 | Existing tower; place an item beyond the supporting floor edge or beyond available funds. | **Documented rejected**. P02. No accepted geometry described. | Specific structural/funds error; rejected command leaves rooms, transport, cash and graph unchanged. |
| R03 | Existing transit installation; place another too close on a shared floor. | **Documented rejected** with invalid cursor. P03. Numeric boundary and family exceptions unknown. | Explicit configurable compatibility/clearance check; test the chosen boundary without calling it historical. |
| R04 | Existing elevator shaft; select extension tool and change its height. | **Documented supported** operation. P04. Gesture and rider/stop preservation not described. | Up/down extension preserves installation identity and live state; endpoint drag is the user's provisional interaction. |
| R05 | Ordinary tenant rooms on adjacent floors; add stairs or an escalator at the same horizontal position. Repeat in reverse construction order. | **Unknown** acceptance, legal overlap extent and resulting geometry. No inspected screenshot records either action. | Choose per-family provisional coexistence explicitly; both orders must agree, preserving room identity and contracts. |
| R06 | Tenant room beneath a shaft or landing; construct the other object in either order. | **Unknown** collision rule. P07 proves visual concealment only. | Keep tenant compatibility independent of shaft drawing bounds; document the chosen policy. |
| R07 | One stair/escalator unit; add the next floor-pair unit at a shared landing. | **Unknown** permitted stacking, horizontal alignment and clearance-sharing exception. P03 is not sufficient to decide it. | Explicit shared-landing rule plus incompatible-overlap cases; no automatic whole-sprite rectangle exclusion. |
| R08 | Two adjacent floors; click an escalator item once. | Adjacency is documented; **unknown** whether one construction creates one directed lane, paired lanes or another unit. | Disclose configured unit/lane policy. Construction footprint and traversal permissions remain separate. |
| R09 | Valid start position; drag a new elevator upward or downward; add a car afterward. | **Unknown** initial drag and car-add gestures/width. P06 documents several cars belonging to one shaft. | User-authorized vertical drag may proceed as a provisional control. Compact car geometry requires its own explicit rule. |
| R10 | Structurally supported floors with no present entrance route; place transit. | **Unknown** original acceptance or warning. | Separate support from operational reachability; chosen disconnected-construction behavior is a project policy. |
| R11 | Legally co-located room and transit, including an occupied connection; remove only transit. | Shaft demolition targeting documented; **unknown** co-location and occupied-removal outcome. | Select the intended installation, preserve its room, and reject or safely drain occupied removal. |

## Baseline implementation restrictions identified

The pre-correction [TransportSystem.cs](../src/VerticalDistrict.Core/Transport/TransportSystem.cs) uses `HasRoom` to reject both elevator bays and both endpoints of stairs/escalators, while `Occupies` reserves their bays against later room placement. `ConfigureBank` requires rebuilding to change shaft extents. These are existing project restrictions; the primary evidence above does not establish them as original-game requirements. This is a baseline audit, not a claim that these checks remain unchanged after the construction correction.

Full-width supported floor slabs currently provide horizontal movement. That abstraction does not establish permission to bridge a future empty wing gap. Tenant rectangles, rendered diagonals, structural floor coverage, transport bodies and landings require distinct meaning even if represented within the same grid.

## Provisional choices that must stay visible

The current request authorizes click-to-place adjacent-floor stairs/escalators, a lower-floor anchor, retained tool selection, Escape cancellation, vertically locked elevator dragging, and extension handles when original gestures remain unknown. These are implementation defaults. No historical keyboard shortcut or pixel measurement is implied.

The implementation states each family's tenant-overlay flag, body footprint, endpoint geometry, lateral clearance, stacking exception, and escalator lane policy below. Unknown original values remain configurable; they do not block transactional previews, actual input integration, selection, in-place extension or save compatibility. Transport compatibility is checked separately from tenant coexistence.

Keep current construction prices in their existing authority. Preserve the requested ground-0 numbering, floors 0–249 and basements −1 through −10 as project scale choices. No manual span, lateral “step,” image pixel or gearbox count is silently converted into a project tile. Initial enabled stops, added-stop policy and car geometry also need explicit implementation decisions.

Acceptance must cover the user's actual-input cases A–L: complete units, permitted stacking, both room/transport build orders, incompatible/clearance rejection, both elevator drag directions, live extension, pure cancellation, pan/zoom/UI-scale alignment, disconnected warnings, isolated demolition and active save/load. Passing those cases validates the disclosed project rules; only original reference action evidence can close the historical unknowns above.

## Selected project parameters

These are **provisional Vertical District choices**, settled for this construction slice on 2026-10-03. They are not verified original dimensions or coexistence exceptions. `TransportRuleset.PlacementFor(family)` is the authoritative lookup; configuration and its fingerprint travel with the rules profile.

| Family | Body width | Tenant coexistence | Additional lateral clearance | Consecutive landing sharing |
| --- | --- | --- | --- | --- |
| Stairs | 1 project bay | Allowed | 0 project bays | Allowed for the same family and X on consecutive floor pairs |
| Escalator | 1 project bay | Allowed | 0 project bays | Allowed for the same family and X on consecutive floor pairs |
| Public elevator | 1 project bay per distinct shaft X | Allowed | 0 project bays | No stair-style sharing exception |
| Service elevator | 1 project bay per distinct shaft X | Allowed | 0 project bays | No stair-style sharing exception |

**Zero additional clearance is retained prototype geometry, not fulfillment of the manual's unspecified lateral-separation rule.** Actual installation/landing intersections remain incompatible outside the declared sharing exception. `HorizontalClearanceBays` accepts 0–4 and `WidthBays` accepts 1–8 as engineering bounds; no historical unit mapping is implied. Non-default clearance and exclusion configurations require their own validation coverage. Allowing tenant coexistence for all four families is an explicit project default, while reference cases R05/R06 remain unknown.

Each stair placement creates one bidirectional adjacent-floor connection. Each escalator placement creates one complete, explicitly selected up or down connection; reference pairing remains unknown. Logical direction is separate from the construction footprint. No free-angle or multi-floor stair geometry is introduced.

Structural slabs must already exist. Placement creates no hidden floors or corridors. Current full-width floor support remains the project abstraction; this slice does not establish wing or bridge geometry. A missing present route to an open entrance produces a construction warning rather than substituting for structural validation.

New local/service elevators start with all landing opportunities enabled because `LocalStopsAtEveryFloor=true`. New express elevators start with endpoint stops because `ExpressStopsAtEveryFloor=false`. These fields govern initialization, not mandatory later stop spacing. Each installation retains distinct extent, landing opportunities, enabled stops and cars. Additional compact cars can share the primary bay; existing saves with cars at separate shaft X coordinates retain that geometry. Neither model establishes historical car passing or physical collision rules.

Extending an installation retains its ID, existing cars and active state, assignments and stop configuration. New floors become landing opportunities with stops initially disabled. The provisional extension price uses the existing floor-cost amount for each added level at each distinct physical shaft X; it is a transport construction charge and does not create a slab. Compact cars sharing one X do not multiply that physical-extent charge. Unsafe shortening/removal must be rejected or use an explicit safe procedure.

The dedicated palette uses click placement for complete stairs/escalators, vertical X-locked drags for new elevators, and top/bottom handles for extent edits. These are the user's provisional gestures. Independent room/transport inspection and transport-only removal keep co-located objects selectable. Current project acceptance passed 301 cases, actual-input A–L coverage, review of 30 final captures and a fresh standalone Windows export; [TRANSPORT_PLACEMENT.md](TRANSPORT_PLACEMENT.md) records exact evidence and broader acceptance limits. Those results do not change any original-game unknown in the reference-action table.

## Implementation map and scope

| Responsibility | Source |
| --- | --- |
| Per-family dimensions, coexistence, sharing and initial-stop defaults | [TransportRuleset.cs](../src/VerticalDistrict.Core/Transport/TransportRuleset.cs) |
| Support/tenant/installation/landing channels and shared placement validation | [TransportPlacement.cs](../src/VerticalDistrict.Core/Transport/TransportPlacement.cs), [GameSession.Commands.cs](../src/VerticalDistrict.Core/Simulation/GameSession.Commands.cs) |
| Installation extent edits and additional compact or retained separate cars | [TransportResize.cs](../src/VerticalDistrict.Core/Transport/TransportResize.cs), [TransportBanks.cs](../src/VerticalDistrict.Core/Transport/TransportBanks.cs), [TransportModels.cs](../src/VerticalDistrict.Core/Transport/TransportModels.cs) |
| Palette, quote/commit, stop initialization, warnings and object selection | [Main.TransportConstruction.cs](../Scripts/Main.TransportConstruction.cs) |
| Pointer/grid conversion, click/drag state, cancellation and complete previews | [TowerCanvas.Construction.cs](../Scripts/TowerCanvas.Construction.cs) |
| Actual viewport acceptance driver | [Main.TransportPlacement.cs](../Scripts/Main.TransportPlacement.cs) |
| Layout, active state, migration and corrupt-candidate coverage | [PlacementPersistenceCases.cs](../tests/VerticalDistrict.Persistence.Tests/PlacementPersistenceCases.cs) |

The latest construction request superseded the earlier immediate priority of continuous escalator admission and operating controls. Its connected placement/editing workflow now passes scoped acceptance while retaining activity rules, queues, dispatch and physical journeys. Unresolved reference geometry stays visible; it does not justify an AI rewrite, station/dock work, unrelated businesses or a progression redesign. Later transport behavior remains a separate backlog.
