# Elevator Management

Give each car its own [daily passenger stops](#passenger-stops-by-time) and [standby schedule](#daily-standby-schedules). A shaft holds up to eight cars.

**Build with F9.** Open **Build → Transport → Bank options**. Choose Large Capacity or Express Large Capacity and set the lowest and highest floors. **Shafts** sets the physical width of the bank. **Cars per shaft** sets how many cars each shaft contains, from one to eight. Check the price, seats, power and daily upkeep, then choose **Place shaft**. Dragging directly from the regular build tools starts with one shaft and one car.

![F9 showing one two-bay shaft, eight cars, 192 seats and $454,400 from G to 25](high-lift-eight-cars.png)

**Manage with F10.** Open **Manage → Transport → Elevator Management**. You can also choose **Manage** in F9 or use **Elevator Management** in the shaft inspector. The tower pauses while this window is open. Close it to restore the previous game speed and keyboard focus.

**Select on the map.** Cars share one visible shaft and run on separate paths in depth. They can pass each other and use the same landing at the same time. Zoom in to see the numbered car bands. Double-click a band to open that car, or double-click the surrounding shaft to select its fleet. A floor has doors if any installed car in the shaft serves it.

![Two adjacent shafts at G with eight numbered cars in each](lift-management-bands.png)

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

- **All-day route changes** require a stationary car with no riders or assigned queue. Keep at least two distinct landings, including the car's current floor. To drop the current floor, first apply a different standby floor, then run the tower until the car gets there.
- If a **floor is missing**, check that the shaft reaches it and has a supported landing there. You can [extend either high-capacity model](HIGH_CAPACITY_ELEVATORS.md#extend-a-shaft-and-add-stops) and enable consecutive stops.
- **Standby** can change during a trip. It preserves riders, assignments and elapsed travel time. A returning car finishes its current segment before responding to a new call. It skips empty door cycles. Hold position cancels further automatic returns.
- **Suspend car** lets a high-capacity car clear safely. Confirm, close the panel and advance time. Riders get off at a safe landing and waiting passengers seek another route. Choose **Resume car** after editing. Suspension stops power demand and keeps daily upkeep. A power outage also lets a moving car finish its current segment.
- **Remove car** requires a stopped, empty car without assigned passengers. Leave at least one car in the bank. Use [demolition](DEMOLITION.md) to remove a whole bank.

## Add or replace cars

Select the **shaft** first. Choose a car with the stops you want to copy and press **Add car**. Check the charge, then choose **Confirm**. The new car copies the saved stops, including all four lists for a timed car, and starts on **All day → Hold position**, even when the source car has a schedule. **Cancel** leaves funds and reservations unchanged. A full shaft disables Add car. A ninth purchase is rejected before billing.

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

Use the regular tower save browser. Saves retain car numbers, all four stop lists, standby choices, empty shafts, passengers, queue times and partially completed route changes. Use this version or a later compatible version to open a save containing timed stops. Older saves keep the existing all-day floor or Hold. Cars without individual settings use their original bank stops and Hold. Drafts and pending purchases are temporary.
