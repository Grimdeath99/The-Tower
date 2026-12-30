using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public readonly record struct UtilityMapReading(int Zone, string State);

public sealed partial class GameSession
{
    private bool CoveredPlant(int x,int floor,int width)
    {
        var mask=ConstructionWorld.SpanMask(x,x+width);
        return World.Floors.Any(f=>f>floor && (World.FloorMask(f)&mask)!=0)
            || World.SkyStructures.Any(s=>s.Floor>floor && s.X<x+width && s.End>x);
    }
    public RoomInstance? CoveredUtility(int floor,int first,int lastExclusive) =>
        World.Rooms.FirstOrDefault(r=>r.Floor<floor && r.X<lastExclusive && UtilityCatalog.Find(r.DefinitionId)
            is { Roof:true } d && r.X+d.Width>first);

    private int? MachineryBank(UtilityDefinition d,int x,int floor,long? ignore=null) =>
        Transport.Banks.Select(b=>b.Definition).Where(b=>b.MaxFloor==floor &&
            (x==b.X + 1 + (HighCapacityLift.Find(b.TypeId) is { } large
                ? large.Width * (1 + (b.AdditionalShafts?.Length ?? 0)) : 1) || x+d.Width==b.X-1)
            && !_plant.Values.Any(a=>a.RoomId!=ignore && a.Bank==b.Id))
                .OrderBy(b=>b.Id).Select(b=>(int?)b.Id).FirstOrDefault();

    private bool HasCollectionBelow(Branches map,int x,int floor)
    {
        int zone=map.At(floor,x);
        return zone!=0 && World.Rooms.Any(r=>r.Floor<floor &&
            r.DefinitionId is "waste" or "trash-compactor" or "pneumatic-waste-hub" &&
            map.At(r.Floor,r.X)==zone && Enumerable.Range(r.Floor,floor-r.Floor).All(f=>
                World.HasFloor(f,x) && World.SkyAt(x,f)==null && map.At(f,x)==zone));
    }

    private CommandResult ValidatePlant(UtilityDefinition d,int x,int floor,CommandResult check,long? moving=null)
    {
        CommandResult Block(string message) => new(false,message,check.CostMinor);
        if (!HasGroundLobby) return Block(LobbyRequired);
        if (d.Roof && (floor<0 || CoveredPlant(x,floor,d.Width)))
            return Block("Choose an exposed roof with no floors or bridges above.");
        if (d.Id=="high-voltage-substation" && floor>0) return Block("Place the grid connection on G or in a basement.");
        if (d.Id=="pneumatic-waste-hub" && floor>=0) return Block("Choose a basement loading level.");
        if (d.Id=="lift-machinery-room" && (MachineryBank(d,x,floor,moving)==null ||
            Transport.OverlapsInstallation(x,floor,d.Width,1)))
            return Block("Leave one clear bay between the optional workshop and a bank at its top stop. Only one workshop per bank.");
        if (d.Id=="waste-chute-inlet" && !HasCollectionBelow(new Branches(World,_serviceLinks),x,floor))
            return Block("Provide a continuous chute to a collection room below.");
        if (d.Staff>0 && (Entrance is not {} lobby ||
            !Transport.CanReach(0,lobby.X,floor,x,TransportActivity.StaffCommute) ||
            !Transport.CanReach(floor,x,0,lobby.X,TransportActivity.StaffCommute)))
            return Block("Staff need a return route to an open street lobby.");
        if (d.Id is "standby-generator" or "organic-digester" or "chiller-plant" &&
            floor>0 && x!=0 && World.HasFloor(floor,x-1) && World.HasFloor(floor,x+d.Width)
            && !World.Rooms.Any(r=>r.Floor==floor && r.DefinitionId is "hvac" or "ventilation-unit"))
            return Block("Provide an exhaust route at an outside wall or install ventilation on this floor.");
        return check;
    }

    public CommandResult QuoteUtilityMove(long id,int x,int floor)
    {
        if (!_plant.ContainsKey(id) || Room(id) is not {} r || UtilityCatalog.Find(r.DefinitionId) is not {} d)
            return new(false,"Select a utility room.");
        if (RoomCareFor(id)!=null) return new(false,"Finish maintenance before moving this plant.");
        var removal=QuoteDemolition(id);
        if (!removal.Check.Success || removal.NeedsConfirmation) return new(false,removal.Check.Message);
        var build=ValidateRoom(r.DefinitionId,x,floor);
        if (d.Id=="lift-machinery-room" && build.Message.StartsWith("Leave one clear bay"))
            build=ValidatePlant(d,x,floor,World.ValidateRoom(d.Id,x,floor),id);
        if (!build.Success) return build;
        return new(true,"Move equipment and retain its reserves.",build.CostMinor-removal.NetMinor,id);
    }

