using Godot;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private VBoxContainer? _civicGuide;
    private Label _civicChapter = null!, _civicTitle = null!, _civicBody = null!, _civicEvidence = null!;
    private Button _civicAction = null!;

    private void RequestCivicCenter() => ConfirmNewDistrict(new(DistrictScenario.Tutorial));

    private void BuildCivicGuide(VBoxContainer details)
    {
        _civicGuide = new VBoxContainer { Visible = false };
        _civicGuide.AddThemeConstantOverride("separation", 6);
        details.AddChild(_civicGuide);
        _civicChapter = Text("", 11, Accent);
        _civicTitle = Wrap("", 17);
        _civicBody = Wrap("", 14);
        _civicEvidence = Wrap("", 13, Muted);
        _civicAction = Button("", ActOnCivicObjective);
        foreach (var control in new Control[] { _civicChapter, _civicTitle, _civicBody, _civicEvidence, _civicAction, new HSeparator() })
            _civicGuide.AddChild(control);
    }

    private void RefreshCivicGuide()
    {
        if (_civicGuide == null) return;
        _civicGuide.Visible = Session.IsCivicCenter;
        if (!_civicGuide.Visible) return;
        var goal = Session.CivicObjective();
        var (title, detail, action) = goal switch
        {
            CivicMilestone.Lobby => ("Open the street entrance", "Choose 1 Floor and drag an entrance along G. Its left edge is where people enter the district.", "Select lobby"),
            CivicMilestone.UpperFloor => ("Raise the first floor", "Build across bays 1–32 on level 01. Reserve the first 20 bays for four offices. You can extend this floor later.", "Select Floor"),
            CivicMilestone.Elevator => ("Connect the upper floor", "Drag a local elevator from G to a built bay on 01. Use F to extend short floors.", "Select local elevator"),
            CivicMilestone.Offices => ("Lay out four offices", "Place four offices on level 01 in bays 1–20. Each takes five bays and can lease to eight workers.", "Select office"),
            CivicMilestone.Utility => ("Supply the district", "Place a Utility Plant on G or on a connected floor. Its staff extend the municipal supply.", "Select utility plant"),
            CivicMilestone.Maintenance => ("Give the crew a depot", "Place a Janitor Station on G. Its staff clean and repair reachable facilities. Stairs will give them access upstairs.", "Select Janitor Station"),
            CivicMilestone.Cafe => ("Open for lunch", "Place a Corner Cafe on G. Leave two nearby bays for a restroom.", "Select café"),
            CivicMilestone.Restroom => ("Serve café visitors", "Place an open Public Restroom on the café floor, within six clear bays. Local coverage raises customer demand.", "Select public restroom"),
            CivicMilestone.MorningRush => ("Watch the office rush", "Run the clock. Offices seek tenants at 08:00. Use the Traffic overlay or open Transport to see workers queue for the car.", "Run at 4×"),
            CivicMilestone.StairRoute => ("Shorten the next commute", "Place stairs on G near the lobby or the busiest offices. The stairs give workers a second route and let maintenance reach floor 01.", "Select stairs"),
            CivicMilestone.Income => ("Collect the first receipts", "Keep the offices open past 09:00 and let café customers finish service. Finances lists each lease and sale.", "View finances"),
            CivicMilestone.Promotion => ("Earn Established", "Extend level 01 and add four more offices in bays 21–40. Eight offices can lease to 64 workers. For two consecutive days, reach 60 workers, 60% satisfaction, 98% journey success and a positive operating result.", "View progress"),
            CivicMilestone.CompareCommutes => ("Measure another morning", "Keep the clock running through the next 08:00 rush. Compare workers’ actual arrival times with the first morning.", "Run at 4×"),
            _ => ("Civic Center established", "Your offices are leased, the café has local service and the district earned its next permit. Continue building from this tower.", "View daily report")
        };
        _civicChapter.Text = goal == CivicMilestone.Complete ? "CIVIC CENTER  /  COMPLETE"
            : $"CIVIC CENTER  /  {(int)goal + 1:00} OF {(int)CivicMilestone.Complete:00}";
        _civicTitle.Text = title;
        _civicBody.Text = detail;
        _civicAction.Text = action;
        var metrics = Session.Transport.Metrics;
        var history = Session.CivicCommuteHistory;
        _civicEvidence.Text = goal switch
        {
            CivicMilestone.Offices => $"{World.Rooms.Count(r => r.DefinitionId == "office" && r.Floor > 0 && Session.IsAccessible(r.Id))} / 4 reachable upper offices",
            CivicMilestone.MorningRush or CivicMilestone.StairRoute => $"{metrics.Waiting} waiting · {metrics.Riding} onboard · {Session.Tenants.Count(t => t.Kind == "Office" && t.Status == TenancyStatus.Active)} office leases",
            CivicMilestone.Income => $"{World.Ledger.Count(e => e.Category == "Lease.Office")} office rent payments · {World.Ledger.Count(e => e.Category == "Sales.Food")} café sales",
            CivicMilestone.Promotion => $"{World.Rooms.Count(r => r.DefinitionId == "office" && Session.IsAccessible(r.Id))} / 8 offices · {Session.RegisteredPopulation} registered · {_prestigeKey} for progress",
            CivicMilestone.CompareCommutes or CivicMilestone.Complete when history != null =>
                $"Day {history.First.Day}: {history.First.MeanMinutes:0.00} game min / {history.First.Arrivals} arrivals"
                + (history.Latest.Day == history.First.Day ? "" : $"\nDay {history.Latest.Day}: {history.Latest.MeanMinutes:0.00} game min / {history.Latest.Arrivals} arrivals"),
            _ => ""
        };
        _civicEvidence.Visible = _civicEvidence.Text.Length > 0;
    }

    private void ActOnCivicObjective()
    {
        if (!Session.IsCivicCenter) return;
        switch (Session.CivicObjective())
        {
            case CivicMilestone.Lobby: ChooseLobbyHeight(1); break;
            case CivicMilestone.UpperFloor: SetTool("floor"); break;
            case CivicMilestone.Elevator: SetTool("elevator"); break;
            case CivicMilestone.Offices: SetTool("room", "office"); break;
            case CivicMilestone.Utility: SetTool("room", "utility-room"); break;
            case CivicMilestone.Maintenance: SetTool("room", "service-room"); break;
            case CivicMilestone.Cafe: SetTool("room", "cafe"); break;
            case CivicMilestone.Restroom: SetTool("room", "public-restroom"); break;
            case CivicMilestone.StairRoute: SetTool("stair"); break;
            case CivicMilestone.MorningRush:
            case CivicMilestone.CompareCommutes: SetTool("select"); _runner.SetSpeed(4); Refresh(); break;
            case CivicMilestone.Income: OpenFinances(); break;
            case CivicMilestone.Promotion: OpenPrestige(); break;
            case CivicMilestone.Complete: OpenReports(); break;
        }
    }

    private void VerifyCivicCenterControls()
    {
        _tutorialEntry.EmitSignal(BaseButton.SignalName.Pressed);
        if (!_reset.Visible || !BlocksWorldInput) throw new Exception("Tutorial launch skipped the district replacement prompt.");
        _reset.GetOkButton().EmitSignal(BaseButton.SignalName.Pressed);
        if (!Session.IsCivicCenter || _runner.Speed != 0 || _civicGuide?.Visible != true
            || _civicTitle.Text != "Open the street entrance") throw new Exception("Tutorial launch did not open the first objective.");
        _civicAction.EmitSignal(BaseButton.SignalName.Pressed);
        if (ActiveTool != "room" || ActiveDefinition != "lobby") throw new Exception("Tutorial action selected an incorrect tool.");
        ClickAt(0, 0);
        _civicAction.EmitSignal(BaseButton.SignalName.Pressed);
        if (ActiveTool != "floor") throw new Exception("Tutorial failed to advance after lobby construction.");
        CommitFloor(1, 0, 26);
        var stored = Session.Serialize();
        var path = System.IO.Path.Combine(_saveDirectory, "civic-tutorial.json");
        if (!SaveTo(path)) throw new Exception("Tutorial checkpoint could not be saved.");
        StartSite(false);
        if (_civicGuide.Visible) throw new Exception("Tutorial objectives appeared in a city sandbox.");
        LoadFrom(path);
        if (stored != Session.Serialize() || !_civicGuide.Visible || _civicTitle.Text != "Connect the upper floor")
            throw new Exception("Loading a tutorial district lost its objective or construction state.");
        GD.Print("CIVIC_CENTER_UI_PASS: guided launch, construction tools and restored objective.");
    }
}
