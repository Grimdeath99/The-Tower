using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private bool _activityRoomMode;
    private Button _activitySwitch = null!, _activityPrevious = null!, _activityNext = null!, _activityTraffic = null!;
    private VBoxContainer _activityOverview = null!, _activityRoomPage = null!;
    private OptionButton _activityLobby = null!;
    private Label _activityPageNumber = null!, _activityRoomHint = null!;
    private int _activityPage;
    private long[] _activityEntrances = [];
    private readonly List<(Control Row, Label Name, Label Detail, Label Count)> _activityRoomLines = [];
    private const int ActivityPageSize = 10;

    private void SetActivityPage(bool rooms)
    {
        _activityEpoch++;
        _activityRoomMode = rooms;
        _activityPage = 0;
        _activityReport = null;
        _activityDelay = 0;
        _activityScroll.ScrollVertical = 0;
        _activityScroll.Hide();
        _activityOverview.Visible = !rooms;
        _activityRoomPage.Visible = rooms;
        _activitySwitch.Text = rooms ? "Overview" : "Rooms";
        if (!rooms) return;
        _activityLobby.Clear();
        var entrances = Session.World.Rooms.Where(r => r.DefinitionId == "lobby" && r.Floor == 0 &&
            Session.OperationFor(r.Id)?.Open == true).OrderBy(r => r.X).ToArray();
        _activityEntrances = entrances.Select(r => r.Id).ToArray();
        foreach (var entrance in entrances) _activityLobby.AddItem($"Ground lobby   ·   Bay {entrance.X + 1}");
        int choice = Array.IndexOf(_activityEntrances, Session.DailyTrafficEntrance ?? -1);
        if (entrances.Length > 0) _activityLobby.Select(Math.Max(0, choice));
        else _activityLobby.AddItem("No open ground lobby");
        _activityLobby.Disabled = entrances.Length == 0;
        _activityRoomHint.Text = Session.UsesLegacyDailyTiming
            ? "This save uses its original arrival times. Choose a lobby to enable staggered arrivals."
            : "People waiting outside are excluded. Staff are counted separately.";
        RefreshIntakeChoice();
    }

    private void RefreshIntakeChoice()
    {
        long? lobby = _activityEntrances.Length == 0 ? null : _activityEntrances[_activityLobby.Selected];
        bool active = Session.DailyTrafficEnabled && Session.DailyTrafficEntrance == lobby;
        _activityTraffic.Disabled = !lobby.HasValue;
        _activityTraffic.Text = Session.UsesLegacyDailyTiming ? "Enable daily traffic" : active ? "Stop new visits" : Session.DailyTrafficEnabled ? "Use this lobby" : "Start daily visits";
    }

    private void ChangeIntake()
    {
        if (!_activityRoomMode || _activityEntrances.Length == 0) return;
        long lobby = _activityEntrances[_activityLobby.Selected];
        bool active = Session.DailyTrafficEnabled && Session.DailyTrafficEntrance == lobby;
        var result = EditSession().SetDailyTraffic(active && !Session.UsesLegacyDailyTiming ? null : lobby);
        _activityRoomHint.Text = result.Message;
        _activityDelay = 0;
        RefreshIntakeChoice();
    }

    private void BuildRoomActivityPage(VBoxContainer parent)
    {
        var list = _activityRoomPage = Column(8);
        parent.AddChild(list);
        var intake = Row(9);
        intake.AddChild(_activityLobby = FleetChoice("ActivityLobby", "Entrance for new daily visits"));
        _activityLobby.ItemSelected += _ => RefreshIntakeChoice();
        intake.AddChild(_activityTraffic = FleetButton("ActivityTraffic", "Stop new visits", ChangeIntake));
        list.AddChild(intake);
        list.AddChild(_activityRoomHint = Wrap("", 15, Muted));
        var buttons = Row(8);
        buttons.AddChild(_activityPrevious = FleetButton("PreviousRooms", "Previous", () => Turn(-1)));
        buttons.AddChild(_activityPageNumber = Text("", 15, Accent));
        buttons.AddChild(_activityNext = FleetButton("NextRooms", "Next", () => Turn(1)));
        list.AddChild(buttons);
        void Turn(int amount)
        {
            if (_activityReport == null) return;
            _activityPage += amount;
            DisplayRoomActivity(_activityReport.Rooms);
            _activityScroll.ScrollVertical = 0;
        }
        for (int i = 0; i < ActivityPageSize; i++)
        {
            var line = Row(8);
            var col = Column(1);
            col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            col.SizeFlagsStretchRatio = 2;
            var name = Wrap("", 17, Ink);
            var detail = Wrap("", 14, Muted);
            col.AddChild(name);
            col.AddChild(detail);
            line.AddChild(col);
            var count = Wrap("", 16, Accent);
            count.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            count.HorizontalAlignment = HorizontalAlignment.Right;
            line.AddChild(count);
            var tile = Surface(line, "102338", 10, 5);
            list.AddChild(tile);
            _activityRoomLines.Add((tile, name, detail, count));
        }
    }

    private void DisplayRoomActivity(LiveRoom[] rooms)
    {
        int last = Math.Max(0, rooms.Length - 1) / ActivityPageSize;
        _activityPage = Math.Clamp(_activityPage, 0, last);
        int start = ActivityPageSize * _activityPage;
        _activityPageNumber.Text = rooms.Length == 0 ? "No rooms" : $"{start + 1}–{Math.Min(start + ActivityPageSize, rooms.Length)} of {rooms.Length}";
        _activityPrevious.Disabled = _activityPage == 0;
        _activityNext.Disabled = _activityPage >= last;
        for (int i = 0; i < _activityRoomLines.Count; i++)
        {
            var line = _activityRoomLines[i];
            line.Row.Visible = start + i < rooms.Length;
            if (!line.Row.Visible) continue;
            var room = rooms[start + i];
            var status = room.Activity;
            line.Name.Text = $"{FloorName(room.Floor)}   ·   {room.Name}";
            line.Detail.Text = $"Bay {room.Bay}   ·   {status.State}" + (room.AutoVisits ? "" : "   ·   arrivals off");
            string count = status.Capacity > 0 ? $"{status.Present} / {status.Capacity}" : $"{status.Present}";
            line.Count.Text = $"{count} inside   ·   {status.StaffInside} staff";
            line.Count.AddThemeColorOverride("font_color", status.State == "busy" ? new Color("ffc477") : Accent);
        }
    }
}
