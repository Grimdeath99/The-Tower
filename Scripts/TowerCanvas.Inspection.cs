using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private readonly record struct PersonVisual(PersonState Person, JourneyView Journey, Vector2 Position,
        PersonPose Pose, bool FacingLeft);
    private readonly List<PersonVisual> _visiblePeople = [];

    private List<PersonVisual> PersonVisuals(Dictionary<long, JourneyView>? snapshot = null, long? focus = null)
    {
        var journeys = snapshot ?? OwnerGame.Session.Transport.Journeys.ToDictionary(j => j.PersonId);
        _visiblePeople.Clear();
        BeginOccupantPass();
        var viewport = new Rect2(-Origin / Zoom, Size / Zoom).Grow(44);
        // Queue spacing is cosmetic. Physical positions, capacity and dispatch remain in the core.
        var queueOffsets = new Dictionary<long, Vector2>();
        foreach (var group in journeys.Values.Where(j => j.State == JourneyState.Waiting).GroupBy(j => (j.Floor, j.BankId, Bay: (int)j.X)))
        {
            // Form the queue on the side with room. Never draw people floating over
            // a gap or beyond either edge, even for an isolated one-bay landing.
            int spaceLeft = 0, spaceRight = 0;
            while (spaceLeft < 3 && OwnerGame.World.HasFloor(group.Key.Floor, group.Key.Bay - spaceLeft - 1)) spaceLeft++;
            while (spaceRight < 3 && OwnerGame.World.HasFloor(group.Key.Floor, group.Key.Bay + spaceRight + 1)) spaceRight++;
            int side = spaceLeft >= spaceRight ? -1 : 1;
            int across = Math.Clamp(Math.Max(spaceLeft, spaceRight) * Bay / 10, 1, 6);
            var index = 0;
            foreach (var j in group.OrderBy(j => j.WaitSinceTick).ThenBy(j => j.PersonId))
            {
                var distance = across == 1 ? 5 : 17 + 10 * (index % across);
                queueOffsets[j.PersonId] = new Vector2(side * distance, -5 * (index / across % 3));
                index++;
            }
        }
        // A lift can unload a whole group on one tick. Spread its walkers within
        // their current span, converging at the doors. Hit testing uses this same pass.
        if (OwnerGame.World.SkyStructures.Count > 0)
        {
            foreach (var group in journeys.Values.Where(j => j.State == JourneyState.Walking
                && j.RemainingRoute?.FirstOrDefault() is { Kind: RouteKind.Walk }
                && OwnerGame.World.SkyAt((int)Math.Floor(j.X + .5), j.Floor) is { } hall && hall.Floor == j.Floor)
                .GroupBy(j => (j.Floor, j.X, Leg: j.RemainingRoute![0])))
            {
                var (_, x, leg) = group.Key;
                int count = group.Count();
                if (count < 2) continue;
                float available = (float)Math.Min(Math.Abs(x - leg.FromX), Math.Abs(x - leg.ToX)) * Bay;
                float spacing = Math.Min(15, 2 * available / count);
                int i = 0;
                foreach (var walker in group.OrderBy(j => j.PersonId))
                {
                    queueOffsets[walker.PersonId] = new Vector2((i - (count - 1) * .5f) * spacing, -(i % 3) * 2);
                    i++;
                }
            }
        }
        foreach (var person in OwnerGame.Session.People)
        {
            if (!journeys.TryGetValue(person.Id, out var journey)) continue;
            if (journey.State == JourneyState.Riding && focus != person.Id) continue;
            var position = new Vector2((float)((journey.X + .5) * Bay), (float)(-journey.DrawFloor * Story - 7));
            // A rider at the top of a Sky Wheel can be two storeys above the public entrance.
            if (focus != person.Id && (position.Y < viewport.Position.Y ||
                position.Y > viewport.End.Y + (journey.State == JourneyState.Arrived ? 2 * Story : 0))) continue;
            bool left = journey.State == JourneyState.Walking && journey.RemainingRoute?.FirstOrDefault() is { } next && next.ToX < next.FromX;
            var pose = journey.State == JourneyState.Walking ? PersonPose.Walk :
                journey.State == JourneyState.Waiting ? PersonPose.Wait : PersonPose.Stand;
            if (journey.State == JourneyState.Walking && journey.RemainingRoute?.FirstOrDefault() is { Kind: RouteKind.Stair } leg)
            {
                var lower = Math.Min(leg.FromFloor, leg.ToFloor);
                var connection = OwnerGame.Session.Transport.Stairs.FirstOrDefault(stair => stair.LowerFloor == lower && stair.X == leg.FromX);
                if (connection != null)
                {
                    var width = OwnerGame.Session.Transport.ConnectionWidth(connection);
                    var area = StairOpening(connection.X, lower, width * Bay);
                    if (connection.Direction == 0)
                    {
                        double progress = journey.DrawFloor - lower;
                        position = StairPosition(area, lower, progress);
                        left = leg.ToFloor > leg.FromFloor ? progress > .5 : progress < .5;
                    }
                    else if (!UsesLobbyEscalator(connection.X, lower, width))
                    {
                        // Side view alternates slope between floors. The return belt
                        // sits one step behind the near belt and meets it at the ends.
                        bool reverse = (lower & 1) != 0;
                        bool up = leg.ToFloor > leg.FromFloor;
                        float t = (float)Math.Clamp(journey.DrawFloor - lower, 0, 1);
                        float run = reverse ? 1 - t : t;
                        position.X = connection.X * Bay + width * Bay * ((8 + 64 * run) / StairWidth);
                        if (!up) position.Y -= Math.Min(6, 64 * Math.Min(t, 1 - t));
                        left = up == reverse;
                        pose = PersonPose.Stand;
                    }
                    else
                    {
                        // Both belts run straight through a tall lobby. Use the same taper
                        // as the sprite, including on old down-facing links.
                        bool up = leg.ToFloor > leg.FromFloor;
                        var (start, levels) = VisibleStairRun(connection.X, lower);
                        float t = (float)Math.Clamp((journey.DrawFloor - start) / levels, 0, 1);
                        float laneOffset = width == 1 ? 7 - 1.5f * t : (width * Bay / (float)StairWidth) *
                            (levels == 1 ? 17 - 5 * t : 18 - 6 * t);
                        position.X = (connection.X + width * .5f) * Bay + (up ? -laneOffset : laneOffset);
                        left = false;
                        pose = up ? PersonPose.EscalatorUp : PersonPose.EscalatorDown;
                    }
                }
            }
            // Walking, riding and changing floors always belong to transport. A contract,
            // a reservation or an assigned service destination cannot move somebody inside.
            if (journey.State == JourneyState.Arrived &&
                OwnerGame.Session.RoomForPerson(person.Id) is { } room &&
                (HotelCatalog.Find(room.Room.DefinitionId) is { IsService: true } &&
                    (room.Occupants.Contains(person) || room.WaitingOutside.Contains(person)) ||
                person.Activity is PersonActivity.Visiting or PersonActivity.BeingServed or PersonActivity.WaitingForService or PersonActivity.Working ||
                person.Activity == PersonActivity.Arriving && room.OutsideQueue != 0 &&
                (LeisureCatalog.IsVenue(room.Room.DefinitionId) || ServiceCatalog.IsRoom(room.Room.DefinitionId))))
            {
                int start = room.Room.X * Bay;
                int end = start + OwnerGame.Session.World.RoomWidth(room.Room) * Bay;
                if (person.Id != focus && (start > viewport.End.X || end < viewport.Position.X)) continue;
                if (!TryOccupantPost(room, person, focus ?? OwnerGame.SelectedPersonId, out position, out pose, out left)) continue;
                // A desk or seat behind a shaft should not paint over a car or intercept
                // a transport click. Inspect room and following the person reveal it.
                if (person.Id != (focus ?? OwnerGame.SelectedPersonId) && pose != PersonPose.Wait
                    && VisiblePassage(Mathf.FloorToInt(position.X / Bay), Mathf.FloorToInt(-position.Y / Story))) continue;
            }
            if (queueOffsets.TryGetValue(person.Id, out var offset)) position += offset;
            if (focus == person.Id || viewport.HasPoint(position))
                _visiblePeople.Add(new PersonVisual(person, journey, position, pose, left));
        }
        return _visiblePeople;
    }

    public Vector2? PersonScreenPosition(long id)
    {
        var visual = PersonVisuals(focus: id).Find(p => p.Person.Id == id);
        return visual.Person == null ? null : Origin + visual.Position * Zoom;
    }

    public Vector2? BankScreenPosition(int id, int carId = 1)
    {
        var cars = OwnerGame.Session.Transport.Cars;
        var car = cars.FirstOrDefault(c => c.BankId == id && c.CarId == carId);
        var bank = OwnerGame.Session.Transport.Banks.FirstOrDefault(b => b.Definition.Id == id);
        if (car == null || bank == null) return null;
        int depth = cars.Where(c => c.BankId == id && c.ShaftId == car.ShaftId).Max(c => c.Slot);
        return Origin + CarDrawingRect(car, bank.Definition, depth).GetCenter() * Zoom;
    }

    // Depth is shown as horizontal bands within a single shaft. Use the same
    // pixel boundaries for drawing and hit testing, even when cars cross.
    private Rect2 CarDrawingRect(CarView car, BankDefinition bank, int depth)
    {
        var large = HighCapacityLift.Find(bank.TypeId);
        float y = (float)(-(car.DrawFloor + 1) * Story);
        var opening = large != null
            ? new Rect2(car.X * Bay + 4, y, large.Width * Bay - 8, Story)
            : CoreOpening(car.X, car.Floor, OwnerGame.Session.Transport.LaneWidth(bank) * Bay);
        if (depth == 1)
            return large != null ? new Rect2(opening.Position.X, Mathf.Round(y + 12), opening.Size.X, 46)
                : new Rect2(opening.Position.X + opening.Size.X * .13f, y + 11, opening.Size.X * .74f, 46);
        float band = opening.Size.X / depth;
        float left = Mathf.Round(opening.Position.X + (car.Slot - 1) * band);
        float right = Mathf.Round(opening.Position.X + car.Slot * band);
        float height = Mathf.Clamp(Mathf.Round(band * 1.6f), 18, 46);
        return new Rect2(left, Mathf.Round(y + 58 - height), Math.Max(1, right - left - 1), height);
    }

    private CarView? CarAtPoint(Vector2 point)
    {
        var local = (point - Origin) / Zoom;
        var cars = OwnerGame.Session.Transport.Cars;
        var banks = OwnerGame.Session.Transport.Banks.ToDictionary(b => b.Definition.Id);
        foreach (var group in cars.GroupBy(c => (c.BankId, c.ShaftId)))
        {
            if (!OwnerGame.ShowShaft(group.Key.BankId)) continue;
            var bank = banks[group.Key.BankId].Definition;
            int depth = group.Max(c => c.Slot);
            foreach (var car in group)
            {
                var area = CarDrawingRect(car, bank, depth);
                if (depth > 1 && Zoom >= 1.65f && area.Size.X >= 4) area = area.GrowSide(Side.Top, 12);
                if (area.HasPoint(local)) return car;
            }
        }
        return null;
    }

    public void FocusPerson(long id)
    {
        var view = OwnerGame.Session.InspectPerson(id);
        if (view?.Journey is { State: JourneyState.Riding, BankId: { } bank } journey) { FocusBank(bank, journey.CarId ?? 1); return; }
        if (PersonScreenPosition(id) is { } position) Pan(new Vector2(Size.X * .5f, Size.Y * .6f) - position);
    }

    public void FocusBank(int id, int carId = 1)
    { if (BankScreenPosition(id, carId) is { } position) Pan(new Vector2(Size.X * .5f, Size.Y * .6f) - position); }

    private bool TryInspectAt(Vector2 point)
    {
        var person = PersonVisuals().Where(p => p.Journey.State != JourneyState.Riding)
            .Select(p => (p.Person.Id, Point: Origin + (p.Position + new Vector2(0, p.Pose == PersonPose.Spectator ? -6 : -13)) * Zoom,
                Small: p.Pose == PersonPose.Spectator))
            .Where(p => Math.Abs(p.Point.X - point.X) <= Math.Max(5, (p.Small ? 4 : 6) * Zoom) && Math.Abs(p.Point.Y - point.Y) <= Math.Max(7, (p.Small ? 6 : 15) * Zoom))
            .OrderBy(p => p.Point.DistanceSquaredTo(point)).ThenBy(p => p.Id).FirstOrDefault();
        if (person.Id > 0) { OwnerGame.SelectPerson(person.Id); return true; }
        if (CarAtPoint(point) is { } car)
        { OwnerGame.SelectBank(car.BankId, car.CarId); return true; }
        var cell = Cell(point);
        if (OwnerGame.ConnectionAt(cell.X, cell.Floor) != null)
            return OwnerGame.InspectTransportAt(cell.X, cell.Floor);
        if (OwnerGame.ElevatorOrMachineryAt(cell.X, cell.Floor) is { } bank && OwnerGame.ShowShaft(bank.Definition.Id))
            return OwnerGame.InspectTransportAt(cell.X, cell.Floor);
        var worldPoint = (point - Origin) / Zoom;
        foreach (var link in OwnerGame.Session.Transport.Stairs.Where(s => s.LowerFloor == cell.Floor))
        {
            int bays = OwnerGame.Session.Transport.ConnectionWidth(link);
            if (StairOpening(link.X, cell.Floor, bays * Bay).HasPoint(worldPoint)) return OwnerGame.InspectTransportAt(link.X, cell.Floor);
        }
        return false;
    }

    private void DrawSelectedRoute()
    {
        if (OwnerGame.SelectedPersonId is not { } id || OwnerGame.Session.Transport.JourneyFor(id) is not { } journey
            || journey.RemainingRoute is not { Count: > 0 } route) return;
        var previous = new Vector2((float)((journey.X + .5) * Bay), (float)(-journey.DrawFloor * Story - 8));
        int? lastBank = null;
        foreach (var leg in route)
        {
            var target = new Vector2((leg.ToX + .5f) * Bay, -leg.ToFloor * Story - 8);
            var color = C(leg.Kind == RouteKind.Elevator ? "f0c889" : "91e1cd");
            DrawLine(previous, target, new Color(color, .75f), 2);
            DrawCircle(target, 3, color);
            if (leg.Kind == RouteKind.Elevator)
            {
                if (lastBank.HasValue && lastBank != leg.BankId)
                    Caption(previous + new Vector2(5, -8), "TRANSFER " + Main.FloorName(leg.FromFloor), 11, C("f0c889"));
                lastBank = leg.BankId;
            }
            previous = target;
        }
    }
}
