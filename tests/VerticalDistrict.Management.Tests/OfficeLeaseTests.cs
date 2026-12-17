using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

public static partial class Program
{
    private static void RegisterOfficeLeases(Action<string, Action> test)
    {
        test("Expanded offices: independent listings, frozen leases, closure and exact partial payments", OfficeContracts);
        test("Expanded offices: relocation, renovation, demolition and malformed saves", OfficeTransfers);
        test("Expanded offices: declined renewal, in-flight departures and relisting", OfficeDecline);
        test("Expanded offices: five levels, actual arrivals, markers and one HQ income stream", OfficeHeadquarters);
    }

    private static (GameSession Game, long First, long Next) TwoSuites()
    {
        var g = NewGame();
        Succeed(g.BuildLobby(0, 0, 4, 1));
        long first = Build(g, "office-open-plan", 8, 0);
        long second = Build(g, "office-open-plan", 16, 0);
        return (g, first, second);
    }

    private static void OfficeContracts()
    {
        var (g, a, b) = TwoSuites();
        Check(g.OfficeSummary() is { Suites: 2, Leased: 0, TotalArea: 16, RentMinor: 0 }, "A new office already had revenue.");
        g.Advance(3600);
        Succeed(g.SetOfficeAsk(a, 80));
        Check(g.OfficeFor(a)?.SearchRemainingSeconds == 3600 && !g.SetPrice(a, -1).Success,
            "An ask reset marketing time or a negative price was accepted.");
        g.Advance(3599);
        Check(g.Tenants.Count == 0, "Signed too early.");
        g = Restore(g); g.Step();
        var first = g.TenantFor(a)!;
        Check(first is { AgreedRentMinor: 13000, RenewalDay: 8 } && g.OfficeCompany(a) == "Kanda Associates",
            "Wrong signed rate, date or local company.");
        Succeed(g.SetOfficeAsk(a, 120));
        Succeed(g.SetOpen(a, false));
        g.Advance(7199);
        Check(g.TenantFor(b) == null, "Base listing signed before four hours.");
        g.Step();
        Check(g.TenantFor(b) is { AgreedRentMinor: 16200 } next && next.Id != first.Id
            && !next.MemberIds.Intersect(first.MemberIds).Any() && g.OfficeCompany(a) != g.OfficeCompany(b),
            "Companies shared an assignment.");
        Check(g.OfficeFor(a) is { SignedMinor: 13000, AskingMinor: 19400, Status: "Closed", RentMinor: 1083 },
            "A price change or manager closure broke signed terms.");
        g.Advance(37);
        Succeed(g.EndTenancy(a));
        Check(g.TenantFor(a) == null && g.TenantFor(b) != null && g.OfficeFor(a) is { RentMinor: 1088, SignedMinor: 0 },
            "Incorrect final partial rent or wrong termination.");
        g = Restore(g);
        g.Advance(13 * 3600);
        Check(g.OfficeFor(a) is { RentMinor: 1088, UpkeepMinor: 5800 } && g.OfficeSummary() is { Leased: 1, LeasedArea: 8 },
            "Vacant suite earned rent or escaped upkeep.");
    }

    private static void OfficeTransfers()
    {
        var (g, a, b) = TwoSuites();
        Succeed(g.SetOpen(b, false));
        g.Advance(14400);
        Check(!g.MoveOffice(a, b).Success, "Office moved during business hours.");
        g.Advance(7 * 3600 + 5);
        var original = g.TenantFor(a)!;
        Succeed(g.SetOpen(b, true));
        Succeed(g.RenovateOffice(b));
        Succeed(g.MoveOffice(a, b));
        Check(g.OfficeFor(a) is { SignedMinor: 0, RentMinor: > 0 } && g.TenantFor(b) is { } tenant
            && tenant.Id == original.Id && tenant.MemberIds.SequenceEqual(original.MemberIds)
            && g.OfficeFor(b) is { SignedMinor: 16200, RentMinor: 0 }, "Move transferred old receipts or lost the tenant.");
        g = Restore(g);
        var save = JsonNode.Parse(g.Serialize())!;
        save["offices"]![1]!["rentFraction"] = 86400;
        try { GameSession.Deserialize(Catalog, Rules, Locations, save.ToJsonString()); throw new Exception("Invalid rent carry accepted."); }
        catch (SaveValidationException) { }
        g.Advance(61);
        var offer = g.QuoteDemolition(b);
        Check(offer.NeedsConfirmation && offer.DepartureMinor > 0, "Missing final rent.");
        var cash = g.World.CashMinor;
        Succeed(g.DemolishRoom(b, offer));
        Check(g.World.CashMinor == cash + offer.NetMinor && Restore(g).OfficeSummary().Suites == 1, "Demolition did not settle once.");
    }

