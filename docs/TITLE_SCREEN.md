# Title screen and session handoff

Godot 4.7.2 stable .NET · C# · 12 December 2026

![Fresh launch at 1920 × 1080 with New Game focused](title-screen.png)

## Try the full loop

1. Launch the game normally. With no usable save, **New Game** has focus and **Continue** explains why it is disabled. Up and Down skip disabled items. Enter activates the focused control. Escape closes a submenu and stays on the title at the root.
2. Open **New Game**, pick a location and go **Back**. This only changes form values. Reopen it and enter a tower name. Choose **Hawaii → Fictional waterfront plot** and the four-floor operating example. Verify the site note for docks and the absence of subway access. Choose **Start Game**. For a blank site instead, keep **Empty foundation** and use **L** to build an entrance on G.
3. Build or run the clock, then pause with **Space**. Choose **Manage → Return to title → Save and return**. The manual slot is shared across towers and preserves its previous valid version as a backup. **Cancel** keeps the current game. **Leave without saving** discards changes. A failed save keeps the game open.
4. Check the tower, location and time below **Continue**. Leave the lifts moving for a while, press Enter, and compare the paused clock, cash and tower with the saved state. Return again and use **Load Game** to select a specific snapshot. Pick a backup to recover into the separate manual slot.
5. Under **Settings**, adjust volume with Left and Right, change text size or toggle menu motion. Use **Apply**, then reopen [Settings](SETTINGS.md) after relaunch. **F11** starts a 15-second display confirmation in a standalone desktop window. **Credits** scrolls with the arrows, Page Up, Page Down or mouse wheel. **Quit** exits on desktop.

Use the isolated smoke command below for damaged, missing and unsupported files. It creates its own temporary game data under `artifacts/title-tests/<run id>`.

## Implementation and files

| Area | Source and behavior |
|---|---|
| Entry and lifecycle | `project.godot` selects `Scenes/Title.tscn`, an instance of Main with the player-start group. `Scripts/Main.cs` and `Scripts/Main.Title.cs` load definitions and preferences, hand a validated session to the construction interface and replace the old scene on return. `Scenes/Main.tscn` still opens the Tokyo fixture directly. LobbyPlacement, TransportPlacement and the construction smoke argument keep their controlled starts. |
| Presentation | `Scripts/TitleScreen.cs`, `TitleScreen.Home.cs` and `TitleScreen.Pages.cs` coordinate navigation, discovery, fades and loading. `Scenes/TitleBackdrop.tscn` uses `TitleBackdrop.cs`, `TitleBackdrop.Architecture.cs` and `TitleBackdrop.City.cs`. The local clock drives lifts, walkers and a few lights. The background shares the pixel painter and lobby rendering exposed in `TowerCanvas.Scenery.cs` and `TowerCanvas.Lobbies.cs`. |
| Session setup and gameplay | `Scripts/DistrictSetup.cs` shares a form and immutable starting choices with gameplay. `Main.Management.cs`, `Main.Inspection.cs`, `Main.CivicCenter.cs` and `Main.Transfers.cs` use the existing core factories and replacement confirmation. `Main.BuildSidebar.cs`, `Main.Dashboard.cs` and `Main.PropertyPanel.cs` expose return, display preference and tower identity. The 13 locations come from `Data/locations.json`. Rank, seed, cash, site gates and floor limits still come from the simulation. |
| Saves | `src/VerticalDistrict.Core/Persistence/DistrictSaves.cs` checks the manual, recovery and three rotating autosave slots plus backups. `Simulation/GameSession.cs` and `GameSession.Persistence.cs` store an optional display name of up to 32 characters. File names never come from the tower name. Saves without this field remain readable. |
| Settings and sound | `Scripts/DistrictSettings.cs`, `SettingsControls.cs`, `DistrictAudio.cs` and `DistrictAudio.Score.cs` extend the existing `user://settings.cfg` and Interface bus. Master, music, effects and interface levels include a true mute at zero. “After Five” is an original synthesized 51.2-second loop. The music player stops before construction. |
| Distribution and tests | `export_presets.cfg` includes the startup and backdrop scenes, cutaway assets, fonts and OFL texts. `Scripts/TitleTests.cs`, `tests/VerticalDistrict.Persistence.Tests/Program.cs`, `tools/verify.ps1` and `tools/export-windows.ps1` exercise the flows. The player guide, feature matrix, project status, export notes and README describe this release. |

