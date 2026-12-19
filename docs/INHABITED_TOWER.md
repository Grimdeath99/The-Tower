# A day in the inhabited tower

## Play the Tokyo scenario

Extract the complete Windows ZIP and run **VerticalDistrict.exe**. Choose **New Game**, set **Starting point** to **Inhabited tower · Tokyo** and choose **Start Game**. This sandbox uses real room definitions, ordinary operating hours, the normal 07:55 start and seed `20260930`. A four-seat public car at bay 16 and a separate service lift at bay 18 serve G–03. There are no stairs in this example. **Space** pauses or resumes the clock. The speed buttons go up to 4×.

![Eight employees arrive. Four are in the public car, and the others wait for another trip.](inhabited-morning.png)

| Game time | Where to look | What to check |
|---|---|---|
| 08:00 | Street lobby on G, then the office on 02 | Eight members of one company arrive. Watch the queue drain in separate elevator trips. The office counts only workers who have reached it. |
| 09:00 | Manage → Finances | After physical occupation the company pays one daily lease. Changing the asking price affects the next agreement. |
| From 10:00 | Convenience Store on 01 | External shoppers reserve a product. Inspect a visitor in **Manage → People** before and after the service timer. A queue can form even when everyone fits inside. |
| From noon | Corner Café on 01 | Follow a worker out of the office, through the lift, into the café and back. The office keeps the worker’s place. |
| From 14:00 | Hotels on 02 | Two independent bookings use the quoted rate. Check-in pays for the entire stay. Each occupied room remains assigned during the guest’s outings. |
| From 15:00 | Restroom on 01 | Workers and guests can take free two-minute breaks. Two places are available at once. |
| From 18:00 | Office on 02 and homes on 03 | Employees leave. A two-person household moves into one rental studio. A different household completes a single condo purchase upon arrival. |
| From 19:00 | Shop on 01 | Residents, owners and guests may visit the shop. They return with the same IDs and housing or booking assignments. |
| Midnight | Finances and daily reports | Reconcile one studio rent with the daily bills. Review payroll, upkeep and service costs separately. |
| Day 3 at 11:00 | Hotels and service room | The first two-night guests check out. Follow the cleaner from G. A dirty room stays unavailable until someone reaches it and finishes work. |

The schedule creates opportunities. Price, access, capacity, service, opening hours and competition determine which ones succeed. To test a disruption, turn off the public bank in a fresh example. A duty lift alone cannot admit customers. Restore public service and allow the next demand interval to pass.

![The lunch shift in the Tokyo sandbox](inhabited-lunch.png)

## Who is in the tower?

**Inside** counts all current physical actors, including visitors and dispatched staff. **Registered** counts members of current rental and office contracts and owners of purchased homes, even while they are outside. **In room** is physical presence at that destination. A reserved place can also belong to a person on the way there or returning from a break. Illustrated people in furnished backgrounds are decoration. Only simulation actors have identities and trips.

Gold dots indicate a queue. Green and blue hourglasses mark customer service and staff work. A red exclamation point indicates trouble with a journey. Use **Manage → People** to filter, inspect and locate a person. Their next leg, wait, assignment, budget and agreed order remain available off screen.

![An unpaid order during service in the people inspector](management-shopper.png)

**Manage → District management → Activity diagnostics** tracks attempts, admitted people, destinations reached, completed services, payments, departures, completed trips and blocked journeys. An admitted person can reach multiple rooms. A free visit can finish without a payment. Revenue also includes contracts. The live facility check distinguishes hours, pricing, availability and access. Legacy games start accumulating these new counters when upgraded.

![Activity counters and facility explanations at 12:24](inhabited-activity.png)

## Why a new room can look quiet

The baseline run showed that the active clock, construction registry, lobby entrance, graph and shop service already worked. In the first focused test a visitor walked from lobby bay 1 to an actual Shops-menu purchase at bay 13, paid $45 after service and left through that lobby. A new game starts before the shop opens. Starting at 07:55 leaves over two game hours until the first eligible retail window. An empty foundation needs a ground lobby. The Civic Center tutorial and loaded games start paused. Planning and settings can also suspend the clock.

The earlier simulation lacked a personal spending limit and a route back to an existing job, home or hotel after an internal purchase. The order index also assumed one purchase per person across history. Now an active order reserves its own price, and each receipt identifies the order. The same worker can buy another meal on another day. A sale never follows from simply crossing a room.

## Operating policy and provisional tuning

The `wallets` section of `Data/simulation.rules.json` holds the new provisional budgets, decision windows and material rates. Money uses integer cents. The default 45-minute window gives each eligible person one staggered decision by ID. They consider suitable, staffed, affordable destinations with available capacity and a route both ways. A missed window can be skipped.

| Funding source | Default | Settlement |
|---|---:|---|
| Outside visitor or motorist | $120 per visit | Includes any parking hold. Drivers can shop or eat while their space remains reserved. |
| Hotel guest | $1,200 per stay | Covers the booking and optional trips. Returning to the room never charges another stay. |
| Office employee | $30 per day | External allowance replaces the previous day’s pocket money. The employer pays private salaries. |
| Renter or owner | $75 per day | Each person has spending money. Housing is a separate household commitment. |
| Household, company or buyer | $850 daily rent, $1,300 daily office rent, $33,000 capital | External affordability ceilings apply to offers. A contract or sale is recorded once for the unit. |