    private static void OfficeDecline()
    {
        var g = new GameSession(Catalog, Rules, Locations, sandbox: true);
        Succeed(g.BuildLobby(0, 0, 4, 1));
        Build(g, "service-room", 5, 0);
        long suite = Build(g, "office-open-plan", 12, 0);
        Succeed(g.SetOfficeAsk(suite, 80));
        g.Advance(7200);
        var original = g.TenantFor(suite)!;
        string name = g.OfficeCompany(suite);
        Succeed(g.SetOfficeAsk(suite, 120));
        g.Advance(7 * 86400 - 60);
        CheckOfficeOfferBoundary(Restore(g), suite);
        g.Advance(59);
        Check(g.OfficeFor(suite) is { Inside: > 0, SignedMinor: 13000 }, "No staff on renewal morning.");
        var loaded = Restore(g);
        g.Step(); loaded.Step();
        Check(g.Serialize() == loaded.Serialize() && g.TenantFor(suite)?.Status == TenancyStatus.Departing,
            "The premium renewal should be declined in this seeded market.");
        g = Restore(g);
        g.Advance(180);
        Check(g.TenantFor(suite) == null && g.OfficeFor(suite) is { OnSite: 0, SignedMinor: 0, RentMinor: 91000 },
            "Departure failed to return the suite and settle seven complete days.");
        Succeed(g.SetOfficeAsk(suite, 80));
        g.Advance(7200);
        Check(g.TenantFor(suite) is { } next && next.Id != original.Id && g.OfficeCompany(suite) != name
            && !next.MemberIds.Intersect(original.MemberIds).Any(), "Relisting reused the prior employer or their staff.");
        Check(Restore(g).Serialize() == g.Serialize(), "Relisting lost historic records.");
    }

    private static void OfficeHeadquarters()
    {
        var g = new GameSession(Catalog, Rules, Locations, sandbox: true);
        Succeed(g.BuildLobby(0, 0, 4, 1));
        for (int level = 1; level < 5; level++) Succeed(g.BuildFloorSpan(level, 0, 44));
        Succeed(g.Transport.InstallBank(new BankDefinition(1, 5, 0, 4, [0,1,2,3,4], 12), Rules.ElevatorCostMinor));
        Build(g, "service-room", 33, 0);
        long hq = Build(g, "office-global-hq", 8, 0);
        Build(g, "security-room", 42, 0);
        Build(g, "recycling-center", 46, 0);
        g.Advance(48 * 3600);
        var start = g.OfficeSummary();
        Check(start is { Leased: 1, LeasedArea: 120, Capacity: 190, RentMinor: 0, UpkeepMinor: 398000 }
            && g.TenantFor(hq)?.MemberIds.Length == 190, $"HQ lease did not start at 48 hours. {g.OfficeFor(hq)}");
        g.Advance(1800);
        Check(g.OfficeFor(hq) is { Inside: > 0 and < 190 } && g.OfficeSummary().Levels.All(l => l.Inside > 0), "No staggered staff on one or more levels.");
        var resumed = Restore(g);
        g.Advance(2400);
        for (int step = 0; step < 2400; step++) resumed.Step();
        var report = g.OfficeSummary();
        Check(g.Serialize() == resumed.Serialize() && report.OnSite == 190 && report.Levels.All(l => l.Inside == l.Capacity)
            && report.HourlyArrivals.Sum() == 190 && g.People.Where(p => p.RoomId == hq).Select(p => g.OfficeMemberIndex(p.Id)).Distinct().Count() == 190,
            $"Worker replay, seating or trip mismatch: {report.OnSite}, {report.HourlyArrivals.Sum()}.");
        g.Advance(86400 - 4200);
        var day = g.OfficeSummary();
        Check(day.RentMinor == 553000 && day.UpkeepMinor - start.UpkeepMinor == 199000 && day.NetMinor - start.NetMinor == 354000,
            $"HQ ledger mismatch: {day}.");
        Check(g.World.Ledger.Where(e => e.EntityId == hq && e.Category == "Lease.Office").Sum(e => e.AmountMinor) == day.RentMinor,
            "Report differs from ledger.");
        Check(g.StockFor(hq) is { Assistance: 1, RecycledLoads: 1 }, "HQ should generate one load and one assistance call per working day.");
        Check(Restore(g).Serialize() == g.Serialize(), "HQ save changed receipts.");
    }
}
