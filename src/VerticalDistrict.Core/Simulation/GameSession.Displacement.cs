using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    /// <summary>
    /// Every affected actor must have a legal route from their current physical position.
    /// The caller executes the resulting plan only after all other demolition checks pass.
    /// </summary>
    private string? DisplacementBlocker(long roomId, out Action applyDisplacement)
    {
        applyDisplacement = static () => { };
        var affected = _people.Values.Where(person => person.RoomId == roomId || person.ServiceTargetId == roomId
            || OutingFor(person.Id)?.OriginRoomId == roomId);
        List<Action> returns = [];
        List<(PersonState Person, Action Redirect)> plans = [];
        var entrance = Entrance;
        foreach (var person in affected)
        {
            if (OutingFor(person.Id) is { } outing && outing.OriginRoomId != roomId)
            {
                var origin = WorkerOrigin(Room(outing.OriginRoomId)!, person.Id);
                var homeward = Transport.PrepareDiversion(person.Id, origin.Floor, origin.X);
                if (homeward == null) return $"Restore a route back to room #{origin.Id} for {person.Role} #{person.Id}.";
                returns.Add(() => ReturnFromOuting(person, outing, homeward));
                continue;
            }
            // When only a job disappears its worker still belongs to the original depot.
            bool returnToDepot = person.Role == "Staff" && person.RoomId != roomId;
            var target = returnToDepot ? Room(person.RoomId) : entrance;
            if (target == null || target.Id == roomId)
                return returnToDepot ? $"Worker #{person.Id} has no surviving service depot."
                    : $"Open a ground lobby so {person.Role.ToLowerInvariant()} #{person.Id} can leave.";
            var redirect = Transport.PrepareDiversion(person.Id, target.Floor, target.X);
            if (redirect == null)
            {
                var place = returnToDepot ? "the service depot" : "the ground lobby";
                var path = person.Role == "Staff" ? "service" : "public";
                return $"{person.Role} #{person.Id} needs a {path} route to {place}. Restore access before demolition.";
            }
            plans.Add((person with
            {
                RoomId = target.Id,
                ServiceTargetId = null,
                DisplacedFromRoomId = returnToDepot ? null : roomId,
                Activity = returnToDepot ? PersonActivity.Returning : PersonActivity.Leaving,
                ActionAt = Tick
            }, redirect));
        }
        applyDisplacement = () =>
        {
            foreach (var returnHome in returns) returnHome();
            foreach (var (person, redirect) in plans)
            {
                ReleasePlace(person.Id);
                if (_serviceVisits.Remove(person.Id, out var request)) StoreParcels(request.RoomId);
                if (_outings.Remove(person.Id)) DetachOrder(person.Id);
                redirect();
                _people[person.Id] = person;
            }
        };
        return null;
    }

    private void ResolveDisplacement(PersonState person, JourneyView journey)
    {
        if (journey.State == JourneyState.Arrived)
        {
            // Release the physical actor only after reaching the entrance. No entry, sale,
            // checkout or departure charge belongs to the visitor's temporary exit room.
            CompletedTrips++;
            if (person.Role == "Staff")
            {
                Transport.ForgetJourney(person.Id);
                _people.Remove(person.Id);
            }
            else RemovePerson(person, false);
            return;
        }
        if (journey.State is JourneyState.Abandoned or JourneyState.Unreachable)
        {
            if (person.Activity == PersonActivity.Stranded && Tick < person.ActionAt) return;
            var retry = Transport.PrepareDiversion(person.Id, journey.DestinationFloor, journey.DestinationX);
            if (retry == null)
            {
                _people[person.Id] = person with { Activity = PersonActivity.Stranded, ActionAt = Tick + 120 };
                return;
            }
            retry();
        }
        if (person.Activity != PersonActivity.Leaving)
            _people[person.Id] = person with { Activity = PersonActivity.Leaving, ActionAt = Tick };
    }

    private void ValidateDisplacement(PersonState person)
    {
        var journey = Transport.JourneyFor(person.Id)!;
        Require(person.DisplacedFromRoomId is > 0 && Room(person.DisplacedFromRoomId.Value) == null
            && World.Ledger.Any(entry => entry.Category == "Demolition.Room" && entry.EntityId == person.DisplacedFromRoomId
                && World.UsesSimulationTimestamp(entry) && entry.TimestampTicks >= person.CreatedAt),
            "A displaced person must reference a documented demolition during their stay.");
        Require(person.ServiceTargetId == null && person.Role != "Owner"
            && person.Activity is PersonActivity.Leaving or PersonActivity.Stranded
            && Room(person.RoomId) is { DefinitionId: "lobby", Floor: 0 } lobby
            && journey.DestinationFloor == lobby.Floor && IsRoomDoor(lobby, journey.DestinationX),
            "A displaced person must be exiting via a surviving ground lobby.");
    }
}
