using System.Numerics;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed record UtilityInfo(long RoomId, int Zone, string Group, string State, string Status, string Flow,
    string Reserve, string Details, int Priority, double Utilization, long DailyMinor, string? Suggestion);
public sealed record UtilityForecast(string Message, int[] Floors, long[] Consumers, double Draw);
public sealed record UtilityAsset(long RoomId, long Ready, int Priority = 1, long Delivery = 0,
    int? Bank = null, int WearCarry = 0, bool Repair = false);
public sealed record UtilitySnapshot(UtilityAsset[] Assets, SortedDictionary<long,UtilityInventory> Inventories,
    bool Grid, bool Wired, bool Apps, long[] Links, long Day, long Charges, double Fraction);

public sealed partial class GameSession
{
    private readonly SortedDictionary<long,UtilityAsset> _plant = new();
    private readonly SortedDictionary<long,UtilityInventory> _stores = new();
    private readonly SortedSet<long> _serviceLinks = new();
    private long _plantDay, _plantCosts;
    private double _powerFraction;
    public bool GridOnline { get; private set; } = true;
    public bool WiredOnline { get; private set; } = true;
    public bool AppsOnline { get; private set; } = true;
    public long UtilityExpenseTodayMinor => _plantDay == Day ? _plantCosts : 0;
    private bool Metered => _plant.Count > 0 || !GridOnline || !WiredOnline || !AppsOnline || _serviceLinks.Any(UtilityLink) || Transport.HasLargeBanks;
    private const int UtilityFit = 60;
    private static double FullStore(string kind) => kind switch
    {
        "standby-generator" => 1080, "spare-parts-store" => 20, "battery-bank" => 120,
        "thermal-storage" => 360, "rainwater-collector" => 12, "reserve-water-tank" => 40, _ => 0
    };
    private static UtilityInventory InitialStore(string kind) =>
        new(kind is "standby-generator" or "spare-parts-store" ? FullStore(kind) : 0);
    public UtilityInventory InventoryFor(long id) => _stores.GetValueOrDefault(id) ?? new();
    public bool FittingUtility(long id) => _plant.TryGetValue(id, out var a) && a.Ready > Tick;
    public bool UtilityLink(long bridgeId) => _serviceLinks.Contains(bridgeId) && World.SkyById(bridgeId) is { IsBridge:true, WorkRemaining:0, PendingRemoval:false };
    public CommandResult SetUtilityLink(long bridgeId, bool connected)
    {
        if (World.SkyById(bridgeId) is not { IsBridge:true, WorkRemaining:0, PendingRemoval:false })
            return new(false,"Select a completed Skybridge.");
        if (connected) _serviceLinks.Add(bridgeId); else _serviceLinks.Remove(bridgeId);
        ResetGrid();
        return new(true, connected ? "Service trunk connected across this span." : "Utility branches separated.");
    }

    // Branches follow paid slabs with a real overlap to the next level. Split
    // wings have separate takeoffs even if they have a common ground podium.
    // Sky decks, atrium space and upper hotel voids are never floor coverage.
    private sealed class Branches
    {
        private readonly Dictionary<int,List<(int First,int End,int Zone)>> _runs = new();
        private readonly Dictionary<int,int> _parent = new();
        public readonly HashSet<int> Supplied = new();
        private int Root(int z) { while (_parent.TryGetValue(z,out int next)) z = next; return z; }
        public bool OnFloor(int floor,int zone) =>
            _runs.TryGetValue(floor,out var runs) && runs.Any(r=>Root(r.Zone)==zone);
        public int At(int f,int x)
        {
            if (_runs.TryGetValue(f,out var runs))
                foreach (var r in runs) if (x >= r.First && x < r.End) return Root(r.Zone);
            return 0;
        }
        public Branches(ConstructionWorld w, SortedSet<long> links)
        {
            // Ground lobby columns carry city services through double and triple
            // height entrances, even when the intermediate slabs do not exist.
            var floors = w.Floors.Union(new[] { 1, 2 }).Order().ToArray();
            BigInteger Usable(int f) => (w.FloorMask(f) | w.LobbyVoidMask(f)) & ~w.SkyVoidMask(f) & ~w.SuiteVoidMask(f);
            // Keep the first parting line through the podium. Each feeder can
            // have its own source, even on a continuous basement service floor.
            var wings = floors.Where(f=>f>0).Select(f=>ConstructionWorld.Runs(w.FloorMask(f)).ToArray())
                .FirstOrDefault(r=>r.Length>1);
            int[] cuts = [0, .. wings?.Skip(1).Select(a=>a.First) ?? [], w.SiteWidth];
            foreach(int f in floors.OrderBy(f=>Math.Abs(f)))
            {
                var runs = _runs[f] = [];
                foreach(var (a,b) in ConstructionWorld.Runs(Usable(f)))
                for(int i=1;i<cuts.Length;i++)
                {
                    int x=Math.Max(cuts[i-1],a), end=Math.Min(cuts[i],b);
                    if (x>=end) continue;
                    int zone=0;
                    if (_runs.TryGetValue(f-Math.Sign(f),out var prior) && f!=0)
                        foreach (var r in prior)
                            if (x<r.End && end>r.First) { zone=r.Zone; break; }
                    if (zone==0) zone=(f+12)*256+x+1;
                    if (f==0) { zone=x+1; Supplied.Add(zone); }
                    runs.Add((x,end,zone));
                }
            }
            foreach(long id in links)
            {
                if (w.SkyById(id) is not { IsBridge:true, WorkRemaining:0, PendingRemoval:false } s) continue;
                int a=At(s.Floor,s.X-1), b=At(s.Floor,s.End);
                if (a==0 || b==0 || a==b) continue;
                if (Supplied.Contains(a) || Supplied.Contains(b)) Supplied.Add(Math.Min(a,b));
                Supplied.Remove(Math.Max(a,b));
                _parent[Math.Max(a,b)] = Math.Min(a,b);
            }
        }
    }

