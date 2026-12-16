using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task CheckLeisureCatalogueUi()
    {
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("Leisure catalogue: " + detail);
        }
        foreach (var venue in LeisureCatalog.Venues)
        {
            var card = _roomList.GetNode<Button>(venue.Id);
            string labels = string.Join(" ", card.FindChildren("*", "Label", true, false).Cast<Label>().Select(l => l.Text));
            var d = Catalog.Get(venue.Id);
            var expected = new[] { venue.Name, venue.Group, $"{venue.Width} × {venue.Height}", RoomHours(_rules.For(d.Id)!),
                $"{venue.Capacity} guests", $"{venue.Staff} staff", ExactMoney(venue.PriceMinor), ExactMoney(venue.CostMinor),
                ExactMoney(venue.UpkeepMinor), $"{venue.VisitMinutes} min", $"{venue.ResetMinutes} min", $"rank {d.MinimumRank}" };
            Check(expected.All(label => labels.Contains(label, StringComparison.OrdinalIgnoreCase)) &&
                card.FindChild("Interior", true, false) is TextureRect { Texture: not null }, d.Id + " card, " + labels);
            Check(CatalogueDescription(d).Contains(venue.Description), d.Id + " guide");
        }
        _search.Text = "video_arcade";
        RefreshRoomList();
        Check(_roomList.GetChildCount() == 1 && _roomList.HasNode("video-arcade"), "Search by pack ID");
        var star = (Button)_roomList.GetNode<Button>("video-arcade").FindChild("Favorite", true, false)!;
        await ClickPlacementControl(star);
        Check(star.ButtonPressed && ActiveTool == "select", "Favorite armed a tool");
        LoadLeisureFavorites();
        _search.Clear();
        _favoriteLeisureOnly.SetPressedNoSignal(true);
        RefreshRoomList();
        Check(_roomList.GetChildCount() == 1 && _roomList.HasNode("video-arcade"), "Reloaded favorites");
        FocusBuildEntry("Leisure", "indoor_sky_wheel");
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Check(_leisureFilter == "attractions" && _roomList.HasNode("indoor-sky-wheel") && ActiveTool == "select", "Alias link");
        ShowBuildCategory("Leisure");
        int speed = _runner.Speed;
        long tick = Session.Tick;
        OpenLeisurePreview(Catalog.Get("video-arcade"));
        _runner.SetSpeed(4);
        for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Check(Session.Tick == tick && SimulationPaused, "Manual preview advanced the clock");
        _leisurePreviewDialog.Hide();
        Check(!SimulationPaused && _runner.Speed == 4, "Live speed");
        _runner.SetSpeed(speed);
        GD.Print("LEISURE_CATALOGUE_PASS: 24 complete cards, alias links, persistent favorites and clock isolation.");
    }

    private async Task CheckLeisureManageUi()
    {
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("Leisure management: " + detail);
        }
        const string traffic = "leisure-traffic";
        Check(_roomDetailTab == "Tickets" && !_manageControls.ContainsKey("leisure-preview") && _manageControls.ContainsKey(traffic) &&
            _manageControls.ContainsKey("edit-Price") && _manageControls.ContainsKey("edit-Staff"), "Ticket controls");
        var original = Session.Serialize();
        var karaoke = World.Rooms.Single(r => r.DefinitionId == "karaoke-room");
        ManageWorldRoom(karaoke.Id);
        _manageControls["detail-tab-Tickets"].EmitSignal(BaseButton.SignalName.Pressed);
        foreach (string key in new[] { "leisure-plus", "leisure-minus" })
        {
            var button = (Button)_manageControls[key];
            Check(!button.Disabled, "Cannot change idle schedule");
            button.EmitSignal(BaseButton.SignalName.Pressed);
            Check(Session.LeisureFor(karaoke.Id)!.ScheduleOffsetMinutes == (key == "leisure-plus" ? 5 : 0), key);
        }
        _manageControls[traffic].EmitSignal(BaseButton.SignalName.Pressed);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Check(AnalyticsOpen && _analyticsTab == "Traffic" && _scope.Floor == karaoke.Floor &&
            _analyticsBody.FindChildren("*", "Label", true, false).Cast<Label>().Any(l => l.Text.Contains("Group exits")),
            "Live group exits in Traffic");
        CloseAnalytics();
        Check(Session.Serialize() == original, "Editing and then restoring the schedule changed bookings or payments");
        GD.Print("LEISURE_CONTROLS_PASS: admission, staff, start times and group traffic.");
    }
}
