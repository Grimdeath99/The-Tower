using Godot;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private bool _lmConfiguringBank, _lmIndividualRoutes, _lmFixedEquipment;
    private Control _lmBankPanel = null!, _lmBankHeader = null!, _lmBankEquipment = null!;
    private OptionButton _lmBankPicker = null!, _lmAccess = null!;
    private OptionButton ActiveFleetPicker => _lmConfiguringBank ? _lmBankPicker : _lmBanks;
    private LineEdit _lmTravel = null!, _lmDoors = null!;
    private Button _lmCarsTab = null!, _lmBankTab = null!, _lmBankService = null!, _lmMaintain = null!;
    private Button _lmExtent = null!, _lmRemoveBank = null!;
    private Label _lmBankTitle = null!, _lmBankStatus = null!, _lmBankSummary = null!, _lmAccessInfo = null!;
    private Label _lmSettingsHint = null!, _lmExtentInfo = null!, _lmSharedHint = null!, _lmCondition = null!;
    private Label _lmBankActivity = null!, _lmCapacity = null!;
    private TextureRect _lmBankImage = null!;
    private ProgressBar _lmConditionBar = null!;
    private bool _lmCanRemoveBank, _lmCanMaintain, _lmBankFaulted;

    private void BuildBankSettings()
    {
        var settings = Column(12);
        _lmBankPanel = Surface(settings, "102338", 13, 12);
        _lmWorkspace.AddChild(_lmBankPanel);
        var title = Row(8);
        title.AddChild(Glyph("lift", 24, "80d5ff"));
        _lmBankTitle = Heading("", 22);
        _lmBankTitle.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.AddChild(_lmBankTitle);
        title.AddChild(_lmBankStatus = Text("", 15, Accent));
        settings.AddChild(title);
        settings.AddChild(_lmBankSummary = Wrap("", 16, Ink));
        _lmBankService = FleetButton("BankService", "", () => OfferFleetAction(FleetAction.BankService));
        settings.AddChild(_lmBankService);
        settings.AddChild(new HSeparator());
        settings.AddChild(Text("CAR SETTINGS", 14, Accent));
        var fields = Row(8);
        void Field(string label, Control value)
        {
            var column = Column(5);
            column.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            column.AddChild(Wrap(label, 15, Muted));
            column.AddChild(value);
            fields.AddChild(column);
        }
        LineEdit Number(string name, string label)
        {
            var value = new LineEdit
            {
                Name = name, MaxLength = 3, SelectAllOnFocus = true, Alignment = HorizontalAlignment.Center,
                CustomMinimumSize = new(0, 38), AccessibilityName = label
            };
            value.TextChanged += _ => RefreshFleetDraft();
            Field(label, value);
            return value;
        }
        _lmCapacity = Heading("", 20);
        _lmCapacity.Name = "BankCapacity";
        _lmCapacity.HorizontalAlignment = HorizontalAlignment.Center;
        _lmCapacity.VerticalAlignment = VerticalAlignment.Center;
        _lmCapacity.CustomMinimumSize = new(0, 38);
        Field("Seats per car", _lmCapacity);
        _lmTravel = Number("BankTravel", "Sec / floor");
        _lmDoors = Number("BankDoors", "Door seconds");
        settings.AddChild(fields);
        settings.AddChild(_lmSettingsHint = Wrap("", 14, Muted));
        settings.AddChild(Text("ACCESS", 14, Accent));
        _lmAccess = FleetChoice("BankAccess", "Bank access");
        _lmAccess.AddItem("Public access");
        _lmAccess.AddItem("Service duties only");
        _lmAccess.AddItem("Maintenance / freight");
        _lmAccess.ItemSelected += _ => RefreshFleetDraft();
        settings.AddChild(_lmAccess);
        settings.AddChild(_lmAccessInfo = Wrap("", 15, Ink));
        settings.AddChild(new HSeparator());
        settings.AddChild(Text("SHAFT EXTENT", 14, Accent));
        settings.AddChild(_lmExtentInfo = Wrap("", 15, Muted));
        var tools = Row(8);
        _lmExtent = FleetButton("EditExtent", "Edit extent", () =>
        {
            _lmWindow.Hide();
            StartTransportTool("extend-elevator", _lmBankId, _lmShafts[_lmBanks.Selected].Shaft.X);
        });
        _lmRemoveBank = FleetButton("RemoveBank", "Remove bank…", () =>
        {
            var offer = QuoteBank(_lmBank);
            _lmWindow.Hide();
            RequestTransportDemolition(offer);
        });
        _lmRemoveBank.AddThemeColorOverride("font_color", new Color("ffa49a"));
        tools.AddChild(_lmExtent);
        tools.AddChild(_lmRemoveBank);
        settings.AddChild(tools);

        var header = Column(5);
        header.AddChild(Heading("Shared stops", 22));
        header.AddChild(_lmSharedHint = Wrap("", 15, Muted));
        _lmBankHeader = header;
        var equipment = Column(9);
        var activity = Row(12);
        activity.AddChild(_lmBankImage = FleetPicture());
        var info = Column(4);
        info.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        info.AddChild(Text("BANK ACTIVITY", 14, Accent));
        info.AddChild(_lmBankActivity = Wrap("", 16, Ink));
        activity.AddChild(info);
        equipment.AddChild(activity);
        equipment.AddChild(new HSeparator());
        var service = Row(8);
        service.AddChild(Glyph("wrench", 20, "80d5ff"));
        service.AddChild(Heading("Maintenance", 20));
        equipment.AddChild(service);
        _lmConditionBar = new ProgressBar
        {
            ShowPercentage = false, CustomMinimumSize = new(0, 7), AccessibilityName = "Equipment condition"
        };
        _lmConditionBar.AddThemeStyleboxOverride("background", PropertyStyle("263f59", "263f59", 1));
        _lmConditionBar.AddThemeStyleboxOverride("fill", PropertyStyle("ffffff", "ffffff", 1));
        equipment.AddChild(_lmConditionBar);
        equipment.AddChild(_lmCondition = Wrap("", 15, Muted));
        _lmMaintain = FleetButton("MaintainBank", "", () => OfferFleetAction(FleetAction.Maintain));
        equipment.AddChild(_lmMaintain);
        _lmBankEquipment = equipment;
    }

    private void SwitchFleetTab(bool bank)
    {
        if (FleetLocked || bank == _lmConfiguringBank)
        {
            _lmCarsTab.SetPressedNoSignal(!_lmConfiguringBank);
            _lmBankTab.SetPressedNoSignal(_lmConfiguringBank);
            return;
        }
        _lmConfiguringBank = bank;
        _lmCopy.Visible = _lmCopyShaft.Visible = !bank;
        _lmScroll.ScrollVertical = 0;
        LoadFleet(_lmBanks.Selected, _lmCarId);
        FitLiftManagement();
        ActiveFleetPicker.GrabFocus();
    }

    private void LoadBankSettings(CarView[] cars)
    {
        var d = _lmBank.Definition;
        var model = HighCapacityLift.Find(d.TypeId);
        _lmFixedEquipment = model != null;
        _lmIndividualRoutes = Session.Transport.HasCustomStops(d.Id);
        // The bank selector has one entry per bank. Keep the more precise shaft
        // selection in the Cars picker, including when its last car was removed.
        int index = _lmBankPicker.GetItemIndex(d.Id);
        _lmBankPicker.SetItemText(index, FleetBankName(d));
        _lmBankPicker.Select(index);
        for (int i = 0; i < _lmShafts.Count; i++)
            if (_lmShafts[i].BankId == d.Id) _lmBanks.SetItemText(i, FleetBankName(d, _lmShafts[i].Shaft));
        int shafts = Session.Transport.PhysicalShafts(d).Length;
        _lmBankTitle.Text = $"Bank {d.Id}";
        _lmBankStatus.Text = _lmBank.IsOutOfService ? "Service paused" :
            _lmBank.AvailableCarCount == 0 ? "No cars available" : "In service";
        _lmBankStatus.AddThemeColorOverride("font_color", new Color(_lmBank.AvailableCarCount == 0 ? "ffc47e" : "90ebbf"));
        _lmBankSummary.Text = (shafts == 1 ? "1 shaft" : $"{shafts} shafts") +
            $"   ·   {_lmBank.AvailableCarCount} of {cars.Length} {(cars.Length == 1 ? "car" : "cars")} available";
        _lmBankImage.Texture = FleetArt(d);
        _lmBankActivity.Text = $"{cars.Sum(c => c.PassengerCount)} / {cars.Length * d.Capacity} seats occupied" +
            $"   ·   {_lmBank.WaitingCount} waiting   ·   {cars.Sum(c => c.AssignedCount)} assigned";
        if (model != null && Session.InspectLargeBank(d.Id) is { } report)
            _lmBankActivity.Text += $"\n{report.EnabledPower} kW supplied   ·   {Money(report.DailyUpkeepMinor)}/day";
        _lmBankService.Text = _lmBank.IsOutOfService ? "Restore service" : "Pause service";
        _lmCapacity.Text = d.Capacity.ToString();
        _lmCapacity.AccessibilityName = $"{d.Capacity} seats per car";
        _lmSettingsHint.Text = _lmFixedEquipment ? "This model has fixed capacity, timing and access."
            : "Seats per car are fixed. Set each timing to 1–120 seconds.";
        long cost = model?.ShaftLevelMinor ?? World.Catalog.FloorConstructionCostMinor;
        _lmExtentInfo.Text = $"{FloorName(d.MinFloor)} – {FloorName(d.MaxFloor)}   ·   Machinery on {FloorName(d.MachineryFloor)}" +
            $"\nExtension costs {Money(cost)} per floor per shaft.";
        _lmSharedHint.Text = _lmIndividualRoutes
            ? "Individual routes are in use. These are the bank defaults. Edit each car’s stops under Cars."
            : "Choose at least two floors. Changes apply to every car in every shaft of this bank.";
        _lmSharedHint.AddThemeColorOverride("font_color", _lmIndividualRoutes ? new Color("ffc47e") : Muted);
        _lmStopBar.Visible = false;
        _lmStopSchedule = null;
        LoadBankMaintenance();
        _lmLandings = Session.Transport.AvailableBankLandings(d.Id);
        BuildFleetFloorButtons();
        ResetBankDraft();
    }

    private void ResetBankDraft()
    {
        var d = _lmBank.Definition;
        _lmTravel.Text = d.TravelTicksPerFloor.ToString();
        _lmDoors.Text = d.DoorTicks.ToString();
        _lmAccess.Select(BankAccessIndex(d));
        _lmStops.Clear();
        _lmStops.UnionWith(d.Stops);
        RefreshFleetDraft();
    }

    private static int BankNumber(LineEdit field) => int.TryParse(field.Text, out int value) ? value : 0;
    private static int BankAccessIndex(BankDefinition d) => d.TypeId == "freight" ? 2 : d.ServiceOnly ? 1 : 0;

    private bool BankDraftChanged()
    {
        var d = _lmBank.Definition;
        return !_lmStops.SetEquals(d.Stops) || !_lmFixedEquipment &&
            (BankNumber(_lmTravel) != d.TravelTicksPerFloor ||
             BankNumber(_lmDoors) != d.DoorTicks || _lmAccess.Selected != BankAccessIndex(d));
    }

    private BankDefinition BankDraft()
    {
        var d = _lmBank.Definition with { Stops = [.. _lmStops] };
        if (_lmFixedEquipment) return d;
        bool service = _lmAccess.Selected != 0;
        return d with
        {
            TravelTicksPerFloor = BankNumber(_lmTravel),
            DoorTicks = BankNumber(_lmDoors), ServiceOnly = service,
            TypeId = _lmAccess.Selected == BankAccessIndex(d) ? d.TypeId :
                _lmAccess.Selected == 2 ? "freight" : service ? "service" : "local"
        };
    }

    private string BankChangeWarning()
    {
        var d = _lmBank.Definition;
        var messages = new List<string>();
        if (_lmAccess.Selected != BankAccessIndex(d))
        {
            string effect = d.TypeId is "express" or "deluxe" ? $"This replaces the {d.TypeId} model. Switching back gives it local service."
                : _lmAccess.Selected == 0 ? "Duty routes may be lost." : d.ServiceOnly ? "Staff routes may change." : "Public routes may be lost.";
            messages.Add($"Switch to {_lmAccess.Text.ToLowerInvariant()}? {effect}");
        }
        var removed = d.Stops.Except(_lmStops).ToArray();
        if (removed.Length > 0)
        {
            string floors = removed.Length > 6 ? $"{removed.Length} floors" : FleetCopyFloors(removed);
            messages.Add($"Bank {d.Id} will skip {floors}. Standby settings for those floors will be cleared.");
        }
        return string.Join(" ", messages);
    }

    private void LoadBankMaintenance()
    {
        var maintenance = Session.Transport.MaintenanceFor(_lmBankId)!;
        _lmConditionBar.Value = 100 - maintenance.Wear;
        _lmConditionBar.Modulate = maintenance.Faulted ? new("fa9991") :
            maintenance.Wear >= LiftMaintenance.WarningWear ? new("ffcd81") : PropertyGreen;
        _lmCondition.Text = Session.LiftServiceStatus(_lmBankId);
        long price = Session.LiftServicePrice(maintenance.Faulted);
        if (maintenance.WorkRemaining > 0) _lmCondition.Text += $" Parts cost {Money(price)} on completion.";
        _lmMaintain.Text = maintenance.WorkRemaining > 0 ? maintenance.Faulted ? "Repair ordered" : "Maintenance ordered"
            : maintenance.Wear == 0 ? "No maintenance needed" : $"Maintain elevator   ·   {Money(price)}";
        _lmCanMaintain = maintenance is { WorkRemaining: 0, Wear: > 0 };
        _lmBankFaulted = maintenance.Faulted;
        var removal = Session.Transport.ValidateRemoveBank(_lmBankId);
        _lmCanRemoveBank = removal.Success;
        DistrictHints.Set(_lmRemoveBank, removal.Success ? "Review removal of this entire bank." : removal.Message);
    }

    private void RefreshBankDraft(bool dirty, bool pending)
    {
        bool locked = pending || dirty;
        _lmExtent.Disabled = locked;
        _lmBankService.Disabled = locked || _lmBankFaulted;
        _lmMaintain.Disabled = locked || !_lmCanMaintain;
        _lmRemoveBank.Disabled = locked || !_lmCanRemoveBank;
        _lmTravel.Editable = _lmDoors.Editable = !pending && !_lmFixedEquipment;
        _lmAccess.Disabled = pending || _lmFixedEquipment;
        var proposed = BankDraft();
        var rules = Session.Transport.Ruleset;
        _lmAccessInfo.Text = string.Join("   ·   ", Enum.GetValues<TransportActivity>()
            .Where(a => rules.Allows(a, proposed)).Select(TransportRuleset.ActivityName));
        _lmStopCount.Text = $"{_lmStops.Count} / {_lmLandings.Length} stops";
        RefreshFleetFloors(pending || _lmIndividualRoutes, null);
        if (pending) return;
        if (!dirty) FleetNotice("Bank settings apply to all shafts. Cars must be stopped and empty to save changes.");
        else
        {
            var validation = Session.Transport.PreviewBankConfiguration(proposed);
            _lmApply.Disabled = !validation.Success;
            FleetNotice(validation.Success ? "Apply or reset your changes before leaving this bank." : validation.Message, !validation.Success);
        }
    }
}
