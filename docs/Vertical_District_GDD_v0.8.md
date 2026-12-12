# VERTICAL DISTRICT
## Game Design Document

**A tower-building management simulation inspired by The Tower II / Yoot Tower**

**Working title:** Vertical District  
**Document version:** 0.8 | Expanded game specification and reference-coverage register  
**Prepared for:** Alexander Hansen  
**Date:** 30 September 2026  
**Platform:** Windows PC first | Single-player | Offline  
**Game engine:** Godot | Native 2D workflow
**Floor cap:** 250 above-ground floors, including ground level | Basements separate
**Locations:** 13 selectable city and regional settings | One connected development per save
**Dock access:** Hawaii only | Rank 4 | Compatible waterfront site
**Art direction:** Detailed 2D architectural cutaway pixel art | Fixed side-on viewpoint

**Subway rule:** Available only in eligible real-world locations and on connected sites

**Content direction:** Tower II / Yoot Tower room and mechanic coverage, with original assets and explicit edition tracking

> Build a place people want to be, then make it possible for them to get there.

The player develops a small building into a living vertical district of workplaces, homes, shops, hotels, and public spaces. Construction creates opportunity, but circulation, service quality, and sustainable cash flow determine whether the tower succeeds.

**Reading this document.** Sections 01-14 describe the game and architecture. Section 15 defines the smaller MVP; Sections 16-17 define delivery gates and risks. Section 18 is the expanded room/facility catalog, Section 19 specifies the added management systems, and Section 20 records reference coverage and remaining verification. Full-game commitments are not automatically part of the first prototype.

**Reference boundary.** The reference is The Tower II / Yoot Tower.[1] The requested direction is complete functional room and mechanic coverage, adapted to this project rather than a byte-for-byte remake. Version 0.6 incorporates the reference features identified in the sources inspected and records edition-specific and unverified items in Section 20. It is not a certified exhaustive inventory of every Japanese Towerkit or branded tenant. Catalog behavior, unlocks, prices, and technical rules are original proposals unless a reference observation is explicitly identified. All balance and performance figures remain unvalidated.

# 01 / Vision and design pillars

## High concept

Vertical District is a real-time management game with pause, built in Godot and presented in detailed 2D architectural cutaway pixel art from a fixed side-on viewpoint. Before building, the player chooses a location from a roster of 13 city and regional settings. The player then buys floor space, places rooms, attracts tenants, configures transport, and manages the services that keep a mixed-use building profitable. The central question is not “How high can I build?” but “Can this arrangement support the people it attracts?”

The intended audience is players who enjoy construction, economic planning, transport problems, and watching small stories emerge from interconnected systems. The tone is optimistic and observational. Pressure comes from understandable operational problems, not constant emergencies or punishment without warning.

## Four design pillars

**A living vertical neighborhood.** Offices, homes, hospitality, and leisure create different daily rhythms. A restaurant below offices can serve lunch; the same restaurant beside apartments can support evening demand. Mixed use should change how a tower behaves, not merely its appearance.

**Transport is the central spatial puzzle.** Elevators consume money and rentable space. More rooms create more journeys. Good zoning, local amenities, and well-placed transfer floors can be more valuable than another elevator car.

**Consequences must be explainable.** Every important complaint connects to a location, a measurable cause, and an available response. “Low satisfaction” alone is not sufficient feedback. A tenant should explain that an overloaded bank made its workers late.

**Growth requires resilience.** Height and population are not enough. Progression also requires service quality, occupancy, and a sustained ability to pay operating costs. A smaller, well-run tower remains a valid success.

## Player fantasy and distinctive features

The player acts as developer, landlord, and building operator, not as an individual resident. People make their own decisions within the building the player creates. The satisfying moment is seeing a previously chaotic morning become orderly after a thoughtful redesign.

Three features carry the identity of the game: neighborhoods with complementary schedules; passenger-level transport diagnostics; and prestige earned through reliable operation. Predictive construction tools support these features, but forecasts must show assumptions rather than pretend to know the future.

## Product boundaries

The intended product is a premium, complete single-player game without mandatory accounts, energy timers, or microtransactions. Each save contains one connected development on one selected site. The full game supports multiple above-ground tower wings sharing a podium and linked by skybridges; the MVP still uses one simple tower. All wings share one economy, population, progression, and location. Other locations start independent saves, not a linked property portfolio; moving a development between locations is outside scope. Multiplayer, full 3D interiors, structural engineering, detailed pipe routing, and individual furniture placement are outside the core scope.

# 02 / Core loop, time, and the opening session

## The repeating loop

**Inspect demand → plan space and connections → build → lease or open → observe a daily cycle → diagnose friction → improve → expand.**

On the shortest timescale, the player watches queues and responds to a closure. Across several days, the player adjusts rents, staffing, services, and transport. Across the whole scenario, the player changes the tower's specialization and earns new development permits.

Expansion should expose an interesting trade-off. Adding offices increases rent and lunch customers, but also increases morning arrivals. Adding apartments creates evening activity, but introduces sensitivity to restaurant noise. Buying another elevator improves capacity while sacrificing rentable frontage and adding upkeep.

## A single, explicit simulation clock

A day contains 24 game hours. At 1x speed, one real second advances one game minute, making a full day 24 real minutes. The initial controls are pause, 1x, 2x, and 4x. Construction and inspection are available while paused. Optional 8x speed is deferred until profiling supports it.

All schedules, elevator journeys, queues, repairs, and financial periods use this same clock. Travel times are deliberately stylized: a standard car initially travels one floor per game minute and spends two game minutes servicing a stop. These are gameplay units, not realistic engineering estimates. Interfaces label waiting times in game minutes and never mix them with real seconds.

The simulation uses ten fixed ticks per game minute. Higher speed advances more ticks rather than increasing the size of each tick. Rendering interpolates between authoritative states.

## Opening session

The reference Civic Center tutorial begins at 06:00 with a small site, 250,000 credits, and finite demand for basic offices, apartments, and food service. Full-game location selection precedes construction; the MVP retains this neutral reference setup for balance testing. The player builds a lobby, connected floor space, stairs, a standard elevator, four small offices, a utility room, and maintenance coverage. Placement previews explain cost and accessibility before commitment.

The first working day demonstrates arriving workers and rent collection. A guided lunch objective introduces a café and public restroom. The tutorial then offers additional tenants whose combined arrival pattern would strain the existing elevator.

The player opens the transport overlay, observes the bottleneck, and chooses an improvement: another car, shorter trips through a local service floor, or a different tenant mix. The next report compares the result against the previous day. The lesson is that operating the building matters as much as placing rooms.

The opening-session design target is a meaningful transport improvement and a positive operating day within 30-45 minutes, using pause and faster speeds. This must be tested, not assumed.

# 03 / Construction and spatial rules

## Building representation

The tower uses a horizontal cell grid and numbered floors. Ground level is 0; basement floors are negative. The prototype site is 64 cells wide, with up to 20 above-ground levels including the ground floor, plus two basement levels. The confirmed full-game cap is 250 above-ground floors, including ground level, plus up to ten basement levels. Above-ground indices are 0-249; basements are separate. A location can change the site frontage, not the shared maximum height. Explicit challenge scenarios may impose lower permits, shown before play; every standard location supports the 250-floor permit at Landmark.

Rooms have fixed or narrowly configurable frontage widths. A public circulation layer runs behind room frontages. People do not walk through leased offices to reach another room. Elevator shafts consume rentable frontage, while a landing connects the shaft to that floor's public corridor. A shaft does not automatically sever the corridor behind it.

Above-ground construction requires supported floor cells below it. The first version uses a simple column-support rule rather than beams, load calculations, or collapse physics. Basement excavation is a separate paid construction action. The MVP defers multi-floor interiors. The full game adds two- and three-level entrance halls, multi-level venues, rooftop final facilities, and bridges between supported tower wings. These reserve explicit multi-cell footprints and entrances rather than introducing structural engineering or unrestricted cantilevers.

## Placement and opening requirements

Every room requires a valid footprint, supported floor area, sufficient funds, and a connection to the public corridor. A room may be constructed before it is usable, but cannot open until its entrance, required utilities, and required service coverage are valid. The inspector lists every missing dependency.

Occupied floors require a connected stair route to an exit. Accessible daily operation also requires a step-free route for people whose profiles cannot use stairs. These are simplified game rules, not a representation of real building regulations.

Before confirmation, a ghost preview shows total construction cost, expected recurring costs, rentable area lost to infrastructure, and any rooms that would lose access. Traffic forecasts show an estimated range and the demand assumptions used.

## Editing an operating tower

Blueprint mode is free and reversible. Committing a plan spends its construction cost. Basic construction finishes immediately while paused in the MVP; the full game adds optional work periods, disruption, and contractor capacity.

An occupied room must close and empty before demolition. Cancelling a lease can incur a visible contract penalty. The game blocks removal of a last required exit or a shaft containing a car. Pending changes are validated as one transaction, so a half-applied edit cannot leave invalid references.

Undo is unlimited for uncommitted blueprints. Completed construction follows an explicit salvage policy, initially 25% of its purchase cost; already consumed excavation and staffing costs are not refunded. This prevents repeated build-demolish cycles from creating money.

Copy-floor tools copy a plan, not tenants, revenue, or completed construction. The player must still pay, satisfy demand, and connect the new level.

## Full-game podiums, wings, and bridges

A site can contain several upper wings rising from one connected ground-level development. Add a wing ID to every room and shaft; all wings use the same vertical indices. Floor 249 remains the highest occupied above-ground index anywhere on the site, not an allowance of 250 extra levels per bridge or extension. Multi-level facilities must fit completely within their permit.

Skybridges create real corridor edges at matching elevations. They consume funds, occupy a reserved span, carry pedestrians, and can become bottlenecks. They may connect existing supported structures, but cannot serve as a universal foundation for unsupported floors. A closure invalidates affected paths and work orders. The last required exit cannot be demolished.

A one-, two-, or three-level entrance hall reserves its full height. Upper transfer lounges are ordinary public circulation/service spaces, not a magical reset of passenger fatigue or connectivity. This retains the project's sky-lobby concept without claiming that it is the original game's lobby tool. The reference distinguishes a ground lobby from upper transfer routes and describes branching towers above it.[13][18]

# 04 / Rooms, businesses, and local compatibility

## Initial content catalog

The following values are prototype assumptions. Cells means horizontal width; capacities are limits rather than guaranteed occupancy or customer demand. Construction costs exclude supporting floors, shafts, and shared infrastructure.

| Room or facility | Cells | Initial capacity | Economic role / requirement |
|---|---|---|---|
| Entrance lobby | 8+ | Corridor capacity | Entry point; 8,000 credits base |
| Small office | 6 | 12 workers | 12,000 build; 1,800 rent/day when leased |
| Apartment | 4 | 4 residents | 10,000 build; 900 rent/day when leased |
| Café | 6 | 12 seats | 18,000 build; sales depend on served demand |
| Public restroom | 2 | Service capacity | Supports visitors; operating cost only |
| Maintenance room | 4 | Assigned work capacity | Supports cleaning and elevator repairs |
| Utility room | 4 | Network capacity | Supplies connected, powered floor space |
| Standard elevator | 2 | 8 passengers/car | 20,000/car + 1,500 per shaft level |
| Stair connection | 2 | Walking throughput | 1,200 per connected level pair |

Floor construction initially costs 100 credits per cell. Building beyond demand still creates upkeep; empty space is not free to hold indefinitely.

## Full-game room families and coverage

**The full-game scope now includes the Tower II reference systems and the expanded catalog in Section 18.** That catalog supersedes the earlier approximately 24-core-plus-six-prestige budget. Entries distinguish inspected reference descriptions, edition-specific reports, retained project facilities, and original assortment variants. A facility is complete only when its placement, staffing, customers, expenses, failures, UI, art, and saves work together.

**Housing and workplaces** include rental apartments, family and premium residences, for-sale homes/condominiums, ordinary and large offices, and a fictional game-development office. A sold home uses a purchase/buyback contract, not a rental lease with a different label.

**Retail and food** include configurable shops, convenience retail, personal services, vending, cafés, ice-cream outlets, casual and premium restaurants, and distinct product/menu variants. Customer preferences, budgets, opening hours, capacity, foot traffic, competing offers, and service logistics determine sales.

**Hospitality** includes single, twin, and suite accommodation, assigned reception and housekeeping, plus the project's premium rooms, signature suites, concierge, room service, and guest lounge. Basic suites are available before Rank 6; signature luxury suites remain a Rank 6 upgrade.

**Public services and attractions** include education, a medical center, security, restrooms, plazas, film venues, event halls, parking, external transit, and Hawaii-only docks on compatible waterfront sites. Building services include electricity, cleaning, waste collection, staff circulation, and maintenance.

**Exterior and landmark content** includes advertising placements, facade presentation, rooftop final venues, and original equivalents for reference-specific promotional content. Named brands, film clips, music, dialogue, and character art are not copied. Reference room names identify a functional comparison, not a license to reuse assets.

The nine-facility MVP remains the first implementation slice. The full catalog is a commitment to additional production, not a claim that those rooms already exist in a game build.

## Local compatibility

Noise, convenience, cleanliness, and prestige produce local effects. The first noise model affects nearby frontage on the same floor and a reduced area one floor above and below. Insulation reduces the effect rather than erasing it.

A café close to offices reduces lunch travel. A noisy entertainment floor beside apartments damages quietness. A planted lounge improves a neighborhood but consumes rent-producing space. Bonuses have caps, preventing repeated copies of one amenity from producing unlimited happiness.

Foot traffic now has two separate effects: potential exposure for businesses and corridor disturbance for sensitive tenants. Track it on actual corridor edges rather than giving every room on a busy floor the same penalty. A transfer junction can support shops while making adjacent suites undesirable. Mechanical lift noise is a separate source, reduced by equipment choice and insulation. Deliberately lengthening routes does not create spending money or automatically improve sales. This responds to the reference's relationship between circulation, noise, and customer mix.[14]

# 05 / People, tenant demand, and satisfaction

## Who lives and moves in the tower

The simulation distinguishes permanent residents, office workers, hotel guests, outside visitors, and tower employees. Each person has a stable identity, a current location, a home or origin, a destination, a schedule, transport permissions, patience, and relevant needs. People inside rooms remain part of the simulation even when their sprites are not drawn.

Typical schedules create directional traffic: workers arrive around 08:00-10:00, seek lunch around 12:00-14:00, and leave around 17:00-19:00. Residents may leave for external jobs, work in this tower, shop, and return home. Hospitality and entertainment introduce evening and weekend demand. Arrival times vary within windows rather than spawning everyone on one tick.

A resident who works inside the tower is one person with two roles, not two duplicated agents. Visitor budgets limit discretionary purchases. Selecting a person exposes the current journey and recent experiences without requiring the player to micromanage them.

The full game adds household links, school attendance, service appointments, leisure preferences, and named/favorited-person inspection. Occupation, interests, schedule, spending budget, and accessibility needs are independent attributes; do not reproduce rigid gender or nationality stereotypes from older simulations. Illness is only an abstract, non-graphic simulation state that can interrupt a schedule and create a medical-center visit. It is not a medical model.

## Demand is finite

The selected location supplies a finite demand profile; scenario and difficulty settings modify it. The profile defines cohort mix, arrival windows, booking patterns, and price sensitivity for this fictional scenario, not traits assigned by nationality. Together these settings provide a changing pool of potential households, businesses, visitors, and hotel bookings. Building a room creates supply, not a customer. Potential tenants evaluate access, total price, surrounding services, room quality, and tower reputation before selecting an available unit. At Landmark, scenario-defined international source markets and event demand become available; Global Icon improves reach and appeal without creating unlimited arrivals.

Vacancies compete for the same demand pool. Similar businesses can cannibalize one another. Tenants receive daily service evaluations, but new rent offers take effect at lease renewal rather than retroactively changing an agreed contract. The initial lease period is seven game days.

## Needs and satisfaction

For the prototype, each relevant need is scored from 0 to 100. An office worker's daily score initially weights access reliability at 35%, journey quality at 25%, food/restroom access at 15%, environmental quality at 15%, and perceived value at 10%. Other cohorts use different weights: residents care more about quietness, hotel guests about room readiness, and shoppers about queues and choice.

Scores are smoothed over several days. A poor trip creates a visible complaint; persistent problems create a departure warning. The standard warning gives two game days to respond before a dissatisfied tenant can end its lease. Severe closure or access failure may stop operations sooner, with its own explicit reason.

