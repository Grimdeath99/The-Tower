using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

public partial class Main
{
    internal int LobbyHeight { get; private set; } = 1;
    internal bool IsLobbyTool => ActiveTool == "room" && ActiveDefinition == "lobby";
    private Button _lobbyTool = null!;
    private readonly Dictionary<int, Button> _lobbyHeights = [];
    private VBoxContainer _lobbyOptions = null!;
    private Label _lobbyRate = null!;

    private void BuildLobbyControls()
    {
        _lobbyTool = Button("Lobby   ·   Drag   [L]", () => SetTool("room", "lobby"),
            "Drag on G to build an entrance or extend its frontage. Select a height before you drag.");
        _lobbyTool.ToggleMode = true;
        _lobbyTool.Name = "LobbySpan";
        _lobbyTool.Alignment = HorizontalAlignment.Left;
        _sidebarStructure.AddChild(_lobbyTool);
        _lobbyOptions = Column(4);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 3);
        foreach (int height in new[] { 1, 2, 3 })
        {
            var variant = Catalog.GetLobby(height);
            var choice = Button(height == 1 ? "1 Floor" : $"{height} Floors", () => ChooseLobbyHeight(height),
                $"{variant.Name}  ·  {ExactMoney(variant.CostPerBayMinor)} per new bay. First floor above: {FloorName(height)}.");
            choice.Name = "LobbyHeight" + height;
            choice.ToggleMode = true;
            choice.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            choice.CustomMinimumSize = new Vector2(0, 34);
            choice.AddThemeFontSizeOverride("font_size", 12);
            _lobbyHeights.Add(height, choice);
            row.AddChild(choice);
        }
        _lobbyOptions.AddChild(row);
        _lobbyRate = Text("", 14, Accent);
        _lobbyRate.HorizontalAlignment = HorizontalAlignment.Center;
        _lobbyOptions.AddChild(_lobbyRate);
        _sidebarStructure.AddChild(_lobbyOptions);
        RefreshLobbyControls();
    }

    private void ChooseLobbyHeight(int height)
    {
        Canvas.CancelFloorDrag();
        LobbyHeight = height;
        SetTool("room", "lobby");
    }

    private void RefreshLobbyControls()
    {
        _lobbyTool.SetPressedNoSignal(IsLobbyTool);
        _lobbyOptions.Visible = IsLobbyTool;
        foreach (var (height, button) in _lobbyHeights)
            button.SetPressedNoSignal(height == LobbyHeight);
        _lobbyRate.Text = $"{ExactMoney(Catalog.GetLobby(LobbyHeight).CostPerBayMinor)} / new bay";
    }

    internal void CommitLobby(int floor, int first, int end, int height)
    {
        var quote = BuildingSession.QuoteLobby(floor, first, end, height);
        if (!quote.Check.Success || quote.NoChange)
        {
            SetStatus(quote.NoChange ? "Lobby already built. No charge." : "Lobby blocked. " + quote.Check.Message);
            return;
        }
        if (_draftWorld != null)
        {
            StageBlueprint(new("lobby", "lobby", first, floor, end, quote.Added, Height: height));
            return;
        }
        var result = EditSession().BuildLobby(floor, first, end, height);
        if (!result.Success) { SetStatus(result.Message); return; }
        ClearEntitySelection();
        SelectedId = result.EntityId;
        Refresh();
        PlayCue(660);
        SetStatus($"{height}-floor lobby   ·   {quote.NewCount} new {(quote.NewCount == 1 ? "bay" : "bays")}   ·   Paid {ExactMoney(result.CostMinor)}   ·   Drag on G to extend.");
    }
}
