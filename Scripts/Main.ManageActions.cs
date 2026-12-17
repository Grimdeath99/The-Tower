using Godot;
using System.Globalization;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private ConfirmationDialog _editDialog = null!;
    private Label _editTitle = null!, _editTerms = null!, _editMessage = null!;
    private LineEdit _editValue = null!;
    private OptionButton _editChoice = null!;
    private Button _editSubmit = null!;
    private RoomEditDraft? _roomEdit;
    private static readonly string[] ScreeningTitles = ["City After Rain", "Rooftop Garden", "The Night Shift"];

    private void BuildManageEdits()
    {
        _editDialog = new ConfirmationDialog
        {
            Name = "RoomEdit", Title = "Manage room", Size = new(562,352), MinSize = new(496,294),
            Exclusive = true, DialogHideOnOk = false
        };
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
        var body = Column(10);
        body.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _editTitle = Heading("",26);
        _editTitle.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _editTerms = Wrap("",16,Ink);
        _editMessage = Wrap("",15,Accent);
        _editValue = new LineEdit { Name = "ProposedValue", MaxLength = 14, SelectAllOnFocus = true };
        _editChoice = new OptionButton { Name = "Offering", FitToLongestItem = false, ClipText = true };
        body.AddChild(_editTitle);
        body.AddChild(_editTerms);
        body.AddChild(_editValue);
        body.AddChild(_editChoice);
        body.AddChild(_editMessage);
        scroll.AddChild(body);
        _editDialog.AddChild(scroll);
        AddChild(_editDialog);
        _managementWindows.Add(_editDialog);
        _editSubmit = _editDialog.GetOkButton();
        _editDialog.RegisterTextEnter(_editValue);
        _editValue.TextChanged += _ => PreviewRoomEdit();
        _editChoice.ItemSelected += _ => PreviewRoomEdit();
        _editDialog.Confirmed += SubmitRoomEdit;
        _editDialog.Canceled += () => _roomEdit = null;
    }

    private string EditLabel(long id, RoomEdit edit, string model) => edit switch
    {
        RoomEdit.Price => model switch
        {
            "Office" or "Home" => Session.TenantFor(id)?.Status is TenancyStatus.Active or TenancyStatus.Notice
                ? "Set renewal offer" : "Set asking rent",
            "Condo" => "Set sale price", "Hotel" => "Set nightly rate", "Parking" => "Set parking fee",
            "PublicService" => "Set visit fee", "Cinema" or "Event" or "Leisure" => "Set admission", "Advertising" => "Set ad rate", _ => "Set price"
        },
        RoomEdit.Offering => model == "Food" ? "Change menu" : "Change product",
        RoomEdit.Open => Session.OperationFor(id)?.Open == true ? "Close room" : "Reopen room",
        RoomEdit.Staff => "Set staffing", RoomEdit.EndLease => "End lease", RoomEdit.Repurchase => "Buy back unit",
        RoomEdit.Insulation => "Fit insulation", RoomEdit.Maintenance => "Request service",
        RoomEdit.Film => "Set program", RoomEdit.Event => "Schedule event",
        _ => throw new ArgumentOutOfRangeException(nameof(edit))
    };

    private void AddManageActions(VBoxContainer parent, long roomId)
    {
        if (World.Rooms.FirstOrDefault(r => r.Id == roomId) is not { } room || Session.OperationFor(roomId) is not { } op) return;
        string model = _rules.For(room.DefinitionId)!.Model;
        var assignment = Session.TenantFor(roomId)?.Id;
        var deed = Session.OwnershipFor(roomId)?.Id;
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation",6);
        grid.AddThemeConstantOverride("v_separation",5);
        if (model == "Office")
        {
            var names = ManageButton("company-names", "Company names", () => OpenCompanyNames(roomId),
                "Browse suggestions or change the current company name without changing its lease.");
            names.Icon = HudIcon("office",18,Blue);
            names.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            names.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            grid.AddChild(names);
        }
        foreach (var edit in Session.RoomEdits(roomId))
        {
            if (edit == RoomEdit.Price && OfficeCatalog.IsRoom(room.DefinitionId)) continue;
            string label = EditLabel(roomId,edit,model);
            var button = ManageButton("edit-" + edit,label,() =>
            {
                if (Session.TenantFor(roomId)?.Id != assignment || Session.OwnershipFor(roomId)?.Id != deed ||
                    Session.OperationFor(roomId)?.Open != op.Open)
                {
                    SetStatus("Assignment or opening status changed. Review the current room.");
                    RefreshManage();
                    return;
                }
                OpenRoomEdit(roomId,edit);
            });
            string icon = edit switch
            {
                RoomEdit.Price or RoomEdit.Repurchase => "dollar", RoomEdit.Staff => "people",
                RoomEdit.Open => "storefront", RoomEdit.Insulation or RoomEdit.Maintenance => "wrench",
                RoomEdit.Offering => model == "Food" ? "cup" : "cube", RoomEdit.EndLease => "home",
                _ => "star"
            };
            button.Icon = HudIcon(icon,18,"89cdff");
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            button.CustomMinimumSize = new(0,ScaledTextSize(34));
            if (edit is RoomEdit.EndLease or RoomEdit.Repurchase)
                button.AddThemeColorOverride("font_color",new Color("ffac98"));
            grid.AddChild(button);
        }
        if (model == "Home" && Session.TenantFor(roomId) is { Status: TenancyStatus.Active or TenancyStatus.Notice } household)
        {
            var move = ManageButton("move-household", "Move household", () => OpenHouseholdMove(household),
                "Choose a vacant rental or condominium for this household.");
            move.Icon = HudIcon("home", 18, Blue);
            move.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            move.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            grid.AddChild(move);
        }
        parent.AddChild(grid);
        if (OfficeCatalog.IsRoom(room.DefinitionId)) return;
        if (ServiceCatalog.IsRoom(room.DefinitionId)) return;
        parent.AddChild(Wrap(model switch
        {
            "Home" => "Move a household between 08:00 and 18:00 while everyone is out and no one is travelling. The new home must fit the whole household and its budget.",
            "Condo" => "A sale is a one-time payment. A buyback refunds the purchase price before residents leave.",
            "Office" => "Relocation and renovation are unavailable. Ending a lease keeps the room.",
            _ => "No relocation or renovation jobs are available. Repairs use service crews."
        },14,Muted));
    }

    private void OpenRoomEdit(long id, RoomEdit edit)
    {
        if (_editDialog.Visible) return;
        if (edit == RoomEdit.Price && Session.OperationFor(id) != null &&
            World.Rooms.FirstOrDefault(r => r.Id == id) is { } unit && IsOffice(Catalog.Get(unit.DefinitionId)))
        { OpenRenewals(id); return; }
        if (SelectedId != id || Session.PrepareRoomEdit(id,edit) is not { } draft ||
            World.Rooms.FirstOrDefault(r => r.Id == id) is not { } room || Session.OperationFor(id) is not { } op)
        {
            SetStatus("This room or its agreement changed. Review the current actions.");
            RefreshManage();
            return;
        }
        var rule = _rules.For(room.DefinitionId)!;
        var lease = Session.TenantFor(id);
        var owner = Session.OwnershipFor(id);
        string title = EditLabel(id,edit,rule.Model);
        _roomEdit = null;
        _editDialog.Title = title;
        _editSubmit.Text = title;
        _editTitle.Text = $"{ServiceCatalog.Find(room.DefinitionId)?.Name ?? Catalog.Get(room.DefinitionId).Name} #{id}   ·   Floor {FloorName(room.Floor)}";
        if (rule.Model == "Office" && lease != null) _editTitle.Text += "\n" + Session.OfficeCompany(id);
        _editChoice.Clear();
        _editChoice.Visible = edit is RoomEdit.Film or RoomEdit.Offering;
        _editValue.Visible = edit is RoomEdit.Price or RoomEdit.Staff;
        _editValue.Text = edit == RoomEdit.Staff ? op.Staff.ToString(CultureInfo.InvariantCulture)
            : (op.PriceMinor / 100m).ToString("F2",CultureInfo.InvariantCulture);
        if (edit == RoomEdit.Offering)
        {
            var offerings = _rules.ProductsForFacility(room.DefinitionId).ToArray();
            foreach (var product in offerings) _editChoice.AddItem(product.Name + " · " + product.Category);
            _editChoice.Select(Array.FindIndex(offerings,p => p.Id == Session.ProductForRoom(id)?.Id));
        }
        if (edit == RoomEdit.Film)
        {
            for (int i = 0; i < ScreeningTitles.Length; i++)
                _editChoice.AddItem($"{ScreeningTitles[i]}  ·  {Math.Max(1800,rule.VisitSeconds-i*1800)/60} min");
            _editChoice.Select(op.Film);
        }
        _editTerms.Text = edit switch
        {
            RoomEdit.Price when lease?.Status is TenancyStatus.Active or TenancyStatus.Notice =>
                $"Lease #{lease.Id}  ·  {FinanceMoney(lease.AgreedRentMinor)} per day until renewal.\n" +
                $"Next review on {DistrictDate(lease.RenewalDay)} at {(lease.Kind == "Office" ? "08:00" : "18:00")}. " +
                "The tenant can decline the offer and leave.\nCurrent asking rent  " + FinanceMoney(op.PriceMinor) + " per day",
            RoomEdit.Price when room.DefinitionId == "medical-center" => $"Clinic fee  {FinanceMoney(op.PriceMinor)}\nFirst aid remains free. Existing quotes stay fixed.",
            RoomEdit.Price => $"Current price  {FinanceMoney(op.PriceMinor)}\n" + PriceEffect(rule.Model),
            RoomEdit.Offering => $"Current offer  {Session.ProductForRoom(id)?.Name}  ·  {FinanceMoney(op.PriceMinor)}\n" +
                "A new offer also sets its suggested price. Accepted orders keep their price, product and service time.",
            RoomEdit.Film => $"Current program  {ScreeningTitles[op.Film]}\nAffects future screenings.",
            RoomEdit.Staff => $"Current allocation  {op.Staff}  ·  {(ServiceCatalog.IsRoom(room.DefinitionId) ? "Full capacity" : "Minimum to operate")}  {rule.Staff}\n" +
                $"Daily wage  {FinanceMoney(rule.StaffSalaryMinor)} per staff member. Midnight billing uses the allocation then in effect.",
            RoomEdit.Open when op.Open => CloseEffect(id,rule.Model),
            RoomEdit.Open when Session.ServiceFor(id) is { } report =>
                $"Allow service during scheduled hours {ServiceHours(report.OpenHour, report.CloseHour)}.",
            RoomEdit.Open => $"Allow service during scheduled hours {rule.OpenHour:00}:00–{(rule.Model == "Shop" ? Session.ShopCloseHour(id) : rule.CloseHour):00}:00.\n" +
                "Changing the open flag does not restore access, staffing, utilities or condition.",
            RoomEdit.EndLease when Session.OfficeFor(id) is { } office =>
                $"End {office.Company}’s lease at {FinanceMoney(office.SignedMinor)} per day on all {office.Levels.Length} levels. " +
                $"Release {lease!.MemberIds.Length} workers, including {office.OnSite} on site. The suite stays built. " +
                $"Upkeep of {FinanceMoney(rule.UpkeepMinor)} per day continues while vacant.",
            RoomEdit.EndLease => $"End lease #{lease!.Id} at {FinanceMoney(lease.AgreedRentMinor)} per day. " +
                $"Release {lease.MemberIds.Length} assignments. People inside must travel out. " +
                "The room stays built and can take new applicants after departure.",
            RoomEdit.Repurchase => $"Refund {FinanceMoney(owner!.AgreedPriceMinor)} to owner #{owner.OwnerId} at the recorded purchase price. " +
                "The unit closes immediately. Residents must leave before it can reopen.",
            RoomEdit.Event => $"Pay {FinanceMoney(_rules.EventPreparationCostMinor)} for preparation. Admission starts no earlier than one game hour after confirmation. " +
                "It requires staff, access and opening hours. Preparation costs are final.",
            RoomEdit.Insulation => $"Pay {FinanceMoney(GameSession.InsulationCostMinor)} once to halve incoming neighborhood noise.",
            RoomEdit.Maintenance => $"Cleanliness {op.Cleanliness}/100  ·  Condition {op.Condition}/100\n" +
                $"Cleaning {FinanceMoney(_rules.Management.CleaningCostMinor)}  ·  Repair {FinanceMoney(_rules.RepairCostMinor)}\n" +
                "Only completed work is charged. An unavailable crew or route leaves a blocked job.",
            _ => ""
        };
        _roomEdit = draft;
        PreviewRoomEdit();
        _editDialog.PopupCentered();
        if (_editValue.Visible) { _editValue.GrabFocus(); _editValue.SelectAll(); }
        else if (_editChoice.Visible) _editChoice.GrabFocus();
        else _editDialog.GetCancelButton().GrabFocus();
    }

    private static string PriceEffect(string model) => model switch
    {
        "Home" or "Office" => "Daily asking rent for future applicants. Demand and affordability affect acceptance.",
        "Condo" => "Sale price for future buyers. Accepted offers keep their terms.",
        "Hotel" => "Nightly rate for new reservations. Booked guests keep their rate.",
        "Advertising" => "Daily amount on future eligible billboard bills. Existing obligations stay fixed.",
        "PublicService" => "New fees post on completion. Existing bookings keep their quote.",
        "Parking" => "New arrivals use the new fee. Drivers pay their agreed fee on departure.",
        "Event" or "Cinema" or "Leisure" => "Price per new admission. Existing quotes stay fixed.",
        "Shop" => "A higher price can put this shop beyond a visitor’s budget. Existing orders keep their price. The cost of goods follows the suggested price.",
        _ => "Price for new purchases. Accepted orders keep their price."
    };

    private string CloseEffect(long id,string model)
    {
        string effect = model switch
        {
            "Office" when Session.OfficeFor(id) is { RenewalTick: > 0 } =>
                "The signed lease keeps earning rent until its next review.",
            "Office" or "Home" when Session.TenantFor(id) is { } t =>
                $"Closing also ends lease #{t.Id} and releases {t.MemberIds.Length} assignments after departure.",
            "Food" or "Shop" => "Unpaid orders are cancelled. Completed payments stay recorded.",
            "Leisure" => "Reservations are released without charge. Paid guests leave and their tickets stay on the ledger.",
            "Hotel" => "Unpaid reservations are cancelled. Completed stay charges are retained.",
            "Condo" => "An accepted offer awaiting purchase will be cancelled.",
            "PublicService" => "Unfinished visits are cancelled without a fee. Pause intake instead to let visitors finish.",
            "Service" or "Operations" or "Security" => "Dispatched crew assignments are cancelled and work can be reassigned.",
            "Utility" => "The plant stops supplying utility slots to the tower.",
            _ => "Occupants leave via the existing routes."
        };
        return "Stop new arrivals and close this room. " + effect + " Daily upkeep and assigned wages continue.";
    }

    private bool ReadEditValue(out long amount)
    {
        amount = 0;
        string input = _editValue.Text.Trim();
        if (_roomEdit?.Edit == RoomEdit.Staff)
            return long.TryParse(input,NumberStyles.None,CultureInfo.InvariantCulture,out amount) && amount is >= 0 and <= 20;
        input = input.Replace(',','.');
        int separator = input.IndexOf('.');
        if (separator >= 0 && input.Length - separator > 3) return false;
        if (!decimal.TryParse(input,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out decimal price)
            || price is < 0 or > 1_000_000) return false;
        amount = (long)(price * 100);
        return true;
    }

    private void PreviewRoomEdit()
    {
        if (_roomEdit is not { } draft) return;
        long id = draft.RoomId;
        if (Session.OperationFor(id) is not { } op || World.Rooms.FirstOrDefault(r => r.Id == id) is not { } room)
        {
            _editMessage.Text = "Room removed. Close this form.";
            _editSubmit.Disabled = true;
            return;
        }
        var rule = _rules.For(room.DefinitionId)!;
        bool valid = true;
        string message;
        if (draft.Edit == RoomEdit.Price)
        {
            valid = ReadEditValue(out long amount) && amount != op.PriceMinor;
            message = !valid ? "Enter a new amount from $0 to $1,000,000. Use up to two decimals and no thousands separators."
                : $"Proposed  {FinanceMoney(amount)}" + (rule.Model is "Office" or "Home" or "Advertising" ? " per day" : "")
                    + (Session.CanAffordAskingTerms(id,amount) ? "" : rule.Model is "Home" or "Condo"
                        ? $"   ·   Above the applicant budget of {HomeBudget(rule.Model)}." : "   ·   Above the applicant budget.");
        }
        else if (draft.Edit == RoomEdit.Staff)
        {
            valid = ReadEditValue(out long count) && count != op.Staff;
            message = !valid ? "Enter a new allocation from 0 to 20."
                : $"Proposed wages  {FinanceMoney(rule.StaffSalaryMinor * count)} per day" +
                    (count < rule.Staff ? "   ·   Service will be understaffed." : "");
        }
        else if (draft.Edit == RoomEdit.Offering)
        {
            var product = _rules.ProductsForFacility(room.DefinitionId).ElementAt(_editChoice.Selected);
            var price = Session.ProductSuggestedPrice(id,product.Id);
            valid = Session.ProductForRoom(id)?.Id != product.Id || op.PriceMinor != price;
            message = $"Suggested price  {FinanceMoney(price)}  ·  Service {Session.ProductServiceSeconds(id,product.Id)} s";
        }
        else if (draft.Edit == RoomEdit.Film)
        {
            valid = _editChoice.Selected != op.Film;
            message = "Choose a program for future shows.";
        }
        else if (draft.Edit == RoomEdit.Open && !op.Open)
        {
            message = !Session.IsAccessible(id) ? "No route from an open lobby."
                : op.Staff < rule.Staff ? $"Needs {rule.Staff - op.Staff} more staff to operate."
                : !Session.HasUtilities(id) ? "Current utility supply is insufficient."
                : op.Condition < 30 || op.Cleanliness < 35 || op.Dirty ? "Service is needed before normal operation."
                : "Reopen this room now.";
        }
        else
        {
            long cost = draft.Edit switch
            {
                RoomEdit.Repurchase => Session.OwnershipFor(id)?.AgreedPriceMinor ?? 0,
                RoomEdit.Insulation => GameSession.InsulationCostMinor,
                RoomEdit.Event => _rules.EventPreparationCostMinor,
                _ => 0
            };
            valid = cost == 0 || World.CashMinor >= cost;
            message = $"Tower cash at review  {FinanceMoney(World.CashMinor)}" +
                (valid ? "" : "   ·   Insufficient funds. Reopen this form when cash is available.");
        }
        _editMessage.Text = message;
        _editSubmit.Disabled = !valid;
    }

    private void SubmitRoomEdit()
    {
        if (_roomEdit is not { } draft || !_editDialog.Visible || _editSubmit.Disabled) return;
        long value = _editChoice.Selected;
        if (draft.Edit is RoomEdit.Price or RoomEdit.Staff && !ReadEditValue(out value)) { PreviewRoomEdit(); return; }
        _roomEdit = null;
        _editSubmit.Disabled = true;
        string product = "";
        if (draft.Edit == RoomEdit.Offering && World.Rooms.FirstOrDefault(r => r.Id == draft.RoomId) is { } room)
            product = _rules.ProductsForFacility(room.DefinitionId).ElementAtOrDefault(_editChoice.Selected)?.Id ?? "";
        CommandResult result = SelectedId == draft.RoomId
            ? Session.ApplyRoomEdit(draft,value,product)
            : new(false,"Selection changed. No changes were applied.");
        if (result.Success) _editDialog.Hide();
        else _editMessage.Text = result.Message + " Close this form and review the current room.";
        ApplyOperation(result);
        RefreshManage();
    }
}