No overall average may conceal a failing floor or cohort. The dashboard therefore shows satisfaction by tenant type, floor range, and individual lease, with the three largest negative contributors.

Unserved trips and abandoned purchases are counted explicitly. A stranded person cannot silently disappear or be teleported to a destination to protect the tower's statistics.

# 06 / Elevators and passenger routing

## Transport types and their trade-offs

**Stairs** are inexpensive, always available when connected, and suitable for short journeys. Travel initially takes two game minutes per floor, with a fatigue penalty that rises with distance. People who need step-free access do not consider stair edges.

**Standard elevators** begin with eight-person cars, one floor per game minute, and two game minutes of dwell time per stop. Each MVP shaft contains one car. Several adjacent shafts can form a bank, sharing call assignment but not physical shaft space.

**Express elevators** are a full-game feature with larger footprints, higher operating costs, and sparse stops. An initial design uses 16 passengers, two floors per game minute, and three game minutes per stop. Local banks connect express destinations to nearby tenant floors.

**Escalators and service elevators** are committed full-game systems. Escalators handle short public journeys; maintenance/freight services route housekeeping, supplies, and waste separately from visitor traffic. Full-game local, deluxe, and large/express bank variants have explicit capacity, range, stopping, comfort, and machinery requirements. The new bank controls are specified in Section 19; numerical reference limits do not silently replace the MVP balance.

## Passenger routing

Navigation uses a graph of room entrances, corridor junctions, stair links, elevator landings, and external exits. An elevator edge is usable only when that service stops at both required landings, or when a valid transfer connects services.

Route selection minimizes generalized journey cost: walking time + predicted waiting time + riding time + transfer inconvenience + personal stair-fatigue cost. The predicted arrival time includes only elapsed travel and waiting, not subjective preference penalties.

The MVP uses simple predicted waits and stable shortest-path selection. The full version estimates waiting from recent bank demand and car state. People reconsider a route when access changes or when an alternative becomes materially better; a switching threshold prevents crowds from oscillating between banks.

## Dispatch behavior

An MVP car continues serving compatible requests in its current direction, then reverses when no useful requests remain ahead. Within a bank, calls are assigned using predicted pickup time, available capacity, and direction. Old requests gain priority so quieter floors cannot starve indefinitely.

A full car leaves waiting passengers in a real queue. It does not count them as boarded. A car with a fault closes its route edges, retains the identity and state of anyone inside, and resolves passengers through the repair/recovery system.

Player controls initially cover served floors, bank membership, car count, and taking a car out of service. Timetabled parking floors and advanced dispatch policies are later upgrades, not prerequisites for understanding the first elevator.

Full-game controls add time-of-day car allocation, standby floors, grouped calls, and room/staff access policies. A bank may have several cars, each assigned a separate logical shaft lane. Compact cutaway presentation can show a depth-stacked bank, but cars never occupy the same logical shaft. Show car count and lane identity on selection, avoiding misleading decorative cars. Preserve the MVP's one-car-per-shaft representation until bank management is proven.

Subway connections are available only in the eligible locations and on the compatible underground sites defined in Section 11. Together with parking entries and Hawaii-only docks on compatible waterfront sites, they connect external arrival queues to the indoor route graph. They do not teleport visitors into rooms or generate unlimited population. Each person retains one identity when changing modes. Service agreements can alter arrival timing and capacity within the finite market; the tower must provide adequate concourse and elevator capacity. Rank alone does not make a city or site subway-compatible.

# 07 / Transport diagnostics and a worked capacity check

## Information needed to make good decisions

The elevator inspector displays car occupancy, current direction, assigned stops, maintenance status, served floors, and operating cost. The bank inspector adds arriving passengers per game hour, completed journeys, abandoned journeys, and the distribution of waiting times.

The primary transport overlay colors landings by queue pressure and shows route arrows on selection. An origin-destination view explains which floor pairs generate demand. A bottleneck alert names the service and affected passengers: “Bank A cannot clear the morning arrivals for floors 10-19.”

Mean and 90th-percentile waiting times describe completed journeys over a stated reporting period. The 90th percentile is the value that 90% of those journeys do not exceed. Unserved and abandoned journeys are displayed separately and also affect progression, preventing the player from improving averages merely by refusing difficult trips.

## Illustrative capacity calculation

Assume 120 passengers arrive over 120 game minutes. Average arrival demand is therefore one passenger per game minute. A car holds eight people and takes an observed 20 game minutes for a representative round trip, including its stops.

**Approximate capacity per car = 8 / 20 = 0.4 passengers per game minute.**

Using an initial planning limit of 80% average utilization, the rough car requirement is ceil(1 / (0.4 × 0.8)), or four cars. If zoning shortens the observed cycle to 12 game minutes, approximate capacity rises to 0.67 per car; the same planning calculation suggests two cars.

This is a teaching estimate, not a guaranteed queue prediction. Uneven arrivals, intermediate stops, transfer demand, boarding order, and directional traffic still require an actual simulated rush-hour test. Forecasts should show these limitations.

## Example strategic redesign

A tall tower originally sends every journey through one all-stop bank. The player instead creates a lower local zone, a middle local zone, and an upper neighborhood reached through a sky lobby. Food and restrooms near that lobby reduce unnecessary return journeys to ground level.

The redesign sacrifices some revenue-producing area and requires more infrastructure. It may nevertheless improve reliable access enough to retain tenants and serve more customers. The game should compare those costs with observed service gains, rather than declaring zoning automatically superior.

## MVP boundary

Basic bank queues, served-floor controls, mean waits, unserved trips, and a route overlay belong in the MVP. Express transfers, percentile charts, detailed forecasts, and policy comparisons are full-game features. The simulation must preserve the underlying journey records from the start so these diagnostics can be added without rewriting passenger logic.

Full-game diagnostics add reception assignments, service-only routes, corridor noise, retail catchments, external-arrival queues, and wing-to-wing trips. Every facility inspector exposes the exact missing opening condition, including a disconnected waste route, full parking allocation, absent hotel reception, or blocked event exit. The player can follow a complaint from a guest or shop to the responsible route and department.

# 08 / Economy and daily settlement

## Ownership and money flows

The player receives recurring rent from occupied offices and apartments, transaction revenue from tower-operated businesses, and later hotel-night and attraction revenue. All locations use the same fictional credits. Location-specific site, construction, wage, and operating-cost modifiers are displayed before play; the worked values below remain the neutral reference balance, not real local prices or exchange rates. Office workers' salaries belong to their employers and are not a tower expense. Tower maintenance, cleaning, security, and hospitality staff are the player's responsibility.

Each sale consumes the corresponding stock cost once. Café customers are constrained by demand, seats, service time, opening hours, route access, and their remaining budget. Rooms that are closed, unleased, or unable to deliver their service do not produce their normal revenue.

The MVP recognizes and settles recurring income and running costs each day, with transaction sales recorded when completed. Every posting has an identity so that saving around midnight cannot duplicate income. Rent changes apply to new or renewed leases; changing the price field does not rewrite past revenue.

**Operating result = earned revenue - consumables - wages - upkeep - utilities.**

**Cash change = cash collected - running payments - construction - debt interest - principal repayments + new borrowing + eligible sale proceeds.**

Loans are outside the MVP. When introduced, each loan has a visible principal, interest schedule, repayment term, and total remaining obligation. Borrowing is cash inflow, not operating revenue; principal repayment is cash outflow, not an operating expense.

## Worked daily example

| Item | Credits |
|---|---:|
| Six occupied offices at 1,800/day | 10,800 |
| Four occupied apartments at 900/day | 3,600 |
| Café: 80 completed sales at 12 | 960 |
| Total earned revenue | 15,360 |
| Café stock consumed at 4 per sale | (320) |
| Tower and hospitality wages | (3,500) |
| Upkeep | (2,200) |
| Utilities | (1,800) |
| Operating result | 7,540 |
| Loan interest and principal, full-game example | (1,200) |
| New construction | (12,000) |
| Net cash change | (5,660) |

The example assumes same-day collection and payment. Opening cash of 60,000 therefore becomes 54,340 even though operations were profitable. The finance screen must make that distinction obvious. The 80 café sales are an illustrative outcome, not guaranteed demand.

## Additional revenue models and cash obligations

**Sold housing.** Full-game condos and for-sale homes receive a one-time purchase payment. The default fictional contract also creates a disclosed buyback obligation when the household leaves or the player removes the unit. Track the obligation, the original buyer, and its settlement ID. Do not count the purchase as recurring operating income or use it to satisfy positive-operating-day rank gates. A reserve forecast shows the effect of several simultaneous departures. This is a game economy contract inspired by the reference, not real property law or accounting advice.[15]

**Operated businesses.** Shop sales, food transactions, cinema tickets, service appointments, parking fees, and event admissions post only when a customer actually receives the promised service. Menu, stock, staffing, licensing, and operating costs are charged through explicit accounts. Visitor money cannot be spent twice across a chain of destinations. Concessions can use the same business interface without inventing a second unrelated economy.

**Advertising and programs.** Exterior advertising has a finite contract term, physical placement, campaign identity, and renewal state. Cinema and event programs have scheduling, audience appeal, and defined costs. An expired ad or cancelled show cannot continue generating revenue. Forecast income is distinct from earned revenue and collected cash.

**Financial periods.** Keep the project's 24-hour day and daily operating report. Full-game contracts may collect or pay on a longer interval, stored as game-day schedules. Accrue earned operating revenue and consumed costs to the day they belong to, and settle cash once at the contractual due time. Show upcoming settlements. The original compressed calendar and currency amounts are reference observations, not imported balance. Money from borrowing, refundable condo purchases, or one-off discoveries cannot mask operating losses.

## Pressure and recovery

Finite demand, fixed operating costs, renewal risk, maintenance, and transport space prevent unlimited expansion. A cash warning appears before insolvency. Construction requires available funds. If operating payments keep the balance negative for two consecutive daily settlements, standard mode ends in insolvency; relaxed mode pauses expansion and permits restructuring instead.

# 09 / Operations, utilities, and events

## Maintenance and staffing

The MVP represents maintenance and cleaning through department capacity, assigned coverage, workload, and wages. It does not yet require every janitor to be an individually routed employee. Reachability still matters: a disconnected floor cannot receive normal coverage.

Elevator condition declines with use and improves through maintenance. The player can pay for preventive service or accept higher breakdown exposure. Repairs create visible work orders with a cause, assigned capacity, expected completion, and affected rooms. A fault is not an unexplained timer that disappears when clicked.

The full game introduces shifts, routed staff jobs, hotel housekeeping, service lifts, and competing maintenance priorities. A hotel room can become unready because cleaning is late, linking transport and staffing to revenue. Luxury operations add published service promises, concierge coverage, and deadline-tracked room-service requests. The Rank 7 assessment uses these normal work orders rather than a separate hospitality minigame.

## Utilities without pipe-drawing

Utility rooms contribute to a connected building network with visible capacity and demand. The MVP models electricity only. Opening more rooms or installing more elevator cars can exceed capacity; the player receives an advance warning and can choose which nonessential rooms to close temporarily.

The full game now commits to waste collection and electricity expansion, including capacity upgrades and outage recovery. Water, cooling, and backup power remain additional project systems to validate after those reference loops are working. These should create useful service-floor decisions, not require manually routing a pipe to every apartment. Temporary outages identify their origin and duration.

## Event design

Events should amplify existing systems. Each event definition contains a trigger, warning, duration, impacted services, available responses, cooldown, and outcome measures. Difficulty can alter frequency and recovery cost, but should not hide the cause. Location profiles may weight existing event types and arrival patterns. An event is eligible only when its required room and recovery systems exist; a setting does not implicitly add disasters, climate simulation, or new business systems.

An elevator fault is the MVP event. Maintenance condition affects its likelihood, a warning appears when condition is poor, and service capacity determines repair progress. Basic prevention and recovery must exist before faults can occur.

Full-game events include a conference visitor surge, a large tenant's expansion request, a temporary external utility shortage, an inspection, and a reputation-sensitive VIP booking. Fire incidents and abstract security/bomb-threat incidents are now part of the full-game reference scope. They require tested prevention, emergency routing, responder capacity, repair, and recovery before activation. Relaxed and custom play can disable severe incidents; standard challenges disclose them before starting. They remain outside the first MVP.

## Expanded service and incident scope

Hotel rooms are explicitly linked to one reception and one housekeeping assignment. Store work orders for dirty rooms, guest requests, stocking, and garbage pickup. Service employees must be able to reach their jobs through permitted routes. If capacity is pooled for an intermediate prototype, display that abstraction rather than claiming a fully routed service model.

Security, a medical center, and school provision are operating facilities, not decorative happiness bonuses. Their capacity, reachability, opening hours, and queues affect the people who need them. Parking bays require their management/entry facility. Waste storage requires reachable disposal capacity and a collection schedule. A power upgrade must be available before a newly unlocked facility can demand it.

A fire or security alert has a discoverable incident record, impacted area, abstract response actions, closure state, and recovery costs. Fire can damage rooms and interrupt services without simulating structural collapse. Security incidents focus on detection, evacuation, calling responders, resolving the alert, and restoring operations; no operational weapon instructions or criminal planning are modeled. Off-site high-rise response is a dispatch service, not a mandatory new aircraft-control game.

Occasional excavation discoveries are finite, seeded, and awarded once per site record. Story objectives and seasonal collections are driven by the scenario system. Neither discoveries nor secret cheats are required to keep a normally operated tower solvent. Public debug tools remain separate from standard achievements.

## Fairness rules

The opening tutorial protects essential infrastructure while teaching its recovery mechanics. A new severe event cannot overlap an unresolved tutorial event. Pausing is always available, major closures can auto-pause, and an event log explains the sequence that led to the problem.

Relocation or emergency recovery must retain each person's identity and record the interrupted journey. No event may erase passengers, generate duplicate compensation, or bypass a closed route without an explicitly modeled recovery transition.

# 10 / Progression, objectives, and the endgame

## Development permits and tower prestige

Progression now contains seven ranks. Ranks 1-5 establish a capable landmark tower; Rank 6 earns worldwide recognition; Rank 7 delivers a seven-star hotel experience. Content and permit unlocks are permanent. Later service problems reduce current appeal and the displayed operating rating, not previously earned tools or achievement history.

Committed population counts unique residents and leased office workers, plus the rolling seven-day average of occupied hotel beds. A resident working in the tower is counted once. Short-stay shoppers and repeated entries do not inflate the population gate.

Every rank above Local requires at least 98% of intended service journeys to finish successfully each day, with stricter targets at Ranks 6-7. Unreachable and abandoned trips remain in the denominator. Only independently cancelled activities before a trip request are excluded, with a logged reason.

| Rank | Population / quality gate | Above-ground permit | Main unlock |
|---|---|---:|---|
| 1. Local | Starting rank | 10 levels | Offices, apartments, café, basic services |
| 2. Established | 60 people; satisfaction 60+; two positive operating days | 20 levels | Larger leases and utility upgrades |
| 3. District | 250 people; satisfaction 65+; four positive days; mean wait ≤8 game min | 40 levels | Hotels, express lifts, sky lobbies |
| 4. Metropolitan | 1,000 people; satisfaction 75+; seven positive days; mean wait ≤8 | 70 levels | Conference and advanced leisure content |
| 5. Landmark | 2,500 people; satisfaction 80+; seven positive days; landmark milestone | 250 levels | Landmark recognition; international opportunities |
| 6. Global Icon | Landmark held; worldwide reach; satisfaction 85+; seven-day quality test | 250 levels | Global prestige, international demand, luxury hotel facilities |
| 7. Seven-Star Destination | Global Icon held; guest satisfaction 95+; fourteen-day luxury test and assessment | 250 levels | Seven-star accolade, signature cosmetics, elite guest demand |

Daily quality and operating-result requirements must hold over the same consecutive window. Landmark unlocks the full 250-floor permit. Ranks 6-7 retain that cap and the 2,500 population baseline; neither requires building to full height. A hotel-focused scenario may declare an adjusted population gate before play. Basement permits remain scenario-specific. All new thresholds are initial playtest assumptions. Each standard location must offer attainable routes to all seven ranks, including qualifying international demand and hotel bookings. A location suggests a specialization but does not lock room families or reserve Seven-Star Destination for one city.

