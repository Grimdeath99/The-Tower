using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using System.IO;

namespace VerticalDistrict.Game;

public partial class Main
{
    // Called only by --construction-smoke --interface-smoke, with a scratch profile.
    private async Task VerifyInterface()
    {
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("Interface sizing. " + detail);
        }
        async Task Layout(int frames = 5)
        {
            for (int i = 0; i < frames; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Press(Key key, bool ctrl = false, bool shift = false)
        {
            foreach (bool down in new[] { true, false })
                GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key,
                    CtrlPressed = ctrl, ShiftPressed = shift, Pressed = down }, true);
            await Layout();
        }
        async Task Capture(string name)
        {
            if (!OS.GetCmdlineUserArgs().Contains("--interface-captures")) return;
            await Layout();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            Check(image.SavePng($"res://artifacts/interface-{name}.png") == Error.Ok, "Capture " + name);
        }
        T Field<T>(string name) where T : Control => (T)(_settingsScreen!.FindChild(name, true, false)
            ?? throw new InvalidOperationException("Missing Interface control " + name));

        void Fits(Window w, string step)
        {
            var viewport = GetViewportRect().Size;
            var size = w.GetVisibleRect().Size;
            GD.Print($"INTERFACE_LAYOUT {step} · {viewport} · ui {UiSize} · {UiScale:0.###} · {w.Size} · content {size}");
            Check(w.Visible && w.Position.X >= 0 && w.Position.Y >= 0 && (w.Position + w.Size).X <= viewport.X + 1
                && (w.Position + w.Size).Y <= viewport.Y + 1, step + " window overflow");
            Check(Math.Abs(w.Size.X / UiScale - size.X) < 3, step + " incorrect dialog magnification");
        }

        foreach (var (w,h,menu,type,expected) in new[] { (1280,720,200,100,1.5f), (1440,810,125,120,1.25f),
                     (1920,1080,0,150,1f), (2560,1440,0,100,1.25f), (3440,1440,0,100,1.25f),
                     (3840,2160,0,100,2f), (3840,2160,250,150,2.5f), (360,240,75,100,.5f) })
            Check(Mathf.IsEqualApprox(new InterfaceChoice(menu,type).Fit(new(w,h)), expected), $"Fit {w}x{h}");

