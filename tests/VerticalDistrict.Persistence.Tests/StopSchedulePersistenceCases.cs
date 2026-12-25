using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Geography;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Persistence.Tests;

internal sealed class StopSchedulePersistenceCases(ContentCatalog catalog, SimulationRules rules, LocationCatalog locations)
{
    public (string Name, Action Test)[] Cases() =>
    [
        ("Stop schedules: legacy all-day and timed cars retain independent standby and copied routes", MixedModes),
        ("Stop schedules: eight shared cars restore every period, including unpowered and suspended cars", SharedShaft),
        ("Stop schedules: a Civic Center switch replays empty travel to the lower of two tied landings", Positioning),
        ("Stop schedules: a commuter keeps their office goal during a gap in service", RetainedTrip),
        ("Stop schedules: an edit as doors close preserves accepted office rides through a moving save", AcceptedRides),
        ("Stop schedules: invalid future service, effective stops, standby and motion flags fail atomically", InvalidSchedules)
    ];

    private GameSession Tower(string location = "tokyo")
    {
        var g = new GameSession(catalog, rules, locations, location, sandbox: true);
        Good(g.BuildRoom("lobby", 0, 0));
        for (int f = 1; f <= 10; f++) Good(g.World.BuildFloor(f));
        return g;
    }

    private GameSession Read(string json) => GameSession.Deserialize(catalog, rules, locations, json);
    private GameSession Replay(GameSession g)
    {
        string saved = g.Serialize();
        var copy = Read(saved);
        Check(copy.Serialize() == saved, $"A reload changed the tower at {g.ClockText}.");
        return copy;
    }

    private static CarView Slot(GameSession g, int slot) => g.Transport.Cars.Single(c => c.Slot == slot);
    private static JsonObject FirstCar(string json) => JsonNode.Parse(json)!["transport"]!["banks"]![0]!["car"]!.AsObject();
    private static void Good(CommandResult result) => Check(result.Success, result.Message);
    private static void Check(bool success, string message) { if (!success) throw new InvalidOperationException(message); }

    private void MixedModes()
    {
        foreach (string type in new[] { "local", "service", "express", "deluxe" })
        {
            var g = Tower();
            int[] original = [0, 3, 6, 10];
            Good(g.Transport.InstallBank(new(1, 10, 0, 10, original, ServiceOnly: type == "service", TypeId: type)));
            Good(g.AddManagedCar(1, 1));
            int second = Slot(g, 2).CarId;
            var standby = new StandbySchedule(0, 3, 6, null);
            Good(g.ConfigureCar(1, 1, original, null, standby));
            Good(g.ConfigureCar(1, second, original, 3));
            string old = g.Serialize();
            Check(g.CaptureSnapshot().Transport.SchemaVersion == 4 && !old.Contains("stopSchedule")
                && !old.Contains("plannedStops"), "An old bank gained a timetable or required a newer reader.");
            g = Read(old);
            Check(Slot(g, 1).StopSchedule == null && Slot(g, 1).StandbySchedule == standby
                && Slot(g, 2).StandbyFloor == 3 && Slot(g, 2).RunningStops.SequenceEqual(original),
                "Loading an all-day route changed its stops or standby.");

            var routes = new StopSchedule([0, 6, 10], [0, 3], [0, 3, 10], [0, 10]);
            long cash = g.World.CashMinor;
            Good(g.ConfigureCar(1, second, routes.Morning, 0, null, routes));
            routes.Night[1] = 4;
            Check(g.World.CashMinor == cash && Slot(g, 2).StopSchedule!.Night.SequenceEqual([0, 10]),
                "The route edit charged construction or retained its input array.");
            Good(g.AddManagedCar(1, second));
            g = Replay(g);
            var copy = Slot(g, 3);
            Check(copy.StopSchedule!.Lunch.SequenceEqual([0, 3]) && copy.StandbyFloor == null
                && copy.StandbySchedule == null && copy.ShaftId == Slot(g, 1).ShaftId,
                "The new car did not inherit just the source routes.");
            string before = g.Serialize();
            copy.StopSchedule!.Evening[1] = 7;
            copy.RunningStops[0] = 7;
            copy.Stops[0] = 7;
            Check(g.Serialize() == before, "A public car report changed the simulation.");
            Good(g.ConfigureCar(1, second, [0, 6, 10], null));
            Good(g.ConfigureCar(1, copy.CarId, original, null, allDayStops: true));
            g = Replay(g);
            Check(Slot(g, 2).StopSchedule!.Evening.SequenceEqual([0, 3, 10]) && Slot(g, 3).StopSchedule == null
                && Slot(g, 3).Stops.SequenceEqual(original) && Slot(g, 1).StandbySchedule == standby,
                "Switching one copy to all-day changed another car or cleared an omitted timetable.");
        }
    }

