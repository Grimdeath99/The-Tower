using Godot;

namespace VerticalDistrict.Game;

public partial class Main
{
    private int _resumeSpeed = 1;

    private string BoundKey(string action) => DistrictInput.Label(DistrictInput.Get(Preferences.Bindings, action, 0));

    private void RefreshBindingHints()
    {
        _prestigeKey = BoundKey("prestige");
        _liftPickerButton.Text = $"Bank options  ·  {BoundKey("elevators")}";
        DistrictHints.Set(_prestigeHud, $"Rankings · {_prestigeKey} · See all seven ranks, your progress and the next permit.");
        string BuildHint(string name, string action)
        {
            var key = BoundKey(action);
            return key.Length <= 4 ? $"{name}   ·   Drag   [{key}]" : $"{name}   [{key}]";
        }
        _toolButtons["floor"].Text = BuildHint("Floor", "floor");
        _lobbyTool.Text = BuildHint("Lobby", "lobby");
        DistrictHints.Set(_toolButtons["select"], $"{BoundKey("inspect")} · Inspect a room or slab.");
        DistrictHints.Set(_toolButtons["demolish"], $"{BoundKey("demolish")} · Remove an elevator, stair, escalator or room. Shift-click for the room behind transport.");
        foreach (var (speed, button) in _speedControls)
        {
            DistrictHints.Set(button, speed == 0 ? $"Pause · {BoundKey("pause")}"
                : $"{speed}× speed · {BoundKey($"speed_{speed}")} outside the lobby tool");
        }
    }

    private bool RunGameplayKey(InputEventKey key)
    {
        bool modified = key.CtrlPressed || key.MetaPressed || key.AltPressed;
        // Escape and F11 are fixed fallback controls outside of the rebindable gameplay map.
        if (!modified && key.Keycode == Key.Escape)
        {
            if (ActiveTool != "select") SetTool("select");
            else if (CardCatalogueOpen) ShowSidebarHome(false);
            else OpenPauseMenu();
            return true;
        }
        if (!modified && key.Keycode == Key.F11) { ToggleFullscreen(); return true; }
        var action = DistrictInput.Match(key, IsLobbyTool || ActiveTool == "sky-lobby");
        if (ActiveTool == "sky-lobby" && action is "lobby_1" or "lobby_2" or "lobby_3")
        {
            SkyHeight = action[^1] - '0';
            SetTool("sky-lobby");
            return true;
        }
        switch (action)
        {
            case "floor": SetTool("floor"); break;
            case "lobby": SetTool("room", "lobby"); break;
            case "lobby_1": ChooseLobbyHeight(1); break;
            case "lobby_2": ChooseLobbyHeight(2); break;
            case "lobby_3": ChooseLobbyHeight(3); break;
            case "cancel" when CardCatalogueOpen && ActiveTool == "select": ShowSidebarHome(false); break;
            case "inspect": case "cancel": SetTool("select"); break;
            case "demolish": SetTool("demolish"); break;
            case "reset_view": Canvas.ResetView(); break;
            case "zoom_in": Canvas.ZoomStep(1); break;
            case "zoom_out": Canvas.ZoomStep(-1); break;
            case "floor_up": Canvas.Pan(new Vector2(0, 64 * Canvas.Zoom)); break;
            case "floor_down": Canvas.Pan(new Vector2(0, -64 * Canvas.Zoom)); break;
            case "menu": OpenPauseMenu(); break;
            case "prestige": OpenPrestige(); break;
            case "elevators": OpenLiftPicker(); break;
            case "tower_activity": OpenTowerActivity(); break;
            case "lift_management": OpenLiftManagement(); break;
            case "performance": OpenSettings(SettingsOrigin.Gameplay, performance: true); break;
            case "pause":
                if (_runner.Speed != 0) SwitchSpeed(0);
                else SwitchSpeed(_resumeSpeed);
                break;
            case "speed_1": SwitchSpeed(1); break;
            case "speed_2": SwitchSpeed(2); break;
            case "speed_4": SwitchSpeed(4); break;
            case "hotel":
                FocusBuildEntry("Hotel", "hotel-room");
                break;
            case "dining":
                SetTool("select");
                ShowBuildCategory(DiningCategory);
                break;
            case "rooms": case "residential": case "transport": case "utilities": case "leisure": case "services": case "decor":
                SetTool("select");
                ShowBuildCategory(SidebarCategories.First(c => c.Name.Equals(action, StringComparison.OrdinalIgnoreCase)).Name);
                break;
            default: return RunSaveShortcut(action);
        }
        return true;
    }

    private bool RunSaveShortcut(string? action)
    {
        switch (action)
        {
            case "save": OpenSaveGame(); break;
            case "load": OpenLoadGame(); break;
            case "quick_save": QuickSave(); break;
            default: return false;
        }
        return true;
    }
}
