# Analytics

**Offices** compares the [24 new workplace designs](OFFICES.md#reading-the-morning-rush). The chart tracks today’s entries, including returns from lunch. Use **Transport** on a floor row to investigate waits and missed trips. The summary uses lifetime rent and fixed upkeep for the suites still in the tower.

The [Services report](SERVICES.md#read-the-daily-report) shows daily visits, jobs, waits, refusals, expenses and the busiest service floors.

Open the chart icon beside the room finder or choose **Manage → Analytics**. The dock uses the inspector’s space and follows the game clock. Opening it cancels the active placement tool and leaves your chosen speed and cutaway view in place. Use **Expand** for more room, **Dock** to return and **×** or **Esc** to close. When opened from [Manage](MANAGE.md), the close button reads **‹ Manage** and returns to your working view.

![Analytics beside the Tokyo tower](analytics-overview.png)

## Investigate a problem

1. Choose **Alerts** on the top bar to see all active tower issues. In the dock, severity and topic filters narrow the list and its own count. The top bar always counts the entire tower.
2. Select **Investigate**. The detail tab opens on the affected floor and facility category. **Overview** restores the previous filters. A bank alert uses all facility types.
3. Choose **Show on tower** in Traffic, Satisfaction or Utilities to change the bottom toolbar and cutaway together. Overlays show the whole live tower. Traffic shows waiting passengers by floor, Satisfaction shows room scores and [Utilities](UTILITIES.md#read-the-service-map) shows each room's service status for the selected system. **Clear view** restores All.
4. Use **Inspect** to open the existing room or elevator controls. **Locate** also moves the camera. Nothing in the dashboard purchases, demolishes, changes prices or operates a bank.

![An elevator bank outage and the matching alert count](analytics-alerts.png)

## Explore the dashboard

- Select **Cards** to show or hide individual summaries for this play session. Choose **Done** to return. Selecting a card opens its detail tab with the same scope and period.
- **All floors** opens the full list. Sort by height, severity, occupancy, average wait or satisfaction. Expand a row to outline that floor, see rooms by use and read the full status reason. **Filter** narrows the dashboard to that level. Choose **Whole tower** to clear the floor filter.
- **Tab** moves between controls. Point at a chart or focus it and use **← / →**, **Home** and **End** to read individual observations below the plot. A single square is one sample. Blank intervals have no observations. Miniatures span the available samples in the selected period.
- **Finance** shows posted transactions, with separate totals for capital and operating entries. Select **Open finances and bills** to review upcoming obligations. **Manage → Finances → Daily reports** opens the closed-day reports.
- **Traffic** shows waits, boardings, completed rides, abandonments and available bank seats. **Satisfaction** includes leases and room counts, complaint groups and the weakest demand inputs by room. **Utilities** lists blocked work, room service and noise sources.


Choose a period to review recorded results. The **Current** figures stay live, even when you look back at a previous day. For example, a long queue right now and a short average wait yesterday can both be accurate.

## Scope and time

The tower, floor and facility filters select the rooms included in the report. A facility category uses the room's operating model. A floor selects rooms whose entrances are on that floor. A tall lobby contributes one room on its base floor. An upper void adds no inventory. The unfiltered floor list includes every built floor, including empty slabs, in physical order.

| Period | Included time | Chart interval |
| --- | --- | --- |
| Today | District opening or midnight through the current simulation tick | Hour |
| Previous day | Last closed district day | Hour |
| Last 7 or 30 days | Closed days ending yesterday | Day |

Day 1 starts at 07:55 in the original locations or 06:00 in Civic Center. It contributes only the part that was played. Check coverage when a tower is young or an older save has just been loaded. Missing points are gaps. An open district with no sales can report zero revenue, while an elevator with no boardings has no measured average wait.

## Current occupancy and population

Read occupancy as a **count of rooms or units** within one use. The denominator depends on that use.

| Use | Counted as occupied | Inventory |
| --- | --- | --- |
| Offices | Offices on active leases or notice | Leased offices plus ready, vacant offices |
| Rental homes | Homes on active leases or notice | Leased homes plus ready, vacant homes |
| Hotels | Rooms in the occupied state | Available, reserved and occupied rooms. Only available rooms are ready for check-in. |
| Condominiums | Completed sales still owned | Available, pending-sale and owned condos |

Vacant offices and homes must meet the existing readiness checks for access, utilities, opening status, staffing, condition and cleanliness. The current hour of business does not affect that check. A mixed-use floor has no single occupancy ratio. Select one category to see its counts. No eligible inventory means no percentage. The game has no historical occupancy series.

**Inside** counts all people physically present across the tower, including staff. **Registered** counts active and notice-period tenant members plus residents of owned condos. A worker can leave for the night while the office stays leased. A guest can be inside without being registered. Neither total comes from the number of people visible in the cutaway.

## Dining

Choose **Dining** for the [restaurant and café](DINING.md) report. It always covers **today so far**. Use **All dining venues** to compare the tower total with one kitchen. The other tabs keep their own floor, period and category filters. Corner Cafe keeps its original sales report under **Manage → Orders**.

| Measure | What it counts |
| --- | --- |
| Completed orders | Bills paid when preparation finishes. A paid order can still be waiting for collection. |
| Diners served | Guests who received an order. Takeaway and dine-in handoffs add up to this count. |
| Average wait | Time from joining the queue to receiving the order, averaged over handoffs. N/A means no handoffs yet. |
| Abandoned visits | Orders abandoned before payment. |
| Seat use now | Guests seated now as a share of installed seats. Held places and seats being cleared are unavailable but empty. Takeaway-only venues show N/A. |
| Gross sales | Food payments posted to the venue’s ledger. |
| Operating contribution | Operating income less operating costs posted so far. Unpaid bills can still change the result at settlement. |

Select a kitchen to see how many orders are waiting, in preparation and ready to serve. **Inspect** opens the room. **Locate** moves the camera to it.

## Finance

Choose **View reports** on a room, tenant or service job in [Manage](MANAGE.md) to review that room’s transactions. The heading identifies the room by ID. Changing the period keeps the same room. A tenant’s report can include postings from earlier occupants of the room. The other tabs cover its floor.

Choose **Show all postings on this floor** to compare the room with its neighbors. Changing the floor or facility filter also clears the room restriction. For a tower-wide report, open **Manage → Finances → Finance in Analytics**.

The ledger classifications determine which postings count toward operations. Operating result equals posted operating income minus expenses. Rents, completed purchases and hotel receipts contribute income. Wages, upkeep, goods, cleaning and repairs contribute expenses. Construction, buybacks, demolition proceeds and one-time condo sales affect cash separately. Scheduled bills and forecasts do not count as payments.

Net cash movement adds **all** signed postings in scope. For the entire tower, opening cash plus movement equals closing cash. A filtered total describes the matching transactions only. A floor or room category has no separate cash balance. Historical entries use the original room ID and the demolition receipt when available. They cannot locate a replacement room at the same address.

Finance analytics uses billing sequence boundaries so a closing payment and a new command at the same midnight remain in their proper periods. An unsettled day or missing timestamps can make a result or its hourly breakdown unavailable. A comparison of today so far uses the same elapsed time yesterday. Comparisons require comparable coverage. A zero baseline cannot yield relative growth. Differences between ratios of the same kind use percentage points.

## Traffic

A completed wait ends at boarding. Average wait is total observed seconds divided by boardings. The 95th percentile uses the combined distribution of wait times and requires at least 20 boardings. Each passenger unloading at the planned stop completes one elevator ride. A transfer can contribute two waits and two rides. A boarding before midnight and the corresponding arrival after midnight fall in different periods. Abandonments include transport timeouts and cancellations.

Traffic belongs to the boarding floor for a wait or ride and the current floor for an abandonment. Categories follow the person's associated room or service target at the event. **Waiting** and **longest wait** refer to the current hall queue. A bank's load counts passengers on all its available cars against the seats on those cars. Shared car capacity covers the whole bank even when the queue is filtered. A stop with more waiting people than available seats indicates overload. With no available cars, load percentage is unavailable.

## Satisfaction and utilities

- **Satisfaction** averages the saved room scores in scope, one vote per commissioned room. It uses a 0–100 scale. The simulation adjusts scores hourly using asking price, cleanliness, condition, access, service, travel, activity outcomes, security and neighborhood effects. Active complaints explain current causes and can precede a change in score.
- **Utility demand** starts with 16 municipal slots. Accessible, open, staffed utility plants add capacity. The earliest room IDs receive slots first. Once metering starts, room supply depends on power and water delivery. Use the service map to check each system separately. The report counts rooms in the current filter and the tower view counts the whole building.
- **Utility coverage** divides served rooms by rooms observed. An hour with no rooms has no coverage ratio. Daily coverage and satisfaction pool the room observations at each hour, so a busy floor with more rooms contributes proportionally.
- **Service backlog** counts unfinished cleaning and maintenance jobs, including work underway. Blocked jobs are a subset with a recorded reason.
- **Noise index** averages the strongest local disturbance at each home, condo or hotel room. The neighborhood model uses a 0–24 gameplay scale with distance attenuation and insulation. An eligible quiet room contributes zero. Without eligible rooms there is no measurement. The game does not model decibels.

## Active alerts

The list contains active problems only. Critical alerts come first, then warnings. Within each severity, older detections come first, with stable IDs breaking ties. A floor's status names an active cause. A room complaint can remain below the threshold for an alert.

- Access failures, utility shortages and missing service routes appear on detection. Other complaints must persist for two simulation minutes.
- A blocked job appears after the configured service retry interval. Its reason replaces overlapping cleaning, maintenance and service-route complaints for that room. Dirty rooms, condition below 30 or cleanliness below 35 make this blocker critical.
- A room score below 35 opens a critical alert. It clears at 40 or higher.
- A hall wait reaching the configured travel comfort limit triggers a warning at that bank and floor. It clears below two thirds of the limit or when the queue empties. A bank without available cars triggers one critical outage. A floor filter includes an outage at any served stop. Shared equipment alerts appear with all facility types selected.

The simulation checks conditions every game minute. A persistent issue keeps its identity and first observation time. Resolving the issue removes it from the active list. Changing the chart period never reopens an old complaint.

## History and save compatibility

ReadAnalytics reads related values at one simulation tick. Inspecting, filtering or reopening the view adds no samples. Pausing stops recorded time. Construction while paused can still change current inventory.

The optional version 1 analytics archive travels with the session save. The ledger remains the source for financial history. Traffic records keep hourly event counts and wait histograms for today and up to 30 previous days. A safety limit of 131,072 rows and histogram bins combined can shorten coverage by dropping the oldest whole hours. Condition records retain hourly totals for today and yesterday, daily totals for up to 30 closed days and detection times for ongoing conditions. Earlier observations keep their original floor and model after demolition.

A save without the archive begins tracking traffic and conditions when loaded. The first hourly observation occurs at the next hour boundary. Old ledger entries, existing complaints and service jobs retain their recorded history.

## Hotel performance

Open **Analytics → Hotel** and choose today, yesterday, the last seven completed days or the last 30 completed days. [The hotel guide](HOTEL.md) explains the denominators and how the current day is estimated. A sold suite adds one room-night, even when it covers two floors. The ledger records the stay payment at check-in. The [hotel report](hotel-performance.png) allocates revenue across the occupied nights and keeps paid deliveries separate. **Reservations** opens the booking calendar.
