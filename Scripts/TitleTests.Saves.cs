using Godot;
using System.IO;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

internal partial class TitleTests
{
    private async Task CheckDroppedSave()
    {
        string path = Path.Combine(TestDirectory, "Hawaii.vdsave");
        var source = File.ReadAllBytes(path);
        int Count() => Directory.GetFiles(Library, "*.vdsave").Length;
        int before = Count();
        void Drop(params string[] files) => GetWindow().EmitSignal(Window.SignalName.FilesDropped, Variant.From(files));
        Drop(path, path);
        Drop(path + ".txt");
        await Frames();
        Check(!Browser.Visible && Count() == before, "Accepted an unsupported drop");
        Drop(path);
        var confirm = Find<ConfirmationDialog>("SaveConfirm");
        await Until(() => confirm.Visible, "title drop confirmation");
        Check(confirm.Title == "Import file" && confirm.DialogText.Contains("Hawaii.vdsave") &&
            Count() == before && Game.Session == null, "Drop imported without consent");
        Press(Key.Escape);
        await Frames();
        Check(!confirm.Visible && Count() == before, "Canceled drop created a slot");
        Drop(path);
        await Until(() => confirm.Visible, "retry after drop cancellation");
        await Click(confirm.GetOkButton());
        await Until(() => !Find<Button>("SavePrimary").Disabled && Count() == before + 1, "review imported tower");
        Check(Browser.Visible && Game.Session == null, "Drop loaded without review");
        await Click(Find<Button>("SavePrimary"));
        await Until(() => Game.Canvas != null, "load from title drop");
        Check(Game.Session!.TowerName == "Harbor Lights", "Wrong dropped tower");
        var active = Game.Session;
        Drop(path);
        confirm = Find<ConfirmationDialog>("SaveConfirm");
        await Until(() => confirm.Visible, "in-game drop confirmation");
        await Click(confirm.GetOkButton());
        await Until(() => !Find<Button>("SavePrimary").Disabled && Count() == before + 2, "independent second import");
        await Click(Find<Button>("SavePrimary"));
        Check(confirm.Visible && confirm.Title == "Load game", "Drop skipped active tower replacement warning");
        Press(Key.Escape);
        await Frames();
        Check(Browser.Visible && Game.Session == active && File.ReadAllBytes(path).SequenceEqual(source),
            "Drop replaced the active game or modified the source");
        Press(Key.Escape);
        await Frames();
        await ReturnToTitle(false);
        GD.Print("SAVE_DROP_PASS: title and in-game imports, cancellation, review and independent copies.");
    }

