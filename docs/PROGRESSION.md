# Vertical District · Rankings

Select **Rankings** on the top bar or press **F7**. The seven segments fill with gold as you earn ranks. The five stars beside **Tower Rating** measure satisfaction separately. In sandbox, all building permits are open from the start and your earned rank still begins at Local.

**Objective** opens on your next rank. Compare committed population, satisfaction from the last settled day and consecutive qualifying days with the targets. Select any of the seven ranks to see its permit, requirements and rewards. Later ranks show how your current figures compare. Their qualifying streaks start after you earn the preceding rank.

**History** shows the last 14 closed days. Closing Rankings returns you to the pause menu or resumes play at the previous speed, depending on where you opened it.

![Career objective and permit cards](prestige-objective.png)

## Earn the first promotion

Try **New Game → Civic Center**. The tutorial starts paused at 06:00 with $350,000.

1. Build a ground lobby and cover bays 1–32 on level 01. Connect a local elevator. Start four Standard Offices at bays 1, 6, 11 and 16 on 01.
2. On G, supply a Utility Plant, Janitor Station, Corner Cafe and nearby Public Restroom. Give the crews stairs to the offices. Compare the first two morning commutes.
3. Extend the lobby support and level 01 through bay 40. Start four more offices at 21, 26, 31 and 36. Eight fully leased offices register 64 workers. Allow time for tenants to move in.
4. Check F7 after midnight. A busy café can improve operating income, but shoppers do not raise committed population. If a day fails, inspect the reason on **Objective** and the results on **History**.

## Growing from Established to District

A tested Tokyo layout used 32 offices across four floors, each 40 bays wide. The four floors had local elevators and a continuous stair route from G for the crews. The tower supported 256 workers and reached District at the end of day six. The same layout without the stairs lost tenants. Keep the service route open and watch the daily operating result as maintenance bills arrive.

## Career rules

Standard careers target **Landmark**. Choose **Global Icon** or **Seven-Star Destination** for a longer objective. You can revise the target on day one. Reaching it leaves the tower open. You keep every earned permit, even after a drop in service.

| Rank | People | Satisfaction | Days in a row | Journeys completed | Mean lift wait | Levels including G | Principal unlocks |
|---|---:|---:|---:|---:|---:|---:|---|
| 1 · Local | — | — | — | — | — | 10 | Small offices, apartments, café, basic services |
| 2 · Established | 60 | 60 | 2 | 98% | — | 20 | Retail, escalators, service lifts, utility upgrades |
| 3 · District | 250 | 65 | 4 | 98% | ≤ 8 min | 40 | Basic hotels, express lifts, sky lobbies and bridges |
| 4 · Metropolitan | 1,000 | 75 | 7 | 98% | ≤ 8 min | 70 | Conferences, landmark venues and eligible terminals |
| 5 · Landmark | 2,500 | 80 | 7 | 98% | — | 250 | International demand and showcase contracts |
| 6 · Global Icon | 2,500 | 85 | 7 | 99% | ≤ 6 min | 250 | Luxury hotel operations and [240 Worldwide imports](WORLDWIDE_ROOMS.md) |
| 7 · Seven-Star Destination | 2,500 | 90 | 14 | 99% | Guest test below | 250 | Badge, gold trim, ceremony and elite visitors |

**Every qualifying day must earn a positive operating result.** Midnight settlement covers all connected wings, regardless of the current selection. Each day must pass every daily test together. A failed daily test breaks the streak. A missing venue objective or expired international result can delay promotion while the streak continues. Only one promotion can be earned at a time. The next streak begins the following day.

- **People** counts distinct permanent members of active or notice-period leases and owner households, plus occupied beds over the last seven nights divided by seven. Earlier unopened nights count as zero.
- **Satisfaction** uses individual ratings. Each person has one daily score. A required rating, trip or wait measure with no sample cannot pass.
- **Journeys** count resolved requests including failures. Completed elevator trips include waiting through transfers. A ride in progress carries across saves.
- **Operating result** uses recurring revenue less recurring expenses at settlement. Construction, property transfers and financing affect the cash account separately. Check **Manage → Finances** before expanding.

