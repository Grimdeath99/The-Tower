using Godot;

namespace VerticalDistrict.Game;

public partial class Main
{
    // At small logical sizes keep one working pane and a navigation rail.
    // Camera coordinates are in the separate, unscaled world branch.
    private bool NarrowReports => UiSize.X < 1250;
    private bool CompactReport => NarrowReports || UiSize.Y < 650;
    private bool _directoryOptions;
    private Button _filterDisclosure = null!;
    private Control _directoryLabels = null!;
    private float _rowStrideBeforeResize;
    private int _reportFitVersion;

    private void FitAdaptiveReports()
    {
        _fitPricing?.Invoke();
        if (_manageDirectory == null) return;
        if (AnalyticsOpen)
        {
            if (Managing) LayoutManage();
            RenderAnalytics();
            return;
        }
        if (!Managing) return;
        int revision = ++_reportFitVersion;
        var focus = GetViewport().GuiGetFocusOwner();
        // A virtual row can be recycled before its new scroll range is ready.
        string? row = focus is Button && _directoryCanvas.IsAncestorOf(focus)
            ? _directoryVisible.FirstOrDefault(e => e.Value.Control == focus).Key : null;
        if ((focus is LineEdit or OptionButton && _manageDirectory.IsAncestorOf(focus))
            || (row != null && row != _manageKey)) _manageShowingDetail = false;
        if (focus is OptionButton picker && _directoryPickers.Contains(picker)) _directoryOptions = true;
        int previous = _directoryScroll.ScrollVertical;
        if (_rowStrideBeforeResize > 0) previous = Mathf.RoundToInt(previous * DirectoryStride / _rowStrideBeforeResize);
        int details = _manageDetailScroll.ScrollVertical;
        RefreshManage();
        // Container sorting runs in the deferred queue. Wait through it so the
        // new range exists before restoring the virtual row, especially at End.
        async Task RestoreScroll()
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (revision != _reportFitVersion || !Managing || AnalyticsOpen) return;
            if (row != null && _manageDirectory.Visible)
            {
                int index = Array.FindIndex(_directoryReport.Rows, entry => entry.Key == row);
                if (index >= 0)
                {
                    int bottom = (index + 1) * DirectoryStride;
                    previous = Math.Max(previous, bottom - (int)_directoryScroll.Size.Y);
                }
            }
            _directoryScroll.ScrollVertical = previous;
            _manageDetailScroll.ScrollVertical = details;
            RecycleDirectoryRows();
            if (row != null && _manageDirectory.Visible && _directoryVisible.TryGetValue(row, out var item))
                item.Control.GrabFocus();
            else if (row != null && _manageBack.IsVisibleInTree())
                _manageBack.GrabFocus();
            if (GetViewport().GuiGetFocusOwner() is not { } target) return;
            if (_manageDetailScroll.IsAncestorOf(target)) _manageDetailScroll.EnsureControlVisible(target);
            if (_directoryScroll.IsAncestorOf(target)) _directoryScroll.EnsureControlVisible(target);
        }
        _ = RestoreScroll();
    }

    private void FitDirectoryControls()
    {
        bool shortDirectory = UiSize.Y < 650 + (UiTextFactor - 1) * 280;
        _directoryHeading.GetParent<Control>().Visible = !shortDirectory;
        _directoryLabels.Visible = !shortDirectory;
        _directoryHint.Visible = !shortDirectory;
        _filterDisclosure.Visible = shortDirectory;
        _filterDisclosure.Text = _directoryOptions ? "Hide filters" : "Filters";
        bool filtering = shortDirectory && _directoryOptions;
        _categoryPicker.GetParent<Control>().Visible = !shortDirectory || filtering;
        _levelPicker.GetParent<Control>().Visible = !shortDirectory || filtering;
        _offerEntry.Visible = _manageMode == "Tenants" && !filtering;
        _manageGo.Visible = _manageDrawer && !_manageShowingDetail && !filtering;
        _manageSearch.PlaceholderText = shortDirectory ? "Find a room or name…" : "Find room, floor or name…";
    }

    // Scrolling sideways also works without a mouse. Directional keys inside
    // pickers, charts and input fields stay owned by the focused control.
    private static void EnableReportScrolling(ScrollContainer scroll)
    {
        scroll.HorizontalScrollMode = ScrollContainer.ScrollMode.Auto;
        scroll.GuiInput += input =>
        {
            if (input is not InputEventKey { Pressed: true } key || key.AltPressed || key.MetaPressed || key.CtrlPressed) return;
            if (key.Keycode == Key.Pagedown || key.Keycode == Key.Pageup)
                scroll.ScrollVertical += (key.Keycode == Key.Pageup ? -1 : 1) * (int)(scroll.Size.Y * .8f);
            else if ((key.Keycode == Key.Left || key.Keycode == Key.Right) && scroll.GetHScrollBar().Visible)
                scroll.ScrollHorizontal += key.Keycode == Key.Left ? -64 : 64;
            else return;
            scroll.AcceptEvent();
        };
        scroll.FocusMode = FocusModeEnum.All;
        var focus = SidebarStyle("00000000","ffc667",1);
        focus.SetBorderWidthAll(2);
        scroll.AddThemeStyleboxOverride("focus", focus);
    }
}