    private async Task CheckSaveBrowser(string initial)
    {
        var confirm = Find<ConfirmationDialog>("SaveConfirm");
        Button Command(string id) => Find<Button>(id);
        Button Named(string name) => Rows.Single(r => r.TooltipText.StartsWith(name + "\n"));
        async Task Open(Key key)
        {
            Press(key, true);
            await Until(() => Browser.Visible && !Command("SaveRefresh").Disabled, "save browser via " + key);
        }

        // Cancellation must restore both the active clock and the pause-menu focus.
        Press(Key.Space);
        await Frames(5);
        Press(Key.P);
        await Frames();
        var pause = Find<AcceptDialog>("PauseMenu");
        var save = pause.FindChildren("*", "Button", true, false).OfType<Button>().Single(b => b.Text == "Save game");
        await Click(save);
        await Until(() => Browser.Visible && !Command("SaveRefresh").Disabled, "pause save");
        var held = Game.Session.Serialize();
        var zoom = Game.Canvas.Zoom;
        var tool = Game.ActiveTool;
        Press(Key.X);
        Press(Key.Key3);
        Press(Key.Plus);
        var point = Game.Canvas.GetGlobalTransformWithCanvas() * Game.Canvas.CellCenter(12, 0);
        foreach (bool down in new[] { true, false })
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = point }, true);
        await Frames(5);
        Check(Game.BlocksWorldInput && Game.Session.Serialize() == held && Game.Canvas.Zoom == zoom && Game.ActiveTool == tool,
            "Browser let tower input or clock through");
        Press(Key.Escape);
        await Frames();
        Check(pause.Visible && pause.GuiGetFocusOwner() == save && Game.Session.Serialize() == held,
            $"Pause focus lost on cancel, pause {pause.Visible}, browser {Browser.Visible}, focus {(pause.GuiGetFocusOwner() as Button)?.Text}, held {Game.Session.Serialize() == held}");
        await Open(Key.O);
        Press(Key.Escape);
        await Frames();
        Check(pause.Visible && Game.Session.Serialize() == held, "Pause shortcut lost the clock hold");
        Press(Key.Escape);
        await Frames(8);
        Check(Game.Session.Serialize() != held, "Cancel lost running speed");
        Press(Key.Space);
        await Frames();
        var before = Game.Session.Serialize();
        Check(before != initial, "Expected two different tower states");

        await Open(Key.S);
        Check(Rows.Length == 1 && Focus?.Name == "SaveName", "Save UI initial focus");
        var field = Find<LineEdit>("SaveName");
        field.Text = "Harbor Lights";
        await Click(Command("NewSave"));
        await Until(() => !Browser.Visible, "duplicate name save");
        Check(Directory.GetFiles(Library, "*.vdsave").Length == 2, "Duplicate name overwrote a file");
        Press(Key.F5);
        await Until(() => Directory.GetFiles(Library, "*.vdsave").Length == 3, "quick save");
        await Open(Key.S);
        Check(Rows.Length == 3 && Rows.All(r => r.FindChild("TowerPreview", true, false) is TextureRect { Texture: not null }),
            "Missing saved tower thumbnails");
        Check(Named("Quick save").FindChild("TowerPreview", true, false) is TextureRect { Texture: { } texture }
            && texture.GetWidth() == ThumbnailPng.Width, "Quick save PNG was not decoded");
        await Click(Named("Quick save"));
        Check(Command("SavePrimary").Disabled, "Quick save could be manually overwritten");
        Press(Key.F, true);
        var search = Find<LineEdit>("SaveSearch");
        Check(Focus == search, "Search shortcut");
        search.Text = "Manual";
        search.EmitSignal(LineEdit.SignalName.TextChanged, search.Text);
        await Frames();
        Check(Rows.Length == 2, "Search should include both matching files");
        Press(Key.Down);
        await Frames();
        var selected = Rows.First();
        var path = Path.Combine(Library, selected.Name.ToString()[5..] + ".vdsave");
        var prior = File.ReadAllBytes(path);
        Check(Focus == selected && !Command("SavePrimary").Disabled, "Keyboard row selection");
        await Click(Command("SavePrimary"));
        Check(confirm.Visible && confirm.DialogText.Contains("Harbor Lights"), "Missing overwrite confirmation");
        Press(Key.Escape);
        await Frames();
        Check(Browser.Visible && !confirm.Visible && File.ReadAllBytes(path).SequenceEqual(prior) && !File.Exists(path + ".prev"),
            "Cancel overwrote a save");
        await Click(Command("SavePrimary"));
        await Click(confirm.GetOkButton());
        await Until(() => !Browser.Visible, "confirmed overwrite");
        Check(File.ReadAllBytes(path + ".prev").SequenceEqual(prior), "Overwrite lost the previous copy");

        await Open(Key.O);
        Check(!field.IsVisibleInTree(), "Load showed Save controls");
        await Click(Rows.Single(r => r.Name == "Slot_" + Path.GetFileNameWithoutExtension(path)));
        await Click(Command("RenameSave"));
        var rename = Find<ConfirmationDialog>("RenameDialog");
        Check(rename.Visible, "Rename dialog");
        Press(Key.Escape);
        await Frames();
        Check(!rename.Visible && Browser.Visible, "Escape did not dismiss only the rename dialog");
        await Click(Command("RenameSave"));
        var renameField = Find<LineEdit>("RenameField");
        renameField.Text = "North pier · Å";
        renameField.EmitSignal(LineEdit.SignalName.TextChanged, renameField.Text);
        await Click(rename.GetOkButton());
        await Until(() => Rows.Any(r => r.TooltipText.StartsWith("North pier")) && !Command("SaveRefresh").Disabled, "rename");
        var renamed = File.ReadAllBytes(path);
        Check(File.ReadAllBytes(path + ".prev").SequenceEqual(prior), "Rename changed backup");
        await Capture("save-browser");
        await Click(Command("SavePrimary"));
        Check(confirm.Visible && confirm.DialogText.Contains("North pier"), "Load skipped replacement confirmation");
        Press(Key.Escape);
        await Frames();
        Check(Browser.Visible && Game.Session.Serialize() == before, "Canceled load changed the active tower");
        await Click(Command("RecoverPrevious"));
        await Click(confirm.GetOkButton());
        await Until(() => Browser.Visible && field.IsVisibleInTree() && !Command("NewSave").Disabled, "recovery offer");
        Check(Game.Session.Serialize() == before && File.ReadAllBytes(path).SequenceEqual(renamed)
            && File.ReadAllBytes(path + ".prev").SequenceEqual(prior), "Recovery modified files or chose the wrong tower");
        Press(Key.Escape);
        await Frames();

        await Open(Key.O);
        await Click(Named("North pier · Å"));
        await Click(Command("DeleteSave"));
        Check(confirm.Visible && confirm.DialogText.Contains("North pier") && confirm.DialogText.Contains("previous"),
            "Delete confirmation missing file or backup");
        Press(Key.Escape);
        await Frames();
        Check(File.Exists(path) && File.Exists(path + ".prev"), "Canceled delete removed a generation");
        await Click(Command("DeleteSave"));
        await Click(confirm.GetOkButton());
        await Until(() => Rows.Length == 2 && !Command("SaveRefresh").Disabled, "delete");
        Check(!File.Exists(path) && !File.Exists(path + ".prev") && Game.Session.Serialize() == before,
            "Delete changed play or retained a generation");
        var picker = Find<FileDialog>("PortableFile");
        const string filename = "Hawaii.vdsave";
        async Task Transfer(string id)
        {
            await Click(Command(id));
            Check(picker.Visible, "Missing file picker for " + id);
            picker.CurrentDir = TestDirectory;
            await Frames();
            if (id == "ImportFile")
            {
                var list = picker.GetVBox().FindChildren("*", "ItemList", true, false).OfType<ItemList>()
                    .Single(l => Enumerable.Range(0, l.ItemCount).Any(i => l.GetItemText(i) == filename));
                int index = Enumerable.Range(0, list.ItemCount).Single(i => list.GetItemText(i) == filename);
                list.Select(index);
                list.EmitSignal(ItemList.SignalName.ItemSelected, index);
            }
            else picker.CurrentFile = filename;
            await Frames();
            var destination = Path.GetFullPath(Path.Combine(TestDirectory, filename));
            var selected = Path.GetFullPath(picker.CurrentPath);
            Check(string.Equals(selected, destination, StringComparison.OrdinalIgnoreCase),
                $"File picker target outside the test directory. Expected {destination}, got {selected}.");
            Check(!picker.GetOkButton().Disabled, "File picker refused " + picker.CurrentPath);
            await Click(picker.GetOkButton());
            await Until(() => !picker.Visible && !Command("SaveRefresh").Disabled, id);
        }
        await Click(Named("Harbor Lights"));
        await Transfer("ExportCopy");
        Check(File.Exists(Path.Combine(TestDirectory, filename)), "Portable export failed");
        await Transfer("ExportCopy");
        Check(Find<Label>("SaveStatus").Text.Contains("different path"), "Export overwrote destination");
        await Transfer("ImportFile");
        Check(Rows.Length == 3 && Game.Session.Serialize() == before && !Command("SavePrimary").Disabled,
            "Import did not leave the active district intact for inspection");
        await Click(Command("SavePrimary"));
        await Click(confirm.GetOkButton());
        await Until(() => !Browser.Visible, "imported tower");
        Check(Game.Session.Serialize() == initial, "Imported the wrong tower");
        Press(Key.F5);
        await Until(() => Directory.GetFiles(Library, "*.vdsave").Length == 4, "imported quick save");
        await Open(Key.O);
        await Click(Rows.First());
        await Click(Find<CheckButton>("ForkTower"));
        await Click(Command("SavePrimary"));
        await Click(confirm.GetOkButton());
        await Until(() => !Browser.Visible, "independent fork");
        Press(Key.F5);
        await Until(() => Directory.GetFiles(Library, "*.vdsave").Length == 5, "forked quick save");
        await Open(Key.O);
        Check(Rows.Length == 5 && Rows.Count(r => r.TooltipText.StartsWith("Quick save")) == 3,
            "Imported, forked or original quick save missing");
        Press(Key.Escape);
        await Frames();
        if (OS.GetCmdlineUserArgs().Contains("--save-captures"))
        {
            Game.AddPreviewExamples();
            await Open(Key.O);
            await Click(Named("Floor 25 connected"));
            await Capture("tower-previews");
            Press(Key.Escape);
            await Frames();
        }
        GD.Print("SAVE_BROWSER_PASS: preview, pause and focus, shortcuts, duplicates, search, overwrite, rename, recovery, delete, export, import and fork.");
    }
}

public partial class Main
{
    internal void AddPreviewExamples()
    {
        if (_saveDirectory != TitleTests.TestDirectory) throw new InvalidOperationException("Expected isolated test folder");
        var library = new SaveLibrary(Path.Combine(_saveDirectory, "vd_saves"), _saveDirectory, Catalog, _rules, _locations);
        var city = OperatingExampleScenario.Create(Catalog, _rules, _locations, "osaka", sandbox: true, floorCount: 20);
        city.SetTowerName("Nakanoshima");
        library.Auto(city.CaptureSnapshot(), Guid.NewGuid().ToString("N"), 2);
        var id = Guid.NewGuid().ToString("N");
        var game = SkySite(false);
        library.NewManual(game.CaptureSnapshot(), id, 0, "Before the skybridge");
        var slot = library.NewManual(game.CaptureSnapshot(), id, 1, "Floor 25 connected");
        library.Overwrite(slot, SkySite(true).CaptureSnapshot(), id, 1);
    }
}