Rank gates assess the entire connected development, not a hand-picked wing. Reference-style VIP visits and rooftop final venues are integrated as visible milestones within Ranks 3-5; they do not replace Global Icon or the seven-star assessment. Landmark venues are obtainable at Rank 4 or earlier where a scenario requires one for Rank 5. Basic medical, security, school, service-lift, and electricity support unlock no later than the facilities that depend on them. A full-game unlock outline appears in Section 18.

## Rank 6 / Global Icon

**Player fantasy.** The building is known beyond its city and country. International guests, businesses, and event organizers choose it as a destination. A commercial, leisure, hospitality, or mixed-use tower can earn this rank; a hotel is not compulsory.

**Worldwide reach.** Within the latest fourteen game days, serve at least 50 distinct visitors from each of three international source markets. These markets are scenario-defined origin groups. Count a person's source market once per window, not every entrance or purchase. The same window must contain three successful international events spanning at least two event types.

**Successful showcases.** A conference, cultural showcase, or observation-deck event qualifies when it serves at least 50 attendees, reaches attendee satisfaction of 90+, completes at least 98% of requested event journeys, and fulfills its advertised program. Count each event ID once. Failures explain the unmet condition; repeating a save or renaming an event cannot generate another success.

**Operating standard.** Maintain tower satisfaction of 85+, at least 99% successful service journeys, a mean completed elevator wait of no more than six game minutes, and a positive tower operating result on each of seven consecutive days. Keep the population baseline throughout that window. Reach and event conditions must also pass at the final evaluation.

**Available before qualification.** Landmark rank opens international visitor demand and event contracts that use existing conference, attraction, and leisure facilities. The scenario must supply attainable demand and eligible events; the player does not need to earn Global Icon before its requirements can be attempted.

**Unlocks and pressure.** Recognition broadens the finite pool of international tenants, visitors, and bookings. It also unlocks premium hotel-room and signature-suite upgrades, upgraded reception, concierge and room-service departments, fine dining, a spa, and a guest lounge. These form the preparation tier for Rank 7. Premium demand brings higher expectations and operating costs, not guaranteed occupancy or automatic profit.

## Objectives and specialization

Objectives continue to reward outcomes: fewer abandoned trips, stable occupancy during renovation, reliable event service, and retained tenants. Existing scenarios may conclude at Landmark; Global Icon provides a further goal across several specializations. Seven-Star Destination is an optional hospitality endgame, not a hidden requirement for residential or office scenarios. Sandbox retains free continuation without a mandatory victory condition.

## Rank 7 / Seven-Star Destination

**Player fantasy.** Operate an exceptional luxury hotel inside the tower, where the entire stay feels coordinated: arrival, reception, room readiness, dining, relaxation, staff response, and departure. “Seven-star” is the game's own fictional prestige accolade, not an external certification system.

**Preparation.** Hold Global Icon and operate premium hotel rooms and signature suites, upgraded reception, concierge and room service, fine dining, a spa, and a guest lounge. Concierge and room service require round-the-clock shift coverage; other facilities must deliver their published hours. Service-lift capacity, housekeeping, quietness, and reliable utilities must support these promises. All required facilities are obtainable at Rank 6 or earlier.

**Fourteen-day quality window.** Maintain tower satisfaction of 90+, hotel-guest satisfaction of 95+, at least 70% occupancy across all operating hotel rooms, and positive tower and hotel-department operating results on each of fourteen consecutive days. Retain the population baseline. Record at least 100 distinct completed guest stays in that window, so a nearly empty showcase hotel cannot qualify.

**A complete guest journey.** Each day, complete at least 99% of tower service journeys and 99.5% of hotel-guest journeys. Hotel elevator waits must have a 90th percentile of no more than five game minutes. At least 99% of arriving bookings must have their room ready by the promised check-in time, and at least 95% of due housekeeping and guest-service requests must meet their stated deadline. Missing, rejected, and overdue requests count as failures, not exclusions.

**VIP experience and assessment.** Complete three distinct VIP stays within the window, each with satisfaction of 95+ and all accepted service commitments fulfilled. Then request the final hospitality assessment. It checks the same visible records and facility dependencies, has no hidden random score, and fails while a critical access, utility, or service outage remains unresolved. Failure names the exact cause and permits a retry.

**Measurement safeguards.** The assessment covers the whole operating hotel, not selected suites. Empty daily samples cannot pass a metric. A failed daily threshold resets the consecutive-day streak; event and stay counts use their stated rolling windows. Hotel operating profit includes wages, supplies, utilities, and an explicit allocation of shared service costs. Construction spending remains separate from operating performance.

**Reward and continued play.** Award the seven-star badge, a signature architectural trim set, a ceremony, and access to a small finite pool of elite bookings. The award records mastery; it does not exempt the hotel from running costs or guest expectations. Earned rank and tools remain, while current guest demand and service standing can fall if standards slip.

The extended finale celebrates a globally recognized tower delivering a complete luxury stay. Its scorecard includes guest outcomes, transport reliability, tenant retention, and financial sustainability. The player can continue operating after the assessment; reaching Rank 7 does not end the simulation.

# 11 / Locations, modes, and scenarios

## Choose where to build

**Confirmed feature: choose the tower's location before starting a new game.** The full-game roster contains Tokyo, Osaka, Seoul, Dubai, Abu Dhabi, New York, Shanghai, Hong Kong, Beijing, Las Vegas, San Francisco, Chicago, and Hawaii. The player builds on a fictional parcel inspired by the selected setting, not a surveyed real address.

The requested name “Abu Dubai” is interpreted as **Abu Dhabi**, kept separate from Dubai; the naming reference is the official destination site.[10] **Hawaii** is presented as a regional destination with a fictional coastal site, rather than a city name. Its exact island or district is a later content decision.

## Location, scenario, and difficulty are separate

A **location** supplies atmosphere, a starting market, site options, and published cost modifiers. A **scenario** supplies objectives, starting conditions, restrictions, and a declared finale. **Difficulty** controls financial pressure and tolerance for operational problems. The same setting can support different tower strategies and more than one compatible scenario.

Civic Center, Narrow Lot, Station Quarter, Harbor Retreat, and Second Chance become reusable scenario templates, not replacements for the location roster. Only validated location/scenario combinations appear as playable. The complete roster is a full-game content target; the MVP still uses one neutral Civic Center reference site.

## New-tower setup

**Choose mode → choose location → choose a compatible site/scenario → choose difficulty and seed → review conditions → start building.** All 13 completed locations are selectable in normal full-game new-tower setup; no previous rank or online account is required to choose a destination.

Each location card shows its name, pixel-art preview, suggested play style, site width, demand mix, arrival peaks, cost modifiers, and supported scenarios. The final summary shows effective starting cash, available permits, basement allowance, scenario goal, enabled events, and every non-neutral modifier. Difficulty is a separate control, not a hidden city rating. Changing a selection refreshes the summary before confirmation. Subway availability and the selected plot's connection status are separate fields. A city with a subway does not guarantee that every plot can connect to it. Show dock eligibility separately: Hawaii only, subject to waterfront access and Rank 4.

## Shared progression and limits

Every standard location supports the same seven ranks and the 250-floor above-ground cap, including ground level, with up to ten separately permitted basement levels. Landmark unlocks full height; Ranks 6-7 remain focused on worldwide recognition and the seven-star hotel experience. Fictional challenge permits may be lower, but the location alone never imposes a hidden height restriction. These are game rules, not claims about local planning permission.

All standard profiles retain viable office, residential, commercial, and hospitality demand. Their starting emphasis changes opportunities and pressure, not the core room catalog. Special infrastructure requires the appropriate location capability and a visible physical site trait: an operating subway network plus an underground connection node for a subway, or the Hawaii location plus compatible waterfront access for a dock. Such traits never block a rank; equivalent arrival and landmark paths remain available. Each must support Rank 6's source markets and events and Rank 7's hotel volume. Rewards, service definitions, elevator capacities, and floor indexing remain consistent across locations.

## Location roster / 01-07

**The following are proposed gameplay profiles, not economic, legal, or demographic descriptions of the real places.** Strengths describe scenario demand to be tuned, not guaranteed profits. Every profile must support multiple viable layouts.

| Location | Proposed demand focus | Signature management challenge |
|---|---|---|
| Tokyo | Offices, compact apartments, and commuter-facing shops | Concentrated morning arrivals on a compact plot. Place everyday services close to work floors and preserve shaft capacity. |
| Osaka | Shops, restaurants, and mixed-use neighborhoods | Strong lunch and evening trade. Balance customer turnover and competing businesses without disturbing homes. |
| Seoul | Offices, retail, and evening leisure | Office departures overlap leisure arrivals. Split traffic and align service shifts instead of relying on one daily rush. |
| Dubai | Premium hotels, luxury shopping, and attractions | Batch visitor arrivals and demanding hotel service. Support guest circulation and visible utility costs before expanding premium capacity. |
| Abu Dhabi | Premium residences, business stays, and cultural events | Event crowds share the tower with quiet residential and guest areas. Separate circulation while maintaining service quality. |
| New York | Offices, apartments, visitor shopping, and observation demand | A high-cost site profile with limited rentable frontage. Reconcile commuter peaks, visitor access, and infrastructure spending. |
| Shanghai | Commercial tenants, exhibitions, and business hotels | Large groups and office demand compete at transfer floors. Coordinate event windows, check-in, and express/local service. |

These emphases use the shared room and transport systems. A luxury profile does not grant hotel rooms before their normal unlock, and an event profile cannot schedule an unsupported event. Starter demand always supports the basic office, apartment, and café loop.

## Location roster / 08-13

| Location | Proposed demand focus | Signature management challenge |
|---|---|---|
| Hong Kong | Compact homes, offices, and stacked retail | A narrow-frontage profile makes every shaft and service floor expensive in lost room space. Solve vertical zoning rather than overfilling the site. |
| Beijing | Corporate offices, conference groups, and business stays | Scheduled delegations create group check-ins and event exits. Protect normal tenant access while serving the same-day peaks. |
| Las Vegas | Hotels, shows, dining, and late-night attractions | Evening surges create opposing guest, visitor, and staff journeys. Maintain housekeeping and quiet rooms through changing shifts. |
| San Francisco | Smaller offices, apartments, cafés, and local shops | A compact-site profile with changing weekday and weekend demand. Diversify tenants and avoid idle services between peaks. |
| Chicago | Offices, conferences, and mixed-use residences | Conference arrivals collide with commuter and lunch traffic. Separate public event flows from local tenant journeys. |
| Hawaii | Resort hotels, longer guest stays, dining, and leisure | Group arrivals and departures create room-turnover pressure. The Hawaii-only dock adds boat-arrival peaks; coordinate reception, housekeeping, and elevators. |

Las Vegas uses show, dining, and hospitality systems; gambling rooms are not being labeled Tower II features without verified evidence. The city name alone does not introduce a separate gambling economy. Hawaii's seasonal demand is an authored game cycle, not live tourism or weather data. Location profiles do not introduce structural hazards or real regulatory simulations.

## Subway availability by location

**Confirmed rule: subway connections belong only in locations that actually have an operating subway network.** This version uses the transport evidence reviewed on 27 September 2026. For this facility, subway means urban passenger rail with an underground section that a compatible plot can connect to. A mixed underground/elevated network qualifies; an entirely above-ground railway, monorail, road tunnel, or planned line does not qualify by itself. Real names identify the setting, not a licensed reproduction of a network.

| Location | Subway | Network evidence and implementation distinction |
|---|---|---|
| Tokyo | Eligible | Tokyo Metro subway network; connected sites only. [24] |
| Osaka | Eligible | Osaka Metro subway network; connected sites only. [25] |
| Seoul | Eligible | Operating subway network; underground connections only. [26] |
| Dubai | Eligible | Dubai Metro; an eligible underground segment is required. [27] |
| Abu Dhabi | Disabled | No operating subway verified in reviewed official services. [36][37] |
| New York | Eligible | New York City Subway; connected underground sites only. [28] |
| Shanghai | Eligible | Shanghai Metro; urban metro connection required. [29] |
| Hong Kong | Eligible | MTR urban rail; a compatible underground node is required. [30] |
| Beijing | Eligible | Operating subway network; connected underground sites only. [31] |
| Las Vegas | Disabled | Monorail service is not an underground subway. [34] |
| San Francisco | Eligible | Muni Metro includes the Central Subway; connected sites only. [32] |
| Chicago | Eligible | CTA has subway, elevated, and surface sections. [33] |
| Hawaii | Disabled | Skyline is above ground on Oahu, not an underground subway. [35] |

**Result: ten subway-eligible locations and three disabled locations.** Eligibility is not a factual claim that any specific real building has a station beneath it. The game uses fictional plots; each eligible location must offer at least one validated subway-compatible site, while other plots may lack a connection. The Abu Dhabi exclusion is the conservative result of the official-service check, not a claim that no rail proposal or national rail service exists.

**Build and opening requirements.** Keep the existing Rank 4 unlock. A subway facility also needs a tagged underground connection node, a footprint within the site's permitted basement depth, construction funds, and a valid transit agreement. Opening requires public and step-free access, power, operating capacity, and working exits. All missing conditions are listed before payment. The node's depth and footprint are authored game values, not surveyed engineering dimensions.

**Other transport stays distinct.** Surface-arriving bus, taxi, shuttle, and off-site rail passengers can feed the ordinary ground-entry system. This change does not add placeable monorail or elevated-rail facilities. A later above-ground connection would need its own definition, matching plot, and artwork; Honolulu-specific rail must not appear on an unspecified island. Unlimited money, rank unlocks, and neutralized cost modifiers do not override subway geography.

**No progression penalty.** Every standard profile must still support all seven ranks without a subway requirement. Non-subway locations and unconnected plots receive viable ground-arrival capacity and finite demand; only compatible waterfront plots in Hawaii may also use docks. A subway-specific Station Quarter objective is offered only on a validated connected site. A non-rail commuter scenario must be labeled accordingly, not start with a fictional subway.

## Dock availability / Hawaii only

**Confirmed rule: the boat dock / waterfront arrival terminal is exclusive to Hawaii.** Tokyo, Osaka, Seoul, Dubai, Abu Dhabi, New York, Shanghai, Hong Kong, Beijing, Las Vegas, San Francisco, and Chicago cannot build or operate it, even on waterfront plots. This is a gameplay restriction, not a statement about real-world harbors.

**Availability is not automatic construction.** Retain the existing Rank 4 unlock. A Hawaii site also needs a designated waterfront connection, a valid terminal footprint, funds, and a connection to public circulation. Opening requires the necessary access, exits, power, maintenance, and an active boat-arrival service. Provide at least one dock-compatible Hawaii site and disclose its connection before play.

**Mode and progression rules.** Apply Hawaii exclusivity in career, sandbox, and challenges. Unlimited money, rank overrides, cosmetic waterfronts, and neutralized modifiers cannot bypass it. Dock-specific objectives are offered only on compatible Hawaii sites. All seven ranks remain attainable without a dock, including in Hawaii; other locations use eligible subways and/or ground arrivals rather than an invented substitute dock.

## Applying location profiles

All profiles use shared data definitions. Apply each location, scenario, and difficulty modifier once; show the composed result in setup and relevant inspectors. Demand remains finite, operating costs remain visible, and scenario seeds reproduce the same supported-build starting conditions. Exact coefficients, widths, and peak sizes remain playtest decisions.

The chosen location is fixed for the save. Selecting another destination creates a separate development with its own finances, tenants, and progression. Connected wings and skybridges belong to the same site; they are not separate remotely managed properties. Free-play preferences do not silently overwrite an active career. Existing neutral saves retain their reference profile when migrated; no city is assigned retroactively.

## Game modes and scenario templates

**Guided career** is the primary mode. Choose a location and compatible scenario, develop the site, earn permits, and complete its declared finale. An introductory scenario may finish at Landmark; extended goals continue to Global Icon and optionally Seven-Star Destination. Each standard location receives a complete viable career setup before the full roster is considered finished.

**Sandbox** offers the same location roster, configurable funds, demand, events, permits, and optional unlimited money. It can neutralize gameplay modifiers while retaining a destination's visual theme; the effective profile is labeled Custom. Infinite money does not remove service or traffic problems unless those systems are separately disabled.

**Challenge scenarios** add authored constraints to a compatible location. A scenario can start with an existing tower, restricted frontage, debt, or a visitor surge. Dependency checks prevent selecting templates that require unavailable mechanics.

