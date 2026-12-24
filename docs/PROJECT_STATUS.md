# Vertical District project status

## 2026-12-24 · Tower prestige

[Career guide and controls](PROGRESSION.md) · F7 opens the objective, international programs, hotel coverage, history and rewards. The C# simulation evaluates every connected wing together at midnight. Rank, permits, evidence and assessment retries persist through saves. The guided Civic Center starts with $350,000 to support eight offices. Existing saves retain their balances.

The progression suite checks the standard thresholds across 13 locations and compares the first promotion across serial play, a reload and a four-worker replay. The optional 32-office Tokyo run reached District on day six. The hotel assessment fixture combines a live hotel and prepared 14-day evidence. A full seven-rank campaign in every location remains unverified.

## 2026-12-18 · Sky Lobbies and Skybridges

[Windows x64 ZIP](../artifacts/VerticalDistrict-Sky-Transfers-Windows-x64.zip) · [Guide](SKY_TRANSFERS.md) · [Traffic view](sky-traffic.png)

Build a hall one to three storeys high and drag from one landing to another to connect separate wings. The player can resize an end, close a route, inspect traffic or remove a crossing after pedestrians finish. [Elevators, stairs and two-way escalators](sky-transport.png) can share the footprint of an elevated hall. The SkyTransfer scene uses its own save folder.

## 2026-12-18 · Two-way escalators

