# Vertical District

A single-player tower management prototype built in Godot 4 .NET. Construct a side-on district, connect rooms with physical transport, operate businesses, maintain hotel rooms, manage cash, and work toward seven provisional ranks.

The [transport construction correction](docs/TRANSPORT_PLACEMENT.md) adds complete stair/escalator placement, upward/downward elevator drags, in-place extension with riders aboard, compact car addition and independent room/transport selection. Legal overlap preserves rooms and their occupants. The preceding activity rules remain: housekeeping and maintenance need stairs or service elevators; staff commuting uses public access. The [placement reference ledger](docs/TRANSPORT_PLACEMENT_REFERENCE.md) distinguishes the English Windows manual from provisional dimensions, clearance and gestures. Existing management, ownership and retail gameplay is preserved. Later transport behavior and full game completion remain open; [project status](docs/PROJECT_STATUS.md) records the evidence and limits.

## Run and verify

Use Godot **4.7.2 stable .NET** and .NET SDK **10.0.301**. Projects target net8.0. From the repository root in PowerShell:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\verify.ps1
```

The script locates the matching installed engine, generates an ignored local NuGet feed configuration, builds the solution, runs seven test suites, and launches the headless scene. It installs no software. To supply an engine path explicitly:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\verify.ps1 -GodotPath 'I:\Program Files\Godot\Godot_v4.7.2-stable_mono_win64.exe'
& 'I:\Program Files\Godot\Godot_v4.7.2-stable_mono_win64.exe' --path . --editor
```

Substitute your matching .NET engine path. Open the existing `project.godot` and press **F5**. Individual checks, after setup:

```powershell
dotnet build VerticalDistrict.sln
dotnet run --project tests/VerticalDistrict.Core.Tests -c Release
dotnet run --project tests/VerticalDistrict.Transport.Tests -c Release
dotnet run --project tests/VerticalDistrict.Persistence.Tests -c Release
dotnet run --project tests/VerticalDistrict.Geography.Tests -c Release
dotnet run --project tests/VerticalDistrict.Simulation.Tests -c Release
dotnet run --project tests/VerticalDistrict.Finance.Tests -c Release
dotnet run --project tests/VerticalDistrict.Management.Tests -c Release
dotnet run --project tools/VerticalDistrict.Benchmarks -c Release
```

All test runners are dependency-free executables and return nonzero on failure. The [full verifier](artifacts/placement-verification.log) passed **301 cases plus Godot**, with zero build warnings/errors: 23 construction, 54 transport, 80 persistence, 22 geography, 33 simulation, 18 finance and 71 management. Real viewport acceptance covers the [placement cases A–L](docs/TRANSPORT_PLACEMENT.md), including moving-rider extension and exact saved continuation. The preceding [281-case activity run](artifacts/transport-reference-verification.log) and [260-case baseline](artifacts/reference-transport-baseline.log) retain their source states.

