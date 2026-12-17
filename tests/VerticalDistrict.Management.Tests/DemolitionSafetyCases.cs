using VerticalDistrict.Core.Simulation;

public static partial class Program
{
    private static void RegisterDemolitionSafetyCases(Action<string, Action> test)
    {
        static void ExpectBlocked(GameSession game, long id, string reason, RoomDemolitionQuote? previous = null)
        {
            var before = game.Serialize();
            var quote = game.QuoteDemolition(id);
            Check(!quote.Check.Success && !quote.NeedsConfirmation && quote.NetMinor == 0
                && quote.Check.Message.Contains(reason, StringComparison.OrdinalIgnoreCase),
                $"Expected a '{reason}' blocker, got '{quote.Check.Message}'.");
            Check(!game.DemolishRoom(id).Success && !game.DemolishRoom(id, quote).Success
                && (previous == null || !game.DemolishRoom(id, previous).Success), "Consent bypassed a demolition blocker.");
            Check(before == game.Serialize(), "A rejected demolition changed saved state.");
        }

        test("Demolition safety: leased residents leave from home and no new rent is billed", () =>
        {
            var (game, room) = TenantTower("studio");
            Until(game, () => game.Occupancy(room) == Rules.For("studio")!.Capacity, 12 * 3600, "Household never arrived.");
            var tenant = game.TenantFor(room)!;
            var positions = tenant.MemberIds.ToDictionary(id => id, id => game.Transport.JourneyFor(id)!);
            var quote = game.QuoteDemolition(room);
            Check(quote.Check.Success && quote.NeedsConfirmation && quote.Detail.Contains($"lease #{tenant.Id}"),
                "The preview did not identify a live residential lease.");
            Succeed(game.DemolishRoom(room, quote));
            Check(game.TenantFor(room) == null && game.ContractedOccupancy(room) == 0 && game.ReservedCapacity(room) == 0,
                "A demolished home retained its rental agreement or capacity.");
            var loaded = Restore(game);
            Check(loaded.Serialize() == game.Serialize(), "Displaced residents changed on load.");
            foreach (var (id, start) in positions)
            {
                var person = loaded.People.Single(p => p.Id == id);
                var exit = loaded.Transport.JourneyFor(id)!;
                Check(person.Role == "Resident" && person.Activity == PersonActivity.Leaving && person.DisplacedFromRoomId == room
                    && exit.DrawFloor == start.DrawFloor && exit.X == start.X && exit.DestinationFloor == 0,
                    "A displaced resident lost their role, moved instantly or failed to start leaving.");
            }
            Until(loaded, () => tenant.MemberIds.All(id => loaded.Transport.JourneyFor(id) == null), 1800, "Residents never exited.");
            loaded.Advance((int)(loaded.Billing.NextDueTick - loaded.Tick));
            Check(loaded.Billing.LastSettledDay == 1 && loaded.World.Ledger.All(e => e.EntityId != room || e.Category != "Lease.Home"),
                "The demolished home generated rent at midnight.");
        });

        test("Demolition safety: losing the only public exit invalidates a confirmed quote without moving anyone", () =>
        {
            var (game, room) = TenantTower("office");
            Until(game, () => game.Occupancy(room) == Rules.For("office")!.Capacity, 3600, "Workers never arrived.");
            var quote = game.QuoteDemolition(room);
            Check(quote.Check.Success && quote.NeedsConfirmation, "A staffed office did not permit confirmed removal.");
            Succeed(game.Transport.SetBankOutOfService(1, true));
            ExpectBlocked(game, room, "public route", quote);
            Succeed(game.Transport.SetBankOutOfService(1, false));
            Succeed(game.DemolishRoom(room, game.QuoteDemolition(room)));
        });

        static (GameSession Game, long Room, CondoOwnership Deed) SoldUnit()
        {
            var (game, room) = TenantTower("condo");
            Until(game, () => game.OwnershipFor(room)?.Status == CondoOwnershipStatus.Owned
                && game.Occupancy(room) == Rules.For("condo")!.Capacity, 14 * 3600, "Condo sale never completed.");
            return (game, room, game.OwnershipFor(room)!);
        }

        test("Demolition safety: condo salvage cannot fund an unaffordable buyback", () =>
        {
            var (game, room, deed) = SoldUnit();
            Succeed(game.World.ApplyOperatingTransaction(deed.AgreedPriceMinor - 1 - game.World.CashMinor, game.Tick,
                "Fixture.Cash", null, "Leave the owner repayment one cent short."));
            ExpectBlocked(game, room, "insufficient cash");
            var before = game.Serialize();
            Check(!game.BuyBackCondo(room).Success && before == game.Serialize(), "Unfunded repayment changed ownership or money.");
        });

        test("Demolition safety: sold units require a separate buyback and physical departure before salvage", () =>
        {
            var (game, room, deed) = SoldUnit();
            var owned = game.Serialize();
            Check(!game.SetPrice(room, 0).Success && game.Serialize() == owned, "A sold home allowed a listing change.");
            ExpectBlocked(game, room, FormattableString.Invariant($"${deed.AgreedPriceMinor / 100m:N2}"));
            var cash = game.World.CashMinor;
            Succeed(game.BuyBackCondo(room));
            ExpectBlocked(game, room, "leave");
            Until(game, () => game.OwnershipFor(room) == null, 1800, "Reacquired unit never cleared.");
            var quote = game.QuoteDemolition(room);
            Check(quote.Check.Success && !quote.NeedsConfirmation && quote.SalvageMinor > 0, "Vacated unit was still encumbered.");
            Succeed(game.DemolishRoom(room, quote));
            var loaded = Restore(game);
            Check(loaded.World.CashMinor == cash - deed.AgreedPriceMinor + quote.SalvageMinor
                && loaded.World.Ledger.Single(e => e.Category == "Condo.Buyback").AmountMinor == -deed.AgreedPriceMinor
                && loaded.World.Ledger.Single(e => e.Category == "Demolition.Room").AmountMinor == quote.SalvageMinor
                && loaded.Ownerships.Single(o => o.Id == deed.Id).Status == CondoOwnershipStatus.Reacquired,
                "Condo repayment, salvage or historic ownership failed to reconcile.");
        });

        test("Demolition safety: a pending wage invoice blocks removal until its original charges settle", () =>
        {
            var game = NewGame();
            Build(game, "lobby", 0, 0);
            Build(game, "studio", 6, 0);
            var cafe = Build(game, "cafe", 10, 0);
            Succeed(game.SetOpen(cafe, false));
            game.Advance((int)(game.Billing.NextDueTick - game.Tick - 1));
            var quote = game.QuoteDemolition(cafe);
            Check(quote.Check.Success, "Cafe already blocked before midnight.");
            // The occupied home's rent exceeds the supported balance and defers the entire invoice.
            var excess = long.MaxValue - game.World.CashMinor;
            Succeed(game.World.ApplyOperatingTransaction(excess, game.Tick, "Fixture.Cash", null, "Defer midnight settlement."));
            game.Step();
            Succeed(game.World.ApplyOperatingTransaction(-excess, game.Tick, "Fixture.Cash", null, "Allow the next settlement attempt."));
            Check(game.PendingBillingPeriods == 1, "The failed billing period was lost.");
            var wages = game.UpcomingBills.Single(b => b.RoomId == cafe && b.Category == "Operations.Wages").AmountMinor;
            var loaded = Restore(game);
            ExpectBlocked(loaded, cafe, "unpaid billing", quote);
            loaded.Step();
            Check(loaded.PendingBillingPeriods == 0, "The deferred invoice did not settle.");
            Succeed(loaded.DemolishRoom(cafe));
            Check(loaded.World.Ledger.Single(e => e.EntityId == cafe && e.Category == "Operations.Wages").AmountMinor == wages
                && loaded.UpcomingBills.All(b => b.RoomId != cafe), "Removal lost, duplicated or renewed the wage invoice.");
        });
    }
}
