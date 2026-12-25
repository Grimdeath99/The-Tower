using Godot;

namespace VerticalDistrict.Game;

/// <summary>Stable IDs are used in settings.cfg and the game-specific InputMap namespace.
/// Godot's ui_* actions and the Escape fallback are never rebound.</summary>
internal static class DistrictInput
{
    // Keep an OS-independent shortcut in settings. InputMap translates it to
    // Command on macOS and Control on Windows/Linux when the map is installed.
    internal const Key Command = (Key)KeyModifierMask.MaskCmdOrCtrl;
    internal static string CommandLabel => OS.HasFeature("macos") ? "Cmd" : "Ctrl";
    internal static bool SupportsCommand(string id) => id is "save" or "load" or "quick_save" or "save_search";

    internal enum Scope { Always, OutsideLobby, Lobby }
    internal sealed record Binding(string Id, string Label, Key Primary, Key Secondary = Key.None,
        Scope Context = Scope.Always)
    {
        public string Name { get; } = "vd_" + Id;
        internal bool Overlaps(Binding other) =>
            Context == Scope.Always || other.Context == Scope.Always || other.Context == Context;
    }

    internal static readonly Binding[] Actions =
    [
        new("pause", "Pause or resume", Key.Space),
        new("menu", "Open pause menu", Key.P),
        new("prestige", "Rankings", Key.F7),
        new("performance", "CPU & performance", Key.F8),
        new("speed_1", "Normal speed", Key.Key1, Context: Scope.OutsideLobby),
        new("speed_2", "Double speed", Key.Key2, Context: Scope.OutsideLobby),
        new("speed_4", "Four times speed", Key.Key3, Context: Scope.OutsideLobby),
        new("move_left", "Pan left", Key.Left, Key.A),
        new("move_right", "Pan right", Key.Right, Key.D),
        new("move_up", "Pan up", Key.Up, Key.W),
        new("move_down", "Pan down", Key.Down, Key.S),
        new("zoom_in", "Zoom in", Key.Plus, Key.KpAdd),
        new("zoom_out", "Zoom out", Key.Minus, Key.KpSubtract),
        new("reset_view", "Center camera", Key.Home),
        new("floor_up", "View floor above", Key.Pageup),
        new("floor_down", "View floor below", Key.Pagedown),
        new("inspect", "Inspect", Key.V),
        new("cancel", "Cancel construction", Key.Backspace),
        new("floor", "Build floor", Key.F),
        new("lobby", "Build lobby", Key.L),
        new("lobby_1", "Lobby · 1 floor", Key.Key1, Context: Scope.Lobby),
        new("lobby_2", "Lobby · 2 floors", Key.Key2, Context: Scope.Lobby),
        new("lobby_3", "Lobby · 3 floors", Key.Key3, Context: Scope.Lobby),
        new("demolish", "Demolish", Key.X),
        new("rooms", "Open Rooms", Key.R),
        new("dining", "Open Restaurants & Cafés", Key.N),
        new("residential", "Open Residential", Key.H),
        new("hotel", "Open Hotel", Key.J),
        new("transport", "Open Transport", Key.T),
        new("elevators", "Choose elevator bank", Key.F9),
        new("tower_activity", "Tower Activity", Key.F4),
        new("lift_management", "Elevator Management", Key.F10),
        new("utilities", "Open Utilities", Key.U),
        new("leisure", "Open Leisure", Key.B),
        new("services", "Open Services", Key.G),
        new("decor", "Open Decor", Key.O),
        new("save", "Save game", Command | Key.S),
        new("load", "Load game", Command | Key.O),
        new("quick_save", "Quick save", Key.F5),
        new("save_search", "Search saves", Command | Key.F)
    ];

    private static readonly Dictionary<string, Binding> ById = Actions.ToDictionary(a => a.Id);

