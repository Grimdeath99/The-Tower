# Transport placement reference

**English Windows Yoot Tower / Tower II** is the target. The original October 3 audit was updated on December 12, 2026 with a fresh reading of the Sega manual, public gameplay screenshots and a player's updated Windows guide. [Vertical District acceptance](TRANSPORT_PLACEMENT.md) covers the project implementation. A passing project test cannot establish what the original game accepted.

## Source and confidence

The [archived manual](https://archive.org/download/yoottower/yoottowermanual.zip/) has a November 1998 introduction and [Windows installation instructions on printed p6](https://archive.org/download/yoottower/yoottowermanual.zip/03.jpg). It also covers Macintosh and mentions Mac keys. We rely on its descriptions of tools while treating platform-specific gestures separately. SimTower, Japanese Tower II expansions, the iPad adaptation and Mac-only manuals are outside the target.

**Documented** means the manual describes the operation. **Visible** means the layout can be seen in a gameplay capture. **Reported** means a player describes the behavior. **Unknown** means we could not establish the specific action and result. None of the captures shows both build orders, a measured rejection boundary or a full placement gesture. No matching executable was available in the project, and the [Windows gameplay recording](https://www.youtube.com/watch?v=_7nU-GXLSt4) could not be played here. No direct original-game input test is claimed.

The manual spreads are cached in the ignored `.build/transport-reference-manual` folder. The game ships no reference artwork. [Transport reference rules](TRANSPORT_REFERENCE_RULES.md) covers access and conflicting capacity figures.

## Documented placement and editing rules

| ID | Primary finding | Confidence and implementation implication |
| --- | --- | --- |
| P01 | Building an item can automatically add its supporting floor and include that cost. Transport receives additional floor area for access beyond the item's own size. [P23](https://archive.org/download/yoottower/yoottowermanual.zip/12.png) | High for the printed policy. No clearance width is supplied. The project requires prebuilt support. |
| P02 | An item extending beyond the supporting floor below is rejected. Insufficient funds including required floor construction also prevent placement. [P24](https://archive.org/download/yoottower/yoottowermanual.zip/12.png) | High. Structural and financial validation are distinct from current path access. |
| P03 | Transit installations sharing floors require lateral separation on both sides. Shafts crossing the same floors are an explicit example. Placing another transit item too close shows the invalid-placement cursor. [P25](https://archive.org/download/yoottower/yoottowermanual.zip/13.png) | High for a separation rule, **unknown** exact distance and exceptions. The statement concerns spacing between transport installations. |
| P04 | A separate elevator extension tool lengthens or shortens an existing shaft. Clicking its machine room with demolition removes the shaft's elevators. [P28](https://archive.org/download/yoottower/yoottowermanual.zip/14.png) | High for editable installations and distinct demolition targeting. Exact drag gesture, endpoint handles, pricing and occupied-edit behavior are unknown. |
| P05 | Stairs and escalators connect adjacent floors. The manual illustrates each as a diagonal item. [P30](https://archive.org/download/yoottower/yoottowermanual.zip/15.png) | High for adjacency. The illustration leaves width, landing offset, lane count, direction, mirror support and stacking unresolved. |
| P06 | The manual describes up to six cars in one simple elevator shaft, with a 15-floor range plus two gearbox floors. [P30](https://archive.org/download/yoottower/yoottowermanual.zip/15.png) | High for the printed figures. Exact span counting, gearbox placement, car width and conversion to project bays remain unknown. |
| P07 | The magnifier opens management when clicked on a shaft away from a car. Hiding the shaft reveals items behind it. Clicking a floor number changes service for that floor. [P48](https://archive.org/download/yoottower/yoottowermanual.zip/24.png) | High. Supports separate visual layers and stop state. The original room-by-room collision rules remain unknown. |
| P08 | People travelling between disconnected wings at the same level must detour or use a bridge. The illustration shows separate floor spans with links at particular heights. [P25](https://archive.org/download/yoottower/yoottowermanual.zip/13.png) | High for discontinuous circulation. The gap-filling descriptions on pp25 and [30](https://archive.org/download/yoottower/yoottowermanual.zip/15.png) differ. Neither defines an inter-transport clearance in project bays. |
| P09 | The manual mentions a limit on the number of escalators and possible restrictions on large-elevator stops. [P25](https://archive.org/download/yoottower/yoottowermanual.zip/13.png), [P49](https://archive.org/download/yoottower/yoottowermanual.zip/25.jpg) | The Windows guide below reports no such count limit and editable stops beyond the default pattern. No particular count or compulsory transfer interval is established. |

## Gameplay evidence

| Source | Visible layout or reported play | Limit |
| --- | --- | --- |
| S1 · [LaunchBox Windows capture](https://images.launchbox-app.com/75054db2-acb9-42fb-9dc0-e7048503d436.jpg) from the [Windows listing](https://gamesdb.launchbox-app.com/games/details/6208-yoot-tower) | Room furnishings are visible through shafts. A diagonal escalator from the basement aligns with a front-facing double track in the tall lobby. | A tall lobby differs from two ordinary floors. The drawing alone cannot establish how many directions are usable after one purchase. |
| S2 · [Exhibit’V hotel interior](https://exhibitv.net/yoot-tower/) | The player identifies Windows 10. A shaft crosses furnished rooms. The right shaft ends above street level. A diagonal stair appears in front of basement retail. | This establishes a visible upper-only shaft and layered presentation. The construction sequence and original room IDs are unavailable. |
| S3 · [Biased Gamer tower capture](https://biasedgamer.com/wp-content/uploads/2024/12/gill_bates.png) from the [Mac/PC review](https://biasedgamer.com/yoot-tower-mac-pc-review/) | At both ends of the shopping floors, two diagonals share the same horizontal span across B2, B1 and the lobby. Storefronts remain visible behind them. | The interface is English. The article covers two platforms and does not identify this executable. This supports the stacking example provisionally. |
| G1 · [Kirinn Bunnylin’s Windows guide, v1.5](https://mooncore.eu/bunny/txt/yoottowr.htm), updated from the [earlier FAQ](https://gamefaqs.gamespot.com/pc/142965-yoot-tower/faqs/54898) | The size table distinguishes body widths from queue space. The discussion of two adjacent lifts counts a queue area on each side of each lift. The guide also reports changing large-elevator stops. | The player measures in floor steps. No controlled placement sweep or conversion to project bays is available. Body widths, clearances and stop defaults remain provisional. |
| G2 · [Players’ Tokyo layouts](https://www.reddit.com/r/SimTower/comments/1lhv4ku/yoot_tower_tokyo/) | Players describe escalators serving consecutive office levels, restrooms behind a lift and a shaft through hotel rooms. | These accounts specifically concern Yoot Tower. The builds and exact construction orders are unknown. |

### Separate evidence from Japanese Tower II

The [Japanese transport guide](https://matanki-saito.github.io/thetowerII/technique/elv/index.html) describes cars arranged in depth behind one another in a group. Its [diagram](https://matanki-saito.github.io/thetowerII/technique/elv/img/hyouzi.jpg) puts the group and its two queue areas in front of tenants. The [stair](https://matanki-saito.github.io/thetowerII/technique/elv/img/kaidan.jpg) and [escalator](https://matanki-saito.github.io/thetowerII/technique/elv/img/esukare.jpg) captures both show aligned consecutive diagonals above a tall lobby. These are useful comparisons for R05–R09. They cannot establish English Windows controls, exceptions or effective lane counts.

The following pairs are observations of published gameplay captures. The player supplies the intervening actions. These cases use the original floor labels and the exact Japanese revision is unknown.

| Case | Starting layout and action | Japanese result | Vertical District comparison |
| --- | --- | --- | --- |
| J1 · [Traffic experiment](https://matanki-saito.github.io/thetowerII/technique/vol/index.html) | [Before](https://matanki-saito.github.io/thetowerII/technique/vol/img/p2.jpg), shoppers travel via a right lift from 1 to 5, cross floor 5 and take a left lift to 8. Extend the right lift to 8. | **Reported accepted**. [After](https://matanki-saito.github.io/thetowerII/technique/vol/img/p3.jpg), both shafts remain. The traffic overlay and figures at the right shaft show the changed route to the store. | Independent shafts can share a transfer floor. Extending the first creates new landings. Enable its destination stop for direct service. Initial activation in the original sequence is unknown. |
| J2 · [Hotel expansion](https://matanki-saito.github.io/thetowerII/technique/hotel/index.html) | [Before](https://matanki-saito.github.io/thetowerII/technique/hotel/img/1.png), the hotel reaches 8. Build another block above, extend the simple lift and add cars. | **Reported accepted**. [After](https://matanki-saito.github.io/thetowerII/technique/hotel/img/2.png), the tower reaches 14. The simple lift keeps its horizontal position and visible width through the existing and new rows of rooms. | Extend the same installation after building support. Add cars as a separate operation. The project tests identity and live rider continuity, which the original images cannot establish. |

## Reference action cases

The right column records the corresponding project behavior. See the [viewport driver](../Scripts/Main.TransportPlacement.cs), [placement cases](../tests/VerticalDistrict.Transport.Tests/TransportPlacementCases.cs) and [floor-span cases](../tests/VerticalDistrict.Transport.Tests/TransportFloorSpanCases.cs) for the corresponding checks. For an original-game replay, record the exact build, map, initial slabs and tenants, tool, press and release positions, warning or rejection, charged amount and resulting connections. Repeat with construction order reversed where applicable.

| Case | Starting reference layout and attempted action | Original result / resulting geometry | Vertical District behavior |
| --- | --- | --- | --- |
| R01 | Supported tower with an unbuilt floor above. Place an affordable transit item. | **Documented accepted** subject to support limits. Floor and extra access area added, P01. | Requires prebuilt support for installations and actual slabs at landings. An elevator may pass through a tall lobby's open interior. It adds no floor area. This differs from P01. |
| R02 | Place beyond the supporting edge or spend more than available funds. | **Documented rejected**, P02. | Rejects before charging, creating a connection or changing a room. |
| R03 | Existing transit. Place a second installation beside it on a shared floor. | **Documented rejected** when too close, P03. Boundary and exceptions unknown. | With the new game profile, one-bay bodies at X and X+1 conflict. X and X+2 fit on clear supported slabs with default landing margins. |
| R04 | Existing shaft. Select the extent tool and change its height. | **Documented supported** lengthening and shortening, P04. Gesture and rider handling unknown. | Drag either endpoint. Extension preserves cars, riders and stops. Unsafe shortening fails. |
| R05 | Occupied tenant room. Add stairs or escalator over it, then repeat in reverse order. | **Visible** retail behind transport, S2/S3. Both original build orders and exact exclusions **unknown**. | Both orders work by default. The occupied-office test checks tenant, room, people and occupancy across a stair click. |
| R06 | Place a lift through a room, or add the room behind the lift. | **Visible** layered layouts, P07/S1/S2. Specific acceptance by room and order **unknown**. | Both orders can retain the complete room and lift. Family-specific room exclusions apply symmetrically. |
| R07 | Add the next stair or escalator at the same horizontal location one floor higher. | **Visible** stacked escalators, S3. Stair exception and permitted offsets **unknown**. | Same family and X on consecutive pairs can share the middle floor. Duplicates and a stair over an escalator conflict. |
| R08 | Two adjacent floors. Click an escalator once. | P05 establishes adjacency. Single, paired or other construction unit **unknown** even with S1. | One purchase creates one installation. The default enables the chosen direction. The alternate test profile sets `escalatorIncludesReturnLane` to true to test a pair using the same body. |
| R09 | Drag a new lift up or down above street level, then add a car. | **Visible** elevated shaft, S2. **Documented** multiple cars, P06. Original gestures and added width **unknown**. | A vertical drag locks X. Adding a compact car leaves the shaft footprint unchanged. |
| R10 | Supported floors without an entrance route. Place transit. | **Unknown** original acceptance or warning. | Accepts with an access warning. Installation creates no route through empty floor space. |
| R11 | Room and transit coincide. Demolish only the transit, then try while occupied. | Shaft targeting documented, P04. Occupied removal **unknown**. | Transport-only removal retains the room. Occupied removal is rejected through this tool. |
| R12 | Two separated wings on one level. Attempt to walk directly across the gap. | **Documented unavailable** without a bridge, P08. | A walk needs continuous slab coverage. A valid detour can go via another level. Explicitly filling the gap opens a direct route. |
| R13 | Shaft over a furnished room. Inspect the shaft and hide it. | **Documented supported**, P07. The item behind the shaft becomes visible. | **Inspect transport → Hide shaft** hides that shaft's structure and leaves the cars visible. The test checks the shop, the other shaft and the entire saved state. |
| R14 | Existing elevator. Click a floor number in the controls. | **Documented supported**, P07. Service changes at the selected floor. Restrictions during travel are **unknown**. | Click an available floor to toggle service. Tests skip a stop, shorten and re-extend the installation, then restore service. An edit during an occupied trip is rejected. |
| R15 | Tall lobby with a supported floor directly above its roof. Drag a lift between G and that floor, then test for interior stops. | **Unknown**. S1 shows transit at a tall lobby but cannot establish intermediate elevator doors. | A lift dragged in either direction between G and 03 across a three-level lobby has only G and 03 as landing opportunities. An adjacent-floor stair into open space fails. |

## Project rules and limits

Earlier versions reserved transport against rooms in both directions. The October correction replaced those checks with a per-family room policy. It still permitted immediately neighboring installations whenever both extra landing margins were zero. The December profile adds a distinct separation check to address P03.

### Geometry for new games

The [simulation profile](../Data/simulation.rules.json) stores these project values under `transport.placement`. [TransportRuleset.PlacementFor](../src/VerticalDistrict.Core/Transport/TransportRuleset.cs) supplies the relevant family rule. No verified conversion links the reference game's floor steps, captured pixels and Vertical District bays. The project keeps its existing body scale and uses the smallest positive whole-bay separation for P03. The exact original dimensions remain unresolved.

| Family | Body width in bays | Rooms allowed | Minimum gap between bodies | Extra landing margin per side | Shared middle landing |
| --- | --- | --- | --- | --- | --- |
| Stairs | 1 | Yes | 1 bay | 0 bays | Same X and family, consecutive floor pairs |
| Escalator | 1 | Yes | 1 bay | 0 bays | Same X and family, consecutive floor pairs |
| Public elevator | 1 per distinct shaft X | Yes | 1 bay | 0 bays | No |
| Service elevator | 1 per distinct shaft X | Yes | 1 bay | 0 bays | No |

- `MinimumTransitGapBays` uses the larger of the two families’ values when bodies share a floor. A gap between installations can contain a compatible tenant. A single installation beside a slab edge needs no extra support for this gap.
- `HorizontalClearanceBays` expands each landing on both sides. The expanded landing must fit on actual slabs and must clear other installations and their landing margins, subject to the sharing exception. With a one-bay margin on each of two facing landings, two free bays are needed between the bodies. These checks are independent.
- [Placement validation](../src/VerticalDistrict.Core/Transport/TransportPlacement.cs) tests structural coverage, the family’s room permission, the installation and the landings. [Room construction](../src/VerticalDistrict.Core/Simulation/GameSession.Commands.cs) applies the reciprocal check. Widths of 1–8 and margins and gaps of 0–4 are configuration bounds. Rendered diagonal edges do not reserve floor space.
- Build the slab first, including each required landing margin. [Routing](../src/VerticalDistrict.Core/Transport/TransportSystem.cs) checks uninterrupted floor coverage between walking endpoints. An isolated slab can hold transport while its access warning remains active. Ground is 0, upper floors end at 249 and basements go to −10, subject to existing permits.

[Session migration](../src/VerticalDistrict.Core/Simulation/GameSession.Persistence.cs) keeps the original zero-gap rule for matching older saves, including subsequent edits and saves of those towers. This preserves existing adjacent installations. The new-game profile is independent.

### Controls and editing

Choose a dedicated button under **Build → Transport**. Click the lower landing for one adjacent pair. The stair is bidirectional. The chosen up or down escalator has **one directed lane** per installation pending R08. The tool stays active for another click. Escape cancels. See the [pointer and preview logic](../Scripts/TowerCanvas.Construction.cs) and [construction commands](../Scripts/Main.TransportConstruction.cs). These controls are project defaults. No original mirror gesture has been established.

Drag a new elevator vertically from either end. New local and service lifts initially serve all landings. Express lifts start with the endpoint stops. `LocalStopsAtEveryFloor` and `ExpressStopsAtEveryFloor` govern those initial choices. Existing stops can be changed independently of the shaft extent.

The [extent tool](../src/VerticalDistrict.Core/Transport/TransportResize.cs) uses endpoint handles. An extension retains the ID, cars, riders, assignments and enabled stops. Added levels initially have disabled stops. The cost uses the existing floor-cost amount per added level at each distinct shaft X. This charge buys no floor area. [Additional cars](../src/VerticalDistrict.Core/Transport/TransportBanks.cs) can share the primary shaft. Existing separate shaft coordinates are preserved. No historical car passing or gearbox geometry is inferred.

Use independent room and transport inspection or transport-only removal for overlapping items. [Persistence cases](../tests/VerticalDistrict.Persistence.Tests/PlacementPersistenceCases.cs) cover compatibility and active trips. Continuous escalator admission and dispatch tuning are outside this placement audit.
