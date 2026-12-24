using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

public static partial class Program
{
    private static void RegisterHotelPrestigeCases(Action<string, Action> test)
    {
        test("Hotel prestige assessment checks a live twenty-room hotel and persists retries exactly once", HotelAssessmentRetry);
        test("Hotel prestige preserves refused requests, cancelled holds and unassigned cleaning in due totals", () =>
        {
            var g = PricingTower();
            long unit = Build(g, HotelRoomTypes.Double, 6, 0);
            Succeed(g.ReserveHotel(unit, 1, 1));
            var cancelled = g.ReserveHotel(unit, 2, 1);
            Succeed(cancelled);
            Succeed(g.CancelHotelBooking(cancelled.EntityId!.Value));
            Until(g, () => g.HotelBookingFor(unit)?.Status == HotelBookingStatus.CheckedIn, 8 * 3600, "No check-in.");
            long guest = g.HotelBookingFor(unit)!.PersonId;
            Check(!g.RequestHotelBenefit(guest, "hotel-concierge").Success, "Missing desk fulfilled a request.");
            g = Restore(g);
            AdvanceHotelReport(g, 3);
            var days = Restore(g).CaptureSnapshot().Prestige!.Career.Days;
            Check(days[0].Hotel.Metrics is { OnTime: 0, Due: 1, Ready: 1, Arrivals: 1 }, "Missing refused work.");
            Check(days[1].Hotel.Metrics is { OnTime: 0, Due: >= 1, Ready: 0, Arrivals: 1, Rooms: 1 } &&
                days[1].Hotel.CompletedStays.Length == 1, "Cancellation or absent cleaning was forgiven.");
        });
        test("Hotel prestige checks whole-hotel limits, missing evidence and forged results", () =>
        {
            var clear = new PrestigeHotelMetrics(70, 100, 99, 100, 95, 100, 3, 1, 1, 1440,
                new int[GameSession.HotelCoverage.Length]);
            var good = clear.Report([12, 14], [12]);
            good.Validate();
            Check(good.Issues.Length == 0, "Exact thresholds and one cent of profit should count.");
            var shift = (int[])clear.Missing.Clone();
            shift[3] = 1;
            foreach (var bad in new[]
            {
                clear with { Sold = 69 }, clear with { Ready = 98 }, clear with { OnTime = 94 },
                clear with { RevenueMinor = 2 }, clear with { Missing = shift }, clear with { Minutes = 1439 },
                clear with { Sold = 0, Rooms = 0 }, clear with { Ready = 0, Arrivals = 0 },
                clear with { OnTime = 0, Due = 0 }
            })
                Check(bad.Report([], []).Issues.Length == 1, "Each missed condition must prevent credit.");
            foreach (var fake in new[]
            {
                good with { CompletedStays = [12, 12] }, good with { VipStays = [13] },
                good with { Metrics = clear with { Ready = 98 } }, good with { Summary = null! }
            })
            {
                try { fake.Validate(); }
                catch (SaveValidationException) { continue; }
                throw new InvalidOperationException("Invalid hotel evidence was accepted.");
            }
        });

        test("Hotel prestige tracks actual guest readiness, work and brief coverage loss across save", () =>
        {
            var g = new GameSession(Catalog, Rules, Locations, sandbox: true);
            Succeed(g.BuildLobby(0, 0, 8, 1));
            Succeed(g.BuildFloorSpan(1, 0, 48));
            Succeed(g.BuildFloorSpan(2, 0, 48));
            Succeed(g.Transport.InstallBank(new BankDefinition(1, 5, 0, 2, [0, 1, 2]), Rules.ElevatorCostMinor));
            Succeed(g.Transport.InstallBank(new BankDefinition(2, 3, 0, 2, [0, 1, 2], ServiceOnly: true), Rules.ElevatorCostMinor));
            var desk = Build(g, "hotel-reception", 8, 0);
            Build(g, "hotel-housekeeping", 10, 0);
            Build(g, "hotel-pantry", 12, 0);
            var concierge = Build(g, "hotel-concierge", 14, 0);
            Build(g, "hotel-lounge", 16, 0);
            Build(g, "steakhouse", 21, 0);
            Build(g, "hotel-spa-suite", 0, 1);
            var signature = Build(g, "hotel-presidential-suite", 7, 1);
            Build(g, "hotel-deluxe-king", 14, 1);
            Check(g.World.Rooms.All(r => Catalog.Get(r.DefinitionId).MinimumRank <= 6), "Preparation locked behind the award.");
            AdvanceHotelReport(g, 1, 10);
            Check(g.LiveHotelIssues().Any(s => s.Contains("reception")), "Standard reception passed.");
            Succeed(g.SetStaff(desk, 3));
            Check(g.LiveHotelIssues().Length == 0, "No route for a working hotel: " + string.Join(", ", g.LiveHotelIssues()));
            Succeed(g.ReserveHotel(signature, 1, 1, 3));
            AdvanceHotelReport(g, 1, 15);
            g = Restore(g);
            AdvanceHotelReport(g, 2);
            var report = g.CaptureSnapshot().Prestige!.Career.Days.Last().Hotel;
            report.Validate();
            Check(report.Metrics is { Sold: >= 1, Ready: >= 1, Due: > 0, DirectMinor: > 0 },
                "The settled day lost real bookings, orders or expenses.");
            Succeed(g.SetOpen(concierge, false));
            g.Advance(60);
            Succeed(g.SetOpen(concierge, true));
            var loaded = Restore(g);
            Check(loaded.CaptureSnapshot().Prestige!.Hotel.MissedMinutes[3] == 1 &&
                !loaded.LiveHotelIssues().Any(s => s.Contains("concierge")), "A one-minute staffing outage was erased or never cleared.");
        });
    }