[Windows x64 ZIP](../artifacts/VerticalDistrict-Two-Way-Escalators-Windows-x64.zip) · [Animation](../artifacts/VerticalDistrict-Escalator-Views.gif) · [Editable sprites](../artifacts/VerticalDistrict-Escalator-Sprites-Complete.zip) · [Guide](LOBBY_CONSTRUCTION.md#escalators-in-a-tall-lobby) · [Gallery](escalator-lobby-2.png) · [Grand](escalator-lobby-3.png)

Every escalator carries people both ways in a single installation. Only lobby floors show the front-facing pair, with the left lane going up and the right going down. [Regular floors](escalator-side.png) show diagonal runs that alternate slope. Both views share silver treads, glass sides, red handrails and illuminated arrows. Existing escalators retain their footprint and riders.

## 2026-12-18 · Open lobby stairs

[Windows x64 ZIP](../artifacts/VerticalDistrict-Lobby-Stairs-Windows-x64.zip) · [Placement and prices](LOBBY_CONSTRUCTION.md#stairs-in-a-tall-lobby) · [Gallery](stairs-lobby-2.png) · [Grand](stairs-lobby-3.png)

Modern three-bay stairs use separate transparent sprites for one, two and three floors. With a floor above a tall lobby, one click on G buys the whole staircase. Each flight can be inspected and repaired independently. Existing narrow stairs keep their footprint.

## 2026-12-18 · Pause menu

[Windows x64 ZIP](../artifacts/VerticalDistrict-Pause-Menu-Windows-x64.zip) · [Pause menu](pause-menu.png) · [Manage](manage-rooms.png)

The top-right gear opens the pause menu from Build or Manage. Choose **Settings** there or on the title screen. **Resume** restores the previous game speed and keeps your Manage selection and search.

## 2026-12-17 · Subway rush hours

[Windows x64 ZIP](../artifacts/VerticalDistrict-Subway-Rush-Windows-x64.zip) · [Guide](SUBWAY.md) · [In Godot](subway-game.png) · [Ten animated stations](../artifacts/Subway-Studio.html) · [Tokyo](../artifacts/Subway-Tokyo.gif)

All ten subway locations use new PNG artwork. Each station holds 1,300 people. The 24 × 3 stations share a three-level plan with local signs, interiors, safety equipment, platform displays and six-car trains. The game clock drives the doors, gate lights, departures and commuters. Service runs from 06:00 to midnight, with two commuter peaks and a lunch surge. The inspector shows the number still in the station and how many entered on the last train. The simulation tests cover [1,300 simultaneous arrivals](subway-full.png), individual routes, wallets and orders, destination limits and save recovery.

For the comparison viewer, run the game with the user flags `--construction-smoke --subway-smoke --subway-capture --subway-film` using a graphical display, then run `node tools/export-subway-studio.cjs`. The [capture tool](../Scripts/Main.SubwayGallery.cs) records 100 frames per city from the same layers as the game. The [viewer generator](../tools/export-subway-studio.cjs) packages the frames for offline use.

## 2026-12-17 · Small Decor rooms

[Windows x64 ZIP](../artifacts/VerticalDistrict-Small-Decor-Windows-x64.zip) · [Player guide](DECOR.md#small-rooms) · [Gallery](decor-small-gallery.png) · [Studio](../artifacts/Small-Decor-Studio.html) · [Studio and artwork ZIP](../artifacts/Small-Decor-Studio.zip) · [Animations](../artifacts/Small-Decor.gif)

Decor now offers 42 rooms and 48 pieces. Twelve new one-bay rooms and six two-bay rooms use the tower’s existing construction, visitor reservations, billing and save systems. Their two-minute installation, activity previews, closures and live visits use PNG frames. Tests cover gaps, boundary placement, independent removal, occupancy, copying, undo and older saves.

The brief referenced a companion studio and sprite directory that were absent from the supplied files. The project includes original artwork in the room registry and a separate offline, single-floor studio. The studio supports experimenting with layouts and browsing artwork. Visitor routing, game saves, construction and payments run in Godot.

### Files changed for small rooms

| Area | Files and changes |
|---|---|
| Room catalogue | [DecorCatalog.cs](../src/VerticalDistrict.Core/DecorCatalog.cs), [ContentCatalog.cs](../src/VerticalDistrict.Core/ContentCatalog.cs) and [construction.catalog.json](../Data/construction.catalog.json) register the new IDs, capacities, costs and ranks. |
| Simulation and saves | [GameSession.DecorVisits.cs](../src/VerticalDistrict.Core/Simulation/GameSession.DecorVisits.cs), [GameSession.DecorPersistence.cs](../src/VerticalDistrict.Core/Simulation/GameSession.DecorPersistence.cs) and [catalogue migration](../src/VerticalDistrict.Core/Simulation/GameSession.CatalogueMigration.cs) connect fitting and visits to the purchase ledger and preserve existing rooms. |
| Player controls | [Main.Decor.cs](../Scripts/Main.Decor.cs), [Main.SmallDecorPreview.cs](../Scripts/Main.SmallDecorPreview.cs) and [Main.PropertyPanel.cs](../Scripts/Main.PropertyPanel.cs) handle paging, copying and animation controls. |
| Artwork | [Decor sheets](../Assets/Rooms/Decor), [frame index](../Assets/Rooms/frames.json), [DecorArt.cs](../Scripts/DecorArt.cs) and [TowerCanvas.Decor.cs](../Scripts/TowerCanvas.Decor.cs) provide 18 interiors, shared worksites and a visitor sheet. |
| Checks and packaging | [Placement tests](../tests/VerticalDistrict.Core.Tests/SmallDecorTests.cs), [visitor tests](../tests/VerticalDistrict.Management.Tests/SmallDecorCases.cs), [scene checks](../Scripts/Main.DecorTests.cs), [verification](../tools/verify.ps1), [Windows export](../tools/export-windows.ps1), [sprite pack](../tools/export-room-sprites.ps1) and [studio generator](../tools/export-small-decor-studio.cjs) cover the feature and its deliverables. |

## 2026-12-17 · Cinema construction and screenings

[Windows x64 ZIP](../artifacts/VerticalDistrict-Balcony-Cinema-Windows-x64.zip) · [Playing in Godot](leisure-cinema.png) · [Artwork and editing](CINEMA_ART.md) · [Venue guide](LEISURE.md#modern-cinema)

The new 16 × 3 Cinema seats 230 across the stalls and balcony. Its 48-frame construction sequence follows the saved installation deadline. Guests sit in their ticketed places and react to the film in groups. The projector cycles through 50 original animated shorts. The inspector lets you try each film with any audience size and replay construction or closing. Existing compact Cinemas keep their footprints and original projection. The Classic Screening Room is unchanged.

## 2026-12-17 · Hotel expansion

[Windows x64 ZIP](../artifacts/VerticalDistrict-Hotel-Expansion-Windows-x64.zip) · [Player guide](HOTEL.md) · [Catalogue](HOTEL_CATALOGUE.md) · [Rooms](hotel-gallery.png) · [Report](hotel-performance.png) · [Implementation and checks](HOTEL_IMPLEMENTATION.md)

The 32 hotel proposals add 30 definitions and keep the existing Double and Twin. Together with the original Hotel Room there are 25 bookable designs and eight hotel facilities. Use the calendar to hold nights for parties of up to six, then watch guests arrive, check in, leave for meals and check out. Housekeeping and shared cleaning teams prepare the next stay. The hotel report separates room earnings from extra services and advance payments.

## 2026-12-17 · Room pricing

[Windows x64 ZIP](../artifacts/VerticalDistrict-Room-Pricing-Windows-x64.zip) · [Pricing guide](PRICING.md) · [Hotel](pricing-hotel.png) · [Apartments](pricing-residential.png) · [Condos](pricing-condo.png)

Manage → Pricing covers 25 office designs, 33 residential designs and 3 guest room types. The editor previews the simulation’s own decisions, counts hidden matches and protects signed terms. Standard Double and Standard Twin each start at $200 a night and share the original hotel sprites. The existing Hotel Room remains $380 a night.

## 2026-12-17 · Office renewal offers

[Windows x64 ZIP](../artifacts/VerticalDistrict-Office-Renewals-Windows-x64.zip) · [Offer editor](renewal-offers.png) · [Player guide](OFFICES.md#rent-and-renewals)

All 25 office types share one editor. It previews the same decision the simulation makes, preserves signed income, and applies an exact daily amount to a single office or every matching suite in this tower. The host save already stores separate signed and asking amounts in cents. Loading an office operation with only an `askingPercent` tier converts 80, 100 or 120 to the original rounded daily amount once.

## 2026-12-17 · Modern office interiors

[Windows x64 ZIP](../artifacts/VerticalDistrict-Glass-Offices-Windows-x64.zip) · [Ten layouts](office-variants.png) · [Multi-storey interiors](office-interiors.png) · [Editable sprites](../artifacts/VerticalDistrict-Room-Sprites.zip)

All 23 remaining office types have ten layouts each. Their glass panels match the Standard and Broadcast offices, which keep their existing artwork. The [office guide](OFFICES.md#choosing-an-office-layout) explains how to preview a layout and find it again after reloading. The updated sprite pack contains 593 PNG sheets. Custom sheets for the 23 redesigned offices need the new frame positions and dimensions.

## 2026-12-17 · Broadcast Office

[Windows x64 ZIP](../artifacts/VerticalDistrict-Broadcast-Offices-Windows-x64.zip) · [Five studio designs](broadcast-offices.png) · [In-game view](broadcast-tower.png)

Broadcast Offices use two floors of modern glass panels. Their camera sets and control rooms vary by location within the tower. The preview, occupied interior, and vacant suite share the same windows. [Edit the two sprite sheets](ROOM_SPRITES.md#broadcast-office).

## 2026-12-17 · Standard Office

[Windows x64 ZIP](../artifacts/VerticalDistrict-Standard-Offices-Windows-x64.zip) · [20 variations](standard-offices.png) · [Sprite sheet](../Assets/Rooms/Classic/office.png)

Standard Offices use matching glass panels with five furnishing sets and four desk arrangements. Floor and bay determine the layout for both construction and saved offices. Vacant offices retain the window treatment of the furnished room.

## 2026-12-17 · Editable room sprites

[Windows x64 ZIP](../artifacts/VerticalDistrict-Room-Sprites-Windows-x64.zip) · [Sprite pack and browser](../artifacts/VerticalDistrict-Room-Sprites.zip) · [Artist guide](ROOM_SPRITES.md)

Room interiors, props, variable lobby sections and local subway layers use 437 lossless PNG sheets. Named frames share cells when their artwork is identical. The player can replace a sheet beside the Windows executable. The clock, service jobs, routes and occupant positions continue to drive the scene.

## 2026-12-17 · Transport through any room

[Windows x64 ZIP](../artifacts/VerticalDistrict-All-Rooms-Transport-Windows-x64.zip) · [Player guide](FEATURES.md#transport-through-any-room) · [Mixed-use tower](all-rooms-game.png)

Every room type now accepts elevator shafts, stairs, escalators and landings. Both construction orders use the same transport rules. The catalogue test covers 206 room definitions across four transport families. The mixed-use Godot scene also checks selection and replacing a flight without changing the rooms around it.

## 2026-12-16 · Transport through multi-storey rooms

[Windows x64 ZIP](../artifacts/VerticalDistrict-Transport-Windows-x64.zip) · [Player guide](FEATURES.md#transport-through-multi-storey-rooms) · [Five-floor headquarters](passage-game.png)

Elevators, stairs and escalators can serve each occupied level. Construction, previews and loading use the same clearance rule. A suite keeps one lease, offices retain two-way access requirements on each floor and open lobby voids remain pass-through space for shafts.

## 2026-12-16 · Office company names

The [company picker](COMPANY_NAMES.md) supports the small office and all 24 larger designs. The saved directory tracks the first signing, renewals, transfers and previous employers. The six suggestions use a separate naming stream. The player can set a different location for new employers and rename an existing company without changing its contract. [View the picker](company-names.png) or [see a renamed office](company-inspector.png).

## 2026-12-16 · Large offices

[Build → Offices](OFFICES.md) adds six large offices, six duplexes, six corporate suites and six headquarters. A single lease covers up to 120 bay-level cells and 190 employees. Three rent offers, daily shifts, shared service requests, transfers and renovations use the simulation clock and ledger. [Browse the 24 animated designs](offices-gallery.png) or review [today’s arrivals and delays](offices-report.png). The original small office retains its existing rates, schedules and saves.

## 2026-12-16 · Las Vegas welcome sign

[Windows x64 ZIP](../artifacts/VerticalDistrict-Vegas-Sign-Windows-x64.zip) · [Animated close-up](scenery-vegas-sign.png) · [Lighting phases](scenery-vegas-sign-day.png) · [Street view](scenery-las-vegas-game.png) · [Design references](BACKGROUNDS.md#welcome-to-fabulous-las-vegas)

The foreground now extends 128 pixels south of Mandalay Bay. The entrance sign has a blue frame, seven silver discs, chasing lamps and a pulsing eight-point star. The original hotel plate and the purchased tower footprint are unchanged. The sign uses the simulation clock and honors pause, reload, ambient animation and reduced motion.

The graphical check rendered all 13 districts and tested three regions of the new sign for motion, pause, still lighting and save recovery. A separate pixel comparison matched all 120 decoded animation frames to the Godot recording. The Sphere, Resorts World and Guitar Tower checks passed with the extended camera range.

## 2026-12-16 · Subway Concourse

[Windows x64 ZIP](../artifacts/VerticalDistrict-Subway-Windows-x64.zip) · [Player guide](SUBWAY.md) · [In-game view](subway-game.png) · [City gallery](subway-gallery.png) · [Tokyo through the day](subway-tokyo.png)

- One $150,000 purchase reserves 24 bays on three basement floors. The bottom-left door requires a public round trip to G. The station keeps the existing rank, parcel and arrival rules. Selection and demolition work from all three floors.
- The city selects the station signs, architecture, column styles, tile patterns, platform fittings and train. Trains and ambient commuters use the simulation clock. Only routed tower visitors contribute to attendance and spending.
- Existing saves retain compact stations and their original transactions. The construction replay distinguishes compact and full purchases even after demolition. The fixture in the persistence suite covers migration of an occupied legacy footprint.
- Verification passed all 505 cases across seven suites and 15 Godot scene checks. The Windows executable also passed the station test.
- The Godot check uses `--construction-smoke --subway-smoke`. Append `--subway-capture` in a graphical run to regenerate the three images in `artifacts/`. Both project verification and the Windows export run the station check.

## 2026-12-16 · Services

[Windows x64 ZIP](../artifacts/VerticalDistrict-Services-Windows-x64.zip) · [Player guide](SERVICES.md) · [24 rooms](services-gallery.png) · [Prices and aliases](SERVICES_REGISTRY.md) · [Source data](../vd_services/catalogue.json)

### Integration and balance

- **Build → Services (G)** lists 19 public facilities. **Build → Utilities (U) → Operations** holds all six crew rooms. **Manage → Operations** provides shift, fee, staffing and request controls. **Analytics → Services** covers daily throughput and costs. The game keeps its main scene, 13 locations, 250-floor limit, 256-bay maximum and seven ranks.
- The supplied Markdown tables were the available source. No bundled studio, external assets, separate JSON or studio tests were present. The solution embeds the reconstructed JSON once in VerticalDistrict.Core. C# draws original pixel interiors at 40 × 48 per bay and level. The host clock, public journeys, staff tasks, existing personal budgets and treasury ledger run the simulation.
- The 22 new definitions use the table prices. A normal worker starts with a $30 daily allowance, residents get $75 and street customers get $120. The highest proposed fee is $24. New staff use the existing $60 daily service wage. The original Janitor Station (service-room) keeps its $10,000 build price, $15 upkeep and three-minute job duration. Security Office (security-room) keeps its $18,000 build price, $20 upkeep, $65 wage, one initial worker and 40-person coverage. A second worker unlocks its second job slot. Their original placement rules and existing edits survive. No existing public clinic required migration.
- Demand uses the existing visitor schedule, terminal passengers and outings from homes, hotel stays and office shifts. A copy competes for the same visit. Daycare has six slots for dependents. Guardians return to their original destinations after a handoff. Lessons start at the next half hour. A locker ticket is also the delivery ID. Material loads are buffered per target. A completed sale with an order number divisible by six creates recycling work when a recycling center exists. Hotel linen orders begin at checkout when central laundry exists.
- **Scope.** The host leases offices and homes only. All service rooms are tower-operated, with no external service tenant, rent sharing or vacant lease state in normal play. Staff working at desks follow allocated shifts. Dispatched workers use physical journeys. The school calendar uses weekdays and after-school hours. Guardians are existing working adults and dependents occupy booking slots. The game has no separate child population or external mail carrier network. Laundry and recycling update source inventory after timed on-site work. The crew then returns to its depot. No separate freight trips are simulated.

### Files and checks

- Registry, rules and old saves use vd_services/catalogue.json, ServiceCatalog.cs, ContentCatalog.cs, SimulationRules.cs, ConstructionSnapshot.cs and GameSession.CatalogueMigration.cs.
- GameSession.ServiceFacilities, ServiceDemand, ServiceVisits, Services, WorkOrders, TaskLookup and FacilityPersistence implement the runtime. Integration touches construction, demolition, management, transport, room presentation, commerce, satisfaction, daily finance and wallet persistence.
- Scripts/Main.Services, Main.ServiceOperations, Main.ServicesAnalytics, ServiceArt and TowerCanvas.Services handle menus, inspection, live actors and art. The scene tests are Main.ServicesTests and Main.ServicesUiChecks. The verification and export scripts both run --services-smoke. To regenerate the five documentation pictures, run the game with --construction-smoke --services-smoke --services-capture after the Godot argument separator.
- Verification on 16 December included 504 passing .NET cases across seven suites, 14 Godot scene checks and the exported Windows game checks. The independent Tokyo progression run reached rank 7 with 2,064 trips and no abandoned journeys. The Services scene verified the 24-room registry, six visual states and 19 distinct positions for 19 visible actors.
- Test coverage includes a previous schema-10 tower, protected three-floor placement, two medical requests at 10:00, finite waiting lines, a 19:00 completion, overnight collection, bank conservation, guardian pickup, physical interruption on floor 20, material return, shared crew capacity and two-day deterministic replay.

## 2026-12-16 · Leisure

[Windows x64 ZIP](../artifacts/VerticalDistrict-Leisure-Windows-x64.zip) · [Player guide](LEISURE.md) · [24 cutaways](leisure-gallery.png) · [Aliases and balance](LEISURE_REGISTRY.md)

Open **Build → Leisure** or press **B**. Fitness, Games, Shows and Attractions each contain six venues. Classic keeps the existing Screening Room and Event Hall. The cards and Tickets tab have no separate cutaway button. The inspector still has **Preview activity**. All live reservations use the main tower clock, transport, room operations, personal wallets and financial ledger.

### Integration notes

- The Markdown brief was available without the companion Godot pack, alias list or its three test suites. The catalogue in `vd_leisure/catalogue.json` follows its tables and is embedded once in the core assembly. The artwork and tests are original C# implementations. No demo scene, extra arrival generator per venue or second financial ledger runs.
- The new two-level Cinema has a different capacity, entrance and schedule from the original one-level Screening Room. The registry maps the proposed Cinema to `multiplex-cinema`. The original room keeps `cinema`, including existing films and prices. No public fitness room or arcade existed. Home Gym Condo, free Decor rooms, shops and dining retain their previous menus and transactions.
- The listed ranks, footprints, hours, prices, capacity, durations, resets, staffing, build and upkeep values use the brief. The numeric noise scores and underscore aliases were inferred. Wages use the existing $60 daily rate. The view bonus uses elevation. The host offers player operation for ticket rooms and utility capacity shared across the tower. It has no ticketed tenant contracts or separately billed utility meter.
- The shared customer pool considers one street visit per game minute across all open Leisure venues. Existing shoppers, tourists, hotel guests, workers and households may also choose them. A session charges only guests at the door before the start. Walk-in stations reset separately. The clock continues to run off screen. Pausing and manual gallery views never create tickets.
- The Godot tests in **Main.LeisureTests** and **Main.LeisureUiChecks** cover catalogue navigation, actor markers, paused previews, tall placement, demolition, undo, ticket controls and Traffic. The management tests in **LeisureCases** verify admissions, group release, cleaning, noise, saved receipts and deterministic replay. The pre-expansion save is in **tests/VerticalDistrict.Persistence.Tests/Fixtures/schema10-before-leisure.json**.
- Run `tools/verify.ps1` for the integrated checks. For just the new scenes, run Godot with `--headless --path . -- --construction-smoke --leisure-smoke`. Remove `--headless` and add `--leisure-capture` to write the four views to **artifacts**.

### Verification results

All 486 cases passed across construction (40), transport (73), persistence (103), geography (23), simulation (50), finance (18) and management (179). Godot passed all 13 scene checks. The Windows executable passed the Leisure tests for cards, aliases, preview clock isolation, activity poses, placement, undo, ticket management, traffic and saving.

The Board Game Room earned $0 with one player and $18 with two. The Cinema posted $112 for seven tickets, released all seven guests at once and held all ten places for cleaning. The wheel carried two consecutive groups of eight without duplicate payments. A complimentary Karaoke session ended at midnight and the ledger charged $107 in daily wages and upkeep exactly once. A Tokyo progression run earned all seven ranks without the Grand Concert Hall.

### Changed components

| Area | Source files |
|---|---|
| Definitions, ranks and old saves | vd_leisure/catalogue.json, LeisureCatalog.cs, VerticalDistrict.Core.csproj, ContentCatalog.cs, SimulationRules.cs, ConstructionSnapshot.cs and TransportPlacement.cs |
| Simulation | GameSession.Leisure.cs, GameSession.LeisureDemand.cs and GameSession.LeisurePersistence.cs with hooks in the main game loop, commands, outings, demand, wallet, finance, commerce, housing noise, demolition, presentation and save readers |
| Game and inspector | Main.Leisure.cs, Main.LeisurePreview.cs and Main.LeisureOperations.cs, plus the shared sidebar, catalogue, inspection, management, finance, traffic, icon and undo controls |
| Pixel art | LeisureArt*.cs, TowerCanvas.Leisure.cs, the host interior, occupant, marker and activity renderers, RoomPresentation.cs and Main.LeisureGallery.cs |
| Checks and guides | LeisureTests.cs, LeisureCases.cs, Main.LeisureTests.cs, Main.LeisureUiChecks.cs, catalogue, migration, room and menu tests, tools/verify.ps1, tools/export-windows.ps1 and the Leisure guides and images |

## 2026-12-16 · Fontainebleau Las Vegas

[Windows x64 ZIP](../artifacts/VerticalDistrict-Fontainebleau-Windows-x64.zip) · [Four lighting phases](scenery-fontainebleau.png) · [North Strip in play](scenery-las-vegas-north.png) · [Measurements and references](BACKGROUNDS.md#fontainebleau-las-vegas)

The rebuilt tower rises 221 pixels and spans 128 pixels from the curved end to the far corner. Its nine-pixel crown follows the roofline above the blue glass. The Las Vegas guide checks the roof, projected width and visible façade. The Godot scenery test checks daytime reflections and the lit roof sign, then captures the hotel at four times of day. Existing Las Vegas saves pick up the artwork automatically.

## 2026-12-15 · Trump International Hotel Las Vegas

[Windows x64 ZIP](../artifacts/VerticalDistrict-TrumpTower-Windows-x64.zip) · [Day and night](scenery-las-vegas-resorts.png) · [Scale comparison](scenery-las-vegas-scale.png) · [Reference measurements](BACKGROUNDS.md#las-vegas-strip)

The gold tower stands between Wynn and Resorts World. Its stepped upper floors measure 76 pixels across in the chosen view, with a height of 187 pixels from street level to the crown. The façade changes with the daylight and the letters light up at dusk. The 2,560-pixel panorama preserves the other buildings’ scale. The Las Vegas guide checks the roof and width, and the Godot render test checks the sign against its background in daylight and at night.

## 2026-12-15 · Five more Las Vegas resorts

[Windows x64 ZIP](../artifacts/VerticalDistrict-Strip-Windows-x64.zip) · [Day and night close-ups](scenery-las-vegas-resorts.png) · [Panorama](scenery-las-vegas.png) · [Height references](BACKGROUNDS.md#las-vegas-strip)

Excalibur, New York-New York, Rio, Treasure Island and SAHARA join the Las Vegas background. Their main roofs use the same 30 pixels per 100 feet as the other resorts. Widths and spacing are estimates for this view. The panorama now spans 2,496 pixels. The camera follows the buildable site from south to north, and overview zoom fits both ends between the sidebars. Existing saves use the new art automatically.

To rebuild the plates, run `node tools/scenery/build.cjs las-vegas`. Run `node tools/scenery/las-vegas-guide.cjs` to check the roof heights and visible faces against the day and light maps. The Godot scenery check in `tools/check-scenery.ps1 -ImportAssets` produces the four lighting phases, close-ups and live camera views.

## 2026-12-15 · Decor rooms and pieces

[Windows x64 ZIP](../artifacts/VerticalDistrict-Decor-Windows-x64.zip) · [Player guide](DECOR.md) · [All 72 designs](decor-gallery.png) · [Rooms](decor-rooms.png) · [Pieces](decor-pieces.png)

**Build → Decor** (**O**) now has 24 furnished rooms in four groups and 48 individual pieces in six groups. The original Double-height Atrium and Billboard Studio keep their existing IDs and prices under **Rooms → Original tools**. The design grid maps one bay and one level to one tower bay and one floor. The tower uses 27 × 64 pixels per cell and indexes its 250 above-ground levels from G through 249. A three-level room fits from 247 through 249.

### Implementation

| Area | Source and behavior |
|---|---|
| Catalogue | `DecorCatalog.cs` defines both collections, dimensions, ranks, visitor capacities and prices. The main construction catalogue enables the collection. Only the 24 rooms have independent public operations. |
| Construction and billing | `GameSession.DecorPieces.cs`, `GameSession.DecorPersistence.cs` and the construction, transport, finance and demolition validators handle layer clearance, utility states, sign targets and paid edits. A host pays one maintenance bill including its pieces. |
| Visits | `GameSession.DecorVisits.cs` integrates breaks with existing schedules and routing. A reserved place becomes occupied on arrival. Returning guests keep their original destination. Free visits add no sales. |
| Build and inspection | `Main.Decor.cs`, `Main.DecorInspector.cs`, the shared Build sidebar, property panel and catalogue connect cards, rank requirements, favorites, previews and layer selection. |
| Artwork | `Scripts/DecorArt*.cs` and `TowerCanvas.Decor.cs` generate and cache the original art. The separate demo packs were unavailable. The engine draws current actors at each seat or standing position. |
| Verification | `DecorPieceCases.cs`, `DecorVisitCases.cs`, persistence migration tests, `Main.DecorTests.cs` and the verify and Windows export scripts exercise the editor project and exported executable. |

### Compatibility and measurement

An earlier inventory fingerprint selects its historical room and business rules. Existing towers gain the new Build catalogue with no automatic purchases. An equipped tower reconstructs its pieces from paid ledger events and checks the references on every active outing. Installation undo expires when time moves. Demolition undo for a public room or furnished host requires a paused tower and an unchanged post-removal state. Multi-level rooms use the existing instant build command and need supporting slabs throughout.

The solution built with zero warnings and zero errors. All 472 cases in the seven standard test suites and all 12 Godot scene checks passed. The exported executable also passed the Decor scenario.

The rendered test ran in Godot 4.7.2 .NET at 1672 × 940 with 88 rooms and 84 people. Each run advanced 1,200 logical seconds in a fixed 30 Hz loop. All four final serialized towers matched. The drawing runs include frame waits, so these wall times describe this test machine and frame counts.

| Speed | Frames | Drawing skipped | Drawing enabled |
|---|---:|---:|---:|
| 1× | 600 | 253 ms | 4,997 ms |
| 4× | 150 | 174 ms | 1,228 ms |

The matching management test counted 44 completed arrivals. The rendered art check found 72 unique images, 55 room seats, 111 standing points and 15 furniture seats. It checked the 24 moving interiors, the four-frame loops of 10 pieces and the 12 powered items in both states.

## 2026-12-15 · Dedicated Restaurants & Cafés menu

[Windows x64 ZIP](../artifacts/VerticalDistrict-Dining-Menu-Windows-x64.zip) · [Player guide](DINING.md) · [Build menu](dining-home.png) · [All venues](dining-all.png) · [Compact menu](dining-menu-compact.png)

**Build → Restaurants & Cafés** (**N**) sits directly below **Shops**. The **All**, **Restaurants** and **Cafés** tabs list 32, 20 and 12 venues respectively before filtering. The tabs share a search and show counts for the current search and rank filter. Choosing a dining result in **Rooms** opens the matching tab and focuses the card. Selecting the unlocked card starts a preview.

**Leisure** (**B**) contains the Screening Room and Event Hall. The original **Corner Cafe** remains searchable and buildable through **Rooms**.

## 2026-12-15 · Restaurants and cafés (original release)

[Windows x64 ZIP](../artifacts/VerticalDistrict-Dining-Windows-x64.zip) · [Matching source](../artifacts/VerticalDistrict-Dining-Source.zip) · [Player guide](DINING.md) · [Venue IDs, menus, art and tuning](DINING_CATALOGUE.md) · [Illustrated directory](dining-gallery.png)

**Build → Leisure** keeps the three original venues and adds two filters covering 20 restaurants and 12 cafés. All 32 use the original Food model, public routes, wallets, staff requirements, pricing controls and ledger. Each room supports two selectable offers. The lunch reference is $27. Provisional figures are identified in the catalogue because the companion JSON was unavailable. The new kitchens are player-operated. The game has no included hotel breakfast or leased restaurant agreements.

**Verification.** All 64 offers were sold to physical visitors. The dining checks covered a 30-minute worker break, two competing counters, the shared oven, counter holds, table occupancy, quoted prices, a paid handoff after reloading, closing, clearing, saved travel and matching outcomes with or without presentation calls. A separate pressure test used one subway arrival batch per minute, 90 kitchen starts per hour and a one-minute preparation in the Neighbourhood Coffee Shop. All 16 seats were occupied when pickup order 30 arrived. The order used no additional seat and was collected after a reload with the same final state. These stress settings are confined to the test.

The previous Hotel build supplied a real save with a guest, a shopping receipt and a pending café order. The migration and paid-order demolition checks passed. An additional 124 combinations of stage, closing, staffing and demolition reproduced the same results after reloading. The rendered lunch scenario served 57 guests. The gallery check found 32 distinct interiors, active station animations and 474 seat positions. Chefs use the existing staffing counts and animated workstations. They do not have individual commutes.

The Windows and source archives use the Hotel revision `71eebfb` with this dining expansion. A separate residential expansion was in progress in the same workspace and is excluded from these archives. The source archive pins .NET 10.0.301, matching the verification script, and uses Godot 4.7.2 .NET. The Windows ZIP contains 281 verified files, 173,272,008 bytes, with SHA-256 `49247DA8E3B592B7FB1E2EE391C7F0AD3A955A13F832A16159F5E5CC6077E50A`.

All 449 checks in seven suites, eleven Godot scene checks and the exported Windows checks passed. The workspace version with concurrent residential changes also built with .NET 10.0.301 in a separate build directory and passed the eight dining management checks and headless dining scene.

## 2026-12-15 · Hotel construction

[Windows x64 ZIP](../artifacts/VerticalDistrict-Hotel-Windows-x64.zip) · [Player guide](HOTEL.md) · [Category](hotel-home.png) · [Room card](hotel-catalogue.png) · [Compact layout](hotel-compact.png) · [Placement](hotel-preview.png)

**Build → Hotel** opens a flat list with the existing Hotel Room. **J** focuses the card. Saved key assignments take priority. Rooms search and All buildings can still select `hotel-room`. Ordinary Rooms and Services lists omit it. Shared cleaning stays in Services and Utilities. The lobby, leased homes and condominiums keep their tools.

The booking model, prices, rank requirements, room art and save format are unchanged. The only guest room starts at rank 1. There are no separate suites, bookable extended stays, exclusive hotel support buildings or favorites in this catalogue. The reservation check uses an inbound guest with a check-in deadline. The game has no advance booking calendar.

The rendered check covered 1672 × 940 and 960 × 540, including enlarged text, switching categories, a rejected site and one paid placement. The save check reloaded an inbound guest, a paid stay and a room being cleaned. Opening and closing the menu preserved the serialized state byte for byte. The original cleaner finished on time, the guest paid once on arrival and the result matched uninterrupted play. A physical controller was not tested.

The solution built with zero warnings and zero errors. All 439 checks across seven suites and ten Godot scenes passed. The Windows executable passed its standalone checks. All 271 files in the ZIP matched the tested export. The ZIP is 171,465,933 bytes with SHA-256 `D93F618A799924F6B963B3DAAA8BDFDD0401DED49DD859921765C8C1B2BC443E`.

## 2026-12-15 · Residential construction

[Windows x64 ZIP](../artifacts/VerticalDistrict-Residential-Windows-x64.zip) · [Player guide](RESIDENTIAL.md) · [Category](residential-home.png) · [Cards](residential-catalogue.png) · [Compact layout](residential-compact.png) · [Placement](residential-preview.png)

**Build → Residential** opens the two existing housing cards. **H** is rebindable and respects older overrides. **Rooms** still searches all construction definitions. Guest rooms have since moved to [Hotel](HOTEL.md). The menu presents the existing Homes category as Residential. The underlying `studio` and `condo` definitions, their Home and Condo operating models, the balance and the save format are unchanged.

The rendered integration pass covered the 1672 × 940 and 960 × 540 layouts, larger text, keyboard navigation, tenure and rank filters, global search, preview cancellation, input isolation, budget checks, legal and invalid placements, inspection and demolition. Both homes start at rank 1, so a locked-only filter returns no results. A legacy district with three studio leases and an owned condominium retained its construction, cash, tenants, agreed prices and ownership.

The standard verification script passed the solution build, all 439 checks across seven test suites and nine Godot scenes. The Windows export passed its checks including the new Residential test. All 266 files in the ZIP matched the tested copies. The ZIP is 170,231,646 bytes with SHA-256 `1CE81582F06C56716255765EF166D6F21526797574BF90137BB1EB300054CA5E`.

## 2026-12-15 · Hard Rock Las Vegas

[Windows x64 ZIP](../artifacts/VerticalDistrict-HardRock-Windows-x64.zip) · [Watch the guitar](scenery-hard-rock.png) · [Night skyline](scenery-las-vegas-north.png) · [Controls and recording](BACKGROUNDS.md#hard-rock-guitar-tower-light-show)

The Guitar Tower plays three original shows on its existing 198-pixel facade. Ripples spread from the bridge, the equalizer rises across the floors and neon hearts move across the glass. The six strings continue into the sky at dusk. The entrance canopy and rim match each show. The 30-second loop uses the game clock. Reduced motion or disabling ambient animation keeps the facade steady and turns off the beams.

Godot checked each string and the bass wing across all three shows, the six beams at noon and night, pause, still mode, saves and reloads. All 360 preview frames matched the viewport at 3× magnification. Every other city’s panel in the comparison sheet matched its previous pixels. All 29 source textures and the scale diagram reproduced byte for byte.

The Windows export passed construction, shops, Analytics, Manage, scenery, title and settings checks. All 261 archived files matched their tested copies. The ZIP is 168,966,425 bytes with SHA-256 `DFBCFC63E2E44E61D72876B6C1DA44564560361F5EAF87C5D74080F9BDB5A990`.

## 2026-12-15 · Resorts World Las Vegas

[Windows x64 ZIP](../artifacts/VerticalDistrict-ResortsWorld-Windows-x64.zip) · [Watch the shows](scenery-resorts-world.png) · [Dimensions and controls](BACKGROUNDS.md#resorts-world-light-show) · [Compare landmarks](scenery-las-vegas-scale.png)

The 202-pixel hotel now has two curved wings, a red corner column and a stepped entrance. The wider silhouette moves the drawing two pixels left and Fontainebleau 14 pixels right. The west screen spans 102 × 88 pixels with 780 window openings. The east screen spans 19 × 90 pixels. The marquee and glass reflection follow the two screens through a folding fan, swimming koi and fireworks. The loop takes 30 seconds at normal speed and freezes on the fan with reduced motion.

Godot checked both screens in all three shows, pause, still mode, saves and reloads. All 360 preview frames matched the viewport pixels at 3× magnification. The scenery checks passed in all 13 cities. The 12 other cities matched their earlier gallery images. All 29 source textures and the scale diagram reproduced byte for byte.

The exported Windows game passed checks for construction, shops, Analytics, Manage, scenery, title and settings. All 260 files in the ZIP matched the tested copies. The ZIP is 154,285,178 bytes and its SHA-256 is `D98B43F74ACA4A23DE87A0E0CFDBC5B61DF2FC4ADAD794BC5BD46572FBC9C3C3`.

## 2026-12-15 · Las Vegas Strip

[Windows x64 ZIP](../artifacts/VerticalDistrict-LasVegas-Windows-x64.zip) · [Sphere animation](scenery-sphere.png) · [Day and night](scenery-las-vegas.png) · [Height comparison](scenery-las-vegas-scale.png) · [Street view](scenery-las-vegas-game.png) · [North end](scenery-las-vegas-north.png) · [Guide and sources](BACKGROUNDS.md#las-vegas-strip)

Fourteen Strip landmarks share one vertical scale. The view moves from Mandalay Bay to the STRAT as the player pans along the 256-bay parcel. The artwork includes Paris Las Vegas, its Eiffel Tower replica and balloon, Luxor’s night beam and the finished design of Hard Rock’s Guitar Tower. The main Las Vegas artwork has 32 extra rows to fit the STRAT’s mast. The map and building rules are unchanged.

The 155 × 110 pixel Sphere between The Venetian and Wynn plays four shows in a 40-second loop at normal speed. The animation uses the game clock so it pauses and reloads in place. Reduced motion or switching off ambient animation gives it a still aurora.

`node tools/scenery/las-vegas-guide.cjs` checked 19 heights, visible facades and lighting, the Luxor base, the STRAT’s base and pod, and the Sphere screen. All 28 source textures and the diagram reproduced byte for byte. Godot rendered 52 city views and checked the STRAT beacon and Luxor beam at midday and night. Every other city’s panel in the comparison sheet matched its previous pixels. The offline gallery matched the saved captures and passed its selector, phase and keyboard navigation checks.

Godot verified movement in all four Sphere shows, still mode, pause and save recovery. All 480 frames of the animated preview decoded to the corresponding viewport pixels at 3× magnification.

The exported Windows game passed construction, shops, Analytics, Manage, scenery, title and settings checks. All 259 archived files matched their tested copies. The ZIP is 149,237,269 bytes and its SHA-256 is `7558D50C84EA86F29E65EC3D8B4FDCE8A0E20E59CAF1327DD50DD7AFA8325F28`.

## 2026-12-15 · Shops expansion

[Windows x64 ZIP](../artifacts/VerticalDistrict-RetailExpansion-Windows-x64.zip) · [Retail guide, prices and tests](SHOPS.md) · [All 32 interiors](shops-gallery.png) · [Bookshop in play](shops-books.png)

Added 31 retail definitions and enhanced Corner Shop to cover the proposed Convenience Store. The 49-room catalogue now includes 32 player-operated shops in seven filters. A shop visit can end without payment. Completed orders charge one wallet and record a sale and goods cost together. Residents and owners share a retail ceiling and cooldowns within their household. Optional late shifts expire at midnight.

The game retains instant fit-out, paid staff slots and the existing lease rules for offices and homes. All shop displays and menu icons are original. Souvenir art varies by district. The one-day operating comparisons in the guide are provisional.

All 439 checks passed across Core (36), Transport (73), Persistence (98), Geography (23), Simulation (48), Finance (18) and Management (143). The room scene covered 258 rooms, 250 floors and 256 bays. The packaged executable passed construction, Shops, Analytics, Manage, scenery, title and settings checks. The local headless editor logged an unavailable Windows certificate store during offline tests. Those checks use no network services.

All 253 archived files match the tested export. The 137,798,858-byte ZIP has SHA-256 `76767FBBC3EB917978EEF464C9EF00C6E5C900C2A070693A57C06C7842C9FCB1`.

## 2026-12-14 · Hong Kong and Victoria Harbour

[Midday and night](scenery-hong-kong.png) · [Elevation comparison](scenery-hong-kong-scale.png) · [Guide and references](BACKGROUNDS.md#hong-kong-and-victoria-harbour)

Hong Kong now spans Wan Chai, Central and West Kowloon in a compressed harbour panorama. Central Plaza, Bank of China Tower, Two IFC and International Commerce Centre share a ground line and measure 224, 220, 247 and 290 pixels respectively. The four Lightime bands on Central Plaza update with the game clock.

`node tools/scenery/hong-kong-guide.cjs` checked the heights, projected widths at 150 metres and visibility of the upper facades and lighting on the finished skyline. Godot rendered all 52 frames, including a white, white, red, red display at 18:42 and all pink at 22:00. The offline gallery matched the captures and passed city selection, keyboard navigation and wraparound checks.

The [Windows x64 ZIP](../artifacts/VerticalDistrict-HongKong-Windows-x64.zip) passed construction, Analytics, Manage, scenery, title and settings checks. All 247 files matched the tested export. The 136,707,753-byte archive has SHA-256 `B3F366779C201857F57DB450A6BB5017D2B30CBB71802617961C65E4E5AA8F29`.

## 2026-12-14 · Golden Gate Bridge and San Francisco Bay

[Day and night comparison](scenery-bay.png) · [Bridge elevation](scenery-golden-gate.png) · [Guide and references](BACKGROUNDS.md#golden-gate-bridge-and-san-francisco-bay)

San Francisco now looks east from the Pacific, across the suspension bridge toward Angel Island, Alcatraz, the East Bay and the downtown waterfront. The bridge drawing uses a 546-pixel main span, two 146-pixel side spans and 97-pixel towers. Its artwork and traffic follow the same roadway profile. Ripples, reflected lights and small sails distinguish the inner bay from the ferry route in front of the bridge. Distances beyond the bridge are compressed. Dock permissions and the simulation are unchanged.

`node tools/scenery/golden-gate-guide.cjs` checked the four tower legs, cable heights, deck continuity and all 839 road columns. The Windows build uses the scenery revision from before the concurrent room and occupant changes. A separate build of that revision rendered all 52 frames identically to the original Godot check. The bundled interactive gallery passed image and navigation checks.

The [Windows x64 ZIP](../artifacts/VerticalDistrict-GoldenGate-Windows-x64.zip) passed construction, Analytics, Manage, scenery, title and settings checks. All 245 archived files matched the tested export. The 135,974,378-byte archive has SHA-256 `688D116DB4AFFB7B043841D59DCF7F9222B2050FA3D343AC3D1F1A018D1F36AF`.

## 2026-12-14 · Midtown from Queens

[Shared scale diagram](scenery-midtown.png) · [Day and night comparison](scenery-new-york.png) · [Landmark guide and references](BACKGROUNDS.md#midtown-from-queens) · [Offline gallery](../artifacts/VerticalDistrict-Skylines.html)

The New York skyline now has separate pixel drawings for the Empire State Building, Chrysler Building and Billionaires’ Row. The 57th Street group includes 432 Park Avenue, 111 West 57th Street, One57 and Central Park Tower. Nearby 53 West 53rd, 220 Central Park South and Citicorp Center complete the view. Surrounding roof heights and the New York framing height leave the crowns visible. This update changes the scenery and its capture tools. Existing saves and construction rules are unchanged.

`midtown-scale.cjs` uses the same scale for both Art Deco towers and the 57th Street group. `node tools/scenery/midtown-guide.cjs` measures the finished silhouettes. Empire State reaches 280 source pixels with a 26-pixel shaft. Chrysler reaches 201 with a 21-pixel shaft. Its tip falls one pixel below the Empire State observation deck. Distances along the skyline and a few small ornaments are stylized.

Godot 4.7.2 rendered all 13 locations at four times of day. The 52 images in the offline gallery matched the source captures byte for byte. Repeated New York renders from the same seed produced identical building and lighting layers. The Windows executable passed construction, Analytics, Manage, scenery, title and settings checks.

All 243 files in the [Windows x64 ZIP](../artifacts/VerticalDistrict-Midtown-Windows-x64.zip) matched the tested export. The 135,176,371-byte archive has SHA-256 `69467FD15E41E135C81C4E3FE8F3FDAFB1CF19227A32B08C4776C7D094BC58DA`.

## 2026-12-14 · Animated location backgrounds

[Player and editing guide](BACKGROUNDS.md) · [13 locations in four phases](scenery-gallery.png) · [Tokyo and Shanghai](scenery-towers.png) · [Seoul](scenery-seoul.png) · [Shanghai](scenery-shanghai.png)

- All 13 playable locations use original layered pixel art. The second pass added viewpoint-specific architecture across the whole panorama, including the two decks of Rainbow Bridge, the shops along Dōtonbori, Dubai Creek and the south shore of Waikīkī. The new landmark elevations include Tokyo Tower, the Oriental Pearl, N Seoul Tower, Lotte World Tower, the 63 Building, Shanghai Tower, the Shanghai World Financial Center and Jin Mao Tower. Their proportions and lighting are based on architectural references listed in the guide. The views compress distances so the silhouettes fit beside the playable tower. No artwork is provisional or missing. Civic Center uses the Beijing landscape.
- The active city and matching light map share a single background shader with the ambient sprite atlas. The viewport determines cost. The scene uses the construction camera and the saved clock, with no new simulation state or gameplay RNG. The street stays anchored to the ground, the skyline drops away above it, and the original underground and room layers remain in front. Functional boat arrivals are still confined to eligible Hawaii sites.
- **Settings → Backgrounds** adds Low, Medium and High, ambient animation, parallax and decorative weather. Reduced motion takes precedence. The options share preview, rollback, persistence and reset with the existing preferences.
- Edit `Data/backgrounds.json` for the clock, palette, weather and motion settings. Art sources live under `tools/scenery`. The draw sources, 27 PNGs, Godot imports and shader are included. Run `node tools/scenery/build.cjs` after art edits and `tools/check-scenery.ps1 -ImportAssets` for a desktop capture pass.

### Checks and limits

- The seven automated suites passed all 427 cases. The separate construction, title, settings, Analytics, Manage and scenery scene checks passed. The local headless Godot process warned about the Windows root certificate store. These checks use offline resources.
- The offline gallery matches all 52 original Godot frames byte for byte. The rendered scenery test covered all 13 profiles, 52 phase captures, lighting and weather transitions, save/load, pause, active speeds, wide and narrow windows, camera limits, room selection, view overlays, placement and transport eligibility. The 256-bay width and 250 above-ground levels are unchanged. Godot MCP was used to inspect and run the live project. Repeated profiles shared a single material and background control.
- On a laptop RTX 4060 at 1080p the populated Tokyo replay measured 3.592 ms mean and 5.230 ms p95 on High. All six replays ended with identical saved game data. The [method and memory comparison](BACKGROUNDS.md#results-on-14-december-2026) describe the effect of normal measurement variation. No benchmark was run on a fully occupied 250-floor building or a second GPU.

The standalone Windows executable passed its construction, Analytics, Manage, scenery, title and settings checks. The [Windows x64 ZIP](../artifacts/VerticalDistrict-Scenery-Windows-x64.zip) includes the offline [interactive skyline gallery](../artifacts/VerticalDistrict-Skylines.html) in its Guide folder. All 241 archived files matched their exported SHA-256 hashes. The 134,629,236-byte archive has SHA-256 `89B2A6F4A6CDC839F8497FD951374644C3F42359D20217EDEB600BD9688109ED`.

## 2026-12-14 · Manage rooms and tenants

Open **Manage → Tenants & rooms** in a running tower. [The illustrated Manage guide](MANAGE.md) covers search, rent, services and the supported actions. The navy rail collapses to icons. In wide windows a searchable list and a contextual inspector flank the cutaway. Cyan marks a selected record, its actual footprint and its floor. Narrow windows switch between the list and details. Selecting a record leaves the camera in place. **Locate** moves it. **District** keeps the existing save, load, guide, scenario and title commands together.

### Data and commands

- Rooms counts built spaces including vacant units. Tenants counts current household or office agreements once, regardless of headcount. The existing model has one room per agreement. Owners, guests, parking and tower businesses stay in their respective room or operational views. The company catalogue preserves the existing contract-ID mapping. Display names have no financial or selection role.
- The example image lists 83 categorized entries under a total of 85. The image alone cannot identify the two missing records. The game applies search, floor and status first and assigns each remaining record one category. **All** is the sum of those counts. The category picker narrows the displayed rows. A separate issue marker can coexist with a lease, opening state or booking.
- Manage reads simulation snapshots and dispatches validated changes by ID. The commands cover asking rent and renewal offers, prices and fees, menu or product selection, staffing, opening, closure, cinema programs, event preparation, ending a lease, condo buyback, insulation and service requests. The existing elevator panel owns per-bank access changes. Drafts recheck the selected room, agreement, ownership and relevant terms on submission. Confirmed operations use the existing persistence model.
- **View reports** reuses Analytics. Finance isolates room postings. The other tabs retain floor context. Settings returns to Manage without changing the chosen speed. The list retains search, sorting and position per mode. It creates controls for the visible range with a small buffer. During play the dock checks for changed snapshots once per second and refreshes on user actions.
- The [known limitations](KNOWN_ISSUES.md#manage) include unsupported relocation, general renovation, multi-room leases and tenant company accounts. The game supplies no review feed. Room previews use existing pixel art. Building rules, Shops, the 256-bay parcel and the first lobby requirement remain in place.

### Changed files

| Area | Files |
| --- | --- |
| New Godot panels and scene checks | `Scripts/Main.Manage.cs`, `Main.ManageDirectory.cs`, `Main.ManageDetails.cs`, `Main.ManageRoomTabs.cs`, `Main.ManageActions.cs`, `Main.ManageOperations.cs`, `Main.ManageTests.cs` and their Godot UIDs |
| Navigation, inspectors, calendar and title tests | `Scripts/Main.cs`, `Main.BuildSidebar.cs`, `Main.Dashboard.cs`, `Main.Demolition.cs`, `Main.Inspection.cs`, `Main.Management.cs`, `Main.PropertyPanel.cs`, `Main.Settings.cs`, `TitleTests.cs`, `Data/office-companies.json` |
| Reports and tower drawing | `Scripts/Main.Analytics.cs`, `Main.AnalyticsDetails.cs`, `Main.AnalyticsOverview.cs`, `TowerCanvas.cs`, `TowerCanvas.Interiors.cs`, `TowerCanvas.Lobbies.cs` |
| Simulation | `src/VerticalDistrict.Core/Simulation/GameSession.ManagementDirectory.cs`, `GameSession.ManagementEdits.cs`, `GameSession.Finances.cs`, `GameSession.Analytics.cs`, `GameSession.FinancialAnalytics.cs` |
| Tests and tools | `tests/VerticalDistrict.Management.Tests/Program.cs`, `DirectoryCases.cs`, `ManageEditCases.cs`, `tools/capture-manage.ps1`, `tools/verify.ps1`, `tools/export-windows.ps1` |
| Guides | `README.md`, `docs/MANAGE.md`, `FEATURES.md`, `ANALYTICS.md`, `KNOWN_ISSUES.md`, `PROJECT_STATUS.md`, [rooms](manage-rooms.png), [shop](manage-shop.png), [job](manage-job.png) and [compact layout](manage-compact.png) |

### Reproduce the checks

From the repository root in PowerShell with Godot 4.7.2 .NET, SDK 10.0.301 and the matching local Windows export template, run the following commands. The verification script builds the full solution, runs seven Release suites and executes the Godot scene checks. The capture script builds the game and launches the main scenario with `--construction-smoke --manage-smoke`. Its rendered mode adds `--management-captures`.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/verify.ps1
dotnet run --project tests/VerticalDistrict.Management.Tests -c Release --no-build -- "Manage "
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/capture-manage.ps1 -Headless
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/capture-manage.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/export-windows.ps1
dotnet build VerticalDistrict.Game.csproj --nologo
git diff --check
```

### Verification evidence

| Requested checks | Evidence |
| --- | --- |
| A–D | Core tests count exclusive categories and distinct contracts, filter by address and ID, and order 260 levels from B10 to 249F. The Godot test selects an office from the directory and a shop through the cutaway. It also finds a vacant office and sets a daily asking price of $799.99. |
| E–F | Simulation tests check one rent payment per office, renewal timing, historical payments and intervening occupancy. The scene test changes a daily renewal offer and checks the current agreement stays fixed. |
| G–I | Godot checks shop closing, reopening and staffing, investigates understaffing, opens hotel, parking, service and ownership tabs, rejects a stale price, and submits the same repair and buyback twice. Each produces one result. A blocked job points to its actual destination and missing depot. Core tests cover subsequent dispatch and completion. |
| J–K | Relocation and general renovation have no gameplay implementation. The inspector explains the limitation. No relocation was executed. |
| L–N | The test removes a selected room, checks cleared IDs, opens room-specific Finance and returns to the filtered tenant list. A saved price and a pending service job survive reload. Existing persistence checks cover bookings, purchases, billing and historical references. |
| O–P | Keyboard Home, End and Up, search, empty results, panel widths, rail collapse, drawer transitions and return paths were exercised. Tests selected Manage with demolition active and compared serialized gameplay across paused inspection. The default 1672×940 view and enlarged text at 960×540, 1280×720, 1920×1080 and 2560×1080 were checked. |

Godot MCP ran `res://Scenes/Main.tscn`, opened Manage, switched to Tenants and selected Meridian Studio. Live captures showed the selected office, its workforce and the running clock. Rendered captures were also inspected for the shop, a room report, the empty job list, a blocked job and both narrow views. The title test was updated to follow **Manage → District → Return to title** after its old shortcut failed.

The seven Release suites passed **427 of 427** cases, including all 17 Manage cases. The source project and exported Windows executable both passed the construction, Analytics, Manage, title and Settings checks. The ZIP contains the runtime, game data and illustrated player guides. SHA-256 comparison matched all 234 archived files against the exported directory. The offline source checks logged a Windows root certificate store warning. They require no network services.

- [Windows x64 ZIP](../artifacts/VerticalDistrict-Manage-Windows-x64.zip) · 112,745,932 bytes
- SHA-256 `C763AFE9599968B39E7B729A0F02C18DD23304219E88F1726923BAF3EE8C4307`

No clean-machine installation, fully populated 256-by-250 performance benchmark or exhaustive controller, language and display matrix was run. See the [limitations](KNOWN_ISSUES.md#manage) for unavailable actions.

## 2026-12-13 · Tower analytics

The [Analytics dock](ANALYTICS.md) opens from the chart icon, the Manage list or the alert badge. The chart button previously opened Daily reports. The older reports, room inspectors and bank controls remain accessible. The dock uses the existing pixel fonts, room artwork and overlay selection. The construction menu, Shops category, first-floor lobby rule, 256-bay width and progression are unchanged.

The old HUD compared two population counts, displayed rounded operating profit and treated active complaints as the only alerts. It had no period selector, attributable floor results, completed wait distribution or history for service coverage. The updated HUD labels operating profit and uses the same active issues as unfiltered Analytics. Read [metric definitions, alert thresholds and coverage](ANALYTICS.md) and [limitations](KNOWN_ISSUES.md).

### Implementation map

| Area | Files |
| --- | --- |
| Dock, cards, charts, controls and interaction checks | `Scripts/Main.Analytics.cs`, `Main.AnalyticsOverview.cs`, `Main.AnalyticsDetails.cs`, `AnalyticsChart.cs`, `Main.AnalyticsTests.cs` and Godot UIDs |
| Integration | `Scripts/Main.cs`, `Main.BuildSidebar.cs`, `Main.Dashboard.cs`, `Main.Management.cs`, `Main.TextScale.cs`, `Main.PixelIcons.cs`, `TowerCanvas.cs` |
| Simulation and versioned save archive | `src/VerticalDistrict.Core/Simulation/AnalyticsScope.cs`, `GameSession.cs`, `GameSession.Persistence.cs`, `GameSession.Analytics.cs`, `GameSession.ConditionAnalytics.cs`, `GameSession.FinancialAnalytics.cs`, `GameSession.TrafficAnalytics.cs` |
| Real passenger events and queue snapshots | `src/VerticalDistrict.Core/Transport/TransportSystem.cs` |
| Fixtures | `tests/VerticalDistrict.Management.Tests/Program.cs`, `AnalyticsDashboardCases.cs`, `ConditionAnalyticsCases.cs`, `FinanceAnalyticsCases.cs`, `TrafficAnalyticsCases.cs`. The time-jump fixture in `tests/VerticalDistrict.Simulation.Tests/Program.cs` starts with no measurements for the skipped hours. |
| Packaging and player help | `tools/verify.ps1`, `tools/export-windows.ps1`, `README.md`, `docs/FEATURES.md`, `ANALYTICS.md`, `analytics-overview.png`, `analytics-alerts.png`, `PROJECT_STATUS.md`, `KNOWN_ISSUES.md` |

### Reproduce the checks

Run these commands from the repository root in PowerShell. The local Godot installation path may differ. The two Godot commands exercise the same dashboard test, with image capture enabled only on the rendered run.

```powershell
dotnet build VerticalDistrict.Game.csproj --no-restore --nologo
dotnet run --project tests/VerticalDistrict.Management.Tests -c AnalyticsConditions --no-restore -- "Analytics"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\verify.ps1
& 'I:\Program Files\Godot\Godot_v4.7.2-stable_mono_win64_console.exe' --headless --path . --log-file .build/analytics.log -- --construction-smoke --analytics-smoke
& 'I:\Program Files\Godot\Godot_v4.7.2-stable_mono_win64.exe' --path . --audio-driver Dummy --log-file .build/analytics-render.log -- --construction-smoke --analytics-smoke --management-captures
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\export-windows.ps1
```

The verification script builds `VerticalDistrict.sln` and runs seven Release suites. The integrated run passed **410 cases**, including 20 analytics checks. Godot MCP opened the dock from the toolbar in the running main scene. The rendered test used pointer and keyboard input to exercise the cards, tabs, chart, scroll region, filtered alerts, investigation, overlay synchronization, stable floor selection and explicit camera controls. It compared serialized gameplay before and after the paused UI pass. The full-height fixture selected B10 from 260 built levels.

Checked dashboard bounds at 960×540, 1280×720, 1920×1080 and 2560×1080, and text sizes 14, 15 and 20 across the run. The largest text initially pushed the right edge outside the viewport. The compact HUD now keeps the close action visible. Rendered images under `artifacts/analytics-*.png` show all five tabs, the outage case and small-window layout. These tests use injected inputs and some direct selector signals. They do not measure screen-reader behavior, operating-system scaling on every monitor or frame time in a fully occupied maximum-size tower.

The exported Windows executable passed the construction, analytics, title and settings checks. All 229 nonempty files in [the Windows ZIP](../artifacts/VerticalDistrict-Analytics-Windows-x64.zip) matched the export by SHA-256. The ZIP digest is `751AC7431547F9A898190420E9D4F76B4F09F84AC749A3D464E3FB8375A0A089`. Godot reported a Windows root certificate store warning in the offline test environment. These checks do not use network services.

### Analytics acceptance checks

| Checks | Evidence |
| --- | --- |
| A, B | Compared selected income, expenses, losses and signed cash movement with individual ledger postings, opening balances, closing balances and the midnight settlement boundary. |
| C, D | Checked agreements, sale completion, room readiness and physical presence separately. Pooled unequal passenger wait samples and tested transfers, percentiles and an offline bank. |
| E, F | Exercised missing periods, empty inventory, absent waits, low sample counts, a zero baseline and a 90% to 92% change. Tested zero supply in the ratio function because the municipal connection always provides capacity in a normal game. |
| G, J | Crossed midnight, restored in-flight travel and checked a removed shop after a replacement was built. Tested absent and malformed archives and the 30-day observation window. |
| H, I | Created an outage, compared badge and row counts, filtered critical traffic issues, investigated the named bank, located it and checked overlay buttons. |
| K, L | Compared paused session bytes through view changes. Scrolled a separate 260-level structural fixture to B10 without duplicating a tall lobby's inventory. |
| M, N | Checked maximum text against viewport edges, focus and arrow-key chart readouts, the tooltip value, row expansion, close actions and isolation from construction. Reviewed the rendered dock and expanded view. |

## 2026-12-13 · Inhabited tower

The [Tokyo acceptance scenario](INHABITED_TOWER.md) joins households, a company, a condominium, two hotels, retail, food, a public restroom and a crew depot. One seeded run reached day 4 with 1,180 trips, 143 shop purchases, 272 meals and four paid stays. All 1,059 ledger entries reconciled. The same run at a different speed and frame rate matched after multiple save and restore checkpoints.

The integrated build passed 390 cases across seven suites. The shop and inhabited scene checks also passed in the rendered game. The first shop test confirmed the live clock, construction registry and existing order loop. Missing links were personal funding, repeated orders per member, internal trips back to a reserved assignment, and visibility into why a visit failed. Schema 10 stores those additions. New menu and inspector checks cover service and independent return trips, plus blocked access, personal budgets and active demolition. [Remaining limitations](KNOWN_ISSUES.md) include provisional allowances and aggregate counter staffing.

## 2026-12-12 · 256 buildable bays

The default plot expanded from 32 to 256 bays on the right. Floors, lobby volumes, rooms, shops, transport and walking paths share the saved site width. The overview ruler highlights developed frontage. Existing purchases retain their original price and coverage. [Controls, migration, file list and verification](WIDE_SITES.md) · [Overview](wide-overview.png) · [Shop at the far edge](wide-district.png)

## 2026-12-12 · Shops in the Build menu

**Build → Shops** opens the retail catalogue between Rooms and Transport. It selects facilities whose existing `Operations.Model` is `Shop`. The current catalogue contains one, Corner Shop (`shop`). The card uses the cutaway art, live construction budget and existing rank and site rules. Product offerings stay in the inspector. No catalogue values, simulation rules, serialised IDs or save formats changed.

The solution built with zero warnings and errors. The graphical test passed at 1672 × 940 and 960 × 540, including text size 20. It covered catalogue navigation, filtering, a valid build site behind the card, construction, inspection, a purchase resumed from disk, insufficient funds and removal. The lock explanation used a stricter rank on a detached test record because the only retail definition starts at rank 1. The integrated construction check and all 95 persistence cases passed, including both schema-five retail fixtures. The exported Windows executable passed construction, title and settings checks. Headless runs logged a certificate-store warning that does not affect the offline simulation.

The changes are in `Scripts/Main.BuildSidebar.cs`, `Main.Catalogue.cs`, `Main.PixelIcons.cs`, `Main.Input.cs`, `Main.Blueprints.cs`, `Main.cs`, and the new `Main.ShopTests.cs` with its Godot UID. Player documentation is in `README.md` and `docs/FEATURES.md`.

Run the focused check with Godot 4.7.2 .NET using `--headless --path . -- --construction-smoke --shops-smoke`. The test uses viewport input and a separate save directory. [Player guide](FEATURES.md#build-inspect-and-revise) · [Windows x64 ZIP](../artifacts/VerticalDistrict-Shops-Windows-x64.zip)

## 2026-12-12 · Click to demolish

The hammer at the bottom of the construction sidebar and the default **X** binding select one whole room. Hover shows the room number, full outline, cash change and any blocker. Empty rooms clear immediately. Removing a lease, booking, staffed assignment or occupied room asks for confirmation. The inspector uses the same validated command. Empty clicks and dragging leave neighboring rooms, floor coverage and shared transport intact. **Remove floor** has its own button and validation.

A surviving lobby or depot becomes the new destination for affected people. Walkers, stair users and elevator passengers keep their physical positions and IDs. Saved departures resume on load. The current save reader defaults missing displacement history to normal activity. The existing ledger records one 50% salvage entry and separate parking receipts where applicable. Sold homes require funded repurchase and departure. Outstanding bills, unavailable exits and structural dependencies can still block removal.

The 374 tests across seven suites passed, including 17 new management and movement cases. The focused Godot test exercised the mouse, camera, inspector, maximum text size, confirmation and cancellation, and disk reload. Godot MCP launched the paused mixed-use example in `Scenes/Demolition.tscn`. The A–N evidence comes from automated viewport input and command tests. A desktop rendering pass provided the guide images. Construction, title and settings passed in both the project and the Windows release. The offline test environment logged a Windows certificate-store warning. These checks do not use network certificates.

[Player guide, files and exact test commands](DEMOLITION.md) · [Windows x64 ZIP](../artifacts/VerticalDistrict-Demolition-Windows-x64.zip)

## 2026-12-12 · Shared settings

Open **Settings** from the title or the pause menu. Global preferences cover window mode and size, display and VSync where available, a rendering cap, four audio channels, 30 keyboard actions, camera controls, UI scale, tooltips, motion, contrast and autosave rotation. Apply commits the draft after any required 15-second confirmation. Cancel restores the opening menu and keeps the selected tower speed. Version 2 preferences are separate from tower saves.

The solution built with no warnings. All 357 cases and the construction, title and Settings scenes passed. The exported Windows executable passed all three scene checks. Standalone rendering verified timeout while paused, Keep, Escape, restart, the smallest window at maximum scale and ultrawide bounds. Godot MCP opened the live screen. One physical monitor was available. Listening quality and physical display switching remain unverified.

[Player guide and A–N checklist](SETTINGS.md) · [Changed files, commands and results](SETTINGS_VERIFICATION.md) · [Windows x64 ZIP](../artifacts/VerticalDistrict-Settings-Windows-x64.zip)

## 2026-12-12 · Title screen and session handoff

The normal launch now opens a furnished dusk cutaway with a three-floor entrance. The presentation runs independently of gameplay. New Game shares its regional and scenario controls with Manage. Continue and Load Game use the existing validated session loader. Players can save and return to the title, leave without saving or cancel. Older saves can omit the tower name. A separate marker remembers the last successfully saved or loaded slot.

Headless and rendered Godot viewport tests built a lobby on an empty Tokyo site and saved a named operating tower on a Hawaii waterfront. Both Continue and Load Game restored the Hawaii session byte for byte while paused. The tests also exercised invalid files, repeated entry, motion and volume settings, focus and exit. All 357 tests across seven suites passed. Both scene checks passed in the exported Windows game, and the extracted ZIP passed the rendered title check. [Test details, limitations and commands](TITLE_SCREEN.md) · [Title capture](title-screen.png) · [Player guide](FEATURES.md#start-playing)

## 2026-12-12 · Street entrances and tall lobbies

Player-built floors and basements require a physical lobby on G. Blueprints respect the same order. Open **Build → Rooms → Lobby**, choose 1, 2 or 3 floors and drag the width. Extensions retain the same entrance and its operating state. Their cost covers new bays only. The first regular slab goes on 01, 02 or 03 respectively. A sealed elevator shaft can pass through the upper volume, which supplies neither a corridor nor a landing.

Godot 4.7.2 .NET passed the A–O scene checks with the graphical renderer and headlessly. Godot MCP drove each height through the sidebar in an isolated playtest of the lobby scene. A second MCP run confirmed the entrance prerequisite and the paid floor directly above a Gallery Lobby. Construction schema 4 records variant purchases. Older fixed lobbies, including transfer rooms, retain their historical dimensions.

[Player controls](FEATURES.md#build-the-entrance-first) · [Changed files and verification](LOBBY_CONSTRUCTION.md) · [Triple-height hall](lobby-3.png)

## 2026-12-12 · Floor construction

The Floor tool now builds and extends individual bays in the game and in blueprints. A single drag commits one supported span at the verified release price. It can cross paid bays or close a chosen gap. Other wings, occupants and transport stay intact. The catalogue prices the original 32 bays at $5,000. A new bay currently costs $156.25. Existing full-width saves load unchanged. A partial purchase activates construction schema 3.

**Evidence.** Godot 4.7.2 .NET passed the A–M viewport suite headlessly and with the graphics renderer. In a separate live Godot MCP session, a vertical pointer drift held the preview on level 12. The 10-bay purchase cost $1,562.50. Extending across five existing bays and seven new bays cost $1,093.75. The integrated verifier passed all 334 tests in seven suites and the game scene, including the floor, blueprint and transport checks. The focus-loss case injects Godot’s notification. Physical switching between desktop applications remains unverified.

[Player controls](FEATURES.md#drag-a-floor-or-extend-a-wing) · [Changed files, commands and evidence](FLOOR_CONSTRUCTION.md) · [Extension screenshot](floor-extend.png) · [Rejection screenshot](floor-unsupported.png)

## Earlier engineering evidence before the v0.8 implementation

For the current playable features and the supplied design catalogue, see the [player guide](FEATURES.md) and [GDD coverage](GDD_COVERAGE.md).


Updated 2026-10-03. **The current correction implements transport placement, tenant coexistence, compact cars and in-place elevator extent editing.** The full verifier passed **301/301 cases**, a zero-warning/error build and seven Godot smoke markers. All 30 final graphical captures were reviewed. The fresh Windows package passed all seven markers outside the editor on its first attempt. Previous activity-profile evidence remains historical. This completes the scoped placement milestone; original reference unknowns and wider game work remain.

The user's earlier “Phases 9 to 18” refers to sections 9–18 of [the master prompt](Vertical_District_Master_Coding_Prompt.md), whose implementation phases are 0–8. The latest request prioritizes construction interactions and spatial placement; parking, stations, docks, unrelated businesses, progression and an AI rewrite are outside it. [TRANSPORT_PLACEMENT_REFERENCE.md](TRANSPORT_PLACEMENT_REFERENCE.md) records primary English Windows placement evidence, unknown reference actions and chosen provisional geometry. [TRANSPORT_PLACEMENT.md](TRANSPORT_PLACEMENT.md) records the implementation handoff. Earlier access, bank/transfer and business handoffs retain their historical scope.

## Current behavior

- Construction and transport retain ground 0, above-ground 0–249, basements -1–-10, costed commands, physical journeys, elevator capacities/queues and safe route recovery. Camera/inspection/render pacing do not create simulation outcomes.
- Dedicated tools place complete stairs/escalators, drag new elevators vertically in either direction and edit existing top/bottom extents. Preview and commit share pure validation and cost checks. Tenant, structural, installation and landing geometry are separate; each family provisionally permits rooms in the same bay, with intact room identity and contracts in either build order. Independent inspection/removal selects the intended object.
- Placement defaults are one bay wide with zero additional lateral clearance. Same-family/X stairs or escalators may share consecutive landings; other installation/landing conflicts are rejected. These configurable values are not verified reference dimensions: the manual documents lateral separation without establishing its exact grid mapping. Escalators remain complete single up/down units, with original pairing unresolved. Slabs must already exist; no floors are created implicitly.
- Banks coordinate compact cars sharing a primary bay and retain legacy cars in separate physical shafts. Existing assignments, walking, queues, capacity, safe outages and transfers remain. Extending preserves installation ID, cars, live assignments and old stops; new landing opportunities start disabled. Charges cover only added levels at distinct physical shaft positions using the existing floor-cost amount as provisional transport pricing. Unsafe shortening/removal is rejected.
- The normal-budget 20-floor fixture retains 24 workers, two six-seat lower-bank cars, a walk across floor 9 and an upper car to floor 19. This historical fixture uses continuous slabs. The new floor tool supports segmented corridors and separate wings. Skybridges remain outside this build. The former policy allowing duty workers on public elevators is superseded: duties require stairs or service elevators throughout the journey.
- `TransportRuleset` defines six journey activities and four transport families. Public travel, staff commuting and security duty may use stairs, escalators and public normal/express service; housekeeping, waste and general maintenance duty may use stairs/service elevators. Planning, actual entry, transfers and saved journey state use the same permissions. Maintenance is an explicit project extension; a staff occupation alone grants no duty access. Depot eligibility checks staff-commute access separately from task access.
- Walking, stair/escalator travel, expected route wait, elevator defaults and placement policies are profile-driven provisional values. New local/service elevators enable all landings; new express elevators enable endpoints. Extent, landing opportunities and enabled stops remain distinct. Continuous escalator admission queues, historical journey budgets, operating schedules and original stress formulas remain unfinished.
- Pure route/room diagnostics distinguish a missing entrance, disconnected geometry/stops, denied service access and temporarily unavailable transport. Person inspection exposes actual remaining legs/transfer progress. Completed wait statistics use the latest 2,048 boarding samples; current oldest queue age is separate. The pressure flag compares a bank/floor queue with that bank's currently available seats; it is not a proven sustained-overload rate.
- Office and residential contracts retain stable tenant/member IDs while people leave and return. Agreed rent, renewal, notice and physical departure are distinct from momentary occupancy. Prices and service/access affect demand and consequences.
- Cafe and shop customers accept a product, price and service duration, physically travel/queue, use staff slots and pay once after completed service. Applying another menu/offering resets only the future asking price; accepted orders stay fixed. Unpaid abandoned/closed purchases earn no revenue. Hotel booking/check-in/checkout/cleaning behavior remains integrated.
- Four original provisional offerings expose price, work-time and demand tradeoffs. The lunch modifier operates from 11:00 to 14:00. Base demand is shared per model, nominally every 600 seconds for Food and 900 seconds for Shop on the minute scheduler, with destinations weighted by demand/free capacity; terminal visitors are additional. Extra identical shops cannot each create another independent base stream.
- Explicit service jobs retain IDs, worker claims, routes, work deadlines and blocked/cancelled outcomes. Cleaning/repair costs post atomically; unsafe dismissal/demolition is rejected or waits for physical return. Histories are bounded.
- Manage exposes staff/tasks, demand/satisfaction contributors, resolving complaints and objective progress. Room controls distinguish physical capacity, contracted members and people currently inside. The HUD includes service staff in physical population; progression's peak population excludes them.
- Explicit quoted condo offers, owner/resident identities, ledger-linked purchase, recurring physical resident schedules, original-price buyback and evacuation before reuse now pass lifecycle/persistence/adapter acceptance. They create no lease or recurring condo rent.
- Session schema 9 contains transport schema 4, preserving placement, landing opportunities, type, compact/separate cars and active travel. A genuine schema-8 fixture migrates without changing rooms, cars, queues, money or prior stops. Earlier activity migration and safe-exit permissions remain. All 80 persistence cases pass in focused and integrated acceptance.
- Food/shop controls display available offerings, suggested future price, actual accepted terms, current queue/service-slot use, retained recent purchase counts and lifetime operating ledger money. Shop shelving/checkout furnishings remain original procedural placeholders. Actual Godot controls, smoke and targeted graphical review pass.
- Thirteen dated location profiles retain independent network/site gates. The 2026-10-02 official-source audit is separate from unchanged release data pinned to 2026-09-30: ten qualifying networks corroborated, two documented exclusions and Abu Dhabi still Unknown/disabled. Docks stay optional, Hawaii-only and waterfront/rank-gated. Location demand inputs remain neutral provisional values; full external-arrival lifecycles are unfinished.
- Seventeen representative facilities and seven mixed-condition ranks remain original provisional tuning. The catalogue distinguishes management lifecycles, prototypes and incomplete infrastructure. English Windows Yoot Tower is now the selected provisional transport reference; the approved GDD and exact 87-entry catalogue remain missing. Manual prose/table capacity conflicts and unresolved original behavior prevent claims of exact historical parity.

## Executed evidence

E01–E21 retain management evidence, E22–E27 catalogue/ownership, E28–E33 retail, E34–E40 bank/transfer and E41–E48 the prior activity-profile correction. E49 onward records current placement work. Historical logs/export packages do not establish acceptance of changed source. Capture filenames may be refreshed; retained logs and handoffs identify the corresponding source version.

| ID | Check | Result and limit |
| --- | --- | --- |
| E01 | Toolchain | Godot 4.7.2 .NET, SDK 10.0.301, net8.0, Compatibility renderer; existing project/addon retained. |
| E02 | Management solution build | Passed with zero warnings/errors after final persistence hardening. [Build log](../artifacts/management-build.log). |
| E03 | Construction | 22/22 passed in integrated verification; includes deterministic commands and -10/0/249 bounds. |
| E04 | Transport | 22/22 passed; movement, capacity, directional queues, transfer/recovery, saved continuation and starvation regression. |
| E05 | Persistence | Final 37/37 passed after the integrated run's 36 cases. Covers schema-4 state/corruption, paid-state downgrade rejection, legacy actual-rule fingerprints, service task migration and exact legacy hotel checkout timing. [Focused log](../artifacts/management-persistence-tests.log). |
| E06 | Geography | 22/22 passed: all locations/sites/ranks, independent gates, sandbox restrictions and malformed definitions. |
| E07 | Simulation | 26/26 passed, preserving original business/time/ownership cases and the default 24-worker/six-seat office commute. |
| E08 | Prior core performance | 20/100/250 floors, ten basements and 300 logical passengers met the measured core targets. [PERFORMANCE.md](PERFORMANCE.md) records methods and limits; this is not current full-game FPS evidence. |
| E09 | Management Godot acceptance | Expanded scene passed construction, travel, saves, transport, finance/midnight, person/car inspection, text scaling, 20-floor management, task/demand/satisfaction/progression and live contract panels. Panel input isolation and paused snapshot purity pass. [Integrated log](../artifacts/management-verification.log). |
| E10 | Prior Windows export | The management slice's ExportRelease passed with zero warnings/errors and its standalone executable passed expanded management smoke. Historical package: 189 files / 189,778,466 bytes; retained handoff: [MANAGEMENT_LOOP.md](MANAGEMENT_LOOP.md). Generic export paths have since been refreshed and are not that old package. Older three-frame graphical startup remains historical; full exported interaction and FPS are unverified. |
| E11 | Prior clean-source check | A fresh source copy rebuilt with fresh local caches and passed the old 111-case/Godot baseline on the same installed machine. [Summary](../artifacts/clean-source-summary.txt), [log](../artifacts/clean-source-verify.log). Not a fresh machine or Git checkout; not rerun for management. |
| E12 | Prior general desktop review | Earlier menu/Transport/Reports/location chooser/text-scaling reviews remain in [operating](../artifacts/desktop-operating.png), [reports](../artifacts/desktop-reports.png), [location](../artifacts/desktop-location.png) and [text size](../artifacts/desktop-text-size-20.png). |
| E13 | Prior all-location progression | The commute build earned rank 7 naturally in 13/13 central/inland locations by Day 3 01:55, with unchanged prices, normal budget and no exclusive terminals. [PROGRESSION.md](PROGRESSION.md), [log](../artifacts/commute-progression-regression.log). Not rerun after the finance/management policy changes; no current all-location rank-7 balance claim. |
| E14 | Management commute regression | Six cases remain passed: 24 workers ride both ways, leave at 18:00, pay once per office and produce 48 journeys without lost people/queues. Disruption, full-car saves, rejected unsafe edits and speed equivalence remain covered. |
| E15 | Commute inspection | Current headless viewport/person/car/rider/paused checks pass. Earlier desktop [person](../artifacts/commute-person-inspection.png), [rider](../artifacts/commute-rider-inspection.png) and [bank](../artifacts/commute-bank-inspection.png) captures retain their historical scope. |
| E16 | Management finance regression | 18/18 passed with the documented agreed-rent policy. Ledger reconciliation, frozen overdue bills, once-only settlement, migrations, active service/stay continuation and report purity remain covered. Included in the integrated log. |
| E17 | Prior finance-only scenarios | Previous seven-day/20-floor outcomes are retained in [FINANCES.md](FINANCES.md). Current business policy changes supersede those balance numbers; see E20. |
| E18 | Prior finance desktop review | [Overview](../artifacts/finance-overview.png), [bills](../artifacts/finance-bills.png) and [transactions](../artifacts/finance-transactions.png) reviewed the previous slice's finance views and facility filters. |
| E19 | Management suite | 26/26 passed: tenancy, renewal/departure, completed/abandoned food, hotel lifecycle, corruption/continuation, nine service cases, complaints/recovery, pure inspection, speed equivalence, adverse management and endurance. [Management log](../artifacts/management-tests.log). |
| E20 | Management operating scenarios | Normal four-floor example: seven closed days, $12,444 closed-period operating profit, $2,149,940 cash, 2,059 trips and rank 4. Normal 20-floor example: 30 days, $41,120 lifetime operating profit, $2,042,620 cash, 8,879 trips, nine people, three unresolved tasks, zero abandonment and rank 4. Daily checkpoints validate exact saved state, ownership, bounded history and billing. Adverse seven-day management loses tenants/demand and ends with negative daily profit. |
| E21 | Management graphical review | The final reproducible review passed, including actual hire/dismiss button signals, paused snapshot purity and input isolation. Fresh readable [services](../artifacts/management-services.png), [demand](../artifacts/management-demand.png), [room](../artifacts/management-room.png) and [progression](../artifacts/management-progression.png) views were inspected. [Review log](../artifacts/management-graphical-review.log). This is targeted graphical acceptance, not exhaustive interaction/FPS certification. |
| E22 | Business-expansion baseline | Full existing 173-case suite and expanded Godot scene passed before editing. This verifies the management foundation, not the new ownership/catalogue changes. [Baseline log](../artifacts/business-baseline.log). |
| E23 | Catalogue reconciliation and validation | All 17 definitions audited against actual data/code and available sources. All eleven new catalogue cases passed: supported/complete/matching rules, explicit fields and positive occupant capacity, actionable errors, extendable definitions, all-entry placement/closed operation/continuation and geographic gates. The all-entry case exposed and now guards inspection-side topology mutation; Transport has a dedicated regression. [Catalogue and tests](CONTENT_CATALOGUE.md), [final integrated log](../artifacts/business-verification.log). |
| E24 | Explicit condominium ownership | Eleven ownership cases and 46 total persistence cases passed, covering quoted sale, stable owner/resident identity, physical schedules, original-price buyback, evacuation, safe reuse and genuine legacy migration/corruption. Final seven-suite wrapper passed all 205 cases followed by expanded Godot acceptance. [Business handoff](BUSINESS_OPERATIONS.md), [final integrated log](../artifacts/business-verification.log). |
| E25 | Catalogue/ownership presentation | Final graphical review passed actual category/search/unlock controls, facility guide, ownership/repurchase commands and paused/input isolation. Eight fresh captures were reviewed, including [catalogue](../artifacts/business-catalogue.png), [ownership](../artifacts/business-ownership.png), [buyback](../artifacts/business-buyback.png) and [distinct placeholder cutaway](../artifacts/business-cutaway.png). [Review log](../artifacts/business-graphical-review.log). Targeted acceptance does not establish exhaustive interaction or production art. |
| E26 | Business-slice release | Source/ExportRelease builds passed with zero warnings/errors; final full wrapper passed 205/205 and expanded Godot. Schema-5 Windows package: 189 files / 189,839,906 bytes; standalone ownership/catalogue smoke passed outside the editor. [Build log](../artifacts/business-build.log), [preserved exported-process log](../artifacts/business-export-smoke-process.log). An initial native 0xC0000006 startup failed; an unchanged-source retry passed and the failure log is retained. This and E10's prior package are historical evidence. |
| E27 | Matched business-core benchmark | Three three-day repetitions per build; both use an introspected Debug core and Release harness with recorded assembly hashes. Median mean tick cost changed from 0.01209 ms to 0.01244 ms (about +2.9%, within the observed run variation). Before: sampled peak/final people 40/37, 943 trips; after: 38/35, 951 trips. Both record one condo sale; 6/6 saved continuations match. [Before JSON](../artifacts/business-performance-before.json), [after JSON](../artifacts/business-performance-after.json), [method and limits](BUSINESS_OPERATIONS.md). Small-population core timing is not rendered FPS or 250-floor evidence. |
| E28 | Slice-C baseline | Existing 205/205 cases and expanded Godot passed before edits. [Baseline log](../artifacts/retail-baseline.log). |
| E29 | Products and completed retail | Eight product-definition and fifteen retail cases passed in the full run. Preserve defaults, freeze accepted terms, require completed service, reject invalid data/commands, share finite demand, handle closure/access/staff/overflow and exhausted identities, and continue a mixed 20-floor scenario. [Integrated log](../artifacts/retail-verification.log). |
| E30 | Schema-6 migration | All 54 persistence cases passed. Genuine schema-5 mixed/traveling fixtures preserve food quotes/deadlines and paid shop receipts; unpaid arriving shoppers adopt completed service. Selected products, frozen terms and demand cursors survive saves, and invalid candidates cannot replace good state/files. Earlier supported migration chains remain tested. [Integrated log](../artifacts/retail-verification.log), [fixture provenance](../tests/VerticalDistrict.Persistence.Tests/Fixtures/README.md). |
| E31 | Retail/menu presentation | Final actual Godot controls and graphical review passed offering preview/application, frozen terms through save/load, completion receipts, unpaid cancellation, paused inspection and input isolation. All twelve refreshed captures were reviewed, including [offering](../artifacts/retail-offering.png), [purchases](../artifacts/retail-purchases.png), [cafe](../artifacts/retail-cafe.png) and [cutaway](../artifacts/retail-cutaway.png). [Review log](../artifacts/retail-graphical-review.log). Scoped rendered acceptance does not establish exhaustive manual play or FPS. |
| E32 | Slice-C release | Full wrapper passed 236/236 cases and expanded Godot, with zero solution build warnings/errors. ExportRelease also built cleanly and the schema-6 executable passed retail/construction smoke outside the editor on its first attempt. Historical Windows package: 189 files / 189,888,530 bytes. [Integrated log](../artifacts/retail-verification.log), [preserved export build](../artifacts/retail-export-build.log), [preserved exported-process log](../artifacts/retail-export-smoke-process.log). Normal dependency restore passed afterward; the startup retry in E26 belongs only to that earlier slice. |
| E33 | Retail performance | Matched three-day repetitions use Debug cores and a Release harness. Median mean tick cost: 0.011492 ms before, 0.013543 ms after; median p95: 0.0189/0.0249 ms. Peak people 42/39, trips 1,529/1,265, shop receipts 250 admission/127 completed-service; all six resumptions match. The demand and charging policies changed, so this is workload evidence, not a pure algorithm-speed comparison. [Before JSON](../artifacts/retail-performance-before.json), [after JSON](../artifacts/retail-performance-after.json), [method/limits](RETAIL_OPERATIONS.md). No rendered FPS or full-scale performance claim. |
| E34 | Current location/source audit | All thirteen data profiles/site flags checked against their stored definitions; 22 official references consulted in the 2026-10-02 audit. Ten qualifying networks corroborated, Las Vegas/Honolulu named-system exclusions retained, Abu Dhabi unresolved. [Location matrix](LOCATION_TRANSPORT_MATRIX.md). Corrects the Shanghai research basis with an actual opening report and documents fetch fallbacks; release data and fingerprints are unchanged. This does not certify completed terminal gameplay. |
| E35 | Coordinated bank/transfer core | All 36/36 transport cases passed, including thirteen new cases for costed separate shafts, real transfer/assigned-shaft walking, cancellation, outage/reassignment age, safe edits, route diagnostics, exact active saves and bank-local pressure. New/restored capacity serves stationary waiting calls; existing assigned approaches retain their original car and wait age through actual boarding and saved continuation. The handoff regression failed before its fix: [reproduction log](../artifacts/advanced-transport-approach-before-fix.log). Paused reinstallation at a new shaft position requires physical walking. Simulation's 28 cases include all 24 workers using both lower cars, transferring, earning once per office and returning, plus real staff work through two rides under service-only access. [Final integrated log](../artifacts/advanced-transport-verification.log). |
| E36 | Transport persistence | All 63/63 persistence cases passed in focused and full verification. Session 7 / transport 2 retains cars, individual outages, committed assignments and completed rides. Genuine schema-6 fixtures captured with the frozen old DLL exercise first-bank movement and upper-bank transfer waits; supported schemas 2–6 migrate. Invalid/mixed schemas, duplicate ownership and corrupt assignments cannot replace live or last-good state. [Focused log](../artifacts/advanced-transport-persistence-tests.log), [fixture provenance](../tests/VerticalDistrict.Persistence.Tests/Fixtures/README.md). |
| E37 | Integrated transport verification | Final full wrapper passed **260/260**: 22 construction, 36 transport, 63 persistence, 22 geography, 28 simulation, 18 finance and 71 management, followed by RETAIL_SMOKE_PASS, TRANSFER_SMOKE_PASS and CONSTRUCTION_SMOKE_PASS. The solution built with zero warnings/errors after the assigned-approach handoff fix. [Verification log](../artifacts/advanced-transport-verification.log), [build log](../artifacts/advanced-transport-build.log). The pre-edit 236-case/Godot baseline also passed: [baseline log](../artifacts/advanced-transport-baseline.log). |
| E38 | Transport graphical review | All sixteen captures were refreshed after the final handoff fix and passed review: twelve existing management/ownership/retail views and four new transport views. Actual bank/car controls, transfer queue, remaining-route overlay, paused inspection/input isolation and service-only staff travel passed; the final service capture shows Staff 25 in the upper car after transferring. [Bank](../artifacts/transport-bank.png), [transfer](../artifacts/transport-transfer.png), [route](../artifacts/transport-route.png), [service](../artifacts/transport-service.png), [review log](../artifacts/advanced-transport-graphical-review.log). This is targeted review, not exhaustive manual acceptance or measured FPS. |
| E39 | Matched transfer scale measurement | One timed 24-hour run per 20/100/250-floor height and build, then an exact resumed-hour comparison: all six continuations match, with the current build remeasured after the final handoff fix. Each fixture has 25 rooms, 96 scheduled workers and mixed business/service traffic; four independent baseline cars become the same shafts in two coordinated banks. Mean tick ms before/after: 20 floors 0.079203/0.040830; 100 floors 0.055029/0.040278; 250 floors 0.034839/0.040706. Minute-sampled queue peaks during the first day change 102/97/81 to 48/80/96; abandonment at 25 hours changes 0/16/123 to 0/0/4. Throughput/workload changed, so this is not an isolated algorithm comparison or proof that the 250-floor configuration serves everyone. [Before JSON](../artifacts/advanced-transport-performance-before.json), [after JSON](../artifacts/advanced-transport-performance-after.json), [method/full metrics](ADVANCED_TRANSPORT.md). Rendering/FPS remain unmeasured. |
| E40 | Prior transport Windows export | Final schema-7/transport-2 package: **189 files / 189,940,242 bytes**. ExportRelease built with zero warnings/errors after the handoff fix, and its executable passed retail, transfer and construction smoke outside the editor on its first attempt. [Workflow log](../artifacts/advanced-transport-export-workflow.log), [preserved export build](../artifacts/advanced-transport-export-build.log), [preserved export output](../artifacts/advanced-transport-export-windows.log), [preserved exported-process log](../artifacts/advanced-transport-export-smoke-process.log). Normal restore passed afterward. Generic export paths now refer to newer work; this is historical standalone smoke, not exhaustive interactive acceptance. |

Prior activity-profile slice:

| ID | Check | Result and limit |
| --- | --- | --- |
| E41 | Reference audit | Primary English Sega manual explicitly includes Windows 95/98 installation. Documented capacities conflict between prose and tables; user activity permissions control the complete matrix. No original executable was observed. [Evidence/rule matrix](TRANSPORT_REFERENCE_RULES.md). |
| E42 | Activity transport core | **44/44 transport cases passed**, including eight new cases: every activity/family cell in planning and actual traversal, local/express stops, guarded activity changes, entry-time edits, transfers, configured timing, pure copies/cache and exact saved activity. Custom 41/13/3-tick test parameters are not original values. [Focused log](../artifacts/transport-reference-tests.log), [cases](../tests/VerticalDistrict.Transport.Tests/TransportAccessCases.cs). |
| E43 | Activity-specific service integration | **33/33 simulation cases passed**, including five new cases: public-only routes block duties, upstairs depots use separate commute eligibility, profiles validate, caller access-array edits cannot change runtime/fingerprints, and busy reachable workers are distinguished from disconnected free depots. Actual tasks complete/return through allowed transport; diagnostics remain pure and resolve. [Final integrated log](../artifacts/transport-reference-verification.log), [edge cases](../tests/VerticalDistrict.Simulation.Tests/SimulationActivityEdgeCases.cs). Management 71/71 also passed, including 30 days/20 floors: $2,042,726 cash, $41,226 operating profit, 8,897 trips, zero abandonment and exact daily saves. [Management log](../artifacts/reference-transport-management-tests.log). No new patrol/waste simulation is implied. |
| E44 | Activity persistence | **71/71 persistence cases passed**. Four genuine schema-7 fixtures cover queued/riding cleaning, combined work and in-flight escalator travel. Session 8/transport 3 preserves task/person/money/progress, records explicit activity and permits only an already-admitted legacy leg to finish before current permissions apply. Missing/corrupt current fields and mixed-version candidates are rejected. [Focused log](../artifacts/reference-transport-persistence-tests.log), [fixture provenance](../tests/VerticalDistrict.Persistence.Tests/Fixtures/README.md). |
| E45 | Integrated corrective acceptance | **281/281 passed**: 22 construction, 44 transport, 71 persistence, 22 geography, 33 simulation, 18 finance and 71 management. Solution build has zero warnings/errors; the expanded Godot access, transfer, retail and construction markers all pass. [Final wrapper log](../artifacts/transport-reference-verification.log). The untouched 260-case/Godot baseline also passed: [baseline log](../artifacts/reference-transport-baseline.log). |
| E46 | Corrective graphical review | All 18 final captures passed rendered review, including six transport and twelve management/business/retail views. Actual controls show [blocked duty access](../artifacts/transport-access-blocked.png), [service permissions](../artifacts/transport-access-service.png) and real [duty-rider purpose](../artifacts/transport-service.png); panels remain readable with intended scrolling. Final “Public travel” wording was followed by a clean rebuild and successful recapture. [Review log](../artifacts/transport-reference-graphical-review.log), [final build](../artifacts/transport-reference-final-build.log). Targeted acceptance is not exhaustive interaction/FPS certification. |
| E47 | Prior activity Windows export | Final schema-8/transport-3 package: **189 files / 189,972,514 bytes**. ExportRelease built with zero warnings/errors; the actual executable passed all four activity/transfer/retail/construction markers outside the editor on its first attempt. [Workflow](../artifacts/transport-reference-export-workflow.log), [build](../artifacts/transport-reference-export-build.log), [export output](../artifacts/transport-reference-export-windows.log), [standalone log](../artifacts/transport-reference-export-smoke-process.log). Normal dependency restore also passed: [restore log](../artifacts/transport-reference-normalize-restore.log). E40 retains the previous package; full interactive exported acceptance remains broader. |
| E48 | Prior activity scale measurement | Release core/harness, one 24-hour run at each 20/100/250-floor height: 25 rooms, 96 scheduled workers, four public/two duty shafts. Mean tick ms: 0.03580/0.02495/0.03069; p95: 0.1490/0.0462/0.0523. At the measured day boundary, retained upper service completions 52/54/56, completed trips 541/541/545 and abandoned journeys 0/0/2. All six resumed-hour comparisons pass, covering that boundary and an active duty rider at each height. [JSON](../artifacts/transport-reference-performance.json), [log](../artifacts/transport-reference-performance.log), [method/limits](TRANSPORT_ACCESS.md). Not rerun for placement. Changed fixture/build prohibits direct comparison with E39; no rendered FPS or universal adequate-capacity claim. |

Current placement correction:

| ID | Check | Result and limit |
| --- | --- | --- |
| E49 | Placement reference audit | Primary manual documents added access-floor area, lateral transport separation, a shaft extension tool, machine-room demolition and multiple cars per shaft. Exact coexistence, stacking, clearances, gestures and car widths remain unverified. Eleven reference-action records keep documented and unknown outcomes separate. [Reference and chosen parameters](TRANSPORT_PLACEMENT_REFERENCE.md). |
| E50 | Focused construction/transport | **23/23 construction and 54/54 transport cases passed**, including eleven new cases. Covers complete placement, both tenant build orders, explicit footprint/clearance rules, compact cars, atomic money preflight and active paid extension with exact saved continuation. [Construction log](../artifacts/placement-core-tests.log), [transport log](../artifacts/placement-transport-tests.log). These validate provisional project rules, not original-game equivalence. |
| E51 | Placement persistence | **80/80 focused cases passed**, including nine new cases. Session 9 / transport 4 retains geometry, landings, type, compact cars, rooms and active travel; a genuine old-schema-8 fixture preserves separate shafts, timers and receipts. Shared validation, detached arrays, corrupt metadata, fingerprints and last-good files remain covered. [Focused log](../artifacts/placement-persistence-tests.log), [fixture provenance](../tests/VerticalDistrict.Persistence.Tests/Fixtures/README.md). |
| E52 | Integrated placement acceptance | **301/301 passed**: 23 construction, 54 transport, 80 persistence, 22 geography, 33 simulation, 18 finance and 71 management. Build has zero warnings/errors. Seven Godot markers pass: retail, transfer, activity access, stair input, full placement, placement smoke and general construction. Actual input covers complete units, both coexistence orders, stacking/conflicts, up/down drag, active extension, cancellation, view transforms, disconnected warning, isolated removal and saves. [Final wrapper](../artifacts/placement-verification.log). An earlier stale blanket-room-exclusion expectation was replaced with a current-policy coexistence/atomic-conflict regression; its [failure log](../artifacts/placement-verification-stale-exclusion.log) is retained. |
| E53 | Placement graphical acceptance | All **30 final captures** passed review: twelve placement views plus eighteen refreshed management/business/retail/transport views. Complete [stair preview](../artifacts/placement-stairs-preview.png), [stacking](../artifacts/placement-stacked.png), [elevator preview](../artifacts/placement-elevator-preview.png), [live extension](../artifacts/placement-extension-built.png), [clearance](../artifacts/placement-clearance.png) and [disconnected warning](../artifacts/placement-disconnected.png) remain readable. Tool captions, palette synchronization and first-floor advice were recaptured. A final bay-number display/input correction was followed by a [clean build](../artifacts/placement-final-build.log), complete graphical/input rerun and reviewed bank/extension recaptures; the core was unchanged. No blocking regression was found in prior panels. [Review log](../artifacts/placement-graphical-review.log). This is targeted rendering/input acceptance, not exhaustive exported interaction or FPS. |
| E54 | Placement Windows export | Fresh session 9 / transport 4 package: **189 files / 190,051,490 bytes**. ExportRelease built with zero warnings/errors; the exported executable passed all seven markers and actual-input placement acceptance on its first attempt. [Workflow](../artifacts/placement-export-workflow.log), [build](../artifacts/export-build.log), [export output](../artifacts/export-windows.log), [standalone log](../artifacts/export-smoke-process.log). Packaged core SHA256 matches ExportRelease: `930DD1E85EBAF8AD916EFB0CBA7363A2B0FFF037FFBE472D2B42AAD0ABB945EF`; [package check](../artifacts/placement-package-check.json). [Normal restore](../artifacts/placement-normalize-restore.log) passed afterward. E47 retains the previous package; exhaustive exported interaction and FPS remain unverified. |

Current **301-case, actual-input, 30-capture and fresh standalone-export acceptance all pass**. The known offline certificate-store warning remains the verifier's only accepted engine diagnostic. Previous performance measurements retain their source versions; no placement performance claim is inferred from them.

## Scope limits

The scoped placement workflow is complete under its disclosed provisional rules. Later work includes continuous escalator admission, supported operating controls and action-based transport satisfaction. Reconcile unresolved geometry only with evidence; preserve working dispatch rather than rebuilding AI. Do not reopen unrelated terminal/business/progression work. Missing approved sources, broader balance, production assets, full manual/accessibility acceptance, fresh-machine/checkout reproduction and rendered performance stay open. See [FEATURE_MATRIX.md](FEATURE_MATRIX.md), [KNOWN_ISSUES.md](KNOWN_ISSUES.md) and [NEXT_STEPS.md](NEXT_STEPS.md).
