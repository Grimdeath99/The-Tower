using Godot;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // Browsers and cashiers share the rear aisle. Draw them before the
    // display fronts, transport, paying customers and the corridor queue.
    private static bool BehindDisplay(PersonPose pose) =>
        pose is PersonPose.ShopWalk or >= PersonPose.ShopPhone and <= PersonPose.ShopBox;

    // The wider counter uses two stations even in compact shops.
    internal static bool HasTwinRegisters(string id) => id is "electronics" or "computer-store";

    internal static int OpenRegisters(RoomPresentation view) =>
        view.Powered && view.ClosureReason.Length == 0 &&
        view.SpriteState is RoomVisualState.Active or RoomVisualState.SomePeople or RoomVisualState.Busy or RoomVisualState.Quiet
            ? Math.Min(view.WorkCapacity, HasTwinRegisters(view.Room.DefinitionId) ? 2 : 1) : 0;

    private readonly List<PersonVisual> _shopBrowsers = [];

    private int DrawShoppingFloor(CanvasItem surface, int x, int y, int width, RoomPresentation view)
    {
        var room = view.Room;
        int registers = OpenRegisters(view);
        int style = StoreStyle(room);
        // The back wall TV stays behind the aisle even on animated frames.
        if (room.DefinitionId == "electronics" && registers > 0 && RoomPhase(room.Id, 12, 4) is > 0 and var screen)
            surface.DrawTexture(RoomSprites.Get("electronics", $"screen-{style}-{screen}"), new(x + 25, y + 17));

        _shopBrowsers.Clear();
        if (view.VisitorsInside > 0)
        {
            if (_postWorld != OwnerGame.Session.RuntimeIdentity || _postTick != OwnerGame.Session.Tick)
                BeginOccupantPass();
            var origin = new Vector2(room.X * Bay + 2, -(room.Floor + 1) * Story + 3);
            foreach (var actor in view.Occupants)
            {
                if (actor.Activity != PersonActivity.Visiting ||
                    !TryOccupantPost(view, actor, OwnerGame.SelectedPersonId, out var feet, out var pose, out bool left) ||
                    !BehindDisplay(pose) ||
                    OwnerGame.Session.Transport.JourneyFor(actor.Id) is not { State: JourneyState.Arrived } journey) continue;
                _shopBrowsers.Add(new PersonVisual(actor, journey, feet - origin + new Vector2(x, y), pose, left));
            }
            // Paint the far row first without changing the order used by the simulation.
            for (int row = 1; row >= 0; row--)
                foreach (var visual in _shopBrowsers)
                    if (visual.Position.Y == y + Story - 3 - BrowserInset(row)) DrawResident(surface, visual);
        }
        if (_shopBrowsers.Count + registers == 0) return 0;
        for (int till = 0; till < registers; till++)
        {
            bool serving = till < view.Workload;
            int frame = RoomMotion ? ((int)(_decorSeconds * (serving ? 3 : 1.25)) + style + till * 2) % 4 : 0;
            int center = width - (HasTwinRegisters(room.DefinitionId) ? 33 - till * 20 : 13);
            surface.DrawTexture(CashierSprite(style, till, serving, frame), new Vector2(x + center - 8, y + 16));
        }
        string layer = (CompactStore(room) ? "compact-foreground-" : "foreground-") + style;
        surface.DrawTexture(RoomSprites.Get(room.DefinitionId, layer), new Vector2(x, y), RoomLight(view));
        return _shopBrowsers.Count;
    }

    private static int BrowserInset(int row) => 13 + row * 5;

    // Use the room clock so pause, reduced motion and inspector redraws agree.
    // Different cadences keep a full queue from raising every item in unison.
    private int ShoppingFrame(long id) => RoomMotion
        ? (int)((long)(_decorSeconds * (3.2 + id % 4 * .35)) + id % 4) % 4 : 0;

    private static PersonPose ShoppingItem(string store, long slot, bool inLine) => store switch
    {
        "shop" => slot % 4 == 0 ? PersonPose.ShopBox : PersonPose.ShopBasket,
        _ when inLine && slot % 3 != 0 => PersonPose.ShopBox,
        "electronics" => PersonPose.ShopPhone,
        "computer-store" => PersonPose.ShopLaptop,
        "clothing-store" => PersonPose.ShopShirt,
        "childrens-clothing" => PersonPose.ShopKidsOutfit,
        "bags-luggage" => PersonPose.ShopSuitcase,
        "shoe-store" => inLine ? PersonPose.ShopShoe : PersonPose.ShopCompareShoes,
        "video-games" => PersonPose.ShopController,
        _ => slot % 2 == 0 ? PersonPose.ShopShoe : PersonPose.ShopBall
    };

    // Leave room between baskets until the line fills the foreground aisle.
    private static int StoreLineX(int width, int rank, int waiting) =>
        Math.Max(width - 46 - rank * 16, StoreQueueX(width, rank, Math.Max(2, waiting)));

    private (int X, int Inset, PersonPose Pose, bool Left) BrowseStore(
        RoomPresentation view, long id, int width, int slot)
    {
        // Eleven is coprime to each store capacity. Early arrivals spread out
        // between islands, then fill the gaps in two staggered rows.
        int capacity = view.Capacity;
        int aisle = (slot - 2) * 11 % capacity;
        int home = StoreQueueX(width, aisle, capacity);
        int inset = BrowserInset(aisle % 2);
        var item = ShoppingItem(view.Room.DefinitionId, slot, false);
        bool left = aisle % 2 == 0;
        int free = Math.Max(0, capacity - view.VisitorsInside - view.OutsideQueue);
        int reach = 28 * free / capacity;
        if (!RoomMotion || reach < 5) return (home, inset, item, left);

        // Stay in our half of the gap to each neighbor, even if they walk
        // towards us. The same moving post is used for picking and portraits.
        int min = Math.Max(StoreAisleStart, home - reach);
        int max = Math.Min(width - 46, home + reach);
        for (int i = 0; i < view.Occupants.Count; i++)
        {
            if (!_posts.TryGetValue(view.Occupants[i].Id, out var peer) || peer.Slot < 2 || peer.Slot == slot) continue;
            int other = (peer.Slot - 2) * 11 % capacity;
            int gap = other % 2 == aisle % 2 ? 7 : 4;
            int x = StoreQueueX(width, other, capacity);
            if (x < home) min = Math.Max(min, (home + x) / 2 + gap);
            else max = Math.Min(max, (home + x) / 2 - gap);
        }

        int distance = home - min >= max - home ? min - home : max - home;
        if (Math.Abs(distance) < 5) return (home, inset, item, left);
        double t = (_decorSeconds + id % 31 * 1.37) % 6;
        left = distance < 0;
        if (t < 2) return (home, inset, item, left);
        if (t >= 3 && t < 5) return (home + distance, inset, item, !left);
        double progress = t < 3 ? t - 2 : 6 - t;
        return (home + (int)Math.Round(progress * distance), inset, PersonPose.ShopWalk, t < 3 ? left : !left);
    }
}
