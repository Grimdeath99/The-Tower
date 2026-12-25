using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    // Only the paused editor owns a draft. The published simulation remains the
    // source of prices, physical landings, car IDs and saved assignments.
    private enum FleetAction { None, Save, Add, Remove, Service, Copy }
    private FleetAction _lmPending;
    private Control? _lmReturnFocus, _lmActionFocus;
    private int _lmBankId, _lmShaftId, _lmCarId;
    private readonly List<(int BankId, ShaftDefinition Shaft)> _lmShafts = [];
    private BankView _lmBank = null!;
    private CarView _lmCurrent = null!;
    private CarView[] _lmFleet = [];
    private int[] _lmLandings = [];
    private readonly SortedSet<int> _lmStops = [];
    private int? _lmHold;
    private int _lmCursor;
    private CommandResult _lmPurchase = null!, _lmRemoval = null!;
    private bool LiftManagementOpen => _lmWindow?.Visible == true;
    private bool FleetDirty => _lmCurrent != null &&
        (_lmSchedule != _lmCurrent.StandbySchedule || _lmHold != _lmCurrent.StandbyFloor ||
         _lmServiceSchedule != _lmCurrent.ServiceSchedule || StopDraftChanged());
    private bool FleetLocked => _lmPending != FleetAction.None || FleetDirty;

    private void OpenLiftManagement(int? bankId = null, int? carId = null, int? shaftId = null)
    {
        if (LiftManagementOpen || BlocksWorldInput) return;
        if (IsPlanning) { SetStatus("Finish or discard the blueprint before managing cars."); return; }
        _lmReturnFocus = GetViewport().GuiGetFocusOwner();
        if (_lmWindow == null) BuildLiftManagement();
        _lmPending = FleetAction.None;
        _lmScroll.ScrollVertical = 0;
        _lmBanks.Clear();
        _lmShafts.Clear();
        foreach (var b in Session.Transport.Banks.OrderBy(item => item.Definition.Id))
            foreach (var shaft in Session.Transport.PhysicalShafts(b.Definition))
            {
                _lmBanks.AddItem(FleetBankName(b.Definition, shaft));
                _lmShafts.Add((b.Definition.Id, shaft));
            }
        _lmPickerBar.Visible = _lmWorkspace.Visible = _lmFoot.Visible = _lmShafts.Count > 0;
        _lmEmpty.Visible = _lmShafts.Count == 0;
        _lmCopy.Disabled = _lmCopyShaft.Disabled = true;
        _lmCoveragePanel.Visible = false;
        if (_lmShafts.Count > 0)
        {
            int id = bankId ?? SelectedBankId ?? _lmShafts[0].BankId;
            int? requested = carId ?? (id == SelectedBankId ? SelectedCarId : null);
            // Empty shafts use the original slot-one ID as their refit handle.
            int? shaft = shaftId ?? Session.Transport.Cars.FirstOrDefault(c => c.BankId == id && c.CarId == requested)?.ShaftId ?? requested;
            int index = _lmShafts.FindIndex(e => e.BankId == id && e.Shaft.Id == shaft);
            if (index < 0) index = _lmShafts.FindIndex(e => e.BankId == id);
            LoadFleet(Math.Max(index, 0), requested);
        }
        else SetTool("select");
        _lmWindow!.PopupCentered();
        Callable.From(() =>
        {
            if (!LiftManagementOpen) return;
            if (_lmBanks.ItemCount == 0) _lmClose.GrabFocus();
            else _lmBanks.GrabFocus();
        }).CallDeferred();
    }

    private void FinishLiftManagement()
    {
        if (_lmPending == FleetAction.Copy) CloseFleetCopy();
        _lmServiceSchedule = null;
        _lmPending = FleetAction.None;
        _lmStops.Clear();
        _lmHold = null;
        _lmSchedule = null;
        _lmStopSchedule = null;
        _lmCurrent = null!;
        _lmActionFocus = null;
        var target = _lmReturnFocus;
        _lmReturnFocus = null;
        // The parent viewport regains keyboard focus after the embedded window closes.
        Callable.From(() =>
        {
            if (!LiftManagementOpen && target != null && IsInstanceValid(target) && target.IsVisibleInTree())
                target.GrabFocus();
        }).CallDeferred();
    }

    private string FleetBankName(BankDefinition d, ShaftDefinition? shaft = null, bool twoLines = false)
    {
        string type = HighCapacityLift.Find(d.TypeId)?.Name ?? (d.ServiceOnly ? "Service elevator" : d.TypeId switch
        {
            "local" => "Local elevator", "express" => "Express elevator", "deluxe" => "Deluxe elevator",
            _ => d.TypeId + " elevator"
        });
        int x = shaft?.X ?? d.X;
        int first = x;
        while (first > 0 && World.HasFloor(d.MinFloor, first - 1)) first--;
        int wing = World.SkyAt(x, d.MinFloor) is { IsBridge: false } sky ? sky.WingId : first + 1;
        if (twoLines && shaft != null)
            return $"Bank {d.Id}  ·  Shaft {shaft.Id}  ·  Wing {wing}  ·  Bay {x + 1}\n{type}  ·  {FloorName(d.MinFloor)} – {FloorName(d.MaxFloor)}";
        string label = shaft != null ? $"Bank {d.Id}   ·   Shaft {shaft.Id}" : $"Bank {d.Id}";
        return $"{label}   ·   Wing {wing}   ·   Bay {x + 1}   ·   {type}   ·   {FloorName(d.MinFloor)} – {FloorName(d.MaxFloor)}";
    }

    private static string FleetLocation(CarView car)
    {
        string here = FloorName(car.Floor);
        if (car.State != CarState.Traveling) return here;
        return $"{here} {(car.TargetFloor > car.Floor ? "↑" : "↓")} {FloorName(car.TargetFloor)}";
    }

    private static string FleetState(CarView car) =>
        car.Suspended ? "Suspended" : car.PowerLost ? "No power" : car.Changing ? "Changing stops" :
        car.IsOutOfService ? "Out of service" : car.ScheduledOff ? "Scheduled off" :
        car.Returning ? "Returning" : car.State.ToString();

    private void LoadFleet(int index, int? requestedCar)
    {
        var (id, shaft) = _lmShafts[index];
        _lmBank = Session.Transport.Banks.First(b => b.Definition.Id == id);
        var roster = Session.Transport.ManagedCars;
        _lmFleet = roster.Where(c => c.BankId == id && c.ShaftId == shaft.Id)
            .OrderBy(c => c.Slot).ToArray();
        _lmBankId = id;
        _lmShaftId = shaft.Id;
        _lmBanks.Select(index);
        LoadFleetDestinations(roster);
        _lmCash.Text = $"{Money(World.CashMinor)} available";
        _lmBankInfo.Text = $"{_lmFleet.Length} / {TransportSystem.MaxCarsPerShaft} installed   ·   {_lmFleet.Sum(c => c.Capacity)} seats   ·   {_lmFleet.Sum(c => c.AssignedCount)} assigned";
        _lmRouteBody.Visible = _lmCoveragePanel.Visible = _lmFleet.Length > 0;
        _lmVacancy.Visible = _lmFleet.Length == 0;
        _lmHoursPanel.Visible = _lmFleet.Length > 0;

        Clear(_lmCoverageStrip);
        var landings = _lmFleet.SelectMany(c => Session.Transport.AvailableCarLandings(id, c.CarId)).Distinct().Order().ToArray();
        _lmCoverageStrip.AddThemeConstantOverride("separation", landings.Length > 90 ? 0 : 2);
        foreach (int floor in landings)
        {
            var mark = new ColorRect { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Pass };
            mark.SetMeta("level", floor);
            _lmCoverageStrip.AddChild(mark);
        }
        Clear(_lmList);
        _lmCars.Clear();
        for (int slot = 1; slot <= TransportSystem.MaxCarsPerShaft; slot++)
        {
            var car = _lmFleet.FirstOrDefault(c => c.Slot == slot);
            if (car == null)
            {
                var empty = Text($"Slot {slot}    ·    Empty", 14, Muted);
                empty.HorizontalAlignment = HorizontalAlignment.Center;
                empty.VerticalAlignment = VerticalAlignment.Center;
                var panel = Surface(empty, "0b1c2e", 4, 4);
                panel.CustomMinimumSize = new(0, 54);
                panel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                _lmList.AddChild(panel);
                continue;
            }
            // Keep the visual slot stable even when an earlier car was removed.
            // Commands always use the independent, bank-wide car handle.
            var row = FleetButton($"Car{car.Slot}",
                $"Car {car.Slot}  ·  {FleetLocation(car)}  ·  {FleetState(car)}\n" +
                $"{car.PassengerCount}/{car.Capacity} riders  ·  {car.AssignedCount} assigned", () =>
                {
                    if (!FleetLocked) SelectFleetCar(car);
                });
            row.ToggleMode = true;
            row.Alignment = HorizontalAlignment.Left;
            row.CustomMinimumSize = new(0, 54);
            row.AddThemeFontSizeOverride("font_size", 14);
            row.Icon = HudIcon("lift", 16, car.Suspended || car.IsOutOfService || car.ScheduledOff ? "ffb37b" : "80d5ff");
            row.AddThemeStyleboxOverride("normal", CompactStopBox("14283e", "426586"));
            row.AddThemeStyleboxOverride("pressed", CompactStopBox("184263", "67cfff"));
            row.AddThemeStyleboxOverride("hover_pressed", CompactStopBox("1d4d70", "81dcff"));
            _lmList.AddChild(row);
            _lmCars.Add(car.CarId, row);
        }
        if (_lmFleet.Length == 0)
        {
            _lmCurrent = null!;
            _lmCarId = shaft.Id;
            _lmLandings = [];
            _lmStops.Clear();
            _lmHold = null;
            _lmSchedule = null;
            _lmStopSchedule = null;
            _lmServiceSchedule = null;
            Clear(_lmGrid);
            _lmFloors.Clear();
            _lmService.Visible = false;
            _lmPurchase = Session.Transport.PreviewCarAddition(id, shaft.Id);
            _lmRemoval = new(false, "This shaft is empty.");
            _lmPrice.Text = _lmPurchase.Success ? $"Refit car   ·   {Money(_lmPurchase.CostMinor)}" : _lmPurchase.Message;
            RefreshFleetDraft();
            Refresh();
            return;
        }
        SelectFleetCar(_lmFleet.FirstOrDefault(c => c.CarId == requestedCar) ?? _lmFleet[0]);
        _lmCarScroll.EnsureControlVisible(_lmCars[_lmCarId]);
    }

    private void SelectFleetCar(CarView car)
    {
        _lmCurrent = car;
        _lmCarId = car.CarId;
        _lmPending = FleetAction.None;
        _lmPurchase = Session.Transport.PreviewCarAddition(_lmBankId, car.CarId);
        _lmRemoval = Session.Transport.PreviewCarRemoval(_lmBankId, car.CarId);
        _lmLandings = Session.Transport.AvailableCarLandings(_lmBankId, car.CarId);
        var d = _lmBank.Definition;
        var model = HighCapacityLift.Find(d.TypeId);
        _lmCarTitle.Text = $"Car {car.Slot} stops   ·   {FleetState(car)}";
        _lmRouteInfo.Text = $"Bay {car.X + 1}   ·   {FloorName(d.MinFloor)} – {FloorName(d.MaxFloor)}   ·   {car.Capacity} seats" +
            (model == null ? "" : $"   ·   {Money(model.DailyUpkeepMinor)}/day");
        if (model != null) _lmImage.Texture = HighLiftArt.Preview(model.Express);
        else
        {
            var sheet = HighLiftArt.Machinery(d.TypeId);
            _lmImage.Texture = new AtlasTexture { Atlas = sheet, Region = new Rect2(0, 0, sheet.GetWidth() / 5, sheet.GetHeight()) };
        }
        _lmService.Visible = model != null;
        _lmService.Text = car.Suspended ? "Resume car" : "Suspend car";
        _lmPrice.Text = _lmPurchase.Success ? $"Add car   ·   {Money(_lmPurchase.CostMinor)}" : _lmPurchase.Message;
        if (!_lmRemoval.Success) _lmPrice.Text += "\n" + _lmRemoval.Message;
        _lmCursor = 0;
        _lmGridScroll.ScrollVertical = 0;
        Clear(_lmGrid);
        _lmFloors.Clear();
        foreach (var level in _lmLandings)
        {
            var button = FleetButton("Floor" + FloorName(level), "", () => ToggleFleetStop(level));
            button.ToggleMode = true;
            button.AutowrapMode = TextServer.AutowrapMode.Off;
            button.CustomMinimumSize = new(0, 38);
            button.AddThemeStyleboxOverride("normal", _lmStopBox);
            button.FocusEntered += () => _lmCursor = Array.IndexOf(_lmLandings, level);
            _lmFloors.Add(level, button);
            _lmGrid.AddChild(button);
        }
        ResetFleetCar();
        if (!Managing || _manageInspector) SelectBank(_lmBankId, _lmCarId);
        else Refresh();
    }

    private void ResetFleetCar()
    {
        ResetFleetStops();
        _lmServiceSchedule = _lmCurrent.ServiceSchedule;
        _lmSchedule = _lmCurrent.StandbySchedule;
        _lmHold = _lmCurrent.StandbyFloor;
        RefreshFleetDraft();
    }

    private void ToggleFleetStop(int floor)
    {
        if (_lmPending != FleetAction.None) return;
        if (!_lmStops.Remove(floor)) _lmStops.Add(floor);
        StoreFleetStops();
    }

    private void SetFleetRange(bool endpointsOnly)
    {
        if (_lmLandings.Length == 0 || _lmPending != FleetAction.None) return;
        _lmStops.Clear();
        if (endpointsOnly)
        {
            _lmStops.Add(_lmLandings[0]);
            _lmStops.Add(_lmLandings[^1]);
        }
        else _lmStops.UnionWith(_lmLandings);
        StoreFleetStops();
    }

    private void FleetNotice(string text, bool warning = false)
    {
        _lmNotice.Text = text;
        _lmNotice.AddThemeColorOverride("font_color", warning ? new Color("ffc47e") : Muted);
    }

    private void RefreshFleetDraft()
    {
        string cleared = SyncFleetStandby();
        bool dirty = FleetDirty;
        bool pending = _lmPending != FleetAction.None;
        _lmBanks.Disabled = pending || dirty;
        _lmCopy.Disabled = pending || dirty || _lmFleet.Length < 2;
        _lmCopyShaft.Disabled = pending || dirty || _lmFleet.Length == 0 || _lmDestinations.Count == 0;
        DistrictHints.Set(_lmCopyShaft, _lmFleet.Length == 0 ? "Install a car in this shaft first." :
            _lmDestinations.Count == 0 ? "Install a car in another shaft first." :
            dirty ? "Apply or reset your changes before copying." : "Transfer settings to one or more other shafts.");
        DistrictHints.Set(_lmCopy, _lmFleet.Length < 2 ? "Install another car in this shaft first." :
            dirty ? "Apply or reset your changes before copying." : "Review settings for the other cars in this shaft.");
        foreach (var (id, button) in _lmCars)
        {
            button.SetPressedNoSignal(id == _lmCarId);
            button.Disabled = pending || dirty;
        }
        _lmAdd.Disabled = pending || dirty || _lmFleet.Length >= TransportSystem.MaxCarsPerShaft || !_lmPurchase.Success;
        _lmRemove.Disabled = pending || dirty || !_lmRemoval.Success;
        _lmService.Disabled = pending || dirty;
        _lmApply.Visible = _lmReset.Visible = !pending && _lmFleet.Length > 0;
        _lmConfirm.Visible = _lmCancel.Visible = pending;
        if (_lmFleet.Length == 0)
        {
            if (!pending) FleetNotice("Select Add car to refit this shaft.");
            return;
        }
        RefreshFleetHours(pending);
        RefreshStandbyControls(pending);
        RefreshFleetCoverage();
        RefreshFleetStopModes(pending);
        int? marker = ViewedStandby;
        _lmAll.Disabled = _lmEnds.Disabled = pending || _lmLandings.Length < 2;
        foreach (var (floor, button) in _lmFloors)
        {
            bool served = _lmStops.Contains(floor);
            string state = floor == marker ? "Standby" : served ? "Served" : "Bypassed";
            button.Text = (floor == marker ? "S  " : served ? "●  " : "") + FloorName(floor);
            button.AccessibilityName = $"Floor {FloorName(floor)}, {state}";
            button.SetPressedNoSignal(served);
            var active = floor == marker ? _lmBaseBox : _lmServedBox;
            button.AddThemeStyleboxOverride("pressed", active);
            button.AddThemeStyleboxOverride("hover_pressed", active);
            button.Disabled = pending;
        }
        if (pending) return;
        _lmApply.Disabled = _lmReset.Disabled = !dirty;
        if (!dirty) FleetNotice("Arrow keys move between floors. Enter toggles a stop.");
        else
        {
            var validation = Session.Transport.PreviewCarConfiguration(_lmBankId, _lmCarId, CurrentDraftStops,
                FixedStandby, _lmSchedule, _lmStopSchedule, allDayStops: UseAllDayStops,
                serviceSchedule: _lmServiceSchedule, allDayService: UseAllDayService);
            _lmApply.Disabled = !validation.Success;
            FleetNotice(validation.Success
                ? cleared + "Apply or reset your draft before selecting another car."
                : cleared + validation.Message, !validation.Success);
        }
    }

    private void RefreshFleetCoverage()
    {
        var period = _lmServicePreview ?? _lmViewedPeriod;
        var served = _lmFleet.Where(c => c.CarId != _lmCarId && FleetInService(c, period))
            .SelectMany(c => ScheduledFloors(c, period));
        bool enabled = _lmPending switch
        {
            FleetAction.Remove => false,
            FleetAction.Service => _lmCurrent.Suspended && !_lmBank.IsOutOfService,
            _ => !_lmCurrent.Suspended && !_lmBank.IsOutOfService
        };
        if (enabled && DraftService(period)) served = served.Concat(DraftStops(period));
        if (_lmPending == FleetAction.Add && !_lmBank.IsOutOfService)
            served = served.Concat(ScheduledFloors(_lmCurrent, period));
        var counts = served.GroupBy(f => f).ToDictionary(g => g.Key, g => g.Count());
        int shared = counts.Values.Count(n => n > 1);
        int total = _lmCoverageStrip.GetChildCount();
        int missing = total - counts.Count;
        _lmCoverageText.Text = $"SHAFT COVERAGE   ·   {period}   ·   {counts.Count} / {total} floors served   ·   {shared} shared   ·   {missing} unserved";
        foreach (ColorRect mark in _lmCoverageStrip.GetChildren())
        {
            int floor = mark.GetMeta("level").AsInt32();
            int cars = counts.GetValueOrDefault(floor);
            mark.Color = new(cars == 0 ? "f7877a" : cars == 1 ? "51bfe9" : "75e4b7");
            DistrictHints.Set(mark, $"{FloorName(floor)}  ·  {cars} {(cars == 1 ? "car" : "cars")} serving this floor");
        }
    }

    private void SubmitFleetDraft()
    {
        if (!FleetDirty || _lmApply.Disabled || _lmPending != FleetAction.None) return;
        if (FleetLoss(FleetAction.Save).Length == 0) RunFleetAction(FleetAction.Save);
        else OfferFleetAction(FleetAction.Save);
    }

    private void OfferFleetAction(FleetAction action)
    {
        if (_lmPending != FleetAction.None || (FleetDirty && action != FleetAction.Save)) return;
        if (action == FleetAction.Add && _lmAdd.Disabled) return;
        string notice = action switch
        {
            FleetAction.Add when _lmFleet.Length == 0 => $"{Money(_lmPurchase.CostMinor)}   ·   Refit shaft {_lmShaftId} with original stops, Hold and all-day service.",
            FleetAction.Add => $"{Money(_lmPurchase.CostMinor)}   ·   Add a car to shaft {_lmShaftId}? Copy car {_lmCurrent.Slot}’s stops. Start with Hold and all-day service.",
            FleetAction.Remove => $"Remove car {_lmCurrent.Slot} without a refund? Its slot stays available. " + FleetLoss(action),
            FleetAction.Service when _lmCurrent.Suspended => $"Resume car {_lmCurrent.Slot}? It will accept calls during scheduled hours when powered.",
            FleetAction.Service => $"Suspend car {_lmCurrent.Slot}? Riders will exit safely. Upkeep continues. " + FleetLoss(action),
            _ => FleetLoss(action)
        };
        _lmActionFocus = _lmWindow.GuiGetFocusOwner();
        _lmPending = action;
        RefreshFleetDraft();
        FleetNotice(notice, true);
        _lmConfirm.GrabFocus();
    }

    private void CancelFleetAction()
    {
        if (_lmPending == FleetAction.Copy) CloseFleetCopy();
        _lmPending = FleetAction.None;
        RefreshFleetDraft();
        _lmActionFocus?.GrabFocus();
        _lmActionFocus = null;
    }

    private void RunFleetAction(FleetAction action)
    {
        if (action == FleetAction.None || action == FleetAction.Copy && _lmConfirm.Disabled) return;
        int bank = _lmBankId, car = _lmCarId;
        var game = EditSession();
        var result = action switch
        {
            FleetAction.Save => game.ConfigureCar(bank, car, CurrentDraftStops,
                FixedStandby, _lmSchedule, _lmStopSchedule, allDayStops: UseAllDayStops,
                serviceSchedule: _lmServiceSchedule, allDayService: UseAllDayService),
            FleetAction.Copy when _lmAcrossShafts => CommitShaftCopy(game),
            FleetAction.Copy => game.CopyCarSettings(bank, car, FleetCopyFields()),
            FleetAction.Add => game.AddManagedCar(bank, car),
            FleetAction.Remove => game.RemoveManagedCar(bank, car),
            FleetAction.Service => game.SetManagedCarEnabled(bank, car, _lmCurrent.Suspended),
            _ => throw new InvalidOperationException()
        };
        var previousFocus = _lmActionFocus;
        if (action == FleetAction.Copy)
        {
            if (!result.Success)
            {
                if (_lmAcrossShafts) RefreshShaftCopy();
                FleetNotice(result.Message, true);
                return;
            }
            CloseFleetCopy();
        }
        _lmPending = FleetAction.None;
        _lmActionFocus = null;
        if (result.Success)
        {
            int? next = action == FleetAction.Add ? (int?)result.EntityId : car;
            LoadFleet(_lmBanks.Selected, next);
            if (action == FleetAction.Copy) previousFocus?.GrabFocus();
            else if (_lmCars.TryGetValue(_lmCarId, out var selected)) selected.GrabFocus();
            else _lmAdd.GrabFocus();
            Canvas.QueueRedraw();
            RefreshOperationsHud();
        }
        else RefreshFleetDraft();
        if (!result.Success) FleetNotice(result.Message, true);
        else FleetNotice(action switch
        {
            FleetAction.Copy => result.Message,
            FleetAction.Add => $"Car {_lmCurrent.Slot} added to shaft {_lmShaftId}.",
            FleetAction.Remove => $"Car removed from shaft {_lmShaftId}. Its slot is available.",
            FleetAction.Service => $"Car {_lmCurrent.Slot} {(_lmCurrent.Suspended ? "suspended" : "resumed")}.",
            _ => $"Car {_lmCurrent.Slot} settings saved."
        });
    }
}