The [previous activity scale measurements](docs/TRANSPORT_ACCESS.md) cover 20/100/250 floors with separate public and duty routes, 25 rooms and 96 scheduled office workers. Six saved-hour continuations matched; the 250-floor workload recorded two abandoned journeys. Those measurements have not been repeated for the placement code. The earlier [bank/transfer measurements](docs/ADVANCED_TRANSPORT.md#verification-and-scale) and [PERFORMANCE.md](docs/PERFORMANCE.md) retain their original workloads. The old [111-case source-copy verification](artifacts/clean-source-summary.txt) is not current fresh-machine/Git-checkout certification. None establishes rendered FPS.

The fresh schema-9 / transport-4 [Windows executable](artifacts/windows/VerticalDistrict.exe) passed the placement, activity-access, transfer, retail and management scene **outside the editor**. Keep all **189 files (190,051,490 bytes)** in `artifacts/windows` together, including the PCK and runtime data, and launch `.\artifacts\windows\VerticalDistrict.exe`. The [export workflow](docs/EXPORT.md) rebuilds it with `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\export-windows.ps1`; this correction exported successfully on its first attempt. Thirty current views were reviewed; full interactive exported acceptance and graphical FPS remain unverified.

The preceding milestone's optional [normal progression scenario](docs/PROGRESSION.md) earned all seven ranks in **13/13 locations**, using unchanged prices and requirements, costed construction, real journeys, and the normal starting budget. That extended run has not been repeated after the finance changes; current tests cover all locations' gates and ordinary office income, plus the seven-day baseline's early promotions. Run the extended scenario separately:

```powershell
dotnet run --project tests/VerticalDistrict.Progression.Tests -c Release -- --all-locations --wall-seconds 120 --days 8
```

## Play

Choose **New district → Two-bank transfer scenario → Start transfer scenario** for the normal-budget 20-floor fixture. Twenty-four workers use two lower-bank cars, walk across floor 9 and join the upper-bank queue for offices on floor 19. Select a person to inspect their purpose and remaining route, or select a car/shaft to configure its bank. This preset starts with public elevators: duty work needs stairs or a separate service network. Select **Service duties only** to restrict a bank to duty journeys; public and commuting passengers then need their own permitted route. The [activity handoff](docs/TRANSPORT_ACCESS.md) explains access permissions; the [construction handoff](docs/TRANSPORT_PLACEMENT.md) explains compact car addition and compatibility with saved separate-column layouts.

The [business slices](docs/RETAIL_OPERATIONS.md) now include completed shop purchases, café menus, durable condominium ownership, returning households, safe buyback, and a facility guide with categories and site filters. The [content catalogue](docs/CONTENT_CATALOGUE.md) separates working models from unfinished cinema, event, advertising and infrastructure workflows. Full catalogue completion remains open.

Inspect a café or shop to preview its offering, then use **Apply offering & default price**. Accepted customers keep their original product, price and service duration. Purchases charge once when actual service completes; closing cancels unpaid work while customers return physically. The inspector separates retained recent purchase counts from lifetime operating finances. Comparable shops share finite customer demand; café lunch demand changes from 11:00 to 14:00. These are original provisional offerings, with no inventory simulation.

The [management loop](docs/MANAGEMENT_LOOP.md) extends the existing [finances and recurring billing](docs/FINANCES.md). Choose **New district → Start with an operating example** for the compact four-floor tower, or **Start with a 20-floor operating example** for the same facility mix spread through a taller tower. Both pay normal construction costs and use actual movement, business activity and service staff. The final game still supports 250 above-ground floors.

Open **Finances** for operating result, capital spending, net cash flow, category breakdowns, transactions and closing balances. Filter by billing day or facility. **Upcoming bills** separates upkeep from wages; full daily allocations are captured at midnight, including the partial first day. Saved outstanding bills retain their amounts after later staffing or price changes. Select a facility and choose **View facility transactions** for its history.

Open **Manage** for staff and service tasks, demand/satisfaction contributors and next-rank progress. Hire or dismiss at a service depot; dispatched staff must physically return before dismissal. Room controls distinguish contracted members from people inside, show fixed agreed rent and renewal, and expose actual booking/order state and complaints. Cafe purchases charge only after service; hotel checkout creates dirty inventory that requires routed work. See the [documented provisional policies and acceptance steps](docs/MANAGEMENT_LOOP.md).

The [inspectable office commute](docs/OFFICE_COMMUTE.md) remains available. Choose **New district**, scroll to **Office commute scenario**, keep **3 offices / 6 elevator seats**, and choose **Start office commute**. Confirm the reset. All construction is paid from the normal budget. Twenty-four workers arrive at 08:00, share the only elevator, occupy their offices, and begin their return at 18:00 regardless of commute duration. There are no stairs in this preset.

Use **People** to filter by ID, role or journey state, select riders or off-screen workers, and **Locate selected person**. Clicking a person, elevator car or shaft opens its live inspector. A selected bank shows hall calls, onboard IDs and requested stops; **Configure selected bank** opens the existing controls for that bank. Pause to examine queues without changing them. Inspection and camera movement do not advance the simulation.

Start from the operating example or choose **New district** for a city, fictional site, and normal/sandbox settings. Normal games begin with $2,500,000 at rank 1; sandbox starts at rank 7 with $25,000,000 and retains geographic restrictions.

Build a ground lobby and add supported floor slabs. Choose a tool under **Transport construction**, then **Use transport tool**: click the lower landing for complete stairs/escalators, or press and drag vertically for one elevator. **Edit shaft extent** changes an existing installation through its endpoint handles. New landing opportunities start disabled; existing stops and riders are retained. **Inspect room**, **Inspect transport** and **Remove transport** distinguish legally overlapping objects. See the [construction controls and acceptance](docs/TRANSPORT_PLACEMENT.md) for the provisional geometry and current limits.

An upper-floor office earns rent after workers actually arrive. A staffed cafe serves customers; a hotel reserves guests and cannot reassign dirty rooms until a worker from a service depot reaches and cleans them. Use **Transport** to configure banks, selected stops, service access, capacity and timing, or to pause/restore service. Select a room and open its operating controls to change prices, staffing and opening status. **Reports** shows daily results, traffic metrics, notices and next-rank requirements.

| Action | Control |
| --- | --- |
| Build / select / demolish | Left click with the active tool |
| Complete stairs / directed escalator | Choose under Transport construction, then click the lower landing |
| New elevator / extent edit | Vertical drag; Edit shaft extent uses existing top/bottom handles |
| Select overlapping objects | Inspect room / Inspect transport / Remove transport |
| Floor / inspect / demolish tool | F / V / X |
| Cancel tool | Escape or right click |
| Pause / resume | Space |
| Simulation speed | Pause / 1x / 2x / 4x buttons |
| Save / load menu | F6 / F9 |
| Pan | Middle-button drag or arrow keys |
| Zoom | Mouse wheel or - / + buttons |
| Ground / floor navigation | Home / Page Up / Page Down |
| Find facilities | Search stable ID/name/category/model; category/unlock filters; Facility guide |
| Manage district | Manage / Finances / Transport / Reports / Menu buttons |
| Inspect people, including riders | People, then select a row or use its filter |
| Inspect elevator | Click car/shaft, then Configure selected bank |

At 1x, one real second advances one game minute. Overloaded frames retain simulation work and display effective speed/backlog. Room salvage refunds half the construction cost; slabs do not refund money. Occupants and ownership contracts must be resolved before demolition.

Ground is floor 0. Above-ground floors are 0–249 and basements are -1–-10. Rank 5 unlocks the full above-ground cap. Subway construction requires both verified eligible infrastructure and a connected fictional site. Docks are optional and require a Hawaii waterfront site and normally rank 4. These restrictions remain in sandbox. Source evidence and Abu Dhabi's unresolved subway status are documented in [LOCATION_SOURCES.md](docs/LOCATION_SOURCES.md).

## Saves and settings

Manual saves, previous-save backups and three rotating autosave slots use Godot's `user://saves` directory; the Load menu displays its resolved path. Loading validates a candidate before replacing the live session and resumes paused. Backup recovery writes subsequent manual saves to `recovered.json`. Settings control autosave interval, interface volume and text size. In-game save/load passes the headless scene check; extended desktop acceptance remains pending.

## Desktop acceptance checklist

1. Launch and verify menus, readable cutaway/HUD, and city/site notes. Start a normal example and observe workers reaching offices and later leaving.
2. Try valid construction and rejected overlaps, bounds, missing support, unaffordable purchases and geographic gates. Rejections must preserve cash and state.
3. Inspect prices/staffing/open state. Close a business, wait for departure, and confirm no new sales. Check dirty hotel inventory and routed housekeeping.
4. Change stops on a stopped empty elevator, pause/restore service, and inspect real queues, passengers and warnings. Click panels while a building tool is active to check input isolation.
5. Pause, save during travel, reload, resume, and compare continued operation. Exercise backup/autosave choices and a corrupt-save rejection without replacing the live district.
6. Exercise overlays, text sizing, volume, camera and keyboard controls. Review daily financial reports and the explanation of unmet rank requirements.

These are broader acceptance steps, not a statement that every combination passed. Thirty current captures were reviewed, including [complete stair placement](artifacts/placement-stairs-preview.png), [occupied elevator extension](artifacts/placement-extension-built.png), [disconnected construction](artifacts/placement-disconnected.png), [denied duty access](artifacts/transport-access-blocked.png), [service controls](artifacts/transport-access-service.png), management, ownership and retail views. Reproduce all thirty with `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\review-management.ps1`; actual input, paused snapshot purity and panel isolation pass. For just the twelve construction views use `tools/review-transport-placement.ps1`. Historical finance/general captures retain their earlier scope. Full manual/accessibility acceptance, fresh-machine reproduction and rendered FPS remain open.

Architecture: `src/VerticalDistrict.Core` owns authoritative state; `Scripts` and `Scenes` provide the Godot adapter; `Data` contains original provisional definitions. See [feature matrix](docs/FEATURE_MATRIX.md), [decisions](docs/DECISIONS.md), [known issues](docs/KNOWN_ISSUES.md), and [next steps](docs/NEXT_STEPS.md).
