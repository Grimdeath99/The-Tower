using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

internal static class RoomDisplacementCases
{
    internal static void Register(List<(string Name, Action Test)> cases, ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
    {
        GameSession Restore(GameSession game) => GameSession.Deserialize(catalog, game.Rules, locations, game.Serialize());

        // Branch from a live commute so each demolition starts with genuine movement and assignments.
        GameSession RemoveAt(GameSession source, Func<JourneyView, bool> matches, string stage)
        {
            var office = source.World.Rooms.First(r => r.DefinitionId == "office").Id;
            Until(source, () => source.People.Any(p => p.RoomId == office && matches(source.Transport.JourneyFor(p.Id)!)), stage);
            var game = Restore(source);
            var lobby = game.World.Rooms.Single(r => r.DefinitionId == "lobby" && r.Floor == 0);
            var before = game.Serialize();
            var quote = game.QuoteDemolition(office);
            Check(quote.Check.Success && quote.NeedsConfirmation, quote.Detail);
            Check(!game.DemolishRoom(office).Success && before == game.Serialize(), "Preview or unconfirmed removal mutated the commute.");
            Must(game.DemolishRoom(office, quote));
            Check(game.Tick == source.Tick && game.People.Count == source.People.Count && game.ReservedCapacity(lobby.Id) == 0,
                "Demolition advanced the clock, lost an actor or reserved lobby capacity.");
            foreach (var original in source.People.Where(p => p.RoomId == office))
            {
                var person = game.People.Single(p => p.Id == original.Id);
                var old = source.Transport.JourneyFor(person.Id)!;
                var next = game.Transport.JourneyFor(person.Id)!;
                Check(person.DisplacedFromRoomId == office && person.RoomId == lobby.Id && person.Role == original.Role
                    && next.DestinationFloor == lobby.Floor && next.DestinationX == lobby.X, "Worker retained a dead assignment.");
                Check(Math.Abs(next.X - old.X) < 1e-10 && next.DrawFloor == old.DrawFloor, $"Worker moved instantly during {stage}.");
                if (old.State == JourneyState.Riding)
                    Check(next.State == JourneyState.Riding && next.BankId == old.BankId && next.CarId == old.CarId
                        && next.NextStopFloor == old.NextStopFloor, "Diversion broke the occupied car leg.");
                if (old.RemainingRoute?.FirstOrDefault()?.Kind == RouteKind.Stair)
                    Check(next.RemainingRoute?.FirstOrDefault() == old.RemainingRoute[0], "Diversion interrupted an occupied stair.");
            }
            return game;
        }

        void CheckExit(GameSession game)
        {
            var resumed = Restore(game);
            Check(game.Serialize() == resumed.Serialize(), "Saving changed a displaced worker's journey.");
            game.Advance(300); resumed.Advance(300);
            Check(game.Serialize() == resumed.Serialize() && !game.People.Any(p => p.IsDisplaced),
                "Workers failed to exit consistently after saving.");
        }

        cases.Add(("Demolition: commuters replan at both banks and the transfer landing", () =>
        {
            var source = TransferScenario.Create(catalog, rules, locations);
            CheckExit(RemoveAt(source, j => j.State == JourneyState.Riding && j.BankId == TransferScenario.LowerBankId, "lower ride"));
            CheckExit(RemoveAt(source, j => j.State == JourneyState.Walking && j.Floor == TransferScenario.TransferFloor, "transfer walk"));
            CheckExit(RemoveAt(source, j => j.State == JourneyState.Waiting && j.BankId == TransferScenario.UpperBankId, "transfer queue"));
            CheckExit(RemoveAt(source, j => j.State == JourneyState.Riding && j.BankId == TransferScenario.UpperBankId, "upper ride"));
        }));

        cases.Add(("Demolition: walkers turn mid-bay and stair users finish their current flight", () =>
        {
            var profile = JsonSerializer.SerializeToNode(rules, SimulationRules.JsonOptions)!;
            profile["transport"]!["walkTicksPerBay"] = 4;
            var source = new GameSession(catalog, SimulationRules.Load(profile.ToJsonString(), catalog), locations);
            Must(source.BuildRoom("lobby", 3, 0));
            Must(source.World.BuildFloor(1)); Must(source.World.BuildFloor(2));
            Must(source.Transport.BuildStair(0, 20)); Must(source.Transport.BuildStair(1, 20));
            Must(source.BuildRoom("office", 1, 2));
            CheckExit(RemoveAt(source, j => j.X % 1 != 0, "walk to stairs"));
            CheckExit(RemoveAt(source, j => j.DrawFloor % 1 != 0, "mid-flight"));
            CheckExit(RemoveAt(source, j => j.Floor == 2 && j.X % 1 != 0, "walk to office"));
        }));

        cases.Add(("Demolition: stranded evacuees persist and retry after lift service resumes", () =>
        {
            var source = OfficeCommuteScenario.Create(catalog, rules, locations, officeCount: 1, elevatorCapacity: 3);
            var game = RemoveAt(source, j => j.State == JourneyState.Riding && j.DrawFloor % 1 != 0, "moving car");
            var passenger = game.Transport.Cars.Single().PassengerIds.First();
            int landing = game.Transport.Cars.Single().TargetFloor;
            Must(game.Transport.SetBankOutOfService(OfficeCommuteScenario.BankId, true));
            Until(game, () => game.People.Any(p => p.Id == passenger && p.Activity == PersonActivity.Stranded), "stranded at upper stop");
            Check(landing == 1 && game.Transport.JourneyFor(passenger)!.Floor == landing,
                "The moving car should finish its current segment and release the stranded passenger on floor 1.");
            game = Restore(game);
            var edited = game.CaptureSnapshot();
            edited = edited with { People = edited.People.Select(p => p.Id == passenger ? p with { DisplacedFromRoomId = long.MaxValue } : p).ToArray() };
            try
            {
                GameSession.Deserialize(catalog, rules, locations, JsonSerializer.Serialize(edited, SimulationRules.JsonOptions));
                throw new InvalidOperationException("Accepted displacement without a historical demolition.");
            }
            catch (SaveValidationException) { }
            Must(game.Transport.SetBankOutOfService(OfficeCommuteScenario.BankId, false));
            CheckExit(game);
        }));
    }

    private static void Until(GameSession game, Func<bool> reached, string stage)
    {
        for (int tick = 0; tick < 900 && !reached(); tick++) game.Step();
        Check(reached(), $"Commute did not reach {stage}.");
    }

    private static void Must(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
