using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private int SubwayRank(FacilityDefinition d) => Math.Max(d.MinimumRank, _locations.SubwayMinimumRank);
    private string SubwayLine => SubwayArt.LineName(Session.LocationId);
    private string SubwayColor => SubwayArt.LineColor(Session.LocationId);
    private string SubwayTerms => $"metro train railway station platform transport underground basement {_locations.Get(Session.LocationId).Name} {SubwayLine}";

    private string SubwayLevels(RoomInstance room)
    {
        int height = World.RoomHeight(room);
        return height == 1 ? FloorName(room.Floor) : $"{FloorName(room.Floor + height - 1)}–{FloorName(room.Floor)}";
    }

    private string SubwaySize(RoomInstance room) =>
        $"{World.RoomWidth(room)} × {World.RoomHeight(room)}  ·  {SubwayLevels(room)}";

    private void SubwayCard(VBoxContainer body, FacilityDefinition d, BusinessRule rule)
    {
        if (_locations.Get(Session.LocationId).HasOperatingSubway)
        {
            var line = Row(5);
            line.MouseFilter = MouseFilterEnum.Ignore;
            line.AddChild(Glyph("subway", 18, SubwayColor));
            var route = Wrap(SubwayLine, 15, Accent);
            route.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            line.AddChild(route);
            body.AddChild(line);
        }
        body.AddChild(Wrap($"{d.Width} × {d.Height}  ·  Underground", 15));
        body.AddChild(Wrap($"Build {ExactMoney(d.CostMinor)}", 15, new Color("a5eac5")));
        body.AddChild(Wrap($"{rule.Staff} staff  ·  {RoomHours(rule)}", 14));
        body.AddChild(Wrap($"Upkeep {ExactMoney(rule.UpkeepMinor)} / day", 14, Muted));
        body.AddChild(Wrap($"Connected sites only. Place the bottom-left entrance on B{d.Height} or deeper. Connect it to G both ways.", 14, Muted));
    }

    private string SubwayGuide(FacilityDefinition d, BusinessRule rule, string gate)
    {
        var city = _locations.Get(Session.LocationId);
        string route = city.HasOperatingSubway ? $"  ·  {SubwayLine}" : "";
        return $"{d.Name}  ·  {city.Name}{route}\n" +
            $"Rank {SubwayRank(d)}  ·  {(gate.Length == 0 ? "Connected site" : gate)}\n\n" +
            $"BUILD\n{ExactMoney(d.CostMinor)}  ·  {d.Width} bays × {d.Height} underground floors\n" +
            "Choose a site with a subway connection. Build a lobby on G, then lay three aligned basement floors. " +
            "You can build elevator stops, stairs and escalators on all three station levels. " +
            $"Connect the lowest level to G in both directions. Click the bottom-left bay on B{d.Height} or deeper.\n\n" +
            $"OPERATE\n{RoomHours(rule)}  ·  {rule.Staff} staff  ·  {ExactMoney(rule.StaffSalaryMinor)} per worker per day\n" +
            $"Fixed upkeep {ExactMoney(rule.UpkeepMinor)} per day. Keep utilities and a public route to the lobby available.\n" +
            $"Up to {Math.Min(4, rule.Capacity)} visitors can arrive every {rule.ArrivalIntervalSeconds / 60} minutes " +
            "when the station is open and destinations are available. Spending goes to the businesses they visit.\n\n" +
            "REMOVAL\nDemolishing any part removes the whole station. The basement floors and installed transport remain.";
    }

    private string SubwayEntrance(RoomInstance room) =>
        $"Entrance {FloorName(room.Floor)}  ·  Bay {room.X + 1}  ·  " +
        (Session.IsAccessible(room.Id) ? "Lobby connected" : "Restore a public route to G");

    private void SubwayMetrics(RoomInstance room, BusinessRule rule, RoomOperation op)
    {
        var view = Session.PresentationFor(room.Id);
        var warning = Session.OperatingWarning(room.Id);
        bool ready = warning == "Operating";
        SetPropertyMetric(0, "Visitor limit", $"Up to {Math.Min(4, rule.Capacity)} / {rule.ArrivalIntervalSeconds / 60} min");
        SetPropertyMetric(1, "Upkeep + wages", ExactMoney(rule.UpkeepMinor + rule.StaffSalaryMinor * op.Staff), note: "/ day");
        SetPropertyMetric(2, "Assigned staff", WithCapacity(op.Staff, rule.Staff));
        SetPropertyMetric(3, "Maintenance", $"{op.Condition}%", op.Condition);
        SetPropertyMetric(4, "Status", ready ? "Operating" : "Closed", color: ready ? PropertyGreen : new Color(Gold));
        _propertyMetrics[2].Icon.Texture = HudIcon("service", 24, "aed2fa");
        _propertyMetrics[4].Icon.Texture = HudIcon("status", 24, ready ? Green : Gold);
        DistrictHints.Set(_propertyMetrics[4].Value, warning + "\n" + RoomNow(view));
        _propertySignals.Text = SubwayEntrance(room) + "\n" + (ready ? $"Service hours  ·  {RoomHours(rule)}" : warning) +
            (room.LegacySubway ? "\nOriginal station. Rebuilding requires 24 × 3." : "");
        _propertySignals.Visible = true;
    }
}
