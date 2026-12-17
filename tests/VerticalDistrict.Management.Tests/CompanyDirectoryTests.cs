using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;

public static partial class Program
{
    private static void RegisterCompanyDirectory(Action<string, Action> test)
    {
        test("Company names: browsing, stable IDs, Unicode spelling and former tenants", DirectoryIdentity);
        test("Company names: three renewals match an unedited simulation", DirectoryContinuity);
        test("Company names: saved location, transfers, old receipts and demolition", DirectoryMove);
        test("Company names: original and new leases migrate without merging or losing legacy text", DirectoryImport);
        test("Company names: malformed directories and mismatched references are rejected atomically", DirectoryRejection);
    }

    private static void DirectoryIdentity()
    {
        var (g, a, b) = TwoSuites();
        string empty = g.Serialize();
        Check(g.Companies.Count == 0 && g.CompanyName(0) == "" && g.OfficeCompany(a) == "", "Vacancies created owners.");
        foreach (var office in new[] { "office", "legal_duplex", "office-broadcast", "office-global-hq" })
            for (int i = 0; i < 10; i++) Check(g.SuggestCompanyNames(office, "tokyo", "auto", i).Length == 6, "Short page.");
        Check(empty == g.Serialize(), "Preview changed the simulation.");
        g.Advance(14400);
        var first = g.TenantFor(a)!;
        var other = g.TenantFor(b)!;
        Check(first.CompanyId == 1 && other.CompanyId == 2 && g.Companies.Count == 2, "Unstable concurrent assignment.");
        string released = g.CompanyName(first.CompanyId);
        Succeed(g.RenameCompany(a, first.CompanyId, "  Iron   Harbor Legal "));
        Check(g.OfficeCompany(a) == "Iron Harbor Legal" && g.CompanyNameError(released) == "", "Old name wasn't released.");
        string before = g.Serialize();
        Check(!g.RenameCompany(a, other.CompanyId, "Another Company").Success &&
            !g.RenameCompany(b, other.CompanyId, "IRON-Harbor legal!").Success &&
            !g.RenameCompany(a, first.CompanyId, "New\u202ELine").Success &&
            !g.RenameCompany(a, first.CompanyId, ".....").Success && before == g.Serialize(), "Rejected changes mutated state.");
        Succeed(g.RenameCompany(b, other.CompanyId, "  東京  Étoile 六  "));
        Succeed(g.SetOpen(b, false));
        Check(g.ManagementDirectory(new("Tenants", "iron-harbor")).Rows.Single().Name == "Iron Harbor Legal" &&
            g.ManagementDirectory(new("Tenants", "東京")).Rows.Single().Name == "東京 Étoile 六" &&
            g.OfficeCompany(b) == "東京 Étoile 六", "Search or closed lease lost the name.");
        Succeed(g.EndTenancy(a));
        Check(g.OfficeCompany(a) == "" && g.CompanyName(first.CompanyId) == "Iron Harbor Legal" &&
            g.PreviousEmployers(a, 4).Single().Id == first.Id && g.CompanyNameError("iron-harbor legal!").Length > 0,
            "Vacancy or former company history was lost.");
        g.Advance(14400);
        Check(g.TenantFor(a)!.CompanyId == 3 && !g.RenameCompany(a, first.CompanyId, "Stale edit").Success,
            "Replacement inherited its predecessor's identity.");
        Check(Restore(g).Serialize() == g.Serialize(), "Company directory failed to round-trip.");
    }

    private static void DirectoryContinuity()
    {
        var edited = NewGame();
        Succeed(edited.BuildLobby(0, 0, 4, 1));
        Build(edited, "service-room", 5, 0);
        long suite = Build(edited, "office-open-plan", 12, 0);
        Succeed(edited.SetOfficeAsk(suite, 80));
        edited.Advance(7200);
        var control = Restore(edited);
        var lease = edited.TenantFor(suite)!;
        const string name = "星光 Digital Works";
        Succeed(edited.RenameCompany(suite, lease.CompanyId, name));
        for (int term = 1; term <= 3; term++)
        {
            edited.Advance(7 * 86400 - 1);
            edited = Restore(edited);
            edited.Step();
            control.Advance(7 * 86400);
            Check(edited.TenantFor(suite) is { } t && t.Id == lease.Id && t.CompanyId == lease.CompanyId &&
                t.RenewalDay == lease.RenewalDay + 7 * term && t.MemberIds.SequenceEqual(lease.MemberIds)
                && edited.OfficeCompany(suite) == name, "Renewal created a different employer.");
            var left = JsonNode.Parse(edited.Serialize())!.AsObject();
            var right = JsonNode.Parse(control.Serialize())!.AsObject();
            foreach (var root in new[] { left, right }) { root.Remove("companies"); root.Remove("notices"); }
            Check(JsonNode.DeepEquals(left, right), "Editing a name changed market rolls, satisfaction, traffic or finances.");
        }
    }