    // '=' and '+' are alternative layouts for the same key on many keyboards.
    private static Key Canonical(Key key) => (key & ~Command) == Key.Equal ? (key & Command) | Key.Plus : key;
    internal static bool IsSizingKey(Key key) => key == Key.F6 || ((key & Command) != 0 &&
        (key & ~Command) is Key.Equal or Key.Plus or Key.Minus or Key.KpAdd or Key.KpSubtract or Key.Key0 or Key.Kp0);
    internal static bool Supported(Key key) => !IsSizingKey(key) && (key & ~Command) is >= Key.A and <= Key.Z or >= Key.Key0 and <= Key.Key9
        or >= Key.F1 and <= Key.F10 or Key.F12 or >= Key.KpMultiply and <= Key.Kp9
        or >= Key.Home and <= Key.Pagedown or Key.Space or Key.Backspace or Key.Insert or Key.Delete
        or Key.Plus or Key.Equal or Key.Minus or Key.Comma or Key.Period or Key.Slash or Key.Semicolon
        or Key.Apostrophe or Key.Bracketleft or Key.Bracketright or Key.Backslash;

    private static bool Supported(string id, Key key) =>
        Supported(key) && ((key & Command) == 0 || SupportsCommand(id));

    internal static string Label(Key key) => key switch
    {
        _ when (key & Command) != 0 => CommandLabel + "+" + Label(key & ~Command),
        Key.None => "—", Key.Equal or Key.Plus => "+", Key.Minus => "−",
        Key.Pageup => "PgUp", Key.Pagedown => "PgDn", Key.Backspace => "Backspace",
        Key.KpAdd => "Num +", Key.KpSubtract => "Num −", Key.KpMultiply => "Num *",
        Key.KpDivide => "Num /", Key.KpPeriod => "Num .",
        >= Key.Kp0 and <= Key.Kp9 => "Num " + ((int)key - (int)Key.Kp0),
        _ => OS.GetKeycodeString(key)
    };

    // Serialize only overrides, in declaration order. New releases can add actions without
    // invalidating a player's controls. An earlier explicit choice wins over a new default.
    private static Dictionary<string, Key[]> Read(string? saved)
    {
        if (string.IsNullOrEmpty(saved))
            return Actions.ToDictionary(a => a.Id, a => new[] { a.Primary, a.Secondary });
        var map = Actions.ToDictionary(a => a.Id, _ => new Key[2]);
        var known = new HashSet<string>();
        if (saved is { Length: > 0 and <= 8192 })
        {
            foreach (var row in saved.Split(';'))
            {
                var parts = row.Split('=');
                if (parts.Length != 2 || !ById.TryGetValue(parts[0], out var action)) continue;
                var values = parts[1].Split(',');
                if (values.Length != 2 || !known.Add(action.Id)) continue;
                for (int i = 0; i < values.Length; i++)
                    if (TryReadKey(values[i], out var key) && Supported(action.Id, key) && Free(map, action, Canonical(key)))
                        map[action.Id][i] = Canonical(key);
            }
        }
        foreach (var action in Actions)
        {
            if (known.Contains(action.Id)) continue;
            if (Free(map, action, action.Primary)) map[action.Id][0] = action.Primary;
            if (action.Secondary != Key.None && Free(map, action, action.Secondary))
                map[action.Id][1] = action.Secondary;
        }
        Repair(map);
        return map;
    }

    private static bool Free(Dictionary<string, Key[]> map, Binding action, Key key)
    {
        foreach (var other in Actions)
            if (action.Overlaps(other) && map[other.Id].Contains(key)) return false;
        return true;
    }

    // A replacement across overlapping contexts can displace two actions (e.g. speed and
    // lobby height). Prefer their alternate, then default, then the first unused key.
    private static void Repair(Dictionary<string, Key[]> map)
    {
        foreach (var action in Actions)
        {
            var slots = map[action.Id];
            if (slots[0] != Key.None) continue;
            if (slots[1] != Key.None) { slots[0] = slots[1]; slots[1] = Key.None; continue; }
            if (Free(map, action, action.Primary)) slots[0] = action.Primary;
            else if (action.Secondary != Key.None && Free(map, action, action.Secondary)) slots[0] = action.Secondary;
            else slots[0] = Enum.GetValues<Key>().First(k => Supported(k) && Canonical(k) == k && Free(map, action, k));
        }
    }

