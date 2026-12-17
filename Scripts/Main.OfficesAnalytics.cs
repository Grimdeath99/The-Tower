using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private void OpenOfficesReport()
    {
        _scope = new();
        _investigating = null;
        _returnScope = null;
        _analyticsFinanceRoom = null;
        _analyticsTab = "Offices";
        _transactionPage = _roomPage = 0;
        OpenAnalytics();
    }

    private void OfficesDetails()
    {
        var report = Session.OfficeSummary();
        var head = Row();
        head.AddChild(Glyph("office", 23, Blue));
        head.AddChild(Heading("Large offices & HQs", 25));
        head.AddChild(Space());
        head.AddChild(AnalyticsAction("office-build", "Build offices", () =>
        {
            CloseAnalytics();
            ShowBuildCategory("Offices");
        }));
        _analyticsBody.AddChild(head);
        Note("Large, Duplex, Corporate and Headquarters suites. Small offices appear in the tower overview.");
        if (report.Suites == 0)
        {
            Note("Build a suite and connect each floor to the lobby to start receiving lease applications.");
            return;
        }

        Stats(("Leased suites", $"{report.Leased:N0} / {report.Suites:N0}"),
              ("Leased area in bay-floors", $"{report.LeasedArea:N0} / {report.TotalArea:N0}"),
              ("Employees on site", $"{report.OnSite:N0} / {report.Capacity:N0}"),
              ("Vacant suite-days", $"{report.VacancyMinutes / 1440d:N2}"));
        var money = Column(2);
        RoomFact(money, "Rent collected", FinanceMoney(report.RentMinor), "dollar");
        RoomFact(money, "Upkeep paid", FinanceMoney(report.UpkeepMinor), "wrench");
        PropertyLine(money);
        RoomFact(money, "Net income", FinanceMoney(report.NetMinor), "chart");
        _analyticsBody.AddChild(Surface(money,"10263f",10,6));
        Note("Cash and vacancy totals cover the lifetime of current suites. A five-floor lease contributes one rent stream.");

        var arrivals = Column(4);
        arrivals.AddChild(Heading("Hourly arrivals  ·  Today", 23));
        var points = report.HourlyArrivals.Select((count,hour) =>
            new AnalyticsPoint($"{hour:00}:00", hour <= Session.Hour ? count : null)).ToArray();
        var chart = new AnalyticsChart().Configure(points,"",Blue,_interfaceTextSize);
        _analyticsControls["chart"] = chart;
        arrivals.AddChild(chart);
        arrivals.AddChild(Wrap($"{report.HourlyArrivals.Sum():N0} entries since midnight. Returning employees can enter more than once.", 14, Muted));
        _analyticsBody.AddChild(Surface(arrivals,"0d2238",12,8));

        var floors = report.Levels.OrderBy(l => l.Reachable).ThenByDescending(l => l.Missed)
            .ThenByDescending(l => l.WaitSeconds).ThenByDescending(l => l.Late).ThenBy(l => l.Floor).ToArray();
        int offset = Pages("Floor delays today", floors.Length, true);
        foreach (var level in floors.Skip(offset).Take(10))
        {
            var suite = report.Rooms.SelectMany(r => r.Levels.Where(l => l.Floor == level.Floor)
                .Select(l => (r.RoomId, Level: l))).OrderBy(x => x.Level.Reachable)
                .ThenByDescending(x => x.Level.Missed).ThenByDescending(x => x.Level.Late)
                .ThenByDescending(x => x.Level.WaitSeconds).First();
            var line = Row(7);
            var info = Column(2);
            info.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            bool warning = !level.Reachable || level.Missed > 0;
            info.AddChild(Wrap($"Floor {FloorName(level.Floor)}  ·  {level.Trips} trips  ·  {level.Late} late  ·  {level.Missed} missed",
                15, warning ? new Color(Gold) : Ink));
            info.AddChild(Wrap($"Total queue time  {ServiceAge(level.WaitSeconds)}  ·  {level.Inside}/{level.Capacity} in suite", 14, Muted));
            if (level.Reason.Length > 0) info.AddChild(Wrap(level.Reason, 14, warning ? new Color(Gold) : Accent));
            line.AddChild(info);
            line.AddChild(AnalyticsAction("office-floor-" + level.Floor, "Transport", () => InspectOfficeFloor(suite.RoomId, level.Floor)));
            _analyticsBody.AddChild(Surface(line, "10263f", 10, 7));
        }

        var rooms = report.Rooms.OrderByDescending(r => r.Levels.Any(l => !l.Reachable))
            .ThenByDescending(r => r.Levels.Sum(l => l.Missed)).ThenBy(r => r.RoomId).ToArray();
        offset = Pages("Offices", rooms.Length, false);
        var index = World.Rooms.ToDictionary(r => r.Id);
        foreach (var r in rooms.Skip(offset).Take(10))
        {
            var room = index[r.RoomId];
            var d = OfficeCatalog.Find(room.DefinitionId)!;
            var body = Column(4);
            var title = Row();
            var name = Wrap(r.Company.Length == 0 ? "Vacant" : r.Company, 16, Ink);
            name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            title.AddChild(name);
            title.AddChild(AnalyticsAction("office-room-" + r.RoomId, "Offer", () => OpenRenewals(r.RoomId)));
            title.AddChild(AnalyticsAction("office-locate-" + r.RoomId, "Locate", () => { CloseAnalytics(); LocateRoom(r.RoomId); }));
            body.AddChild(title);
            body.AddChild(Wrap($"{d.Name} #{r.RoomId}  ·  {OfficeSpan(room.Floor,d.Height)}  ·  {d.Width * d.Height} bay-floors", 14, Muted));
            body.AddChild(Wrap($"{r.Status}  ·  {r.Inside}/{r.Capacity} inside  ·  {r.OnSite} on site  ·  {r.HourlyArrivals.Sum()} entries", 15, Accent));
            string signed = r.RenewalTick > 0 ? ExactMoney(r.SignedMinor) : "—";
            body.AddChild(Wrap($"Signed {signed}   ·   Asking {ExactMoney(r.AskingMinor)} / day",15,Ink));
            body.AddChild(Wrap(r.AttendanceNote, 14, Ink));
            body.AddChild(Wrap($"Vacant {r.VacancyMinutes / 1440d:N2} days  ·  Net {FinanceMoney(r.RentMinor - r.UpkeepMinor)}\n" +
                $"Rent {FinanceMoney(r.RentMinor)}  ·  Upkeep {FinanceMoney(r.UpkeepMinor)}", 14, Muted));
            _analyticsBody.AddChild(Surface(body, "10263f", 10, 7));
        }
    }
}
