using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

internal enum DistrictScenario { Empty, Compact, Tall, Commute, Transfer, Tutorial, Morning, Inhabited }

// Immutable choices can cross the loading boundary without reading any UI on the worker.
internal sealed record DistrictStart(DistrictScenario Scenario = DistrictScenario.Empty, string? TowerName = null,
    string Location = "tokyo", string Site = "central", bool Sandbox = false, int Offices = 3, int Capacity = 6)
{
    internal GameSession Create(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
    {
        var session = Scenario switch
        {
            DistrictScenario.Empty => new GameSession(catalog, rules, locations, Location, Site, Sandbox),
            DistrictScenario.Compact or DistrictScenario.Tall => OperatingExampleScenario.Create(catalog, rules, locations,
                Location, Site, Sandbox, Scenario == DistrictScenario.Tall ? 20 : 4),
            DistrictScenario.Commute => OfficeCommuteScenario.Create(catalog, rules, locations, Offices, Capacity, Location, Site),
            DistrictScenario.Transfer => TransferScenario.Create(catalog, rules, locations, Location, Site),
            DistrictScenario.Tutorial => new GameSession(catalog, rules, locations, LocationCatalog.CivicCenterId),
            DistrictScenario.Inhabited => InhabitedScenario.Create(catalog, rules, locations),
            DistrictScenario.Morning => MorningDistrictScenario.Create(catalog, rules, locations),
            _ => throw new ArgumentOutOfRangeException(nameof(Scenario))
        };
        session.SetTowerName(TowerName);
        return session;
    }

    internal string Description => Scenario switch
    {
        DistrictScenario.Empty => "Build an entrance on G, then add floors and a transport connection.",
        DistrictScenario.Compact or DistrictScenario.Tall => "Homes, offices and a hotel. Starter construction comes out of your budget.",
        DistrictScenario.Commute => "Workers arrive at 08:00 and share a single elevator. No stairs.",
        DistrictScenario.Transfer => "24 workers change elevators on floor 9 to reach the offices on floor 19.",
        DistrictScenario.Tutorial => "Civic Center starts paused at 06:00 with $250,000. Build through two morning commutes.",
        DistrictScenario.Inhabited => "Tokyo sandbox at 07:55. Watch the office rush, lunch, hotel check-ins and evening move-ins.",
        DistrictScenario.Morning => "Tokyo Central during the morning rush. Inspect an office in a working 12-floor tower.",
        _ => ""
    };
}

/// <summary>One setup form for a first launch and the in-game replacement dialog.</summary>
internal static class DistrictSetup
{
    internal static LineEdit Populate(VBoxContainer body, LocationCatalog locations, Action<DistrictStart> start)
    {
        var tower = new LineEdit { Name = "TowerName", PlaceholderText = "Optional", MaxLength = GameSession.MaxTowerNameLength,
            ClearButtonEnabled = true, CustomMinimumSize = new(0, 48) };
        var scenario = new OptionButton { Name = "Scenario" };
        foreach (var label in new[] { "Empty foundation", "Operating example · 4 floors", "Operating example · 20 floors",
                     "Office commute", "Two-bank transfer", "Civic Center tutorial", "Tokyo Central · Morning rush", "Inhabited tower · Tokyo" })
            scenario.AddItem(label);
        var city = new OptionButton { Name = "Location" };
        foreach (var location in locations.Locations) city.AddItem(location.Name);
        var site = new OptionButton { Name = "Site" };
        var mode = new OptionButton { Name = "Mode" };
        mode.AddItem("Standard · Rank 1 · $2,500,000");
        mode.AddItem("Sandbox · Rank 7 · $25,000,000");
        var offices = new SpinBox { MinValue = 1, MaxValue = 6, Value = 3 };
        var capacity = new SpinBox { MinValue = 1, MaxValue = 256, Value = 6 };
        var notes = new Label { Name = "SiteNotes", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        notes.AddThemeColorOverride("font_color", new Color("b7c8da"));
        VBoxContainer Field(string label, Control control)
        {
            var field = new VBoxContainer();
            field.AddThemeConstantOverride("separation", 4);
            body.AddChild(field);
            field.AddChild(new Label { Text = label });
            field.AddChild(control);
            control.CustomMinimumSize = new(0, 44);
            return field;
        }
        Field("Tower name", tower);
        Field("Starting point", scenario);
        var cityField = Field("Location", city);
        var siteField = Field("Building site", site);
        var modeField = Field("Game mode", mode);
        var officeField = Field("Offices", offices);
        var capacityField = Field("Elevator capacity", capacity);
        body.AddChild(notes);
        var submit = new Button { Name = "StartGame", Text = "Start Game", CustomMinimumSize = new(0, 56),
            MouseDefaultCursorShape = Control.CursorShape.PointingHand };
        submit.AddThemeStyleboxOverride("normal", new StyleBoxFlat { BgColor = new("70d8d0") });
        submit.AddThemeColorOverride("font_color", new Color("0b1928"));
        submit.AddThemeColorOverride("font_focus_color", Colors.White);
        body.AddChild(submit);

        DistrictStart Choice()
        {
            var location = locations.Locations[city.Selected];
            return new((DistrictScenario)scenario.Selected, tower.Text, location.Id, location.Sites[site.Selected].Id,
                modeField.Visible && mode.Selected == 1, (int)offices.Value, (int)capacity.Value);
        }
        void Refresh()
        {
            var kind = (DistrictScenario)scenario.Selected;
            cityField.Visible = siteField.Visible = kind is not (DistrictScenario.Tutorial or DistrictScenario.Morning or DistrictScenario.Inhabited);
            modeField.Visible = kind is DistrictScenario.Empty or DistrictScenario.Compact or DistrictScenario.Tall;
            officeField.Visible = capacityField.Visible = kind == DistrictScenario.Commute;
            var choice = Choice();
            notes.Text = choice.Description;
            if (!cityField.Visible) return;
            var subway = locations.ValidateSubway(choice.Location, choice.Site, 7).Success
                ? $"Subway from rank {locations.SubwayMinimumRank}" : "No subway access";
            var docks = locations.ValidateDock(choice.Location, choice.Site, 7).Success
                ? $"Docks from rank {locations.DockMinimumRank}" : "No docks";
            notes.Text += $"\n{subway}   ·   {docks}";
            DistrictHints.Set(site, locations.Get(choice.Location).NetworkNotes);
        }
        void Sites()
        {
            site.Clear();
            foreach (var parcel in locations.Locations[city.Selected].Sites) site.AddItem(parcel.Name);
            site.Select(0);
            Refresh();
        }
        scenario.ItemSelected += _ => Refresh();
        city.ItemSelected += _ => Sites();
        site.ItemSelected += _ => Refresh();
        tower.TextSubmitted += _ => scenario.GrabFocus();
        submit.Pressed += () => start(Choice());
        Sites();
        return tower;
    }
}