| Scenario template | Main constraint | Distinctive objective |
|---|---|---|
| Civic Center | Balanced, forgiving demand | Build a reliable mixed-use tower. The neutral version remains the MVP reference. |
| Narrow Lot | Limited frontage | Grow while preserving transport capacity. |
| Station Quarter | Strong commuter peaks | Clear arrivals without starving upper floors. |
| Harbor Retreat | Hotel demand and booking cycles | Sustain guest service through peaks and quiet periods. |
| Second Chance | Existing debt, poor layout, dissatisfied tenants | Restore cash flow and retain tenants. |

Templates use fictional conditions. A waterfront template needs a compatible site; any template requiring a dock is restricted to a dock-compatible Hawaii site. Waterfront scenery elsewhere does not enable boat arrivals. Hotel or debt scenarios wait for those systems. Not every template must exist in every location. The selection screen explains unavailable combinations rather than starting an invalid game.

Reference expansion concepts are adapted as optional story templates within the existing roster: a monument-district development, a broadcast-tower mystery, a station-event response, construction-dependent landmark variants, and a seasonal gift-collection story. A waterfall/underground visitor template retains Kegon-style spatial pressure without adding a fourteenth selectable city or copying that map. Detailed room-level Towerkit parity remains tracked in Section 20. All plots, characters, puzzles, and artwork must be original.

## Difficulty and replayability

Relaxed mode provides more starting cash, gentler renewal pressure, slower deterioration, and restructuring instead of forced insolvency. Standard uses reference difficulty; Expert narrows margins and raises service pressure. Location modifiers remain separately visible. No setting secretly changes elevator capacity or the meaning of a displayed metric.

Seeds vary demand composition, tenant names, arrival windows, and eligible noncritical events without changing the construction rules. A post-release scenario editor may expose location and scenario data. Online challenges, competitive leaderboards, and cloud dependencies remain outside scope; location selection and complete core play work offline.

# 12 / Interface, feedback, and accessibility

## Location-selection interface

Use searchable location cards and a keyboard-accessible list; a decorative map is optional, never the only selection method. Each card previews the detailed cutaway art style and names its scenario emphasis. Show compatible scenarios, effective modifiers, seed, and goals before commitment. The active location and scenario remain visible in pause and save/load menus. World previews are cosmetic and do not create a second running simulation. Show distinct subway statuses: unavailable in this location, no underground connection on this plot, locked until Rank 4, missing construction/opening requirements, and operational. Selecting an unavailable entry explains the reason instead of accepting an invalid placement. For docks, show "Hawaii only" outside Hawaii; within Hawaii, distinguish missing waterfront access, the Rank 4 lock, unmet opening requirements, and operational status.

## Main screen hierarchy

The center of the screen is the detailed pixel-art tower cutaway, shown from a fixed side-on viewpoint. A compact top bar shows cash, daily operating result, committed population, service rating, date, and speed. The build catalog sits on the left; a contextual inspector occupies the right; alerts and optional reports appear along the bottom.

Selecting a room opens its status, occupants, income or costs, service dependencies, and top complaints. Selecting a bank opens transport controls. Selecting a person shows the current destination and route.

Full-game inspectors also provide hotel-room assignment, reception load, staff work orders, store assortments and menus, cinema programs, advertising contracts, parking allocation, and school/medical coverage. A searchable build encyclopedia exposes every catalog entry, its prerequisites, and its role; locked rooms show the condition needed to obtain them. The default view favors the current decision rather than displaying every statistic at once.

## Three information layers

**Immediate:** a queue, a closed door icon, a full elevator, or an unavailable room. The world itself should indicate that something is wrong.

**Diagnostic:** a selected object's causes, affected people, graph, and relevant controls. “No power: connected demand exceeds supply by 12 units” is useful; “Bad room” is not.

**Strategic:** occupancy trends, cash flow, route demand, cohort satisfaction, and forecasts. The player can compare yesterday with today and inspect whether a change actually helped.

MVP overlays cover accessibility, elevator pressure, satisfaction, and electricity. Full-game overlays add noise, service coverage, detailed finances, and demand. A late-game prestige panel shows all seven ranks, permanent unlocks, current service standing, international reach, event records, and the seven-star checklist. Display sample sizes, consecutive-day streaks, and the exact cause of a failed requirement. Filters can isolate a floor range, tenant type, or bank.

## Building controls

The mouse places and selects objects. Dragging pans the view, the wheel zooms, and keyboard shortcuts access common tools. The initial bindings use Space for pause, number keys for speeds, Escape to cancel, and an explicit demolition tool rather than a dangerous default delete action. All bindings are remappable.

Floor copying, multi-floor selection, cost previews, blueprint undo, and a clear confirmation step reduce repetitive work.

Add wing filtering, a facade/advertising view, program renewal reminders, assignment painting for hotel/service zones, favorites for people and rooms, and a timeline for incidents and story objectives. The facade view is a presentation of the same development, never a second simulation. Batch changes list affected rooms before applying them. Alerts can jump directly to the cause; repeated alerts are grouped with a count rather than flooding the screen.

## Accessibility requirements

Text and interface scale independently of world zoom, keeping labels readable while the architectural pixel art retains its chosen scale. Statuses use icons, patterns, and words in addition to color. All warnings have persistent text equivalents; audio is supplementary. Reduced-motion controls remove camera shake and decorative movement without affecting simulation speed.

Tooltips support readable timing, financial changes use explicit signs, and charts expose exact values. Critical actions are reachable through keyboard navigation. The accessibility acceptance check includes the default view at 1920×1080 and a larger-text layout without clipped buttons or hidden totals.

# 13 / Art direction, sound, and content production

## Confirmed art direction

**Detailed 2D architectural cutaway pixel art.** Buildings are shown from a fixed side-on viewpoint, with modular rooms, semi-realistic furnishings, textured surfaces, and tiny inhabitants. The presentation should feel like a miniature, functioning building, with clearly readable floors and elevator routes.

This is the approved visual direction, not an unresolved choice of style. The desired feeling is an inhabited architectural model: practical rooms, believable proportions, and small everyday activities. Detail should reward close inspection without weakening the player's ability to understand and manage the whole tower.

## Camera and architectural geometry

The camera pans and zooms but never rotates or changes to an isometric view. Floor slabs stay horizontal, shafts stay vertical, and room modules align to the construction grid. Interiors may suggest shallow depth through drawn furniture surfaces and shading, but the building remains a 2D side-on cutaway rather than a 3D scene.

Maintain consistent floor heights, wall thicknesses, doorway positions, and inhabitant scale. Furniture must fit the room's function and proportions. Multi-floor architecture remains subject to the gameplay scope in Section 03; the art direction does not add atriums or structural simulation to the MVP.

## Rooms, materials, and lighting

Room purpose must be readable from furnishings and activity: desks and monitors identify offices; sofas, beds, and kitchen fittings identify apartments; counters, tables, and customers identify a café. Use modular wall, floor, window, furniture, and decoration sets, with variants that share the same mechanical room definition.

Wood grain, brick, concrete, carpet, metal, and glass are conveyed through deliberate pixel clusters and restrained texture. Avoid photographic textures, painterly blur, inconsistent pixel sizes, and oversized cartoon proportions. Texture enriches a surface without competing with people, doors, or route indicators.

Use warm occupied interiors against a quieter exterior palette, with room-specific accents. Day and night change exterior light, window patterns, and room activity without concealing queues or closures. Prefer authored shading and restrained lighting effects over visual effects that soften pixel edges. Backgrounds establish atmosphere but remain subordinate to the tower.

**Location kits.** Give each setting an original skyline/backdrop, street-edge treatment, material palette, signage set, and ambient mix. Use designed variations such as dense night-lit streets, restrained waterfront glass, or a coastal resort horizon; these are art briefs, not literal site surveys. Reuse room geometry and source-pixel scale across all 13 kits. Review place references and lettering before production; keep signage legible and avoid caricatures or unreviewed symbols. Weather remains decorative unless a separately tested system explicitly uses it. Subway platforms and underground concourses use underground-specific artwork only on valid connections. Elevated guideways, monorails, and ground-arrival entrances must remain visually distinct; a background train never grants an invisible subway service. Functional dock terminals and boarding animations belong to Hawaii only; decorative waterfronts or boats elsewhere never create a dock connection.

## Tiny inhabitants and visible activity

People are small but recognizable through silhouette, clothing, posture, and motion. Reusable actions include walking left and right, waiting, sitting, working, shopping, and cleaning. Palette and clothing variants create variety without requiring a unique animation set for every tenant.

At close range, everyday actions make the building feel inhabited. At management zoom, occupancy and queue patterns take priority. At overview scale, simplified activity marks and transport highlights replace detail that cannot be read. Cosmetic loops reflect valid simulation states; an animation must not invent a purchase, passenger, or completed task.

## Asset production and readability checks

**Shared asset scale.** Lock the source-pixel cell width, floor height, person height, door baseline, and furniture proportions in a small test scene before producing the room catalog. Exact pixel dimensions remain a production decision; the detailed architectural pixel-art style is already fixed.

**Layering and circulation.** Separate the city background, room shells, rear furnishings, inhabitants, foreground details, and diagnostic overlays. Furniture may overlap a seated person naturally, but must not conceal entrances or queues. The public corridor remains a separate logical route behind room frontages; route overlays must not imply that people walk through private leased rooms.

**Transport readability.** Give shafts clear edges, cars a distinct silhouette, and landings visible door positions. A selected bank shows its served floors, route, direction, and waiting counts. Keep floor labels and passenger counts in the interface rather than embedding critical text in tiny sprites. Decorative shaft details must not resemble extra cars or served landings.

**Pixel integrity and zoom.** Author and export at a consistent source scale. Use nearest-neighbor sampling and integer enlargement at the primary pixel-perfect zoom levels. Other overview scales require a tested simplified presentation, not a promise of perfectly preserved source pixels at every fractional zoom. UI text scales independently of the world. Godot implementation is specified in Section 14.[5][6]

**Validation.** Review an office, apartment, café, lobby, and elevator together at close, default, and overview zoom, in daylight and at night. Check material consistency, recognizable functions, aligned modules, legible routes, and stable pixel edges during camera and elevator movement. Construction ghosts, inaccessible areas, and closures need distinct icons or patterns as well as color.

Rendered crowd density may be reduced at distant zoom levels, but displayed counts still refer to the full simulated population. Visual simplification must never remove a person's journey, business purchase, or effect on queue capacity.

## Audio direction

The soundscape combines restrained music, low-level building ambience, elevator chimes, doors, footsteps, and location-specific room sounds. Zoom and camera position alter the mix, allowing a café to feel active without filling the entire tower with noise.

Operational warnings use short, distinct cues with text equivalents. Normal efficiency should sound calm. Problems become audible through the local environment before escalating into alerts. Music and sound-effect categories have separate volume controls.

## MVP asset set and ownership

The MVP asset set contains the nine initial room/facility types, one modular building shell, one background, a small reusable person set, basic elevator animations, and essential interface icons.

The expanded catalog increases the full-game asset budget. Separate shared room shells from tenant variants, shop products, menu props, programs, signage, staffing, and incident states. A static sign is not a substitute for the distinctive activity needed to read a clinic, classroom, reception queue, or waste depot. Multi-level venues, bridge spans, and facade ad anchors follow the same pixel grid. Expanded hotel and leisure assets are produced only after their mechanics are validated. Furnishing sets are authored room components, not a new player-facing furniture-placement system.

Export names use stable room IDs, variant IDs, states, and frame numbers. Keep editable source files, exported PNGs, and animation metadata under version control. Art definitions reference simulation IDs; sprite names do not contain game rules.

All shipped artwork, sounds, names, and interface layouts should be newly produced or properly licensed. Reference games guide the experience, not asset extraction or code reuse. The working title remains provisional until a separate naming review.

# 14 / Godot engine and technical design

## Selected engine: Godot

**Godot is the selected game engine.** This replaces the previous custom C++ / OpenGL / CMake direction. The game will use Godot's native 2D workflow for the fixed side-on architectural cutaway; a custom renderer or engine is not a core deliverable.

Pin a supported stable Godot 4.x release and matching export templates at Gate A. The exact version and primary scripting language remain implementation decisions to be finalized at Gate A. Select GDScript or C# before foundation work; keep the core simulation in one primary language rather than splitting it prematurely.

Use the Compatibility renderer as the initial prototype baseline, then verify visual quality and performance on the agreed hardware. Godot documents it as an appropriate starting point for 2D and broad hardware support; this is not a performance guarantee for this tower simulation.[2]

## Godot scene and data workflow

A main scene owns the session, the tower view, and the interface. A Node2D-based tower view and Camera2D provide side-on presentation. TileMapLayer nodes handle repeated building-shell tiles; reusable room, person, and elevator scenes provide visual instances. TileMapLayer is a visual grid component, not the authority for leases, people, or transport capacity.[3]

Use custom Godot Resources for internal room, tenant, location, scenario, and art definitions. Treat these shared definitions as read-only during play; mutable occupancy, condition, money, and passenger state belong to separate simulation records. Resources are data containers and may be shared by multiple instances.[4]

Build inspectors, reports, toolbars, and menus from Control-based UI scenes. The UI issues validated commands and reads snapshots; it does not directly change cash, routes, or occupancy. Interface text remains independently scalable.[9]

## Pixel-art rendering and interface separation

Render the world through a dedicated SubViewport and display its texture at controlled integer enlargement for the primary pixel-perfect modes. Keep high-resolution UI outside that low-resolution world viewport. Apply nearest-neighbor filtering to world textures and their displayed viewport texture; nearest filtering alone does not make arbitrary fractional scaling pixel-perfect.[5][6][7]

Quantize displayed world positions and camera offsets to the chosen render-pixel grid after interpolating simulation states. Do not round authoritative travel or schedule data. Test room seams, moving cars, outlines, and panning for shimmer. Choose source resolution and supported zoom levels through the Section 13 art test rather than assuming one resolution fits every window.

Pointer selection must transform window coordinates into the world viewport and camera space before resolving a grid cell. Check placement and object selection at every supported zoom, window size, and UI scale. Overview simplification is presentation-only; counts and journeys remain exact.

## Simulation, persistence, and performance

Keep the simulation independent of visible scene nodes. One session-owned runner advances the ten fixed ticks per game minute defined in Section 02: 10 ticks per real second at 1x and 40 at 4x. Use an accumulator and process complete ticks in stable order. Pause stops simulation ticks while UI remains usable; speed does not enlarge the logical step.

Agents and elevator cars are logical records, not physics bodies whose collisions determine queues. Preserve the custom connectivity graph, boarding rules, dispatch, and capacity from Section 06. Do not rely on a generic navigation mesh to understand elevator schedules or boarding reservations. Visual instances consume state and may be pooled or culled without deleting agents.

## Logical system boundaries

| System | Responsibility |
|---|---|
| World and construction | Site, wings, grid, multi-level rooms, bridges, shafts, validation, commands |
| Time and schedules | Fixed ticks, daily calendar, scheduled transitions |
| Population and demand | Person identities, roles, needs, tenant market |
| Transport | Connectivity, route requests, queues, dispatch, journeys |
| Operations | Utilities, hotel assignments, routed work, waste, public services, incidents |
| Economy | Leases, condo liabilities, businesses, ticketing, advertising, ledger, settlement |
| Progression and scenarios | Location profiles, objectives, permits, events, difficulty |
| Presentation and persistence | Read-only Godot views, UI commands, saves, reports |

Stable IDs link records. A room instance refers to a definition containing footprint, price, capacity, schedules, requirements, needs served, and visual references.

Full-game definitions additionally contain height, entrances by travel profile, prerequisite IDs, rank, service assignments, noise emitters, product/program references, source-coverage tags, and supported site traits. Catalog IDs in Section 18 become stable definition keys; cosmetic variants cannot alter financial or route rules unexpectedly. Balance changes should normally edit data rather than routing or UI code.

## Saves and reproducibility

Save explicit, versioned simulation data rather than the visible scene tree alone. Include the clock, scenario and seed, random-generator state, rooms, tenants, people, active routes, elevator phases, queues, work orders, ledger state, and progression. Save the location ID, profile version, site/scenario IDs, difficulty, effective modifiers, and seed.

