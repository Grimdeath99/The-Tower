# Running Services in Vertical District

[All 24 rooms and prices](SERVICES_REGISTRY.md) · [Pixel art gallery](services-gallery.png) · [Player guide](FEATURES.md)

Press **G** to open **Build → Services**. Browse **Healthcare**, **Education** and **Convenience**. The 19 cards include the Public Restroom under Convenience. Search by room name or star a card and select **Favorites**.

To [send a crew](#send-a-crew), press **U** and choose **Operations** in **Build → Utilities**. The six crew facilities share the existing job queues and reports.

![The service menu beside a working tower](services-menu.png)

## Two ways to reduce waiting

**If people are lining up**, inspect the destination. Compare occupied places with the queue, people still travelling and staff on duty. One worker at a Family Clinic opens two places. Two workers open all five. Another clinic near the busy floors can save travel time, but the queue moves to that floor and the new clinic has its own payroll.

**If work orders are piling up**, select a target in **Manage → Operations**. See whether the job is waiting for a worker or missing a route. A free cleaner downstairs needs stairs or a service lift to work upstairs. Adding a Janitor Station near the backlog can shorten both the outward trip and the return.

## Build a first service floor

1. Place the main lobby on G. Extend the slab under the entire planned room. When building above G, connect the entrance and the return trip.
2. Select a card and move the cursor to the bottom-left bay. Check the highlighted area, closest usable landing, rank, price and running costs. A Medical Center needs six bays on **both** floors. A Tower Service Center needs six bays on **three** floors and unlocks at rank 7.
3. Click once to pay for the whole facility. New equipment takes 18 game seconds to install. Make sure utilities cover the new room. [Place transport through any service room](FEATURES.md#transport-through-any-room), including every level of a tall facility. Visitors still enter on the bottom floor.
4. To remove the entire room, select any occupied level with **Demolish**. Review affected people and the refund. While paused, **Undo room removal** restores the prior simulation, including its payments and requests. Resume time only after checking the result.

## Serve a visitor

Visitors compare price, travel in both directions, expected waiting and time left before closing or returning to their assignment. A visitor can only have one destination. The visit holds an agreed price. People join the line in physical arrival order and occupy a place when one opens. A full line turns additional people away.

| Destination | What to watch |
|---|---|
| First Aid Room | Two places and three waiting positions. The first pair finish after 12 minutes. First aid is always free. |
| Medical Center | A checkup costs $16 at the initial price. First aid is free here too. Both use a place for 30 minutes. Changing the fee affects future checkups. |
| Education | Lessons begin on a half-hour boundary. Tutoring and art classes attract weekday visitors after school. Morning care follows the weekday work schedule. |
| Daycare | A guardian makes a physical handoff, returns to the original assignment and travels back to collect the child. One care block lasts two hours. Forced closure calls guardians back without a fee. |
| Post Office | Staff accept mail. Someone arriving at 18:50 can finish at 19:00. An 18:51 arrival is too late at the default hours. |
| Parcel Lockers | Three self-service lockers stay open overnight. Each delivery goes to one locker. A waiting shipment moves in when a locker frees up. The $1 fee posts at collection. |
| Bank Branch | Only the service fee counts as income. Regular household and office customers can move part of their remaining allowance into savings and retrieve it on a later visit. |
| Laundromat | Personal washes finish in 35 minutes. For hotel linen, choose Central Laundry in **Utilities → Operations**. |

The tower receives a paid visit's fee **on completion**. Open the room's **Controls** to set hours, fees and staffing. **Pause requests** lets existing customers finish. **Close** interrupts unfinished visits and releases their charges. A blocked passenger may have to wait for a route home.

![Operations showing a clinic, visiting crew, and shift controls](services-operations.png)

## Send a crew

Choose a depot in [**Build → Utilities → Operations**](UTILITIES.md#operations). Use **Manage → Operations** to set shifts and staffing. Existing crews keep their assignments.

Open a target room's **Service** tab for maintenance or to report assistance, linen and recycling needs. Each order has one target and one assigned worker. The worker travels, works at the site and returns to the depot before taking another order. Equal priorities go to older orders first.

| Crew | Responsibilities |
|---|---|
| Security Office | Assistance. Officers can take stairs, escalators and public lifts. The existing security coverage remains available. |
| Janitor Station | Cleaning and the original shared repair service. Existing Service Rooms use this card. |
| Maintenance Shop | Repair work. A restored room still needs utilities, staff, access and cleaning. |
| Central Laundry | Processes dirty facility linen. With central laundry in the tower, a hotel checkout creates a load. Wait for both housekeeping and clean linen before the next check-in. |
| Recycling Center | Handles sorted loads from retail and dining activity, plus requests made in Manage. |
| Tower Service Center | One coordinator and up to eight workers share assistance, cleaning and repairs. Linen and recycling need their own crews. |

A crew cannot earn a visitor fee. Wages and fixed upkeep are posted through the normal daily bills. Completed repairs and cleaning can also incur material costs at the serviced room.

## Read the daily report

Open **Analytics → Services**. The report separates completed visits and jobs. Average travel and waiting cover finished requests. **Full** calls for capacity or staffing. **No route** calls for an access check. Compare the busiest floors, then select a job or room to investigate. The daily counters reset at midnight and open work carries over.

**Gross fees** shows completed sales. **Operating profit** deducts posted operating expenses. A new room may look profitable before the first payroll posts. Compare the daily report with lifetime totals in the room inspector.

![Services Analytics with daily revenue, floor demand and dispatch](services-report.png)
