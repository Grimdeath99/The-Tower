using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

public static partial class Program
{
    private static void RegisterOfficeOffers(Action<string, Action> test)
    {
        test("Office offers: strict dollar parsing and exact minor units", OfficeOfferAmounts);
        test("Office offers: standard offices and every registered suite have one editable row", OfficeOfferRegistry);
        test("Office offers: three law firms, mixed occupancy and a neighboring engineering firm", OfficeOfferScope);
        test("Office offers: percentage-only rent migrates once", OfficeOfferMigration);
        test("Office offers: stale and cross-tower proposals are atomic", OfficeOfferStale);
        test("Office offers: rent-free signatures, rejected prospects and listing timers", OfficeOfferSearch);
    }

    private static void OfficeOfferAmounts()
    {
        foreach (var (text, cents) in new (string, long)[]
        {
            ("0", 0), ("$0.00", 0), ("625", 62_500), ("$1,250", 125_000), ("4.5", 450),
            ("625.03", 62_503), ("90071992547409.93", 9_007_199_254_740_993),
            ("$92,233,720,368,547,758.07", long.MaxValue)
        })
            Check(GameSession.TryParseOfficeRent(text, out long amount) && amount == cents, $"Lost digits in '{text}'.");
        foreach (var text in new[] { "", "  ", "$", "-1", "$-1", "3,2", "1,23,000", "12,,500", "1234,567",
            "4.567", "1.2.3", "$$1", "1e2", "NaN", "92233720368547758.08", new string('9', 90) })
            Check(!GameSession.TryParseOfficeRent(text, out _), $"Invalid rent '{text}' accepted.");
        Check(GameSession.OfficePreset(16_200, 80) == 13_000 && GameSession.OfficePreset(16_200, 120) == 19_400,
            "Old rounded whole-suite prices changed.");
    }

    private static void OfficeOfferRegistry()
    {
        foreach (var d in Catalog.Definitions.Where(d => d.Operations.Model == "Office"))
        {
            var g = new GameSession(Catalog, Rules, Locations, d.Local?.OriginId ?? "tokyo", sandbox: true);
            Succeed(g.BuildLobby(0, 0, 4, 1));
            for (int level = 1; level < d.Height; level++)
            {
                Succeed(g.BuildFloorSpan(level, 0, 32));
                Succeed(g.Transport.BuildStair(level - 1, 5, Rules.StairCostMinor));
            }
            Succeed(g.ValidateRoom(d.Id, 8, 0));
            Check(g.OfficeOffers().Count == 0, "A placement preview became an office listing.");
            long room = Build(g, d.Id, 8, 0);
            var offers = g.OfficeOffers();
            var row = offers.Single();
            Check(row.RoomId == room && row.DefinitionId == d.Id && row.Editable && !row.IsLeased &&
                row.SignedMinor == null && row.BaseMinor == Rules.For(d.Id)!.PriceMinor && row.AskingMinor == row.BaseMinor,
                $"Expected one vacant listing for {d.Id}.");
            Succeed(g.ApplyOfficeOffer(offers, room, long.MaxValue, false));
            var loaded = Restore(g);
            Check(loaded.OfficeOffers().Single().AskingMinor == long.MaxValue &&
                loaded.OfficeProspect(room, long.MaxValue).Chance == 0 && loaded.Serialize() == g.Serialize(),
                $"A large offer overflowed or was rounded for {d.Id}.");
        }
    }

