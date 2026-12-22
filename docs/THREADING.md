# CPU limits and simulation

## Playing with other applications open

The Windows game reads its allowed logical processors once at startup. By default it selects half, rounding down with a minimum of one. This restricts the current game process, including Godot's own threads. It does not change Windows settings or other applications. Other programs can still use any processor available to them.

To force one logical processor, pass `-- --single-core` when launching the game. With Godot 4.7.2 .NET installed, run the current project from its root in PowerShell.

```powershell
& 'I:\Program Files\Godot\Godot_v4.7.2-stable_mono_win64.exe' --path . -- --single-core
```

Omit the two final arguments for the default limit. A machine exposing only one processor follows the serial path automatically. Save files work in either mode.

| Available logical processors | Game limit | Simulation threads, including the simulation owner | Floor report workers | Separate save writer |
| ---: | ---: | ---: | ---: | --- |
| 1–3 | 1 | 0 | 0 | No |
| 4 | 2 | 1 | 0 | No |
| 8 | 4 | 2 | 0 | Yes |
| 16 | 8 | 4 | 2 | Yes |
| 22 | 11 | 6 | 3 | Yes |

The main thread uses one place in the budget. The table shows maximum concurrent work for each subsystem. Jobs use fewer workers when there is little to do. Background work sleeps when idle. On Windows the simulation thread also runs at below-normal priority. If the OS prevents setting affinity, the game logs a warning and still limits its own workers. Other platforms use worker limits only. The `--serial-simulation` testing option disables the simulation, reporting and save workers without reducing the Windows mask to one processor.

## What runs where

The existing C# Godot game uses its original fixed clock, rates and world schema. No separate GDScript package was available. The integration uses the production `Main`, `GameSession`, `TransportSystem` and `SaveSession` classes.

- The scene owns the displayed game. A release or confirmed edit targets its committed tick and gets a sequence number. Uncommitted drags, mouse movement, zoom, HUD, audio, graphics and texture uploads remain with Godot.
- The worker advances a private continuation. There is only one batch in flight. Normal batches contain up to 32 fixed steps. Pending bridge removal limits publication to one step at a time. The scene keeps drawing the last committed tower while polling. An edit invalidates older speculative work. Elapsed time is deducted only on publication and is replayed from the edit boundary if needed. Pause adds no time.
- Simultaneous path changes, arrivals on stairs, escalators and decks, and eligible elevator calls use separate route caches and disjoint result ranges. The owner resolves seats, transfers and traffic events in stable order. Ticks where one bank can feed another retain the serial dispatch order.
- Room demand, complaints, office and home applicants, hotel offers, retail and dining choices, upkeep and wages can be scored in parallel. The simulation owner handles random draws, admissions, signed terms, stock, bills, refunds and ledger postings in order.
- Utility demand and disconnected networks can run in parallel. Consumers sharing a supply are resolved together before inventory and costs change. The owner also handles construction, maintenance assignments and service completion.
- Analytics captures room counters at a committed tick, combines wings at the same signed level and counts tall rooms once. Occupancy and satisfaction use combined denominators. Small reports run inline. Reports with at least 2,048 room records can use up to four workers. Old-generation results are discarded.
- A save captures a detached snapshot and paints the cutaway on the scene thread. A single queue handles PNG resizing and encoding, file validation, writing and recovery. The twelve most recent thumbnails are cached. Older previews regenerate from saved geometry. Successful world replacement changes the runtime generation, clears the time budget and keeps the saved tower ID separate. Exiting joins the worker, retires reports and finishes accepted writes.

The main thread still validates edits, copies state for the first batch after an edit, samples reports, captures checkpoints and binds the resulting views. On one processor it also advances ticks and completes file operations synchronously. A failed worker cannot publish a partially updated tower. The game falls back to the serial clock with the uncommitted time still due.

## Repeating the checks

The [project verifier](../tools/verify.ps1) runs the seven .NET suites and the Godot scene checks. To run just the two CPU modes and the desktop profile after building the solution, use the commands below.

```powershell
$godot = 'I:\Program Files\Godot\Godot_v4.7.2-stable_mono_win64_console.exe'
& $godot --headless --path . -- --title-smoke --thread-smoke
& $godot --headless --path . -- --title-smoke --thread-smoke --single-core
& $godot --path . --resolution 1600x900 -- --title-smoke --thread-profile
```

The tests use isolated save directories. The two game checks build a second crossing on floor 25, fast-forward, press F5 twice during a crossing, review the preview, rename and restore the checkpoint, compare at least 200 subsequent ticks with an uninterrupted run and leave the scene during an accepted write.

## Verification results

The Debug solution built without warnings or errors. Release tests passed for Core (60), transport (88), persistence (138), geography (23), simulation (94), finance (18) and management (270). The separate Tokyo progression run reached rank 7. The 20 standard Godot scene checks passed, as did settings restart, the threaded and single-processor crossing tests and the single-processor title and save browser test.

