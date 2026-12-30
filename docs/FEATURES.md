# Playing Vertical District 0.4.0

Press **F4** for [Tower Activity](TOWER_ACTIVITY.md). Check the morning rush, daily sales, room presence and power demand, then choose a physical shaft to manage in F10.

You run the whole building. Room placement determines who has a reason to visit. Transport, maintenance, prices and opening hours determine whether they arrive, stay and pay.

Press **U** to open **Build → Utilities** for power, water, climate, telecom, waste, maintenance and [operations crews](UTILITIES.md#operations). [Restore water to a 36F hotel](UTILITIES.md) and learn to read the service map, size backup equipment and manage repairs.

Use **Build → Structure** to drag an elevated hall or join two wings with a pedestrian bridge. You can run elevators, stairs and two-way escalators directly through the halls. See [Sky Lobbies and Skybridges](SKY_TRANSFERS.md) for the controls, prices, traffic counts and playable example.

[Edit the room sprites](ROOM_SPRITES.md) to change interiors, storefronts and equipment in the project or the Windows game.

The [20 Standard Office variations](standard-offices.png) share the same modern glass wall. Move the preview five bays to see the next arrangement. Occupants face their desks and only the screens in use light up.

The [five Broadcast Offices](OFFICES.md#broadcast-office) use matching window panels on both floors. Each studio has its own video wall, camera and on-air equipment.

The [other 23 office types](OFFICES.md#choosing-an-office-layout) each have ten interiors with the same glass panels. Compare [ten Engineering Firm layouts](office-variants.png) or [six multi-storey offices](office-interiors.png). Moving one office width to the right advances one layout. Moving up one floor advances three. Your placement preview shows the exact layout the office will keep when you reload.

**Build → Offices → Company names** lets you [browse suggestions, rename a company or change the location for future names](COMPANY_NAMES.md).

**Build → Offices** includes [24 large offices and headquarters](OFFICES.md) alongside the original small office. Compare the [pixel-art cutaways](offices-gallery.png), set daily rent in **Manage → Pricing → Offices**, and use **Analytics → Offices** to investigate delays floor by floor.

## Start playing

Extract the Windows ZIP containing this guide and launch `VerticalDistrict.exe` from that folder. From a source checkout, open `project.godot` in Godot 4.7.2 .NET and press **F5**. Choose **New Game → Empty foundation → Start Game** to [build an entrance](#build-the-entrance-first). Choose **Tokyo Central · Morning rush** to inspect a working tower with 12 above-ground levels including G and three basements.

The clock stays stopped on the title screen. Use **↑ / ↓** or **Tab** to move, **Enter** to choose, **← / →** on sliders and **Escape** to go back. In Credits, use the arrows, **Page Up / Page Down** or the mouse wheel to scroll.

![Fresh launch with New Game selected and a three-floor entrance at street level.](title-screen.png)

- **New Game** lets you name your tower and choose a starting point. For regional games, select a location and building site. Standard sites start at rank 1 with $2.5 million. Sandbox starts with full building permits and $25 million. Earned titles begin at Local. Operating examples spend part of that budget on construction. The site notes show subway and dock access. For the [24 × 3 Subway Concourse](SUBWAY.md), start on a connected transit plot. Choose **Start Game** to enter construction or **Back** to cancel.
- **Civic Center tutorial** and **Tokyo Central · Morning rush** have fixed locations. The office commute and two-bank transfer use a regional site and the normal budget. **Manage → District → New district** reopens the same choices during play.
- **Manage → District → Return to title** asks whether to save. **Save and return** opens the save menu and returns to the title after a successful write. **Leave without saving** discards changes since the last save. Both leave unbuilt blueprints behind. **Cancel** keeps playing.
- **Continue** opens the newest compatible primary save at its saved speed, including pause. It stays disabled when none is available. **Load Game** lets you [browse checkpoints and recover backups](#controls-and-saves).
- **[Settings → Interface](INTERFACE.md)** has separate sliders for menu scale and text size. **F6** opens this page directly.
- **[Settings](SETTINGS.md)** lets you preview audio, text size and title motion. **Apply** saves pending edits. When you use F6 to open Interface, Apply returns to the previous screen. **Cancel** discards edits since the last Apply. **Reset Category** changes only the draft. **Quit** exits the game. Escape at the title stays on the menu.

All 13 locations have original pixel-art skylines and furnished interiors. Illustrated patrons appear in the room artwork. The moving passenger sprites have individual simulated journeys. Click a moving passenger to inspect them, or select a traveler in **Manage → District → People and journeys** to find them inside a room or car. Clouds, daylight, city lights and local traffic follow the simulation clock. **Settings → Backgrounds** controls visual detail, motion, parallax and weather. [Compare all 13 locations at four times of day](BACKGROUNDS.md).

![Tokyo Central with construction categories to the left of the cutaway and the selected property on the right.](district-overview.png)

## Follow a household or worker

Choose **New Game → Inhabited tower · Tokyo → Start Game**. This four-level sandbox starts at 07:55. The first eight workers need two elevator loads. Their company pays one lease. At noon, follow one worker from a desk to the café and back. Check the wallet before and after the meal. Watch hotel check-ins after 14:00, move-ins after 18:00 and evening shopping after 19:00. [Scenario guide and annotated schedule](INHABITED_TOWER.md)

Open **Manage → District → People and journeys** and filter for **Being served**. The inspector shows the destination, order, waiting time and remaining budget. A gold ellipsis marks a queue, a green hourglass marks a timed purchase and a blue hourglass marks a staff job. A red exclamation point indicates trouble with a journey.

![A shopper with a quoted order, visit clock and wallet](management-shopper.png)

Use **Manage → District → District management → Activity diagnostics** to check candidates, admissions, destinations reached, completed services, payments, departures, trips and the last access problem. Compare the room’s available places with its actual opening hours, staff, utilities and routes.

## Read the tower

The top strip shows the game date and clock, available cash, today’s operating result, people physically inside and registered members of leases and owner households. The five-star **Tower Rating** reflects satisfaction. **Alerts** counts active issues across the tower and opens [Analytics](ANALYTICS.md) so you can inspect the evidence, affected rooms and elevator banks. Select **[Rankings](PROGRESSION.md)** on the top bar or press **F7** to see your earned rank out of seven. Choose a rank to compare your population and satisfaction with its requirements. The next rank also shows your consecutive qualifying days.

Click a room with the selection tool to open its inspector. In Manage, select **Inspect** in the room details. The inspector’s **Overview** tab shows current occupants, rent or revenue, satisfaction, maintenance and operating status. Hover over the status value for the reason a room needs attention.

| Inspector tab | What to look for |
|---|---|
| Tenants / People | Offices and rental homes show the lease, renewal day and assigned members, including those outside the building. Other facilities list the people assigned to them. |
| Finances | Review the room’s receipts, payments, daily upkeep and wages. **View transactions** opens its ledger. |
| Details | Check the room’s floor and bay, staffing, cleanliness, construction cost and salvage value. |

The left sidebar has two tabs. **Build** opens seven construction categories, including **Shops**. Select a category to see its tools, then choose **All building tools** to return. **Manage** opens the [management directory](MANAGE.md). Both tabs keep your chosen clock speed.

Use **Search rooms, tenants…** in the bottom toolbar to find an existing room by facility name, tenant or floor label. Click a result or press **Enter** to select the first match. The camera centers on that room and opens its inspector. Press **Escape** to dismiss the finder. The search inside **Build → Rooms** finds facilities available for construction.

The bottom toolbar also contains simulation speeds, fullscreen, **Blueprint** and the **Analytics** chart button. **View** switches the cutaway between **All**, **Transport**, **Tenants**, **Utilities**, **Satisfaction** and **Traffic**. Choose **All** to return to the architectural view.

## Manage rooms and services

Open [Manage](MANAGE.md) and choose **Tenants & rooms**. **Rooms** lists built spaces, including vacancies. **Tenants** counts one lease per company or household. Select a row or click a room in the cutaway. **Locate** centers the camera. **Overview** shows available actions, including asking rent for a vacant rental or a renewal offer for an active lease.

Open [**Manage → Pricing**](PRICING.md) and choose **Offices**, **Residential** or **Hotel**. Set a daily rent, a one-time condo sale price or a nightly rate. To start with a particular room, use its price action in the inspector. The clock pauses while you edit. **Enter** applies the amount to that unit. **Apply to all of this type** includes eligible rooms of the same design across the tower, even those hidden by search.

Vacancies use the new price immediately. Current tenants keep their signed rent until they accept a renewal. Guests with bookings and buyers with accepted offers keep their agreed prices. [See how Standard Office reviews and larger company searches work](OFFICES.md#rent-and-renewals).

Choose **Operations** to review businesses, products and staffing. **Building health → Active jobs** shows work in progress and blocked assignments. **Policies** controls elevator bank access. **District** contains saved games, guides and journey tools.

**View reports** opens [Analytics](ANALYTICS.md) with the room’s financial transactions. Try **Traffic → Show on tower** to compare current queues with completed elevator waits. Choose **Overview → All floors** to inspect a floor without moving the camera. Use **‹ Manage** to return to the directory.

## Your first two mornings

1. **Start Civic Center while paused.** You have $350,000 at 06:00. The objective card selects the tool you need. Drag a one-floor lobby on G, drag across bays 1–32 on floor 01 and drag a local elevator from G to a covered bay on 01.
2. **Give the tower a working population.** Four offices fit on one floor. Put the utility plant and service room where staff can reach them. Place the café and a public restroom on the same floor. Leave no more than six intervening bays between their frontages.
3. **Watch the rush.** Run the clock through 08:00. Under **Manage → District**, use **People and journeys** or **Transport** to inspect a worker or a waiting queue. After the first arrivals, connect the two floors with stairs near the busy approach. Stairs also give maintenance workers a route upstairs.
4. **Read the accounts.** Find office rent and completed café orders in **Manage → Finances → Transactions and upcoming bills**. Wages and upkeep settle at midnight. **Manage → District → District management** lists the conditions for the next permit.
5. **Compare the second commute.** The guide shows actual worker counts and mean entrance-to-desk times for the first and latest mornings. Your layout determines the result. Extend support and level 01 through bay 40. Add four more offices in bays 21–40. Eight fully leased offices register 64 workers, enough for the two-day Established target.

Start the eight offices at bays 1, 6, 11, 16, 21, 26, 31 and 36. A local elevator at bay 26 and stairs at bay 3 can pass through the offices.

## Build the entrance first

On **New Game → Empty foundation**, the grey row marked **G** is the permanent foundation. You need a lobby there before you can add or extend any floor, including a basement. An upper transfer room cannot unlock construction. A closed ground lobby still provides structure, but people need an open entrance to arrive.

1. Press **L** or choose **Build → Rooms → Lobby**. Click **1 Floor**, **2 Floors** or **3 Floors**. Keys **1**, **2** and **3** work while the tool is active.
2. Hold the left mouse button on **G**, drag sideways and release. A click builds a single bay. You can reverse direction or move the pointer vertically. The selected height and base stay fixed.
3. Press **F** and draw the first regular floor above the ceiling. Connect the new floor to G with transport. An elevator can cross the open hall, with doors only where there are real landings.
4. To widen the lobby, press **L**, select the same height and drag across an edge. A blue **=** marks existing bays. A green **+** marks new bays. A blocked drag adds nothing. Escape, a height change or release over a panel cancels the gesture.

| Height | Entrance hall | Cost per new bay | Ten bays | First regular floor above |
|---|---|---:|---:|---|
| 1 Floor | [Street Lobby](lobby-1.png) | $2,000 | $20,000 | 01 |
| 2 Floors | [Gallery Lobby](lobby-2.png) | $3,250 | $32,500 | 02 |
| 3 Floors | [Grand Lobby](lobby-3.png) | $4,750 | $47,500 | 03 |

![Extending a Grand Lobby across six existing bays and three new bays. The redrawn ceiling supports level 03.](lobby-extension.png)

For example, build a **3 Floors** lobby across bays 8–17, then drag from bay 15 to 20. The second release adds just three bays for **$14,250**. People walk through G. The space above them on 01 and 02 stays open. Choose a new empty site to try another height. Changing the selector never resizes an existing hall.

Keep the lobby in one continuous run. Include any gap in the drag if you want to close it. Floor sections outside the lobby footprint can still branch into separate wings. In **Blueprint**, stage the lobby first and then add floors. [More examples and test evidence](LOBBY_CONSTRUCTION.md)

## Build across 256 bays

You can build from bay **1** to **256** on every standard site. Older towers have 224 more bays of vacant land on the right. Hold the middle mouse button and drag the view left to reach them. In selection mode, zoom out with the wheel until the numbered ruler appears. Cyan marks show street-level frontage. Zoom in over the bay you want to develop.

Build a lobby on **G** first. Extend an existing lobby at the same height and drag a supported floor across the old edge. Each additional floor bay costs **$156.25**. The first 32 bays cost **$5,000** and a full 256-bay floor costs **$40,000**. [See the lobby extension, floor preview and shop at bay 256](WIDE_SITES.md).

## Drag a floor or extend a wing

1. On the Tokyo Central morning scenario, press **Space** to pause and **−** twice to show the space above the roof. Choose **Build → Rooms → Floor** or press **F**.
2. Hold the left mouse button on level **12**, immediately above 11. Drag from bay **2** to **4**. Both endpoints count. The yellow outline marks your starting bay. You can reverse direction or move vertically without leaving level 12.
3. Check the level, width and quote, then release to build three bays for **$468.75**. A click builds a single bay. The tool stays selected.
4. Drag from **2** to **6**. The three blue **=** bays already exist. Only the two green **+** bays cost money, for a total of **$312.50**. Dragging over them again costs $0 and adds no ledger entry.
5. Build a separate section farther along 12. The gap stays open until you explicitly include it in a drag. People need a continuous corridor or a route through other floors to reach the next section.

![Extending a populated floor. The preview distinguishes existing and new bays.](floor-extend.png)

**Blocked** means the entire release will be rejected. An **X** marks a conflict. Each upper bay needs support directly below. Excavation needs coverage directly above, toward G. A lobby ceiling supports the first normal floor above it. A sealed shaft can cross the open space. Stairs and escalators carry people through a tall lobby on their own three-bay landings. Elevator doors still require solid floors. The game adds no implicit slabs. An access warning still allows unfinished construction. Connect the new space to an open lobby when you are ready.

**Escape** or right click cancels a held drag. Switching tools, losing focus or releasing over the menus also cancels it. Saving during a gesture records only completed purchases. The **Blueprint** tool supports the same gestures and prices, with undo before payment.

## Build, inspect and revise

| Action | How it works |
|---|---|
| Place a room | Open **Build → Rooms** to search the complete catalogue, or open **Shops**, **Restaurants & Cafés**, **Residential**, **Hotel**, **Transport**, **Utilities**, **Leisure**, **Services** or **Decor** for a shorter list. Select a facility and point at a bay. The cutaway previews its footprint and explains a rejection. Click to pay and build. |
| [Add a public room](DECOR.md) | Open **Build → Decor → Rooms** or press **O**. Choose from 42 rooms, including [18 small rooms](DECOR.md#small-rooms) for gaps one or two bays wide. Visitors take short breaks when their schedules allow. |
| [Furnish a lobby](DECOR.md) | Choose **Decor → Pieces** to place one of 48 designs in a lobby or the original Double-height Atrium. Choose **Inspect** to select a piece, change layers, move it or preview the refund. |
| Build a shop | Choose **Build → Shops → Convenience Store**. The store opens at rank 2 and costs $17,000 for eight bays on one level. It admits 18 shoppers and has [20 storefront designs](convenience-stores.png). Hover over the card for staffing and upkeep. Point at the tower to preview the footprint, then click to build. Press **Escape** to cancel placement and again to return to the categories. |
| Open a [fashion shop](SHOPS.md#fashion-and-accessories) | Choose **Build → Shops → Fashion & Accessories**. Clothing and Shoes hold 25 people in ten bays each. Children's Clothing and Bags & Luggage hold 20 in eight bays each. Each shop offers 20 designs. [Watch them in action](fashion-shoppers.gif). |
| [Watch shoppers](SHOPS.md#shopper-animations) | Zoom in on one of the nine stores with branded interiors. Customers handle merchandise, line up and pay. Uniformed cashiers scan items and bag purchases. [Compare light and full stores](shops-motion.gif). |
| Open a [Computer Store](SHOPS.md#computer-store) | At rank 4 choose **Build → Shops → Computer Store**. Build a 10 × 1 store with 25 places and two tills for $61,000. Shift the preview by ten bays to cycle through [20 designs](computer-stores.png). |
| Open a [Sporting Goods Store](SHOPS.md#sporting-goods-store) | At rank 3 choose **Build → Shops → Sporting Goods Store**. It costs $38,000 and holds 25 shoppers on one floor. Shift the preview by ten bays to cycle through [20 designs](sporting-goods-stores.png). |
| Open a [Video Game Store](SHOPS.md#video-game-store) | At rank 3 choose **Build → Shops → Video Game Store**. A store costs $35,000, occupies eight bays on one level and holds 20 shoppers. Move the preview eight bays to see the next of [20 brands](video-game-stores.png). |
| Open an [Electronics Store](SHOPS.md#electronics-store) | At rank 4 choose **Build → Shops → Electronics Store**. Allow 12 bays on one level and $56,000. The store holds 30 shoppers. Shift the preview by 12 bays to cycle through [20 designs](electronics-stores.png). |
| Add a floor or basement | First build a lobby on G. Choose **Build → Rooms → Floor** and drag across supported bays. G is the permanent foundation. Basement levels run from B1 to B10. The tallest permitted upper level is 249. |
| Plan several purchases | Choose **Blueprint** in the bottom toolbar or sidebar. Select slabs and rooms as usual. The plan holds the clock and shows the total. **Undo** removes the last item. **Discard** releases the whole draft. **Build plan** checks the entire order against the current tower and charges only when the whole plan fits. |
| Find an unlock or cost | Open **Manage → District → Facility guide**, or expand **Catalogue filters** inside a build category. The guide shows dimensions, staff, price, upkeep, opening hours and site requirements. |
| Inspect overlapping objects | Use **Inspect room** or **Inspect transport** in the transport tool list. Rooms, shafts and stair landings retain separate selections. |
| [Remove transport](DEMOLITION.md) | Press **X**, click a shaft or flight and confirm. Removing a bank takes all its cars and stops. Stairs and escalators come out one flight at a time. Rooms and floors stay. |
| [Demolish a room](DEMOLITION.md#remove-a-room) | Select the hammer or press **X**. Hover to see the entire target and cash change. Shift-click for a room behind transport. Click once for an empty room. Review leases, guests or jobs before confirming a busy one. Floors, shared lifts and neighbors stay. The tool stays on until you switch or cancel. |
| Remove a floor | **Build → Rooms → Remove floor** clears all sections on an empty outer level. Clear transport and active journeys first. Clicking a gap does nothing. Floor removal pays no salvage. |

Open [**Build → Restaurants & Cafés**](DINING.md) just below **Shops** or press **N**. Browse **All (32)**, **Restaurants (20)** or **Cafés (12)**. Switching tabs keeps your search. The counts reflect your search and rank filter. A dining result in **Rooms** opens the matching tab and highlights the venue. Click its unlocked card to start a placement preview.

Use the facility guide to [compare all 64 menu items](DINING_CATALOGUE.md). After construction, **Manage → Orders** controls the current offer and **Analytics → Dining** tracks today’s bills, handoffs, waits and sales. Build the original **Corner Cafe** from **Rooms**.

Open [**Build → Services**](SERVICES.md) or press **G** for Healthcare, Education and Convenience. To build a Janitor Station or another crew facility, press **U** and select **Operations** in **Utilities**. Compare [prices and staffing](SERVICES_REGISTRY.md) or browse [the room gallery](services-gallery.png). Use **Manage → Operations** for shifts and fees, and **Analytics → Services** for queues, costs and crew travel.

Open [**Build → Leisure**](LEISURE.md) or press **B**. Choose from [24 ticketed venues](leisure-gallery.png) or open Classic for the Screening Room and Event Hall. Inspect a venue and choose **Tickets** to see reservations, set admission prices and stagger group exits.

Open [**Build → Hotel**](HOTEL.md) or press **J**. Choose from [16 guest designs, 8 suites and 8 facilities](HOTEL_CATALOGUE.md), plus the original Hotel Room. A Standard Double or Twin starts at $200 per night. Both need a route from the lobby. Place a Housekeeping Station or connect a Janitor Station from **Utilities → Operations**. The lobby stays in **Rooms** (**R**).

Choose **Analytics → Hotel → Reservations** to [book a stay](hotel-calendar.png) or inspect a room in **Manage → Tenants & rooms → Rooms → Booking**. Choose dates, beds and party size. A room can take a new booking on checkout day, but the next party needs to wait for cleaning.

Open [**Build → Residential**](RESIDENTIAL.md) or press **H** to compare 16 rentals and 17 condominiums. Filter by tenure or star a favorite. The cards show the household limit, resident capacity, rank, footprint, construction cost, upkeep and asking rent or sale price. Reserve both rows for a two-storey home. Use Manage to move a rental household together once everyone is out. Selecting a card starts a preview. **Esc** cancels the preview and a second **Esc** returns to the categories.

Browse [32 shops in seven groups](SHOPS.md). Search by name or merchandise, sort by rank, cost or width, and check **Manage → Orders** to follow customers or pay for a late shift. The card reports your budget separately from the conditions at the cursor. An available shop still needs a clear, supported footprint and customers need a route from the lobby. **Rooms** lists the same shops in the full catalogue.

Room salvage returns 50% of actual construction spending, rounded down to the cent. If a red cross appears, read the reason before trying again. A sold condo needs a buyback at the recorded purchase price and time for the owners to leave. An unpaid invoice or missing exit also blocks removal.

Blueprints cover floor slabs and facilities. Build transport through its dedicated tools. Saving during planning saves your committed tower. The draft stays in the current play session until you commit, discard, load or start another district.

## Keep people moving

Open **Build → Transport**. Click the leftmost bay of the lower landing for **3 × 1 stairs or escalators**. The tool stays active for the next pair of floors. Drag up or down for a local, express or service elevator. Build floor slabs first. The shaded bays show spacing between installations. A yellow access warning lets you build now and connect to the lobby later.

### Transport through any room

Elevators, stairs and escalators can cross **every room type**, including single-floor offices, homes, shops, hotel rooms, restaurants, venues and services. A shaft can serve a different business on each level. The room keeps its people, capacity and contracts. Keep the two open bays above the Seven-Star Sky Suite lounge clear. Its private stair serves guests and staff.

- **Build transport first** if a room needs access before construction. Lay the slabs, connect the floors, then place rooms over the route.
- **Add transport later** by dragging an elevator through existing rooms or clicking each lower landing for stairs or escalators. Leave one bay between separate installations. Move any individual decoration that blocks the installation.
- **Inspect room** reveals the full interior behind a shaft or flight. **Inspect transport** selects the connection instead. **Remove transport** leaves the room in place, though losing its only route can interrupt business.

![A local elevator, stairs and two-way escalators crossing six floors of shops, offices, venues and services. The inspector shows the design agency on 06.](all-rooms-game.png)

### Transport through multi-storey rooms

You can place a stop or landing on every supported level within a single room.

1. Lay a slab under every occupied level. For a five-floor headquarters above the lobby, drag a **Local elevator** from G to 05 inside the planned office. It starts with all six stops enabled.
2. Place the headquarters on 01. Its employees need a route to the lobby and back on **each** floor. Other rooms keep their normal entrance, even if a lift stops on an upper level.
3. For a second route, leave a bay between the shaft and the stairs. Click G, 01, 02, 03 and 04 in the same column to join all five floors. Stack escalators the same way. Every installation includes a return lane.

![An elevator, stairs and two-way escalators serving all five floors of one headquarters. The elevator inspector shows stops G through 05.](passage-game.png)

### Escalators in a tall lobby

Choose **Build → Transport → Escalator · 3 bays**. Click the leftmost bay of the lower landing. One purchase builds both lanes. In lobbies you see the escalators head-on. People go **up on the left** and **down on the right**. Outside the lobby, [diagonal runs](escalator-side.png) alternate slope from floor to floor. Both views have red handrails, clear glass panels, moving silver steps and illuminated arrows.

A **3 × 1** flight costs $7,000. For a tall lobby, first build a floor above all three bays. Then point at G for a **3 × 2** Gallery Lobby run or a **3 × 3** Grand Lobby run. The [placement preview](escalator-preview.png) shows the total before you click. Existing escalators carry passengers both ways when you load an older tower. See the [placement guide](LOBBY_CONSTRUCTION.md#escalators-in-a-tall-lobby) for prices and repairs.

![Front-facing escalator with red handrails and two parallel lanes in a Grand Lobby](escalator-lobby-3.png)

### Stairs in a tall lobby

Build the floor directly above the lobby. Choose **Build → Transport → Stairs** and point at **G**. Keep the three highlighted bays inside the same lobby. The preview shows the full height and price. Click once to build **3 × 2** stairs in a Gallery Lobby or **3 × 3** stairs in a Grand Lobby. The glass rails leave the room visible as people climb.

Select **Remove transport** to take out one flight at a time. Click the missing flight’s lower landing with **Stairs** to repair it. The [lobby guide](LOBBY_CONSTRUCTION.md#stairs-in-a-tall-lobby) shows both heights and their costs.

![People climbing the open staircase in the Grand Lobby](stairs-commute.png)

### Change stops and check service

Use **Inspect transport** to select a shaft. **Hide shaft** reveals rooms behind it. Click a floor number to change service once cars have stopped and unloaded. **Edit extent** lets you drag the top or bottom handle. New landings start with service disabled, marked ×. **Configure bank** opens shared settings in [Elevator Management](ELEVATOR_MANAGEMENT.md#configure-bank). Switch to **Cars** for individual routes and schedules. **Remove transport** leaves the room intact.

The **Traffic** overlay shows where people move through your tower. The bank inspector shows calls, people aboard, destinations and waits. **Manage → District → People and journeys** lets you locate a person even when they are inside a room or car. Depot staff commuting to work and crew members on an active repair have different travel permissions. Duty routes need stairs or service elevators.

Choose an elevator under **Build → Transport** and drag up or down to build a shaft. At **Rank 3**, [high-capacity elevators](HIGH_CAPACITY_ELEVATORS.md) add 24-seat local cars (2 × 1 bays) and 32-seat express cars (3 × 1 bays). Both use ordinary elevator dispatch and skip unrequested floors. Drag either end to extend a shaft and click floors in the inspector to enable stops. Both shafts can pass through rooms and finish on the highest built floor. Every elevator includes [automatic machinery](HIGH_CAPACITY_ELEVATORS.md#automatic-machinery-rooms) one level above the shaft, even above the roof. Use **Bank options** or **F9** for 1–4 shafts, 1–8 cars per shaft and intermediate express stops.

Double-click a shaft, press **F10** or open **Manage → Transport → [Elevator Management](ELEVATOR_MANAGEMENT.md)**. Select a shaft and car to set [passenger stops by time](ELEVATOR_MANAGEMENT.md#passenger-stops-by-time), choose [all-day or scheduled standby](ELEVATOR_MANAGEMENT.md#daily-standby-schedules), set [service hours](ELEVATOR_MANAGEMENT.md#service-hours), check coverage, add or remove a car, or suspend a high-capacity car. Use [Copy to all cars](ELEVATOR_MANAGEMENT.md#copy-settings-within-a-shaft) inside one shaft. [Copy to shafts](ELEVATOR_MANAGEMENT.md#copy-to-shafts) matches car numbers or applies one template across any selection of shafts, banks and wings. Review each forecast with its status button. A full shaft holds 192 riders in Large Capacity or 256 in Express Large Capacity. Adding a car uses the lowest vacant slot in the selected shaft and costs only the car price. Empty high-capacity shafts remain available for refitting. Each car keeps its number, route and standby choices across saves. Choose **By time** to set a floor or **Hold** independently for Morning, Lunch, Evening and Night. Passenger calls take priority.

Select a shaft and choose **[Maintain elevator](DEMOLITION.md#maintain-an-elevator)** after it shows wear. The inspector shows condition, remaining work and crew access. Parts cost $125 for preventive maintenance or $250 for a fault repair, billed on completion. A preventive work order opens at 40% condition. If equipment reaches zero after the warning period, the bank goes out of service and discharges its riders safely. Janitor Station and Maintenance Shop crews give elevator faults and preventive orders priority over all room work. A recalled worker returns safely, and the interrupted job keeps its remaining work. Provide crew access to the lowest landing and money for parts. Each bank loses at most one condition point per two-hour period of use, so even a heavily used new bank takes about five game days to need automatic maintenance. Idle banks stay at their current condition. Preventive work takes 10 worker-minutes and a fault repair takes 30. A repaired bank resumes service.

## Operate a mixed-use district

| Facility or system | Decisions you can make |
|---|---|
| Offices and apartments | Set asking rent, inspect an agreed lease and follow persistent workers or residents. Changing the asking price affects new terms. Existing agreements keep their rent. |
| Condominiums | Sell to a household, track ownership and buy back the recorded purchase before redevelopment. Sale proceeds and rental income use different contracts. |
| Cafés and shops | Set prices and staffing, then observe arrivals, browsing, queues and completed sales. Convenience Store, Corner Cafe and all 32 specialist kitchens offer a choice of assortments. Customers keep their accepted price and service time. Payment and the cost of goods or ingredients post together on completion. Visitors have a finite budget. A working nearby restroom raises café demand by up to 12 points. |
| Hotel rooms | Open **Booking** in Manage to inspect reservations, check-in, checkout and room readiness. Dirty rooms need an available cleaner with a valid duty route before the next booking. |
| Service, utility and security rooms | Add service capacity, dispatch cleaning and repairs, supply utilities and provide security coverage as the population grows. Inspect the reason when a room cannot operate. |
| [Cinema](LEISURE.md#modern-cinema) | At rank 3, open **Leisure → Shows** for the 230-seat Cinema. Watch the crew install it, follow a live show or try any of 50 animations with the audience slider in **Preview activity**. |
| Classic Screening Room, event hall and billboard | Select a film, prepare an event or earn exposure income. These are early operating models. The full design specifies additional ticket, campaign and venue contracts. |
| Parking, subway and dock | Drivers keep their basement space and parking fee reserved while making a purchase upstairs. Terminals bring visitor groups into the building. At Rank 4 on a connected plot, open **Build → Transport** and place a [24 × 3 subway](SUBWAY.md) for 1,300 people from B3 or deeper. Connect the bottom-left bay to the ground lobby in both directions. Trains run every ten minutes from 06:00 to midnight. Morning and evening rush hours can fill all 1,300 places when businesses have enough demand. Select a station to compare **At station** with **Last train**. The dock requires Rank 4 and a Hawaii waterfront. |

### Neighborhood effects

Offices benefit from an operating café or atrium nearby. Shops, cafés and atria improve convenience for homes and hotels. A busy screening or event, kitchens, utilities, parking and terminals can disturb rooms where people sleep. The inspector identifies the source, so you can move a future placement, close a noisy venue or insulate the affected room.

Effects reach across up to five intervening bays and one adjacent floor. Influence weakens with distance. The strongest amenity and strongest disturbance count. Fit **acoustic insulation** through facility controls for $3,000 to halve received noise in one apartment, condo or hotel room. Its cost appears in the facility ledger.

### Finances and permits

**Manage → Finances** separates posted income and expenses, outstanding obligations and estimates for the next settlement. Open **Transactions and upcoming bills** to filter the ledger by billing day or facility. **Daily reports** shows closed-day results and traffic. **Manage → District → District management** shows complaints, crews, demand and the next promotion requirements. The seven standard ranks allow up to 250 above-ground levels, including G. A sandbox site starts with full building permits and $25 million. Geographic construction requirements still apply.

## Controls and saves

| Control | Action |
|---|---|
| Space, or the footer speed controls | Pause or resume. **Normal**, **Fast** and **Fastest** run at 1×, 2× and 4×. One real second advances one game minute at 1×. You can inspect and build while paused. |
| Arrow keys, WASD or middle drag | Pan the cutaway. Enable edge scrolling in Controls & Camera. |
| Mouse wheel, + or − | Zoom the cutaway. |
| Home | Return the camera to its street view. |
| F11 or the fullscreen button | Preview a display change in a standalone game. Choose Keep within 15 seconds or the window returns to its previous state. |
| F, V, X | Select Floor, inspect or demolish a room or transport. Escape or right click cancels the active tool. |
| Ctrl+S, Ctrl+O | Open Save game or Load game. Use Cmd in place of Ctrl on macOS. |
| F5 | Update the active tower's quick save. |
| Ctrl+F, Up/Down, Esc | Focus search, browse files or close the frontmost dialog. |
| Top-right gear or P | Open the pause menu to save, load or change settings. **Resume** returns to the tower at the previous speed. |
| F6 | Open [Settings → Interface](INTERFACE.md) or cancel the preview. |
| Ctrl + plus / minus / 0 | Increase or decrease menu scale, or turn Auto back on. Text size stays the same. |
| Pause menu → Settings | Change display, four audio levels, key bindings, camera, scale, tooltip delay, motion, contrast and autosaves. Closing Settings returns to the pause menu. |

Change shortcuts in [Settings → Controls & Camera](SETTINGS.md#controls--camera).

### Keep several checkpoints

See the [save browser screenshot and verification notes](SAVES.md).

Choose **Save game**, enter a name of 1–64 visible characters and choose **New save**. For example, save **Before the skybridge**, build the connection and use **New save** again for **Floor 25 connected**. Both files keep their own balance, passengers and construction state. Repeated names have short file IDs.

| Action | What happens |
|---|---|
| Load game | Search by name, tower, city or ID. Compare the preview drawn from the saved layout, in-game clock, UTC save time and backup status. Confirm before replacing an active tower. |
| Overwrite | Confirm the selected manual save. Its previous version becomes the backup. |
| Recover previous | Open the backup paused, even if the primary file is damaged or missing. Choose **New save** to keep a separate copy. Recovery leaves both versions untouched. |
| Rename | Change the save's display name. |
| Delete | Check the name and ID before confirming. **Deletion permanently removes the file and its previous version.** |
| Export copy | Choose an unused path for a portable `.vdsave` file. |
| Import file | Open a portable file from **Load game**. A valid import appears as a new manual save for an independent tower. Inspect it before loading. |

Manual checkpoints from the same tower share one quick save and an autosave rotation. Select **Independent tower** before loading to play a copy with its own quick save and autosaves. Starting a new game also creates a separate history.

By default, the game rotates through three autosaves every five real minutes of active play. Pauses, modal menus and loading stop the countdown. In **Settings → Saving & General**, turn autosave off or choose an interval of 1–60 minutes and 1–10 copies per tower.

Files live under `user://vd_saves/`. The first scan imports supported older saves from `user://saves/` into new manual slots and leaves the originals untouched.

## Art and type credits

Vertical District’s architectural cutaway, skyline, room illustrations, passenger graphics and interface artwork were created for this game. The title theme “After Five” is an original 16-bar loop with piano, strings and bass.

**Jersey 10** is by the Soft Type Project Authors. **Pixelify Sans** is by the Pixelify Sans Project Authors. Both are distributed under the SIL Open Font License, Version 1.1. The Windows package includes the license texts as `Guide/Jersey10-OFL.txt` and `Guide/PixelifySans-OFL.txt`. The source checkout contains the fonts and licenses in `Assets/Type`.

## Design coverage

This version uses a 256-bay plot with independently buildable sections and provisional prices and permit thresholds. The design describes a 64-cell Civic Center prototype and an eventual catalogue of 87 facilities, upgrades and building elements. The accompanying crosswalk identifies the playable counterparts, partial implementations and remaining production work. [Design coverage](GDD_COVERAGE.md) · [Original design document](Vertical_District_GDD_v0.8.md)
