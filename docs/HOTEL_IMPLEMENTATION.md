# Hotel expansion implementation

[32 final IDs, ranks, beds, dimensions and money](HOTEL_CATALOGUE.md) · [Player guide](HOTEL.md) · [Operating limits](HOTEL_SERVICES.md) · [Day gallery](hotel-gallery.png) · [Night gallery](hotel-night.png) · [Calendar](hotel-calendar.png) · [Performance](hotel-performance.png)

[Download just the 32 hotel sheets](../artifacts/VerticalDistrict-Hotel-Sprites.zip) · [Editing instructions](EDIT_HOTEL_SPRITES.md)

## Catalogue and tuning

The companion JSON was absent from the supplied files and project. The [project catalogue](../vd_hotel/Vertical_District_Hotel_Catalogue.json) reconstructs the proposal table and bottom-first furnishing plans from the written brief. The mapping uses the supplied design names. IDs and room layouts could not be compared to the missing companion file.

The game has 238 room definitions, up from 208. Standard Double and Standard Twin retain `hotel-standard-double` and `hotel-standard-twin`. They now have separate art and can sleep two. The other 30 proposals have new IDs. The original `hotel-room` remains a separate $380 single-guest offer. The 33 Hotel cards include 17 under Guest Rooms, eight suites and eight facilities. The original lobby, Janitor Station and public restaurants keep their existing Build categories.

- Standard Double and Twin both keep the existing $20,000 purchase price, $35 daily base upkeep, $200 default nightly ask and three-bay frontage. The Twin takes 28 minutes to clean, compared with 25 for a Double. Existing individual asks and contracted amounts take priority.
- The other designs scale the three reference prices independently. Wages, utilities and supplies follow the existing game rules. Base upkeep excludes the $12 daily wage per staffed position.
- A four-bay plan translates to three grid bays. Grid widths are whole numbers. The Compact Single occupies one bay, so two leave one bay spare beside a standard frontage. The three two-storey units span three, five and six bays per floor respectively. The Sky Suite reserves both levels including its two open upper bays.
- The calendar takes 1–30 nights within the advance booking window. The party must afford the full contract. The tower collects the stay price at check-in and earns each occupied night in the hotel report. A $290 Family Room for four over three nights collects $870 once. It contributes three sold room-nights and twelve guest-nights. Food and paid deliveries have separate transactions.

## Source and assets

| Area | Main files | Responsibilities |
|---|---|---|
| Definitions | [HotelCatalog.cs](../src/VerticalDistrict.Core/HotelCatalog.cs), [JSON](../vd_hotel/Vertical_District_Hotel_Catalogue.json) | Load the embedded designs and check IDs, rates, overnight capacity, beds and floor plans. The shared catalogue feeds placement, pricing, rank limits and room operations. |
| Reservations | [HotelStays](../src/VerticalDistrict.Core/Simulation/GameSession.HotelStays.cs), [Arrivals](../src/VerticalDistrict.Core/Simulation/GameSession.HotelStays.Arrivals.cs), [Commerce](../src/VerticalDistrict.Core/Simulation/GameSession.Commerce.cs) | Reserve nights up to checkout day. Match beds, price, budget, noise, travel, quality and service access. Recheck arrival, group members, keys, moves, payment and checkout. Preserve the assignment during restaurant visits. |
| Access | [Transport](../src/VerticalDistrict.Core/Transport), [Room presentation](../src/VerticalDistrict.Core/Simulation/GameSession.Presentation.cs) | Restrict step-free journeys and rerouting to eligible paths. Report an inaccessible adapted room. Keep one suite identity across both rows and protect the Sky Suite opening. |
| Facilities | [HotelServices](../src/VerticalDistrict.Core/Simulation/GameSession.HotelServices.cs), [Service state](../src/VerticalDistrict.Core/Simulation/GameSession.HotelServicesPersistence.cs) | Share reception between arrivals and departures. Track held bags, staff travel, cleaning claims, laundry, lounge seats, meal eligibility, recommendations and delivery settlement. |
| Saves and reports | [Migration](../src/VerticalDistrict.Core/Simulation/GameSession.CatalogueMigration.cs), [HotelReport](../src/VerticalDistrict.Core/Simulation/GameSession.HotelReport.cs) | Migrate catalogue revisions. Keep booking identities, balances, work, settlements and the latest 30 closed hotel days. Today is provisional. The report excludes unavailable unsold units and shows N/A when a ratio has no denominator. |
| Player controls | [Build](../Scripts/Main.HotelCatalogue.cs), [Search](../Scripts/Main.Catalogue.cs), [Reservations](../Scripts/Main.HotelCalendar.cs), [Operations and reporting](../Scripts/Main.HotelOperations.cs) | Search and favorite designs, check party requirements, reserve a particular unit or the best match, move or cancel a hold, request service and inspect hotel results. |
| Pixel art | [32 PNG sheets](../Assets/Rooms/Hotel), [Renderer](../Scripts/TowerCanvas.Hotel.cs), [Editing guide](ROOM_SPRITES.md) | 24 lodging sheets × 7 frames and 8 facility sheets × 6 frames give 216 frames. The renderer uses the clock and the actual assignment, occupants, service and cleaning state. There are 70 matched places for guests by day and night. |
| Packaging | [Verification](../tools/verify.ps1), [Windows export](../tools/export-windows.ps1), [Sprite pack](../tools/export-room-sprites.ps1) | Check the room atlas, hotel workflow and existing pricing controls. Include hotel guides and screenshots in the release. |