    private void SharedShaft()
    {
        var g = Tower();
        Good(g.BuildLargeBank(HighCapacityLift.Large.Definition(1, 10, 0, 10, 1, [], 8)));
        foreach (var c in g.Transport.Cars)
        {
            var routes = new StopSchedule([0, c.Slot, 10], [0, 10], [0, 9], [0, 2, 10]);
            Good(g.ConfigureCar(1, c.CarId, routes.Morning, 0, null, routes));
        }
        Good(g.SetManagedCarEnabled(1, Slot(g, 8).CarId, false));
        foreach (var (hour, period) in new[] { (11, StandbyPeriod.Lunch), (15, StandbyPeriod.Evening),
            (21, StandbyPeriod.Night), (24, StandbyPeriod.Night), (30, StandbyPeriod.Morning) })
        {
            g.Advance(checked((int)(hour * 3600 - g.ClockOriginSeconds - g.Tick - 1)));
            var copy = Replay(g);
            g.Step();
            copy.Advance(1);
            Check(g.Serialize() == copy.Serialize() && g.Transport.ActiveStandbyPeriod == period
                && g.Transport.Cars.Count == 8 && g.Transport.Cars.Any(c => c.PowerLost) && Slot(g, 8).Suspended,
                $"The shared shaft diverged on entry to {period}.");
            g = Replay(g);
            foreach (var c in g.Transport.Cars)
                Check(c.StopSchedule!.Morning.SequenceEqual([0, c.Slot, 10]) && c.Stops.SequenceEqual(c.StopSchedule.For(period))
                    && c.StandbyFloor == 0, $"Lost the clock, route or fixed standby for slot {c.Slot}.");
        }
    }

    private void Positioning()
    {
        var g = Tower(LocationCatalog.CivicCenterId);
        Good(g.BuildLargeBank(HighCapacityLift.Large.Definition(1, 10, 0, 10, 1, [])));
        var routes = new StopSchedule([0, 5, 10], [2, 8], [2, 7], [0, 10]);
        Good(g.ConfigureCar(1, 1, routes.Morning, null, new(5, null, 7, null), routes));
        g.Advance(11 * 3600 - g.ClockOriginSeconds - 1);
        Check(g.Transport.StandbyTime == "10:59" && Slot(g, 1).Floor == 5, "Wrong tower origin or morning landing.");
        var batch = Replay(g).ForkForSimulation();
        var frozen = g.Serialize();
        var offline = Read(frozen);
        Good(offline.SetUtilitySupply("Grid", false));
        offline.Advance(61);
        offline = Replay(offline);
        Check(Slot(offline, 1) is { PowerLost: true, Floor: 5, Changing: true }
            && Slot(offline, 1).Stops.SequenceEqual([2, 8]), "The outage discarded the schedule or moved the car.");
        Good(offline.SetUtilitySupply("Grid", true));
        offline.Advance(300);
        Check(Slot(Replay(offline), 1) is { PowerLost: false, Changing: false, Floor: 2 },
            "The saved outage failed to resume empty positioning after power returned.");
        int halfSegment = 3 * rules.Transport.DefaultTravelTicksPerFloor / 2;
        batch.Advance(halfSegment);
        Check(g.Serialize() == frozen, "An unpublished batch advanced the paused tower.");
        for (int t = 0; t < halfSegment; t++) g.Step();
        var car = Slot(g, 1);
        Check(g.Serialize() == batch.Serialize() && car is { Changing: true, State: CarState.Traveling,
                TargetFloor: 2, PassengerCount: 0, StandbyFloor: null } && car.Stops.SequenceEqual([2, 8])
                && !g.Transport.CanReach(2, 10, 8, 10), "A positioning trip was public or missed the lower tied landing.");
        var saved = g.Serialize();
        var json = FirstCar(saved);
        Check(json["changing"]!.GetValue<bool>() && json["positioning"]!.GetValue<bool>(), "Missing empty handoff flags.");
        Reject(saved, "positioning without a change", c => c.Remove("changing"));
        var restored = Replay(g);
        restored.Advance(200);
        g.Advance(200);
        Check(g.Serialize() == restored.Serialize() && Slot(g, 1) is { Changing: false, Floor: 2 }
            && Slot(g, 1).RunningStops.SequenceEqual([2, 8]) && g.Transport.CanReach(2, 10, 8, 10),
            "The restored car failed to activate lunch service at the new landing.");
    }