G is level zero. A 10-level permit covers G through 09. All floors of a proposed room must fit. Basement depth is separate and site limits still apply. A Rank 4 subway needs an eligible city and a connected parcel. A dock needs a compatible Hawaii waterfront parcel. Neither is required for promotion.

## From Metropolitan to Global Icon

**Landmark** requires eight paid visits to one Observation Deck in a day or eight paid admissions to one scheduled Event Hall program. Keep the qualifying venue operational with staff, utilities and routes in both directions.

Once you have Landmark, select **F7 → International → Enable international demand**. The panel lists the eligible foreign markets for your location. At 08:00 an Observation Deck can run tours and an available Event Hall can host a conference with four sessions and a preparation charge. At 11:45 a Cinema can host a cultural screening. Pausing demand cancels active contracts.

Within the latest 14 days, serve **50 distinct visitors from each of three international markets** and finish **three successful programs across at least two types**. A program needs 50 attendees, satisfaction of at least 90, 98% successful journeys and full delivery. Visitors count once per window. Replaying a save gives no extra credit. Have this record and the seven-day operating streak together at settlement. A hotel is optional at this stage.

## Seven-Star assessment

Open **F7 → Hotel** to see gaps in coverage. Prepare the following before starting the 14-day run.

- Offer Deluxe King, Panorama King or Executive Club rooms, a Presidential Suite, a Spa Suite and an Executive Club Lounge.
- Upgrade reception to three staff. Keep concierge and room service pantry shifts covered around the clock. Maintain housekeeping routes and an operating service lift.
- Operate a Steakhouse, Skyline Brasserie or Chef’s Tasting Room through its posted hours. Maintain power, water and two-way access. Keep hotel room noise below eight points.

![Whole-hotel service checklist](prestige-hotel.png)

| Whole-hotel test | Each of the same 14 days |
|---|---|
| Guest satisfaction | At least 95 |
| Operating room occupancy | At least 70%, including vacant and cleaning rooms in inventory |
| Hotel result | Positive after direct expenses and a share of shared services |
| Guest journeys | At least 99.5% completed |
| Guest elevator wait | 90th percentile at most five game minutes |
| Arrivals | At least 99% ready by check-in |
| Housekeeping and guest requests | At least 95% of due work on time |

Over that window, complete **100 distinct stays**, including **three VIP stays** scoring at least 95 with all commitments fulfilled. Refused, missing and overdue work can hurt results. Closing a room does not remove its past record.

At Global Icon, select **Request assessment**. The game checks the evidence and current service, access and utility outages. Fix any listed problems and select **Retry assessment**. There is no random roll. Success awards the title once. Save to keep the result. Normal costs continue and each international program can receive up to 24 extra elite invitations.

## Money and saves

Two consecutive settlements with both negative cash and an operating loss end Standard and Expert careers. Relaxed suspends expansion until you restore a nonnegative balance. Sandbox starts with $25 million, full permits and no mandatory goal. It still tracks earned titles separately and enforces site restrictions.

Older saves retain their location, layout, money, clock and existing construction permissions. Careers without prior evidence start at Local and skip an incomplete imported day. New saves include active journeys, current records, awards, assessment attempts and the rolling history.

## For developers

The existing C# simulation settles prestige with the billing day. The version 2 career data lives inside the existing session save. A scenario can supply an immutable `CareerSite` at creation to cap height and basements or set a hotel-focused population target for ranks 5–7. The table above shows the standard settings.

Run `dotnet run --project tests/VerticalDistrict.Progression.Tests -c Release` for deterministic boundary checks at all 13 standard locations and a live office promotion with save and four-worker replay comparisons. Append `-- --district` to continue the tower through a 32-office District playtest. Management tests cover hotel and showcase operations, including assessment retries using a prepared qualifying history. These checks do not simulate seven full ranks of live play in every city. The Godot scene check uses `--construction-smoke --prestige-smoke` after the engine argument separator.