    private static void OfficeOfferScope()
    {
        const string law = "office-legal-duplex";
        var g = new GameSession(Catalog, Rules, Locations, sandbox: true);
        Succeed(g.BuildLobby(0, 0, 4, 1));
        Succeed(g.BuildFloorSpan(1, 0, 72));
        Succeed(g.Transport.BuildStair(0, 5, Rules.StairCostMinor));
        long a = Build(g, law, 8, 0), b = Build(g, law, 20, 0);
        Succeed(g.SetOfficeAsk(b, 80));
        g.Advance(14 * 3600);
        long c = Build(g, law, 32, 0), neighbor = Build(g, "office-engineering", 44, 0);
        g.Advance(3600);
        var before = g.OfficeOffers();
        Check(before.Select(o => o.RoomId).SequenceEqual([b, a, neighbor, c]) &&
            before.Take(2).All(o => o.IsLeased) && before.Skip(2).All(o => !o.IsLeased),
            "Expected leased suites first, then vacant offices in prospect order.");
        var signed = before.Take(2).Select(o => (o.TenantId, o.Company, o.DueTick, o.SignedMinor)).ToArray();
        long other = g.OperationFor(neighbor)!.PriceMinor;
        long original = Rules.For(law)!.PriceMinor;
        Succeed(g.ApplyOfficeOffer(before, a, 62_500, false));
        Check(g.OfficeFor(a)?.AskingMinor == 62_500 && g.OfficeFor(b)?.AskingMinor == before[0].AskingMinor &&
            g.OfficeFor(c)?.AskingMinor == original, "A single-office edit changed another listing.");
        var due = g.OfficeProspect(c, 62_500).DueTick;
        var result = g.ApplyOfficeOffer(g.OfficeOffers(), a, 62_500, true);
        Succeed(result);
        Check(result.Message.Contains("$625") && result.Message.Contains("3 offices"),
            "Confirmation omitted the daily rate or total number of matching suites.");
        var after = g.OfficeOffers();
        Check(after.Where(o => o.DefinitionId == law).All(o => o.AskingMinor == 62_500 && o.BaseMinor == original) &&
            g.OperationFor(neighbor)!.PriceMinor == other && after.Single(o => o.RoomId == c).DueTick == due &&
            after.Take(2).Select(o => (o.TenantId, o.Company, o.DueTick, o.SignedMinor)).SequenceEqual(signed),
            "Bulk edit changed a contract, a listing timer or another duplex type.");
        string saved = g.Serialize();
        Succeed(g.ApplyOfficeOffer(after, a, 62_500, true));
        Check(g.Serialize() == saved && Restore(g).Serialize() == saved, "A repeated offer or reload changed the simulation.");
        long next = Build(g, law, 56, 0);
        Check(g.OperationFor(next)?.PriceMinor == original, "An earlier bulk offer became a construction default.");
    }

    private static void OfficeOfferMigration()
    {
        var (game, a, b) = TwoSuites();
        var legacy = JsonNode.Parse(game.Serialize())!.AsObject();
        var rows = legacy["operations"]!.AsArray().OfType<JsonObject>();
        foreach (var row in rows.Where(row => row["roomId"]!.GetValue<long>() == a))
        {
            row.Remove("priceMinor");
            row["askingPercent"] = 80;
        }
        var migrated = GameSession.Deserialize(Catalog, Rules, Locations, legacy.ToJsonString());
        Check(migrated.OperationFor(a)!.PriceMinor == 13_000 && migrated.OperationFor(b)!.PriceMinor == 16_200 &&
            !migrated.Serialize().Contains("askingPercent"), "Legacy $162 at 80% should round once to $130.");
        Succeed(migrated.SetPrice(a, 13_001));
        Check(Restore(migrated).OperationFor(a)!.PriceMinor == 13_001,"Reload reapplied an old tier.");
    }

    private static void OfficeOfferStale()
    {
        var (g, a, b) = TwoSuites();
        var initial = g.OfficeOffers();
        void Reject(GameSession game, IReadOnlyList<OfficeOffer> snapshot, long price)
        {
            string saved = game.Serialize();
            Check(!game.ApplyOfficeOffer(snapshot, a, price, true).Success && game.Serialize() == saved,
                "Invalid bulk edit partially committed.");
        }
        Reject(g, initial, -1);
        Reject(Restore(g), initial, 13_456);
        Succeed(g.SetPrice(b, 14_321));
        Reject(g, initial, 13_456);
        var amended = g.OfficeOffers();
        Succeed(g.DemolishRoom(b));
        Build(g, "office-open-plan", 16, 0);
        Reject(g, amended, 13_456);
        var replaced = g.OfficeOffers();
        Build(g, "office-open-plan", 24, 0);
        Reject(g, replaced, 13_456);
    }

