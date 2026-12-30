# Elevator Management

Give each car its own [daily passenger stops](#passenger-stops-by-time) and [standby schedule](#daily-standby-schedules). A shaft holds up to eight cars. [Copy settings to one or more shafts](#copy-to-shafts), [copy settings within a shaft](#copy-settings-within-a-shaft) or give each car its own [service hours](#service-hours).

**Build with F9.** Open **Build → Transport → Bank options**. Choose Large Capacity or Express Large Capacity and set the lowest and highest floors. **Shafts** sets the physical width of the bank. **Cars per shaft** sets how many cars each shaft contains, from one to eight. Check the price, seats, power and daily upkeep, then choose **Place shaft**. Dragging directly from the regular build tools starts with one shaft and one car.

![F9 showing one two-bay shaft, eight cars, 192 seats and $454,400 from G to 25](high-lift-eight-cars.png)

**Manage with F10.** Open **Manage → Transport → Elevator Management**. You can also choose **Manage** in F9 or use **Elevator Management** in the shaft inspector. The tower pauses while this window is open. Close it to restore the previous game speed and keyboard focus.

## River Gate

Press **F5** in the Godot editor or choose **New Game → River Gate · Elevator rush**. Tokyo opens at 07:55 with two 24-seat cars at Bay 17. Workers arriving at 08:00 take the escalator to F1. Choose **Inspect** and click the shaft to the right of the escalator. The panel shows all 48 seats, both queue directions and the oldest outstanding call. Select a car in the panel to open its settings.

![River Gate with both cars full and a line of workers at F1](elevator-cars.png)

For a comparison, save before the rush. In **F10 → Configure bank**, enable **G** and apply. Under **Cars**, change one morning standby to **G** and leave the other near the transfer landing. Compare the queues and longest wait in **F4** at the same game time in both runs. Standby moves only empty cars with no calls.

**Read the queue.** People to the left are going up and people to the right are going down on their next ride. White fades to pink over 12 game minutes and reaches red at 30. Zoom in to see elapsed time. Each direction shows up to ten figures where space permits. The inspector counts everyone. Switch out of **Utilities** to see passenger details.

**Read the cars.** Each car uses the full width of its shaft. The arrow shows direction and the bar shows occupied seats. Parallel cars can pass. At the same visible height, a multiplier such as **×3** combines the loads of three cars. Select the shaft to see them separately. A route such as **F2 to F3 · Drop-off F7** shows the current segment and the next planned passenger stop. A compatible new call can add a nearer stop.

**Follow a ride.** Dispatch compares powered cars serving both stops and can move a waiting rider to a better car in the same shaft without resetting their wait. Cars unload first, then board the oldest compatible callers. An empty car can pick up riders on its way to an older call while reserving seats for that landing. Passing an unused floor takes no door time. Boarding during an existing pause keeps the original timer.

**Interruptions.** A scheduled shutdown lets passengers finish their rides. A power cut releases riders at the boarding landing or, during travel, at the end of the current segment. People can replan or wait for service. Saved rides keep their committed travel segment, passengers and schedules.

**Change shared stops.** Click a floor in the shaft inspector to enable or skip it for the bank. This works on both [high-capacity models](HIGH_CAPACITY_ELEVATORS.md#extend-a-shaft-and-add-stops). If you've set individual routes, the inspector identifies the car and period the change will affect. Cars pass enabled floors unless they have a pickup or drop-off there.

![Two shafts with eight cars and 192 seats each at G](lift-management-bands.png)

## Elevator models

| Model | Seats per car | Typical use |
|---|---:|---|
| Local | 12 | Nearby floors |
| Deluxe quiet local | 16 | Homes and hotels |
| Express | 20 | Selected stops |
| Maintenance / freight | 10 | Staff and service crews |
| Large Capacity | 24 | Busy local routes |
| Express Large Capacity | 32 | Busy express routes |

Seats per car are fixed when a bank is built. Existing towers keep their installed values. Add another car in **F10 → Cars** to carry more people. Freight serves staff commutes, security and service duties. Tenants and visitors still need a public route.

## Configure bank

Press **F10 → Configure bank** or select a shaft in the tower and choose **Configure bank** in its inspector. The picker lists each bank once. Switch back to **Cars** to return to the same shaft and car.

![Configure bank in Elevator Management with shared stops, equipment settings, public access and maintenance](lift-management-bank.png)

- Under **Shared stops**, choose at least two floors for every shaft in the bank. You can also use **All floors** or **Endpoints**. If cars have individual routes or timed stops, the grid shows the bank defaults and stays locked. Edit those routes under **Cars**.
- **Car settings** shows the installed seat count. You can adjust travel and door times on standard models. **Access** lists the permitted journeys. High-capacity models also have fixed timing and access.
- Switching an express or deluxe bank to **Service duties only** converts it to a service elevator. Switching back to public access makes it a local elevator.
- **Apply** validates the whole bank. Review any loss of stops or change in access before confirming. **Reset** discards your edits. Apply or reset before switching tabs or banks.
- **Pause service** affects the whole bank. Close the window and run the clock to let cars land and unload before editing. **Restore service** keeps individually suspended cars suspended. A faulted bank needs repairs first.
- **Maintenance** shows equipment condition, the cost of parts and any work in progress. **Edit extent** takes you to the shaft handle in the tower. **Remove bank** opens the [demolition review](DEMOLITION.md).

## Copy to shafts

1. Open **F10** and choose the source shaft. To use one car as a template, select it. **Apply** or **Reset** any pending edits.
2. Choose **Copy to shafts**. The first destination starts checked. Check any combination of shafts or use **Select all** and **Clear**. You can include parallel shafts in the same bank and shafts in other wings. Empty shafts and the source stay out of the list.
3. Choose **Match car numbers** to transfer each car's own plan or **Car 6 to all** to use the selected car for everyone. The template button shows the selected car's number.
4. Choose **COPY** or **KEEP** for stopping floors, standby floors and the On/Off schedule. The same choices apply to every selected shaft. **KEEP** preserves each recipient’s individual settings.
5. The header counts selected shafts, available shafts and receiving cars. Select any row’s **status** to see its four-period forecast without checking or unchecking it. Only a conflict in a checked shaft can block the copy.
6. Confirm once with **Copy to 3 shafts** or the count shown. For one selected shaft the button shows the receiving car count instead. **Cancel** or **Esc** returns to the source with no changes.

![Car 6 supplying all 18 cars in three of twelve shafts, with the third shaft's Night closure in the forecast](lift-management-multi-template.png)

### Example with 18 recipients

| Checked destination | Match car numbers | Car 6 to all |
|---|---|---|
| 8 installed cars | Cars 1–8 receive their counterparts' plans | All 8 receive Car 6's plan |
| 6 installed cars | Cars 1–6 receive their counterparts' plans | All 6 receive Car 6's plan |
| 4 installed cars | Cars 1–4 receive their counterparts' plans | All 4 receive Car 6's plan |

In this example the source has eight cars. Selecting all three destinations gives 18 recipients, even though the last shaft has no Car 6. The forecast shows the inspected shaft only. Hover over lost coverage to see the affected floors.

**Keyboard controls** let you reach a long list without tabbing through every row. Use Up, Down, Home, End, Page Up and Page Down to move through shafts. Right moves to the status column. Left returns to the checkbox. Press Enter to activate the focused control. Tab moves between the list, bulk controls, pairing, settings and confirmation.

![Matching cars 1 and 3 while leaving cars 2 and 8 alone in the second shaft](lift-management-shaft-sparse.png)

### How gaps in car numbers work

Suppose the source has Cars 1, 3 and 6. The destination has Cars 1, 2, 3 and 8.

| Destination | Match car numbers | Car 6 to all |
|---|---|---|
| Car 1 | Uses Car 1 | Uses Car 6 |
| Car 2 | Keeps its settings | Uses Car 6 |
| Car 3 | Uses Car 3 | Uses Car 6 |
| Car 8 | Keeps its settings | Uses Car 6 |

In matching mode, Car 6 has no match. **Car 6 to all** still works because it only needs Car 6 in the source shaft. No cars are bought, removed or renumbered.

### Check the destination before confirming

Each stop must exist at the same physical level in the destination. The game checks every period, including Off hours. Basements, G and upper floors retain their exact levels. Express Large Capacity can use consecutive supported stops. If any recipient has an invalid floor or standby choice, the entire copy is blocked. Correct the conflict or change which groups you copy.

For an office shaft serving G–24 and a hotel shaft starting on 25, set **Stopping floors** and **Standby floors** to **KEEP** and **On/Off schedule** to **COPY**. The hotel cars adopt the office hours while keeping their own routes and standby floors.

![Car 6 as a template with an intentional overnight closure in the destination shaft](lift-management-shaft-template.png)

The forecast includes unchanged destination cars and excludes suspended cars. Other shafts may still serve the lost floors. A period with **No service** can be confirmed. Existing riders finish their journeys. If a closure leaves a queued passenger without an alternate route, the request keeps its original place through the closure and reload.

After confirmation, the source stays selected. The copy is free and happens once. All shafts keep their equipment, power connections, manual suspensions and independent settings.

![A shorter shaft is checked, blocking all transfers until the requested floors or the selection change](lift-management-multi-conflict.png)

If a shaft loses a landing between preview and confirmation, the game checks again and leaves all cars unchanged. The review stays open. Uncheck the incompatible shaft or change groups and retry. A warning about lost coverage or a closure still allows confirmation.

## Copy settings within a shaft

1. Press **F10**, choose a shaft and select the car with the settings you want. A moving, scheduled-off or suspended car can be the source. **Apply** any edits or **Reset** them first.
2. Select **Copy to all cars** beside Close. This requires at least two installed cars in the shaft. Check the names at the top. The list skips the source, empty slots and every other shaft.
3. All three groups start on **COPY**. Click one to switch to **KEEP**. Each recipient keeps its own choices for that group.
4. Review the four time periods. **Lost floors** lists floors this shaft would stop serving. **No service** means the entire shaft would close for that period. You can accept an intentional closure.
5. Choose **Copy to 7 cars** for a full shaft. The button shows the actual number of recipients. **Cancel** or **Esc** returns to the source with no changes.

![Car 6 in Shaft 1 with seven recipients, four coverage forecasts and a Night closure](lift-management-copy.png)

| Group | COPY applies |
|---|---|
| Stopping floors | The all-day list or all four lists, including stops saved for Off periods |
| Standby floors | The fixed choice or all four choices, including Hold |
| On/Off schedule | The service switch for each period. A source with every switch On clears scheduled closures. |

In this example, Car 6 serves six floors each morning, twelve at lunch and ten in the evening. Copying all three groups closes the shaft at night. To keep the other seven cars running at night, switch **On/Off schedule** to **KEEP**. To synchronize hours while preserving express and local routes, set both floor groups to **KEEP**.

If a standby floor would become unreachable, the review names the car, period and floor. Choose **COPY** for both floor groups or cancel and edit the affected car first. The game checks every car and all four periods before changing any settings. Coverage counts distinct floors and excludes suspended cars. Temporary power cuts and trips in progress can delay actual service.

Copying is free. Cars finish existing rides and [change routes safely](#changing-stops-during-a-trip), even when copying an all-day list. The source stays selected. Future edits affect only the car you edit.

## Service hours

Under **Car service**, select Morning, Lunch, Evening or Night to toggle that period, then choose **Apply**. The tower keeps its current time while you preview other periods. Passenger stops and standby choices remain saved for Off hours.

- **Off** stops new calls immediately. Passengers aboard finish their trips. An empty car completes its current segment and waits. It draws no drive power while parked, and daily upkeep continues.
- **On** lets the empty car reach its new route and accept calls when power and maintenance allow. A manual suspension stays in effect until you resume the car.

## Give each car a route

![Car 6 in an eight-car shaft with standby on 18 and all 28 levels covered](lift-management.png)

1. Choose a shaft by bank, wing and bay. The eight slots show location, direction during travel, riders, capacity and assigned passengers. Only the selected shaft appears here.
2. Select a car. **All floors** selects every usable landing. **Endpoints** starts a direct route. Click individual floors to toggle them. A cyan dot marks a stop, **S** marks standby and a plain number marks a bypass.
3. Under **Standby floor**, choose **All day** for a fixed floor or **Hold position**. Choose **By time** for four daily choices.
4. Check **Shaft coverage**. The strip runs from the lowest available landing on the left to the highest on the right. Blue means one available car, green means two or more and red means none. Hover over a segment to check its floor. Changes to the draft update the preview immediately.
5. Choose **Apply** to save. If the shaft loses its last service to a floor, review the warning and choose **Confirm** to proceed. Other shafts, stairs and bridges may still provide access. **Reset** discards your draft. Apply or reset before switching cars. Closing discards unsaved changes.

### Example for a 28-level tower

Build one [Large Capacity Elevator](HIGH_CAPACITY_ELEVATORS.md) with eight cars from G to 27. The whole fleet takes two bays. Its drive appears on 28 automatically, even above the roof. Leave the cars at G while setting up these routes.

| Car | Served floors | Standby |
|---|---|---|
| 1 | G, 1–3, 6, 12, 18, 24, 27 | G |
| 2 | G, 3–6, 12, 18, 24, 27 | 3 |
| 3 | G, 6–9, 12, 18, 24, 27 | 6 |
| 4 | G, 6, 9–12, 18, 24, 27 | 9 |
| 5 | G, 6, 12–15, 18, 24, 27 | 12 |
| 6 | G, 6, 12, 15–21, 24, 27 | 18 |
| 7 | G, 6, 12, 18, 21–24, 27 | 21 |
| 8 | G, 6, 12, 18, 24–27 | 24 |

All 28 floors have service, including ten shared transfer floors. Close the window and let time run. Car 6 travels toward 18 once it clears its queue. A new call takes priority at the next served landing.

## Passenger stops by time

Press **F10**, select a shaft and choose a car. Under **Car 6 stops** (or the selected car’s number), choose **By time**. The four lists start with identical stops. The window opens on the tower’s current period and pauses the clock. **Now** always marks that period, even when you select another tab.

![Car 6 in the paused tower at 12:30. The lunch route serves 12 floors and the standby floor is 18.](lift-management-stops.png)

| Period | Hours | Car 6 passenger stops | Count | Standby |
|---|---|---|---:|---|
| Morning | 06:00–11:00 | G, 6, 12, 18, 24, 27 | 6 | G |
| Lunch | 11:00–15:00 | G, 6, 12, 15–21, 24, 27 | 12 | 18 |
| Evening | 15:00–21:00 | G, 12, 18, 21–27 | 10 | 24 |
| Night | 21:00–06:00 | G, 12, 24, 27 | 4 | Hold |

1. Select a period. Click a floor to toggle service. **All floors** and **Endpoints** affect only that tab. A dot marks a served floor. **S** marks the standby choice for the displayed period.
2. Keep at least two accessible stops per list. You can skip G, the lowest landing or the highest landing. Both high-capacity models can serve consecutive floors, including Express Large Capacity. The machinery floor is private.
3. Review **Shaft coverage** for the selected period. If an edit removes the last car serving a floor in any period, the confirmation names the affected periods and floors. Check for an alternative connection before confirming.
4. Choose **Apply** or press **Ctrl/Cmd + Enter** to save all lists together. If any tab is invalid, the message identifies it. **Reset** restores the last applied settings. **Esc** cancels a confirmation, then closes the editor and discards unapplied changes.
5. To return to a single route, select the tab you want to keep, choose **All day** under the car’s stops and apply.

Passenger stops and standby have separate mode buttons. A fixed standby floor must be on every list. With timed standby, each menu offers just that period’s stops and Hold. If a route edit removes a standby floor, the affected choice changes to Hold in the preview.

### Changing stops during a trip

At a switch, a car already parked on a shared landing can start the new service immediately. A car marked **Changing stops** finishes rides already accepted. An empty moving car finishes its current segment. If necessary it travels with closed doors to the nearest stop on the latest list, choosing the lower floor on a tie. Incoming calls use other available cars or transfers. People waiting for a replacement to the same next floor keep their original queue time.

Night continues through midnight. The clock advances one simulation step at a time even at higher speeds. Power cuts and suspensions still use the normal safe landing rules. The latest timetable applies on return to service. Changing a schedule costs nothing and leaves seats, footprint and upkeep unchanged.

## Daily standby schedules

Press **F10**, choose a shaft and select a car. Under **Standby floor**, select **By time**. Each menu starts with the car’s all-day choice. Pick a served floor or **Hold** in each menu. **Now** highlights the current period in tower time. **S** on the grid marks the floor where the car will wait when idle. Hold has no marker.

![At 12:30, Car 6 waits on floor 18 after serving its calls. The green Lunch card and S marker show the active choice.](lift-management-schedule.png)

| Period | Tower time | Car 6 | Why |
|---|---|---|---|
| Morning | 06:00–11:00 | G | Meet people entering from the street. |
| Lunch | 11:00–15:00 | 18 | Wait near the restaurants. |
| Evening | 15:00–21:00 | 24 | Pick up office workers heading down. |
| Night | 21:00–06:00 | Hold | Stay at the last landing until someone calls. |

**Apply** or **Ctrl/Cmd + Enter** saves the draft to that car. **Reset** restores the last applied choices. Removing a served floor clears only the periods using it to Hold. Check the preview before applying. To keep one choice all day, select **All day**. It starts with the active choice. Pick any served floor or **Hold position** and apply.

The periods switch exactly at their start times, including during fast-forward. Midnight stays in Night. Pausing freezes the schedule. A suspended or unpowered car follows the clock and uses the latest choice when it returns to service.

Passenger calls always take priority. Every selected stop remains available throughout the day. An empty car finishes its current segment before changing direction or holding. Editing standby costs nothing and leaves capacity and upkeep unchanged. Normal operating costs still apply.

### Eight schedules in one shaft

These choices fit the routes above. You can mix scheduled and all-day cars, including older elevator types.

| Car | Morning | Lunch | Evening | Night |
|---|---|---|---|---|
| 1 | G | 3 | 6 | G |
| 2 | G | 6 | 12 | Hold |
| 3 | G | 9 | 12 | 6 |
| 4 | G | 12 | 18 | Hold |
| 5 | 6 | 15 | 18 | 12 |
| 6 | G | 18 | 24 | Hold |
| 7 | 12 | 21 | 24 | Hold |
| 8 | 18 | 24 | 27 | 24 |

## When a change is blocked

- **Direct edits to all-day stops** require a stationary car with no riders or assigned queue. Keep at least two distinct landings, including the car's current floor. To drop the current floor, first apply a different standby floor, then run the tower until the car gets there.
- If a **floor is missing**, check that the shaft reaches it and has a supported landing there. You can [extend either high-capacity model](HIGH_CAPACITY_ELEVATORS.md#extend-a-shaft-and-add-stops) and enable consecutive stops.
- **Standby** can change during a trip. It preserves riders, assignments and elapsed travel time. A returning car finishes its current segment before responding to a new call. It skips empty door cycles. Hold position cancels further automatic returns.
- **Suspend car** lets one car clear safely. Confirm, close the panel and advance time. Riders get off at a safe landing and waiting passengers seek another route. Choose **Resume car** after editing. Suspension stops power demand and keeps daily upkeep. A power outage also lets a moving car finish its current segment.
- **Remove car** requires a stopped, empty car without assigned passengers. Leave at least one car in the bank. Use [demolition](DEMOLITION.md) to remove a whole bank.

## Add or replace cars

Select the **shaft** first. Choose a car with the stops you want to copy and press **Add car**. Check the charge, then choose **Confirm**. The new car copies the saved stops, including all four lists for a timed car, and starts with all service switches On and **All day → Hold position**, even when the source car has a schedule. **Cancel** leaves funds and reservations unchanged. A full shaft disables Add car. A ninth purchase is rejected before billing.

![Refilling slot 4 from car 6 in the same shaft](lift-management-add.png)

| Per physical shaft | Large Capacity | Express Large Capacity |
|---|---:|---:|
| Width with 1 or 8 cars | 2 bays | 3 bays |
| Seats per car | 24 | 32 |
| Seats with 8 cars | 192 | 256 |
| Power with 8 enabled cars | 192 kW | 304 kW |
| Daily upkeep per installed car | $360 | $640 |
| Daily upkeep with 8 cars | $2,880 | $5,120 |
| Price per additional car | $48,000 | $84,000 |
| One-time machinery | $8,000 | $14,000 |
| Structure per level | $2,400 | $3,400 |
| G–25 total with 1 car | $118,400 | $186,400 |
| G–25 total with 8 cars | $454,400 | $774,400 |

Count both endpoints and every bypassed floor. The game charges for structure and machinery once per physical shaft. A later purchase costs only the car price, including at the edge of the site. The current sandbox has a cash balance and uses these prices.

Removing a high-capacity car gives no refund. Its power demand and upkeep end. Other cars keep their numbers, stops and standby settings. If you remove car 4, the next purchase in that shaft uses slot 4 unless a lower slot is empty. A neighboring empty shaft stays vacant. Select it directly to install its first car with the original construction stops.

Existing Local, Express, Deluxe and Service elevators also support up to eight cars in each shaft. Their original first car stays installed. Added cars cost $20,000, $40,000, $32,000 and $25,000 respectively unless the installation carries its own per-car price. **Manage → Policies** controls bank-wide passenger and duty access.

## Keyboard and saves

| Control | Action |
|---|---|
| Tab / Shift+Tab | Move between controls. From the grid, Tab visits each visible standby menu in order. |
| Arrow keys, Home, End | Move between floors or jump to either end |
| Page Up / Page Down | Scroll through a long panel or floor grid |
| Enter | Toggle the focused floor or activate the focused button |
| Ctrl or Cmd + Enter | Apply the draft or confirm the pending action |
| Esc | Cancel confirmation first, then close |
| F6 | Open [interface settings](INTERFACE.md) |

Use the regular tower save browser. Saves retain car numbers, all four stop lists, service hours, standby choices, empty shafts, passengers, queue times and partially completed route changes. Use this version or a later compatible version to open a save containing service hours or an unfinished route change. Older saves start with every period On and keep the existing all-day floor or Hold. Cars without individual settings use their original bank stops and Hold. Drafts and pending purchases are temporary.