Also save wing and bridge identities, reception-room links, condo purchase/buyback obligations, work orders, store stock and menus, cinema programs, ad contracts, external transport reservations, parking occupancy, public-service visits, damage/recovery state, discovery IDs, and story variables. No daily report, incident award, renewal, or discovery can be repeated by reloading. Late-game saves also retain visitor origins, event and stay IDs, service commitments, daily qualification samples, streaks, assessments, and earned rank awards. Rebuild caches and visual instances on load. Saving mid-ride, before settlement, or during an assessment must preserve the next valid outcome.

Use a temporary file and backup before replacing the active save. Unsupported versions produce a clear message instead of resetting data. Run transport and economy tests through Godot's headless mode; repeatability targets the same supported build and platform, not guaranteed cross-platform bit identity.[8]

## Performance targets and extensions

The MVP stress target remains 1,000 active people across 20 above-ground levels at 4x speed, a responsive interface, and a 60 FPS rendering target. The initial full-vision benchmark is 10,000 logical people, including 5,000 active journeys, across a 250-floor connected development. This is a benchmark population, not an automatic population cap or proof that a densely occupied multi-wing site will perform adequately. Add wider-site, service-worker, and event-peak tests before setting final supported population limits. These are unmeasured goals; fix benchmark hardware before acceptance.

Cache routes by connectivity version and travel profile; avoid per-person pathfinding every rendered frame. Batch or pool visible sprites and cull off-screen presentation while continuing all logical travel. Profile before adding native optimization. If a tick budget is exceeded, expose simulation slowdown rather than silently skipping people, ticks, or financial outcomes. Data-only public mods follow save/schema stability; executable plugins remain outside the first release.

## Location profiles and session creation

Define a read-only **LocationDefinition** Resource and a separate **ScenarioDefinition**. The location selects shared assets and data; it does not branch the simulation into 13 code paths. Use stable IDs such as `tokyo`, `abu_dhabi`, `new_york`, `hong_kong`, and `hawaii`; names shown to the player come from localization keys.

| Definition group | Required data |
|---|---|
| Identity and art | Stable ID, profile version, display-name key, preview, backdrop/material/ambience references |
| Site and compatibility | Site presets, frontage widths, compatible scenario IDs, dependency requirements |
| Demand and costs | Finite cohort pools, arrival/booking curves, cost modifiers, eligible event weights |
| Progression support | Available international source markets, eligible showcases, viable hospitality demand |
| Transport eligibility | Subway eligibility and dated sources; Hawaii-only dock flag; site-level underground and waterfront nodes, footprints, and compatible arrival-service IDs. |

A session factory validates the selected mode, location, scenario, and difficulty before spending money or creating people. It composes one effective configuration and snapshots it into the save. Shared definitions are never mutated by one session. Round financial calculations once into the existing ledger unit, and retain the modifier breakdown for explanations.

The resolver applies base values, location modifiers, scenario settings, and difficulty in a documented order. Explicit overrides are identified as overrides, not accidentally multiplied twice. Clamp physical height to the shared 250-floor limit and honor lower, displayed rank or challenge permits. City art cannot alter collision, room widths, passenger capacity, or floor numbering.

Balance updates do not silently rewrite an existing save's economy or location. Preserve its effective profile until an explicit versioned migration is accepted. Neutral legacy saves keep the Civic Center reference profile. A missing required gameplay definition produces a clear compatibility error, not an automatic relocation or fabricated demand.

Load only the selected location's full art kit; selection previews use small static assets. Test separate sessions to ensure costs, visual resources, people, and random state do not leak from one location to another. No network request, real-time exchange rate, weather service, or location permission is needed.

## Subway eligibility, saves, and validation

Add `subway_available`, `transit_reference_date`, and evidence references to LocationDefinition; each site stores its underground connection nodes separately. The dated standard allowlist is Tokyo, Osaka, Seoul, Dubai, New York, Shanghai, Hong Kong, Beijing, San Francisco, and Chicago. Abu Dhabi, Las Vegas, Hawaii, and the neutral MVP profile do not expose subway nodes. A missing or unknown capability defaults to unavailable, not invented service.

The session factory, build preview, construction command, and content-pack validator use the same rule: location eligible AND connected plot AND Rank 4 reached AND valid footprint/depth AND affordable cost AND valid agreement. Opening additionally checks power, public access, step-free access, and exits. An invalid command changes neither cash nor the layout. A visual skin, unlimited funds, or a rank override cannot bypass the location or physical-node checks.

Save the transit-profile version, effective eligibility, node IDs, agreement, service schedule, and active arrival queues. Loading does not fetch current real-world transport data. Before a later release changes geographic eligibility, re-check sources and apply an explicit versioned migration. A legacy subway in an incompatible location is identified as Legacy Custom rather than silently demolished or represented as a geographically accurate standard save. Explain migration choices and preserve people, bookings, and ledger history.

Unavailable modes receive no arrival allocation. Closing an existing connection reroutes eligible travelers through the normal route graph or records a failed journey; it never duplicates them at another entrance. The subway remains one shared facility definition with location data, not thirteen separate simulation implementations.

## Dock eligibility, saves, and validation

Keep one shared `dock` facility definition. Set `dock_available` true only for `location_id = hawaii`; all other standard locations and the neutral MVP profile default to false. Store waterfront connection IDs and terminal footprints separately in the site definition. Validate location AND dock capability AND waterfront node AND Rank 4 AND valid footprint AND funds before construction; opening also requires the service and access conditions in Section 11. A content pack or sandbox modifier cannot pass a non-Hawaii dock as valid standard content.

Save the dock-rule version, location, node ID, terminal state, boat service schedule, and active arrival/departure queues. A closed or unavailable dock accepts no new arrival allocation. If an older save contains a dock outside Hawaii, stop before resuming under the new rules and explain the incompatibility. Preserve the original save; require an explicit migration that resolves passengers, bookings, and financial obligations without duplicate payments or silent deletion. No automatic relocation or new-rule exception is permitted.

## Content modules and dependency validation

Use shared Godot Resource definitions for facilities and separate data records for products, programs, external-arrival services, incident types, and story templates. A content manifest records dependencies and save-schema compatibility. Validate the entire unlock graph for cycles: a hotel must never require reception, power, or service transport that only unlocks after that hotel earns a rank.

Internal content packs provide Towerkit-like extensibility without loading legacy game files or executable plugins. Later data-only community packs can add original rooms and scenarios after save/schema stability. Missing critical data fails visibly; cosmetic fallbacks cannot silently replace a different room economy. Automated catalog checks verify every stable ID, footprint, entrance, dependency, localized label, and visual state.

Represent shop and venue variety with reusable business systems, not one script per shop. Use the same work-order system for housekeeping, waste, supplies, repairs, and guest requests, with explicit permissions and capacity. Room evaluations and incident histories survive refurbishing; deleting and rebuilding cannot manufacture a successful stay or clear an unresolved liability.

# 15 / Minimum viable product and scope control

## What the first playable game contains

The MVP proves one complete loop: construct a small mixed-use tower, attract tenants, move people, earn and spend money, observe a service failure, correct it, and save the result. It is not a reduced-content version of every possible late-game system.

The MVP playable site remains neutral Civic Center, 64 cells wide, with 20 above-ground levels and two basement levels available through the first two ranks. It includes the nine initial room/facility types from Section 04, floor and excavation tools, one-car shafts, basic bank coordination, offices, apartments, a café, finite demand, daily schedules, satisfaction warnings, electricity capacity, maintenance coverage, one repairable elevator-fault event, and a daily ledger.

The player can pause, change speed, inspect a route, identify a queue, adjust served floors, read room complaints, and save/load the tower. An introductory objective chain leads to Established rank. Use the same location/profile schema that will later power the selector, without requiring all 13 art kits or balance profiles to pass the MVP gate. Basic accessibility settings are part of this build, not a cosmetic polish task after release.

## Explicit scope allocation

| Area | MVP | After the MVP gate |
|---|---|---|
| Transport | Stairs, standard cars, banks, mean waits | Express, transfers, service lifts, location-gated subways, Hawaii-only docks, forecasts |
| Economy | Leases, café sales, daily costs | Condos, hotels, retail/menu systems, ticketing, ads, loans |
| Operations | Electricity, pooled service capacity, one fault | Hotel links, routed staff, public services, waste, fire/security recovery |
| World and content | One neutral site, ranks 1-2, nine facilities | Ranks 3-7; expanded Section 18 catalog; connected wings and bridges |
| Locations | One reference profile; stable location IDs in saves | All 13 locations, selector, compatible scenarios, reusable art kits |
| Interface | Essential inspectors and four overlays | Rich charts, comparisons, advanced planning |
| Extension systems | Data-driven internal definitions | Public mod support and scenario editor |

## Location rollout boundary

After the MVP gate, prove two contrasting profiles, such as a compact Tokyo test and a Hawaii hospitality test, before completing the roster. They are validation candidates, not a change to the requested list. The full-game scope includes all 13 destinations; an earlier limited-location build must be labeled a prototype or staged release. Location skins reuse the shared room catalog rather than multiplying its functional definitions by 13.

## Features excluded from the first release plan

Multiplayer, first-person exploration, full 3D rooms, realistic structural failure, detailed pipe networks, a city economy, a property portfolio, executable mods, and a furniture-placement layer are not committed features. Connected tower wings and skybridges are now full-game commitments, not excluded expansion candidates; they remain outside the MVP. The first-release reference scope also includes the added services, business programming, and incident systems in Section 19. Optional water/cooling depth, unrelated gambling systems, and unrestricted structural modeling are not implied by reference parity.

## MVP success criteria

A new player should understand why the first four offices do or do not earn rent. After encountering a queue, the player should identify its cause through the interface and implement a measurable improvement without external documentation. A second viable layout should demonstrate that the tutorial does not teach only one correct arrangement.

The build must simulate ten game days without an unrecoverable state, duplicate people, duplicated settlement, or an unavoidable financial dead end caused by tutorial instructions. Saving and loading mid-rush must retain the same occupancy, cash, and active journeys. These are release gates for expanding scope, not optional aspirations.

# 16 / Development gates and verification

## Build order

**Gate A: construction foundation.** Establish the Godot project, pinned version, primary language, side-on camera, grid, placement, costs, validation, and a neutral location/scenario schema. Pass when saved layouts restore, invalid edits change neither cash nor rooms, and pixel-art scaling and selection work together.

**Gate B: transport proof.** After the grid, make a seven-floor tower the first simulation prototype. Verify schedules, stairs, one elevator, queues, and journey records in Godot headless tests. Pass when increased demand creates a queue and a justified capacity change reduces it without losing passengers. Prove this before expanding content or events.

**Gate C: economic loop.** Connect leases, café demand, service delivery, operating costs, satisfaction, and the daily ledger. Pass when a compact tower can earn an operating surplus, while overbuilding beyond demand can lose money for understandable reasons.

**Gate D: playable vertical slice.** Add electricity, maintenance, the fault, inspectors, overlays, tutorial, speed controls, and robust saves. Pass the MVP criteria and Section 13 art/readability checks before commissioning large content sets.

**Gate E: reference operating systems.** Build advanced banks, external arrivals, reception-linked hotels, housekeeping, public services, condos, retail/menu control, film programs, advertising, waste, and ranks 3-5. Validate contrasting profiles with and without subway eligibility, plus eligible-city plots that lack an underground connection. Every facility must have a complete customer/service loop before commissioning all visual variants.

**Gate F: expanded world and incidents.** Add multi-level footprints, connected wings, bridges, parking, Hawaii-only docks, facade controls, final venues, and tested fire/security recovery. Add the original story templates. Test a valid Hawaii dock and reject dock placement at every other location, including waterfront plots. Prove shared finances, whole-development rank measurement, conservation, and save/load under closures.

**Gate G: prestige and complete content.** Complete Global Icon, luxury operations, the seven-star assessment, and all 13 location kits. Run the Section 18 catalog acceptance checks and the Section 20 edition audit. A release cannot be advertised as containing every original room or expansion while unverified reference rows remain unresolved. A staged release must state its actual coverage.

## Mandatory automated tests

| Test | Required result |
|---|---|
| Passenger conservation | Every created person is in exactly one valid state or recorded exit |
| Capacity and boarding | No car exceeds capacity; a full car leaves a valid queue |
| Routing change | Closing a served landing invalidates affected routes, not unrelated rooms |
| Access validation | Removing the final required exit is blocked before any cost is applied |
| Financial reconciliation | Opening cash + posted movements equals closing cash exactly |
| Daily settlement | Reloading at the boundary never pays rent or costs twice |
| Save mid-ride | Passenger, car, queue, and future stop state restore consistently |
| Repeatability | Same seed and command log reproduce the same supported-build result |
| Floor-cap validation | With a full permit, index 249 is valid; index 250 is rejected without changing cash or layout. Basements use separate bounds. |
| Prestige prerequisites | All requirements unlock before qualification; ranks 5-7 share the 250-floor cap. |
| Prestige records and saves | Reloads cannot duplicate event/stay credit or alter samples and streaks. |
| Hospitality assessment | All hotel rooms and failed requests count; failures identify their cause. |
| Location selection | All 13 IDs are unique; valid choices start the displayed setup. Unsupported combinations fail before state changes. |
| Profile composition | Modifiers apply once; displayed values match the ledger and demand model. One session cannot alter another profile. |
| Location save integrity | Reload preserves location, effective profile, and seed. Neutral legacy saves are not relocated. |
| Cross-location progression | Every standard profile supports ranks 1-7 and the 250-floor permit, with no unavailable prerequisites. |
| Full catalog integrity | Every catalog ID has valid data, prerequisites, art states, inspector text, save fields, and a passing functional test. |
| Condo liability | Purchase occurs once; departure/demolition repays the contracted obligation once; neither inflates operating rank metrics. |
| Hotel assignment | Every open room has exactly one valid reception; reassignment preserves bookings and creates no duplicate guests. |
| Business/program settlement | Stock, spending, admission, program fees, and ad renewal post once; expired content stops its contracted income. |
| Service conservation | Work orders do not complete across disconnected or unauthorized routes; blocked jobs stay visible. |
| Wing/bridge safety | Closure reroutes or records failure; demolition cannot strand people silently; all wings remain within indices 0-249. |
| Arrivals and parking | One traveler keeps one identity; no parking-space duplication or infinite demand from transit-frequency changes. |
| Incident/discovery persistence | Reload preserves responders, closures, damage, costs, and one-time discovery/story awards. |
| Subway geography | Exactly ten standard locations permit subway-capable plots; Abu Dhabi, Las Vegas, Hawaii, and the neutral MVP do not. |
| Subway site and unlock | Rank 4, funds, and a visual theme cannot bypass the underground node, permitted footprint, agreement, or opening checks. |
| Subway-free progression | Every standard location can reach all seven ranks through valid demand and arrivals without a compulsory subway. |
| Transit type and persistence | Elevated/monorail/planned services do not enable subway nodes. Reload retains profile, queues, and node IDs; incompatible legacy saves are identified. |
| Dock location restriction | Only Hawaii permits docks. Reject all twelve other locations and the neutral MVP, even with waterfront nodes, full rank, or unlimited funds. |
| Dock site and unlock | A valid Hawaii waterfront node, Rank 4, footprint, funds, and opening conditions are required. Rejected commands change neither cash nor layout. |
| Dock arrivals and persistence | No boat allocations outside valid Hawaii docks; closure/reload preserves people and queues. Flag incompatible legacy saves before simulation. |
| Dock-free progression | All thirteen standard locations, including Hawaii, support ranks 1-7 without a mandatory dock; dock-specific objectives require compatible Hawaii sites. |

## Playtests and performance gate

Test with players unfamiliar with the design, not only the developer. Record whether they can build an income-producing room, explain a queue, find a missing dependency, and distinguish operating profit from cash spent on construction. Collect confusion points alongside completion rates.

Fix benchmark hardware before evaluating Section 14 targets. Test full-height towers at 250 floors, including long elevator journeys, navigation, and save/load. Measure simulation, rendering, and UI separately. At 4x, preserve all logical ticks and financial outcomes; never skip demand or passengers. Test each location at fixed seeds and compare at least two viable strategies. Verify its default start, finite Rank 6-7 demand, clear modifiers, and readable pixel-art routes at all supported zoom levels.

# 17 / Balance hypotheses, risks, and design decisions

## Values to validate first

