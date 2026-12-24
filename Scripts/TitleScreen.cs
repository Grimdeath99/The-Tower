using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

/// <summary>Only the main thread touches controls. Workers produce immutable listings or a validated session.</summary>
public partial class TitleScreen : Control
{
    private enum Page { Home, Setup, Saves, Settings, Credits, Loading }
    private Page _page;
    private DistrictSettings _settings = null!;
    private DistrictAudio _audio = null!;
    private SaveSession _saves = null!;
    private SaveBrowser _browser = null!;
    private LocationCatalog _locations = null!;
    private TowerWorkerPool _workers = null!;
    private Func<DistrictStart, GameSession> _create = null!;
    private Action<GameSession, LoadedSave?, DistrictStart?> _enter = null!;
    private TitleBackdrop _backdrop = null!;
    private TextureRect _shade = null!;
    private readonly CancellationTokenSource _lifetime = new();
    private Task<SaveListing>? _scan;
    private Task<(GameSession Game, LoadedSave? Save)>? _pending;
    private SaveListing? _listing;
    private SaveEntry? _selected;
    private DistrictStart? _start;
    internal bool AllowInterface => !_leaving && _page is Page.Home or Page.Credits or Page.Setup;
    private string? _error;
    private bool _leaving, _hasNavigated, _quitting;
    private double _elapsed;
    private int _returnIndex;
    private Tween? _fade;
    private static readonly Color Mint = new("70d8d0"), White = new("f1f4f7"), Soft = new("b8cadd"), Warm = new("f2c582");

    internal void Open(DistrictSettings settings, DistrictAudio audio, SaveSession saves, SaveBrowser browser, ContentCatalog catalog,
        SimulationRules rules, LocationCatalog locations, TowerWorkerPool workers, Action<GameSession, LoadedSave?, DistrictStart?> enter)
    {
        _settings = settings;
        _workers = workers;
        _audio = audio;
        _saves = saves;
        _browser = browser;
        _locations = locations;
        _create = choice => choice.Create(catalog, rules, locations);
        _enter = enter;
        _backdrop = GD.Load<PackedScene>("res://Scenes/TitleBackdrop.tscn").Instantiate<TitleBackdrop>();
        _backdrop.ReducedMotion = settings.ReducedMotion;
        AddChild(_backdrop);
        _backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        _shade = new TextureRect
        {
            Visible = false, MouseFilter = MouseFilterEnum.Ignore, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            Texture = new GradientTexture1D { Gradient = new Gradient
            {
                Offsets = [0f, .8f, 1f],
                Colors = [new Color("09142560"), new Color("091425cd"), new Color("09142500")]
            } }
        };
        AddChild(_shade);
        BuildHome();
        UpdateSettings(settings.Current);
        Resized += Arrange;
        Arrange();
        Discover();
        _buttons[1].GrabFocus();
        _audio.StartTitleMusic();
    }

    private void Discover()
    {
        if (_scan != null) return;
        _listing = null;
        UpdateContinue();
        _scan = _saves.Discover(_lifetime.Token);
    }

    public override void _Process(double delta)
    {
        if (_quitting)
        {
            // Let the audio mixer release its stopped playbacks before the desktop exits.
            _elapsed += delta;
            if (_elapsed >= .18) GetTree().Quit();
            return;
        }
        if (_leaving) return;
        if (_scan is { IsCompleted: true } scan)
        {
            _scan = null;
            _listing = scan.IsCompletedSuccessfully ? scan.Result : new([], null, "Could not read the saves folder.");
            UpdateContinue();
            if (_page == Page.Home && !_hasNavigated && _listing.Continue != null && !GetParent<Main>().SettingsActive)
                _buttons[0].GrabFocus();
        }
        if (_pending == null) return;
        _elapsed += delta;
        if (!_settings.ReducedMotion)
            _progress.Text = new string('·', 1 + (int)(_elapsed * 5) % 3);
        if (!_pending.IsCompleted || _elapsed < (_settings.ReducedMotion ? .03 : .2)) return;
        var task = _pending;
        _pending = null;
        if (!task.IsCompletedSuccessfully)
        {
            var reason = task.Exception?.GetBaseException() ?? new OperationCanceledException();
            if (_selected != null)
            {
                _error = "Could not load this save. " + SaveLibrary.Explain(reason);
                ShowSaves();
            }
            else
            {
                _error = "Could not start this district. " + reason.Message;
                ShowSetup();
            }
            return;
        }
        _leaving = true;
        _enter(task.Result.Game, task.Result.Save, _start);
    }

