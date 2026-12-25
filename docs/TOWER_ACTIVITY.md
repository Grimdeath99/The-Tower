# Tower Activity

Press **F4** or choose **Manage → Transport → Tower Activity**. The tower keeps running at the selected speed. If you already paused, it stays paused. **F4** and **Esc** close the window.

![Tower Activity during the lunch period](tower-activity.png)

## Read the numbers

- **People inside** includes visitors, commuting tenants and dispatched staff. **Registered** counts permanent employment and housing rosters. A linked resident and employee count once.
- **In rooms** counts people who reached a destination. Someone passing a door, waiting in a hall or standing outside a full café does not occupy a seat.
- **Shop & café sales** counts completed purchases at stores and food counters. A reservation, a queued order or a visit cancelled at closing time brings in no sale.
- **Net operating income** uses the tower’s posted operating revenue and expenses, including accepted rents, hotel payments, supplies, wages and elevator upkeep. Construction changes your cash balance separately.
- **On the move** shows walkers, stair and escalator users, riders and waiting callers. **Disconnected** counts people who currently have no usable route. Check the corridor, opening times, service switches, approved landings and power before adding more cars.

## Compare periods

| Period | Tower time | What to look for |
|---|---|---|
| Morning | 06:00–11:00 | Residents leave home and office commuters arrive. |
| Lunch | 11:00–15:00 | Workers visit open counters and return. A long wait can use up their break. |
| Evening | 15:00–21:00 | Check-ins, returning residents and departing workers share the lifts. |
| Night | 21:00–06:00 | Look for guests and residents indoors and service at overnight venues. |

The bars compare completed journeys for the current calendar day. A trip ends at the final destination. A transfer adds another boarding to the same journey. Average wait is measured when someone boards. A dash means no one boarded in that period. Peak queue is the largest simultaneous waiting count at dispatch.

Daily totals reset at midnight, including the first part of Night. The historical reports and the seven progression ranks keep their own records. [Analytics](ANALYTICS.md) shows longer trends.

## Inspect a physical shaft

Each row identifies a bank, shaft and bay. Compare cars accepting calls, occupied seats against installed capacity, queue length, oldest call, power demand and served floors. A car that switches off can finish a ride and draw power while it unloads. **Unmet** means the grid cannot supply all the requested power.

**Manage** opens [Elevator Management](ELEVATOR_MANAGEMENT.md) on that exact shaft, including parallel shafts. F10 pauses the tower for editing. A valid hall call keeps its assignment. When a car becomes ineligible, the dispatcher checks alternatives with a walkable connection at both ends and preserves the caller’s waiting time.

To investigate a long lunch queue, compare the affected shaft with its neighbours. Check whether enough cars serve the restaurant floor at Lunch. Use **Manage** to adjust the stops or standby floor. Return to F4 and compare the current queue with its earlier peak.

## Inspect rooms and entrances

![Rooms, seat counts and the daily entrance selector](tower-activity-rooms.png)

Choose **Rooms** for a floor-by-floor list. **Previous** and **Next** change pages. The room state follows construction, cleaning, vacancy, closure, busy, some occupants and quiet in that order. Busy begins at 75% of capacity. Staff appear separately. The room artwork can show fewer people than the count when it runs out of sprite positions.

Choose an open ground lobby and **Use this lobby** to change the entrance for new visits. **Stop new visits** suspends automatic intake while existing people finish their trips through their original exit. **Start daily visits** resumes intake. Existing manual journeys stay separate. **Overview** returns to the dashboard.

Older saves retain their arrival model. Select the ground lobby and **Enable daily traffic** to switch to staggered schedules. The first new tick starts recording any missing counters. Earlier sales and waits are never estimated. Ordinary saves preserve daily totals, routes, waiting times and the selected entrance.

The overview follows the game’s interface and text settings. Use **Page Up**, **Page Down**, **Home** and **End** to scroll, or **Tab** to move between controls.