| Hypothesis | Evidence required before acceptance |
|---|---|
| A 24-minute day is readable at 1x | Players can observe a rush and prefer faster speeds between decisions |
| Eight-person standard cars create useful choices | More than one compact layout is viable without elevator spam |
| Finite demand restrains expansion | Empty rooms are explainable, but players do not spend long periods waiting |
| Seven-day leases provide recovery time | Rent decisions matter without trapping players in excessive delay |
| Two-day departure warnings are fair | Players can diagnose and correct a normal service issue before exit |
| Quality-based ranks reward operation | Advancement is not blocked by opaque or statistically noisy requirements |
| Worldwide recognition is attainable | Finite international demand and eligible events allow different tower specializations to earn Rank 6. |
| Seven-star service is a playable goal | Luxury facilities, guest volume, and transport capacity can sustain the fourteen-day test without an opaque grind. |
| Locations change decisions, not just scenery | Different profiles reward different layouts without eliminating viable alternatives or blocking ranks. |

Early tuning prioritizes readable cause and effect over realistic prices. Starting cash, construction prices, rents, trip rates, and service capacity must be tuned together. Changing only rent to solve a pacing issue can conceal a broken demand or transport model.

## Principal risks and mitigations

**Transport complexity.** Transfers, dynamic queues, and dispatch can consume the project. Begin with one-car shafts and a simple policy; prove passenger conservation before advanced optimization.

**Invisible simulation.** A detailed model can still feel arbitrary. Build journey inspection and reason-coded complaints alongside the mechanics, not after them.

**Excessive scope and art workload.** Detailed pixel-art rooms require rules, art, UI, balance, and tests. Validate one shared asset scale, reuse modular furnishings and definitions, and enforce the MVP gate before expanding the catalog. Ranks 6-7 are full-game milestones; reuse existing event, hotel, and work-order systems before adding prestige content. All 13 location kits share core room art and logic; validate two profiles before scaling production, and budget reference review and lettering separately.

The previous 24-plus-six room budget is withdrawn. Scope the new catalog by reusable systems and measured asset throughput; a shop variant still needs testing even when it shares code. Reference parity is an auditable workstream, not a label that turns missing regional content into completed work.

**Weak economic pacing.** Profitable towers can snowball or spend too long waiting for cash. Use finite demand, clear infrastructure costs, and multiple productive investments; test opening-session pacing at normal and accelerated speeds.

**Save fragility and performance.** Stable identities, versioned data, headless tests, and recorded command sequences begin early. Visual simplification must never change simulation outcomes.

## Decisions still open

Still to validate: final title, source-pixel dimensions, zoom levels, Godot version and scripting language, benchmark hardware, daily speed, rent-to-build ratios, noise radius, and express-lift timing. Playtest international demand, Rank 6 thresholds, Rank 7 service targets, and assessment pacing. Godot, the art direction, seven ranks, the 250-floor cap, and the 13-location selection feature are confirmed. Exact location coefficients, site widths, scenario pairings, Hawaii site identity, and art-kit details remain open; the proposed profiles require playtests. Tower II functional coverage is the requested content direction. Exact branded tenant lists, Japanese expansion inventories, reference placement dimensions, and unverified facility origins remain open in the coverage register rather than being presented as established facts. Subway availability follows the dated real-network matrix in Section 11. Exact connection-node layouts, capacity agreements, arrival curves, and prices remain game-balance decisions; actual network openings require a new evidence review, not an automatic in-game unlock.

The committed direction is a single-player tower-management game built in Godot, with detailed 2D architectural cutaway pixel art, a fixed side-on view, modular rooms, semi-realistic furnishings, textured surfaces, and tiny inhabitants. Readable floors and elevator routes support the relationship between room mix, people flow, service quality, and cash flow. Location choice changes the setting and starting pressures without fragmenting those systems. Docks are confirmed as Hawaii-only infrastructure; generic waterfront traits do not unlock them elsewhere. The expanded reference content must strengthen that relationship or provide a clearly identified scenario/story role. Coverage obligations cannot be silently removed to fit the old room budget.


# 18 / Expanded room and facility catalog

## Catalog status and reading key

**Catalog size: 87 functional definitions, upgrade families, and building elements.** The number includes both reference-derived content and this project's original additions; it is not a count of verified original Tower II rooms.

This is the **Vertical District implementation catalog**, not a verbatim historical inventory. It covers rooms, businesses, transport, services, exterior objects, and reserved building elements. A row is a functional definition or upgrade family; it is not always a separately leased room. Cosmetic variants and menu/product/program choices are additional data, not hidden extra mechanics.

**R** means the named facility or functional type is described in an inspected reference source. **E** means an edition-specific or secondary report, with the exact original implementation still awaiting audit. **P** means a facility already established in this project's design. **A** means a newly proposed original variant or supporting element, not a claim that it appeared in Tower II. Digits after R/E identify the reference number at the end of this document.

**M** is the existing MVP; a number is the proposed earliest full-game rank. These are Vertical District unlocks, not original game unlocks. Rows marked M contain the nine MVP facilities; shell construction is additional basic building functionality. A dependency must always be obtainable at the same rank or earlier. All behavior in the final column is the proposed implementation contract, not a quoted source rule.

The catalog deliberately separates basic hotel suites from Rank 6 signature suites. A source-reported branded shop becomes an original functional equivalent. Original assortment rows fill out a useful game catalog but must not be counted as evidence that every original tenant has been identified.

## Building shell and circulation

| Definition ID and facility | Origin | Earliest tier | Proposed functional contract |
|---|---|---|---|
| `floor` — Floor / basement excavation | R12 | M | Reserve supported grid cells; charge construction once; enforce above-ground and basement bounds separately. |
| `lobby` — Entrance lobby | R18 | M | Provide the public ground entry and connected podium; expose entry throughput and recurring costs. |
| `lobby_multilevel` — Two- and three-level entrance halls | R18 | 2 | Reserve every occupied level; retain one public entrance network and visible usable frontage. |
| `transfer_lounge` — Sky lobby / transfer lounge | P | 3 | Connect local and express routes with optional amenities; grant no automatic travel reset. |
| `skybridge` — Skybridge / elevated walkway | R11 | 3 | Link supported wings at matching elevations; carry real people, upkeep, capacity, and closure states. |
| `roof_terrace` — Roof terrace / planted public space | P | 3 | Provide capped leisure benefit with valid access, operating hours, and a complete reserved footprint. |
| `facade` — Facade and sign anchors | A | 2 | Define exterior display locations without changing room interiors or route topology. |
| `plant_clearance` — Elevator plant / machinery reservation | R16 | 3 | Reserve equipment clearance through bank data; count it toward height and construction cost, not rentable rooms. |

## Homes and workplaces

| Definition ID and facility | Origin | Earliest tier | Proposed functional contract |
|---|---|---|---|
| `office` — Standard office | R15 | M | Lease to a finite business pool; simulate workers, renewal, access complaints, and earned rent. |
| `office_large` — Large office | P | 2 | Use a wider footprint and larger arrival group; do not guarantee demand for extra desks. |
| `office_developer` — Game-development office | R15 | 3 | Use an original studio identity and office schedule; distinguish demand and visual activity without copying branding. |
| `apartment` — Rental apartment | R15 | M | House a persistent household; apply quietness, access, value, and renewal rules. |
| `apartment_family` — Family apartment | P | 2 | Support a larger household and relevant education/service needs; retain one identity per resident. |
| `residence_premium` — Premium residence | P | 4 | Offer greater space and higher amenity expectations with transparent costs and finite demand. |
| `home_owned` — For-sale family home | R15 | 2 | Create a one-time purchase and disclosed buyback obligation; preserve the household and liability until settlement. |
| `condominium` — Condominium | R11 | 2 | Use the owned-home economy with a different accommodation profile; never pay both purchase income and rental income. |

## Hotels and guest operations

| Definition ID and facility | Origin | Earliest tier | Proposed functional contract |
|---|---|---|---|
| `hotel_single` — Single hotel room | R16 | 3 | Accept eligible bookings only with reception assignment, room readiness, utilities, and guest access. |
| `hotel_twin` — Twin hotel room | R16 | 3 | Support the booked party size; count occupied rooms and distinct guests separately. |
| `hotel_suite` — Hotel suite | R16 | 4 | Offer a larger room and higher service expectations; basic suites are not Rank 6 signature suites. |
| `hotel_reception` — Hotel reception / front desk | R16 | 3 | Manage assigned rooms, reservations, check-in queues, staffing throughput, and guest check-out. |
| `housekeeping` — Housekeeping / hotel maintenance room | R16 | 3 | Dispatch room-turnover and cleaning jobs with coverage, supplies, staffing, and service-route requirements. |
| `hotel_premium` — Premium hotel-room upgrade | P | 6 | Apply a priced quality upgrade without deleting reservations, room history, or service obligations. |
| `hotel_signature` — Signature suite | P | 6 | Provide the luxury accommodation tier needed for the seven-star assessment. |
| `concierge` — Concierge department | P | 6 | Create deadline-tracked guest requests and require the published round-the-clock coverage. |
| `room_service` — Room-service department | P | 6 | Route prepared orders through staff services; consume stock once and measure delivery commitments. |
| `guest_lounge` — Guest lounge | P | 6 | Provide controlled guest access, service hours, capacity, cleaning demand, and visible operating costs. |

## Food and drink businesses

| Definition ID and facility | Origin | Earliest tier | Proposed functional contract |
|---|---|---|---|
| `cafe` — Café / coffee shop | R11 | M | Serve budgeted visitors and workers; balance seats, queue time, stock, staffing, and opening hours. |
| `ice_cream` — Ice-cream parlor | R11 | 2 | Offer short leisure purchases with a small service queue and distinct product assortment. |
| `restaurant` — General restaurant | R11 | 2 | Use menu selection, seating, service duration, cleaning, and a reachable waste route. |
| `sushi` — Sushi restaurant | R14 | 3 | Use an authored premium menu and demand profile; price sensitivity is individual, not nationality-based. |
| `french_dining` — French restaurant / fine-dining base | R14 | 4 | Provide long seated meals and premium service; a Rank 6 upgrade supplies seven-star fine dining. |
| `izakaya` — Izakaya / evening dining venue | R14 | 3 | Concentrate evening demand and noise; operate as a dining venue rather than a drinking minigame. |
| `juice_bar` — Juice-bar concession | E19 | 2 | Provide an original counterpart for a reported branded concession; balance its product mix independently. |
| `fast_food` — Burger / fast-food outlet | A | 2 | Offer quick meals with high turnover and a clearly priced menu; share the restaurant service system. |
| `noodle_shop` — Noodle shop | A | 2 | Use a compact seated-meal variant with its own menu, throughput, and visual props. |
| `chinese_restaurant` — Chinese restaurant | A | 3 | Offer a distinct authored menu and party-size profile; do not infer customer preferences from identity. |
| `italian_restaurant` — Italian restaurant / pizzeria | A | 3 | Use dine-in and takeaway service variants with shared stock accounting. |
| `bakery` — Bakery / snack counter | A | 2 | Sell limited prepared stock with short visits; replenishment and waste remain visible. |
| `dessert_shop` — Dessert café | A | 3 | Offer longer leisure visits, sweets, and drinks without becoming a duplicate of fast-turnover retail. |

## Retail and personal services

| Definition ID and facility | Origin | Earliest tier | Proposed functional contract |
|---|---|---|---|
| `retail` — Configurable retail shop | R14 | 2 | Select an assortment and prices; measure relevant foot traffic, conversion, budget, stock, and competitors. |
| `hair_salon` — Hair salon | R17 | 2 | Book or queue service appointments; staff time and chairs limit throughput. |
| `arcade` — Amusement arcade | E19 | 3 | Use original games as attractions; simulate visit duration and machine capacity, not copied game content. |
| `travel_desk` — Travel-service shop | E19 | 3 | Provide a generic service counterpart for a reported branded tenant; completed appointments earn fees. |
| `sweets_retail` — Confectionery shop | E19 | 2 | Use original branding and finite product stock; distinct from a sit-down dessert café. |
| `convenience` — Convenience store | A | 2 | Supply everyday low-duration purchases to several cohorts without creating unlimited local demand. |
| `bookshop` — Bookshop / media shop | A | 2 | Offer an authored assortment, browse time, stock, and a predictable customer budget range. |
| `fashion` — Fashion boutique | A | 3 | Balance higher-margin purchases against narrower finite demand and longer browsing visits. |
| `electronics` — Electronics shop | A | 3 | Use higher-priced products and lower purchase frequency; browsing is not a completed sale. |
| `gift_shop` — Gift / souvenir shop | A | 2 | Respond to attraction and hotel visitors; a customer needs remaining money after other purchases. |
| `florist` — Florist | A | 2 | Serve scheduled and walk-in purchases using the shared stock/service model. |
| `sports_shop` — Sports and leisure shop | A | 3 | Provide a distinct assortment with leisure demand; avoid unconditional adjacency revenue bonuses. |

## Public and building services

| Definition ID and facility | Origin | Earliest tier | Proposed functional contract |
|---|---|---|---|
| `restroom` — Public restroom | R11 | M | Serve real demand with capacity, cleaning, access, and an unavailable state. |
| `maintenance` — Building maintenance department | P | M | Maintain equipment and cleaning coverage; later dispatch routed jobs from the same definition. |
| `power` — Utility / electrical substation | R12 | M | Provide expandable power capacity; display demand, upgrade cost, affected rooms, and recovery choices. |
| `waste` — Waste collection center | R12 | 2 | Receive routed refuse jobs; show storage, collection timing, service access, and blocked pickups. |
| `security` — Security control room | R12 | 2 | Provide staffed coverage and abstract incident response; use an original identity rather than a source brand. |
| `medical` — Medical center / clinic | R12 | 2 | Handle abstract care visits with staffing and queues; no real diagnosis or treatment simulation. |
| `school` — Elementary school | R12 | 2 | Serve enrolled children with capacity and a school-day schedule; education demand follows actual households. |
| `vending` — Vending machines | R18 | 2 | Provide local purchases with stock and service access; do not create an external visitor stream by themselves. |
| `public_phone` — Public telephone / communication kiosk | E17 | 2 | Preserve the reported add-on utility as an optional period-style service; modern styling can use a communication kiosk. |
| `parking_entry` — Parking management / vehicle entrance | R12 | 3 | Admit vehicles only when a route and space are available; connect occupants to the pedestrian graph. |
| `parking_bay` — Parking bays | R12 | 3 | Reserve spaces linked to parking management; preserve vehicle and occupant identities until departure. |
| `loading` — Loading / supply support | A | 3 | Support consolidated deliveries and service work orders without turning the game into a driving simulator. |

## Elevators and external access

| Definition ID and facility | Origin | Earliest tier | Proposed functional contract |
|---|---|---|---|
| `stairs` — Stair connection | R13 | M | Connect adjacent floors for eligible travelers; retain fatigue, exit, and capacity rules. |
| `escalator` — Escalator | R13 | 2 | Carry adjacent-floor public traffic; show direction, capacity, power use, and outage state. |
| `elevator_local` — Simple / local elevator bank | R13 | M | Provide configurable local stops and finite cars; keep the eight-passenger MVP value as prototype balance. |
| `elevator_deluxe` — Deluxe quiet local bank | A | 3 | Offer an original comfort/noise trade-off with higher cost; exact DX reference behavior is not asserted. |
| `elevator_express` — Large / express bank | R13 | 3 | Trade larger cars and higher speed for sparse stops, machinery space, and operating costs. |
| `elevator_service` — Maintenance / freight elevator | R13 | 2 | Carry only permitted staff, supplies, and work-order journeys; guest routes cannot silently use it. |
| `subway` — Subway station / underground connection | R14 | 4 | Require an eligible location and underground site node (Section 11), Rank 4, valid basement footprint, and transit agreement. Open with public access and services; scheduled arrivals draw from finite demand. |
| `dock` — Boat dock / waterfront arrival terminal | R14 | 4 | Hawaii only. Require Rank 4, a compatible waterfront node, funds, and terminal access. Process finite boat arrivals through terminal and indoor queues. |

## Entertainment, events, and leisure