    private void RetainedTrip()
    {
        var g = Tower();
        Good(g.BuildLargeBank(HighCapacityLift.ExpressLarge.Definition(1, 10, 0, 10, 1, [5])));
        Good(g.BuildRoom("utility-room", 6, 0));
        Good(g.BuildRoom("office", 22, 10));
        JourneyView? commuter = null;
        for (int t = 0; t < 7200 && commuter == null; t++)
        {
            g.Step();
            commuter = g.Transport.Journeys.FirstOrDefault(j => !j.Service && j.DestinationFloor == 10 &&
                j.Floor == 0 && j.State is JourneyState.Walking or JourneyState.Waiting);
        }
        Check(commuter != null, "No office commuter approached the elevator.");
        var plan = new StopSchedule([0, 5], [0, 10], [0, 10], [0, 5]);
        Good(g.ConfigureCar(1, 1, plan.Morning, null, null, plan));
        g.Advance(160);
        long id = commuter!.PersonId;
        Check(g.Transport.JourneyFor(id) is { State: JourneyState.Unreachable, DestinationFloor: 10 },
            "The office goal was lost before service returned.");
        g = Replay(g);
        Good(g.ConfigureCar(1, 1, plan.Lunch, null, null, plan with { Morning = plan.Lunch }));
        for (int t = 0; t < 30 && g.Transport.JourneyFor(id)?.State != JourneyState.Riding; t++) g.Step();
        Check(g.Transport.JourneyFor(id) is { DestinationFloor: 10, State: JourneyState.Riding },
            "The original passenger did not resume the saved journey.");
    }

    private void AcceptedRides()
    {
        var g = Tower();
        Good(g.BuildLargeBank(HighCapacityLift.ExpressLarge.Definition(1, 10, 0, 10, 1, [5])));
        Good(g.BuildRoom("utility-room", 6, 0));
        var office = g.BuildRoom("office", 22, 10);
        Good(office);
        for (int t = 0; t < 7200 && Slot(g, 1) is not { State: CarState.Closing, PassengerCount: > 0 }; t++) g.Step();
        var boarded = Slot(g, 1);
        Check(boarded is { State: CarState.Closing, PassengerCount: > 0 }, "Office riders never boarded.");
        var routes = new StopSchedule([0, 5], [0, 5, 10], [5, 10], [0, 10]);
        Good(g.ConfigureCar(1, 1, routes.Morning, null, null, routes));
        var edited = Slot(g, 1);
        Check(edited.Changing && edited.RunningStops.SequenceEqual([0, 5, 10]) && edited.Stops.SequenceEqual([0, 5])
            && edited.RemainingTicks == boarded.RemainingTicks && edited.PassengerIds.SequenceEqual(boarded.PassengerIds),
            "Editing a departing car changed a passenger's accepted ride or the door timer.");
        var copy = Replay(g);
        int halfway = boarded.RemainingTicks + 5 * rules.Transport.DefaultTravelTicksPerFloor;
        g.Advance(halfway);
        copy.Advance(halfway);
        var moving = Slot(g, 1);
        Check(g.Serialize() == copy.Serialize() && moving is { Changing: true, State: CarState.Traveling,
                TargetFloor: 10, DrawFloor: 5, PassengerCount: > 0 },
            "The old route was not retained while carrying passengers.");
        copy = Replay(g);
        long rider = boarded.PassengerIds[0];
        int remaining = moving.RemainingTicks + rules.Transport.DefaultDoorTicks + 1; // Open and unload.
        g.Advance(remaining);
        copy.Advance(remaining);
        Check(g.Serialize() == copy.Serialize(), "Reload changed a ride in progress.");
        Check(Slot(g, 1) is { Floor: 10, PassengerCount: 0 } && g.Transport.JourneyFor(rider)?.Floor == 10,
            $"A rider missed the promised landing. Car {Slot(g, 1)}, rider {g.Transport.JourneyFor(rider)}.");
        copy.Advance(240);
        g.Advance(240);
        Check(g.Serialize() == copy.Serialize(), "Reload diverged after dropping the final passenger.");
        Check(!Slot(g, 1).Changing && Slot(g, 1).RunningStops.SequenceEqual([0, 5]),
            $"The handoff failed after the ride. Car {Slot(g, 1)}.");
    }

