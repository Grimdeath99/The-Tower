# Vertical District 0.4.0

Build and operate a mixed-use tower in this offline, single-player Windows game. Follow a worker from the street to their desk, see what holds up the morning rush, and change the building to shorten the next commute.

## Play

[Watch five room states](artifacts/Room-Animations.gif) · [Windows x64 game](artifacts/VerticalDistrict-Animated-Rooms-Windows-x64.zip) · [Editable animations and offline browser](artifacts/VerticalDistrict-Animated-Room-Sprites.zip)

Choose **New Game**, a city and **Sandbox · furnished tower** to see 18 of that city's designs in use. **Build → Local** offers 90 domestic designs. **Build → Worldwide** adds 240 imports at Rank 6 · Global Icon, or immediately in Sandbox. [Local and Worldwide guide](docs/WORLDWIDE_ROOMS.md) · [Build menu](docs/local-rooms-collections.png) · [Cloud Cake Café in Tokyo](docs/local-rooms-cloud-cake.png)

Press **F4** for [Tower Activity](docs/TOWER_ACTIVITY.md) to follow live visitors, room occupancy, sales, lift queues and shaft power. Select **Manage** on a shaft to edit it in F10.

Choose one of [six elevator models](docs/ELEVATOR_MANAGEMENT.md#elevator-models) under **Build → Transport** and drag vertically to build. Seats per car are fixed. Rank 3 unlocks [high-capacity elevators](docs/HIGH_CAPACITY_ELEVATORS.md). Press **F9** to choose 1–4 physical shafts, 1–8 cars per shaft and optional express stops. Every shaft includes an automatic machinery room one level above its top.

Open **Manage → Transport → [Elevator Management](docs/ELEVATOR_MANAGEMENT.md)** or press **F10**. Use **[Configure bank](docs/ELEVATOR_MANAGEMENT.md#configure-bank)** for shared stops, timing, access, service and maintenance. Under **Cars**, change [passenger stops by time](docs/ELEVATOR_MANAGEMENT.md#passenger-stops-by-time), set [daily standby schedules](docs/ELEVATOR_MANAGEMENT.md#daily-standby-schedules) and operating hours, copy settings [within a shaft](docs/ELEVATOR_MANAGEMENT.md#copy-settings-within-a-shaft) or [between shafts](docs/ELEVATOR_MANAGEMENT.md#copy-to-shafts), review floor coverage and add or remove cars.

Press **F5** in the Godot editor or choose **New Game → River Gate · Elevator rush** to [watch the morning rush in Tokyo](docs/ELEVATOR_MANAGEMENT.md#river-gate). Inspect Bay 17 to see both cars and the queue at the escalator. Select a car in the panel to edit its schedule.

Choose **Settings → Interface** or press **F6** to preview [menu scale and text size](docs/INTERFACE.md). In a tower, **Ctrl + plus** and **Ctrl + minus** resize the menus. **Ctrl + 0** restores Auto. The tower keeps its zoom and position.

Open **Settings → CPU & performance** from the title or pause menu, or press **F8** while playing. Balanced automatically scales game workers within half the logical processors, counting the main thread. The OS schedules Godot's own threads separately. Choose **Worker limit → 0 · Single core** or launch with `-- --single-core` for serial play. All modes use the same saves. See [CPU settings, scheduling and test results](docs/THREADING.md).

Press **U** and select [Operations](docs/UTILITIES.md#operations) for the six crew rooms. The [utilities guide](docs/UTILITIES.md) covers the 30 specialist rooms. Preview water pressure at a 36F hotel, trace an outage and manage backup supplies. [Implementation notes and tests](docs/UTILITY_INTEGRATION.md) explain the simulation and its data sources.

[Sky Lobbies and Skybridges](docs/SKY_TRANSFERS.md) are in **Build → Structure**. Open `Scenes/SkyTransfer.tscn` in Godot or start the extracted Windows game with `VerticalDistrict.exe -- --sky-example` to try the floor 25 interchange in separate save slots.

Extract the Windows x64 ZIP and run **VerticalDistrict.exe** from the extracted folder. Keep the PCK and runtime files beside it. Choose **New Game → Empty foundation** to build a lobby from scratch. Choose **Tokyo Central · Morning rush** to inspect a working tower. [Download the Windows x64 ZIP](artifacts/VerticalDistrict-Animated-Rooms-Windows-x64.zip) · [Player guide](docs/FEATURES.md) · [Escalators in offices and lobbies](artifacts/VerticalDistrict-Escalator-Views.gif) · [Animated steps](artifacts/VerticalDistrict-Two-Way-Escalators.gif) · [Escalator sprites and previews](artifacts/VerticalDistrict-Escalator-Sprites-Complete.zip) · [Stair sprites and previews](artifacts/VerticalDistrict-Stair-Sprites.zip) · [Company names](docs/COMPANY_NAMES.md) · [Large offices](docs/OFFICES.md) · [Office gallery](docs/offices-gallery.png) · [Decor gallery](docs/decor-gallery.png) · [Residential](docs/RESIDENTIAL.md) · [Hotel](docs/HOTEL.md) · [Restaurants & Cafés](docs/DINING.md) · [Venue gallery](docs/dining-gallery.png) · [32 shops and prices](docs/SHOPS.md) · [Las Vegas skyline](docs/BACKGROUNDS.md#las-vegas-strip) · [Animated welcome sign](docs/scenery-vegas-sign.png) · [Sign through the day](docs/scenery-vegas-sign-day.png) · [Fontainebleau across the day](docs/scenery-fontainebleau.png) · [Resort heights](docs/scenery-las-vegas-scale.png) · [Guitar Tower animation](docs/scenery-hard-rock.png) · [Sphere animation](docs/scenery-sphere.png) · [Resorts World animation](docs/scenery-resorts-world.png) · [Animated locations](docs/BACKGROUNDS.md) · [Interactive skyline gallery](artifacts/VerticalDistrict-Skylines.html) · [Manage rooms, leases and services](docs/MANAGE.md) · [Analytics and chart definitions](docs/ANALYTICS.md)

**Continue** opens the newest compatible primary save at its saved speed. **Load Game** lets you choose a tower and checkpoint by name, location or preview. To leave construction, choose **Manage → District → Return to title** and save, discard or cancel. [Title screen guide](docs/TITLE_SCREEN.md)

For a guided start, choose **New Game → Civic Center tutorial**. You begin at 06:00 with $350,000, build your first offices and compare two mornings of actual worker travel. Select **[Rankings](docs/PROGRESSION.md)** on the top bar or press **F7** to check progress through all seven ranks, permanent permits, international events and the final hotel assessment. **Manage → District → New district** offers the 13 regional locations, operating examples, empty sites, transport scenarios and sandbox play.

## Animated Subway

Choose a connected transit site and build a **24 × 3 Subway Concourse** for **1,300 people** under **Transport**. Trains run every ten minutes. Rush hour, lunch and late service bring different crowds. A single train can [fill all 1,300 places](docs/subway-full.png) when your businesses draw enough visitors. [Play the Tokyo loop](artifacts/Subway-Tokyo.gif) · [Compare ten animated cities offline](artifacts/Subway-Studio.html) · [Station artwork and animations](artifacts/Subway-Rush-Studio.zip) · [Station guide](docs/SUBWAY.md)

## Small Decor rooms

Press **O** and choose **Rooms → 1 × 1 Rooms** or **2 × 1 Rooms**. Turn a gap into a miniature garden, a reading seat or a glowing jellyfish tank. Inspect either bay to copy a room or preview its animation. [See the rooms in play](docs/decor-small-page-1.png) · [Watch the animations](artifacts/Small-Decor.gif) · [Designs and prices](docs/DECOR.md#small-rooms) · [Editable sprites](artifacts/VerticalDistrict-Animated-Room-Sprites.zip)

Open the [standalone studio](artifacts/Small-Decor-Studio.html) or extract the [studio, artwork and guide](artifacts/Small-Decor-Studio.zip) to try the one-bay gap on floor 1. **Place all 12** fills the floor with different designs. Use **Copy**, **Remove** and **Undo** to experiment without changing a tower. The game handles billing and travel. Run `node tools/export-small-decor-studio.cjs` to recreate the studio from the catalogue and PNGs.

## Modern Cinema

Choose **Build → Leisure → Shows → Cinema** at rank 3. Watch the [construction crew](artifacts/Cinema-Construction.gif) fit out the [16 × 3 auditorium](docs/leisure-cinema.png), then see [up to 230 guests watching films](artifacts/Cinema-Movie.gif). Use **Preview activity** to try [all 50 animated shorts](docs/cinema-films.png), adjust the audience or replay [closing time](artifacts/Cinema-Closing.gif). The [Cinema guide](docs/LEISURE.md#modern-cinema) covers showtimes, admissions and older towers.

[Interactive offline preview](artifacts/Cinema-Preview.html) · [Editable Cinema art](artifacts/VerticalDistrict-Balcony-Cinema-Art.zip) · [Sprite layouts and art source](docs/CINEMA_ART.md)

## Hotels

Open **Build → Hotel** to choose from 16 guest designs, 8 suites and 8 facilities alongside the original Hotel Room. Start with a Standard Double and Twin near the lobby, then add a reachable cleaner and reception. **Analytics → Hotel → Reservations** opens the seven-night calendar. Select a party, set stay dates, check a route or move an unpaid reservation. The hotel report tracks occupancy, nightly earnings and arrival delays.

[Hotel guide](docs/HOTEL.md) · [IDs and prices](docs/HOTEL_CATALOGUE.md) · [Service capacities](docs/HOTEL_SERVICES.md) · [Room gallery](docs/hotel-gallery.png) · [Calendar](docs/hotel-calendar.png) · [Implementation and checks](docs/HOTEL_IMPLEMENTATION.md)

## Room pricing

Open **Manage → Pricing** to set daily rents, condo sale prices and nightly hotel rates. Search by occupant or status, then apply one exact amount to a single unit or every matching design in this tower. [Pricing guide](docs/PRICING.md) · [Hotel example](docs/pricing-hotel.png) · [Apartment example](docs/pricing-residential.png)

### Office renewal offers

Open **Manage → Tenants & rooms → Tenants → Renewal offers**. Enter the daily price for the whole suite, then apply it to one office or every matching office in this tower. [How renewals work](docs/OFFICES.md#rent-and-renewals) · [See the editor](docs/renewal-offers.png)

## Edit room sprites

[Ten Engineering Firm layouts](docs/office-variants.png) · [Multi-storey offices](docs/office-interiors.png) · [Browse the sprites](artifacts/AnimatedRoomSpriteBrowser.html)

In **Build → Offices**, 23 office types now have ten interiors each. The glass panels match across the tower. Hover over a card to compare layouts, then move the placement preview one office width to see the next layout. [How office layouts work](docs/OFFICES.md#choosing-an-office-layout)

[Five Broadcast Offices](docs/broadcast-offices.png) · [In-game view](docs/broadcast-tower.png)

In **Build → Offices → Duplex**, choose **Broadcast Office**. Move the preview ten bays to see the next studio. Each two-storey office has glass panels, live production monitors and a camera facing its own set.

[See all 20 Standard Offices](docs/standard-offices.png) · [Open the PNG sheet](Assets/Rooms/Classic/office.png)

Each Standard Office has six modern window panels. Move the placement preview five bays to see the next layout. The desks, chairs, plants and equipment change with the layout. The office keeps the same look when you reload a save.

[Download the editable PNGs and offline browser](artifacts/VerticalDistrict-Animated-Room-Sprites.zip) · [Editing guide](docs/ROOM_SPRITES.md) · [Room states](docs/sprite-tower.png)

All 736 room designs have [individual animation sheets](Assets/Rooms/Motion) for **Some people**, **Busy**, **Closed** and **Construction**. The 233 designs that support vacancy also have a **Vacant** loop. The tower and inspector draw the people who actually arrived over the moving interiors. Open **Assets/Rooms/index.html** in the extracted companion pack to compare states or isolate a layer. Windows players can replace an individual PNG beside the game without rebuilding.

In the project, open the [local sprite browser](artifacts/AnimatedRoomSpriteBrowser.html) to preview the source PNGs. Run `tools/export-room-sprites.ps1` to rebuild the browser and the companion ZIP.

To reproduce the [animation preview](artifacts/Room-Animations.gif), run the Godot project in graphical mode with `-- --construction-smoke --room-motion-capture`, then run `node tools/export-room-animation.cjs`. The capture holds the occupants in place for three seconds so you can see what moves in the room itself.

## Follow a working day

[Watch the morning shift](docs/rooms-shift.png) · [Compare room states](docs/rooms-gallery.png) · [Room activity, coverage and verification](docs/ROOM_COVERAGE.md)

Vacant offices and homes display a lease or sale board. Furnished rooms stay assigned while their occupants are away. Hover or inspect a room to see who is inside, who is waiting outside and why a facility is closed. **Reduced motion** keeps these cues and freezes decorative loops.

Choose **New Game → Inhabited tower · Tokyo** for the mixed-use sandbox at 07:55. Watch eight workers board a four-seat car at 08:00, inspect the café during lunch and follow a household home after 18:00. **Manage → District → People and journeys** shows live travel and spending. **Manage → District → District management → Activity diagnostics** explains demand and blocked journeys. [Simulation guide, tests and file list](docs/INHABITED_TOWER.md)

## At the controls

All locations offer **256 buildable bays**. Pan with the middle mouse button or zoom out with the wheel to see the numbered bay ruler. Old towers keep their original position and gain 224 vacant bays on the right. [Build past bay 32](docs/WIDE_SITES.md)

- **Lobby** comes first. On an empty foundation, press **L**, choose **1 Floor**, **2 Floors** or **3 Floors**, and drag along **G**. Extend using the same height. A lobby unlocks upper floors and basements. [Lobby guide and verification](docs/LOBBY_CONSTRUCTION.md)
- **Floor** is available under **Build → Rooms** or with **F**. Drag across a supported level in either direction and release to buy just the new bays. A click buys one bay. **Escape** cancels a held drag. [Floor construction and test notes](docs/FLOOR_CONSTRUCTION.md)
- **Escalators** carry people both ways. Click the lower left bay to place a **3 × 1** pair for $7,000. [Ordinary floors](docs/escalator-side.png) show the red rails and silver steps from the side. In lobbies you see the pair head-on, with the left lane going up and the right going down. On G the run fits a [Gallery Lobby](docs/escalator-lobby-2.png) or [Grand Lobby](docs/escalator-lobby-3.png) once the floor above is in place. [Placement and prices](docs/LOBBY_CONSTRUCTION.md#escalators-in-a-tall-lobby)
- **Build → Transport** lets you [run elevators, stairs and escalators through any room](docs/FEATURES.md#transport-through-any-room). Drag vertically for an elevator or click the lower landing for stairs or escalators. From G, [three-bay stairs](docs/LOBBY_CONSTRUCTION.md#stairs-in-a-tall-lobby) fit a [two-floor Gallery](docs/stairs-lobby-2.png) or [three-floor Grand Lobby](docs/stairs-lobby-3.png) in one click once you add the floor above. New extensions start with their additional stops disabled. [Controls and test scene](docs/TRANSPORT_PLACEMENT.md)
- **Build → [Decor](docs/DECOR.md)** or **O** opens 42 public rooms and 48 individual pieces. Place a garden by the offices or install a bench inside a lobby. Choose **Inspect** to move a piece or select the finish underneath it. [Rooms](docs/decor-rooms.png) · [Pieces](docs/decor-pieces.png)
- **Build → [Restaurants & Cafés](docs/DINING.md)** or **N** opens 20 restaurants and 12 cafés. Look just below **Shops** in the [Build menu](docs/dining-home.png).
- **Build → Transport → [Subway Concourse](docs/SUBWAY.md)** places one 24 × 3 station for 1,300 people on a connected plot at Rank 4. Click the bottom-left bay on B3 or deeper. Compare [all ten cities](docs/subway-gallery.png) or [follow Tokyo through rush hour](docs/subway-tokyo.png).
- **Build → [Services](docs/SERVICES.md)** or **G** opens Healthcare, Education and Convenience. Press **U** and choose [**Utilities → Operations**](docs/UTILITIES.md#operations) to build the six crew facilities. Monitor demand and dispatch in **Analytics → Services**. [Room gallery](docs/services-gallery.png)
- **View → [Utilities](docs/UTILITIES.md#read-the-service-map)** shows Power, Water, Climate, Telecom, Waste and Maintenance on the tower. Choose a system, then click a status count to visit matching rooms.
- **Build → [Leisure](docs/LEISURE.md)** or **B** opens [24 ticketed venues](docs/leisure-gallery.png) in Fitness, Games, Shows and Attractions. Classic keeps the Screening Room and Event Hall.
- **Shops** offers 32 stores in seven groups. Search by merchandise or sort by rank, size and cost. **Residential** or **H** opens [16 rentals and 17 condominiums](docs/RESIDENTIAL.md), including five two-storey homes. [Compare the cutaways](docs/residential-gallery.png). **Hotel** or **J** opens the guest room card and a shortcut to housekeeping. **Blueprint** lets you price a plan and undo placements before buying.
- **Inspect** an office to see occupancy, agreed rent, tenant satisfaction, maintenance and operating status. Switch tabs for its tenants, transactions and room details. **Alerts** opens the current complaints.
- **Manage** brings together staffing, demand, finances, permits and saves. Offices and homes have leases, shops and cafés earn sales, and hotels need clean rooms for their next guests.
- **Find and follow** an existing room or tenant with the footer search. Click a result or press **Enter** for the first match. In the cutaway, click a moving passenger to inspect their journey. Elevator capacity, stops, transfers and repairs affect that journey.
- **Demolish** with the hammer or **X**. Click an elevator bank, stair flight or escalator to review removal. Shift-click selects a room behind transport. [Demolition guide](docs/DEMOLITION.md)
- **Maintain elevator** appears when you inspect a shaft. Elevator service takes priority over room work. The inspector shows condition, crew assignment and access. [Elevator maintenance](docs/DEMOLITION.md#maintain-an-elevator)
- **Navigate** with the arrow keys or middle drag. Zoom with the wheel or **+ / −**, use **Home** to return to the street, and preview fullscreen with **F11** and choose **Keep**. Pause with **Space** and choose 1×, 2× or 4× in the footer.

The original pixel artwork includes all 13 animated skylines, furnished cutaways and illustrated patrons. Moving passenger sprites represent the simulated people you can select. The interface uses the built-in Godot sans serif. The project also includes **Jersey 10** by the Soft Type Project Authors and **Pixelify Sans** by the Pixelify Sans Project Authors under the SIL Open Font License 1.1. The Windows package includes `Jersey10-OFL.txt` and `PixelifySans-OFL.txt` in its `Guide` folder. [Source font files and licenses](Assets/Type)

The original specification describes 87 facilities, upgrades and structural elements. The coverage guide maps those entries to the current game and identifies the remaining systems and assets. [GDD coverage](docs/GDD_COVERAGE.md) · [Original v0.8 design document](docs/Vertical_District_GDD_v0.8.md)

## Build from source

Open `project.godot` with Godot **4.7.2 stable .NET** and .NET SDK **10.0.301** installed. Build the C# project and press **F5**. From the repository root in PowerShell, run the verifier and Windows exporter with the following commands.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\verify.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\export-windows.ps1
```

The export uses matching local Godot .NET templates. [Export instructions](docs/EXPORT.md)

<details>
<summary>Earlier engineering milestones, benchmarks and acceptance notes</summary>

Evidence and package sizes below describe the earlier transport-placement build. The current player guide and GDD coverage are linked above.

## Run and verify

Use Godot **4.7.2 stable .NET** and .NET SDK **10.0.301**. Projects target net8.0. From the repository root in PowerShell:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\verify.ps1
```

The script locates the matching installed engine, generates an ignored local NuGet feed configuration, builds the solution, runs seven test suites and checks gameplay headlessly, including a live save and reload at the default CPU limit and in single-core mode. It installs no software. To supply an engine path explicitly:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\verify.ps1 -GodotPath 'I:\Program Files\Godot\Godot_v4.7.2-stable_mono_win64.exe'
& 'I:\Program Files\Godot\Godot_v4.7.2-stable_mono_win64.exe' --path . --editor
```

Substitute your matching .NET engine path. Open the existing `project.godot` and press **F5**. Individual checks, after setup:

```powershell
dotnet build VerticalDistrict.sln
dotnet run --project tests/VerticalDistrict.Core.Tests -c Release
dotnet run --project tests/VerticalDistrict.Transport.Tests -c Release
dotnet run --project tests/VerticalDistrict.Persistence.Tests -c Release
dotnet run --project tests/VerticalDistrict.Geography.Tests -c Release
dotnet run --project tests/VerticalDistrict.Simulation.Tests -c Release
dotnet run --project tests/VerticalDistrict.Finance.Tests -c Release
dotnet run --project tests/VerticalDistrict.Management.Tests -c Release
dotnet run --project tools/VerticalDistrict.Benchmarks -c Release
```

All test runners are dependency-free executables and return nonzero on failure. The [full verifier](artifacts/placement-verification.log) passed **301 cases plus Godot**, with zero build warnings/errors: 23 construction, 54 transport, 80 persistence, 22 geography, 33 simulation, 18 finance and 71 management. Real viewport acceptance covers the [placement cases A–L](docs/TRANSPORT_PLACEMENT.md), including moving-rider extension and exact saved continuation. The preceding [281-case activity run](artifacts/transport-reference-verification.log) and [260-case baseline](artifacts/reference-transport-baseline.log) retain their source states.

The [previous activity scale measurements](docs/TRANSPORT_ACCESS.md) cover 20/100/250 floors with separate public and duty routes, 25 rooms and 96 scheduled office workers. Six saved-hour continuations matched; the 250-floor workload recorded two abandoned journeys. Those measurements have not been repeated for the placement code. The earlier [bank/transfer measurements](docs/ADVANCED_TRANSPORT.md#verification-and-scale) and [PERFORMANCE.md](docs/PERFORMANCE.md) retain their original workloads. The old [111-case source-copy verification](artifacts/clean-source-summary.txt) is not current fresh-machine/Git-checkout certification. None establishes rendered FPS.

Keep the [Windows executable](artifacts/windows/VerticalDistrict.exe), PCK, runtime data and Guide folder together. The [export workflow](docs/EXPORT.md) rebuilds the package and runs the standalone scene checks, including [Hotel](docs/HOTEL.md) construction and a saved stay.

The [career guide](docs/PROGRESSION.md) describes the seven ranks. The standalone progression suite checks daily qualification at all 13 standard locations and a live first promotion with save and reload.

```powershell
dotnet run --project tests/VerticalDistrict.Progression.Tests -c Release
```

## Play

Choose **New district → Two-bank transfer scenario → Start transfer scenario** for the normal-budget 20-floor fixture. Twenty-four workers use two lower-bank cars, walk across floor 9 and join the upper-bank queue for offices on floor 19. Select a person to inspect their purpose and remaining route, or select a car/shaft to configure its bank. This preset starts with public elevators: duty work needs stairs or a separate service network. Select **Service duties only** to restrict a bank to duty journeys; public and commuting passengers then need their own permitted route. The [activity handoff](docs/TRANSPORT_ACCESS.md) explains access permissions; the [construction handoff](docs/TRANSPORT_PLACEMENT.md) explains compact car addition and compatibility with saved separate-column layouts.

The [business slices](docs/RETAIL_OPERATIONS.md) now include completed shop purchases, café menus, durable condominium ownership, returning households, safe buyback, and a facility guide with categories and site filters. The [content catalogue](docs/CONTENT_CATALOGUE.md) separates working models from unfinished cinema, event, advertising and infrastructure workflows. Full catalogue completion remains open.

The [Electronics Store](docs/SHOPS.md#electronics-store) in **Build → Shops** has [20 showroom designs](docs/electronics-stores.png), a 12 × 1 footprint and space for 30 shoppers.

The [Convenience Store](docs/SHOPS.md#convenience-store) in **Build → Shops** fits 18 customers in eight bays on one floor. Move the preview to see [20 different storefronts](docs/convenience-stores.png).

Inspect the café or Convenience Store to preview its offerings, then use **Apply offering & default price**. Accepted customers keep their original product, price and service duration. Purchases charge once when actual service completes; closing cancels unpaid work while customers return physically. The inspector separates retained recent purchase counts from lifetime operating finances. Comparable shops share finite customer demand; café lunch demand changes from 11:00 to 14:00. These are original provisional offerings, with no inventory simulation.

The [management loop](docs/MANAGEMENT_LOOP.md) extends the existing [finances and recurring billing](docs/FINANCES.md). Choose **New district → Start with an operating example** for the compact four-floor tower, or **Start with a 20-floor operating example** for the same facility mix spread through a taller tower. Both pay normal construction costs and use actual movement, business activity and service staff. The final game still supports 250 above-ground floors.

Open **Finances** for operating result, capital spending, net cash flow, category breakdowns, transactions and closing balances. Filter by billing day or facility. **Upcoming bills** separates upkeep from wages; full daily allocations are captured at midnight, including the partial first day. Saved outstanding bills retain their amounts after later staffing or price changes. Select a facility and choose **View facility transactions** for its history.

Open **Manage** for staff and service tasks, demand/satisfaction contributors and next-rank progress. Hire or dismiss at a service depot; dispatched staff must physically return before dismissal. Room controls distinguish contracted members from people inside, show fixed agreed rent and renewal, and expose actual booking/order state and complaints. Cafe purchases charge only after service; hotel checkout creates dirty inventory that requires routed work. See the [documented provisional policies and acceptance steps](docs/MANAGEMENT_LOOP.md).

For the [inspectable office commute](docs/OFFICE_COMMUTE.md), choose **New district → Office commute** and keep **3 offices**. Twenty-four workers arrive at 08:00, share one 12-seat local elevator, occupy their offices and begin their return at 18:00. There are no stairs in this preset.

Use **People** to filter by ID, role or journey state, select riders or off-screen workers, and **Locate selected person**. Clicking a person, elevator car or shaft opens its live inspector. A selected bank shows hall calls, onboard IDs and requested stops; **Configure selected bank** opens the existing controls for that bank. Pause to examine queues without changing them. Inspection and camera movement do not advance the simulation.

Start from the operating example or choose **New district** for a city, fictional site, and normal/sandbox settings. Normal games begin with $2,500,000 at rank 1. Sandbox grants full permits and $25,000,000 while retaining geographic restrictions. Both track earned titles from Local.

Build a ground lobby and add supported floor slabs. Choose a tool under **Build → Transport**. Click the leftmost bay at the lower landing for stairs or escalators. The stair preview shows the full height and price. Press and drag vertically for an elevator. **Edit shaft extent** changes an existing installation through its endpoint handles. New landing opportunities start disabled; existing stops and riders are retained. **Inspect room**, **Inspect transport** and **Remove transport** distinguish legally overlapping objects. See the [construction controls and acceptance](docs/TRANSPORT_PLACEMENT.md) for the provisional geometry and current limits.

An upper-floor office earns rent after workers actually arrive. A staffed cafe serves customers; a hotel reserves guests and cannot reassign dirty rooms until a worker from a service depot reaches and cleans them. Use **Transport** to configure banks, selected stops, service access, capacity and timing, or to pause/restore service. Select a room and open its operating controls to change prices, staffing and opening status. **Reports** shows daily results, traffic metrics, notices and next-rank requirements.

| Action | Control |
| --- | --- |
| Build / select / demolish | Left click with the active tool |
| Stairs / two-way escalator | Click the lower left bay. On G, stairs and escalators can span the whole lobby. |
| New elevator / extent edit | Vertical drag; Edit shaft extent uses existing top/bottom handles |
| Select overlapping objects | Inspect room / Inspect transport / Remove transport |
| Rooms / Residential / Hotel | R / H / J |
| Floor / inspect / demolish tool | F / V / X |
| Cancel tool | Escape or right click |
| Pause / resume | Space |
| Simulation speed | Pause / 1x / 2x / 4x buttons |
| Save game / Load game | Ctrl+S / Ctrl+O (Cmd on macOS) |
| Quick save / Search saves | F5 / Ctrl+F (Cmd+F on macOS) |
| Settings → CPU & performance | F8 |
| Pan | Middle-button drag or arrow keys |
| Zoom | Mouse wheel or - / + buttons |
| Ground / floor navigation | Home / Page Up / Page Down |
| Find facilities | Search stable ID/name/category/model; category/unlock filters; Facility guide |
| Manage district | Manage / Finances / Transport / Reports / Menu buttons |
| Inspect people, including riders | People, then select a row or use its filter |
| Inspect elevator | Click car/shaft, then Configure selected bank |

At 1x, one real second advances one game minute. Overloaded frames retain simulation work and display effective speed/backlog. Room salvage returns half of construction spending. Slabs have no salvage. Confirm occupied removals to let people leave safely. Sold homes require repurchase and departure first.

Ground is floor 0. Above-ground floors are 0–249 and basements are -1–-10. Rank 5 unlocks the full above-ground cap. Subway construction requires both verified eligible infrastructure and a connected fictional site. Docks are optional and require a Hawaii waterfront site and normally rank 4. These restrictions remain in sandbox. Source evidence and Abu Dhabi's unresolved subway status are documented in [LOCATION_SOURCES.md](docs/LOCATION_SOURCES.md).

## Saves and settings

On the title screen, choose **Settings**. In a tower, click the top-right gear or press **P** to open the pause menu, then choose **Settings**. **Apply** commits all categories and **Cancel** discards later edits. Changes to window geometry require confirmation within 15 seconds. The [Settings guide](docs/SETTINGS.md) covers the four audio levels, keyboard shortcuts, camera, accessibility controls and autosave rotation.

Choose **Save game → New save** for every checkpoint you want to keep. Names may repeat. The browser shows a short file ID and a preview drawn from the saved tower layout. **Overwrite** requires confirmation and keeps the previous version. **Recover previous** opens it paused and offers **New save** to keep a separate copy.

Each tower has one quick save and, by default, three autosaves rotating every five minutes of active play. Select **Independent tower** before loading to start a separate history. See the [save guide](docs/FEATURES.md#controls-and-saves) for renaming, deletion and portable copies.

Preferences use `user://settings.cfg`. Checkpoints and backups live in `user://vd_saves/`. The first scan copies supported older saves from `user://saves/` into new manual slots and leaves the originals untouched.

## Desktop acceptance checklist

1. Launch and verify menus, readable cutaway/HUD, and city/site notes. Start a normal example and observe workers reaching offices and later leaving.
2. Try valid construction and rejected overlaps, bounds, missing support, unaffordable purchases and geographic gates. Rejections must preserve cash and state.
3. Inspect prices/staffing/open state. Close a business, wait for departure, and confirm no new sales. Check dirty hotel inventory and routed housekeeping.
4. Change stops on a stopped empty elevator, pause/restore service, and inspect real queues, passengers and warnings. Click panels while a building tool is active to check input isolation.
5. Pause, save during travel, reload, resume, and compare continued operation. Exercise backup/autosave choices and a corrupt-save rejection without replacing the live district.
6. Exercise overlays, text sizing, volume, camera and keyboard controls. Review daily financial reports and the explanation of unmet rank requirements.

These are broader acceptance steps, not a statement that every combination passed. Thirty current captures were reviewed, including [complete stair placement](artifacts/placement-stairs-preview.png), [occupied elevator extension](artifacts/placement-extension-built.png), [disconnected construction](artifacts/placement-disconnected.png), [denied duty access](artifacts/transport-access-blocked.png), [service controls](artifacts/transport-access-service.png), management, ownership and retail views. Reproduce all thirty with `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\review-management.ps1`; actual input, paused snapshot purity and panel isolation pass. For just the twelve construction views use `tools/review-transport-placement.ps1`. Historical finance/general captures retain their earlier scope. Full manual/accessibility acceptance, fresh-machine reproduction and rendered FPS remain open.

Architecture: `src/VerticalDistrict.Core` owns authoritative state; `Scripts` and `Scenes` provide the Godot adapter; `Data` contains original provisional definitions. See [feature matrix](docs/FEATURE_MATRIX.md), [decisions](docs/DECISIONS.md), [known issues](docs/KNOWN_ISSUES.md), and [next steps](docs/NEXT_STEPS.md).

</details>