    // The existing critical drive rating is in kW. Reserve one feed per
    // enabled car or escalator pair before admitting the next passenger.
    private static readonly IReadOnlySet<TransportSystem.Drive> NoOutages = new HashSet<TransportSystem.Drive>();
    private IReadOnlySet<TransportSystem.Drive>? _lastOutages;

    private void ApplyTransportPower()
    {
        var outages = Metered ? ReadGrid().UnpoweredDrives : NoOutages;
        if (ReferenceEquals(outages, _lastOutages)) return;
        Transport.ApplyPower(outages);
        _lastOutages = outages;
    }

    private sealed record Meter(Branches Branches, Dictionary<int,UtilityZone> Inputs, Dictionary<int,UtilityResult> Output,
        IReadOnlySet<TransportSystem.Drive> UnpoweredDrives)
    {
        public Dictionary<int,UtilityResult?> BoosterTests { get; } = new();
        public (string Id,int Zone,int Floor,UtilityForecast Quote)? LastForecast { get; set; }
    }
    private Meter? _grid;
    private (int Structure,int Transport,long Minute) _meterVersion;
    private Meter ReadGrid()
    {
        var key=(World.TopologyVersion,Transport.TopologyVersion,Tick/60);
        if (_grid == null || key != _meterVersion) { _grid=MeasureGrid(0); _meterVersion=key; }
        return _grid;
    }
    private void ResetGrid()
    {
        _grid=null;
        InvalidateNetwork();
    }

    private string? Offline(RoomInstance room, UtilityDefinition d, UtilityAsset a, RoomOperation op, Branches map)
    {
        if (a.Ready>Tick) return "Under construction";
        if (!op.Open) return "Closed by manager";
        if (op.Condition<30 || RoomCareFor(room.Id)?.Status==ServiceTaskStatus.InProgress) return "Under repair";
        if (d.Staff>0 && op.Staff==0) return "Unstaffed";
        if (d.Staff>0 && !IsAccessible(room.Id,TransportActivity.StaffCommute)) return "Disconnected staff route";
        if (d.Id=="waste-chute-inlet" && !HasCollectionBelow(map,room.X,room.Floor)) return "Disconnected chute";
        if (d.Roof && CoveredPlant(room.X,room.Floor,d.Width)) return "Blocked by construction above";
        if (d.Id=="lift-machinery-room" && MachineryBank(d,room.X,room.Floor,room.Id)!=a.Bank) return "Disconnected lift bank";
        return null;
    }

