# Interface size

Choose **Settings → Interface** from the title screen. In a tower, use the gear in the upper right, then **Settings → Interface**. **F6** takes you straight to the same controls. The tower waits while you make changes.

![Settings open on Interface, with Auto, Menu scale and Text size](interface-controls.png)

## Choose a comfortable size

1. Leave **Auto** on to follow the game window. Turn it off to start from the percentage shown.
2. Adjust **Menu scale** to resize panels, buttons, icons and text together. The stops are 75%, 90%, 100%, 110%, 125%, 150%, 175%, 200%, 225% and 250%.
3. Use **Text size** for larger lettering within the same menu preference. It runs from 100% to 150% in steps of ten. Check the **Sky Lobby** sample. Dragging a slider updates its number immediately. The page adjusts when you release it.
4. Choose **Apply** to keep your changes or **Cancel** to restore the previous settings. Resetting the Interface category previews Auto and 100% text. Apply to keep the defaults.

**Fitted** means the window needs a smaller scale to keep the controls reachable. Your requested percentage is still saved. The game checks again when the window changes size. For example, 200% at 100% text fits at 150% in a logical 1280 × 720 area. Godot already stretches the game to fill the display, so a larger physical screen can still show Auto at 100%.

## Keyboard

| Keys | Action |
|---|---|
| F6 | Open Interface. Press again to cancel the preview. |
| Tab / Shift + Tab | Move forward or backward through enabled controls. |
| Left / Right | Move the focused slider by one step. |
| Page Up / Page Down | Scroll through the options. |
| Ctrl + Enter | Apply changes. |
| Esc | Cancel. A confirmation or key capture closes first. |
| Ctrl + plus / Ctrl + minus | During play, immediately save the next larger or smaller menu scale. The equals key and keypad also work. |
| Ctrl + 0 | During play, restore Auto and keep your text size. |

On macOS use Cmd in place of Ctrl. Finish typing in a search, name or rent field before using gameplay shortcuts. If you have pending CPU changes, apply them before switching to Interface.

## Small windows

![Compact tower view with large text, Stats, the view picker and a scrollable office inspector](interface-small.png)

Use **Stats** for extra tower figures when space runs short. The bottom view picker holds the overlays. In **Manage**, open a row for details and use **List** to return to the same directory. Scroll through stacked charts in **Analytics**. Changing interface size keeps the tower camera, construction grid and simulation speed.

## Where the game saves the choice

The local profile uses `user://vd_interface.cfg`. Its `[interface]` section stores only the requested `menu` percentage (0 for Auto) and `text` percentage. They follow you between towers and launches. Invalid values fall back to Auto or 100% text. If saving fails, check that the profile folder is writable and try **Apply** again, or choose **Cancel**. Tower saves and CPU preferences stay separate.

[All settings](SETTINGS.md) · [Player guide](FEATURES.md)