        var window = GetWindow();
        window.Size = new Vector2I(1672,940);
        await Layout(8);
        var original = window.Size;
        var logical = window.ContentScaleSize;
        _sizingPath = Path.Combine(OS.GetUserDataDir(), $"interface-check-{Guid.NewGuid():N}.cfg");
        Check(InterfaceChoice.Read(_sizingPath) == InterfaceChoice.Default, "New profile");
        File.WriteAllText(_sizingPath, "[interface]\nmenu=33\ntext=155\n");
        Check(InterfaceChoice.Read(_sizingPath) == InterfaceChoice.Default, "Invalid profile");
        SwitchSpeed(0);
        await Layout();
        var state = Session.Serialize();
        var point = Canvas.CellCenter(9, 2) + Canvas.GlobalPosition;
        float zoom = Canvas.Zoom;
        await Capture("game");
        await Press(Key.F6);
        Check(InterfaceOpen && BlocksWorldInput && ClockHeld && Field<BaseButton>("InterfaceAuto").ButtonPressed, "F6 and default state");
        await Capture("controls");
        await Press(Key.Space);
        Check(!Field<BaseButton>("InterfaceAuto").ButtonPressed && _previewSizing.Menu == 100, "Auto did not retain its requested value");
        await Press(Key.Tab);
        Check(GetViewport().GuiGetFocusOwner() != Field<BaseButton>("InterfaceAuto"), "Tab");
        await Press(Key.Tab, shift: true);
        Check(GetViewport().GuiGetFocusOwner() == Field<BaseButton>("InterfaceAuto"), "Shift + Tab");
        Field<HSlider>("MenuScale").GrabFocus();
        await Press(Key.Right);
        Check(_previewSizing.Menu == 110, "Keyboard slider");
        Field<HSlider>("MenuScale").EmitSignal(Slider.SignalName.DragStarted);
        var track = Field<HSlider>("MenuScale").GetGlobalRect();
        Field<HSlider>("MenuScale").Value = 9;
        await Layout();
        Check(_previewSizing.Menu == 110 && Field<Label>("MenuReadout").Text == "250%" && track == Field<HSlider>("MenuScale").GetGlobalRect(), "Track moved during drag");
        Field<HSlider>("MenuScale").EmitSignal(Slider.SignalName.DragEnded, true);
        Field<HSlider>("TextScale").Value = 150;
        await Layout();
        Check(_previewSizing == new InterfaceChoice(250,150) && Field<Label>("FittedSize").Text.Contains("Fitted"), "Menu fit and text");
        Check(Field<Button>("Apply").GetGlobalRect().End.Y <= GetViewportRect().Size.Y + 1, "Clipped Apply");
        Check(Field<Control>("SettingsPanel").GetGlobalRect().End.X <= GetViewportRect().Size.X + 1, "Clipped settings");
        await Capture("large");
        await Press(Key.Pagedown);
        await Press(Key.Pageup);
        await Press(Key.Escape);
        Check(!InterfaceOpen && _previewSizing == InterfaceChoice.Default && _runner.Speed == 0, "Cancel and pause");
        Check(Canvas.CellCenter(9, 2) + Canvas.GlobalPosition == point && Canvas.Zoom == zoom, "Camera drift");
        await Press(Key.F6);
        Field<BaseButton>("InterfaceAuto").ButtonPressed = false;
        Field<HSlider>("MenuScale").Value = 4;
        Field<HSlider>("TextScale").Value = 120;
        await Layout();
        await Press(Key.Enter, true);
        Check(!InterfaceOpen && InterfaceChoice.Read(_sizingPath) == new InterfaceChoice(125,120), "Apply and reload");
        await Press(Key.KpAdd, true);
        Check(_appliedSizing == new InterfaceChoice(150,120), "Keypad increase");
        await Press(Key.Minus, true);
        Check(_appliedSizing.Menu == 125, "Decrease");
        await Press(Key.Equal, true);
        Check(_appliedSizing.Menu == 150, "Equals shortcut");
        await Press(Key.Key0, true);
        Check(_appliedSizing == new InterfaceChoice(0,120), "Auto retained text");
        Check(Session.Serialize() == state && Canvas.Zoom == zoom && Canvas.CellCenter(9,2) + Canvas.GlobalPosition == point, "Preview changed the game");
        await Press(Key.F6);
        Field<Button>("ResetCategory").EmitSignal(BaseButton.SignalName.Pressed);
        await Layout();
        Check(_previewSizing == InterfaceChoice.Default, "Reset preview");
        await Press(Key.F6);
        Check(_previewSizing == _appliedSizing && !SettingsActive, "F6 cancel");
        var profile = _sizingPath;
        _sizingPath = profile + ".denied";
        Directory.CreateDirectory(_sizingPath);
        await Press(Key.Equal, true);
        Check(InterfaceOpen && Field<Label>("Status").Text.Contains("vd_interface.cfg") &&
              SizingDirty && InterfaceChoice.Read(profile) == _appliedSizing, "Shortcut write failure");
        await Press(Key.Enter, true);
        Check(InterfaceOpen && SizingDirty, "Write failure dismissed a pending draft");
        _sizingPath = profile;
        await Press(Key.Enter, true);
        Check(!SettingsActive && InterfaceChoice.Read(profile) == new InterfaceChoice(110,120), "Retry did not save");
        Directory.Delete(profile + ".denied");
        OpenPauseMenu();
        await Layout();
        await Press(Key.F6);
        Check(InterfaceOpen && !_menu.Visible, "Open from pause");
        await Press(Key.Escape);
        Check(_menu.Visible && _runner.Speed == 0, "Return to pause");
        _menu.Hide();
        await Layout();

