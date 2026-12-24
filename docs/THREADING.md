# CPU limits and simulation

## Production integration map

`Scenes/Title.tscn` starts the C# `Main` control. Its settings service loads
local preferences before the first save browser or playable district.
`Main._Process` feeds the one `FixedStepRunner` through `SimulationLane`.
`EditSession` and `ResetSessionView` mark command and replacement boundaries.
The Sky example also creates a `GameSession` here. There is no separate 30 Hz
board in this checkout.

* **Journey** — `GameSession` owns the people and schedules. `TransportSystem`
  owns physical links, weighted `FindRoute` queries, hall calls and cars.
  `AdvanceJourneys` advances legs and `ResolvePeople` consumes the result.
* **Purchase** — `ShoppingScore` selects eligible offers. `UpdateCommerce`
  checks the order and room readiness. The accepted price, wallet and stock
  belong to the session. `ConstructionWorld` owns the signed ledger and balance.
* **Outage** — the session's utility grid maps contiguous floors and connected
  bridges to branches. `UtilitySolver` allocates supply. `AdvanceUtilities`
  settles stores and charges. Room readiness uses the allocated services.
* **Publication** — the scene displays only committed sessions. Analytics
  captures detached counters for `FloorReports`. `SaveSession` checkpoints the
  same committed tick and speed through `SaveLibrary`, including the existing
  cutaway image. Scheduling state belongs to the machine.

## Playing with other applications open

Open **Settings → CPU & performance** from the title or pause menu. **F8** opens the same tab directly from play. Apply saves the settings in the local `settings.cfg`. Cancel discards pending edits. Reset Category restores the CPU defaults in the draft. Existing configurations without a scaling setting start in Automatic.

The first line reports the last tower activity, estimated CPU use by other apps, the current worker allowance and ceiling, and the reason for the decision. Settings pauses the tower. Machine readings continue during the pause. The second line previews the foreground limit, including the main thread.

| Profile | Automatic reserve | Maximum workers | Foreground FPS |
| --- | ---: | ---: | ---: |
| Light | 50% | 4 | 30 |
| Balanced (default) | 25% plus the half-CPU ceiling | 8 | 60 |
| Performance | 12.5% | 12 | 60 |

The game reads Godot's logical processor count. Automatic reserves round up. The default **Balanced** budget also caps the main thread and game workers together at half the logical processors, rounded down with a minimum of one. On 8 logical processors, that allows 3 workers. On 22 it allows 8 workers plus the main thread because of the Balanced profile limit. A numeric reserve replaces the automatic reserve and the extra half-CPU ceiling. A numeric worker limit can lower the profile ceiling further. A stricter frame limit under Display still applies.

Choose **Worker limit → 0 · Single core** to use the main thread for simulation, reports and save work. The launch option `-- --single-core` forces this path regardless of stored preferences. It also works on a one-processor machine. The reserve is a scheduling target. The game leaves processor affinity and process priority alone. Godot, the runtime and the OS can schedule their own threads independently.

- **Automatic** starts with one worker when possible. Each wall-clock second, completed batches contribute step-weighted traffic and room counts, elapsed time divided by the budget for those steps, and the largest number of overdue steps. The busiest signal wins. Walking, riding and route seeking count once. Hall queues count twice. Economic rooms contribute 1/12 and utility consumers 1/20. The passenger pass counts traffic during simulation.
- Quiet, Steady, Busy and Peak request 1, 2, 4 and 12 workers before limits. The three thresholds for increasing activity are 32/160/480 work units, 25/55/85% of tick time, or 2/4/8 overdue steps. Two consecutive readings are required to add one worker or lower the allowance for a quieter tower.
- The Windows sampler reads aggregate system times and this process's total CPU time. Linux reads the aggregate line in `/proc/stat` and `/proc/self/stat`. Neither needs an application list. Rising outside use limits workers on the next reading. Falling pressure decays by averaging. A dash means no valid sample. The first two missed readings retain the previous pressure cap. After three, only tower demand and configured limits apply. Windows systems with multiple processor groups fall back to tower demand.
- **Fixed** requests the foreground ceiling during play. Losing focus caps either mode at one worker and 15 FPS. The default is quarter speed. Pause and Continue are available. The selected tower speed survives these changes. Focus restoration adds no catch-up time for a pause.

## Scheduling and gameplay

The available project targets Godot 4.7.2 .NET. The separate GDScript package, 4.8 extension and its example runners were absent. This integration is implemented directly in C# and uses the existing 60 game seconds per real second at 1×. The Sky example shares this clock. The original city rules, seven ranks, 250-floor limit, sprites, full journal and save validation remain in use.