| Definition ID and facility | Origin | Earliest tier | Proposed functional contract |
|---|---|---|---|
| `cinema_first_run` — First-run cinema | R14 | 3 | Schedule original film programs, ticket prices, seats, showtimes, and audience novelty. |
| `cinema_classic` — Classic / repertory cinema | R14 | 3 | Use a different program/audience profile with the same reservation and performance-accounting system. |
| `event_hall` — Event hall | R14 | 4 | Manage capacity, setup, advertised program, group arrivals, completion, and cleanup. |
| `public_plaza` — Public plaza / relaxation space | R14 | 2 | Attract and serve visitors through capped capacity and meaningful access, not free guaranteed spending. |
| `conference` — Conference center | P | 4 | Host scheduled business events and provide one route to international showcase qualification. |
| `gym` — Gym / fitness center | P | 3 | Provide timed leisure use, capacity, cleaning, and recurring operating expenses. |
| `pool` — Swimming pool | E19 | 4 | Support a reported add-on facility through a new original asset and tested service-capacity loop. |
| `spa` — Spa | P | 6 | Deliver booked luxury services; record appointments, readiness, staffing, and guest satisfaction. |
| `observation` — Observation deck | P | 4 | Sell finite attraction visits and host eligible showcases; protect normal tenant transport during peaks. |

## Landmarks and exterior media

| Definition ID and facility | Origin | Earliest tier | Proposed functional contract |
|---|---|---|---|
| `cathedral` — Cathedral-style rooftop venue | R11 | 4 | Offer an optional original landmark and ceremony space; it is not compulsory in every location or play style. |
| `stadium` — Rooftop stadium / arena | E19 | 4 | Reserve the full multi-level footprint and event exits; large crowds must follow the actual transport network. |
| `museum` — Museum / visitor exhibition | E19 | 4 | Provide an attraction and exhibition program; support the underground-tourism scenario template. |
| `broadcast_landmark` — Broadcast-tower landmark | A | 4 | Use an original structure and scenario objective inspired by a documented expansion theme, not a copied Tokyo Tower asset. |
| `civic_landmark` — Civic / cultural final venue | A | 4 | Offer an alternative landmark milestone with authored visual variants and an explicit completion objective. |
| `billboard` — Exterior billboard | R11 | 2 | Attach a finite advertising contract to a valid facade slot; show term, payment, expiry, and renewal. |
| `media_wall` — Large exterior media display | E21 | 4 | Use original scheduled media and ad contracts; do not promise the source TowerVision behavior in every edition. |

## Availability, variants, and prerequisites

Rank 1 proves the simple office/apartment/café loop. Rank 2 adds owned housing, everyday retail, public services, and service transport. Rank 3 opens hotel operations, richer circulation, cinemas, and connected-wing tools. Rank 4 provides major arrivals, events, attraction and landmark options. Rank 5 expands international opportunities and permits full height. Rank 6 provides the complete luxury preparation tier; Rank 7 recognizes delivery rather than withholding necessary equipment.

Multi-level facilities reserve all occupied grid cells even when the visible entrance is on only one floor. Expanding a bank may require additional machinery cells; it must not invalidate an occupied suite without an explicit relocation plan. A school or clinic can use a modular footprint, but its room capacity and staff workload still have to be balanced. No footprint, price, or service count in this expanded catalog is presented as measured balance.

Site traits affect physically dependent facilities only. A subway requires an operating-network location from Section 11 and a compatible underground site node; a dock is exclusive to Hawaii and also needs compatible waterfront access; a comparable transit or attraction path must support the same rank objectives on an inland plot. Content packs can provide original named variants, menu sets, ad campaigns, cinema programs, and final-venue appearances. User-selectable cities retain the same core management systems and the full-height permit. Full catalog coverage is a project-wide commitment, not a requirement that physically incompatible facilities be buildable in every save.

## Definition-of-done for every catalog entry

A complete entry has a valid footprint and preview, cost and ongoing obligations, an unlock condition, staff and service requirements, customer or work-order behavior, a reachable entrance, failure and recovery states, an inspector explanation, appropriate audio/animation, and stable save data. Automated tests must demonstrate its ordinary successful day and at least one meaningful blocked or failed state.

A cosmetic entry instead declares itself cosmetic and cannot secretly change capacity or income. Before calling reference coverage complete, associate every verified original item with an implemented row or a documented equivalent, and resolve every pending edition item in Section 20. A row in this document alone is not an implemented feature.

# 19 / Expanded management systems

## 19.1 / Build, inspect, operate, and recover

Every newly added facility follows the same lifecycle: preview, validate, build, assign dependencies, open, operate, evaluate, maintain, and close or replace. An unavailable room remains inspectable. The player must be able to distinguish a missing route, insufficient demand, an unfilled staffing assignment, a delayed delivery, and a poor previous evaluation. Those conditions need different responses.

Multi-level rooms, hotel zones, connected wings, and bridges use transactional construction commands. Reserve their complete footprints before deducting money. Changes that remove an entrance, reception, or service connection require reassignment or closure; they never silently orphan tenants. A new wing shares the site's ledger and cannot reset its debt, incidents, or prestige history.

## 19.2 / Elevator banks and traffic engineering

Define each bank by car lanes, capacity, travel speed, local range, allowable served stops, machinery footprint, noise, staffing access, and operating cost. Low-cost local banks serve short neighborhoods. Large/express banks move crowds between selected transfer levels. Deluxe banks are a project-proposed quieter alternative, not an assertion about every original DX implementation. Service banks connect departments to their work.

At full-game scale, players configure served floors, car deployment, standby levels, and time-dependent policies. Requests retain an age, direction, destination, and passenger identity. A policy cannot discard inconvenient calls to improve waiting statistics. A full car leaves the remaining queue intact. Passengers reconsider routes through the same stable graph rules used in the MVP.

The inspected Japanese guide describes grouped cars, distinct simple/large/maintenance services, configurable standby floors, and different range/stop restrictions.[13] Our eight-passenger MVP, per-lane simulation, 250-floor world, and later schedules remain explicit adaptations. Do not mix source capacities with prototype speed/cost figures and label the result an exact recreation.

## 19.3 / Reception-linked hotel management

Each hotel room references one reception assignment. Reception controls available inventory, reservations, check-in and check-out queues; housekeeping controls room readiness. The player can paint a room zone onto a reception, but a failed assignment preview lists missing access, excessive workload, or incompatible room status.

The room lifecycle is vacant/unready, cleaning, ready, reserved, occupied, and departing. A booking reserves actual inventory and retains a guest party ID. Check-in requires a ready room and valid access. Late readiness creates an explicit promise failure or a documented alternative assignment, not a duplicate guest. Reassignment cannot erase the original delay from the guest's experience.

Reception waiting, transport, quietness, room readiness, and delivered service contribute separately to hotel evaluation. Rooms can recover through actual improved operation and refurbishment; rebuilding cannot fabricate positive reviews. A room marked closed is excluded from sale, not silently removed from the history of a failed assessment. Section 10's whole-hotel luxury safeguards continue to apply.

## 19.4 / Leased homes, sold homes, and households

Rental tenants pay the configured lease schedule. Owned homes receive a purchase payment and record the default game's buyback obligation. The player sees both spendable cash and the exposure to potential departures. A buyback is settled exactly once, including when the player demolishes an occupied home after relocation. Refunding a buyer does not also grant the developer a second construction refund.

Households have linked residents, service needs, and school or external-work schedules. Families may request nearby education, care, retail, and quiet circulation. Profile rules create fictional demand without assigning all domestic or professional roles by gender. People can work inside or outside this development; the existing project rule allowing resident-workers is retained rather than copying a restrictive reference routine.

## 19.5 / Shops, food, product choice, and demand

Retail and food businesses are actively operated services. Each has a footprint, staff capacity, offer list, opening schedule, service duration, queue, stock or supplies, and a finite pool of interested customers. The player chooses product or menu sets and prices through the inspector. Products can vary by cost, selling price, appeal, preparation time, and space requirements. These are authored data, not a real-world commerce model.

A person's decision considers the offer, remaining budget, destination, opening time, predicted delay, and preferences. Foot traffic creates exposure, not a guaranteed purchase. Similar businesses compete for customers; an attraction can help several businesses only when visitors have enough time and money. Purchases consume both customer budget and business stock once. An unserved customer records a reason.

Restaurant waste is generated by actual operations and must reach disposal capacity. Personal services such as salons sell staff time rather than physical stock alone. Arcade and travel-service counterparts use original content and the same service accounting. Assortment variety is added as reusable definitions instead of a separate simulation script for every store.

## 19.6 / Film, event, and attraction programming

A cinema consists of the venue and its selected program. Films have original names, audience appeal, duration, licensing or fixed program cost, and a novelty profile. The player schedules shows and ticket prices. Repeat attendance depends on audience and program history; no copied movie clip or licensed title is required. A renewal reminder makes declining interest understandable rather than secretly bankrupting the player.

Events reserve a venue, setup window, advertised program, capacity, and an arrival/departure schedule. Record bookings, actual attendance, served activities, revenue, expenses, satisfaction, and cleanup. Refunds or failed commitments follow published contract rules. Museum exhibitions and landmark ceremonies can reuse this structure, with different demand and operating requirements.

Rank 6 showcases use these same event records. A renamed, cancelled, duplicated, or reloaded event cannot create extra qualification credit. Stadium-scale crowds need route-capacity tests before that venue is considered production-ready.

## 19.7 / Power, waste, and service work

The electrical network has installed capacity, current demand, upgrades, and faults. Additional lifts, transit, and large venues publish their load before construction. Overload warnings show a shortfall and available responses. No essential power upgrade is locked behind the very facility that needs it.

Work orders carry an origin, destination, task type, required worker/service permissions, workload, deadline, and state. Housekeeping, stocking, waste, repair, and guest deliveries share this representation. Workers and goods use permitted routes; a disconnected waste depot cannot clean the entire building by an invisible radius. Pooled prototype capacity is replaced gradually without changing task identities.

Department costs are posted once. Shared service allocations used in the hotel profit measure are explicit and reproducible. Visual carts and staff consume the same work records as the reports, so a decorative cleaning animation cannot complete a job by itself.

## 19.8 / Public services and daily life

A school assigns finite places to enrolled children and produces a predictable school-day trip pattern. A medical center handles abstract visits with capacity and waiting, and security provides staffed coverage and incident response. These facilities primarily support tenant retention and resilience rather than paying automatic rent.

Restrooms, vending, communication kiosks, and relaxation spaces serve smaller local needs. Each is visible in the service-coverage inspector. A kiosk cannot simultaneously act as an unbounded tourist attraction; a public plaza cannot provide infinite satisfaction through repeated copies. Accessibility permissions continue to apply to all users.

## 19.9 / External arrivals and parking

Outside demand first chooses an available, viable access mode. Ground entrances, eligible subway connections, parking, and Hawaii-only docks on compatible waterfront sites feed different arrival queues but draw from the same finite population and visitor market. Cities or plots without a subway cannot allocate travelers to a nonexistent station. Dock arrivals are never allocated outside Hawaii or to a Hawaii plot without an operational dock. Transit service agreements can change throughput and arrival windows within that market, with a displayed cost and timing pattern.

**Subway operating loop.** At Rank 4, connect the tower's basement concourse to the site's designated underground node under the Section 11 eligibility rule. Pay the disclosed construction and connection costs, reserve the footprint, and provide public circulation, step-free access, exits, electricity, and maintenance. The player manages the building-side connection and a simplified service agreement, not an entire real-city rail network.

The agreement supplies authored service windows, finite train-arrival batches, and capacity options. Offer only options that the simulated operator can supply; purchasing a connection does not give unrestricted control of municipal trains. People enter through the concourse, use actual corridors and lifts, and keep their existing identities and spending budgets. Retail exposure may rise, but sales still require demand, service capacity, and money.

Balance the additional access against excavation, connection fees, maintenance, crowding, noise, and elevator load. Disruption or closing hours remove that mode from route choices; travelers wait, use a valid alternative, or record an interrupted journey. A subway is useful infrastructure, never a free population generator or a compulsory condition for Global Icon or Seven-Star Destination.

Parking admission requires a free assigned bay and vehicle access; occupants then become normal pedestrians while their car remains recorded. Departure releases the space only once the vehicle leaves. A dock is available only in Hawaii on a compatible waterfront site; it is not compulsory for global or luxury rank progression, including in Hawaii. A disrupted access mode causes waiting, cancellation, or a valid alternative, not instant teleportation to a hotel room.

**Hawaii dock operating loop.** Open the terminal only after its location, waterfront, rank, access, and service checks pass. Scheduled boat batches share the finite visitor market with ground arrivals. Passengers enter through the terminal, retain their identities and budgets, and use actual corridors and elevators. Terminal capacity, queues, staffing, maintenance, and service costs remain visible. Closing the terminal suspends new boat allocations; existing travelers wait, take a valid alternative, or record an interrupted journey. Boats are an external arrival service, not a player-controlled shipping network.

## 19.10 / Exterior presentation and advertising

An exterior-view toggle displays the same building with its facade and permitted media slots. The player places original billboards or media displays and accepts finite advertising offers. Contracts define fee, duration, placement requirements, and renewal conditions. Record installment or upfront payments separately from daily earned revenue.

Advertising space competes with the chosen exterior composition. The cutaway remains the main management view, and structural readability must not depend on showing advertisements. A media playlist is data with original or licensed assets; legacy game advertising files are not imported. Expired or removed placements stop qualifying for future payment.

## 19.11 / Stress, evaluation, and readable causes

Separate immediate experiences from smoothed room or tenant reputation. Record waiting, travel, corridor disturbance, mechanical noise, service failures, price/value, and successful recovery. People and tenants can be named and favorited for observation without becoming mandatory micromanagement targets.

A room's apparent success must be explained by actual served demand and cost. Negative history can improve through sustained service, not by renaming a room. A neighborhood complaint links to an actionable location and time period. All overlays have labels or patterns as well as color, and small populations show their sample sizes rather than implying statistical certainty.

## 19.12 / Incidents and recovery

The full-game incident set includes equipment faults, power disruption, fire, abstract security threats, service interruption, and event-related crowd pressure. Every incident defines prerequisites, warning or discovery, response choices, staffing/capacity needs, affected routes, repair costs, recovery conditions, and cooldown. Scenarios declare which severe incidents are enabled.

An incident begins only after the required response tools are available. Evacuation closes unsafe routes and uses permitted exits while retaining passenger identities. People already in a car or closed room remain in an explicit state until an authorized recovery transition occurs. Damage is a room/service condition, not a collapse simulation. Emergency dispatch can support high floors without introducing real-world dangerous instructions.

Failure is communicated through interruption, loss of revenue, compensation, repairs, and reputation. Avoid graphic harm. Disabling severe incidents does not remove ordinary queue, maintenance, or demand problems. A save during recovery preserves responders, work, liabilities, and the next transition.

## 19.13 / VIPs, landmarks, discoveries, and story packs

VIP visits are finite reservations with visible requirements and service commitments. Reference-style inspections support the normal progression objectives; the seven-star assessment remains a separate explicit Rank 7 test. A landmark project has construction prerequisites and an operating milestone, not just a decorative image that instantly wins the game.

Excavation discoveries use seeded site coordinates and a claimed-ID record. Once claimed, the same location cannot pay again after rebuilding or loading. Discoveries are bonus events outside recurring operating profit. Accessible sandbox/debug settings replace secret requirements; standard achievement records identify modified rules.

Original story packs can include recurring characters, construction-dependent outcomes, broadcast/service mysteries, visitor-event pressure, and seasonal collection goals. Their variables live in the scenario state and use ordinary venues, work orders, and event records whenever possible. Any small puzzle is keyboard-accessible and skippable in free play. The detailed Towerkit themes are documented separately from the new plot writing in Section 20.

## 19.14 / Functional parity and deliberate differences

Preserve the reference's management relationships while keeping the user's confirmed direction. This project uses seven ranks, thirteen locations, a 250-floor limit, Godot, and a separate modern interface. Original maps, exact currency figures, compressed financial calendar, fixed demographic routines, copyrighted tenants, and historical engine restrictions are not silently imported. Reference-game facility availability does not override this project's real-location subway restrictions or Hawaii-only dock rule. This is a deliberate adaptation, not a claim about which stations existed in every Tower II edition.

The lunch-service loop, resident-workers, accessible paths, stable IDs, transparent assessment, and diagnostic tools remain project decisions. Full functional coverage means each reference item has an identified equivalent with its meaningful operating loop. It does not mean reproducing crashes, exploit-based recovery, hidden impossible prerequisites, or legacy binary compatibility.


# 20 / Reference coverage and edition audit

## Coverage standard

