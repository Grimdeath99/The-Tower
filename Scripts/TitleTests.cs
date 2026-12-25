using Godot;
using System.IO;

namespace VerticalDistrict.Game;

/// <summary>Isolated viewport regression. This node survives scene replacement only during --title-smoke.</summary>
internal partial class TitleTests : Node
{
    // A packed build can resolve res:// relative to the executable. The portable
    // file dialog resolves relative paths against its own current folder instead.
    internal static readonly string TestDirectory = Path.GetFullPath(
        ProjectSettings.GlobalizePath("res://artifacts/title-tests/" + Guid.NewGuid().ToString("N"))).Replace('\\', '/');
    internal static void Attach(SceneTree tree)
    {
        if (tree.Root.HasNode("TitleTests")) return;
        Directory.CreateDirectory(TestDirectory);
        Callable.From(() => tree.Root.AddChild(new TitleTests { Name = "TitleTests" })).CallDeferred();
    }

    private Main Game => (Main)GetTree().CurrentScene;
    private SaveBrowser Browser => Game.GetNode<SaveBrowser>("SaveBrowser");
    private Control? Focus => Browser.Visible ? Browser.GuiGetFocusOwner() : GetViewport().GuiGetFocusOwner();
    private Button[] Rows => Browser.FindChildren("Slot_*", "Button", true, false).OfType<Button>().ToArray();
    private string Library => Path.Combine(TestDirectory, "vd_saves");
    private TitleScreen Home => Game.GetNode<TitleScreen>("TitleScreen");
    private Button Item(string name) => Home.GetNode<Button>("Home/" + name);
    private T Find<T>(string name) where T : Node => (T)Game.FindChild(name, true, false);
    private string Manual => Directory.GetFiles(Library, "*.vdsave").FirstOrDefault() ?? "";
    private static void Check(bool success, string detail)
    {
        if (!success) throw new InvalidOperationException(detail);
    }

