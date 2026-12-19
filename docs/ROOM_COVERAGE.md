# Room states and animation coverage

The [construction catalogue](../Data/construction.catalog.json) defines 49 facilities. See the [retail gallery and state coverage](SHOPS.md#coverage-and-artwork) for the 32 shops, including all 31 additions. Each ID has an explicit [visual profile](../src/VerticalDistrict.Core/Simulation/RoomPresentation.cs). The [presentation resolver](../src/VerticalDistrict.Core/Simulation/GameSession.Presentation.cs) reads current operations, contracts, bookings, people, jobs and journeys. The cutaway, room hint, inspector and Manage details use the same result.

## Reading the matrix

![The office opens and two elevator trips deliver eight workers](rooms-shift.png)

The eight-second capture plays one simulation tick per frame at 16 fps so the two elevator trips are easy to follow. The game normally advances 60 ticks per second at 1×. The [comparison sheet](rooms-gallery.png) follows an office, a shop and a café through four real states each. Compare the same inhabited site [before opening](rooms-vacant.png), [at night](rooms-night.png) and [during hotel turnover](rooms-housekeeping.png).

- Every row supports **Quiet**, **Some people** and **Closed**. Quiet means no current use. Some people requires a person physically present. Additional states and their sources appear in the table.
- **Closed** uses the actual manager switch, access from the entrance, utility allocation, staffing, condition and cleanliness. Times show the extra schedule in [simulation rules](../Data/simulation.rules.json), in local game hours. “Continuous” has no nightly closure. A primary vacancy or hotel readiness state can coexist with an operating warning and a service worker.
- **Busy** uses a room-specific workload or present count. **Active** can show work without people. **Queue** indicates waiting outside without anyone inside. The service line never increases the interior count. Assigned payroll staff are separate from agents physically working on site.
- **Under construction** has no live state in this game. [BuildRoom and BuildLobby](../src/VerticalDistrict.Core/Simulation/GameSession.Commands.cs) commit finished rooms immediately. A blueprint is a proposal. There is no construction timer, crew, completion estimate or saved progress to show.
- Each row uses its own furnished pixel art or the named shared family. **Shared** identifies intentional resource reuse. No current catalogue ID uses the generic wallpaper fallback. **Tested** means the automated checks resolved the real definition and created its shared texture at the expected native size. Extra notes identify specific visual or behavior checks. Individual animation combinations without a note have no separate visual sign-off.

| ID | Catalogue category | Activity and additional states | Open hours | Vacancy source or reason unavailable | Artwork and poses | Fallback | Validation |
|---|---|---|---|---|---|---|---|
| `lobby` | Circulation | Busy from walkers and lift waits at street level | Continuous | Shared entrance | Modular glass, piers, lanterns and ground-level journeys | Shared lobby variants | Tested · Walkers at all heights |
| `office` | Workplaces | Busy from workers at the office | 08–18 | Vacant without a current lease | Desks, typing, filing, bare unit and lease board | None | Tested · Four stages and closure |
| `studio` | Homes | Busy from residents at home | Continuous | Vacant without a household lease | Bed, reading, lamp, bare unit and lease board | Shared domestic | Tested · Vacant, home and away |
| `cafe` | Food | Busy from patrons or a queue. Queue from waiting orders | 08–22 | Tower-operated café | Counter, steam, ordering, dining and cups | None | Tested · Four stages |
| `hotel-room` | Hospitality | Reserved, awaiting cleaning, cleaning or maintenance from bookings, inventory and jobs. One guest place has no busy threshold | Continuous, new bookings 14–23 | Vacant only when inventory is ready | Bed, reading, turned linen, readiness plaques and cart | Shared domestic | Tested · Overnight, checkout and service |
| `service-room` | Services | Active or busy from dispatched workers against hired capacity | Continuous | Staff depot | Service cabinets, dispatch board and routed crew | Shared machinery | Tested · Dispatch and return |
| `atrium` | Circulation | Busy from real ground-level circulation and lift waits | Continuous | Shared passage | Double-height windows, plants, seating and journeys | None | Tested |
| `shop` | Shopping | Busy from customers or a queue. Queue from waiting orders | 10–22 | Tower-operated retail | Stocked shelves, checkout, browsing and shutter | None | Tested · Four stages and paused queue |
| `cinema` | Entertainment | Busy from admitted audience members | 12–24 | Ticketed venue | Animated screening, seated audience and shutter | None | Tested · Closed in Tokyo |
| `event-hall` | Events | Busy from actual attendees | 08–24 | Ticketed venue | Stage display, lectern, seating and audience | None | Tested · Quiet in Tokyo |
| `condo` | Homes | Busy from residents at home | Continuous | For sale when available without an owner or pending buyer | Sofa, reading, bare unit and sale board | Shared domestic | Tested · Sale board, ownership and absence |
| `billboard` | Advertising | Physical service visits only. No live audience metric for busy | Continuous | Advertising contract pays the tower | Sign, frame and visiting service crew | None | Tested |
| `parking` | Parking | Busy from parked vehicles against spaces | 06–24 | Empty bays are unused capacity | Garage, sampled parked cars and drivers | None | Tested · Parked cars in Tokyo |
| `utility-room` | Utilities | Active or busy from pooled plant slots in use | Continuous | Shared infrastructure | Control cabinets, intake rotors and workload indicators | Shared machinery | Tested · Pooled load and rotors |
| `security-room` | Services | Physical service visits only. Coverage capacity provides no busy metric | Continuous | Tower service | Monitors, desk and visiting service crew | None | Tested · Furnished in Tokyo |
| `subway` | Arrivals | Busy from people walking or waiting at the concourse | 06–24 | Shared arrival point | [Three-deck local station](SUBWAY.md), trains, platform and moving crowds | None | Tested · Live batch arrivals |
| `dock` | Arrivals | Busy from people walking or waiting at the terminal | 08–20 | Shared arrival point | Waterfront, pier posts and journeys | None | Tested |
| `public-restroom` | Services | Busy from actual visits against the configured restroom limit | Continuous | Public amenity | Tiles, cubicle, basin and washing pose | None | Tested · Fixture and visits |

## Boundaries

- [RoomSprites](../Scripts/RoomSprites.cs) loads each [room sheet](ROOM_SPRITES.md) and shares its atlas regions across the tower, previews and inspectors. [DrawRoomDetails](../Scripts/TowerCanvas.RoomStates.cs) adds locks, shutters, signs and work equipment. [DrawOperatingDetails](../Scripts/TowerCanvas.RoomActivity.cs) animates occupied rooms and active equipment. [Occupant anchors](../Scripts/TowerCanvas.Occupants.cs) and [people sprites](../Scripts/TowerCanvas.People.cs) draw a bounded sample. Inspectors count the full logical population.
- The one-, two- and three-floor lobby variants share a single room ID per placement. In a tall lobby, [stairs and escalators](TRANSPORT_PLACEMENT.md#double-and-triple-lobbies) provide three walkable bays on each intermediate landing. The surrounding opening has no pedestrian anchors. The lobby stays visible around the flights. Both escalator views use red rails, clear glass and silver treads. Only lobby floors use the front-facing view. People ride up on the left and down on the right for the full height of a completed lobby run. Ordinary floors show the opposing lanes from the side on mirrored diagonals. Transport objects have their own route, car and passenger rendering outside the room catalogue.
- The utility pool supplies demand above the municipal allowance. The simulation gives no individual plant load, so an active plant represents that shared load. A driver visiting the garage or out shopping still has a parked vehicle. Four foreground spaces illustrate a sample. The simulation has no independent moving cars, trains or boats at these facilities.
- The [site rules](../Data/locations.json) still restrict subway construction to eligible underground sites and docks to a compatible Hawaii waterfront parcel. The construction menu still lists `shop` under Shops.
- The renderer does not persist animation frames or occupant slots. It derives them again on load. The existing closure command can cancel unpaid orders and start departures. Visual state never initiates those actions.

## What makes a room busy

The [profile table](../src/VerticalDistrict.Core/Simulation/RoomPresentation.cs) sets the following visual thresholds. In the band between thresholds, a room can retain **Busy** for up to 30 simulation seconds after the last observation above the entry threshold. A cold read after loading uses the entry threshold. A hard closure, reassignment or zero activity takes effect immediately.

| Family | Enter busy | Retain busy |
|---|---|---|
| Office, shop and café | 70% of visitor places | 55% |
| Shop and café line, measured separately | 2 waiting | 1 waiting |
| Service depot | 70% of hired crew dispatched | 55% |
| Cinema and event hall | 60% of seats | 45% |
| Parking and utility pool | 80% of slots | 65% |
| Lobby and atrium | 5 present | 3 present |
| Dock and subway | 3 present | 2 present |
| Homes and restrooms | All places in use when capacity exceeds one | Same |

The renderer uses shared PNG sprite sheets. Only occupied desks light up. A cinema screening needs an audience, café steam needs a serving order, and a service cart needs a worker on site. There is no separate sleep task. A resident or guest at rest uses a reading pose. The illustrated title screen and build catalogue remain decorative.

At normal detail the cutaway has eight office positions, six retail positions, two counter positions and six dining or standing positions in a café, eight cinema seats and ten hall positions. Crowds beyond the visual slots use a sample that includes the followed person. The front edge of the cutaway represents the public corridor. The shared clock freezes poses when paused. Reduced motion and distant zoom show static poses while retaining actual travel and changes in occupancy.

## Verification

`tools/verify.ps1` passed 432 cases across seven suites and the construction, title, settings, analytics, Manage, scenery and rooms scenes on Godot 4.7.2 .NET. The Windows sandbox reported an unavailable root certificate store during offline scene checks. These tests use no network services.

The room scene checks all 18 profiles and textures. It exercises paused closure with eight workers, queue separation, multilevel lobby travel, camera movement, reduced motion, save isolation and 1×, 2× and 4× speed changes. The height and width fixture contains 258 rooms across 250 above-ground levels on a 256-bay site. It checks the summit and the last buildable bay. The upper stories are newly built, so this is a geometry and culling check with a small live population.

For visual review run the desktop game with `-- --construction-smoke --rooms-smoke --room-captures`. Add `--room-motion` to record the morning sequence as 128 PNG frames. These options use test sessions and write under `artifacts/`. The shop and café comparisons use real Tokyo transit arrivals. The café hires three staff through the ordinary management command.

### Rendering cost

The [desktop benchmark](../Scripts/Main.SceneryPerformance.cs) ran before and after the change with the same Tokyo Central opening, 85 rooms and 83 people, High scenery, 1920 × 1080, GL Compatibility, an RTX 4060 Laptop GPU and VSync off. Each measurement pools two passes of 240 frames after 60 warm-up frames per pass. The clock advances one tick per frame. Memory figures average end-of-pass snapshots.

| Metric | Before | With room states |
|---|---:|---:|
| Mean frame time | 4.410 ms | 4.751 ms |
| 95th percentile | 6.286 ms | 7.104 ms |
| Frames over 16.67 ms | 0 / 480 | 0 / 480 |
| Process private memory | 477.951 MiB | 465.615 MiB |
| Working set | 407.863 MiB | 407.391 MiB |
| Video memory reported by Godot | 68.010 MiB | 57.289 MiB |

Mean frame time increased by 0.341 ms in this run. The six passes across the three scenery modes produced identical serialized outcomes within each benchmark run. These figures apply to the measured opening scene. A fully occupied 250-floor performance run remains unmeasured.