        foreach (var (dimensions,choice,tag) in new[] {
                     (new Vector2I(1920,1080),new InterfaceChoice(0,100),"hd"),
                     (new Vector2I(1920,1080),new InterfaceChoice(0,150),"hd-type"),
                     (new Vector2I(960,540),new InterfaceChoice(250,150),"small"),
                     (new Vector2I(3440,1440),new InterfaceChoice(0,100),"wide"),
                     (new Vector2I(3840,2160),new InterfaceChoice(250,150),"4k") })
        {
            window.Size = dimensions;
            await Layout();
            PreviewSizing(choice);
            await Layout(8);
            GD.Print($"INTERFACE_HUD {tag} · requested {dimensions} · window {window.Size} · logical {GetViewportRect().Size} · available {UiSize}");
            Check(Theme.DefaultFontSize == (choice.Text == 100 ? 14 : 21) &&
                _funds.GetThemeFontSize("font_size") == (choice.Text == 100 ? 23 : 35), "HUD text size " + tag);
            Check(_uiRoot.Size.X <= UiSize.X + 1 && _uiStage.Size.Y > 100, "HUD " + tag);
            Check(_uiStage.Size.X <= UiSize.X + 2, $"HUD overflow {tag} {_uiStage.Size} / {UiSize}");
            Check(_prestigeHud.IsVisibleInTree() && _moneyIcon.IsVisibleInTree() &&
                _prestigeHud.GetGlobalRect().End.X <= _uiRoot.GetGlobalRect().End.X + 1 &&
                _pauseMenuButton.GetGlobalRect().End.X <= _uiRoot.GetGlobalRect().End.X + 1,
                "Rankings, money or settings outside HUD " + tag);
            await Capture(tag);
        }
        window.Size = original;
        await Layout();
        PreviewSizing(new(250,150));
        OpenPrestige();
        await Layout();
        _rankCards[6].EmitSignal(BaseButton.SignalName.Pressed);
        _prestigeTabs[2].EmitSignal(BaseButton.SignalName.Pressed);
        await Layout();
        Fits(_prestige, "prestige");
        Check(_prestigePage.Size.X <= _prestige.GetVisibleRect().Size.X, $"Prestige overflow {_prestigePage.Size}");
        await Capture("prestige");
        window.Size = new(1920,810);
        await Layout();
        Check(PrestigeOpen && _selectedRank == 7 && _prestigeTab == 2, "Rank selection");
        _prestige.Hide();
        await Layout();
        OpenSaveGame();
        await Layout(10);
        var draft = (LineEdit)_browser.FindChild("SaveName", true, false)!;
        draft.Text = "Sky Lobby test draft";
        draft.GrabFocus();
        window.Size = original;
        await Layout();
        Fits(_browser, "save browser");
        Check(_browser.Visible && draft.Text == "Sky Lobby test draft" && draft.HasFocus(), "Save draft and focus");
        await Capture("save");
        _browser.EmitSignal(Window.SignalName.CloseRequested);
        await Layout();
        Check(!_browser.Visible, "Browser did not close");
        PreviewSizing(InterfaceChoice.Default);
        await Layout();
        await VerifyAdaptiveReports();
        // Exercise real grid picking with the same five paid bays at three different zooms.
        foreach (var (menu,type,factor) in new[] { (75,100,.65f), (125,120,1f), (250,150,1.5f) })
        {
            Session = new GameSession(Catalog,_rules,_locations);
            Check(Session.BuildLobby(0,0,20,1).Success, "Fixture lobby");
            ResetSessionView();
            SwitchSpeed(0);
            PreviewSizing(new(menu,type));
            SetTool("floor");
            Canvas.ChangeZoom(factor);
            Canvas.Pan(new Vector2(Canvas.Size.X * .57f, Canvas.Size.Y * .40f) - Canvas.CellCenter(8,1));
            await Layout();
            long before = World.CashMinor;
            await PointerMove(6,1);
            await PointerButton(6,1,true);
            await PointerMove(10,1);
            var proposed = Canvas.CurrentFloorProposal();
            Check(Canvas.HasFloorDrag && proposed is { First: 6, LastExclusive: 11, Check.CostMinor: 78125 },
                $"Scale {menu} placement quote {proposed} at zoom {Canvas.Zoom}");
            await PointerButton(10,1,false);
            Check(World.FloorMask(1) == ConstructionWorld.SpanMask(6,11) && before - World.CashMinor == 78125,
                $"Scale {menu} changed the drag endpoints or charge");
        }
        File.Delete(_sizingPath);
        _sizingPath = null;
        GD.Print("INTERFACE_SMOKE_PASS: fit, independent text, keyboard, drag, persistence, HUD, reports, prestige and save drafts.");
    }
}