## Checks run

Godot MCP returned no connected editor session. Tests used local Godot 4.7.2 .NET, matching export templates and .NET SDK 10.0.301. The real game window supplied the screenshots. Automated scene checks ran in separate processes.

- The solution built with zero warnings and zero errors. All 558 tests passed across Core (47), Transport (73), Persistence (109), Geography (23), Simulation (50), Finance (18) and Management (238).
- The [registry tests](../tests/VerticalDistrict.Core.Tests/HotelRegistryTests.cs) checked prices, rank gates, bed counts, obstruction and the height cap. The [Godot expansion scenario](../Scripts/Main.HotelExpansionTests.cs) placed all 32 designs in each of 13 cities and checked the four tabs, upper-storey selection, the Sky Suite opening, a four-guest booking, conflicting dates, cancellation and reload.
- The [stay tests](../tests/VerticalDistrict.Management.Tests/HotelStayCases.cs) followed two guests through reception, an overnight stay, checkout, a same-day hold with bags, one turnover job and a second paid check-in. They also covered separate beds, moving an unpaid hold, private stairs, a café visit during a stay and loss of the accessible lift.
- [Service tests](../tests/VerticalDistrict.Management.Tests/HotelServiceCases.cs) covered simultaneous checkout, three cleaners, interrupted work, laundry, breakfast redemption, pantry delivery, cancellation, lounge access and concierge service. [Report tests](../tests/VerticalDistrict.Management.Tests/HotelReportCases.cs) covered an early departure, unsold inventory, a prepaid family stay, a paid delivery and a late reset.
- The [migration tests](../tests/VerticalDistrict.Persistence.Tests/HotelExpansionCases.cs) loaded a tower created with the prior 208-definition registry. They checked the original paid Double and the newer listing, the unpaid Twin, guest identities and receipts. Other cases rejected impossible or overlapping reservations.
- Tokyo reached rank 7 in the normal progression test on day 3. The final reward did not gate that rank.
- A stairs-only fixture exposed an imprecise closure reason. It now checks for **No step-free route**. A Windows test caught the substring “residential” in “Presidential”. [The search test](../Scripts/Main.ResidentialTests.cs) now checks both queries.
- The first Windows hotel check found missing PNGs in the [resource export list](../export_presets.cfg). All 32 sheets were added. The export script now checks the frame index against the resource list before building.

## Release evidence

All 18 Godot project scenarios and all 18 standalone Windows scenarios passed. The exported room check loaded 238 definitions and confirmed 216 hotel frames and 70 day and night guest positions. The export build finished with zero errors and zero warnings.

[Windows x64 game](../artifacts/VerticalDistrict-Hotel-Expansion-Windows-x64.zip) · [Hotel-only sprites](../artifacts/VerticalDistrict-Hotel-Sprites.zip) · [Complete sprite pack](../artifacts/VerticalDistrict-Room-Sprites.zip)

All 340 files in the Windows ZIP and all 36 files in the hotel sprite ZIP matched their sources by SHA-256. The 32 hotel PNGs in the complete pack also matched. The seven linked player guides in the release passed a local link check. All 32 rows in the mapping were compared with the catalogue and the compatibility overrides for Standard Twin.

## Boundaries

- Step-free checks use the simulated route, permitted lifts and room type. The path model has no measurements for turning radii or doorway clearances. The panorama windows are decorative. No view premium is inferred.
- Private stairs operate within the suite. They cannot provide a public transport connection. The game places real people at a limited number of art positions, so larger crowds can be represented by fewer visible figures. The service and occupancy counts remain authoritative.
- Luggage uses a storage record per waiting party. Individual bags do not travel as separate objects. Linen use estimates occupied sleeping surfaces from the smaller of party size and available surfaces. The game does not log each guest's choice of bed.
- Breakfast and paid room delivery share the existing meal allowance. A concierge recommendation can lead to a normal dining attempt subject to timing and budget. A recommendation by itself makes no sale.
- Moves apply to upcoming or unpaid bookings. Early closure of an occupied room uses the existing checkout and prepaid cash policy. There is no separate compensation schedule for a service that closes mid-stay. Hotel report history starts with this version.
