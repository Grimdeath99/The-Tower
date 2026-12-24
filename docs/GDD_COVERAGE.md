# Design catalogue coverage

For the current rank requirements, site permits and operating objectives, see [Tower prestige](PROGRESSION.md). The catalogue below records the earlier design comparison.

The supplied v0.8 design lists 87 room definitions, upgrade families and building elements. The playable catalogue contains 18 purchasable room definitions. Structural slabs and transport use separate construction tools. A single room can supply pieces of several design entries. The table follows the design IDs so you can look up an entry and see how it plays. [Section 18 of the design document](Vertical_District_GDD_v0.8.md#18--expanded-room-and-facility-catalog)

**Playable** denotes an accessible game feature with the principal interaction described in that row. **Partial** identifies the specific part available and its remaining design work. **Planned** identifies entries awaiting their own playable facility or upgrade. These ratings describe this build. The design’s proposed tier, edition provenance and full acceptance contract remain in the source document.

## Building shell and circulation

| Design ID | Coverage | Gameplay |
|---|---|---|
| `floor` | Playable | Drag along a supported level, including basements, to build or extend sections. Overlapping existing coverage is free. Intentional gaps interrupt walking until connected. The playable site now spans [256 bays](WIDE_SITES.md). |
| `lobby` | Playable | Drag or extend a contiguous lobby on G before building floors or basements. Arrivals use its left edge and rooms expose their route from that entrance. Independent lobby-throughput limits remain planned. |
| `lobby_multilevel` | Playable | One entrance serves all three selectable heights. The hall supports a paid slab above its ceiling. Stairs and escalators carry three-bay landings through the open interior. Elevator shafts may pass through without stops. The Double-height Atrium remains a separate amenity. |
| `transfer_lounge` | Partial | People walk between served banks on supported transfer floors. The lounge with its own footprint, amenities and expenses is planned. |
| `skybridge`, `roof_terrace`, `facade` | Planned | Wing links, rooftop gardens and exterior sign anchors still need construction tools and operating rules. |
| `plant_clearance` | Partial | Shafts and landings have reserved geometry and placement checks. Dedicated machinery floors and billable equipment clearance are planned. |

## Homes and workplaces

| Design ID | Coverage | Gameplay |
|---|---|---|
| `office` | Playable | Office leases set an agreed rent, a renewal date and worker identities. Workers commute to their desks and can take routed lunch and restroom breaks. Occupation and access affect income. A finite external pool of employers remains planned. |
| `apartment` | Playable | Studio Apartment households sign leases, leave and return. Local noise, amenities, price and access affect demand. Sensitive homes can buy insulation. |
| `condominium` | Playable | Condominium purchases retain the original buyer, household and sale price. Owners return physically. The manager must buy back the home before demolition. |
| `home_owned` | Partial | The Condominium supplies purchase and buyback accounting. A separate family-home profile is planned. |
| `office_large`, `office_developer`, `apartment_family`, `residence_premium` | Planned | These need distinct workplaces, household sizes, service expectations or schedules. |

## Hotels and guest operations

| Design ID | Coverage | Gameplay |
|---|---|---|
| `hotel_single` | Partial | Hotel Room accepts an exclusive booking, tracks the guest’s arrival and quoted price, then requires cleaning after checkout. Reception assignment remains planned. |
| `housekeeping` | Partial | Service Room employees travel to dirty rooms, perform cleaning and return to the depot. A dedicated hotel department with supplies and reception-linked assignments remains planned. |
| `hotel_twin`, `hotel_suite`, `hotel_reception` | Planned | Multi-guest rooms, suites and the front-desk queue each require separate inventory or staffing rules. |
| `hotel_premium`, `hotel_signature`, `concierge`, `room_service`, `guest_lounge` | Planned | Luxury upgrades, guest requests, delivered meals and lounge access belong to the later hotel tier. |

## Food and drink

| Design ID | Coverage | Gameplay |
|---|---|---|
| `cafe` | Playable | Corner Cafe offers two menus. Price, opening hours, shared customer demand, queue patience, available seats and staff affect sales. The café charges when service completes. A usable nearby restroom can improve demand. Workers and guests use real spending budgets. Ingredient costs post on completion. Physical stock remains planned. |
| `restaurant`, `sushi`, `french_dining`, `izakaya`, `fast_food`, `noodle_shop`, `chinese_restaurant`, `italian_restaurant` | Planned | These dining formats need distinct menus, guest behavior, stock and service requirements. |
| `ice_cream`, `juice_bar`, `bakery`, `dessert_shop` | Planned | Concessions and snack shops each need their own offering, footprint and customer activity. |

## Retail and personal services

| Design ID | Coverage | Gameplay |
|---|---|---|
| `retail` | Playable | Convenience Store offers essentials or gifts. Customers share a finite stream across stores and reserve an offering and price before queuing. Completed service posts the sale. Personal budgets and per-sale goods costs apply. Physical stock and corridor conversion measurement remain planned. |
| `convenience`, `gift_shop` | Partial | The two Convenience Store assortments cover everyday goods and gifts. The Convenience Store has 20 storefronts. A separate attraction-specific gift shop remains planned. |
| `hair_salon`, `arcade`, `travel_desk`, `sweets_retail` | Planned | These require separate appointments, attractions or confectionery stock. |
| `electronics` | Playable | The [Electronics Store](SHOPS.md#electronics-store) serves 30 shoppers in 12 bays. Customers browse devices before joining the checkout line. |
| `bookshop`, `fashion`, `florist`, `sports_shop` | Planned | These specialist stores still need product catalogues and buying patterns. |

## Public and building services

| Design ID | Coverage | Gameplay |
|---|---|---|
| `restroom` | Partial | Public Restroom costs $3,000, occupies two bays and costs $12 per day. An open, clean, powered and reachable facility within six bays on the same floor adds up to 12 demand points to a café. Workers and guests make free routed visits. Two people can use the facility at once. |
| `maintenance` | Playable | Service Room hires and dispatches workers. Stairs and service elevators can carry maintenance and cleaning jobs. Staffing and access limit the work completed. |
| `power` | Playable | A municipal connection supplies the first 16 rooms. Staffed, accessible Utility Plants extend supply. Rooms report insufficient utility capacity. Separate networks and plant equipment upgrades remain planned. |
| `security` | Partial | A staffed Security Office provides abstract coverage used in satisfaction. Patrol assignments, incidents and active response remain planned. |
| `parking_entry`, `parking_bay` | Partial | Drivers retain their place and parking budget during a physical café or shop visit. Departure fees use the original quote. Vehicle entrance control, space allocation and persistent vehicles remain planned. |
| `waste`, `medical`, `school`, `vending`, `public_phone`, `loading` | Planned | Waste and supply routing, clinical visits, enrolled pupils, vending stock and a public communication kiosk each need their own service loop. |

## Elevators and external access

| Design ID | Coverage | Gameplay |
|---|---|---|
| `stairs` | Playable | Three-bay flights join adjacent floors in both directions. A single click can connect a double or triple lobby to the floor above. Public and duty traffic can use the stairs. Evacuation rules and individual fatigue budgets remain planned. |
| `escalator` | Partial | [Three-bay escalators](TRANSPORT_PLACEMENT.md#building-escalators) carry passengers both ways for $7,000 per floor. A single purchase spans one floor or a two- or three-floor lobby. All escalators use red rails, clear glass and silver treads. Ordinary floors show mirrored diagonals from the side. Only lobbies show the twin lanes from the front. Metered power loss stops the belt and closes the route to new passengers. Separate admission queues and belt occupancy remain planned. |
| `elevator_local` | Playable | Drag a shaft between built floors, configure stops and add cars to its installation. People queue, board, ride and leave at their actual stops. Car and passenger inspectors expose waits and journeys. |
| `elevator_express` | Partial | Express installations permit sparse stops and genuine local-to-express transfers. A distinct machinery footprint and fully balanced express economics remain planned. |
| `elevator_service` | Partial | Service-only banks carry permitted duty journeys, including housekeeping and maintenance. Bulk supplies, waste collections and freight loads remain planned. |
| `elevator_deluxe` | Planned | A separately priced quiet car requires its own equipment and acoustic profile. |
| `subway` | Partial | New concourses require rank 4, an eligible network, a connected fictional site and a basement. Earlier saves keep stations purchased at lower ranks. Tourist batches use actual indoor routes. Transit agreements, train schedules and platform capacity remain planned. |
| `dock` | Partial | Boat Terminal requires rank 4 and a compatible Hawaii waterfront parcel. It sends bounded tourist batches into the building. Vessel queues and berth capacity remain planned. |

## Entertainment, events and leisure

| Design ID | Coverage | Gameplay |
|---|---|---|
| `cinema_first_run` | Partial | Screening Room admits paying audiences on a recurring schedule. Three original programs change visit duration. Durable tickets, advance bookings and audience novelty remain planned. |
| `cinema_classic` | Planned | A distinct repertory cinema needs its own programme demand and inventory. |
| `event_hall` | Partial | Event Hall accepts paid preparation, schedules an event one game hour later, and admits routed attendees. Persistent advertised programs and a full cleanup cycle remain planned. |
| `public_plaza` | Partial | The buildable atrium can improve nearby convenience. A public plaza drawing its own leisure visitors with admission capacity remains planned. |
| `conference`, `gym`, `pool`, `spa`, `observation` | Planned | Conference showcases, exercise and pool visits, spa appointments and observation admissions each need an operating venue. |

## Landmarks and exterior media

| Design ID | Coverage | Gameplay |
|---|---|---|
| `billboard` | Partial | Billboard Studio can receive a daily advertising payment when the tower has an audience. Exterior placements, negotiated campaigns, expiry and renewal remain planned. |
| `cathedral`, `stadium`, `museum`, `broadcast_landmark`, `civic_landmark`, `media_wall` | Planned | These entries specify original destinations, rooftop events or exterior displays. They still require their own footprints, programs and completion conditions. |

## How to verify a row

The facility guide inside the game shows the cost, footprint and operating requirements of a selected room. The player guide explains construction, blueprints, routes, neighborhood effects, Civic Center and save controls. [Player guide](FEATURES.md)

In the source checkout, `Data/construction.catalog.json` holds dimensions and prices. `Data/simulation.rules.json` holds operating rules. The game logic lives in `src/VerticalDistrict.Core/Simulation` and the executable checks live in `tests`.