    private void InvalidSchedules()
    {
        var g = new GameSession(catalog, rules, locations, sandbox: true);
        Good(g.BuildLobby(0, 8, 18, 3));
        for (int f = 3; f <= 10; f++) Good(g.BuildFloorSpan(f, 8, 18));
        Good(g.BuildLargeBank(HighCapacityLift.ExpressLarge.Definition(1, 10, 0, 10, 1, [5])));
        var routes = new StopSchedule([0, 5, 10], [0, 10], [5, 10], [0, 5]);
        Good(g.ConfigureCar(1, 1, routes.Morning, null, new(0, 10, 5, null), routes));
        var saved = g.Serialize();
        Check(g.CaptureSnapshot().Transport.SchemaVersion == 5, "Timed routes need a versioned transport save.");
        Reject(saved, "timed service in the legacy format", c => c.Root["transport"]!["schemaVersion"] = 4);
        var invalidRoute = new StopSchedule(routes.Morning, routes.Lunch, routes.Evening, [1, 10]);
        Check(!g.Transport.PreviewCarConfiguration(1, 1, routes.Morning, null, null, invalidRoute).Success
            && !g.ConfigureCar(1, 1, routes.Morning, null, null, invalidRoute).Success
            && !g.ConfigureCar(1, 1, routes.Morning, 10, null, routes).Success && g.Serialize() == saved,
            "An inaccessible future landing or inconsistent fixed standby altered the tower.");
        foreach (var key in new[] { "morning", "lunch", "evening", "night" })
            Reject(saved, "missing " + key, c => c["stopSchedule"]!.AsObject().Remove(key));
        Reject(saved, "extra period", c => c["stopSchedule"]!["dawn"] = new JsonArray(0, 10));
        Reject(saved, "null schedule", c => c["stopSchedule"] = null);
        foreach (var invalid in new[] { "null", "true", "[0]", "[0,0]", "[0,10,4]", "[1,10]", "[0,11]", "[0,\"10\"]" })
            Reject(saved, "night " + invalid, c => c["stopSchedule"]!["night"] = JsonNode.Parse(invalid));
        var adjacent = FirstCar(saved);
        adjacent["stopSchedule"]!["night"] = new JsonArray(0, 4, 5, 10);
        Check(Slot(Read(adjacent.Root.ToJsonString()), 1).StopSchedule!.Night.SequenceEqual([0, 4, 5, 10]),
            "Adjacent supported express stops must round-trip.");
        Reject(saved, "unserved future standby", c => c["standbySchedule"]!["lunch"] = 5);
        Reject(saved, "fixed standby unavailable at night", c => { c.Remove("standbySchedule"); c["standbyFloor"] = 10; });
        Reject(saved, "missing planned stops", c => c.Remove("plannedStops"));
        Reject(saved, "wrong planned stops", c => c["plannedStops"] = new JsonArray(0, 10));
        Reject(saved, "wrong running stops", c => c["stops"] = new JsonArray(0, 10));
        Reject(saved, "idle positioning", c => c["positioning"] = true);
        Check(g.Serialize() == saved && Read(saved).Serialize() == saved, "A corrupt candidate changed a valid tower.");
    }

    private void Reject(string saved, string issue, Action<JsonObject> change)
    {
        var car = FirstCar(saved);
        change(car);
        try { Read(car.Root.ToJsonString()); }
        catch (SaveValidationException) { return; }
        throw new InvalidOperationException($"Accepted invalid stop schedule: {issue}.");
    }
}