- Shopping and food service use the existing shared demand streams, product selection, queues, staff slots, seats and patience limits. The base shop and café attempt intervals are 15 and 10 minutes. A completed sale debits the wallet and posts the full accepted price and a separate material expense atomically. Goods cost 40% of the product’s reference price and ingredients cost 30%, rounded up to a cent. Discounting can lose money. Abandonment before service completes incurs neither charge. There is no physical inventory or supplier simulation.
- The seven-day lease policy retains the agreed daily rate until renewal. No initial move-in means no rent. An unused first appointment releases the unit after its window and failed trips resolve. Two poor daily reviews can end an established lease. Normal daytime absence preserves housing. Condos require the established buyback before redevelopment and never accrue residential rent.
- The tower bills ticket admissions on arrival and parking on departure. Event preparation has its own cost. Terminal groups use real eligible subway and dock sites. Dirty checkout inventory remains blocked until a routed service job completes. Depot workers share real duty capacity. Other staffed businesses use staffing slots and daily wages.
- The clock, service jobs, queue membership, underlying lease, booking, signed terms, wallet holds, receipts, pending returns and seeded demand are serializable. Session schema 10 adds the population snapshot. Older supported saves migrate in memory, honoring existing quotes and retaining ledger history. Use the existing save and backup controls. Earlier builds cannot load schema 10.

## Reproduce the checks

Use Godot 4.7.2 stable .NET and .NET SDK 10.0.301 targeting net8.0. Run in PowerShell from the project root. Adjust only the engine path if installed elsewhere.

```powershell
$godot = 'I:\Program Files\Godot\Godot_v4.7.2-stable_mono_win64_console.exe'
dotnet build VerticalDistrict.sln --nologo
& $godot --path . res://Scenes/Inhabited.tscn
dotnet run --project tests/VerticalDistrict.Management.Tests -c Release -- Inhabited
dotnet run --project tests/VerticalDistrict.Management.Tests -c Release -- Routines
dotnet run --project tests/VerticalDistrict.Management.Tests -c Release -- Wallet
& $godot --headless --path . -- --construction-smoke --shops-smoke
& $godot --headless --path . -- --construction-smoke --inhabited-smoke
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\verify.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\export-windows.ps1
```

The developer scene uses isolated save storage. For rendered evidence, run the focused inhabited check without `--headless` and append `--management-captures`. The normal player menu uses regular saves.

### Observed results

The integrated build completed with one successful retry while the game assembly was in use. The Windows release build had zero warnings and zero errors. All 390 cases passed across Core (36), Transport (73), Persistence (97), Geography (23), Simulation (43), Finance (18) and Management (100). Godot also ran the construction, title and settings scenes. The Windows root-certificate store was unreadable in the headless test environment. These tests run offline.

- The full shop trip paid 4,500 cents at tick 8,293 and exited at 8,305. The test saved and loaded during service.
- In the Godot game, employee 1 bought order 31 for $18, kept $12 and returned to work at 12:24. A control session produced identical state after the camera was moved away and a save was resumed. The Godot MCP playtest also showed eight office arrivals and the 09:00 rent in the running scene.
- The three-settlement run reached day 4 at 00:00 with 1,180 completed trips, 143 shop purchases, 272 meals, four paid stays and 1,059 ledger entries. Each balance reconciled through the final $24,657,220.20. Full serialized state matched at 1× and 60 frames per second with checkpoints and at 4× and 30 frames per second without them. The cash result includes starting capital and construction.
- Separate tests disrupted public access, exhausted a first move-in, restored a parked customer mid-visit, interrupted restroom use, demolished an employer during lunch and removed an active store while a condo owner was shopping. The latter returned home with the original deed and no extra charge.

## Scope and next work

The current 18 operating definitions keep their individual models. Sales, rents and guests share a ledger with explicit expense categories. Registered households and organizations are represented by their agreements and member IDs. Outside funding is a spending limit, with no simulation of individual employers’ books. Cinema and event admissions are individual paid visits. Advance ticket exchanges, durable advertiser campaigns, vehicle traffic, supplier inventories and individual shifts for every counter position remain outside this build.

The next independent improvement is to give counter staff the same routed shift and relief coverage as depot workers. The existing hourly schedules, service slots and inspected routes provide the inputs.

## Changed files

The lists below are relative to the project root. C# names omit the `.cs` extension.

| Directory | Files |
|---|---|
| Data and scene | `Data/simulation.rules.json`, `Scenes/Inhabited.tscn` |
| `src/VerticalDistrict.Core/Simulation` | BusinessState, SimulationRules, WalletState, InhabitedScenario, GameSession |
| GameSession partial files in that directory | Activity, Businesses, Commerce, Demolition, Displacement, Finances, ManagementPersistence, Ownership, OwnershipPersistence, Persistence, PopulationPersistence, Retail, RetailPersistence, Routines, Services, Tenancy, Wallets |
| `Scripts` | DistrictSetup, Main, Main.Dashboard, Main.Finances, Main.InhabitedTests and its UID, Main.Inspection, Main.Management, Main.ManagementLoop, Main.PropertyPanel, Main.Retail, Main.ShopTests, Main.Title, TowerCanvas, TowerCanvas.Inspection, TowerCanvas.People, TowerCanvas.TransportArt |
| `tests/VerticalDistrict.Management.Tests` | Program, InhabitedCases, NeighborhoodCases, RoutineCases, WalletCases |
| `tests/VerticalDistrict.Persistence.Tests` | ActivityPersistenceCases, ManagementPersistenceCases, OwnershipPersistenceCases, PlacementPersistenceCases, RetailPersistenceCases, TransportPersistenceCases |
| Other code | `tests/VerticalDistrict.Finance.Tests/Program.cs`, `tools/export-windows.ps1` |
| Documentation | README.md, docs/INHABITED_TOWER.md, FEATURES.md, FEATURE_MATRIX.md, PROJECT_STATUS.md, KNOWN_ISSUES.md, GDD_COVERAGE.md, CONTENT_CATALOGUE.md, RETAIL_OPERATIONS.md, FINANCES.md and four screenshots in this guide |
