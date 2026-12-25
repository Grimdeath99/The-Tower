using Godot;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    internal void VerifyShowroomPositions(RoomPresentation view)
    {
        var ids = view.Occupants.Concat(view.WaitingOutside).Select(p => p.Id).ToHashSet();
        var positions = PersonVisuals().Where(v => ids.Contains(v.Person.Id)).Select(v => v.Position).ToArray();
        if (positions.Distinct().Count() != ids.Count ||
            positions.Any(p => p.X - 8 < view.Room.X * Bay + 2 + Bay))
            throw new InvalidOperationException("Missing, overlapping or doorway-blocking electronics shoppers.");
    }

    // Exercise the same projection used for both drawing and hit testing.
    internal void VerifyOccupantAnchors()
    {
        var session = OwnerGame.Session;
        var before = session.Serialize();
        var visible = PersonVisuals().ToArray();
        if (visible.Select(v => v.Person.Id).Distinct().Count() != visible.Length ||
            visible.Any(v => v.Journey.State == JourneyState.Riding))
            throw new InvalidOperationException("Duplicated an actor or a car passenger on the floor.");
        var used = new HashSet<(long, Vector2)>();
        foreach (var visual in visible)
        {
            var actor = visual.Person;
            if (visual.Journey.State != JourneyState.Arrived || session.RoomForPerson(actor.Id) is not { } view) continue;
            var room = view.Room;
            int levels = session.World.RoomHeight(room);
            var bounds = new Rect2(room.X * Bay, -(room.Floor + levels) * Story,
                session.World.RoomWidth(room) * Bay, levels * Story);
            if (!bounds.HasPoint(visual.Position - new Vector2(8, 29)) ||
                !bounds.HasPoint(visual.Position + new Vector2(7, 0)))
                throw new InvalidOperationException($"Actor {actor.Id} outside room {room.Id} or above its floor.");
            if (actor.Activity == PersonActivity.Arriving && view.WaitingOutside.Contains(actor) ||
                actor.Activity == PersonActivity.WaitingForService && session.DiningOrderFor(actor.Id) is not { AtTable: true })
            {
                if (!view.WaitingOutside.Contains(actor) || view.Occupants.Contains(actor) ||
                    visual.Pose != PersonPose.Wait || actor.Activity == PersonActivity.WaitingForService && visual.Position.Y != -room.Floor * Story - 5)
                    throw new InvalidOperationException("A waiting customer was seated inside.");
            }
            else if (!view.Occupants.Contains(actor) || !used.Add((room.Id, visual.Position)))
                throw new InvalidOperationException($"Unbound or shared interior anchor in {room.DefinitionId}.");
            if (visual.Pose == PersonPose.Type)
            {
                int localX = (int)visual.Position.X - room.X * Bay - 2;
                string directions = (StandardOfficeStyle(room.X, room.Floor) % 4) switch
                {
                    1 => "RLRL", 2 => "LRLR", 3 => "RRLL", _ => "LLLL"
                };
                bool facesLeft = directions[localX / 32] == 'L';
                if (room.DefinitionId != "office" || actor.Role != "Worker" ||
                    visual.FacingLeft != facesLeft || localX % 32 != (facesLeft ? 26 : 10))
                    throw new InvalidOperationException("Typing without an assigned office desk.");
            }
            if (actor.Activity == PersonActivity.Working &&
                (room.Id != actor.ServiceTargetId || visual.Pose != ServicePose(session.ServiceTaskForWorker(actor.Id)!.Kind)))
                throw new InvalidOperationException("Service worker was drawn away from the work site.");
        }
        static (long, Vector2, PersonPose, bool) Key(PersonVisual v) => (v.Person.Id, v.Position, v.Pose, v.FacingLeft);
        if (!visible.Select(Key).SequenceEqual(PersonVisuals().Select(Key)) || before != session.Serialize())
            throw new InvalidOperationException("Rebinding a paused scene moved actors or changed gameplay.");
        GD.Print($"OCCUPANT_ANCHORS_PASS {visible.Length} visible, {used.Count} distinct interior positions.");
    }

    internal void VerifyLobbyWalkers(long lobbyId)
    {
        var session = OwnerGame.Session;
        var lobby = session.PresentationFor(lobbyId);
        if (lobby.Inside == 0) throw new InvalidOperationException("No walkers in the lobby fixture.");
        if (session.RoomActivity()[lobbyId].Present != 0)
            throw new InvalidOperationException("Lobby walkers counted as room arrivals.");
        foreach (var actor in lobby.Occupants)
        {
            var visual = PersonVisuals(focus: actor.Id).Single(v => v.Person.Id == actor.Id);
            if (visual.Pose != PersonPose.Walk || visual.Position.Y != -7 ||
                visual.Position.X < lobby.Room.X * Bay ||
                visual.Position.X >= (lobby.Room.X + session.World.RoomWidth(lobby.Room)) * Bay)
                throw new InvalidOperationException("A lobby traveller left the ground-level path.");
        }
    }
}

public partial class Main
{
    private void VerifyTallLobbyOccupants()
    {
        var previous = Session;
        try
        {
            foreach (int height in new[] { 2, 3 })
            {
                Session = new GameSession(Catalog, _rules, _locations, sandbox: true);
                var lobby = Session.BuildLobby(0, 3, 21, height);
                var office = Session.BuildRoom("office", 23, 0);
                if (!lobby.Success || !office.Success) throw new InvalidOperationException("Lobby fixture placement failed.");
                long lobbyId = World.Rooms.Single(r => r.DefinitionId == "lobby").Id;
                long officeId = World.Rooms.Single(r => r.DefinitionId == "office").Id;
                Session.Advance(305);
                Canvas.VerifyLobbyWalkers(lobbyId);
                Session.Advance(45);
                var workers = Session.PresentationFor(officeId).Occupants;
                if (workers.Count == 0) throw new InvalidOperationException("No arrivals at office.");
                var activity = Session.RoomActivity()[officeId];
                var desks = workers.Select(p => Canvas.PersonScreenPosition(p.Id)).ToArray();
                if (activity.Present != desks.Length || activity.StaffInside != 0 ||
                    desks.Contains(null) || desks.Distinct().Count() != desks.Length ||
                    !Session.SetOpen(officeId, false).Success ||
                    Session.RoomActivity()[officeId].State != "closed" ||
                    !desks.SequenceEqual(workers.Select(p => Canvas.PersonScreenPosition(p.Id))))
                    throw new InvalidOperationException("Pausing and closing an office lost or moved its workers.");
                Session.Advance(10);
                if (Session.PresentationFor(officeId).Inside != 0)
                    throw new InvalidOperationException("Departed workers remained at their desks.");
                Canvas.VerifyLobbyWalkers(lobbyId);
                GD.Print($"LOBBY_OCCUPANTS_PASS {height} floors, {workers.Count} workers walked in and back out on G.");
            }
        }
        finally { Session = previous; }
    }
}
