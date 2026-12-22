using Godot;

namespace VerticalDistrict.Game;

public partial class Main
{
    // Called only by the isolated settings smoke, after entering the actual tower.
    private async Task VerifyMappedInputs()
    {
        static void Check(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException("Input preferences: " + detail);
        }
        void Press(Key key)
        {
            foreach (bool down in new[] { true, false })
                GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down }, true);
        }
        var original = _preferences;
        int speed = _runner.Speed, resume = _resumeSpeed, height = LobbyHeight;
        Check(!BlocksWorldInput, "expected unobstructed gameplay");
        var tower = Session.Serialize();
        try
        {
            _runner.SetSpeed(0);
            _preferences = DistrictSettings.Load(null);
            static string? Match(Key key, bool command = false, bool shift = false)
            {
                using var ev = new InputEventKey { Keycode = key, Pressed = true, ShiftPressed = shift,
                    CommandOrControlAutoremap = command };
                return DistrictInput.Match(ev, false);
            }
            DistrictInput.Apply("");
            Check(Match(Key.S, true) == "save" && Match(Key.O, true) == "load" &&
                Match(Key.F, true) == "save_search" && Match(Key.F5) == "quick_save", "default save shortcuts");
            Check(Match(Key.S) == "move_down" && Match(Key.O) == "decor" && Match(Key.F) == "floor" &&
                Match(Key.S, true, true) == null && Match(Key.F5, true) == null, "modifier isolation");
            var rebound = DistrictInput.Assign("", "save", 0, DistrictInput.Command | Key.O);
            Check(DistrictInput.Normalize(rebound) == rebound && DistrictInput.Get(rebound, "load", 0) ==
                (DistrictInput.Command | Key.S), "modifier swap failed");
            DistrictInput.Apply(rebound);
            Check(Match(Key.O, true) == "save" && Match(Key.S, true) == "load" && Match(Key.O) == "decor",
                "rebound modified save shortcut");
            var custom = DistrictInput.Assign("", "floor", 0, Key.Q);
            Check(DistrictInput.Conflict(custom, "lobby", 0, Key.Q) == "Build floor", "conflict label");
            custom = DistrictInput.Assign(custom, "lobby", 0, Key.Q);
            Check(DistrictInput.Get(custom, "floor", 0) == Key.L, "conflict did not transfer the previous key");
            Check(DistrictInput.Conflict(custom, "speed_1", 0, Key.Key1) == null, "mutually exclusive lobby/speed collision");
            Check(!DistrictInput.Supported(Key.Escape) && !DistrictInput.Supported(Key.Enter)
                && !DistrictInput.Supported(Key.Tab) && !DistrictInput.Supported(Key.F11), "fallback navigation was bound");
            custom = DistrictInput.Assign(custom, "pause", 1, Key.M);
            custom = DistrictInput.Assign(custom, "zoom_in", 0, Key.J);
            custom = DistrictInput.Assign(custom, "move_right", 1, Key.K);
            Check(DistrictInput.Normalize(custom + ";old_action=Z,None") == custom, "outdated action broke valid bindings");
            var repaired = DistrictInput.Assign(custom, "pause", 0, Key.Key1);
            Check(DistrictInput.Normalize(repaired) == repaired, "two-context replacement unstable");
            foreach (var action in DistrictInput.Actions)
            {
                var key = DistrictInput.Get(repaired, action.Id, 0);
                Check(key != Key.None && DistrictInput.Conflict(repaired, action.Id, 0, key) == null, "lost " + action.Id);
            }

            var prefs = _preferences.Current with { Bindings = custom, PanSpeed = 700, DragSensitivity = 2,
                ZoomSensitivity = 2, EdgeScroll = true, EdgeSpeed = 300 };
            Check(_preferences.TryCommit(prefs, out var error), error);
            DistrictInput.Apply(custom);
            DistrictInput.Apply(custom);
            RefreshBindingHints();
            Check(InputMap.ActionGetEvents("vd_move_right").OfType<InputEventKey>().Select(e => e.Keycode)
                .SequenceEqual(new[] { Key.Right, Key.K }), "duplicate actions or missing secondary after two applies");
            SetTool("select");
            Press(Key.F);
            Check(ActiveTool == "select", "old floor shortcut still active");
            Press(Key.L);
            Check(ActiveTool == "floor" && _toolButtons["floor"].Text.Contains("[L]"), "rebound floor and hint");
            Press(Key.Q); Press(Key.Key3);
            Check(IsLobbyTool && LobbyHeight == 3 && _runner.Speed == 0, "lobby key also changed simulation speed");
            Press(Key.Backspace); Press(Key.Key3);
            Check(ActiveTool == "select" && _runner.Speed == 4, "cancel or alternate speed context");
            Press(Key.M); Check(_runner.Speed == 0, "secondary pause key");
            Press(Key.M); Check(_runner.Speed == 4, "previous speed was not restored");
            Press(Key.M); Press(Key.R);
            Check(_sidebarCategory == "Rooms", "construction category");
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            _search.GrabFocus();
            Press(Key.Q);
            Check(ActiveTool == "select", "text entry leaked to tower");
            _search.ReleaseFocus();
            Canvas.ResetView();
            var before = Canvas.Zoom;
            Press(Key.J);
            Check(Mathf.IsEqualApprox(Canvas.Zoom, before * 1.21f), "scaled keyboard zoom");
            var center = Canvas.GetGlobalTransformWithCanvas() * (Canvas.Size * .5f);
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.WheelDown,
                Position = center, Pressed = true }, true);
            Check(Mathf.IsEqualApprox(Canvas.Zoom, before), "wheel did not use the same sensitivity");
            var origin = Canvas.GridCorner(0, 0);
            GetViewport().PushInput(new InputEventMouseMotion { Position = center, Relative = new Vector2(6, 0),
                ButtonMask = MouseButtonMask.Middle }, true);
            Check(Canvas.GridCorner(0, 0).X == origin.X + 12, "drag sensitivity");
            Input.ActionPress("vd_move_right");
            Canvas.AdvanceCamera(.1, null);
            Input.ActionRelease("vd_move_right");
            Check(Canvas.GridCorner(0, 0).X == origin.X + 12 - 70, "pan speed");
            Canvas.AdvanceCamera(.1, new Vector2(Canvas.Size.X / 2, 1));
            Check(Canvas.GridCorner(0, 0).Y == origin.Y + 30, "edge speed");
            Canvas.AdvanceCamera(.1, new Vector2(2, 200));
            Check(Canvas.GridCorner(0, 0).X == origin.X + 12 - 70, "scrolling over the sidebar");
            Check(tower == Session.Serialize(), "camera or shortcuts changed tower state");
            GD.Print("SETTINGS_INPUT_PASS: key swaps, alternate bindings, contexts, pause, text isolation, keyboard pan, drag, edge and wheel.");
        }
        finally
        {
            Input.ActionRelease("vd_move_right");
            _preferences = original;
            DistrictInput.Apply(Preferences.Bindings);
            RefreshBindingHints();
            LobbyHeight = height;
            _resumeSpeed = resume;
            _runner.SetSpeed(speed);
            SetTool("select");
            Canvas.ResetView();
        }
    }
}