    public CommandResult MoveUtility(long id,int x,int floor)
    {
        var check=QuoteUtilityMove(id,x,floor);
        if (!check.Success) return check;
        var old=_plant[id]; var op=_operations[id]; var contents=InventoryFor(id);
        var kind=Room(id)!.DefinitionId;
        // The construction ledger records both the removed shell and its
        // replacement. The equipment and its reserves move exactly once.
        var remove=DemolishRoom(id);
        if (!remove.Success) return remove;
        var result=BuildRoom(kind,x,floor);
        if (!result.Success || result.EntityId is not long next) throw new InvalidOperationException(result.Message);
        _plant[next]=old with { RoomId=next, Bank=_plant[next].Bank, Ready=Math.Max(Tick+UtilityFit,old.Ready) };
        _stores[next]=contents;
        SetOp(_operations[next] with { Open=op.Open,Staff=op.Staff,Condition=op.Condition,Cleanliness=op.Cleanliness,Dirty=op.Dirty });
        ResetGrid();
        return check with { EntityId=next };
    }

    // The first shortfall determines the room's warning. Reuse the same channels
    // for the map, the inspector and forecasts without allocating per-room arrays.
    private static readonly Dictionary<string, Func<UtilitySupply, UtilityFlow>[]> UtilityFlows = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Power"] = [c => c.Power],
        ["Water"] = [c => c.Water],
        ["Climate"] = [c => c.Air, c => c.Heating, c => c.Cooling],
        ["Telecom"] = [c => c.Data, c => c.Apps],
        ["Waste"] = [c => c.Waste],
        ["Maintenance"] = [],
        ["All"] = [c => c.Power, c => c.Water, c => c.Air, c => c.Heating, c => c.Cooling, c => c.Data, c => c.Apps, c => c.Waste]
    };

    private static UtilityFlow? PrimaryFlow(UtilitySupply consumer, Func<UtilitySupply, UtilityFlow>[] flows)
    {
        UtilityFlow? first = null;
        foreach (var read in flows)
        {
            var flow = read(consumer);
            if (!flow.Served) return flow;
            if (flow.Demand > 0) first ??= flow;
        }
        return first;
    }

    private static string ConsumerState(UtilityFlow? flow, bool needsCare) =>
        flow is not { Served: false } ? needsCare ? "Constrained" : "Served"
        : flow.Reason.Contains("Disconnected") ? "Disconnected" : "Constrained";

    private string DeviceState(RoomOperation op, UtilityDefinition d, string status) =>
        status.Contains("disconnect",StringComparison.OrdinalIgnoreCase) || status is "Dry inlet" or "No collection room below" ? "Disconnected"
        : !op.Open || op.Condition<30 || FittingUtility(op.RoomId) || status is "Unstaffed" or "Under repair"
          || status.StartsWith("Blocked") ? "Offline"
        : status is "Fuel exhausted" or "No power" or "Power constrained" or "Fibre offline" or "Grid offline" or "Cooling required" || op.Staff<d.Staff ? "Constrained" : "Served";

    // A tower-wide pass needs neither formatted inspector text nor booster trials.
    public Dictionary<long, UtilityMapReading> ReadUtilityMap(string group)
    {
        var readings = new Dictionary<long, UtilityMapReading>(_operations.Count);
        var grid = ReadGrid();
        bool maintenance = group.Equals("Maintenance", StringComparison.OrdinalIgnoreCase);
        var care = maintenance ? _serviceTasks.Values.Where(t => IsUpkeep(t.Kind) && !ServiceTaskIsTerminal(t))
            .Select(t => t.RoomId).ToHashSet() : null;
        bool municipal = !maintenance && !Metered;
        // The operation keys are sorted by room ID, matching the municipal slot order.
        int slots = municipal ? UtilityCapacity : 0;
        long lastServed = municipal && slots < _operations.Count ? _operations.Keys.ElementAt(slots - 1) : long.MaxValue;
        var flows = UtilityFlows.GetValueOrDefault(group, UtilityFlows["All"]);
        foreach (var (zone, result) in grid.Output)
        {
            foreach (var (id, consumer) in result.Consumers)
            {
                string state = municipal ? id <= lastServed ? "Served" : "Constrained"
                    : ConsumerState(PrimaryFlow(consumer, flows), care?.Contains(id) == true);
                readings.Add(id, new(zone, state));
            }
            foreach (var unit in grid.Inputs[zone].Devices)
            {
                var d = UtilityCatalog.Find(unit.Kind)!;
                if (!group.Equals("All", StringComparison.OrdinalIgnoreCase) &&
                    !group.Equals(d.Group, StringComparison.OrdinalIgnoreCase)) continue;
                readings.Add(unit.Id, new(zone, DeviceState(_operations[unit.Id], d, result.Devices[unit.Id].Status)));
            }
        }
        return readings;
    }

    private bool SuppliedByGrid(long id)
    {
        if (Room(id) is not {} room) return false;
        var g=ReadGrid();
        if (!g.Output.TryGetValue(g.Branches.At(room.Floor,room.X),out var r)) return false;
        if (r.Devices.TryGetValue(id,out var device))
            return !FittingUtility(id) && device.Status is not ("No power" or "Closed by manager" or "Under repair"
                or "Unstaffed" or "Grid offline" or "Fibre offline" or "Power constrained") &&
                !device.Status.StartsWith("Blocked") && !device.Status.StartsWith("Disconnected");
        return r.Consumers.TryGetValue(id,out var c) && c.Power.Served && c.Water.Served;
    }
    private static string PrintFlow(UtilityFlow f) => $"{f.Delivered:0.###} / {f.Demand:0.###} {f.Unit}";

    public UtilityInfo? UtilityInfo(long roomId,string group="All")
    {
        if (Room(roomId) is not {} r || !_operations.TryGetValue(roomId,out var op)) return null;
        var grid=ReadGrid();
        int zone=grid.Branches.At(r.Floor,r.X);
        if (!grid.Output.TryGetValue(zone,out var result)) return null;
        var stock=InventoryFor(roomId);
        string reserve=stock.WasteMass>0 ? $"{stock.WasteMass:0.##} kg · {stock.WasteVolume:0.##} volume units" : "";
        var work=RoomCareFor(roomId);
        string detail=work!=null ? $"Job #{work.Id} · {work.Status}" : "No pending work";
        if (_plant.TryGetValue(roomId,out var a) && result.Devices.TryGetValue(roomId,out var device))
        {
            var d=UtilityCatalog.Find(r.DefinitionId)!;
            var status=device.Status;
            string state=DeviceState(op,d,status);
            if (FittingUtility(r.Id)) status=$"Construction · {a.Ready-Tick}s";
            double cap=FullStore(d.Id);
            if (cap>0)
            {
                string unit=d.Id switch {"spare-parts-store"=>"kits","rainwater-collector" or "reserve-water-tank"=>"m³",_=>"kWh"};
                reserve=$"{stock.Stored:0.##} / {cap} {unit}";
            }
            if (a.Delivery!=0) reserve+=a.Delivery<=Tick?" · Waiting for access or funds":$" · Delivery in {(a.Delivery-Tick+59)/60} min";
            if (a.Bank!=null) detail+=$" · Bank {a.Bank}";
            detail+=$" · {d.Noise} noise · {device.Draw:0.##} kW draw";
            return new(roomId,zone,d.Group,state,status,$"{device.Load:0.##} / {device.Capacity:0.##} {device.Unit}",
                reserve,detail,a.Priority,device.Utilization,d.UpkeepMinor+op.Staff*Rules.For(d.Id)!.StaffSalaryMinor,null);
        }
        if (!result.Consumers.TryGetValue(roomId,out var consumer)) return null;
        bool maintenance=group.Equals("Maintenance",StringComparison.OrdinalIgnoreCase);
        if (!maintenance && !Metered)
        {
            bool online=HasUtilities(roomId);
            return new(roomId,zone,group,online?"Served":"Constrained",online?"Municipal service":"Utility capacity exceeded",
                $"{World.Rooms.Count} rooms · {UtilityCapacity} municipal and plant slots","","Build a utility room to activate metered service.",0,0,0,null);
        }
        var shown=PrimaryFlow(consumer,UtilityFlows.GetValueOrDefault(group,UtilityFlows["All"]));
        var issue=shown is { Served:false } ? shown : null;
        if (group.Equals("All",StringComparison.OrdinalIgnoreCase) && issue!=null)
            group=issue==consumer.Power?"Power":issue==consumer.Water?"Water":issue==consumer.Data||issue==consumer.Apps?
                "Telecom":issue==consumer.Waste?"Waste":"Climate";
        string reason=maintenance ? work?.Status.ToString() ?? "Serviceable" : issue?.Reason ?? "Served";
        string condition=ConsumerState(shown,maintenance && work!=null);
        string? suggestion=null;
        if (consumer.Detected && consumer.Leak>0) detail+=$" · Leak {consumer.Leak:0.###} m³/h";
        if (group.Equals("Water",StringComparison.OrdinalIgnoreCase) || issue==consumer.Water)
        {
            detail+=$" · Pressure through {result.Pressure}F";
            if (issue!=null && reason.StartsWith("Pressure") && r.Floor<=result.Pressure+15 &&
                grid.Branches.Supplied.Contains(zone) && World.Rank>=2)
            {
                // A suggestion is shown only when the simulated extra pump can
                // meet this specific consumer's demand on the current bus.
                if (!grid.BoosterTests.TryGetValue(zone,out var test))
                    grid.BoosterTests[zone]=test=TestBooster(grid,zone,result.Pressure);
                if (test?.Consumers[roomId].Water.Served==true)
                    suggestion="pressure-booster";
            }
        }
        string flow = group.ToLowerInvariant() switch
        {
            "climate" => $"Air {PrintFlow(consumer.Air)} · Heat {PrintFlow(consumer.Heating)} · Cool {PrintFlow(consumer.Cooling)}",
            "telecom" => $"Data {PrintFlow(consumer.Data)} · Apps {PrintFlow(consumer.Apps)}",
            "maintenance" => $"Condition {op.Condition}%",
            "power" => PrintFlow(consumer.Power),
            "water" => PrintFlow(consumer.Water),
            "waste" => PrintFlow(consumer.Waste),
            _ => shown == null ? "No demand" : PrintFlow(shown)
        };
        return new(roomId,zone,group,condition,reason,flow,reserve,detail,0,
            shown is {Demand:>0}?shown.Delivered/shown.Demand:0,0,suggestion);
    }

    // All consumers above this inlet share the same projection. Only suggest a
    // pump if there is actually room to install it on this branch.
    private UtilityResult? TestBooster(Meter grid,int zone,int head)
    {
        const string kind="pressure-booster";
        var width=World.Catalog.Get(kind).Width;
        var input=grid.Inputs[zone];
        foreach (var floor in World.Floors.Where(f=>f<=head && f>head-15).OrderDescending())
        {
            var space=World.FloorMask(floor) & ~World.SkyMask(floor);
            foreach (var r in World.Rooms.Where(r=>r.Floor<=floor && r.Floor+World.RoomHeight(r)>floor))
                space &= ~ConstructionWorld.SpanMask(r.X,r.X+World.RoomWidth(r));
            foreach (var (first,end) in ConstructionWorld.Runs(space))
            for (int x=first; x+width<=end; x++)
            {
                if (grid.Branches.At(floor,x)!=zone || !ValidateRoom(kind,x,floor).Success) continue;
                var pump=new UtilityDevice(long.MaxValue,kind,floor,new(),Priority:1);
                return UtilitySolver.Solve(input with { Devices=[..input.Devices,pump] },0);
            }
        }
        return null;
    }

    public UtilityForecast ForecastUtility(string id,int x,int floor)
    {
        if (UtilityCatalog.Find(id) is not {} d) return new("Choose a utility room.",[],[],0);
        var old=ReadGrid();
        int z=old.Branches.At(floor,x);
        if (old.LastForecast is {} cached && cached.Id==d.Id && cached.Zone==z && cached.Floor==floor)
            return cached.Quote;
        var projected=MeasureGrid(0,new RoomInstance(long.MaxValue,d.Id,x,floor));
        var after=projected.Output[z];
        var unit=after.Devices[long.MaxValue];
        var before=old.Output.GetValueOrDefault(z);
        var gain=new List<long>();
        if (before!=null)
            foreach (var (client,service) in after.Consumers)
                if (before.Consumers.TryGetValue(client,out var current) &&
                    UtilityFlows[d.Group].Any(read=>read(service).Delivered>read(current).Delivered+1e-8))
                    gain.Add(client);
        var levels=World.Rooms.Where(r=>gain.Contains(r.Id)).Select(r=>r.Floor).Distinct().Order().ToArray();
        string note=unit.Status;
        if (d.Id=="pressure-booster")
        {
            int head=before?.Pressure??0;
            if (floor>head || unit.Status=="Dry inlet" || unit.Status.Contains("Disconnected")) note=$"Dry inlet on {floor}F. Supply the branch below first.";
            else if (after.Pressure>head)
            {
                levels=levels.Concat(World.Floors.Where(f=>f>head && f<=after.Pressure && projected.Branches.OnFloor(f,z)))
                    .Distinct().Order().ToArray();
                note=$"Pressure {head}F → {after.Pressure}F · {gain.Count} rooms gain water";
            }
            else if (after.Pressure==head && unit.Status=="Standby") note="No added reach. Place near the top of the pressure zone.";
        }
        else note+=$" · {gain.Count} rooms gain service";
        if (after.Shortfall>0) note+=$" · Power shortfall {after.Shortfall:0.#} kW";
        double draw=d.Id=="pressure-booster"?d.Draw:unit.Draw;
        var quote=new UtilityForecast($"{note} · +{draw:0.##} kW",levels,gain.ToArray(),draw);
        old.LastForecast=(d.Id,z,floor,quote);
        return quote;
    }
}
