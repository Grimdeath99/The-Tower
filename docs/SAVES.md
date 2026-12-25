# Save browser

[Tower Activity](TOWER_ACTIVITY.md) saves today’s counters, passenger exits, visitor settings and queues. Historical towers keep their previous traffic model until you select **Enable daily traffic** in F4 → Rooms.

The two Tokyo checkpoints below show the tower before and after the floor 25 bridge opened. The game draws each preview from the saved floors, rooms, lifts and connections. It uses the saved city and time of day for the background. The image travels with the layout, so importing a file or opening a backup needs no separate image file.

![Load game in Godot showing the tower before and after the floor 25 connection](save-browser.png)

See [Keep several checkpoints](FEATURES.md#keep-several-checkpoints) for controls, autosaves and recovery.

To import a tower, drop a single compatible `.vdsave` onto the title screen, your tower or the Load browser. Confirm the import to make a separate copy, then choose **Load** when you are ready to switch. Cancelling leaves the current session and source file untouched.

## Files and compatibility

The game accepts saves larger than 64 MiB. There is no fixed game size cap. Large saves still need enough memory for the JSON data and the restored tower, plus disk space for the new file and any previous generation.

The C# adapter in `vd_saves/` uses the game's existing session snapshots. The separate module described in the brief was unavailable. The game's own `.vdsave` format has been tested with this build. Compatibility with an external codec is unverified.

- Each `user://vd_saves/<id>.vdsave` has a stable file ID. Renaming changes its display name while preserving its timestamp and backup. Confirmed deletion removes both the primary and its `.prev` file.
- The envelope version and simulation schema are independent. The loader checks the checksum, content, schema and reconstructed world before replacing the active session. Recovery opens the previous generation paused.
- The game copies supported legacy JSON saves into new manual entries once. It leaves the original files unchanged and records successful imports so deleting an entry will not cause it to reappear.
- The simulation captures a detached checkpoint between ticks. A serialized worker handles encoding, validation and file access. A replacement is written to a temporary sibling and verified before publication.

## Verification

The large-save regression wrote, discovered, loaded, exported and reimported a 67,269,590-byte checkpoint. All 1,024 ledger entries matched after reload and import. The solution built cleanly, all 139 persistence and 94 simulation tests passed, and the Godot title and save browser checks passed.

### Original save browser verification

The full solution built with zero warnings and zero errors. All 659 cases across the seven Release suites passed. The separate Tokyo progression run also passed. Tests used isolated save directories.

| Suite | Passed |
| --- | ---: |
| Core | 60 |
| Transport | 88 |
| Persistence | 138 |
| Geography | 23 |
| Simulation | 81 |
| Finance | 18 |
| Management | 251 |

A new .NET process reopened four checkpoints, including two with identical names. It loaded them in reverse order and checked the balance, floor 25 connection and passengers. Continuation tests compared the serialized simulation on each of the next 200 ticks during lift travel, bridge construction and use, a hotel stay and pending charges.

Persistence tests covered damaged and missing primaries, recovery, failed writes, incompatible imports, legacy migration, renaming, deletion and separate quick saves and autosave rings across towers.

Godot 4.7.2 passed the construction, title, settings and settings restart smoke tests. The rendered save browser tests passed at 960×540 and 1920×1080 with keyboard and mouse input. They exercised previews, modal input blocking, cancellation, overwrites, rename, delete, recovery, export collisions and import into an independent tower.

## Save timings

These are medians of seven Release trials on the test machine. Each tower had 25 rooms, 96 people and six lift cars. The benchmark varies height while keeping occupancy fixed. It does not measure a fully occupied high-rise or frame rate.

| Floors | Session JSON bytes | Capture (ms) | JSON encode (ms) | Portable save after capture (ms) | Portable load (ms) |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 20 | 305,041 | 1.13 | 0.65 | 21.75 | 8.84 |
| 100 | 317,241 | 1.30 | 0.61 | 20.71 | 8.03 |
| 250 | 367,506 | 1.25 | 1.02 | 27.18 | 10.66 |

The portable save measurement includes encoding, validation and the disk write. JSON encoding is also shown separately for comparison. Run `dotnet run --project tests/VerticalDistrict.Simulation.Tests -c Release` to repeat the continuation checks and benchmark.
