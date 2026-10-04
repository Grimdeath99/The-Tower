using Godot;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private sealed record PersonVisual(PersonState Person, JourneyView Journey, Vector2 Position);

    private IEnumerable<PersonVisual> PersonVisuals()
    {
        var journeys = OwnerGame.Session.Transport.Journeys.ToDictionary(j => j.PersonId);
        // Queue spacing is cosmetic. Physical positions, capacity and dispatch remain in the core.
        var queueOffsets = new Dictionary<long, Vector2>();
        foreach (var group in journeys.Values.Where(j => j.State == JourneyState.Waiting).GroupBy(j => (j.Floor, j.BankId)))
        {
            var index = 0;
            foreach (var j in group.OrderBy(j => j.WaitSinceTick).ThenBy(j => j.PersonId))
            { queueOffsets[j.PersonId] = new Vector2(-8 * (index % 6 + 1), -5 * (index / 6 % 3)); index++; }
        }
        foreach (var person in OwnerGame.Session.People)
        {
            if (!journeys.TryGetValue(person.Id, out var journey)) continue;
            var position = new Vector2((float)((journey.X + .5) * Bay), (float)(-journey.DrawFloor * Story - 7));
            if (journey.State == JourneyState.Walking && journey.RemainingRoute?.FirstOrDefault() is { Kind: RouteKind.Stair } leg)
            {
                var lower = Math.Min(leg.FromFloor, leg.ToFloor);
                var connection = OwnerGame.Session.Transport.Stairs.FirstOrDefault(stair => stair.LowerFloor == lower && stair.X == leg.FromX);
                if (connection != null)
                {
                    var width = OwnerGame.PlacementWidth(connection.Direction == 0 ? "stair" : "escalator-up");
                    position.X = (float)((connection.X + width * (.15 + .7 * (journey.DrawFloor - lower))) * Bay);
                }
            }
            if (person.Activity == PersonActivity.Visiting)
            {
                var room = OwnerGame.World.Rooms.FirstOrDefault(r => r.Id == person.RoomId);
                if (room != null) position.X = room.X * Bay + 12 + (person.Id % Math.Max(1, OwnerGame.Catalog.Get(room.DefinitionId).Width - 1)) * Bay;
            }
            if (queueOffsets.TryGetValue(person.Id, out var offset)) position += offset;
            yield return new PersonVisual(person, journey, position);
        }
    }

    public Vector2? PersonScreenPosition(long id)
    {
        var visual = PersonVisuals().FirstOrDefault(p => p.Person.Id == id);
        return visual == null ? null : Origin + visual.Position * Zoom;
    }

    public Vector2? BankScreenPosition(int id, int carId = 1)
    {
        var car = OwnerGame.Session.Transport.Cars.FirstOrDefault(c => c.BankId == id && c.CarId == carId);
        var bank = OwnerGame.Session.Transport.Banks.FirstOrDefault(b => b.Definition.Id == id);
        return car == null || bank == null ? null : Origin + CarDrawingRect(car).GetCenter() * Zoom;
    }

    private Rect2 CarDrawingRect(CarView car)
    {
        var bank = OwnerGame.Session.Transport.Banks.Single(b => b.Definition.Id == car.BankId).Definition;
        var peers = OwnerGame.Session.Transport.Cars.Where(c => c.BankId == car.BankId && c.X == car.X).OrderBy(c => c.CarId).ToArray();
        var index = Array.FindIndex(peers, c => c.CarId == car.CarId);
        var width = OwnerGame.PlacementWidth(bank.ServiceOnly ? "elevator-service" : "elevator") * Bay / (float)peers.Length;
        return new Rect2(car.X * Bay + index * width + width * .12f, (float)(-(car.DrawFloor + 1) * Story + 16), width * .76f, 42);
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
            .Select(p => (p.Person.Id, Point: Origin + (p.Position + new Vector2(0, -9)) * Zoom))
            .Where(p => Math.Abs(p.Point.X - point.X) <= Math.Max(6, 7 * Zoom) && Math.Abs(p.Point.Y - point.Y) <= Math.Max(9, 14 * Zoom))
            .OrderBy(p => p.Point.DistanceSquaredTo(point)).ThenBy(p => p.Id).FirstOrDefault();
        if (person.Id > 0) { OwnerGame.SelectPerson(person.Id); return true; }
        foreach (var car in OwnerGame.Session.Transport.Cars)
        {
            if (BankScreenPosition(car.BankId, car.CarId) is not { } position) continue;
            if (new Rect2(Origin + CarDrawingRect(car).Position * Zoom, CarDrawingRect(car).Size * Zoom).HasPoint(point))
            { OwnerGame.SelectBank(car.BankId, car.CarId); return true; }
        }
        var cell = Cell(point);
        if (OwnerGame.ConnectionAt(cell.X, cell.Floor) != null)
            return OwnerGame.InspectTransportAt(cell.X, cell.Floor);
        foreach (var bank in OwnerGame.Session.Transport.Banks)
        {
            var shaft = OwnerGame.Session.Transport.Cars.FirstOrDefault(c => c.BankId == bank.Definition.Id && c.X == cell.X);
            if (shaft != null && cell.Floor >= bank.Definition.MinFloor && cell.Floor <= bank.Definition.MaxFloor)
            { OwnerGame.SelectBank(bank.Definition.Id, shaft.CarId); return true; }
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
