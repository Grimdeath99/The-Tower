# Settings delivery and verification

12 December 2026 · Godot 4.7.2 .NET · C# · Windows x64 · GL Compatibility

[Player guide and A–N manual checks](SETTINGS.md#manual-verification) · [Display](settings-display.png) · [Audio](settings-audio.png) · [Confirmation](settings-confirm.png)

## Reproduce the checks

Run from the repository root in PowerShell, with the project's installed Godot .NET engine, SDK, local package cache and matching Windows export templates.

```powershell
dotnet build VerticalDistrict.Game.csproj --no-restore --nologo
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\verify.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\test-settings.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\export-windows.ps1
```

The verifier builds `VerticalDistrict.sln`, runs seven test projects in Release and executes the construction, title and settings scenes headlessly. To repeat the two menu checks separately after building, use the installed engine path below or substitute your own.

```powershell
& 'I:\Program Files\Godot\Godot_v4.7.2-stable_mono_win64_console.exe' --headless --path . --log-file .build/title-headless.log -- --title-smoke
& 'I:\Program Files\Godot\Godot_v4.7.2-stable_mono_win64_console.exe' --headless --path . --log-file .build/settings-headless.log -- --settings-smoke
```

The standalone graphical script opens a game window, changes its size, tests a display trial and restarts with a unique test profile. Leave that test window alone during the timer. Choosing Keep accepts the change and interrupts the automatic timeout check. This script uses the Dummy audio driver. It saves captures under `artifacts/settings-*.png` and logs in `artifacts/settings-render-{smoke,restart}.log`. The two processes share only an isolated test directory under `artifacts/settings-tests/`. The export runs all three headless scene checks again against the executable before publishing the Windows folder.

## Windows package

All 211 files in the release ZIP matched the tested export by SHA-256. The archive is `VerticalDistrict-Settings-Windows-x64.zip` (93,584,425 bytes). Its SHA-256 is `940995120BA84F690024E929A29543D65C2E692C5A7FE14FCAD52EA027849FA6`.

A fresh extraction passed the graphical Settings check with a 15.055-second rollback and a 112 ms hover measurement at the 0.1-second setting. The final run exited cleanly. The [test log](../artifacts/zip-settings-render.log) records the results. To reproduce the check from an extracted copy, run this command in the folder containing the executable.

```powershell
.\VerticalDistrict.exe --audio-driver Dummy --log-file settings-playtest.log -- --settings-smoke
```

## What passed

- **Build and regression.** Zero build errors or warnings. All 357 cases passed across construction (35), transport (71), persistence (95), geography (22), simulation (40), finance (18) and management (76). The three scene checks passed in the project and exported Windows game. Godot MCP launched the project and sent pointer input to the live title menu. The captured frame showed the shared Interface & Accessibility page. The MCP run ended after the capture.
- **A–D, N.** The title route left gameplay uninitialized. Pointer and keyboard input exercised both routes and restored focus. Tests checked immediate preview, Cancel, Apply followed by another edit, category reset, write failure, repeated reopening, one music player, cleared test sound, stable gameplay selection and a byte-identical paused tower with 4× selected.
- **E–G.** Standalone desktop trials exercised borderless fullscreen, window resizing, automatic rollback, Escape, Keep, shutdown of the pending screen and fallback from an invalid monitor. A fullscreen run restored the original window and position after 15.13 seconds. The repeatable window-size check took 15.048 seconds at engine time scale 0.05 while paused. The unconfirmed geometry stayed off disk and the pending 30 FPS cap survived rollback. Keep saved the 960 × 540 window and cap. The driver accepted both VSync modes.
- **H–J.** The game ignored key repeats and canceled listening with Esc. The test declined and then accepted a conflict between the floor and lobby tools, checked the runtime map before and after Apply and exercised camera motion through the gameplay controller. A new Godot process verified the accepted 960 × 540 size, 30 FPS limit, alternate pause key, audio gain, large text, contrast, five-hour interval and two autosave slots. Missing files, older keys, malformed data, unavailable monitor, lost binding, backup recovery, invalid fields and a locked destination were exercised in test profiles.
- **K–L.** The normal frame callback produced identical serialized towers over equivalent simulated time at 30, 60, 120, 144 and an uncapped setting with a 97-frame input schedule. This measures simulation isolation. It does not benchmark GPU throughput. File checks covered interval changes, paused and busy guards, disabled and re-enabled autosaving, reduced rotation, previous versions, and unchanged manual and retired slots.
- **M.** Reviewed rendered controls, the warning and confirmation dialog, and the final binding at 960 × 540 with 133% scale. The fixed bar remained reachable. The test also resized to 2560 × 1080 and checked action bounds. Tab moved through the long list and scrolled focus into view. A timed hover displayed the tooltip using the committed preference. The New Game form now keeps both Start Game and Back outside the scroll area.

## Device limits

Only one physical output was available. Switching between actual monitors, physically disconnecting one during a trial, subjective sound balance through speakers, and non-Windows display drivers remain unverified. Audio tests check routing, gains, mute and playback state. The offline sandbox reported its known Windows root certificate store diagnostic. No network connection is needed to play.

## Files in this change

Paths below are relative to the project root. Script names in the table are under `Scripts/`, with Godot-generated UID sidecars where applicable.

| Area | Files |
|---|---|
| Shared screen | `Scenes/Settings.tscn`, `SettingsControls.cs`, `SettingsControls.Layout.cs`, `SettingsControls.Pages.cs`, `Main.Settings.cs` |
| Services | `DistrictSettings.cs`, `DistrictSettings.Storage.cs`, `DistrictDisplay.cs`, `DistrictAudio.cs`, `DistrictHints.cs`, `DistrictInput.cs` |
| Title and gameplay | `TitleScreen.cs`, `TitleScreen.Home.cs`, `TitleScreen.Pages.cs`, `DistrictSetup.cs`, `Main.cs`, `Main.Title.cs`, `Main.Management.cs`, `Main.TextScale.cs`, `Main.Input.cs`, `Main.Dashboard.cs`, `Main.BuildSidebar.cs` |
| Camera and hints | `TowerCanvas.cs`, `TowerCanvas.Input.cs`, `TowerCanvas.Construction.cs`, `TowerCanvas.Floors.cs`, `Main.PropertyPanel.cs`, `Main.Ownership.cs`, `Main.ElevatorControls.cs`, `TransportPanel.cs`. The placement message in `src/VerticalDistrict.Core/Simulation/GameSession.Commands.cs` no longer assumes the lobby shortcut is L. |
| Verification | `TitleTests.cs`, `SettingsStorageTests.cs`, `Main.SettingsTests.cs`, `Main.SettingsInputTests.cs`, `Main.SettingsScheduleTests.cs` |
| Build and release | `export_presets.cfg`, `tools/verify.ps1`, `tools/test-settings.ps1`, `tools/export-windows.ps1` |
| Guides | `README.md`, `docs/FEATURES.md`, `docs/PROJECT_STATUS.md`, `docs/EXPORT.md`, `docs/TITLE_SCREEN.md`, `docs/SETTINGS.md`, `docs/SETTINGS_VERIFICATION.md`, `docs/settings-display.png`, `docs/settings-audio.png`, `docs/settings-confirm.png` |
