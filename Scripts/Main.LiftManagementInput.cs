using Godot;

namespace VerticalDistrict.Game;

internal partial class DistrictShortcutWindow : Window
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
        if (_lmBanks.ItemCount == 0) return false;
        if (_lmAcrossShafts && focus != null && _lmDestList.IsAncestorOf(focus)
            && MoveDestinationKey(key.Keycode, focus)) return true;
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
        if (_lmPending != FleetAction.None || _lmLandings.Length == 0 || focus is LineEdit ||
            _lmConfiguringBank && _lmIndividualRoutes) return false;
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

    // Each destination has two independent actions. Rove by row and column
    // without forcing keyboard users to tab through dozens of shafts.
    private bool MoveDestinationKey(Key key, Control focus)
    {
        bool status = focus == _lmDestStatus[_lmDestCursor];
        int page = Math.Max(1, (int)(_lmDestScroll.Size.Y / (focus.Size.Y + 5)));
        int next = key switch
        {
            Key.Home => 0,
            Key.End => _lmDestinations.Count - 1,
            Key.Pageup => _lmDestCursor - page,
            Key.Pagedown => _lmDestCursor + page,
            Key.Up => _lmDestCursor - 1,
            Key.Down => _lmDestCursor + 1,
            Key.Left or Key.Right => _lmDestCursor,
            _ => int.MinValue
        };
        if (next == int.MinValue) return false;
        if (key is Key.Left or Key.Right) status = key == Key.Right;
        next = Math.Clamp(next, 0, _lmDestinations.Count - 1);
        var target = status ? _lmDestStatus[next] : _lmDestChecks[next];
        target.GrabFocus();
        EnsureFleetFocus(target);
        return true;
    }

    private void EnsureFleetFocus(Control next)
    {
        if (_lmAcrossShafts && _lmDestList.IsAncestorOf(next))
        {
            // Moving to a distant row changes its Y only after the nested
            // scroll lays out. Keep the viewport, then the new row, in view.
            _lmDestScroll.EnsureControlVisible(next);
            if (_lmDestScroll.Size.Y <= _lmScroll.Size.Y)
                _lmScroll.EnsureControlVisible(_lmDestScroll);
            else Callable.From(() =>
            {
                if (_lmAcrossShafts && IsInstanceValid(next) && next.HasFocus())
                    _lmScroll.EnsureControlVisible(next);
            }).CallDeferred();
        }
        else if (_lmScroll.IsAncestorOf(next))
        {
            // FollowFocus may already be scrolling to the preceding field.
            // Measure after layout to avoid applying the same offset twice.
            Callable.From(() =>
            {
                if (IsInstanceValid(next) && next.HasFocus() && next.IsVisibleInTree())
                    _lmScroll.EnsureControlVisible(next);
            }).CallDeferred();
        }
    }

    // The entire floor matrix is one tab stop. With 250 floors the user
    // should still be able to reach standby in one keystroke.
    private void MoveFleetFocus(Control? focus, int step)
    {
        List<Control> order = [_lmClose, _lmCopy, _lmCopyShaft];
        if (_lmPending == FleetAction.Copy)
        {
            if (_lmAcrossShafts)
                order.AddRange([_lmDestChecks[_lmDestCursor], _lmDestStatus[_lmDestCursor],
                    _lmDestAll, _lmDestClear, _lmMatching, _lmOneToAll]);
            order.AddRange(_lmCopyGroups.Values);
            order.AddRange([_lmConfirm, _lmCancel]);
        }
        else if (_lmBanks.ItemCount != 0)
        {
            order.AddRange([_lmCarsTab, _lmBankTab, ActiveFleetPicker]);
            if (_lmConfiguringBank)
            {
                order.Add(_lmBankService);
                if (_lmCapacity.Editable) order.AddRange([_lmCapacity, _lmTravel, _lmDoors]);
                order.AddRange([_lmAccess, _lmExtent, _lmRemoveBank]);
            }
            order.AddRange(_lmCars.Values);
            order.AddRange([_lmAdd, _lmRemove, _lmService, _lmStopsAllDay, _lmStopsByTime]);
            order.AddRange(_lmStopTabs.Values);
            order.AddRange([_lmAll, _lmEnds]);
            if (_lmLandings.Length > 0) order.Add(_lmFloors[_lmLandings[_lmCursor]]);
            order.Add(_lmMaintain);
            order.Add(_lmStandby);
            order.AddRange(_lmPeriods.Values);
            order.AddRange([_lmAllDay, _lmByTime]);
            order.AddRange(_lmServicePeriods.Values);
            order.AddRange([_lmApply, _lmReset, _lmConfirm, _lmCancel]);
        }
        order.RemoveAll(control => !control.IsVisibleInTree() || control is BaseButton { Disabled: true });
        int index = focus == null ? -1 : order.IndexOf(focus);
        var next = order[(Math.Max(index, 0) + step + order.Count) % order.Count];
        next.GrabFocus();
        EnsureFleetFocus(next);
    }
}
