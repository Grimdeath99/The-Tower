# Vertical District settings

On the title screen, choose **Settings**. In a tower, click the top-right gear or press **P** to open the pause menu, then choose **Settings**. Both routes use the same preferences. Opening Settings from the title leaves your tower unloaded. If you entered through the pause menu, closing Settings returns there. The clock stays paused until you choose **Resume**, which restores your previous speed, including a manual pause.

[Interface settings](interface-controls.png) · [Pause menu](pause-menu.png) · [Display settings](settings-display.png) · [Audio preview](settings-audio.png) · [Display confirmation at 960 × 540](settings-confirm.png)

## Editing and saving

Use **Up/Down** on the category list to switch pages. Press **Right** to enter a page, **Tab** or **Shift+Tab** to move focus and **Enter** to activate a control. Use **Left/Right** to adjust a focused slider. Long pages scroll with focus.

- Switch categories without losing edits. **Unapplied changes** means at least one value differs from your last successful Apply. Audio, title motion and background options preview immediately. Check the text sample before changing the interface size.
- **Apply** saves pending categories together. When you enter Settings normally, it stays open and Apply is disabled until something changes. If you opened Interface directly with **F6**, Apply returns to your previous screen. If a change fails, read the message and correct or retry the draft. A size preview stays available for retry until you cancel.
- **Reset Category** puts just the selected category's defaults into the draft. Use **Apply** to keep them.
- **Cancel** closes Settings, restores previews and discards edits made since the last successful Apply. **Esc** first cancels key capture, dismisses a conflict or reverts a display trial. Press it again to leave Settings. Focus returns to the original Settings button.

## Display

The default is **Windowed**, with automatic size and display selection. Run the game in its own desktop window on Windows, Linux or macOS to change window settings. The editor's embedded game and headless runs lack these controls.

