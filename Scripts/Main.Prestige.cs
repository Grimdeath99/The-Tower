using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private AcceptDialog _prestige = null!;
    private VBoxContainer _prestigePage = null!, _prestigeDetails = null!;
    private Button _prestigeHud = null!, _pausePrestige = null!;
    private readonly List<Button> _rankCards = [], _prestigeTabs = [];
    private bool PrestigeOpen => _prestige?.Visible == true;
    private bool _prestigeFromPause, _seenEnd, _seenRestriction;
    private int _seenRank, _selectedRank, _prestigeTab;
    private string _prestigeKey = "F7";
    private static readonly Color PrestigeGold = new("ffc667"), PrestigeGreen = new("82efb6"), PrestigeAmber = new("ffad89");

    private Button RankingsButton()
    {
        var button = Button("Rankings", () => OpenPrestige());
        button.Name = "Rankings";
        button.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        button.CustomMinimumSize = new(0, 45);
        button.AddThemeFontOverride("font", HeadingFont);
        button.AddThemeColorOverride("font_color", PrestigeGold);
        foreach (var (state, fill, border) in new[] {
            ("normal", "232534", "78623e"), ("hover", "373140", "f7c878"),
            ("pressed", "423946", "ffc667"), ("focus", "302d3b", "ffe3ac") })
        {
            var style = Box(fill, border);
            style.ContentMarginTop = 5;
            style.ContentMarginBottom = 13;
            button.AddThemeStyleboxOverride(state, style);
        }
        // A segment represents an earned rank. The five stars nearby measure satisfaction.
        button.Draw += () =>
        {
            const float gap = 3;
            float width = (button.Size.X - 24 - 6 * gap) / 7f;
            for (int i = 0; i < 7; i++)
            {
                float x = Mathf.Round(12 + i * (width + gap));
                float end = Mathf.Round(12 + i * (width + gap) + width);
                button.DrawRect(new Rect2(x, button.Size.Y - 9, end - x, 3),
                    i < Session.EarnedRank ? PrestigeGold : new Color("535464"));
            }
        };
        return button;
    }

    private void BuildPrestige()
    {
        _prestige = Dialog("Rankings", new Vector2I(1160, 756), out _prestigePage);
        _prestige.Name = "TowerPrestige";
        _prestigePage.GetParent<ScrollContainer>().FollowFocus = true;
        _prestige.WindowInput += input =>
        {
            if (input is not InputEventKey key || DistrictInput.Match(key, false) != "prestige") return;
            _prestige.SetInputAsHandled();
            _prestige.Hide();
        };
        _prestige.VisibilityChanged += () =>
        {
            if (PrestigeOpen || !_initialized) return;
            RefreshOperationsHud();
            if (!_prestigeFromPause) return;
            // VisibilityChanged fires before Godot releases the exclusive window.
            Callable.From(() =>
            {
                if (!_prestigeFromPause || !_initialized) return;
                _prestigeFromPause = false;
                _menu.PopupCentered();
                _pausePrestige.GrabFocus();
            }).CallDeferred();
        };
    }

    private void ResetPrestigeView()
    {
        // Restoring an existing checkpoint must never replay its celebration.
        _seenRank = Session.EarnedRank;
        _seenEnd = Session.CareerEnded;
        _seenRestriction = Session.ExpansionRestricted;
        _prestigeFromPause = false;
        ApplyPrestigeTrim();
    }

    private void ApplyPrestigeTrim()
    {
        bool elite = Session.EarnedRank == 7;
        _brandBadge.Icon = HudIcon(elite ? "star" : "district", 40, elite ? "ffc667" : "86c6ff");
        var trim = (StyleBoxFlat)_topBar.GetParent<PanelContainer>().GetThemeStylebox("panel");
        trim.BorderColor = elite ? PrestigeGold : new Color("35516f");
        trim.BorderWidthBottom = elite ? 3 : 1;
    }

    private void ObservePrestige()
    {
        // Only published state can trigger the dialog. Let other modals finish first.
        if (BlocksWorldInput || IsPlanning) return;
        bool promoted = Session.EarnedRank > _seenRank;
        bool interrupted = Session.CareerEnded && !_seenEnd || Session.ExpansionRestricted && !_seenRestriction;
        if (!Session.ExpansionRestricted) _seenRestriction = false;
        if (!promoted && !interrupted) return;
        if (Session.CareerEnded) SwitchSpeed(0);
        ResetPrestigeView();
        OpenPrestige(promoted);
    }

    private void RefreshPrestigeHud()
    {
        if (Session == null || _summary == null) return;
        var rank = Session.EarnedRank;
        string name = Catalog.GetRank(rank).Name;
        _prestigeHud.Text = _tightFigures && UiSize.X < 780 * UiTextFactor ? $"Rank {rank}/7" : $"Rankings   {rank}/7";
        _prestigeHud.AccessibilityName = $"Rankings, rank {rank} of 7, {name}, {Session.PermitLevels} floors";
        var prefix = Session.CareerEnded ? "Career ended" : Session.ExpansionRestricted ? "Cash deficit"
            : Session.Sandbox ? "Sandbox" : rank == 7 ? "Seven-Star" : name;
        _summary.Text = $"{prefix}  ·  {Session.PermitLevels} floors";
        _summary.AddThemeColorOverride("font_color", Session.CareerEnded || Session.ExpansionRestricted
            ? PrestigeAmber : rank == 7 ? PrestigeGold : Accent);
    }

    private string PrestigeOverview()
    {
        int rank = Session.EarnedRank;
        var target = Session.Sandbox ? "Open play" : $"Goal · {Catalog.GetRank(Session.CareerGoal).Name}";
        var lines = new List<string>
        {
            $"RANK {rank} / 7 · {Catalog.GetRank(rank).Name}  ·  {Session.PermitLevels} floors including G",
            $"{target}  ·  Rankings [{_prestigeKey}]"
        };
        if (Session.CareerEnded) lines.Add("Career ended. Load an earlier checkpoint or start a new district.");
        else if (rank == 7) lines.Add("Seven-Star Destination earned. Keep operating your district.");
        else
        {
            lines.Add("Next · " + Catalog.GetRank(rank + 1).Name);
            lines.AddRange(Session.UnmetRankRequirements());
        }
        return string.Join("\n", lines);
    }

    private void OpenPrestige(bool promoted = false, int? selectedRank = null)
    {
        if (!_initialized || (BlocksWorldInput && !_menu.Visible)) return;
        _prestigeFromPause = _menu.Visible;
        if (_prestigeFromPause) _menu.Hide();
        ReleaseSearchFocus();
        Canvas.CancelFloorDrag();
        Canvas.CancelTransportDraft();
        var report = Session.ProgressReport();
        _selectedRank = selectedRank ?? (promoted ? report.Rank : Math.Min(7, report.Rank + 1));
        _prestigeTab = 0;
        RenderPrestige(report, promoted);
        _prestige.PopupCentered();
        RefreshOperationsHud();
        FocusPrestigeCard();
    }

    private void FocusPrestigeCard()
    {
        _rankCards[_selectedRank - 1].GrabFocus();
        _prestigePage.GetParent<ScrollContainer>().ScrollVertical = 0;
    }

    private Button PrestigeButton(string text, Action action)
    {
        var control = Button(text, action);
        control.FocusMode = FocusModeEnum.All;
        return control;
    }

    private void PrestigeCommand(Func<GameSession, CommandResult> action)
    {
        // Invalidate any speculative simulation batch before editing this tick.
        var result = action(EditSession());
        bool promoted = Session.EarnedRank > _seenRank;
        if (promoted)
        {
            _seenRank = _selectedRank = Session.EarnedRank;
            ApplyPrestigeTrim();
            _prestigeTab = 0;
        }
        RenderPrestige(Session.ProgressReport(), promoted, result);
        Refresh();
        FocusPrestigeCard();
    }

    private BoxContainer? _rankLayout;
    private GridContainer? _rankGrid;

    private void FitPrestigeContent(float width)
    {
        if (_rankLayout == null || _rankGrid == null) return;
        _rankLayout.Vertical = width < 960 * UiTextFactor;
        _rankGrid.Columns = _rankLayout.Vertical && width >= Math.Max(620, 550 * UiTextFactor) ? 2 : 1;
    }

    private void RenderPrestige(PrestigeReport report, bool promoted, CommandResult? command = null)
    {
        Clear(_prestigePage);
        _rankCards.Clear();
        _prestigeTabs.Clear();
        _prestige.GetOkButton().Text = _prestigeFromPause ? "Back to pause menu" : report.Ended ? "Inspect district" : "Continue";
        var rank = report.Ranks[report.Rank - 1];
        var header = new HFlowContainer();
        header.AddThemeConstantOverride("h_separation", 14);
        var title = Column(2);
        title.AddChild(Text($"YOUR RANK   {report.Rank} OF 7   ·   " +
            (report.Sandbox ? "SANDBOX" : report.Difficulty.ToUpperInvariant()), 14, Accent));
        title.AddChild(Heading(rank.Name, 25));
        header.AddChild(Glyph(report.Rank == 7 ? "star" : "district", 46, report.Rank == 7 ? "ffc667" : "8ecbff"));
        header.AddChild(title);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        void Fact(string label, string value, Color color)
        {
            var pair = Column(3);
            pair.AddChild(Text(label, 14, Muted));
            pair.AddChild(Text(value, 17, color));
            header.AddChild(pair);
        }
        Fact("PERMIT", $"{report.Permit} floors", Accent);
        Fact("NEXT RANK", report.Rank == 7 ? "All ranks earned" : report.Ranks[report.Rank].Name, PrestigeGreen);
        Fact(report.Sandbox ? "CONSTRUCTION" : report.GoalMet ? "GOAL ACHIEVED" : "GOAL",
            report.Sandbox ? $"Rank {World.Rank}" : report.Ranks[report.Goal - 1].Name, PrestigeGold);
        _prestigePage.AddChild(Surface(header, "101f33", 16, 11));

        if (promoted)
        {
            var banner = Column(5);
            var badge = Row(7);
            for (int i = 0; i < rank.Rank; i++) badge.AddChild(Glyph("star", 23, "ffc667"));
            badge.AddChild(Heading(rank.Rank == 7 ? "Seven-Star ceremony" : "New permit awarded", 26));
            banner.AddChild(badge);
            banner.AddChild(Wrap($"You earned {rank.Name}. " +
                (report.GoalMet && rank.Rank == report.Goal ? "Career goal achieved. " : "") +
                "Your permits are permanent. Continue running your district.", 16, PrestigeGold));
            _prestigePage.AddChild(Surface(banner, "2c2730", 16, 10));
        }
        if (report.Ended || report.Restricted)
        {
            _prestigePage.AddChild(Wrap(report.Ended
                ? "Career ended after two consecutive days of negative cash and operating losses. Your district remains available to inspect."
                : "Expansion paused. Close loss-making facilities or salvage unused space to bring your cash balance back to zero.", 16, PrestigeAmber));
            if (report.Ended)
            {
                var actions = Row();
                actions.AddChild(PrestigeButton("Load checkpoint", () => { _prestigeFromPause = false; _prestige.Hide(); OpenLoadGame(); }));
                actions.AddChild(PrestigeButton("New district", () => { _prestigeFromPause = false; _prestige.Hide(); OpenNewGame(); }));
                _prestigePage.AddChild(actions);
            }
        }
        if (command is { } result && !string.IsNullOrEmpty(result.Message))
        {
            var message = !result.Success && result.Message.Contains('\n')
                ? "Assessment deferred. Review the outstanding requirements below." : result.Message;
            _prestigePage.AddChild(Wrap(message, 16, result.Success ? PrestigeGreen : PrestigeAmber));
        }

        var content = _rankLayout = new BoxContainer();
        content.AddThemeConstantOverride("separation", 14);
        _prestigePage.AddChild(content);
        var rail = Column(6);
        rail.AddChild(Text("ALL SEVEN RANKS", 14, Muted));
        _rankGrid = new GridContainer();
        rail.AddChild(_rankGrid);
        foreach (var card in report.Ranks)
        {
            bool earned = card.Rank <= report.Rank;
            bool next = card.Rank == report.Rank + 1;
            bool current = card.Rank == report.Rank;
            string status = current ? "Current rank" : earned ? "Earned" : next ? "Next rank" : "Locked";
            var button = PrestigeButton($"{card.Rank}   {card.Name}\n{status}   ·   {card.Permit} floors", () =>
            {
                _selectedRank = card.Rank;
                _prestigeTab = 0;
                RefreshPrestigeDetails(report);
            });
            button.Name = "Rank" + card.Rank;
            button.AccessibilityName = $"Rank {card.Rank}, {card.Name}, {status}, {card.Permit} floors";
            if (current)
            {
                button.AddThemeColorOverride("font_color", PrestigeGold);
                button.AddThemeStyleboxOverride("normal", Box("272838", "9d804c"));
            }
            button.Alignment = HorizontalAlignment.Left;
            button.Icon = HudIcon("star", 20, earned ? "ffc667" : next ? "6cd8ff" : "526784");
            button.ToggleMode = true;
            button.AddThemeConstantOverride("h_separation", 10);
            button.CustomMinimumSize = new Vector2(260, 56);
            _rankCards.Add(button);
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            _rankGrid.AddChild(button);
        }
        content.AddChild(rail);
        var detail = Column(9);
        detail.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        content.AddChild(detail);
        var tabs = new HFlowContainer();
        detail.AddChild(tabs);
        foreach (var label in new[] { "Objective", "International", "Hotel", "History", "Rewards" })
        {
            int index = _prestigeTabs.Count;
            var tab = PrestigeButton(label, () =>
            {
                _prestigeTab = index;
                RefreshPrestigeDetails(report);
            });
            tab.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            tab.ToggleMode = true;
            _prestigeTabs.Add(tab);
            tabs.AddChild(tab);
        }
        detail.AddChild(_prestigeDetails = Column(9));
        FitPrestigeContent(Math.Min(1160, UiSize.X));
        RefreshPrestigeDetails(report);
        _prestigePage.AddChild(Wrap($"Clock held   ·   Whole site   ·   Service standing   /   {report.Standing}   ·   {_prestigeKey} or Esc to close", 14, Muted));
    }

    private void ShowRankProgress(PrestigeReport report, PrestigeCard card)
    {
        var group = Column(7);
        group.Name = "RankProgress";
        if (card.Rank <= report.Rank)
        {
            string status = card.Rank == report.Rank ? "Current rank" : "Rank earned";
            group.AddChild(Wrap(status + (card.Rank == 7 ? "   ·   All seven ranks earned" : "   ·   Permanent permit"), 16, PrestigeGold));
        }
        else
        {
            bool next = card.Rank == report.Rank + 1;
            if (!next)
                group.AddChild(Wrap($"Reach {report.Ranks[card.Rank - 2].Name} to start qualifying. Your current figures are shown for comparison.", 14, Muted));

            void Meter(string title, decimal? value, int target)
            {
                if (target <= 0) return;
                var line = Row();
                line.AddChild(Text(title, 14, Muted));
                line.AddChild(Space());
                string amount = value is decimal current ? $"{current:#,0.##} / {target:N0}" : $"No ratings yet · Target {target:N0}";
                bool met = value >= target;
                line.AddChild(Text(amount, 14, met ? PrestigeGreen : Ink));
                group.AddChild(line);
                var bar = new ProgressBar
                {
                    AccessibilityName = $"{title}, {amount}",
                    MaxValue = target, Step = 0, ShowPercentage = false, Value = (double)(value ?? 0),
                    CustomMinimumSize = new(0, 5), MouseFilter = MouseFilterEnum.Ignore
                };
                bar.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = new("2e4760") });
                bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = met ? PrestigeGreen : Accent });
                group.AddChild(bar);
            }

            Meter("Committed population", report.CommittedPopulation, card.Population);
            Meter("Last daily satisfaction", report.LastSatisfaction, card.Satisfaction);
            if (next) Meter("Consecutive qualifying days", report.Streak, card.Days);
        }
        _prestigeDetails.AddChild(Surface(group, "11283c", 14, 11));
    }

    private void RefreshPrestigeDetails(PrestigeReport report)
    {
        Clear(_prestigeDetails);
        for (int i = 0; i < _rankCards.Count; i++) _rankCards[i].SetPressedNoSignal(i + 1 == _selectedRank);
        for (int i = 0; i < _prestigeTabs.Count; i++) _prestigeTabs[i].SetPressedNoSignal(i == _prestigeTab);

        void Group(string title, string[] facts, Color? color = null)
        {
            if (facts.Length == 0) return;
            var group = Column(5);
            group.AddChild(Text(title, 14, color ?? Accent));
            foreach (var fact in facts) group.AddChild(Wrap(fact, 15, Ink));
            _prestigeDetails.AddChild(Surface(group, "0b192c", 14, 9));
        }
        void Assessment()
        {
            if (report.Rank != 6 || report.Ended) return;
            var action = PrestigeButton(report.Attempts == 0 ? "Request assessment" : "Retry assessment",
                () => PrestigeCommand(session => session.RequestAssessment()));
            action.Name = "Assess";
            action.Icon = HudIcon("star", 20, report.CanAssess ? "ffc667" : "97abbf");
            _prestigeDetails.AddChild(action);
            _prestigeDetails.AddChild(Wrap($"{report.Attempts} attempts   ·   " +
                (report.CanAssess ? "Ready. Assessment rechecks live service coverage." : "Review unmet requirements. You can try again."), 14, Muted));
        }
        switch (_prestigeTab)
        {
            case 0:
                var card = report.Ranks[_selectedRank - 1];
                var selectedTitle = Heading($"Rank {card.Rank}   /   {card.Name}", 23);
                selectedTitle.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                _prestigeDetails.AddChild(selectedTitle);
                ShowRankProgress(report, card);
                if (card.Rank == 7) Assessment();
                if (card.Rank == report.Rank + 1)
                {
                    if (report.Issues.Length > 0) Group("STILL NEEDED", report.Issues, PrestigeAmber);
                    else if (report.Rank < 6) _prestigeDetails.AddChild(Wrap("Next review at midnight.", 15, PrestigeGreen));
                }
                Group("REQUIREMENTS", card.Requirements);
                Group("PERMANENT REWARDS", card.Rewards, PrestigeGold);
                if (card.Rank == report.Rank + 1) Group("WHOLE SITE   /   DAILY RESULTS", report.Summary);
                if (card.Rank >= 5 && !report.Sandbox && !report.Ended && report.Goal != card.Rank && Session.Day == 1)
                    _prestigeDetails.AddChild(PrestigeButton($"Set {card.Name} as career goal",
                        () => PrestigeCommand(session => session.SetCareerGoal(card.Rank))));
                break;
            case 1:
                if (World.Rank >= 5 && !report.Ended)
                    _prestigeDetails.AddChild(PrestigeButton(Session.ShowcasesEnabled ? "Pause international demand" : "Enable international demand",
                        () => PrestigeCommand(session => session.SetShowcases(!session.ShowcasesEnabled))));
                Group("WORLDWIDE REACH   /   14 DAYS", report.International);
                break;
            case 2:
                Assessment();
                Group("WHOLE HOTEL   /   SERVICE COVERAGE", report.Hotel);
                if (report.Rank == 6) Group("STILL NEEDED", report.Issues, PrestigeAmber);
                break;
            case 3:
                Group("DAILY RECORDS   /   WHOLE SITE", report.History.Length == 0
                    ? ["The first daily record closes at midnight."] : report.History);
                break;
            case 4:
                Group("PERMANENT REWARDS", report.Rewards, PrestigeGold);
                break;
        }
    }
}