The user's requested goal is **all Tower II mechanics and rooms**. The design therefore treats full reference coverage as a full-game acceptance requirement rather than restricting the game to the old small catalog. However, the research available for version 0.6 does not establish a complete, release-by-release inventory. The catalog is broad and usable, but must not be represented as a verified list of every original branded shop, menu item, downloadable object, and Towerkit facility.

An item is reference-verified only when its identity and meaningful behavior can be connected to a specific inspected edition, manual section, original description, or reproducible play observation. A shared category such as “shop” does not prove that every named shop has been found. A feature described for SimTower, The Tower SP, or The Tower DS is not automatically a Tower II feature.

## Sources inspected and what they establish

| Evidence | Checked contribution | Important boundary |
|---|---|---|
| Contemporary Yoot Tower review [11] | Condos, coffee and ice-cream businesses, restrooms, security, housekeeping, waste, freight lifts, linked towers, billboard income, film changes, and a rooftop cathedral. | Firsthand review, not a complete item database. Reader comments are separate evidence and are not treated as the reviewer's verified claims. |
| Japanese operation guides [12]-[18] | Facility categories, simple/large/service banks, hotel assignments, household observation, sold-home refunds, circulation/noise relationships, and several public services. | Historical guide/playtest descriptions; exact numbers and behavior may differ by release. They do not certify all commercial variants. |
| Original publisher Towerkit overview [20] | Different map packs introduced story and objective variations, including construction-dependent final outcomes and a seasonal collection concept. | It is a pack overview, not an exhaustive room manifest or permission to copy licensed stories. |
| Secondary overview [19] | Reported branded tenants, swimming-pool extension, stadium/museum finales, and regional pack names. | Catalog entries remain E where original item behavior was not independently verified. |
| Original manual archive listing [22] | An English Mac manual scan was located. | Its complete scan content could not be retrieved reliably in this pass; no room-by-room verification is claimed from it. |
| Tenant-guide directory [23] | Location-specific item-guide pages were located. | Page retrieval timed out. Search snippets are insufficient for a complete tenant inventory. |

## Edition and expansion register

| Reference release or pack | Treatment in this GDD | Audit status |
|---|---|---|
| Yoot Tower: Tokyo, Hawaii, and Kegon Falls | Core mixed-use, resort, and underground-visitor systems inform the expanded catalog. | Broad feature coverage; complete named tenant and menu inventories still pending. |
| Japanese The Tower II base/revisions | Record source-specific aliases, bank behavior, public services, and hotel/housing differences. | Partial; no single configuration is assumed identical to the English release. |
| Statue of Liberty Towerkit | Original monument-district scenario with recurring-character objectives. | Pack theme checked in publisher overview; room roster and exact branches pending. |
| Tokyo Tower Towerkit | Original broadcast/service mystery and landmark operation. | Pack theme checked; item manifest and exact puzzle mechanics pending. |
| Kyoto Station / licensed film tie-in | Original station-event disruption template, without copying film characters or plot. | Pack theme checked; full mechanical and facility audit pending. |
| Naniwa / Osaka Towerkit | Original construction-dependent final-venue appearances and outcomes. | Publisher describes seven possible final variations; their exact item identities remain pending. |
| Christmas Story Towerkit | Original seasonal collection story with optional small puzzles. | Pack concept checked; complete object and puzzle inventory pending. |
| Downloadable tenants, films, signs, and pools | Data-driven original counterparts; E-tagged catalog entries remain auditable. | Exact released versions and all branded variants not fully verified. |

The publisher's pack descriptions establish these themes, not the newly written scenarios or proposed room contracts.[20] They are adapted within the user's existing thirteen-location roster; the source pack list does not automatically add new destination choices. Announced, cancelled, fan-modified, and later-series content must not be counted as shipped Tower II content without edition evidence.

## Specific verification gaps

The unresolved items are the complete named retail/restaurant roster and product menus; exact regional facility footprints and original unlock conditions; the detailed behavior of reported deluxe/DX banks and exterior video displays; the full released downloadable-object list; and every room, event branch, final item, and small puzzle in the Japanese Towerkits.

The new catalog includes original store variants so development can proceed, but those A entries do not close historical coverage gaps. Likewise, the public telephone, pool, branded-store counterparts, stadium, museum, and media-wall entries retain their reported/edition-specific status until their source editions are checked. No unverified original price, capacity, or performance figure is presented as authoritative.

## Release gate for an “all mechanics and rooms” claim

Maintain an item-level matrix with edition, source item name, translated alias, evidence location, behavior summary, Vertical District definition ID, accepted adaptation, test ID, and completion state. Compare manifests and visible build catalogs, not only genre descriptions. Record an explicit reason for every intentionally replaced licensed object or legacy-only behavior.

The reference-coverage claim passes only after all source items have a tested implementation or a documented equivalent, and all pending rows are resolved. Preserve the distinction between **documented in the design**, **implemented**, **tested**, and **historically verified**. At version 0.6 the design has been expanded; the game has not been implemented or audited to complete historical parity by this document edit.


# References and revision record

## Revision 0.8 / 30 September 2026

Restricted the dock / waterfront arrival terminal to Hawaii only, retaining Rank 4 and compatible waterfront-site requirements. Updated location selection, scenario compatibility, the Hawaii profile, transport and arrival rules, facility catalog, art guidance, Godot data/saves, migration checks, production gates, and automated acceptance tests. Other locations cannot enable docks through waterfront scenery, sandbox funds, rank overrides, or content packs. All seven ranks remain achievable without a dock. The subway eligibility matrix, Godot, approved pixel-art direction, 250-floor cap, thirteen locations, 87-entry catalog, and nine-facility 20-floor MVP are unchanged. This is a confirmed game-design choice; no new real-world transport research was required.

## Revision 0.7 / 27 September 2026

Restricted the existing subway facility to ten locations with qualifying operating networks and to compatible underground sites. Disabled the standard subway option for Abu Dhabi, Las Vegas, and Hawaii; distinguished monorail, above-ground rail, intercity services, and proposed lines from underground subway access. Added a dated location matrix, plot and Rank 4 checks, arrival/service rules, UI explanations, save migration behavior, and validation tests. Every standard location still supports seven-rank progression without a subway. Godot, the art direction, the 250-floor cap, all thirteen locations, the 87-entry catalog, and the nine-facility 20-floor MVP remain unchanged. Current transport evidence supports eligibility only; prices, capacity, site geometry, and contracts are original design proposals.

## Revision 0.6 / 27 September 2026

Expanded the full-game specification toward complete Tower II / Yoot Tower functional coverage. Added a structured room/facility catalog, configurable business and entertainment content, condo obligations, explicit hotel assignments, service logistics, public services, exterior advertising, external arrivals, multi-level interiors, connected tower wings/bridges, incident recovery, and original scenario-pack equivalents. Updated construction, economy, progression dependencies, UI, Godot data/saves, production gates, tests, and scope. The old 24-core-plus-six-prestige budget is superseded. Godot, the pixel-art direction, 250-floor cap, seven ranks, 13 locations, and the nine-facility 20-floor MVP remain. Section 20 identifies what has been checked and what is not yet verified; this revision does not certify exhaustive coverage of every regional release or branded variant.

## Revision 0.5 / 27 September 2026

Added a pre-build location selector and the 13 requested destinations, interpreting “Abu Dubai” as Abu Dhabi and Hawaii as a regional setting. Separated locations, scenarios, and difficulty; added provisional demand/challenge profiles, setup previews, local art kits, Godot data and save requirements, compatibility checks, rollout boundaries, and tests. All standard locations retain seven-rank progression and the 250-floor cap. The neutral 20-floor MVP and core room catalog remain unchanged. Gameplay profiles are design proposals, not current city data.

## Revision 0.4 / 27 September 2026

Raised the full-game cap to 250 above-ground floors, including ground level; up to ten basement levels remain separate. Landmark and ranks 6-7 now share the 250-floor permit. Updated construction bounds, full-height performance targets, validation tests, and confirmed decisions. Earlier rank permits, population and service gates, Godot, the approved art direction, and the 20-floor MVP are unchanged. The cap is confirmed; performance and balance remain unvalidated.

## Revision 0.3 / 27 September 2026

Expanded progression from five to seven ranks: Global Icon focuses on worldwide recognition, and Seven-Star Destination on a complete luxury hotel experience. Updated the progression table, qualification rules, rewards, international demand, hospitality operations, prestige UI, save requirements, full-game scope, development gates, and tests. Ranks 1-4, the Landmark population and height gates, Godot, the approved pixel-art direction, and the ranks 1-2 MVP remain unchanged. New thresholds are provisional. Rank 5 can still conclude an introductory scenario; the extended hospitality finale is optional.

## Revision 0.2 / 27 September 2026

Confirmed project decisions: detailed 2D architectural cutaway pixel art and Godot as the game engine. This revision updates the cover, high concept, interface guidance, Sections 13-14, development gates, risks, and committed decisions. Gameplay rules, the economy, numerical balance assumptions, and the MVP content scope are retained. Exact pixel dimensions, engine version, and scripting language remain implementation decisions.

## Reference game

[1] “Yoot Tower,” Wikipedia, consulted 26 September 2026. Retained from version 0.1; used only for the identification of The Tower II / Yoot Tower and broad reference-game context. https://en.wikipedia.org/wiki/Yoot_Tower

## Godot implementation references

Official Godot stable documentation consulted 27 September 2026. These references support engine capability statements, not unmeasured performance targets or the proposed game architecture. The stable documentation can evolve; record the pinned engine version at Gate A.

[2] Godot Engine. Overview of renderers. https://docs.godotengine.org/en/stable/tutorials/rendering/renderers.html

[3] Godot Engine. TileMapLayer class reference. https://docs.godotengine.org/en/stable/classes/class_tilemaplayer.html

[4] Godot Engine. Resources. https://docs.godotengine.org/en/stable/tutorials/scripting/resources.html

[5] Godot Engine. CanvasItem class reference: texture filtering. https://docs.godotengine.org/en/stable/classes/class_canvasitem.html

[6] Godot Engine. Multiple resolutions: stretch and integer scaling. https://docs.godotengine.org/en/stable/tutorials/rendering/multiple_resolutions.html

[7] Godot Engine. SubViewport class reference. https://docs.godotengine.org/en/stable/classes/class_subviewport.html

[8] Godot Engine. Command line tutorial: headless execution. https://docs.godotengine.org/en/stable/tutorials/editor/command_line_tutorial.html

[9] Godot Engine. Control class reference. https://docs.godotengine.org/en/stable/classes/class_control.html


## Location naming reference

[10] Experience Abu Dhabi. Official destination website, consulted 27 September 2026. Used only to verify the display name Abu Dhabi; no tourism statistics or economic assumptions are imported. https://visitabudhabi.ae/en

## Tower II / Yoot Tower coverage references

The following references were inspected or attempted on 27 September 2026. R/E codes in the catalog identify evidence for a facility's presence or reported origin only; the proposed gameplay contracts and rank allocation are new design work.

[11] Mike Shields. “Review: Yoot Tower.” ATPM 5.02, February 1999. Contemporary first-person review; the review body, not later reader comments, supports the catalog observations. https://atpm.com/5.02/page15.shtml

[12] TheTower II guide. “Construction and maintenance costs”. Used for the named facility categories and described service/incident costs, not imported prices. https://matanki-saito.github.io/thetowerII/technique/money1/index.html

[13] TheTower II guide. “Installing transport facilities”. Used for grouped elevator services and operational differences. https://matanki-saito.github.io/thetowerII/technique/elv/index.html

[14] TheTower II guide. “Traffic volume and tenants”. Used for circulation/noise relationships, attraction types, and selected dining categories. https://matanki-saito.github.io/thetowerII/technique/vol/index.html

[15] TheTower II guide. “Types of income”. Used for leased versus sold housing, refunds, hotel room types, and the development-office tenant. https://matanki-saito.github.io/thetowerII/technique/money2/index.html

[16] TheTower II guide. “How to build hotels”. Used for reception-room linking, housekeeping/service transport, room categories, and machinery reservations. https://matanki-saito.github.io/thetowerII/technique/hotel/index.html

[17] TheTower II guide. “For-sale housing investigation”. A player's observed household routine, school connection, salon visit, and reported public-telephone add-on. It is not a general demographic model. https://matanki-saito.github.io/thetowerII/memo/bunzyou/index.html

[18] TheTower II guide. “Creating a lobby”. Used for ground-lobby placement, multi-level lobbies, and wings branching above the base. https://matanki-saito.github.io/thetowerII/technique/lobby/index.html

[19] “Yoot Tower.” Wikipedia, inspected for secondary descriptions of regional content and branded/downloadable facilities. Same underlying source as reference [1]; reported items require an edition audit. https://en.wikipedia.org/wiki/Yoot_Tower

[20] OPeNBook9003. “What's Towerkit?” Original publisher overview, archived 21 May 2000. Used for the expansion concepts and the stated variation in final outcomes, not full item manifests. https://web.archive.org/web/20000521002924fw_/http://www.openbook9003.co.jp/tower2/towerkit/whats_tk.html

[21] TheTower II guide. “Q_A+.” Used only as a player-reported warning that TowerVision behavior differs by map; exact implementation remains pending. https://matanki-saito.github.io/thetowerII/memo/q_a/index.html

[22] Internet Archive. “Yoot Tower Manual (Mac).” Archive listing located; complete scan retrieval was unsuccessful in this research pass. Listed as a pending verification source, not evidence that its full contents were read. https://archive.org/details/page17-18/manual/_cover.jpeg

[23] Carbon-izer. “Yoot Tower Tips and Info,” with Tokyo, Hawaii, and Kegon item-guide links. Search results located the directory; direct page retrieval timed out. No exhaustive catalog claim is based on its uninspected contents. https://www.carbon-izer.com/yoot/yoot.html

## Location-specific subway references

Transport sources below were reviewed on 27 September 2026 for network existence or type only. Game eligibility is an interpretation using the definition in Section 11. No live fares, headways, construction permissions, or exact station layouts are imported. Proposed and unfinished lines do not establish an operating subway; review changes before shipping a new geographic profile.

[24] Tokyo Metro. Official English service and subway information. https://www.tokyometro.jp/en/index.html

[25] Osaka Metro. Official Subway Top Page and operating-line information. https://subway.osakametro.co.jp/en/

[26] Seoul Metropolitan Government. Movement: public transport and subway-route information. https://english.seoul.go.kr/service/movement/

[27] Roads and Transport Authority, Dubai. About Dubai Metro: operating metro services. Connection geometry remains a site-design requirement, not a claim of universal below-ground service. https://www.rta.ae/wps/portal/rta/ae/public-transport/metro/about-metro

[28] Metropolitan Transportation Authority. Text Maps for Subway Lines, New York City. https://www.mta.info/maps/subway-line-maps

[29] Shanghai Municipal Government. Metro: Travel Your Way. https://english.shanghai.gov.cn/en-TravelYourWay/20251010/6f1beb560360472b8edaffd6187f4988.html

[30] MTR Corporation. Service Hours: Hong Kong urban rail services. https://www.mtr.com.hk/en/customer/services/train_service_index.html

[31] Beijing Municipal Government. Subway: transportation information. https://english.beijing.gov.cn/travellinginbeijing/transportation/beijingsubway/

[32] San Francisco Municipal Transportation Agency. T Third Street: Muni Metro service and Central Subway route. https://www.sfmta.com/routes/t-third-street

[33] Chicago Transit Authority. How-To Guide: Riding the L. Explicitly distinguishes elevated, subway, and ground-level parts of the network. https://www.transitchicago.com/howto/riding-the-train/

[34] Las Vegas Monorail. About the Las Vegas Monorail: route and service identity. The game does not equate this monorail with an underground subway. https://www.lvmonorail.com/vegas-taxi-alternative/

[35] Honolulu Authority for Rapid Transportation. Rail FAQs: current Skyline alignment is elevated except for an at-grade section. https://honolulutransit.org/faqs/

[36] Abu Dhabi Mobility. Current public-transport service directory. No operating urban subway was verified from the reviewed official information; this supports a conservative disabled profile, not the absence of every rail project. https://admobility.gov.ae/en

[37] Experience Abu Dhabi. Getting around Abu Dhabi: official transport-options overview. Used with [36] to check current service categories; intercity rail is not treated as a subway. https://visitabudhabi.ae/en/plan-your-trip/getting-around-abu-dhabi