### How Continue chooses a save

A successful save or load records its known slot name in `user://saves/last-played.txt`. A legacy installation without that marker uses the newest valid file by local file modification time. If the preferred slot is missing or incompatible, Continue identifies a fallback when possible and Load Game shows the details. Broken files remain untouched.

Discovery deserializes each candidate off the main thread without advancing it. It keeps descriptions only. Continue stays disabled while the scan runs. Loading reads the chosen file again, validates the session and compares the description and timestamp with the selection. Only a successful result can enter gameplay. Loading a backup directs future manual saves to `recovered.json`. The in-game F9 dialog shows the resolved save folder.

## Commands

Run these in PowerShell at the repository root with the pinned .NET 10.0.301 SDK. The setup script configures the bundled offline Godot packages.

```powershell
$godot = 'I:\Program Files\Godot\Godot_v4.7.2-stable_mono_win64_console.exe'
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\setup.ps1
dotnet build VerticalDistrict.sln --nologo
& $godot --headless --path . --import
& $godot --path .
```

The first two checks below run all seven suites and both headless scenes, then exercise the title again with desktop rendering and PNG captures. The final command uses the matching installed Windows export templates and tests the resulting executable.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\verify.ps1
& $godot --path . --resolution 1920x1080 -- --title-smoke
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\export-windows.ps1
```

## Verification and limits

- **Build and release.** The C# build finished with zero warnings and errors. The Godot resource import passed in an isolated editor profile. The combined verifier passed all 357 tests and both headless scenes. One earlier verification run failed after printing the title pass marker. Three separate repeats and the final combined run passed. The exported executable passed both scene checks. The extracted [Windows x64 ZIP](../artifacts/VerticalDistrict-Title-Windows-x64.zip) also passed the rendered title check. The package includes the illustrated player guide and both font licenses.
- **Automated checks.** The seven suites ran 35 construction, 71 transport, 95 persistence, 22 geography, 40 simulation, 18 finance and 76 management cases. The construction smoke covers the existing dashboard, lobby, floors, tutorial, saves, transport and operating systems. The title test injects Godot viewport keyboard and pointer events and also sets selected form values directly. It checks fresh focus, cancellation, an empty-site lobby purchase, the Hawaii waterfront, repeated activation, save and return, exact paused restoration, invalid files, settings, menu and music counts, and unchanged save bytes during animation.
- **Rendered review.** Inspected desktop captures at 1280×720, 1920×1080, 2560×1440 and 2560×1080. The left menu and its hit areas stay inside the frame. The cutaway keeps its proportions as more sky and street become visible. Settings, save metadata, the failure panel, setup, credits and return confirmation were also reviewed. The graphical run toggled fullscreen and returned to a window. The motion and mute checks assert live player, processing and bus state.
- **Art and audio.** The title skyline, terraced facade, pixel walkers, menu symbols and lift cars are original decorative artwork. The rooms use the existing interior atlas and office art. Several rooms reuse the same illustrations. The lobby shares the existing grand entrance painter. There are no missing title art dependencies. Sound balance on physical speakers, physical controller hardware, non-Windows platforms and extended performance profiling remain unverified. The offline sandbox can log a Windows root certificate store diagnostic. The checks do not require a network.
- **Shutdown and capture.** A separate first launch of the extracted game with a clean profile and no test driver showed New Game selected and Continue disabled. Stopping Godot's movie recorder after 12 frames with `--quit-after` reported a retained WAV stream and playback at shutdown. Repeating the test with the in-game Quit button, and a 180-frame launch without movie recording, exited cleanly.
- **Local evidence.** See `.build/title-verification.log`, `artifacts/title-import.log`, `artifacts/title-run.log`, `artifacts/export-smoke-process.log`, `artifacts/export-title-process.log` and `artifacts/title-packaged-graphical.log`. The Windows archive is 93,307,134 bytes with SHA-256 `DE15D336CAB987C0FEBFF0CD17CF18E2533DFADCAADF281AD1B7C3D54F45688F`.