- Serialization matched at the same committed ticks with one, two and four simulation workers. Tests included simultaneous arrivals, staircase and escalator changes, elevator transfers, access changes, a busy crossing, removal and refunds. The utility comparison covered 128 clients and two independent supply networks during an outage and recovery. The economy comparison included 128 storefronts, bills and competing offers.
- A forced slow worker could finish after an edit or a replacement without altering the newer state. A forced worker exception preserved the pending time and completed it through the serial clock. Fixed input at frame limits of 30, 60, 120, 144 and unlimited matched the serial baseline after pending steps finished.
- With `--quit-writing` added to the threaded smoke command, Godot quit while the final save was pending. A separate read after process exit verified the file's checksum and the requested tick (582).
- The floor report suite covered 20, 100 and 250 synthetic floors at 64 rooms per floor with worker limits of 0, 1, 2 and 4. The separate Release transport benchmark passed continuation for 300 logical passengers at each of those heights with ten basements and 10,000 ticks.

### Desktop measurements

Windows, Intel Core Ultra 9 185H, 22 logical processors, NVIDIA GeForce RTX 4060 Laptop GPU, Godot 4.7.2 .NET, Debug build, OpenGL compatibility renderer, 1600×900, sound output disabled. Windows reported 11 allowed processors in the default run and one in the single-processor run.

Each pass used 48 warmup frames and 180 measured frames at 4× speed, with a fixed input delta of 1/60 s per frame. Frame times use wall time. The serial comparison on 11 processors retains the background save writer. The one-processor pass runs the save path synchronously. Each pass included three quick saves. These are short local measurements with different populations, not a capacity limit.

| Tower | Floors including ground | Rooms | People at measurement start | Final tick |
| --- | ---: | ---: | ---: | ---: |
| Operating | 20 | 14 | 25 | 1,392 |
| Sky | 31 | 43 | 41 | 1,497 |
| Commuter | 250 | 40 | 288 | 1,392 |

Frame, foreground and job values are median / 95th percentile in milliseconds. Foreground measures time in the simulation advance call, including publication. The threaded path polls and never joins a worker during ordinary frames. Job time includes preparation of the next view. Outstanding ticks include work in flight and show median / 95th percentile / maximum. Save values are median foreground submission / end-to-end completion in milliseconds. Allocation is managed memory per wall second and resident memory is the process working set at the end of the sample.

| Tower | Mode | Frame ms | Foreground ms | Job ms | Outstanding ticks | MiB/s | Resident MiB | Save ms |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Operating | Serial | 2.330 / 4.920 | 0.206 / 1.092 | 0.205 / 1.091 | 0 / 0 / 0 | 56 | 472 | 3.668 / 45.218 |
| Operating | Threaded | 2.120 / 2.990 | 0.013 / 0.023 | 0.267 / 0.912 | 4 / 4 / 4 | 75.6 | 476 | 3.690 / 30.430 |
| Sky | Threaded | 3.770 / 5.401 | 0.021 / 0.033 | 0.549 / 2.262 | 4 / 4 / 8 | 89.2 | 466 | 3.334 / 40.101 |
| Sky | Serial | 3.163 / 5.772 | 0.353 / 2.974 | 0.353 / 2.973 | 0 / 0 / 0 | 84.6 | 476 | 4.059 / 36.628 |
| Commuter | Serial | 3.902 / 7.633 | 0.425 / 3.029 | 0.424 / 3.028 | 0 / 0 / 0 | 219.3 | 484 | 3.459 / 67.276 |
| Commuter | Threaded | 2.867 / 4.538 | 0.012 / 0.019 | 0.538 / 1.829 | 4 / 4 / 12 | 338.1 | 516 | 1.930 / 50.857 |
| Operating | One CPU | 1.953 / 3.902 | 0.208 / 0.975 | 0.207 / 0.974 | 0 / 0 / 0 | 46.2 | 475 | 37.679 / 37.696 |
| Sky | One CPU | 3.683 / 6.483 | 0.532 / 3.259 | 0.531 / 3.257 | 0 / 0 / 0 | 61.6 | 469 | 54.506 / 54.524 |
| Commuter | One CPU | 6.121 / 11.985 | 1.457 / 6.446 | 1.456 / 6.444 | 0 / 0 / 0 | 105.3 | 473 | 150.788 / 150.803 |

Serial and threaded final states matched byte for byte after the last in-flight steps finished. The 250-floor run had a lower 95th-percentile frame time with threading, alongside higher allocations and resident memory. On the smaller skybridge example, median frame time rose and the 95th percentile fell slightly. A one-processor save can briefly interrupt play, particularly in the busy commuter tower.