- `TowerWorkerPool` admits jobs from one FIFO queue. Workers sleep while idle. The coordinator counts against the allowance and is the only worker that can partition jobs and wait for them. A change of width takes effect after outstanding work drains. Startup failures lower the available capacity. A zero allowance runs the same work synchronously.
- One world batch advances a private continuation. Rendering polls for completed state. Edits invalidate speculative work and retain the time owed. A new game or successful load resets tower demand and retires old publications while keeping machine pressure. A failed worker leaves the last published tower available for serial recovery.
- The original weighted routing model retains physical hall access, service permissions, the two-lane escalators, transfers, door dwell and unequal travel distances. Each independent route reader has a bounded cache of up to 32,768 answers. Car assignments, arrivals, transactions and events resolve in stable order. Room scoring and independent utility calculations can use parallel ranges.
- The metered grid reserves a 4 kW critical feed per enabled car or escalator pair. This reuses the game's lift rate because the catalogue has no separate escalator rating. Cars connect at the lowest served landing. Escalators connect at the lower landing. Power is allocated by zone in bank and car order, then by landing. Only the existing minute settlement consumes inventory and posts charges. An outage closes affected routes. A moving car reaches its next landing before releasing riders. Manual closures and repair states survive power restoration. Optional power flags are absent from old saves and default to normal operation.
- On arrival, `EnterRoom` checks `Ready` and current utilities. A customer blocked by a blackout abandons the unpaid order. Successful service settles the accepted price and goods expense once through `PayOrder` and the existing ledger.
- A floor report runs as one pool job on detached counters. The save queue serializes operations in its directory. Capture and thumbnail composition start on the scene thread. Encoding and validation use the shared budget. In serial mode a large save may briefly interrupt play. The game retains the existing preview, rename, delete, recovery and portable-save features, including files over 64 MiB.

## Repeating the checks

Build the solution and run [the project verifier](../tools/verify.ps1), or run these targeted checks from the project directory with a matching Godot .NET installation.

```powershell
$godot = 'I:\Program Files\Godot\Godot_v4.7.2-stable_mono_win64_console.exe'
dotnet run --project tests/VerticalDistrict.Simulation.Tests -c Release
dotnet run --project tests/VerticalDistrict.Simulation.Tests -c Release -- --live-cpu
& $godot --headless --path . -- --title-smoke --cpu-smoke
& $godot --headless --path . -- --title-smoke --thread-smoke
& $godot --headless --path . -- --title-smoke --thread-smoke --single-core
& $godot --path . --resolution 1600x900 -- --title-smoke --thread-profile
& $godot --path . --resolution 1600x900 -- --title-smoke --cpu-profile
```

The test modes use isolated save and settings directories. For a live workload, run `dotnet tests/VerticalDistrict.Simulation.Tests/bin/Release/net8.0/VerticalDistrict.Simulation.Tests.dll --background-cpu` in a second terminal about three seconds after `CPU_LIVE_START`. It runs up to four competing jobs for five seconds. Add `--fast-profile` to the Godot CPU profile for the 4× replay.

## Verification on Windows x64

The Debug solution built cleanly. Release suites passed for Core (60), transport (88), persistence (139), geography (23), simulation (107), finance (18) and management (270). The Tokyo progression run reached rank 7. Godot checks covered the settings draft, restart, F8, focus loss and return, single-core mode, construction, transport, commerce, utilities, analytics, gameplay and the save browser. The headless sandbox reported an unavailable Windows certificate store. The tests use local files.

A controlled replay changed the allowance from one to five workers, down to one under external pressure, then back to five. The full serialized world matched the serial reference after every tick. Further tests covered a rider save, a queued report, immediate focus loss, a battery exhausted during travel, an unpaid shopping arrival during a blackout and a transition to zero workers with outstanding steps.

### Desktop measurements

Godot 4.7.2 .NET, Debug, Windows x64, 22 logical processors, NVIDIA GeForce RTX 4060 Laptop GPU, OpenGL compatibility renderer, 1600×900. Each fixed-width run used 48 warmup frames and 180 measured frames at 4× with identical 1/60 s input deltas, no frame limiter and three quick saves. Every width produced the same final serialized state for its tower. These are local measurements and vary with workload.

| Tower | Workers | Frame median / p95, ms | Batch submission median, ms | Batch elapsed median, ms | Save elapsed median, ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Operating, 20 floors | 0 | 2.278 / 4.632 | inline | 0.198 | 38.988 |
| Operating | 1 | 1.834 / 2.403 | 0.009 | 0.228 | 26.328 |
| Operating | 8 | 1.957 / 2.628 | 0.010 | 0.205 | 23.966 |
| Sky, 31 floors | 0 | 4.019 / 6.696 | inline | 0.314 | 32.162 |
| Sky | 1 | 3.096 / 4.241 | 0.012 | 0.348 | 27.251 |
| Sky | 8 | 2.897 / 3.782 | 0.011 | 0.342 | 32.075 |
| Commuter, 250 floors | 0 | 3.825 / 7.355 | inline | 0.566 | 64.473 |
| Commuter | 1 | 3.148 / 4.759 | 0.009 | 0.564 | 48.782 |
| Commuter | 8 | 3.365 / 5.038 | 0.010 | 0.454 | 50.448 |

Submission includes the foreground fork when needed. Elapsed time runs through completion of the detached view, excluding the delay until a subsequent frame polls for it. Serial jobs run inline. More workers did not improve every measurement.

Under Automatic at 1× the 250-floor tower began with 288 people. Workers rose from one to four and fell to two as traffic eased. Estimated other CPU use during the competing workload was 31.0–35.5%. There was enough headroom to avoid a pressure cut. This run finished at tick 1,260 with a median 0.014 ms submission and 0.301 ms elapsed over 778 batches. The 4× run finished at tick 3,600. Both matched uninterrupted serial simulation. Linux counter parsing was tested with fixtures. Live Linux and web exports were not tested.