| Choice | How it works |
|---|---|
| Display | Automatic uses the current screen, with the primary screen as a fallback. Choose a specific display when multiple outputs are available. |
| Window size | Automatic uses the 1672 × 940 project size as its fitting target. Presets from 960 × 540 to 3440 × 1440 appear only if they fit the usable area with space for window borders. |
| Borderless Fullscreen | Covers the selected desktop at its current resolution. The previous window size and position are remembered within the session when possible. The saved window preset survives a restart. See [Godot 4.7 window modes](https://docs.godotengine.org/en/4.7/classes/class_window.html#enum-window-mode). |
| VSync | On by default. Godot 4.7 documents only enabled VSync as supported on the project's GL Compatibility renderer. The game offers a switch only when the running display driver reports both off and on correctly during startup. The driver or compositor can still enforce synchronization. See [DisplayServer](https://docs.godotengine.org/en/4.7/classes/class_displayserver.html#class-displayserver-method-window-set-vsync-mode). |
| Frame rate limit | Unlimited by default, or 30, 60, 120 or 144 FPS. Unlimited removes the game cap. VSync, refresh rate and hardware can still limit actual FPS. [Engine.MaxFps](https://docs.godotengine.org/en/4.7/classes/class_engine.html#class-engine-property-max-fps) controls rendering independently of tower speed. |

**If the display becomes unreadable, wait 15 seconds.** Changing display, mode or window size requires **Keep** to finish applying the draft. **F11** opens the same confirmation from gameplay or the title menu. **Revert**, Esc or timeout restores the old window and resets only the display, mode and size edits. Other edits remain available. Closing the scene also rolls back a pending trial.

The 15-second default is set by `DistrictDisplay`'s `confirmationSeconds` argument. The timer uses [Godot's monotonic clock](https://docs.godotengine.org/en/4.7/classes/class_time.html#class-time-method-get-ticks-msec) and checks the deadline again when focus or processing returns. Pausing, changing speed and reducing FPS leave the deadline unchanged.

## Audio

Each slider runs from **0% to 100%**. **Master** starts at 100% and affects every channel. **Music** starts at 40% for the title theme, which ends when a tower opens. **Sound effects** starts at 30% for construction, transport placement, saves and alerts. **Interface** starts at 30% for menu cues. The game has no separate ambience track or in-tower soundtrack.

Choose **Play sound** to hear a short construction cue through Effects and Master. The game sets [AudioServer linear gain](https://docs.godotengine.org/en/4.7/classes/class_audioserver.html#class-audioserver-method-set-bus-volume-linear) to percentage divided by 100. For example, Master at 50% and Effects at 30% give the cue a combined gain of 0.15. Zero mutes the bus. Saved levels load before playback begins.

## Controls & Camera

Select a primary or secondary binding, release the opening key or mouse button and press a key. Save game, Load game, Quick save and Search saves also accept **Ctrl** combinations. Use **Cmd** on macOS. The conflict dialog names any displaced actions and shows their new keys. Choose **Replace** to accept the change or **Cancel** to leave them unchanged. **Apply** updates the gameplay actions in [Godot's InputMap](https://docs.godotengine.org/en/4.7/classes/class_inputmap.html). Esc, Tab, Enter, F6, F11 and the menu scale shortcuts are reserved. Mouse gestures stay fixed.

| Action | Default |
|---|---|
| Pause or resume / open pause menu | Space / P |
| 1×, 2×, 4× speed | 1, 2, 3 outside the lobby tool |
| Lobby height of 1, 2, 3 floors | 1, 2, 3 while building a lobby |
| Pan / center / one floor up or down | Arrow keys or WASD / Home / Page Up or Page Down |
| Zoom in or out | + (also =) or −, keypad + or −, or mouse wheel |
| Inspect / cancel construction | V / Backspace. Right-click or Esc also returns to inspection. |
| Floor / Lobby / Demolish | F / L / X |
| Rooms / [Restaurants & Cafés](DINING.md) / Residential / Hotel | R / N / H / J |
| Transport / Utilities / Leisure / Services / [Decor](DECOR.md) | T / U / B / G / O |
| Save game / Load game | Ctrl+S / Ctrl+O |
| Quick save / Search saves | F5 / Ctrl+F |
| Interface | F6 |
| Larger menus / smaller menus / Auto | Ctrl + plus / Ctrl + minus / Ctrl + 0 |

Keyboard pan and edge scrolling each start at **460** camera pixels per second, adjustable from **100 to 1200**. Edge scrolling starts **off**. Enable it to reveal **Edge speed**, then hover within 14 canvas pixels of the visible tower view's edge. The sidebars themselves do not scroll the camera. Middle-button drag and zoom sensitivity each start at **100%** and range from **25% to 300%**. Zoom sensitivity affects the wheel and keys. Home still resets the view.

## Interface

Press **F6** to open this page directly. [See the size controls and shortcuts](INTERFACE.md). The Sky Lobby sample previews your text size. Auto and the fitted percentage use the space available to the game.

| Setting | Default and range | Where to check |
|---|---|---|
| Menu scale | Auto, or 75%–250% | Turn Auto off to adjust the whole interface. The camera stays in place. |
| Text size | 100%–150% in 10% steps | Increase the type without changing your menu preference. |
| Tooltip delay | 0.5 seconds, range 0.1–2 | After Apply, hold the pointer still over the delay slider or speed picker. |
| Reduced motion | Off | Stops title motion, background motion and parallax, and skips menu transitions. Daylight still follows the clock. Elevators and people keep their simulation timing. |
| Enhanced contrast | Off | Look for brighter type, stronger outlines and changed focus styles on supported menu and gameplay controls. |

The interface is in English. A language selector requires additional complete translations.

## Backgrounds

Open this page in a tower to preview the current location. **Cancel** restores the applied view. **Reset Category** restores High and all three switches in the draft. Reduced motion is a separate preference under **Interface**.

| Option | Default | Effect |
|---|---|---|
| Background quality | High | Medium reduces traffic, reflections, heat and storm detail. Low keeps one cloud layer, static foliage, fewer vehicles and simpler water. |
| Ambient animation | On | Controls clouds, ripples, vegetation, sign pulses, rain streaks, birds and traffic. Changing light and sky colours still show the time of day. |
| Background parallax | On | Controls the difference in movement between distant layers as you move the camera. The street stays at ground level. |
| Decorative weather | On | Allows local cloud cover, overcast skies, rain and mist. Off keeps a consistent sky condition throughout the day. |

See the [location gallery and background guide](BACKGROUNDS.md) for examples. Preferences apply across towers and do not change simulation rules.

## Saving & General

Autosave starts **on**, every **5 real minutes of active play** (range **1–60**) with **3 rotating copies per tower** (range **1–10**). Running the simulation at 4× still counts one real minute for each minute you play. Pausing, opening a modal menu or loading a tower stops the timer.

Applying a new interval schedules future saves without writing a tower immediately. Reducing the copy count limits which slots the game reuses. Older copies can remain visible. Manual saves, quick saves and other towers keep their own files. Loading a tower leaves your settings intact.

## Files and recovery

Menu and text preferences live in `user://vd_interface.cfg`. The other settings live in `user://settings.cfg`. Both are separate from `user://vd_saves/`. On a standard Windows installation, open `%APPDATA%\Godot\app_userdata\Vertical District\`. See [Godot's user data locations](https://docs.godotengine.org/en/4.7/tutorials/io/data_paths.html#accessing-persistent-user-data-user).

- **Format.** Version 3 uses a UTF-8 [ConfigFile](https://docs.godotengine.org/en/4.7/classes/class_configfile.html) with `schema=3` under `[meta]`. Sections cover `display`, `audio`, `camera`, `controls`, `ui`, `background` and `save`. Monitor −1 means automatic, width and height 0 mean automatic size, and FPS 0 means unlimited. Bindings store overrides only.
- **Upgrade.** Unversioned files count as version 1. The old effects level also initializes Interface, and a version 1 interval of zero keeps autosaving off. The old three-hour default becomes five minutes. Other valid custom intervals keep their duration at normal speed, where one game hour took one real minute. The next successful Apply writes `minutes` under `[save]` and keeps unrelated supported scalar entries.
- **Repair.** Invalid fields fall back individually. Unknown shortcuts are dropped and missing bindings repaired. A missing monitor or unusable window size selects a safe window. For malformed files, unknown versions or files over 256 KiB, the loader tries `settings.cfg.bak`, then defaults. Open Settings to review any recovery warning.
- **Write protection.** The game flushes a temporary file before replacing the primary. It keeps the previous valid version in `settings.cfg.bak` and can move a damaged or changed primary to `settings.cfg.invalid` without overwriting a good backup. A failed write leaves the draft available. Check free space and write access before retrying.

To start with defaults manually, exit the game and move **both** `settings.cfg` and `settings.cfg.bak` to a safe folder if present. Leave the saves directory in place. To restore an earlier configuration, close the game and copy the desired backup back as `settings.cfg`.

## Manual verification

Use a disposable player profile and a throwaway tower for these checks, especially file recovery and save rotation. Run display checks in a standalone graphical window. Record unavailable hardware cases separately. Headless checks cannot establish visual quality, physical output switching or audible playback.

| Check | Steps and expected result |
|---|---|
| A · Entry and focus | Open Settings from the title and cancel. At 4×, click the top-right gear, choose Settings and cancel. Repeat using P. Focus returns to Settings in each menu. The tower clock stays fixed until Resume, then runs at 4×. |
| B · Preview | Change Music, play the test cue, mute Master and test again. Cancel restores the previous levels and stops the cue. |
| C · Apply then cancel | Apply 50% Master, change to 20%, cancel and reopen. Master reads 50%. |
| D · Reset | Reset Audio after C. Check that Master previews 100%, then cancel and reopen to find 50%. Repeat with a custom key. |
| E · Display timeout | While paused, edit audio and switch mode. Apply, switch away for over 15 seconds and return. The old window returns, audio stays in the draft and the clock is unchanged. Repeat with Esc and Revert. |
| F · Keep | Choose a fitting size and Keep. Restart to confirm it. Repeat with borderless mode and, if available, a second physical display. Return to Windowed and check position and size. |
| G · Missing monitor | With the game closed, set `monitor=99999` and `fullscreen=true` under `[display]` in a test profile. Launch and check for a visible window, a warning and preserved audio. |
| H · Rebind | Hold Enter to begin listening, release it and press Esc. Repeat and assign L to Build floor. Cancel the conflict once, then Replace and Apply. Check both tools and the separate lobby-height and speed contexts. Test the camera below. |
| I · Restart | Apply a nondefault binding, muted Music and a larger text size. Restart, check startup audio, then load an older tower. All three choices should persist. |
| J · File recovery | Try a fresh profile, a version 1 file with `[save]` and `hours=0`, then a malformed file with and without a backup. Expect defaults, disabled autosave, backup recovery and defaults respectively. In a separate empty test profile, create a directory named `settings.cfg` to force a failed write. Apply must report an error and retain the draft. |
| K · Frame limit | Load the same tower twice. Use 30 and 120 FPS with identical speed and no player actions. Compare money, occupancy and schedules at the same simulation tick. |
| L · Autosave | Create a manual save. Apply one minute and two copies. Play for three minutes, switching between 1× and 4×. Pause, then disable autosave. Check for one write per active minute, two rotating copies, no writes while stopped or disabled and an unchanged manual save. |
| M · Layout | At 960 × 540 and the largest UI size, use Tab, Shift+Tab, arrows and Enter to reach the last binding, action bar and display confirmation. Repeat at ultrawide aspect. Check focus, scrolling, contrast and tooltip delay. |
| N · Repeat | Open, preview and cancel ten times from both routes. Confirm one title track, no lingering cue, no duplicate responses to one key and no tower input through the panel. |

**Camera check for H.** Center with Home. Hold a pan key for one second, middle-drag a fixed distance and scroll one wheel notch. Double each setting, Apply and repeat from Home. Pan and drag should travel twice as far. One zoom-in step should change from 1.10× to 1.21× away from the zoom limits. Enable edge scrolling and compare two speeds at the inner edge of the sidebar. Move onto the sidebar itself to verify scrolling stops.