    private static void OfficeOfferSearch()
    {
        var (g, a, b) = TwoSuites();
        g.Advance(1800);
        var pending = g.OfficeOffers();
        var free = g.OfficeProspect(a, 0);
        Check(free.Chance == 100 && free.DueTick == 3600 && g.OfficeProspect(a, 13_000).DueTick == 7200 &&
            g.OfficeProspect(a, 16_200).DueTick == 14400 && g.OfficeProspect(a, 19_400).DueTick == 28800 &&
            g.OfficeProspect(a, 17_800).DueTick is > 14400 and < 28800,
            "Listing preview lost elapsed time or the continuous search curve.");
        Succeed(g.ApplyOfficeOffer(pending, a, 0, false));
        Succeed(g.ApplyOfficeOffer(g.OfficeOffers(), b, 32_400, false));
        var high = g.OfficeProspect(b, 32_400);
        Check(high.Chance == 0 && high.DueTick > 28_800 && high.DueTick <= 144_000, "Unlimited or impossible search timer.");
        g.Advance(1799);
        Check(g.TenantFor(a) == null, "Free listing signed retroactively.");
        g.Step();
        Check(g.OfficeSummary() is { Leased: 1, LeasedArea: 8, RentMinor: 0 } &&
            g.OfficeOffers().Single(o => o.RoomId == a) is { IsLeased: true, SignedMinor: 0 } &&
            g.ManagedRoom(a)?.State == "Leased", "Free agreement counted as a vacancy.");
        // A non-trivial probability must consume the same random draw after loading.
        var market = Restore(g);
        Succeed(market.ApplyOfficeOffer(market.OfficeOffers(), b, 24_300, false));
        var quote = market.OfficeProspect(b, 24_300);
        Check(quote.Chance is > 0 and < 100, "A midrange prospect needs a genuine signing decision.");
        market.Advance(checked((int)(quote.DueTick - market.Tick)) - 1);
        var replay = Restore(market);
        market.Step();
        replay.Step();
        Check(market.Serialize() == replay.Serialize() && market.OfficeOffers().Single(o => o.RoomId == b).DueTick > market.Tick,
            "A prospect decision changed or failed to reschedule across reload.");
        g.Advance(checked((int)(high.DueTick - g.Tick)) - 1);
        var loaded = Restore(g);
        g.Step();
        loaded.Step();
        Check(g.Serialize() == loaded.Serialize() && g.TenantFor(b) == null &&
            g.OfficeProspect(b, 32_400).DueTick > high.DueTick && g.OfficeSummary().RentMinor == 0,
            "A rejected prospect did not restart the search or a free lease earned rent.");
    }

    // Fork the existing seven-day commute fixture to compare the same employer across both decisions.
    private static void CheckOfficeOfferBoundary(GameSession g, long room)
    {
        var tenant = g.TenantFor(room)!;
        long original = tenant.AgreedRentMinor * 7;
        long due = g.OfficeOffers().Single().DueTick;
        Check(due == g.Tick + 60, "Expected exactly one minute left on the signed lease.");
        var early = Restore(g);
        Succeed(early.EndTenancy(room));
        Check(early.OfficeFor(room)!.RentMinor == original - (tenant.AgreedRentMinor + 1439) / 1440,
            "The final minute of the old term was already paid.");
        foreach (long ask in new long[] { 12_345, 32_400 })
        {
            bool accept = ask == 12_345;
            var live = Restore(g);
            var opinion = live.OfficeProspect(room, ask);
            Check(opinion.DueTick == due && (accept ? opinion.Chance > 0 : opinion.Chance == 0),
                "A custom renewal produced the wrong due date or probability.");
            Succeed(live.ApplyOfficeOffer(live.OfficeOffers(), room, ask, false));
            var replay = Restore(live);
            live.Advance(59);
            Check(live.TenantFor(room)?.AgreedRentMinor == tenant.AgreedRentMinor &&
                live.OfficeFor(room)!.AskingMinor == ask, "A pending offer replaced signed rent too soon.");
            live.Step();
            replay.Advance(60);
            Check(live.Serialize() == replay.Serialize() && live.OfficeFor(room)!.RentMinor == original,
                "The old price was not settled exactly once at the decision boundary.");
            if (accept)
            {
                var renewed = live.TenantFor(room)!;
                Check(renewed.Id == tenant.Id && renewed.CompanyId == tenant.CompanyId &&
                    renewed.AgreedRentMinor == ask && renewed.RenewalDay == tenant.RenewalDay + 7 &&
                    renewed.MemberIds.SequenceEqual(tenant.MemberIds), "Renewal changed employer, amount, staff or term.");
            }
            else Check(live.TenantFor(room)?.Status == TenancyStatus.Departing,
                "A guaranteed rejection bypassed the physical departure.");
            replay = Restore(live);
            live.Advance(60);
            replay.Advance(60);
            // Settle the one minute of unposted income without waiting for the next hourly bill.
            if (accept) { Succeed(live.EndTenancy(room)); Succeed(replay.EndTenancy(room)); }
            Check(live.Serialize() == replay.Serialize() &&
                live.OfficeFor(room)!.RentMinor == original + (accept ? ask / 1440 : 0),
                "First minute after renewal used the wrong price or duplicated rent after reload.");
        }
    }
}
