using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

internal sealed record BlueprintPlacement(string Tool, string Definition, int X, int Floor, int LastExclusive = 0, System.Numerics.BigInteger Added = default, long Cost = 0, int Height = 1)
{
    public CommandResult Build(GameSession game) => Tool switch
    {
        "floor" => game.BuildFloorSpan(Floor, X, LastExclusive),
        "sky-lobby" => game.BuildSkyLobby(Floor, X, LastExclusive, Height),
        "skybridge" => game.BuildSkybridge(Floor, X, LastExclusive - 1),
        "lobby" => game.BuildLobby(Floor, X, LastExclusive, Height),
        _ => game.BuildRoom(Definition, X, Floor)
    };
}

public partial class Main
{
    private readonly List<BlueprintPlacement> _draft = new();
    private GameSession? _draftWorld;
    private string? _draftOrigin;
    private Control _planBar = null!;
    private Button _planStart = null!, _planUndo = null!, _planCommit = null!;
    private Label _planPrice = null!;
    internal IReadOnlyList<BlueprintPlacement> DraftPlacements => _draft;

    private void BuildBlueprintControls(HBoxContainer tools, VBoxContainer center)
    {
        _planStart = IconAction("layers", OpenSidebarBlueprint, "Blueprint · Stage rooms and floors before purchase", 25, "70cdfb");
        tools.AddChild(_planStart);
        var row = new HBoxContainer();
        _planPrice = Wrap("", 13, Ink);
        _planPrice.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(_planPrice);
        _planUndo = Button("Undo", UndoBlueprint);
        _planCommit = Button("Build plan", CommitBlueprint);
        row.AddChild(_planUndo);
        row.AddChild(Button("Discard", () => { ClearBlueprint(); SetTool("select"); SetStatus("Blueprint discarded."); }));
        row.AddChild(_planCommit);
        _planBar = Surface(row, "183657", 10, 4);
        center.AddChild(_planBar);
        _planBar.Visible = false;
    }

    private GameSession CloneSession() => GameSession.Deserialize(Catalog, _rules, _locations, Session.Serialize());

    private void BeginBlueprint()
    {
        _draftOrigin = Session.Serialize();
        _draftWorld = GameSession.Deserialize(Catalog, _rules, _locations, _draftOrigin);
        _planBar.Visible = true;
        _planStart.Disabled = true;
        SetTool("floor");
        SetStatus(_draftWorld.HasGroundLobby ? "Blueprint open. Drag floors and lobbies or click to stage facilities."
            : "Blueprint open. Stage a lobby on G with L before adding floors.");
        UpdateBlueprintControls();
    }

    private void ClearBlueprint()
    {
        _draft.Clear();
        _draftWorld = null;
        RefreshCardBudget();
        _draftOrigin = null;
        _planBar.Visible = false;
        _planStart.Disabled = false;
    }

    private void StageBlueprint(BlueprintPlacement placement)
    {
        var result = placement.Build(_draftWorld!);
        if (!result.Success) { SetStatus(result.Message); return; }
        _draft.Add(placement with { Cost = result.CostMinor });
        UpdateBlueprintControls();
        SetStatus("Footprint added to the blueprint. Add another, undo, or build the plan.");
    }

    private void UpdateBlueprintControls()
    {
        RefreshCardBudget();
        var total = _draft.Sum(p => p.Cost);
        _planPrice.Text = $"Blueprint   ·   {_draft.Count} items   ·   {ExactMoney(total)}";
        _planCommit.Disabled = _planUndo.Disabled = _draft.Count == 0;
        Canvas.QueueRedraw();
    }

    private bool ReplayBlueprint(GameSession candidate)
    {
        foreach (var placement in _draft)
        {
            var result = placement.Build(candidate);
            if (result.Success) continue;
            SetStatus($"Blueprint blocked on floor {FloorName(placement.Floor)}. {result.Message}");
            return false;
        }
        return true;
    }

    private void UndoBlueprint()
    {
        if (_draft.Count == 0) return;
        _draft.RemoveAt(_draft.Count - 1);
        var candidate = GameSession.Deserialize(Catalog, _rules, _locations, _draftOrigin!);
        if (!ReplayBlueprint(candidate)) return;
        _draftWorld = candidate;
        UpdateBlueprintControls();
    }

    private void CommitBlueprint()
    {
        if (_draft.Count == 0) return;
        var candidate = CloneSession();
        if (!ReplayBlueprint(candidate)) return;
        var cost = World.CashMinor - candidate.World.CashMinor;
        ReplaceEditedSession(candidate);
        ClearBlueprint();
        SetTool("select");
        Refresh();
        SetStatus($"Blueprint built for {ExactMoney(cost)}.");
        PlayCue(660);
    }

    private void VerifyBlueprintCommands()
    {
        if (!Session.BuildLobby(0, 0, 6, 1).Success) throw new InvalidOperationException("Blueprint entrance fixture failed.");
        var before = Session.Serialize();
        BeginBlueprint();
        CommitFloor(1, 0, World.SiteWidth);
        SetTool("room", "office");
        ClickAt(0, 1);
        ClickAt(0, 1);
        if (_draft.Count != 2 || Session.Serialize() != before) throw new InvalidOperationException("Drafts must isolate cash and reject overlap.");
        UndoBlueprint();
        if (_draft.Count != 1 || _draftWorld!.World.Rooms.Count != 1 || !_draftWorld.HasGroundLobby) throw new InvalidOperationException("Blueprint undo left an occupied footprint.");
        ClickAt(0, 1);
        var cost = World.FloorCostMinor + Catalog.Get("office").CostMinor;
        var cash = World.CashMinor;
        CommitBlueprint();
        if (World.Rooms.Count != 2 || World.CashMinor != cash - cost || _draftWorld != null)
            throw new InvalidOperationException("Blueprint commit did not charge and construct the whole plan.");
        BeginBlueprint();
        ClickAt(0, 2);
        var committed = Session.Serialize();
        ClearBlueprint();
        if (Session.Serialize() != committed) throw new InvalidOperationException("Discard changed the tower.");
        BeginBlueprint();
        SetTool("room", "office");
        ClickAt(6, 1);
        ClickAt(12, 1);
        if (!Session.BuildRoom("office", 12, 1).Success) throw new InvalidOperationException("Blueprint conflict fixture failed.");
        var afterConflict = Session.Serialize();
        CommitBlueprint();
        if (Session.Serialize() != afterConflict || _draft.Count != 2)
            throw new InvalidOperationException("A failed blueprint charged or applied an earlier placement.");
        ClearBlueprint();
        GD.Print("BLUEPRINT_PASS: previews, undo, complete purchase, discard and rollback after a conflicting edit.");
    }
}