    private static void HotelAssessmentRetry()
    {
        var g = new GameSession(Catalog, Rules, Locations, sandbox: true);
        int iconDay = Rules.Promotions.Take(5).Sum(rule => rule.Days);
        int assessmentDay = iconDay + 15;
        AdvanceHotelReport(g, iconDay + 1);
        Succeed(g.BuildLobby(0, 0, 8, 1));
        for (int i = 0; i < 6; ++i) Build(g, "office", 36 + i * 5, 0);
        Build(g, "service-room", 68, 0);
        Build(g, "security-room", 73, 0);
        AdvanceHotelReport(g, assessmentDay, 8);

        Succeed(g.BuildFloorSpan(1, 0, 130));
        Succeed(g.BuildFloorSpan(2, 0, 130));
        Succeed(g.Transport.InstallBank(new BankDefinition(1, 5, 0, 2, [0, 1, 2]), Rules.ElevatorCostMinor));
        Succeed(g.Transport.InstallBank(new BankDefinition(2, 3, 0, 2, [0, 1, 2], ServiceOnly: true), Rules.ElevatorCostMinor));
        Build(g, "utility-room", 80, 0);
        Succeed(g.SetStaff(Build(g, "hotel-reception", 8, 0), 3));
        Build(g, "hotel-housekeeping", 10, 0);
        Build(g, "hotel-pantry", 12, 0);
        var concierge = Build(g, "hotel-concierge", 14, 0);
        Build(g, "hotel-lounge", 16, 0);
        Build(g, "steakhouse", 21, 0);
        Build(g, "hotel-spa-suite", 0, 1);
        Build(g, "hotel-deluxe-king", 7, 1);
        for (int i = 0; i < 18; ++i) Build(g, "hotel-presidential-suite", 14 + i * 6, 1);
        AdvanceHotelReport(g, assessmentDay, 10);
        Check(g.LiveHotelIssues().Length == 0, string.Join("; ", g.LiveHotelIssues()));

        // Isolate the assessment from the time needed to simulate a 2,500-member
        // district. Retain the host's actual dates, ledger and active facilities.
        var snapshot = g.CaptureSnapshot();
        var career = snapshot.Prestige!.Career;
        int day = 0;
        foreach (var rule in Rules.Promotions.Take(5)) career.Awards.Add(new(rule.Rank, day += rule.Days));
        career.Rank = 6;
        career.Goal = 7;
        var metrics = new PrestigeHotelMetrics(16, 20, 10, 10, 40, 40, 900000, 700000, 100000, 1440,
            new int[GameSession.HotelCoverage.Length]);
        for (int i = 0; i < career.Days.Count; ++i)
        {
            long[] stays = Enumerable.Range(1, 10).Select(n => 10000L + i * 10 + n).ToArray();
            career.Days[i] = career.Days[i] with
            {
                Members = 2500, RatingCount = 300, RatingTotal = 28200, Requests = 1500, Arrived = 1500,
                LiftTrips = 500, WaitSeconds = 60000, GuestCount = 25, GuestRatingTotal = 2400,
                GuestRequests = 200, GuestArrived = 200, GuestLiftTrips = 160, GuestP90 = 210,
                Hotel = metrics.Report(stays, i < 3 ? [stays[0]] : [])
            };
        }
        g = GameSession.Deserialize(Catalog, Rules, Locations, JsonSerializer.Serialize(snapshot, SimulationRules.JsonOptions));
        Check(g.UnmetRankRequirements().Count == 0 && g.EarnedRank == 6, string.Join("; ", g.UnmetRankRequirements()));
        Succeed(g.SetOpen(concierge, false));
        g = Restore(g);
        var rejected = g.RequestAssessment();
        Check(!rejected.Success && rejected.Message.Contains("concierge"), "Assessment ignored the live outage.");
        g = Restore(g);
        Check(g.EarnedRank == 6 && g.CaptureSnapshot().Prestige!.Career is { Attempts: 1, LastAttempt.Issues.Length: 1 },
            "Failure was lost or awarded.");
        Succeed(g.SetOpen(concierge, true));
        g = Restore(g);
        Succeed(g.RequestAssessment());
        g = Restore(g);
        string saved = g.Serialize();
        Check(g.EarnedRank == 7 && g.CaptureSnapshot().Prestige!.Career is { Attempts: 2, Awards.Count: 6, LastAttempt.Issues.Length: 0 }
            && !g.RequestAssessment().Success && g.Serialize() == saved, "A retry duplicated or lost the final award.");
    }
}
