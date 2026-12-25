using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

public static partial class Program
{
    private static void RegisterResidential(Action<string, Action> test)
    {
        test("Residential: compact rental, owner and maisonette share one home per contract and resume exactly", () =>
        {
            var game = new GameSession(Catalog, Rules, Locations, sandbox: true);
            Build(game, "lobby", 0, 0);
            Succeed(game.BuildFloorSpan(1, 0, 20));
            var rental = Build(game, "micro-studio", 7, 0);
            var condo = Build(game, "starter-condo", 10, 0);
            var duplex = Build(game, "compact-maisonette", 14, 0);
            Check(game.PresentationFor(rental).Label == "For rent" && game.PresentationFor(condo).Label == "For sale", "Missing listings.");
            game.Advance(10 * 3600 + 300);
            Check(game.OwnershipFor(condo)?.Status == CondoOwnershipStatus.PendingSale && game.TenantFor(rental)?.MemberIds.Length == 1,
                "A compact household or purchase was not reserved at 18:00.");
            var restored = Restore(game);
            Succeed(game.SetPrice(condo, 1));
            Succeed(restored.SetPrice(condo, 1));
            game.Advance(6 * 3600 - 1); restored.Advance(6 * 3600 - 1);
            Check(game.Serialize() == restored.Serialize() && game.TenantFor(duplex) != null, "Reservation continuation diverged.");
            var midnight = Restore(game);
            midnight.Step(); game.Step();
            Check(game.Serialize() == midnight.Serialize(), "Midnight billing diverged.");
            game = Restore(game);
            game.Advance(120);
            Check(game.World.Ledger.Single(e => e.Category == "Sales.Condo" && e.EntityId == condo).AmountMinor == 1_584_000
                && game.World.Ledger.Single(e => e.Category == "Lease.Home" && e.EntityId == rental).AmountMinor == 33_550
                && game.World.Ledger.Single(e => e.Category == "Lease.Home" && e.EntityId == duplex).AmountMinor == 80_850,
                "A receipt did not use the single agreed whole-home amount.");
            Check(game.PresentationFor(rental).VisitorsInside == 1 && game.CondoStateFor(condo) == CondoAvailability.Owned,
                "Midnight erroneously released a home.");
        });

        test("Residential: two studios use one standard frontage while keeping two leases and budgets", () =>
        {
            var game = NewGame();
            Build(game, "lobby", 0, 0);
            long start = game.World.CashMinor;
            var first = Build(game, "micro-studio", 7, 0);
            var second = Build(game, "micro-studio", 9, 0);
            var standard = Build(game, "studio", 11, 0);
            Check(start - game.World.CashMinor == 3_456_000 && Catalog.Get("micro-studio").Width * 2 == Catalog.Get("studio").Width,
                "Studios must cost 116% of the reference build over the same width.");
            game.Advance(10 * 3600 + 300);
            Check(game.TenantFor(standard)?.MemberIds.Length == 2 && game.TenantFor(first)?.MemberIds.Length == 1
                && game.TenantFor(second) == null, "The couple split up or the same single applicant took a second lease.");
            game.Advance(900);
            Check(game.TenantFor(second)?.MemberIds.Length == 1 && game.RegisteredPopulation == 4 &&
                game.Tenants.SelectMany(t => t.MemberIds).Distinct().Count() == 4, "Household or resident counted twice.");
            game.Advance(45 * 60); // Let the final intake close before testing an empty listing.
            Succeed(game.EndTenancy(second));
            game.Advance(6 * 3600);
            Check(game.World.Ledger.Single(e => e.EntityId == first && e.Category == "Lease.Home").AmountMinor == 33550
                && !game.World.Ledger.Any(e => e.EntityId == second && e.Category == "Lease.Home")
                && game.World.Ledger.Single(e => e.EntityId == standard && e.Category == "Lease.Home").AmountMinor == 55000,
                "A vacant listing was billed or the two leases shared a price.");
        });

        test("Residential: an existing couple moves to four places without splitting, duplicating or repaying", () =>
        {
            var game = new GameSession(Catalog, Rules, Locations, sandbox: true);
            Build(game, "lobby", 0, 0);
            var from = Build(game, "studio", 7, 0);
            game.Advance(30 * 3600);
            var members = game.TenantFor(from)!.MemberIds;
            var budgets = members.Select(game.WalletBalance).ToArray();
            var tooSmall = Build(game, "micro-studio", 11, 0);
            var title = Build(game, "compact-family-condo", 13, 0);
            var other = Build(game, "family-condo", 17, 0);
            var before = game.Serialize();
            Check(!game.MoveHousehold(from, tooSmall).Success && game.PreviewHouseholdMove(from, title).Success
                && game.PreviewHouseholdMove(from, other).Success && before == game.Serialize(), "An invalid move or preview changed the tower.");
            game = Restore(game);
            Succeed(game.MoveHousehold(from, title));
            var amount = Rules.For("compact-family-condo")!.PriceMinor;
            var owned = game.OwnershipFor(title)!;
            Check(owned.ResidentIds.SequenceEqual(members) && members.Select(game.WalletBalance).SequenceEqual(budgets)
                && owned.BuyerBalanceMinor == Rules.Wallets.PurchaseLimitMinor - amount && owned.ReservedMinor == 0
                && game.TenantFor(from) == null && !game.OperationFor(from)!.ContractActive
                && game.RegisteredPopulation == 2 && game.PresentationFor(title).Inside == 0,
                "Moving changed personal funds, identities, registration or the sale debit.");
            var paid = game.Serialize();
            Check(!game.MoveHousehold(from, other).Success && game.Serialize() == paid
                && game.CondoStateFor(other) == CondoAvailability.Available, "A competing offer survived the transfer.");
            var exit = Restore(game);
            Succeed(exit.BuyBackCondo(title));
            Check(Restore(exit).Ownerships.Single(o => o.Id == owned.Id).BuyerBalanceMinor == owned.PurchaseBudgetMinor,
                "A daytime refund or its receipts were lost at save.");
            game = Restore(game);
            Succeed(game.SetOpen(from, false)); Succeed(game.SetOpen(other, false)); Succeed(game.SetOpen(tooSmall, false));
            game.Advance(11 * 3600);
            Check(game.PresentationFor(title).Occupants.Select(p => p.Id).Order().SequenceEqual(members)
                && game.World.Ledger.Count(e => e.Category == "Sales.Condo") == 1
                && game.World.Ledger.Count(e => e.Category == "Lease.Home") == 1 && game.Serialize() == Restore(game).Serialize(),
                "The old lease rebilled, the title resold, or commuters returned to the wrong address.");
        });

        test("Residential: all locations support every layout, aligned stairs and household-specific capacity", () =>
        {
            var homes = Catalog.Definitions.Where(d => d.Local == null && d.Residential != null).ToArray();
            Check(homes.Count(d => d.Operations.Model == "Home") == 16 && homes.Count(d => d.Operations.Model == "Condo") == 17
                && homes.Count(d => d.Height == 2) == 5 && homes.All(d => d.Category == "Homes")
                && Catalog.Get("hotel-room").Residential == null, "Unexpected tenure or hotel membership.");
            foreach (var location in Locations.Locations)
            {
                var game = new GameSession(Catalog, Rules, Locations, location.Id, location.Sites.First().Id, true);
                Build(game, "lobby", 0, 0);
                Succeed(game.BuildFloorSpan(1, 0, 24));
                foreach (var home in homes)
                {
                    Succeed(game.ValidateRoom(home.Id, 10, 0));
                    var rule = Rules.For(home.Id)!;
                    Check(home.Operations.DailyUpkeepMinor == rule.UpkeepMinor && rule.Capacity == home.Operations.Capacity
                        && rule.OpenHour == 0 && rule.CloseHour == 24, "Operating rule does not match the card.");
                }
            }
            CatalogueReject(() => ContentCatalog.Load(CatalogueEdit(root =>
                CatalogueFacility(root, "family-duplex")["residential"]!["levelsBottomFirst"]![1] = "DUSBR")), "family-duplex", "stair");
            CatalogueReject(() => ContentCatalog.Load(CatalogueEdit(root =>
                CatalogueFacility(root, "micro-studio")["residential"]!["levelsBottomFirst"]![0] = "KD")), "micro-studio", "sleeping");
        });

        test("Residential: unaffordable listings stay empty and a reduced ask admits a smaller household", () =>
        {
            var game = new GameSession(Catalog, Rules, Locations, sandbox: true);
            Build(game, "lobby", 0, 0);
            Succeed(game.BuildFloorSpan(1, 0, 20));
            var home = Build(game, "sky-penthouse", 8, 0);
            game.Advance(10 * 3600 + 300);
            Check(game.OwnershipFor(home) == null && game.RegisteredPopulation == 0 && game.DemandExplanation(home).Contains("budget"),
                "Price bypassed the buyer limit.");
            Succeed(game.SetPrice(home, game.HousingBudgetLimit("Condo")));
            game.Advance(900);
            var pending = game.OwnershipFor(home)!;
            Check(pending.ResidentIds.Length == 2 && pending.ReservedMinor == pending.PurchaseBudgetMinor
                && pending.BuyerBalanceMinor == pending.ReservedMinor && !game.World.Ledger.Any(e => e.Category == "Sales.Condo"),
                "A reservation debited the buyer early or matched by bed count.");
            game = Restore(game);
            game.Advance(60);
            Check(game.RegisteredPopulation == 2 && game.OwnershipFor(home)?.BuyerBalanceMinor == 0
                && Restore(game).OwnershipFor(home)!.ResidentIds.SequenceEqual(pending.ResidentIds), "Buyer funds or spare bedrooms were counted twice.");
        });
    }
}
