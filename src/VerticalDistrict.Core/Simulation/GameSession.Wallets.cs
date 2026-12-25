namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    private readonly SortedDictionary<long, PersonalWallet> _wallets = new();
    private WalletTuning? _savedTuning;
    private WalletTuning CurrentTuning => _savedTuning ?? Rules.Wallets;
    public long? WalletBalance(long personId) => _wallets.GetValueOrDefault(personId)?.BalanceMinor;

    public long BankSavings(long personId) => _wallets.GetValueOrDefault(personId)?.SavingsMinor ?? 0;

    // Keep the transfer entirely inside the customer's accounts. A second visit
    // releases the deposit. Only the separately settled branch fee reaches the tower.
    private void TransferSavings(long id)
    {
        if (!RetainsWallet(id)) return;
        var w = _wallets[id];
        long deposit = w.SavingsMinor > 0 ? -w.SavingsMinor : Math.Min(1_000, w.BalanceMinor / 4);
        _wallets[id] = w with { SavingsMinor = w.SavingsMinor + deposit, BalanceMinor = w.BalanceMinor - deposit };
    }

    // These are externally funded household/company commitments, separate from a member's pocket money.
    private bool CanAffordContract(string model, long priceMinor) => model switch
    {
        "Home" => priceMinor <= CurrentTuning.HouseholdRentLimitMinor,
        "Office" => priceMinor <= CurrentTuning.CompanyRentLimitMinor,
        "Condo" => priceMinor <= CurrentTuning.PurchaseLimitMinor,
        _ => true
    };
    private long Funds(string role) => role switch
    {
        "Guest" => CurrentTuning.GuestBudgetMinor,
        "Worker" => CurrentTuning.WorkerAllowanceMinor,
        "Resident" or "Owner" => CurrentTuning.ResidentAllowanceMinor,
        _ => CurrentTuning.VisitorBudgetMinor
    };

    private bool RetainsWallet(long id) =>
        TenantForPerson(id)?.Status is TenancyStatus.Active or TenancyStatus.Notice
        || OwnershipForResident(id)?.Status is CondoOwnershipStatus.PendingSale or CondoOwnershipStatus.Owned;

    // The person's only outstanding reservation is the hold. A second destination cannot
    // use these funds. Cancelling the order/booking releases it without a treasury entry.
    private long CommittedFunds(long id)
    {
        long held = VisitCommitment(id);
        if (BookingForPerson(id) is { Status: HotelBookingStatus.CheckedIn } b && b.PersonId == id)
            held += checked(b.AgreedNightlyPriceMinor * b.Nights - b.ChargedMinor);
        return held;
    }

    private long VisitCommitment(long id)
    {
        if (HotelTrayFor(id) is { } tray) return tray.PriceMinor;
        if (_serviceVisits.TryGetValue(id, out var request)) return request.Cancelled ? 0 : request.PriceMinor;
        if (_visits.TryGetValue(id, out var visit) && visit.Receipt == null) return visit.PriceMinor;
        if (FoodForPerson(id) is { Status: FoodOrderStatus.Traveling or FoodOrderStatus.Browsing or FoodOrderStatus.Queued or FoodOrderStatus.Serving } order)
            return checked(order.AgreedPriceMinor + (_wallets.GetValueOrDefault(id)?.AdmissionQuoteMinor ?? 0));
        if (BookingForPerson(id) is { Status: HotelBookingStatus.Reserved } booking && booking.PersonId == id)
            return checked(booking.AgreedNightlyPriceMinor * booking.Nights);
        return _wallets.GetValueOrDefault(id)?.AdmissionQuoteMinor ?? 0;
    }

    public bool AffordableForVisitor(long roomId) =>
        Room(roomId) is { } room && _operations.ContainsKey(roomId) && CanAffordVisit(_nextPersonId, room);

    private bool CanAffordVisit(long personId, RoomInstance room)
    {
        var rule = Rules.For(room.DefinitionId)!;
        if (rule.Model is not ("Food" or "Shop" or "Hotel" or "Parking" or "Cinema" or "Event" or "Leisure" or "LocalLeisure")) return true;
        var price = _operations[room.Id].PriceMinor;
        long budget = _wallets.TryGetValue(personId, out var wallet)
            ? wallet.BalanceMinor - CommittedFunds(personId) : Funds(rule.Model == "Hotel" ? "Guest" : "Customer");
        return budget >= 0 && price <= (rule.Model == "Hotel" ? budget / rule.StayDays : budget);
    }

    private void OpenWallet(long personId, RoomInstance room)
    {
        if (_wallets.ContainsKey(personId)) return;
        var funds = Funds(_people[personId].Role);
        long? quote = Rules.For(room.DefinitionId)!.Model is "Cinema" or "Event" or "Parking" or "LocalLeisure"
            ? _operations[room.Id].PriceMinor : null;
        _wallets.Add(personId, new(personId, Day, funds, funds, quote, []));
    }
    private void CloseWallet(long personId)
    {
        if (!RetainsWallet(personId)) _wallets.Remove(personId);
    }
    private void UpdateWallets()
    {
        if (Minute == 0) TrimShoppingHistory();
        foreach (var wallet in _wallets.Values.ToArray())
        {
            long id = wallet.PersonId;
            if (!_people.ContainsKey(id) && !RetainsWallet(id)) { _wallets.Remove(id); continue; }
            if (wallet.IssuedDay == Day || !RetainsWallet(id)) continue;
            string role = TenantForPerson(id)?.Kind == "Office" ? "Worker" : "Resident";
            long funds = Funds(role);
            _wallets[id] = new(id, Day, funds + wallet.SavingsMinor, funds, null, []) { SavingsMinor = wallet.SavingsMinor };
        }
    }

    private bool PayAdmission(PersonState person, long roomId, string category, string description)
    {
        if (!_wallets.TryGetValue(person.Id, out var wallet) || wallet.AdmissionQuoteMinor is not { } quote) return false;
        return PayFromWallet(person.Id, new(roomId, quote, category, description));
    }

    private bool PayOrder(FoodOrder order, BusinessRule rule)
    {
        bool food = rule.Model == "Food";
        if (CounterStock(order.RoomId) == 0) return false;
        // Buy ingredients/goods at a fraction of the accepted product's catalogue price.
        // Markdowns and giveaways still consume materials. Round up to a whole cent.
        long reference = Rules.ProductFor(order.ProductId)!.PriceFor(rule);
        int percent = food ? CurrentTuning.IngredientsPercent : rule.Id == "shop" ? CurrentTuning.GoodsPercent :
            World.Catalog.Get(rule.Id).Shop!.GoodsPercent;
        long cost = checked((reference * percent + 99) / 100);
        bool paid = PayFromWallet(order.PersonId,
            new(order.RoomId, order.AgreedPriceMinor, "Sales." + rule.Model,
                $"Order #{order.Id}, customer #{order.PersonId}: {order.ProductId} {rule.Model.ToLowerInvariant()} service completed at the agreed price."),
            new(order.RoomId, -cost, food ? "Operations.Ingredients" : "Operations.Goods",
                $"Order #{order.Id}, {order.ProductId} materials for completed service."));
        if (paid && _counterStock.TryGetValue(order.RoomId, out int units))
        {
            _counterStock[order.RoomId] = units - 1;
            if (units == 1) _presentations?.OperationChanged(order.RoomId, true);
        }
        if (paid && order.Id % 6 == 0 && _facilities.Values.Any(f => f.DefinitionId == "recycling-center"))
            BufferOrder(order.RoomId, ServiceTaskKind.Recycling);
        if (paid && !food) RememberPurchase(order.PersonId, order.ProductId, order.AgreedPriceMinor, Tick);
        return paid;
    }

    private bool PayFromWallet(long id, FinancialPosting receipt, FinancialPosting? materials = null)
    {
        if (!_wallets.TryGetValue(id, out var wallet) || receipt.Amount < 0 || wallet.BalanceMinor < receipt.Amount) return false;
        long sequence = (long)World.Ledger.Count + 1;
        if (!PostBatch(materials == null ? [receipt] : [receipt, materials])) return false;
        DebitWallet(id, sequence, receipt.Amount, keepParkingFee: materials != null);
        return true;
    }
    private void DebitWallet(long id, long sequence, long amount, bool keepParkingFee = false)
    {
        var wallet = _wallets[id];
        _wallets[id] = wallet with { BalanceMinor = wallet.BalanceMinor - amount,
            AdmissionQuoteMinor = keepParkingFee ? wallet.AdmissionQuoteMinor : null, Receipts = [.. wallet.Receipts, sequence] };
    }

    private WalletSnapshot CaptureWallets() => new(CurrentTuning,
        _wallets.Values.Where(wallet => _people.ContainsKey(wallet.PersonId) || RetainsWallet(wallet.PersonId))
            .Select(wallet => wallet with { Receipts = wallet.Receipts.ToArray() }).ToArray());

    private bool NeedsAdmissionQuote(PersonState? person)
    {
        if (person == null || person.IsDisplaced || Room(AssignmentRoom(person)) is not { } target) return false;
        return Rules.For(target.DefinitionId)?.Model switch
        {
            "Parking" => _outings.ContainsKey(person.Id) || person.Activity is PersonActivity.Arriving or PersonActivity.Visiting,
            "Cinema" or "Event" or "LocalLeisure" => person.Activity == PersonActivity.Arriving,
            _ => false
        };
    }

    private void RestoreWallets(WalletSnapshot? saved)
    {
        if (saved == null)
        {
            // Before wallets, contracted quotes were already binding. Fund just those
            // commitments when they exceed the new cap. Never post a legacy payment again.
            foreach (var person in _people.Values.Where(p => p.Role != "Staff"))
            {
                var id = person.Id;
                long? pending = null;
                if (NeedsAdmissionQuote(person))
                    pending = _operations[person.RoomId].PriceMinor;
                long funds = Math.Max(Funds(person.Role), Math.Max(pending ?? 0, CommittedFunds(id)));
                _wallets.Add(id, new(id, Day, funds, funds, pending, []));
            }
            return;
        }
        Require(saved.Tuning != null && saved.Tuning.IsValid() && saved.Accounts != null, "Missing or invalid personal budget settings.");
        _savedTuning = saved.Tuning;
        foreach (var wallet in saved.Accounts)
        {
            Require(wallet != null && wallet.PersonId > 0 && wallet.PersonId < _nextPersonId && wallet.Receipts != null
                && (wallet.Dining == null || wallet.Dining.Day > 0 && wallet.Dining.Day <= Day)
                && wallet.IssuedDay > 0 && wallet.IssuedDay <= Day && wallet.SavingsMinor is >= 0 and <= 1000 && wallet.IssuedMinor is >= 0 and <= 3_000_001_000
                && wallet.BalanceMinor >= 0 && wallet.BalanceMinor <= wallet.IssuedMinor && _wallets.TryAdd(wallet.PersonId, wallet),
                "Invalid personal wallet or duplicate person.");
            long id = wallet.PersonId;
            var person = _people.GetValueOrDefault(id);
            Require(person != null ? person.Role != "Staff" : RetainsWallet(id), "Personal wallet has no guest or household assignment.");
            string role = person?.Role ?? (TenantForPerson(id)?.Kind == "Office" ? "Worker" : "Resident");
            Require(!NeedsAdmissionQuote(person) || wallet.AdmissionQuoteMinor.HasValue, "Missing funded admission quote.");
            Require(wallet.AdmissionQuoteMinor is null || role is "Driver" or "Audience" or "Attendee" or "Tourist"
                && wallet.AdmissionQuoteMinor is >= 0 and <= 100_000_000, "Invalid admission quote.");
            Require(wallet.BalanceMinor >= CommittedFunds(id), "A reserved visit exceeds the person's remaining budget.");
            long balance = wallet.IssuedMinor, last = 0;
            foreach (long seq in wallet.Receipts)
            {
                Require(seq > last && seq <= World.Ledger.Count, "Invalid or repeated wallet receipt.");
                var entry = World.Ledger[(int)seq - 1];
                Require(entry.AmountMinor >= 0 && entry.AmountMinor <= balance &&
                    entry.Category is "Sales.Shop" or "Sales.Food" or "Sales.Hotel" or "Sales.Event" or "Sales.Cinema" or "Sales.Leisure" or "Sales.Services" or "Parking.Departure"
                    && (entry.Description.Contains($"#{id}:", StringComparison.Ordinal) || entry.Description.EndsWith($"#{id}.", StringComparison.Ordinal)),
                    "Wallet payment has no matching person or receipt.");
                balance -= entry.AmountMinor;
                last = seq;
            }
            Require(balance == wallet.BalanceMinor + wallet.SavingsMinor, "Wallet balance does not match the recorded payments.");
        }
        Require(_people.Values.All(p => p.Role == "Staff" || _wallets.ContainsKey(p.Id)), "An admitted visitor has no wallet.");
    }
}