    private static void DirectoryMove()
    {
        var (g, a, b) = TwoSuites();
        Succeed(g.SetOpen(b, false));
        g.Advance(11 * 3600);
        long id = g.TenantFor(a)!.CompanyId;
        var receipt = g.World.Ledger.First(e => e.Category == "Lease.Office");
        Succeed(g.SetCompanySite("seoul"));
        Succeed(g.SetOpen(b, true));
        Succeed(g.MoveOffice(a, b));
        Succeed(g.RenameCompany(b, id, "Han River Advisory"));
        Check(g.OfficeCompany(a) == "" && g.TenantFor(b)?.CompanyId == id &&
            receipt.CompanyId == id && g.CompanyDescription(receipt).Contains("Han River Advisory") &&
            g.FinancialAnalytics(new()).Transactions.Any(r => r.Entry == receipt && r.Label.Contains("Han River Advisory")) &&
            g.Notices.Any(n => n.CompanyId == id && n.Text.Contains("Han River Advisory")), "The move orphaned history or an alert.");
        var copy = Restore(g);
        Check(copy.CompanySite == "seoul" && g.SuggestCompanyNames("office", "seoul", "local", 8)
            .SequenceEqual(copy.SuggestCompanyNames("office", "seoul", "local", 8)), "Site, seed or order changed.");
        g.Advance(14400); copy.Advance(14400);
        Check(g.Serialize() == copy.Serialize() && copy.TenantFor(a)!.CompanyId != id, "Subsequent signing diverged.");
        Succeed(copy.DemolishRoom(b, copy.QuoteDemolition(b)));
        Check(Restore(copy).CompanyDescription(receipt).Contains("Han River Advisory"), "Demolition deleted the company directory.");
    }

    private static void DirectoryImport()
    {
        var (game, a, b) = TwoSuites();
        long small = Build(game, "office", 27, 0);
        game.Advance(14400);
        var old = JsonNode.Parse(game.Serialize())!.AsObject();
        old.Remove("companies");
        foreach (var t in old["management"]!["businesses"]!["tenants"]!.AsArray()) t!.AsObject().Remove("companyId");
        foreach (var notice in old["notices"]!.AsArray()) notice!.AsObject().Remove("companyId");
        foreach (var e in old["world"]!["ledger"]!.AsArray()) e!.AsObject().Remove("companyId");
        old["offices"]![0]!["company"] = "Atelier Kīhei";
        old["offices"]![1]!["company"] = "ATELIER-Kīhei!";
        var migrated = GameSession.Deserialize(Catalog, Rules, Locations, old.ToJsonString());
        Check(migrated.Companies.Count == 3 && migrated.OfficeCompany(small) == "Nexus Tech" &&
            migrated.OfficeCompany(a) == "Atelier Kīhei" && migrated.OfficeCompany(b) != migrated.OfficeCompany(a) &&
            migrated.Companies.Single(c => c.ConflictingLegacyName != null).ConflictingLegacyName == "ATELIER-Kīhei!",
            "Migration lost the original small-office label or merged conflicting employers.");
        Check(Restore(migrated).Serialize() == migrated.Serialize(), "Migration ran twice.");
        old["offices"]![1]!["company"] = "----";
        Check(GameSession.Deserialize(Catalog, Rules, Locations, old.ToJsonString()).Companies
            .Any(c => c.ConflictingLegacyName == "----"), "An invalid legacy spelling was discarded.");
    }

    private static void DirectoryRejection()
    {
        var (game, a, b) = TwoSuites();
        game.Advance(18000);
        string before = game.Serialize();
        void Invalid(Action<JsonObject> tamper)
        {
            var root = JsonNode.Parse(before)!.AsObject();
            tamper(root);
            try { GameSession.Deserialize(Catalog, Rules, Locations, root.ToJsonString()); throw new Exception("Corrupt directory loaded."); }
            catch (SaveValidationException) { }
            Check(before == game.Serialize(), "An invalid snapshot changed the active tower.");
        }
        Invalid(r => r.Remove("companies"));
        Invalid(r => r["companies"]!["site"] = "unknown");
        Invalid(r => r["companies"]!["records"]![0]!["id"] = 2);
        Invalid(r => r["companies"]!["records"]![0]!["name"] = ".....");
        Invalid(r => r["companies"]!["records"]![0]!["name"] = game.OfficeCompany(b).ToUpperInvariant() + "!");
        Invalid(r => r["management"]!["businesses"]!["tenants"]![0]!["companyId"] = 2);
        Invalid(r => r["world"]!["ledger"]!.AsArray().First(e => e!["category"]!.GetValue<string>() == "Lease.Office")!["companyId"] = 2);
        var snapshot = game.CaptureSnapshot();
        snapshot.Companies!.Records[0].LeaseIds[0] = 12345;
        Check(game.Serialize() == before && game.TenantFor(a)!.CompanyId == 1, "The snapshot retained mutable directory references.");
    }
}
