using Godot;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private OptionButton _offeringSelect = null!;
    private Label _offeringPreview = null!;
    private Button _offeringApply = null!;

    private Button? _shopExtension;

    private void UpdateShopExtension(Button button, long roomId, BusinessRule rule)
    {
        long cost = Session.ShopExtensionCost(roomId);
        button.Visible = cost > 0;
        if (!button.Visible) return;
        button.Text = $"Extend today to {Math.Min(24, rule.CloseHour + 2):00}:00  ·  {ExactMoney(cost)}";
        button.Disabled = World.CashMinor < cost;
        button.TooltipText = button.Disabled ? "Insufficient funds for overtime." :
            "Pay overtime now for this shop only. Regular hours return tomorrow.";
    }

    private void ExtendTrading(long roomId)
    {
        if (SelectedId != roomId) return;
        ApplyOperation(EditSession().ExtendShopHours(roomId));
        RefreshFacilityLiveState();
        if (Managing) RefreshManage();
    }

    private void BuildOfferingControls(long roomId, string facilityId, SpinBox price)
    {
        var product = Session.ProductForRoom(roomId)!;
        var offerings = _rules.ProductsForFacility(facilityId).ToArray();
        var body = new VBoxContainer();
        var venue = Catalog.Get(facilityId).Dining;
        body.AddChild(Text(venue != null ? "DINING MENU" : product.Model == "Food" ? "CAFÉ MENU" : "SHOP OFFERING", 16, Accent));
        _offeringSelect = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (var item in offerings) _offeringSelect.AddItem(item.Name + " · " + item.Category);
        _offeringSelect.Select(Array.FindIndex(offerings, item => item.Id == product.Id));
        body.AddChild(_offeringSelect);
        _offeringPreview = Wrap("", 13, Muted); body.AddChild(_offeringPreview);
        void Preview()
        {
            var chosen = offerings[_offeringSelect.Selected];
            if (venue != null)
            {
                _offeringPreview.Text = $"Suggested price {FinanceMoney(Session.ProductSuggestedPrice(roomId, chosen.Id))}  ·  " +
                    $"{PrepTime(Session.ProductServiceSeconds(roomId, chosen.Id))} preparation  ·  {venue.PrepPerHour} starts/hour at full staffing";
                return;
            }
            _offeringPreview.Text = $"Default price {FinanceMoney(Session.ProductSuggestedPrice(roomId, chosen.Id))} · service {Session.ProductServiceSeconds(roomId, chosen.Id)}s per staff slot\n"
                + $"Demand ×{chosen.DemandPercent / 100d:0.##}"
                + (chosen.LunchDemandPercent == 100 ? "" : $"  ·  Lunch ×{chosen.LunchDemandPercent / 100d:0.##} (11:00–14:00)");
        }
        _offeringSelect.ItemSelected += _ => Preview();
        _offeringApply = Button("Apply offering & default price", () =>
        {
            var result = EditSession().SetProduct(roomId, offerings[_offeringSelect.Selected].Id);
            if (result.Success) price.Value = Session.OperationFor(roomId)!.PriceMinor / 100d;
            ApplyOperation(result);
        }, "Applies this offering and resets the asking price. Accepted purchases keep their product, price and service duration.");
        body.AddChild(_offeringApply); Preview();
        _facilityBody.AddChild(body); _facilityBody.MoveChild(body, 0);
    }

    private void AppendRetailInspection(long roomId, List<string> lines)
    {
        var product = Session.ProductForRoom(roomId)!;
        var performance = Session.RetailPerformanceFor(roomId)!;
        var orders = (product.Model == "Food" ? Session.FoodOrders : Session.RetailOrders).Where(o => o.RoomId == roomId).ToArray();
        var room = Session.PresentationFor(roomId).Room;
        var rule = _rules.For(room.DefinitionId)!;
        if (Catalog.Get(room.DefinitionId).Dining is { } venue)
        {
            var service = Session.DiningFor(roomId);
            var report = Session.DiningReport(roomId);
            lines.Add($"{venue.Group.ToUpperInvariant()}  ·  {RoomHours(rule)}  ·  {DiningSeats(venue)}\n" +
                $"{product.Name}  ·  {PrepTime(Session.ProductServiceSeconds(roomId))} preparation  ·  {venue.PrepPerHour} starts/hour at full staffing");
            if (!string.IsNullOrEmpty(service.Constraint)) lines.Add(service.Constraint);
            lines.Add($"KITCHEN  ·  Waiting {service.Waiting}  ·  Preparing {service.Preparing}  ·  Ready {service.Ready}" +
                (venue.Seats > 0 ? $"\nSEATS  ·  Held {service.Held}  ·  Seated {service.Seated}  ·  Clearing {service.Clearing}" : ""));
            lines.Add($"TODAY  ·  {report.Completed} paid orders  ·  {report.Diners} served  ·  {report.Abandoned} abandoned\n" +
                $"Sales {FinanceMoney(report.GrossMinor)}  ·  Operating contribution {FinanceMoney(report.ContributionMinor)}");
            foreach (var order in orders.TakeLast(4).Reverse())
                lines.Add($"#{order.Id}  ·  {_rules.ProductFor(order.ProductId)?.Name}  ·  {FinanceMoney(order.AgreedPriceMinor)}  ·  {DiningStage(order)}");
            return;
        }
        if (Catalog.Get(room.DefinitionId).Shop is { } shop)
        {
            string need = product.Id == "shop-gifts" ? "Gifts" : shop.Need.Capitalize();
            lines.Add($"PLAYER-OPERATED SHOP  ·  {shop.Group}\n{need}  ·  {shop.Basket} basket  ·  {shop.BrowseSeconds}s browsing  ·  {shop.GoodsPercent}% of suggested price for supplies\n" +
                $"Today {rule.OpenHour:00}:00–{Session.ShopCloseHour(roomId):00}:00  ·  {rule.Staff} staff needed  ·  {FinanceMoney(rule.UpkeepMinor)} daily upkeep");
        }
        var utilization = performance.ServiceSlots > 0 ? $" ({performance.StaffUtilization:P0})" : "";
        var browsing = product.Model == "Shop" ? $" · browsing {performance.Browsing}" : "";
        lines.Add($"PURCHASES · {product.Name}\n"
            + $"Arriving {performance.Traveling}{browsing} · waiting outside {performance.Queued} · serving {WithCapacity(performance.Serving, performance.ServiceSlots)}{utilization}\n"
            + $"Reserved capacity {WithCapacity(Session.ReservedCapacity(roomId), Session.PresentationFor(roomId).Capacity)}\n"
            + $"Retained history: {performance.RetainedOrders} accepted · {performance.Visits} arrived · {performance.Completed} completed · {performance.Abandoned} abandoned\n"
            + "Counts cover active purchases and the retained recent history. Older departed purchases are trimmed across food venues and shops.");
        lines.Add($"LIFETIME OPERATING LEDGER\nSales {FinanceMoney(performance.RevenueMinor)} · total expenses {FinanceMoney(performance.ExpensesMinor)} · operating profit {FinanceMoney(performance.OperatingProfitMinor)}\n"
            + $"Expenses include {FinanceMoney(performance.GoodsMinor)} in supplies. Payment occurs once after service. Abandoned orders are free of charge.");
        lines.Add("ACCEPTED PURCHASES · latest 4\n" + (orders.Length == 0 ? "No purchases accepted yet." : string.Join("\n", orders.TakeLast(4).Reverse().Select(order =>
            $"#{order.Id} · customer #{order.PersonId} · {_rules.ProductFor(order.ProductId)?.Name ?? order.ProductId} · {order.Status}\n"
            + $"  Agreed {FinanceMoney(order.AgreedPriceMinor)} · service {order.AgreedServiceSeconds}s"
            + (order.Status switch
            {
                FoodOrderStatus.Serving => $" · {Math.Max(0, order.CompletesAt - Session.Tick)}s remaining",
                FoodOrderStatus.Browsing => $" · {Math.Max(0, order.BrowseUntil - Session.Tick)}s left browsing",
                _ => ""
            })))));
        if (product.Model == "Food") lines.Add(Session.HasRestroomService(roomId)
            ? "PUBLIC RESTROOM\nThis café has local coverage. Customer demand gains up to 12 points."
            : "PUBLIC RESTROOM\nAn open, clean restroom within six bays on this floor can attract more customers.");
        lines.Add($"CUSTOMER DEMAND\nOffering multiplier now ×{Session.ProductDemandMultiplier(roomId) / 100d:0.##}; asking-price value is measured against {FinanceMoney(Session.ProductSuggestedPrice(roomId))}.\n"
            + $"All {product.Model.ToLowerInvariant()} venues share one street demand check every {Session.CustomerArrivalInterval(product.Model)}s. Demand and free space affect the choice. People already in the tower can also visit.\n"
            + "Staff, access, utilities, condition and affordability affect visits. Closing cancels unpaid orders. Each completed sale posts its own cost of goods.");
    }

    private async System.Threading.Tasks.Task VerifyRetailInspection()
    {
        Session = new GameSession(Catalog, _rules, _locations, sandbox: true);
        void Must(VerticalDistrict.Core.CommandResult result) { if (!result.Success) throw new Exception(result.Message); }
        Must(World.BuildFloor(1)); Must(Session.BuildRoom("lobby", 0, 0)); Must(Session.BuildRoom("service-room", 6, 0));
        var built = Session.BuildRoom("shop", 0, 1); Must(built); var shop = built.EntityId!.Value;
        built = Session.BuildRoom("cafe", Catalog.Get("shop").Width, 1); Must(built); var cafe = built.EntityId!.Value;
        Must(Session.Transport.InstallBank(new BankDefinition(1, 27, 0, 1, [0, 1], 12), _rules.ElevatorCostMinor));
        for (var second = 0; second < 24000 && !Session.RetailOrders.Any(o => o.RoomId == shop && o.Status == FoodOrderStatus.Serving); second++) Session.Step();
        var accepted = Session.RetailOrders.FirstOrDefault(o => o.RoomId == shop && o.Status == FoodOrderStatus.Serving)
            ?? throw new Exception("Shop customer did not reach timed service.");
        _runner.Reset(); _runner.SetSpeed(0); ClearEntitySelection(); SelectedId = shop; Canvas.ResetView(); Refresh();
        var before = Session.Serialize();
        SelectPerson(accepted.PersonId);
        OpenPeople();
        _peopleFilter.Select(7);
        RefreshPeopleBrowser();
        if (!_listedPeople.Contains(accepted.PersonId) || !_personDetails.Text.Contains($"Order #{accepted.Id}")
            || Session.WalletBalance(accepted.PersonId) is not long funds || !_personDetails.Text.Contains(ExactMoney(funds))
            || !_personDetails.Text.Contains("Service ends in"))
            throw new Exception("Person inspection lost the active service, wallet or purchase quote.");
        await CaptureManagementView("management-shopper");
        _peopleDialog.Hide();
        ClearEntitySelection(); SelectedId = shop; Refresh();
        var view = Session.PresentationFor(shop);
        if (view.Capacity != 18) throw new Exception("Convenience Store should admit 18 customers.");
        if (view.VisitorsInside != Session.People.Count(p => p.RoomId == shop && p.Activity is PersonActivity.BeingServed or PersonActivity.Visiting)
            || _propertyMetrics[0].Value.Text != $"{view.VisitorsInside + view.OutsideQueue} / {view.Capacity}"
            || !_propertySignals.Text.Contains($"{Session.RetailQueueCount(shop)} waiting outside"))
            throw new Exception("Shop inspection lost the checkout or queue count.");
        ShowPropertyTab(1);
        if (!_propertyAlternate.Text.Contains("serving") || !_propertyAlternate.Text.Contains($"#{accepted.PersonId}"))
            throw new Exception("Shop people tab omitted a customer in service.");
        ShowPropertyTab(0);
        SetStatus("Preview an offering. Accepted orders keep their original terms.");
        OpenSelectedFacility(); RefreshFacilityLiveState();
        if (!BlocksWorldInput || !_facilityLiveText.Text.Contains("PURCHASES") || !_facilityLiveText.Text.Contains("LIFETIME OPERATING LEDGER"))
            throw new Exception("Retail inspector is missing actual purchase and ledger state or input isolation.");
        var gifts = Array.FindIndex(_rules.ProductsForFacility("shop").ToArray(), p => p.Id == "shop-gifts");
        _offeringSelect.Select(gifts); _offeringSelect.EmitSignal(OptionButton.SignalName.ItemSelected, (long)gifts);
        await CaptureManagementView("retail-offering");
        if (Session.Serialize() != before) throw new Exception("Offering preview mutated paused state.");
        _offeringApply.EmitSignal(BaseButton.SignalName.Pressed);
        if (Session.ProductForRoom(shop)?.Id != "shop-gifts" || Session.OperationFor(shop)!.PriceMinor != Session.ProductSuggestedPrice(shop)
            || Session.RetailOrders.Single(o => o.Id == accepted.Id) != accepted)
            throw new Exception("Offering control failed to apply future terms or changed an accepted quote.");
        var checkpoint = Session.Serialize();
        Session = GameSession.Deserialize(Catalog, _rules, _locations, checkpoint);
        if (Session.Serialize() != checkpoint) throw new Exception("Retail UI checkpoint did not retain exact accepted terms, selection and demand cursors.");
        Session.Advance(checked((int)(accepted.CompletesAt - Session.Tick + 1))); Refresh(); RefreshFacilityLiveState();
        var receipt = World.Ledger.Where(e => e.Category == "Sales.Shop" && e.Description.Contains($"customer #{accepted.PersonId}:")).ToArray();
        if (receipt.Length != 1 || receipt[0].AmountMinor != accepted.AgreedPriceMinor
            || Session.RetailOrders.Single(o => o.Id == accepted.Id).Status != FoodOrderStatus.Completed)
            throw new Exception("Retail service did not complete exactly once at its original quote after loading.");
        var scroll = _facility.GetChildren().OfType<ScrollContainer>().Single();
        scroll.ScrollVertical = 370;
        before = Session.Serialize(); await CaptureManagementView("retail-purchases");
        if (Session.Serialize() != before) throw new Exception("Purchase inspection changed paused state.");
        scroll.ScrollVertical = 0; _facility.Hide();
        for (var second = 0; second < 7200 && !Session.RetailOrders.Any(o => o.Status == FoodOrderStatus.Serving); second++) Session.Step();
        var unpaid = Session.RetailOrders.FirstOrDefault(o => o.Status == FoodOrderStatus.Serving)
            ?? throw new Exception("Shop did not accept another customer for closure check.");
        OpenSelectedFacility(); _facilityOpen!.ButtonPressed = false;
        if (Session.OperationFor(shop)!.Open || Session.RetailOrders.Single(o => o.Id == unpaid.Id).Status != FoodOrderStatus.Abandoned
            || World.Ledger.Any(e => e.Category == "Sales.Shop" && e.Description.Contains($"customer #{unpaid.PersonId}:")))
            throw new Exception("Closing through the inspector did not cancel unpaid service without a sale.");
        _facility.Hide(); SelectedId = cafe; OpenSelectedFacility();
        var lunch = Array.FindIndex(_rules.ProductsForFacility("cafe").ToArray(), p => p.Id == "cafe-lunch");
        _offeringSelect.Select(lunch); _offeringSelect.EmitSignal(OptionButton.SignalName.ItemSelected, (long)lunch);
        _offeringApply.EmitSignal(BaseButton.SignalName.Pressed);
        if (Session.ProductForRoom(cafe)?.Id != "cafe-lunch" || Session.ProductServiceSeconds(cafe) != 270
            || Session.OperationFor(cafe)!.PriceMinor != 2700) throw new Exception("Café menu command did not apply its data-defined terms.");
        before = Session.Serialize(); await CaptureManagementView("retail-cafe");
        if (Session.Serialize() != before) throw new Exception("Café inspection changed paused state.");
        _facility.Hide(); await CaptureManagementView("retail-cutaway");
        GD.Print("RETAIL_SMOKE_PASS: offering preview is pure; café/shop controls apply future terms; accepted service survives menu changes and save/load; completed receipt is exact; closure cancels unpaid service; inspector uses actual orders and ledger.");
    }
}