    private const string CommandPrefix = "CmdOrCtrl+";
    private static bool TryReadKey(string saved, out Key key)
    {
        var modified = saved.StartsWith(CommandPrefix, StringComparison.Ordinal);
        if (!Enum.TryParse(modified ? saved[CommandPrefix.Length..] : saved, out key) || !Supported(key)) return false;
        if (modified) key |= Command;
        return true;
    }

    private static string WriteKey(Key key) =>
        (key & Command) == 0 ? key.ToString() : CommandPrefix + (key & ~Command);

    private static string Write(Dictionary<string, Key[]> map) => string.Join(";", Actions
        .Where(a => map[a.Id][0] != a.Primary || map[a.Id][1] != a.Secondary)
        .Select(a => $"{a.Id}={WriteKey(map[a.Id][0])},{WriteKey(map[a.Id][1])}"));

    internal static string Normalize(string saved) => Write(Read(saved));
    internal static Key Get(string bindings, string id, int slot) => Read(bindings)[id][slot];

    internal static string? Conflict(string bindings, string id, int slot, Key key)
    {
        var map = Read(bindings);
        var names = Actions.Where(a => a.Id != id && a.Overlaps(ById[id]) && map[a.Id].Contains(Canonical(key)))
            .Select(a => a.Label).ToArray();
        return names.Length == 0 ? null : string.Join(" / ", names);
    }

    internal static string Assign(string bindings, string id, int slot, Key key)
    {
        var map = Read(bindings);
        if (!Supported(id, key) || !ById.TryGetValue(id, out var action) || slot is not (0 or 1))
            return Write(map);
        key = Canonical(key);
        var slots = map[id];
        var prior = slots[slot];
        if (prior == key) return Write(map);
        if (slots[1 - slot] == key) slots[1 - slot] = prior;
        slots[slot] = key;
        foreach (var other in Actions)
        {
            if (other.Id == id || !action.Overlaps(other)) continue;
            var displaced = Array.IndexOf(map[other.Id], key);
            if (displaced < 0) continue;
            map[other.Id][displaced] = Supported(other.Id, prior) && Free(map, other, prior) ? prior : Key.None;
        }
        Repair(map);
        return Write(map);
    }

    internal static string Replacement(string bindings, string id, int slot, Key key)
    {
        var before = Read(bindings);
        var after = Read(Assign(bindings, id, slot, key));
        return string.Join(" ", Actions.Where(a => a.Id != id && !before[a.Id].SequenceEqual(after[a.Id]))
            .Select(a => $"{a.Label} will use {string.Join(" or ", after[a.Id].Where(k => k != Key.None).Select(Label))}."));
    }

    internal static void Apply(string bindings)
    {
        var map = Read(bindings);
        foreach (var action in Actions)
        {
            if (InputMap.HasAction(action.Name))
            {
                Input.ActionRelease(action.Name);
                InputMap.ActionEraseEvents(action.Name);
            }
            else InputMap.AddAction(action.Name);
            foreach (var key in map[action.Id])
            {
                if (key == Key.None) continue;
                var code = key & ~Command;
                void AddKey(Key value) => InputMap.ActionAddEvent(action.Name, new InputEventKey
                {
                    Keycode = value, CommandOrControlAutoremap = (key & Command) != 0
                });
                AddKey(code);
                if (code == Key.Plus) AddKey(Key.Equal);
            }
        }
    }

    internal static bool Cancel(InputEvent input) =>
        input is InputEventKey { Pressed: true, Echo: false, CtrlPressed: false, AltPressed: false, MetaPressed: false } key
        && (key.Keycode == Key.Escape || key.IsActionPressed(ById["cancel"].Name));

    internal static string? Match(InputEventKey key, bool lobby)
    {
        if (!key.Pressed || key.Echo || key.AltPressed) return null;
        // A modified S, O or F must never trigger pan, Decor or floor construction.
        // Preserve Shift on the existing gameplay map (e.g. Shift+= for zoom).
        var modified = key.CtrlPressed || key.MetaPressed;
        foreach (var item in Actions)
        {
            if (item.Context == Scope.Lobby && !lobby || item.Context == Scope.OutsideLobby && lobby) continue;
            if (key.IsActionPressed(item.Name, exactMatch: modified || SupportsCommand(item.Id))) return item.Id;
        }
        return null;
    }
}
