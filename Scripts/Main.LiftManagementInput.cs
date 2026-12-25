using Godot;

namespace VerticalDistrict.Game;

internal partial class LiftManagementWindow : Window
{
    internal Func<InputEventKey, bool>? OnShortcut;

    public override void _Input(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true } key && OnShortcut?.Invoke(key) == true)
            SetInputAsHandled();
    }
}

public partial class Main
{
    private bool HandleFleetKey(InputEventKey key)
    {
        if (key.AltPressed || !LiftManagementOpen) return false;
        if (key.CtrlPressed || key.MetaPressed)
        {
            if (key.Keycode is not (Key.Enter or Key.KpEnter)) return false;
            if (!key.Echo && _lmBanks.ItemCount > 0)
            {
                if (_lmPending != FleetAction.None) RunFleetAction(_lmPending);
                else SubmitFleetDraft();
            }
            return true;
        }
        if (key.Keycode == Key.Escape || DistrictInput.Match(key, false) == "lift_management")
        {
            if (key.Echo) return true;
            if (_lmPending != FleetAction.None) CancelFleetAction();
            else _lmWindow.Hide();
            return true;
        }
        if (key.Keycode == Key.F6)
        {
            if (!key.Echo)
            {
                _lmWindow.Hide();
                Callable.From(OpenInterfaceMenu).CallDeferred();
            }
            return true;
        }
        var focus = _lmWindow.GuiGetFocusOwner();
        if (key.Keycode == Key.Tab)
        {
            MoveFleetFocus(focus, key.ShiftPressed ? -1 : 1);
            return true;
        }
        if (_lmPending != FleetAction.None || _lmBanks.ItemCount == 0) return false;
        bool inGrid = focus != null && _lmGrid.IsAncestorOf(focus);
        bool inCars = focus != null && _lmList.IsAncestorOf(focus);
        if (key.Keycode is Key.Pageup or Key.Pagedown && !inGrid)
        {
            int sign = key.Keycode == Key.Pageup ? -1 : 1;
            var scroll = inCars && _lmCarScroll.GetVScrollBar().Visible ? _lmCarScroll : _lmScroll;
            if (scroll.GetVScrollBar().Visible)
            {
                scroll.ScrollVertical += sign * Math.Max(1, (int)scroll.Size.Y - 48);
                return true;
            }
        }
        if (_lmLandings.Length == 0) return false;
        int columns = _lmGrid.Columns;
        int page = columns * Math.Max(1, (int)(_lmGridScroll.Size.Y / (_lmFloors[_lmLandings[0]].Size.Y + 6)));
        int next = key.Keycode switch
        {
            Key.Home => 0,
            Key.End => _lmLandings.Length - 1,
            Key.Pageup => _lmCursor - page,
            Key.Pagedown => _lmCursor + page,
            Key.Left when inGrid => _lmCursor - 1,
            Key.Right when inGrid => _lmCursor + 1,
            Key.Up when inGrid => _lmCursor - columns,
            Key.Down when inGrid => _lmCursor + columns,
            _ => int.MinValue
        };
        if (next == int.MinValue) return false;
        _lmCursor = Math.Clamp(next, 0, _lmLandings.Length - 1);
        var target = _lmFloors[_lmLandings[_lmCursor]];
        target.GrabFocus();
        _lmGridScroll.EnsureControlVisible(target);
        _lmScroll.EnsureControlVisible(target);
        return true;
    }

    // The entire floor matrix is one tab stop. With 250 floors the user
    // should still be able to reach standby and Apply with two keystrokes.
    private void MoveFleetFocus(Control? focus, int step)
    {
        List<Control> order = [_lmClose];
        if (_lmBanks.ItemCount != 0)
        {
            order.Add(_lmBanks);
            order.AddRange(_lmCars.Values);
            order.AddRange([_lmAdd, _lmRemove, _lmService, _lmStopsAllDay, _lmStopsByTime]);
            order.AddRange(_lmStopTabs.Values);
            order.AddRange([_lmAll, _lmEnds]);
            if (_lmLandings.Length > 0) order.Add(_lmFloors[_lmLandings[_lmCursor]]);
            order.Add(_lmStandby);
            order.AddRange(_lmPeriods.Values);
            order.AddRange([_lmAllDay, _lmByTime, _lmApply, _lmReset, _lmConfirm, _lmCancel]);
        }
        order.RemoveAll(control => !control.IsVisibleInTree() || control is BaseButton { Disabled: true });
        int index = focus == null ? -1 : order.IndexOf(focus);
        var next = order[(Math.Max(index, 0) + step + order.Count) % order.Count];
        next.GrabFocus();
        if (_lmScroll.IsAncestorOf(next)) _lmScroll.EnsureControlVisible(next);
    }
}