    private async Task Frames(int count = 3)
    {
        for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private async Task Until(Func<bool> ready, string condition)
    {
        var time = Time.GetTicksMsec();
        while (!ready())
        {
            if (Time.GetTicksMsec() - time > 8000)
            {
                string details = GetTree().CurrentScene is Main && Browser.Visible
                    ? $" · {Find<Label>("SaveStatus").Text} · focus {Focus?.Name} · browser {Browser.Size} · new {Find<Button>("NewSave").GetGlobalRect()}" : "";
                throw new TimeoutException("Waiting for " + condition + details);
            }
            await Frames(1);
        }
        await Frames();
    }

    private void Press(Key key, bool command = false)
    {
        foreach (bool down in new[] { true, false })
            GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down, CtrlPressed = command }, true);
    }

    private async Task Click(Control target)
    {
        var point = target.GetGlobalTransformWithCanvas() * (target.Size / 2);
        var viewport = GetViewport();
        if (target.GetWindow() != GetWindow()) point += target.GetWindow().Position;
        viewport.PushInput(new InputEventMouseMotion { Position = point }, true);
        foreach (bool down in new[] { true, false })
            viewport.PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = point }, true);
        await Frames();
    }

    private async Task Capture(string name)
    {
        if (DisplayServer.GetName() == "headless") return;
        await ToSignal(GetTree().CreateTimer(.17), SceneTreeTimer.SignalName.Timeout);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        using var image = GetViewport().GetTexture().GetImage();
        var target = OS.GetCmdlineUserArgs().Contains("--save-captures") ? Path.Combine(TestDirectory, name + ".png")
            : ProjectSettings.GlobalizePath("res://artifacts/title-" + name + ".png");
        Check(image.SavePng(target) == Error.Ok, "Screenshot " + name);
    }

    private async Task CheckHome()
    {
        await Until(() => GetTree().CurrentScene is Main main && main.HasNode("TitleScreen")
            && Find<Label>("ContinueDetails").Text != "Checking saves…" && Find<DistrictAudio>("DistrictAudio").MusicPlaying, "title and music");
        Check(Game.Session == null && Game.Canvas == null && Game.FindChildren("TitleScreen", "", true, false).Count == 1
            && Game.FindChildren("TitleMusic", "", true, false).Count == 1, "Duplicate title, music or live gameplay");
        Check(Focus == (Item("Continue").Disabled ? Item("NewGame") : Item("Continue")), "Unexpected initial focus " + Focus?.Name);
    }

    private async Task LayoutChecks()
    {
        var window = GetWindow();
        var original = window.Size;
        foreach (var size in new Vector2I[] { new(1280,720), new(1920,1080), new(2560,1440), new(2560,1080) })
        {
            window.Size = size;
            await Frames(5);
            Check(Home.GetGlobalRect().Encloses(Item("Quit").GetGlobalRect()) &&
                Item("Continue").Position.X == Item("Quit").Position.X &&
                Item("NewGame").GetRect().End.Y < Item("LoadGame").Position.Y, "Menu bounds at " + size);
            GD.Print($"TITLE_LAYOUT: requested {size}, window {window.Size}, canvas {Home.Size}");
            await Capture(size.X + "x" + size.Y);
        }
        window.Size = original;
        await Frames(5);
    }

    private SettingsControls Settings => Game.GetNode<SettingsControls>("SettingsScreen");
    private T Setting<T>(string name) where T : Control => (T)Settings.FindChild(name, true, false);

    private async Task CheckSettings()
    {
        await Click(Item("Settings"));
        Check(Focus == Setting<Button>("TabDisplay") && Game.Session == null && !Settings.Dirty, "Settings focus and initial draft");
        Press(Key.Down);
        Check(Focus == Setting<Button>("TabAudio"), "Audio tab navigation");
        Press(Key.Right);
        Check(Focus == Setting<HSlider>("MasterVolume"), "Master volume focus");
        Press(Key.Down);
        Check(Focus == Setting<HSlider>("MusicVolume"), "Music volume focus");
        Press(Key.Home);
        await Frames();
        Check(AudioServer.IsBusMute(AudioServer.GetBusIndex("Music")), "Title music mute");
        Press(Key.Right);
        await Frames();
        var gain = Settings.Draft.MusicVolume;
        Check(gain > 0 && !AudioServer.IsBusMute(AudioServer.GetBusIndex("Music")), "Menu music gain");
        Setting<HSlider>("EffectsVolume").Value = 0;
        Check(AudioServer.IsBusMute(AudioServer.GetBusIndex("Effects"))
            && !AudioServer.IsBusMute(AudioServer.GetBusIndex("Interface")), "Effects and interface channel isolation");
        Setting<HSlider>("InterfaceVolume").Value = 0;
        Check(AudioServer.IsBusMute(AudioServer.GetBusIndex("Interface")), "Interface mute");

        await Click(Setting<Button>("TabInterface"));
        var audioDraft = Settings.Draft;
        Check(Game.InterfaceOpen && Setting<CheckButton>("InterfaceAuto").ButtonPressed, "Interface page missing Auto");
        Setting<HSlider>("TextScale").Value = 150;
        await Frames(5);
        Check(Game.UiTextFactor == 1.5f && Settings.Draft == audioDraft, "Text preview changed settings draft");
        Check(Game.SizingDirty && Game.AppliedSizing.Text == 100, "Text preview committed early");
        Setting<CheckButton>("ReducedMotion").GrabFocus();
        Press(Key.Enter);
        await Frames();
        Check(!Find<TitleBackdrop>("TitleBackdrop").IsProcessing() && Settings.Dirty, "Reduced motion preview");
        await Capture("settings");
        await Click(Setting<Button>("Apply"));
        Check(!Settings.Dirty && Setting<Button>("Apply").Disabled && Game.AppliedSizing.Text == 150,
            "Apply did not commit the whole draft or closed settings");
        Press(Key.Escape);
        await Frames();
        Check(Focus == Item("Settings"), "Settings focus restoration");
        await Capture("large-text");
        var persisted = DistrictSettings.Load(Path.Combine(TestDirectory, "settings.cfg")).Current;
        Check(persisted.ReducedMotion && persisted.Volume == 0
            && persisted.InterfaceVolume == 0 && Math.Abs(persisted.MusicVolume - gain) < .001, "Saved preferences");

        Press(Key.F6);
        await Frames();
        Check(Game.InterfaceOpen, "F6 did not open Interface on Home");
        Find<HSlider>("TextScale").Value = 100;
        await Frames(5);
        Press(Key.Escape);
        await Frames(5);
        Check(Game.UiTextFactor == 1.5f && Focus == Item("Settings"), "Cancel did not restore title typography");
        Press(Key.F6);
        await Frames();
        Find<HSlider>("TextScale").Value = 100;
        await Frames(4);
        await Click(Setting<Button>("Apply"));
        await Frames(5);
        Check(Game.UiTextFactor == 1 && Focus == Item("Settings"), "Title size reset");
    }

    private async Task CheckSetup()
    {
        Press(Key.Enter);
        await Frames();
        Check(Focus == Find<LineEdit>("TowerName"), "Setup focus");
        Press(Key.Down);
        Press(Key.Down);
        var location = Find<OptionButton>("Location");
        Check(location.ItemCount == 13 && Focus == location, "Location count or navigation");
        Press(Key.Enter);
        await Frames();
        var popup = location.GetPopup();
        Check(popup.Visible, "Keyboard location selection did not open");
        for (int index = 0; index < 12; index++) Press(Key.Down);
        Check(popup.GetFocusedItem() == 12, "Location selection did not advance");
        Press(Key.Enter);
        await Frames(8);
        Check(location.Selected == 12, "Did not select Hawaii, active index " + location.Selected);
        await Capture("setup");
        Press(Key.Escape);
        await Frames();
        Check(Game.Session == null && !File.Exists(Manual) && Focus == Item("NewGame"), "Cancelled setup created a district or lost focus");
        Press(Key.Up);
        Check(Focus == Item("Quit"), "Disabled Continue trapped upward focus");
        Press(Key.Down);
        Check(Focus == Item("NewGame"), "Disabled Continue trapped downward focus");
        Press(Key.Down);
        Press(Key.Enter);
        await Until(() => Focus?.Name == "CreateDistrict", "Load Game empty state");
        await Capture("empty");
        Press(Key.Enter);
        await Frames();
        Check(Home.HasNode("Setup"), "Empty listing did not open setup");
        Press(Key.Escape);
        await Click(Item("LoadGame"));
        await Until(() => Focus?.Name == "CreateDistrict", "Load Game reopened");
        Press(Key.Escape);
        Check(Focus == Item("LoadGame"), "Load Game focus restoration");
        Press(Key.Down);
        Press(Key.Down);
        Press(Key.Enter);
        await Frames();
        Check(Focus?.Name == "Back" && Home.HasNode("Credits"), "Credits navigation");
        await Capture("credits");
        Press(Key.Pagedown);
        await Frames();
        Check(Home.GetNode<ScrollContainer>("Credits/Scroll").ScrollVertical > 0, "Credits did not scroll");
        Press(Key.Enter);
        Check(Focus == Item("Credits"), "Credits focus restoration");
    }

    private void Choose(string field, int index)
    {
        var choice = Find<OptionButton>(field);
        choice.Select(index);
        choice.EmitSignal(OptionButton.SignalName.ItemSelected, index);
    }

    private async Task CheckLocalStart()
    {
        var original = GetWindow().Size;
        GetWindow().Size = new(1280, 720);
        await Frames(5);
        await Click(Item("NewGame"));
        Choose("Location", 1);
        Choose("Scenario", (int)DistrictScenario.LobbyOnly);
        Check(Find<OptionButton>("CareerGoal").IsVisibleInTree(), "Career lobby goal hidden");
        Choose("Scenario", (int)DistrictScenario.SandboxLobby);
        Check(!Find<OptionButton>("CareerGoal").IsVisibleInTree(), "Sandbox lobby has a career goal");
        Check(Find<Label>("SiteNotes").Text.Contains("40-bay") &&
            Find<Label>("SiteNotes").Text.Contains("240 imports unlocked"), "Lobby and imports preview");
        var picker = Find<OptionButton>("Scenario");
        picker.GrabFocus();
        Press(Key.Enter);
        await Frames();
        Check(picker.GetPopup().Visible, "Starting point selector did not open.");
        Press(Key.Down);
        Press(Key.Enter);
        await Frames(5);
        Check(picker.Selected == (int)DistrictScenario.Furnished &&
            Home.GetGlobalRect().Encloses(Find<Button>("StartGame").GetGlobalRect()) &&
            !Find<OptionButton>("Mode").IsVisibleInTree() && !Find<OptionButton>("CareerGoal").IsVisibleInTree() &&
            Find<Label>("SiteNotes").Text.Contains("Japan · 90 rooms"), "Furnished sandbox preview");
        await Click(Find<Button>("StartGame"));
        await Until(() => Game.Canvas != null, "furnished sandbox");
        var local = Game.World.Rooms.Select(room => Game.World.Catalog.Get(room.DefinitionId).Local)
            .OfType<VerticalDistrict.Core.LocalRoom>().ToArray();
        Check(Game.Session is { Sandbox: true, LocationId: "osaka" } && Game.World.Rank == 7 &&
            local.Length == 18 && local.All(room => room.OriginId == "osaka" && !room.IsNew), "Wrong furnished room selection");
        await Capture("furnished-osaka");
        await ReturnToTitle(false);
        await Click(Item("NewGame"));
        Choose("Scenario", (int)DistrictScenario.SandboxLobby);
        await Frames(5);
        await Capture("lobby-only-setup");
        await Click(Find<Button>("StartGame"));
        await Until(() => Game.Canvas != null, "Tokyo lobby-only sandbox");
        Check(Game.Session is { Sandbox: true, LocationId: "tokyo", HasStarterDeck: true } &&
            Game.World.Rank == 7 && Game.World.Rooms.Count == 1 &&
            Game.Session.GroundFrontage() == VerticalDistrict.Core.ConstructionWorld.SpanMask(0, 40),
            "Sandbox lobby opened a different layout");
        await Capture("lobby-only-tokyo");
        await ReturnToTitle(false);
        GetWindow().Size = original;
        await Frames(5);
    }

    private async Task StartTower()
    {
        await Click(Item("NewGame"));
        Find<LineEdit>("TowerName").Text = "Harbor Lights";
        Choose("Location", 12);
        Choose("Site", 2);
        Choose("Scenario", (int)DistrictScenario.Compact);
        await Frames();
        Check(Find<Label>("SiteNotes").Text.Contains("Docks from rank") && Game.Session == null, "Site preview");
        await Capture("hawaii");
        Find<Button>("StartGame").GrabFocus();
        Press(Key.Enter);
        Press(Key.Enter);
        Check(Home.HasNode("Loading"), "Repeated start");
        await Until(() => Game.Canvas != null, "construction");
        Check(!Game.HasNode("TitleScreen") && !Find<DistrictAudio>("DistrictAudio").MusicPlaying &&
            Game.FindChildren("TowerCanvas", "", true, false).Count == 1, "Gameplay did not replace title");
        Check(Game.Session!.TowerName == "Harbor Lights" && Game.Session.LocationId == "hawaii" &&
            Game.Session.SiteId == "waterfront" && Game.World.Rank == 1 && Game.World.Floors.Count == 4, "Wrong start profile");
        await Until(() => Game.Session.Tick > 2, "simulation ticking");
        Press(Key.Space);
        await Frames();
        await Capture("gameplay");
    }

    private async Task ReturnToTitle(bool save)
    {
        await Click(Find<Button>("ManageTab"));
        var district = Find<Button>("ManageDistrict");
        Find<ScrollContainer>("SidebarScroll").EnsureControlVisible(district);
        await Frames();
        await Click(district);
        async Task ClickReturn()
        {
            var entry = Game.FindChildren("*", "Button", true, false).OfType<Button>()
                .First(b => b.Text == "Return to title" && b.IsVisibleInTree());
            Find<ScrollContainer>("ManageDetailScroll").EnsureControlVisible(entry);
            await Frames();
            await Click(entry);
        }
        await ClickReturn();
        var prompt = Find<ConfirmationDialog>("ReturnPrompt");
        Check(prompt.Visible && Game.BlocksWorldInput, "No return confirmation");
        if (save)
        {
            Press(Key.Escape);
            await Frames();
            Check(!prompt.Visible && Game.Session != null && !File.Exists(Manual), "Cancel return");
            await ClickReturn();
            await Capture("return");
            prompt.GetOkButton().GrabFocus();
            Press(Key.Enter);
            await Until(() => Browser.Visible && !Find<Button>("NewSave").Disabled, "save and return browser");
            Check(Focus?.Name == "SaveName" && Find<LineEdit>("SaveName").Text == "Harbor Lights", "Default save name");
            await Click(Find<Button>("NewSave"));
        }
        else
        {
            var discard = prompt.FindChildren("*", "Button", true, false).OfType<Button>()
                .First(b => b.Text == "Leave without saving");
            discard.GrabFocus();
            Press(Key.Enter);
        }
        await CheckHome();
    }

    private async Task CheckEmptySite()
    {
        await Click(Item("NewGame"));
        for (int key = 0; key < 5; key++) Press(Key.Down);
        Check(Focus == Find<OptionButton>("CareerGoal"), "Keyboard path to career goal");
        Press(Key.Down);
        Check(Focus == Find<OptionButton>("CareerDifficulty"), "Keyboard path to career difficulty");
        Press(Key.Down);
        Check(Focus == Find<Button>("StartGame"), "Keyboard path to Start Game");
        await Click(Focus!);
        await Until(() => Game.Canvas != null, "empty district");
        Check(Game.Session.LocationId == "tokyo" && Game.Session.SiteId == "central"
            && Game.World.Rooms.Count == 0 && Game.World.CashMinor == 250_000_000, "Empty site profile");
        Press(Key.L);
        await Frames();
        Check(Game.ActiveTool == "room" && Game.ActiveDefinition == "lobby", "Lobby tool");
        var point = Game.Canvas.GetGlobalTransformWithCanvas() * Game.Canvas.CellCenter(12, 0);
        foreach (bool down in new[] { true, false })
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = point }, true);
        await Frames();
        Check(Game.World.Rooms.Any(r => r.DefinitionId == "lobby"), "First player construction");
        await ReturnToTitle(false);
        Check(!File.Exists(Manual) && Item("Continue").Disabled, "Discarding wrote a save");
    }

    private async Task CheckRecovery(byte[] saved)
    {
        var path = Manual;
        foreach (var problem in new[] { "corrupt", "unsupported", "missing" })
        {
            var broken = problem == "corrupt" ? "{" : "{\"schemaVersion\":999}";
            if (problem == "missing") File.Move(path, path + ".held");
            else File.WriteAllText(path, broken);
            Press(Key.Enter);
            await Until(() => Browser.Visible && Focus?.Name == "CreateDistrict", problem + " save failure");
            Check(Game.Session == null && Item("Continue").Disabled && !Item("NewGame").IsVisibleInTree(), "Invalid load changed session");
            if (problem != "missing") Check(File.ReadAllText(path) == broken, "Damaged file replaced");
            else Check(!File.Exists(path), "Missing file re-created");
            await Capture(problem);
            File.WriteAllBytes(path, saved);
            Press(Key.Escape);
            await Click(Item("LoadGame"));
            await Until(() => Browser.Visible && Rows.Length == 1 && Rows[0].TooltipText.Contains("Harbor Lights"), "recovered listing");
            Press(Key.Escape);
            Check(!Item("Continue").Disabled, "Continue did not refresh");
            Item("Continue").GrabFocus();
        }
    }

    public override async void _Ready()
    {
        try
        {
            await CheckHome();
            Check(Item("Continue").Disabled, "Fresh installation");
            if (OS.GetCmdlineUserArgs().Any(arg => arg is "--thread-smoke" or "--thread-profile" or "--cpu-smoke" or "--cpu-profile"))
            {
                await StartTower();
                if (OS.GetCmdlineUserArgs().Contains("--thread-profile")) await Game.ProfileSimulation();
                else if (OS.GetCmdlineUserArgs().Contains("--cpu-profile")) await Game.ProfileCpu();
                else if (OS.GetCmdlineUserArgs().Contains("--cpu-smoke"))
                {
                    Press(Key.Space);
                    await Until(() => Game.CpuDecision.Activity != null, "CPU activity sample");
                    Press(Key.F8);
                    await Until(() => Game.SettingsActive && Find<Button>("TabPerformance").HasFocus(), "F8 settings");
                    await Capture("cpu");
                    Press(Key.Escape);
                    await Frames();
                    await Game.VerifyPerformanceMenu();
                    await Game.CheckCpuClock();
                }
                else await ThreadedGame();
                if (OS.GetCmdlineUserArgs().Contains("--quit-writing")) return;
                Find<DistrictAudio>("DistrictAudio").StopAll();
                await ToSignal(GetTree().CreateTimer(.35), SceneTreeTimer.SignalName.Timeout);
                GetTree().Quit();
                return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--save-only"))
            {
                await StartTower();
                Press(Key.S, true);
                await Until(() => Browser.Visible && !Find<Button>("NewSave").Disabled, "first manual save");
                await Click(Find<Button>("NewSave"));
                await Until(() => !Browser.Visible, "saved");
                await CheckSaveBrowser(Game.Session.Serialize());
                Find<DistrictAudio>("DistrictAudio").StopAll();
                await ToSignal(GetTree().CreateTimer(.35), SceneTreeTimer.SignalName.Timeout);
                GetTree().Quit();
                return;
            }
            Press(Key.Escape);
            await Frames();
            await Capture("home");
            await LayoutChecks();
            await CheckSetup();
            await CheckSettings();
            await CheckEmptySite();
            await CheckLocalStart();
            await StartTower();
            var saved = Game.Session.Serialize();
            await ReturnToTitle(true);
            var original = Manual;
            var stored = File.ReadAllBytes(original);
            Check(Find<Label>("ContinueDetails").Text.Contains("Harbor Lights"), "Save and return");
            Check(!Find<TitleBackdrop>("TitleBackdrop").IsProcessing() && AudioServer.IsBusMute(AudioServer.GetBusIndex("Interface")), "Settings on re-entry");
            await Capture("continue");
            Press(Key.Enter);
            Press(Key.Enter);
            await Until(() => Game.Canvas != null, "Continue");
            Check(Game.Session.Serialize() == saved, "Continue changed the paused session");
            await ReturnToTitle(false);
            await CheckRecovery(stored);
            await Click(Item("LoadGame"));
            await Until(() => Browser.Visible && Rows.Length == 1 && Rows[0].TooltipText.Contains("Harbor Lights"), "load selection");
            await Capture("load");
            await Click(Rows.Single());
            await Click(Find<Button>("SavePrimary"));
            await Until(() => Game.Canvas != null, "Load Game");
            Check(Game.Session.Serialize() == saved, "Selected load mismatch");
            await CheckSaveBrowser(saved);
            await ReturnToTitle(false);
            await CheckDroppedSave();
            await Click(Item("Settings"));
            await Click(Setting<Button>("TabInterface"));
            Setting<CheckButton>("ReducedMotion").ButtonPressed = false;
            await Click(Setting<Button>("Apply"));
            Press(Key.Escape);
            await Frames(30);
            Check(Find<TitleBackdrop>("TitleBackdrop").IsProcessing() && File.ReadAllBytes(original).SequenceEqual(stored), "Animation isolation");
            Item("Quit").GrabFocus();
            GD.Print("TITLE_SMOKE_PASS: fresh launch, keyboard and pointer, layout, cancelled setup, settings, Hawaii, save and return, Continue, corrupt/unsupported/missing, selected load, repeated entry and motion isolation. Activating Quit.");
            Press(Key.Enter);
            await Frames(80);
            throw new Exception("Quit did not exit.");
        }
        catch (Exception ex)
        {
            GD.PushError("TITLE_SMOKE_FAIL: " + ex);
            await Capture("failure");
            GetTree().Quit(1);
        }
    }
}
