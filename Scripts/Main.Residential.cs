using Godot;
using System.IO;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private readonly HashSet<string> _favoriteHomes = new(StringComparer.Ordinal);
    private Button _favoriteHomesOnly = null!;
    private string _favoriteHomesPath = "";

    private static string HomeLimit(int capacity) => capacity == 1 ? "1 resident" : $"Up to {capacity} residents";

    private CommandResult RoomBuildPreview(int x, int floor)
    {
        var result = BuildingSession.ValidateRoom(ActiveDefinition, x, floor);
        if (!result.Success) return result;
        if (Catalog.Get(ActiveDefinition).Office is { } office)
            return result with { Message = $"{OfficeSpan(floor, office.Height)}  ·  Bays {x+1}–{x+office.Width}  ·  {office.Capacity} positions  ·  One lease" };
        if (ActiveDefinition == "subway")
        {
            var station = Catalog.Get(ActiveDefinition);
            return result with
            {
                Message = $"{SubwayLine}  ·  {FloorName(floor + station.Height - 1)}–{FloorName(floor)}  ·  Entrance {FloorName(floor)}  ·  Bays {x+1}–{x+station.Width}"
            };
        }
        if (Catalog.Get(ActiveDefinition).Service is { } service)
            return result with { Message = ServiceAccessPreview(service, x, floor) };
        if (Catalog.Get(ActiveDefinition).Leisure is { } venue)
        {
            string upper = venue.Height > 1 ? $" to {FloorName(floor + venue.Height - 1)}" : "";
            return result with { Message = $"Entrance {FloorName(floor)}{upper}  ·  {venue.Capacity} places  ·  {ExactMoney(venue.PriceMinor)} ticket" };
        }
        if (Catalog.Get(ActiveDefinition) is not { Residential: not null } d) return result;
        var levels = d.Height == 1 ? "One floor" : $"Entrance {FloorName(floor)} · Upper {FloorName(floor + 1)}";
        return result with { Message = $"{levels} · {HousingPrice(d)}" };
    }

    private string HomeBudget(string model) =>
        ExactMoney(Session.HousingBudgetLimit(model)) + (model == "Home" ? "/day" : "");

    private static string HomePreferences(ResidentialProfile profile)
    {
        var features = profile.Preferences.Select(p => p switch
        {
            "access" => "a short commute", "shopping" => "nearby shops",
            "quiet" => "low noise", "services" => "good upkeep", _ => null
        }).OfType<string>().ToArray();
        return features.Length == 0 ? "" : "May appeal to households looking for " + string.Join(" or ", features) + ". ";
    }

    private string HomeCashExample(FacilityDefinition d, BusinessRule rule)
    {
        const int days = 7;
        bool rental = rule.Model == "Home";
        long price = Math.Min(rule.PriceMinor, Session.HousingBudgetLimit(rule.Model));
        long receipts = rental ? days * price : price;
        long upkeep = days * rule.UpkeepMinor;
        return $"FIRST {days} DAYS · EXAMPLE\n" +
            (rental ? "With seven rent payments" : "With one completed sale") +
            (price == rule.PriceMinor ? " at the asking price" : $" after lowering the price to {HomeBudget(rule.Model)}") +
            $", tower cash changes by {FinanceMoney(receipts - d.CostMinor - upkeep)}. " +
            $"This includes construction and {ExactMoney(upkeep)} upkeep. Supporting floors and other expenses are separate.";
    }

    // Starred designs are a local preference, independent of any tower or save version.
    private void LoadFavoriteHomes(string? settingsPath)
    {
        _favoriteHomesPath = Path.Combine(settingsPath == null ? _saveDirectory :
            Path.GetDirectoryName(ProjectSettings.GlobalizePath(settingsPath))!, "residential-favorites.txt");
        LoadDecorFavorites();
        LoadLeisureFavorites();
        LoadServiceFavorites();
        LoadOfficeFavorites();
        LoadHotelFavorites();
        _favoriteHomes.Clear();
        try
        {
            if (!File.Exists(_favoriteHomesPath)) return;
            foreach (var id in File.ReadLines(_favoriteHomesPath))
                if (Catalog.TryGet(id, out var d) && d != null && IsHousing(d)) _favoriteHomes.Add(id);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning("Unable to read residential favorites. " + e.Message);
        }
    }

    private Button HomeFavoriteButton(FacilityDefinition d) =>
        FavoriteStar(d.Id, d.Name, _favoriteHomes, _favoriteHomesPath, _favoriteHomesOnly);

    private Button FavoriteStar(string id, string name, HashSet<string> favorites, string path, Button only)
    {
        var star = new Button
        {
            Name = "Favorite", ToggleMode = true, Flat = true, FocusMode = FocusModeEnum.All,
            MouseDefaultCursorShape = CursorShape.PointingHand, SizeFlagsVertical = SizeFlags.ShrinkCenter
        };
        void Reflect(bool selected)
        {
            star.SetPressedNoSignal(selected);
            star.Icon = HudIcon("star", 17, selected ? Gold : "7691ab");
            star.AccessibilityName = selected ? $"Remove {name} from favorites" : $"Add {name} to favorites";
            DistrictHints.Set(star, star.AccessibilityName);
        }
        Reflect(favorites.Contains(id));
        star.Toggled += selected =>
        {
            if (selected) favorites.Add(id);
            else favorites.Remove(id);
            Reflect(selected);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllLines(path + ".tmp", favorites.Order(StringComparer.Ordinal));
                File.Move(path + ".tmp", path, true);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                SetStatus("Favorites changed for this session only. " + e.Message);
            }
            if (!selected && only.ButtonPressed) RefreshRoomList();
        };
        return star;
    }

    private void OpenHouseholdMove(TenantContract lease)
    {
        if (SelectedId != lease.RoomId || Session.TenantFor(lease.RoomId)?.Id != lease.Id)
        {
            SetStatus("This lease has changed. Check the household before moving.");
            RefreshManage();
            return;
        }

        var dialog = new ConfirmationDialog
        {
            Name = "HouseholdMove", Title = "Move household", Exclusive = true,
            DialogHideOnOk = false, Size = new(562, 340), MinSize = new(460, 290)
        };
        var submit = dialog.GetOkButton();
        submit.Text = "Move household";
        submit.Disabled = true;
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
        var body = Column(10);
        body.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        body.AddChild(Heading($"Household #{lease.Id}  ·  {lease.MemberIds.Length} assigned", 25));
        body.AddChild(Wrap($"Moving ends the lease on room #{lease.RoomId} at {ExactMoney(lease.AgreedRentMinor)}/day. Choose a new home for the entire household.", 16));
        var choice = new OptionButton { Name = "Destination", FitToLongestItem = false, ClipText = true };
        var terms = Wrap("", 16, Accent);
        var reason = Wrap("", 15, Muted);
        body.AddChild(choice);
        body.AddChild(terms);
        body.AddChild(reason);
        scroll.AddChild(body);
        dialog.AddChild(scroll);
        _managementWindows.Add(dialog);
        AddChild(dialog);
        dialog.VisibilityChanged += () => { if (!dialog.Visible) dialog.QueueFree(); };
        dialog.TreeExited += () => _managementWindows.Remove(dialog);

        var targets = World.Rooms.Where(room => room.Id != lease.RoomId && IsHousing(Catalog.Get(room.DefinitionId)) &&
                Session.PresentationFor(room.Id).State == RoomVisualState.Vacant)
            .OrderBy(room => room.Floor).ThenBy(room => room.X).ToArray();
        foreach (var target in targets)
            choice.AddItem($"#{target.Id}  ·  {Catalog.Get(target.DefinitionId).Name}  ·  Floor {FloorName(target.Floor)}");
        long quotedPrice = -1;
        void Preview()
        {
            if (choice.Selected < 0)
            {
                choice.Visible = false;
                reason.Text = "There are no available homes. Open a vacant rental or condominium first.";
                return;
            }
            var target = targets[choice.Selected];
            var rule = _rules.For(target.DefinitionId)!;
            quotedPrice = Session.OperationFor(target.Id)?.PriceMinor ?? -1;
            terms.Text = HomeLimit(rule.Capacity) + "  ·  " + (rule.Model == "Home"
                ? $"New rent {ExactMoney(quotedPrice)}/day" : $"Buy for {ExactMoney(quotedPrice)} now. The sale settles immediately.");
            var quote = Session.PreviewHouseholdMove(lease.RoomId, target.Id);
            reason.Text = quote.Message;
            submit.Disabled = !quote.Success;
        }
        choice.ItemSelected += _ => Preview();
        dialog.Confirmed += () =>
        {
            if (submit.Disabled || choice.Selected < 0) return;
            submit.Disabled = true;
            long destination = targets[choice.Selected].Id;
            if (SelectedId != lease.RoomId || Session.TenantFor(lease.RoomId)?.Id != lease.Id ||
                Session.OperationFor(destination)?.PriceMinor != quotedPrice)
            {
                reason.Text = "The household or price changed. Close this form and review the current terms.";
                return;
            }
            var result = EditSession().MoveHousehold(lease.RoomId, destination);
            if (!result.Success) { reason.Text = result.Message; return; }
            dialog.Hide();
            ApplyOperation(result);
            ManageWorldRoom(destination);
        };
        Preview();
        dialog.PopupCentered();
    }
}