    private Meter MeasureGrid(double hours, RoomInstance? preview=null)
    {
        var map=new Branches(World,_serviceLinks);
        var inputs=new Dictionary<int,UtilityZone>();
        var output=new Dictionary<int,UtilityResult>();
        var (sun,rain)=UtilityWeather.Sample(LocationId,SiteId,Tick+ClockOriginSeconds);
        var people=_people.Values.Where(p=>p.Activity is PersonActivity.Visiting or PersonActivity.WaitingForService
            or PersonActivity.BeingServed or PersonActivity.Working).GroupBy(p=>p.RoomId).ToDictionary(g=>g.Key,g=>g.Count());
        var cars=Transport.Cars;
        var rooms=preview==null ? World.Rooms.AsEnumerable() : World.Rooms.Append(preview);
        var wings = rooms.ToLookup(r => map.At(r.Floor, r.X));
        var drives = Transport.Drives().ToLookup(d => map.At(d.Floor, d.X));
        foreach (int zone in wings.Select(w => w.Key).Union(drives.Select(g => g.Key)))
        {
            var wing = wings[zone];
            bool connected=map.Supplied.Contains(zone);
            double share=connected ? 1d/Math.Max(1,map.Supplied.Count) : 0;
            int plants=wing.Count(r=>r.DefinitionId=="utility-room" && OperationFor(r.Id) is {Open:true,Staff:>0,Condition:>=30} && IsAccessible(r.Id));
            double baseUnits=16*share+40*plants;
            var devices=new List<UtilityDevice>();
            // Resolve routes, device availability and physical links on the owner.
            // Demand calculations below only read this tick's completed inputs.
            var consumers=new List<(RoomInstance Room, RoomOperation Operation, int Width, bool Home, bool Dining, int People, UtilityInventory Store)>();
            foreach (var r in wing.OrderBy(r=>r.Id))
            {
                var op=OperationFor(r.Id);
                var def=World.Catalog.Get(r.DefinitionId);
                if (def.Utility is {} d)
                {
                    if (r==preview)
                        devices.Add(new(r.Id,d.Id,r.Floor,InitialStore(d.Id),Priority:1));
                    else if (_plant.TryGetValue(r.Id,out var asset) && op!=null)
                    {
                        var off=Offline(r,d,asset,op,map);
                        double activity=d.Id switch
                        {
                            "maintenance-department"=>Math.Min(1,wing.Count(i=>RoomCareFor(i.Id)!=null)/12d),
                            "lift-machinery-room"=>cars.Any(c=>c.BankId==asset.Bank && c.State==CarState.Traveling)?1:.1,
                            "spare-parts-store"=>asset.Delivery>0?1:0, _=>0
                        };
                        devices.Add(new(r.Id,d.Id,r.Floor,InventoryFor(r.Id),
                            off!=null?0:d.Staff==0?1:Math.Min(1,(double)op.Staff/d.Staff),asset.Priority,off,activity));
                    }
                    continue;
                }
                if (op==null) continue;
                int width=r.LegacyShop || r.LegacyElectronics || r.LegacyVideoGames ? World.RoomWidth(r) : def.Width;
                consumers.Add((r,op,width,def.Operations.Model is "Home" or "Condo" or "Hotel",def.Dining!=null,
                    people.GetValueOrDefault(r.Id),InventoryFor(r.Id)));
            }
            var clients=new UtilityDemand[consumers.Count];
            bool morning=Hour is >=6 and <=10;
            int repairThreshold=Rules.Management.ServiceRepairThreshold;
            var catalog=World.Catalog;
            TowerWorkers.For(consumers.Count, i =>
            {
                var (r,op,width,home,dining,n,store)=consumers[i];
                var def=catalog.Get(r.DefinitionId);
                double peak=home && morning ? 2 : 1;
                double occupied=op.Open ? n+op.Staff : 0;
                double power=op.Open ? (width*.38 + .15*occupied) : 0;
                double water=op.Open ? (home ? .12 : dining ? .18 : .015)*peak+occupied*.012 : 0;
                double cooling=op.Open ? .16*width+.12*occupied : 0;
                double sockets=op.Open ? 1+Math.Min(occupied,def.Operations.Capacity) : 0;
                double leak=op.Condition<repairThreshold && water>0 ? .6 : 0;
                clients[i]=new(r.Id,r.Floor,store,power,water,water*.35,water*.70,
                    occupied,sun>.15 ? cooling:0,sun<=.15 ? cooling:0,sockets,sockets*.006,
                    occupied*.022, dining ? occupied*.08 : 0,leak, r.DefinitionId=="lobby"?2:home?1:0);
            }, minimumBatch: 64);
            var input=new UtilityZone(devices.ToArray(),clients,GridOnline && connected,WiredOnline && connected,
                AppsOnline,sun,rain,Math.Max(500,World.SiteWidth*18*share),Math.Max(10,World.SiteWidth*.5*share),
                Power:baseUnits*4,Water:baseUnits*.55,Pressure:connected?24:-11,
                Air:baseUnits*12,Cooling:baseUnits*5,Heating:baseUnits*5,Fibre:baseUnits*.12,Waste:baseUnits*.65,
                CriticalPower:drives[zone].Sum(d => d.Kilowatts),
                WaterConnected:connected,DataConnected:connected);
            inputs[zone]=input;
        }
        // A linked pair of wings is already one zone. Never split the same water,
        // waste or power budget between two independent solvers.
        var zones=inputs.ToArray();
        var results=new UtilityResult[zones.Length];
        TowerWorkers.For(zones.Length, i => results[i]=UtilitySolver.Solve(zones[i].Value,hours), minimumBatch: 1);
        for (int i=0;i<zones.Length;i++) output.Add(zones[i].Key,results[i]);
        var outages = new HashSet<TransportSystem.Drive>();
        foreach (var group in drives)
        {
            // Reserve in bank and car ID order, then by lower landing.
            double available = output[group.Key].CriticalPowerServed;
            foreach (var drive in group)
            {
                if (available + 1e-8 >= drive.Kilowatts) available -= drive.Kilowatts;
                else outages.Add(drive);
            }
        }
        return new(map, inputs, output, outages);
    }
}
