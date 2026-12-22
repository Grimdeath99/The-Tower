using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

internal partial class TitleTests
{
    private async Task ThreadedGame()
    {
        int expected = OS.GetCmdlineUserArgs().Contains("--single-core") ? 1 : Math.Max(1, DistrictProcessors.Available / 2);
        Check(DistrictProcessors.Limit == expected, "CPU limit");
        if (OperatingSystem.IsWindows())
            Check(DistrictProcessors.AffinityCount == DistrictProcessors.Limit, "Process affinity");
        await Game.BuildSecondCrossing();
        long bridge = Game.World.SkyAt(18, 25)!.Id;
        ulong start = Time.GetTicksMsec();
        while (Game.Session.SkyPeople(bridge) == 0)
        {
            Check(Time.GetTicksMsec() - start < 20000, $"No live crossing at {Game.Session.Tick}");
            await Frames(1);
        }
        var original = Game.Session.ForkForSimulation();
        var checkpoint = original.Serialize();
        Press(Key.F5);
        Press(Key.F5);
        await Until(() => Game.Session.Tick > original.Tick + 10 && Game.CheckpointComplete, "live F5");
        Check(Directory.GetFiles(Library, "*.vdsave").Length == 1 &&
            Directory.GetFiles(Library, "*.prev").Length == 0, "double F5 published twice");
        Press(Key.O, true);
        await Until(() => Browser.Visible && Rows.Length == 1 && !Find<Button>("SaveRefresh").Disabled, "open live checkpoint");
        await Click(Rows.Single());
        Check(Rows.Single().FindChild("TowerPreview", true, false) is TextureRect { Texture: not null }, "preview");
        await Click(Find<Button>("RenameSave"));
        var field = Find<LineEdit>("RenameField");
        field.Text = "In transit";
        field.EmitSignal(LineEdit.SignalName.TextChanged, field.Text);
        await Click(Find<ConfirmationDialog>("RenameDialog").GetOkButton());
        await Until(() => Rows.SingleOrDefault()?.TooltipText.StartsWith("In transit") == true, "rename quick save");
        await Click(Find<Button>("SavePrimary"));
        // Freeze the scene's frame pump for the exact load boundary only.
        Game.SetProcess(false);
        await Click(Find<ConfirmationDialog>("SaveConfirm").GetOkButton());
        await Until(() => !Browser.Visible, "restore");
        Check(Game.Session.Serialize() == checkpoint, "reload changed trips, construction or money");
        Game.SetProcess(true);
        await Until(() => Game.Session.Tick >= original.Tick + 200, "resumed crossing");
        original.Advance(checked((int)(Game.Session.Tick - original.Tick)));
        Check(original.Serialize() == Game.Session.Serialize(), "resumed simulation diverged");
        Game.CheckSimulationWorker();
        var exitSave = Game.BeginExitSave();
        if (OS.GetCmdlineUserArgs().Contains("--quit-writing"))
        {
            GD.Print($"THREAD_EXIT: {Path.GetFileName(TestDirectory)} tick={Game.Session.Tick} pending={!exitSave.IsCompleted}");
            GetTree().Quit();
            return;
        }
        Check(GetTree().ChangeSceneToFile("res://Scenes/Title.tscn") == Error.Ok, "scene exit");
        await Until(() => GetTree().CurrentScene is Main m && m.HasNode("TitleScreen"), "scene shutdown");
        Check(exitSave.IsCompletedSuccessfully && File.Exists(Path.Combine(Library, exitSave.Result.Id + ".vdsave")),
            "shutdown dropped the accepted save");
        GD.Print($"THREAD_SMOKE_PASS: available={DistrictProcessors.Available} limit={DistrictProcessors.Limit} affinity={DistrictProcessors.AffinityCount} budget={DistrictProcessors.Budget}. Drag, live F5, preview, rename, load, resume, exit.");
    }
}

public partial class Main
{
    internal bool CheckpointComplete => _backgroundSave == null;
    internal Task<SaveEntry> BeginExitSave() => _saves.Write(SaveKind.Manual, "Exit checkpoint");

    internal void CheckSimulationWorker()
    {
        bool expected = DistrictProcessors.Limit > 1 && !OS.GetCmdlineUserArgs().Contains("--serial-simulation");
        if (_simulation.Failure != null || _simulation.CompletedBatches == 0 || _simulation.Threaded != expected)
            throw new InvalidOperationException("Simulation worker failed. " + _simulation.Failure);
    }

    internal async Task BuildSecondCrossing()
    {
        async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        static void Build(CommandResult result)
        {
            if (!result.Success) throw new InvalidOperationException(result.Message);
        }
        var game = SkySite(false);
        foreach (int floor in new[] { 21, 25 })
        {
            Build(game.BuildSkyLobby(floor, 8, 16, floor == 21 ? 1 : 3));
            Build(game.BuildSkyLobby(floor, 24, 32, floor == 21 ? 1 : 2));
        }
        game.Advance(Catalog.SkyRates.LobbyWorkTicks);
        Build(game.BuildSkybridge(21, 15, 24));
        game.Advance(Catalog.SkyRates.BridgeWorkTicks);
        _saves.BeginTower();
        Session = game;
        ResetSessionView();
        _runner.SetSpeed(0);
        ShowBuildCategory("Structure");
        SetTool("skybridge");
        Canvas.ChangeZoom(.85f / Canvas.Zoom);
        FramePlacement(19, 25);
        await Frame();
        await PointerDrag(15, 25, 24, 25);
        if (World.SkyAt(18, 25) == null) throw new InvalidOperationException("Floor 25 drag failed. " + _status.Text);
        SetTool("select");
        SwitchSpeed(4);
        ulong start = Time.GetTicksMsec();
        while (World.SkyAt(18, 25)!.WorkRemaining > 0)
        {
            if (Time.GetTicksMsec() - start > 10000) throw new TimeoutException("Construction stalled");
            await Frame();
        }
        for (int f = 26; f <= 30; f++) Build(EditSession().BuildRoom("office", 32, f));
        SelectView("Traffic");
        Canvas.ChangeZoom(1.05f);
        FramePlacement(19, 25);
    }
}