    private void Begin(SaveEntry? selected, DistrictStart? start)
    {
        if (_pending != null || _leaving || (selected == null && start == null)) return;
        _error = null;
        _elapsed = 0;
        _selected = selected;
        _start = start;
        ShowLoading(selected == null ? "Preparing your district" : "Validating and loading save");
        var create = _create;
        var token = _lifetime.Token;
        _pending = selected != null ? Load(_saves.Load(selected)) : _workers.Submit(() =>
        {
            token.ThrowIfCancellationRequested();
            return (create(start!), (LoadedSave?)null);
        });

        static async Task<(GameSession, LoadedSave?)> Load(Task<LoadedSave> task)
        {
            var loaded = await task.ConfigureAwait(false);
            return (loaded.Game, loaded);
        }
    }

    private void Activate(int index)
    {
        if (_page != Page.Home || _leaving || _buttons[index].Disabled) return;
        _hasNavigated = true;
        if (index != 5) _audio.PlayAccept();
        _returnIndex = index;
        _error = null;
        switch (index)
        {
            case 0: Begin(_listing?.Continue, null); break;
            case 1: ShowSetup(); break;
            case 2: ShowSaves(); break;
            case 3: ShowSettings(); break;
            case 4: ShowCredits(); break;
            case 5:
                _quitting = _leaving = true;
                _elapsed = 0;
                _audio.StopAll();
                if (!_settings.ReducedMotion) CreateTween().TweenProperty(this, "modulate", Colors.Transparent, .16);
                break;
        }
    }

    private void Back()
    {
        if (_page is Page.Loading or Page.Home) return;
        _audio.PlayAccept();
        _error = null;
        _page = Page.Home;
        RemovePage();
        _shade.Hide();
        _home.Show();
        Arrange();
        FadeIn(_home);
        _buttons[_buttons[_returnIndex].Disabled ? 1 : _returnIndex].GrabFocus();
    }

    private void FadeIn(Control target)
    {
        _fade?.Kill();
        target.Modulate = Colors.White;
        if (_settings.ReducedMotion) return;
        target.Modulate = new Color(1, 1, 1, .52f);
        _fade = CreateTween();
        _fade.TweenProperty(target, "modulate", Colors.White, .12);
    }

    public override void _Input(InputEvent input)
    {
        if (_page is Page.Settings or Page.Saves || GetParent<Main>().SettingsActive) return;
        if (_leaving || _page == Page.Loading)
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        if (input is InputEventMouseMotion motion && motion.Relative != Vector2.Zero && _page == Page.Home)
        {
            foreach (var button in _buttons)
            {
                if (button.Disabled || !button.GetGlobalRect().HasPoint(motion.Position)) continue;
                _hasNavigated = true;
                button.GrabFocus();
                break;
            }
        }
        if (!input.IsPressed()) return;
        if (_page == Page.Credits)
        {
            int amount = input.IsActionPressed("ui_down", true) ? 58 : input.IsActionPressed("ui_up", true) ? -58 :
                input.IsActionPressed("ui_page_down", true) ? 460 : input.IsActionPressed("ui_page_up", true) ? -460 : 0;
            if (amount != 0)
            {
                _body.GetParent<ScrollContainer>().ScrollVertical += amount;
                GetViewport().SetInputAsHandled();
                return;
            }
        }
        if (input.IsEcho()) return;
        if (_page == Page.Home && input is InputEventKey key && DistrictInput.Match(key, false) == "load")
        {
            GetViewport().SetInputAsHandled();
            var origin = Array.FindIndex(_buttons, b => b.HasFocus());
            Activate(2);
            if (origin >= 0) _returnIndex = origin;
            return;
        }
        if (_page == Page.Home && input is InputEventKey { Keycode: Key.F11 } && DistrictDisplay.Available)
        {
            GetViewport().SetInputAsHandled();
            ShowSettings(true);
            return;
        }
        if (input.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            Back();
            return;
        }
        if (input.IsActionPressed("ui_accept") || input.IsActionPressed("ui_focus_next") ||
            input.IsActionPressed("ui_focus_prev")) _hasNavigated = true;
        int direction = input.IsActionPressed("ui_down") ? 1 : input.IsActionPressed("ui_up") ? -1 : 0;
        if (direction == 0) return;
        _hasNavigated = true;
        var focus = GetViewport().GuiGetFocusOwner();
        // Follow scene order so a tall form scrolls with the focus, including its Back button.
        var next = direction > 0 ? focus?.FindNextValidFocus() : focus?.FindPrevValidFocus();
        next ??= _page == Page.Home ? _buttons[_buttons[0].Disabled ? 1 : 0] : _back;
        next.GrabFocus();
        GetViewport().SetInputAsHandled();
    }

    public override void _ExitTree()
    {
        _leaving = true;
        _lifetime.Cancel();
        _lifetime.Dispose();
        _fade?.Kill();
        Resized -= Arrange;
    }
}
