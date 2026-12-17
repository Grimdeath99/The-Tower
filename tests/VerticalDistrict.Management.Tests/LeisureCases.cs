using System.Text.Json.Nodes;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

public static partial class Program
{
    private static void RegisterLeisure(Action<string,Action> test)
    {
        test("Leisure: one player misses, two start together and pay only once", LeisureBoard);
        test("Leisure: cinema schedule, group release, cleaning, closure and no backdating", LeisureCinema);
        test("Leisure: Cinema construction survives reload and blocks admission for six minutes", CinemaConstruction);
        test("Leisure: 230 paid Cinema seats survive a full showing and leave together", CinemaFullHouse);
        test("Leisure: independent stations, hold cancellation and demolition", LeisureWalk);
        test("Leisure: actual tenants and shop visitors, budgets and replay in a mixed tower", LeisureTower);
        test("Leisure: a midnight finish settles wages and a free ticket only once", LeisureMidnight);
        test("Leisure: one wheel can hold the following group while cabins turn", LeisureRide);
        test("Leisure: fitting out, active noise at a home and insulation", LeisureNeighbor);
        test("Leisure: all 24 venues take paying guests through the live entrance", LeisureCatalogue);
    }

    private static GameSession VenueSite(string id, out long room)
    {
        var g = new GameSession(Catalog, Rules, Locations, sandbox: true);
        Succeed(g.BuildLobby(0,0,8,1));
        for (int i=1;i<Catalog.Get(id).Height;i++) Succeed(g.BuildFloorSpan(i,0,28));
        room = Build(g,id,9,0);
        return g;
    }

    private static void LeisureClock(GameSession g, int hour, int minute = 0)
    {
        int seconds = hour * 3600 + minute * 60 - (int)(g.Tick + g.ClockOriginSeconds);
        g.Advance(seconds);
    }

    private static void LeisureBoard()
    {
        var g = VenueSite("board-game-room",out long id);
        void Fill(int n)
        {
            Succeed(g.SetPrice(id,900));
            Until(g, () => g.LeisureVisits.Count == n, 900, "Guests failed to reserve.");
            Succeed(g.SetPrice(id,999999));
        }
        LeisureClock(g,9,59);
        Fill(1);
        var quote = Restore(g);
        Check(quote.Serialize() == g.Serialize() && quote.LeisureFor(id)!.Reserved == 1, "Hold did not round-trip.");
        LeisureClock(g,10,15);
        Check(g.LeisureVisits.Count == 0 && g.LeisureFor(id) is { RevenueMinor:0, Denied:>0 }, "A single guest paid.");
        LeisureClock(g,10,44);
        Fill(2);
        LeisureClock(g,11,14);
        Check(g.LeisureFor(id) is { Waiting:2, Occupied:0 } && g.Occupancy(id)==0,"Holds counted as sales.");
        var saved = Restore(g);
        g.Advance(60); saved.Advance(60);
        Check(g.LeisureFor(id) is { Occupied:2, RevenueMinor:1800, Admissions:2 } &&
            g.Serialize() == saved.Serialize(),"The two agreed prices or deterministic start changed.");
        var joined = Restore(g);
        joined.Advance(60);
        Check(joined.World.Ledger.Count(e=>e.Category=="Sales.Leisure")==2,"Replayed tickets.");
        foreach (var field in new[]{"slot","receipt","endsAt","personId"})
        {
            var json = JsonNode.Parse(g.Serialize())!;
            var visits=json["leisure"]!["visits"]!;
            visits[1]![field]=field=="endsAt" ? 0 : visits[0]![field]!.DeepClone();
            bool rejected=false;
            try { GameSession.Deserialize(Catalog,Rules,Locations,json.ToJsonString()); }
            catch (Exception ex) when (ex is InvalidDataException or ArgumentException or InvalidOperationException) { rejected=true; }
            Check(rejected,"Accepted corrupt "+field);
        }
        Succeed(g.SetOpen(id,false));
        Check(g.LeisureFor(id) is { Occupied:0, Reserved:0, Cleaning:4, RevenueMinor:1800 },"Closed session.");
        var resumed=Restore(g);
        Succeed(resumed.SetOpen(id,true));
        resumed.Advance(600);
        Check(resumed.LeisureFor(id) is { State:"quiet", Cleaning:0, RevenueMinor:1800 }, "Reset lost or double billed.");
    }

    private static void LeisureCinema()
    {
        var g = VenueSite("multiplex-cinema",out var id);
        Check(g.LeisureFor(id)!.NextStartTick==10*3600+900-g.ClockOriginSeconds,"First screening.");
        LeisureClock(g,9,59);
        Until(g,()=>g.LeisureVisits.Count>=7,935,"No initial audience.");
        int group = g.LeisureVisits.Count;
        Check(group < 230, "The first wave filled the entire Cinema.");
        Succeed(g.SetPrice(id,999999));
        Check(!g.SetLeisureOffset(id,5).Success,"Retimed holds.");
        LeisureClock(g,10,15);
        Check(g.LeisureFor(id) is { } show && show.Occupied == group && show.RevenueMinor == 1600L * group,
            "The original ticket price or size of the first group changed.");
        LeisureClock(g,11,55);
        Check(g.LeisureFor(id) is { Cleaning:230, Occupied:0 } ended && ended.LastExitSize == group &&
            g.People.Count(p => p.Activity==PersonActivity.Leaving)==group,"Audience did not leave together.");
        g=Restore(g);
        LeisureClock(g,12,15);
        Check(g.LeisureFor(id) is { Cleaning:0 } reset && reset.Admissions == group,"Cleaning clock or receipt changed.");
        // Extend both upper floors for a second auditorium directly beside the first.
        for (int level = 1; level < 3; level++) Succeed(g.BuildFloorSpan(level, 25, 41));
        var extra=Build(g,"multiplex-cinema",25,0);
        Check(g.LeisureFor(extra)!.NextStartTick==14*3600+900-g.ClockOriginSeconds,"New cinema joined a live show.");
        Succeed(g.SetLeisureOffset(extra,5));
        Check(Restore(g).LeisureFor(extra)!.ScheduleOffsetMinutes==5,"Lost schedule edit.");
        Succeed(g.SetOpen(extra, false));
        LeisureClock(g,20,16);
        Check(g.LeisureFor(id)!.NextStartTick==22*3600+900-g.ClockOriginSeconds,"Last screening.");
        LeisureClock(g,22,16);
        Check(g.LeisureFor(id)!.NextStartTick==86400+10*3600+900-g.ClockOriginSeconds,"Past last screening.");
    }

    private static void CinemaConstruction()
    {
        var g = new GameSession(Catalog, Rules, Locations, sandbox: true);
        Succeed(g.BuildLobby(0,0,8,1));
        for (int floor=1; floor<=2; floor++) Succeed(g.BuildFloorSpan(floor,0,28));
        LeisureClock(g, 10);
        long id = Build(g, "multiplex-cinema", 9, 0);
        var room = g.World.Rooms.Single(r => r.Id == id);
        Check(g.VenueFittingProgress(room) == 0 && g.LeisureFor(id) is { State: "construction", Occupied: 0 },
            "The Cinema should start with an empty construction site.");
        g.Advance(180);
        g = Restore(g);
        room = g.World.Rooms.Single(r => r.Id == id);
        Check(g.VenueFittingProgress(room) == .5, "The installation did not resume halfway through.");
        g.Advance(179);
        Check(g.FittingVenue(id) && g.LeisureFor(id) is { Reserved: 0, Occupied: 0, RevenueMinor: 0 },
            "The Cinema admitted guests before the installation finished.");
        g.Advance(1);
        Check(!g.FittingVenue(id) && g.VenueFittingProgress(room) == null && g.LeisureFor(id)!.State != "construction",
            "The Cinema did not finish its six-minute installation.");
    }

    private static void CinemaFullHouse()
    {
        var g = VenueSite("multiplex-cinema", out long id);
        // Give the opening show one complete booking window at the normal $16 price.
        Succeed(g.SetLeisureOffset(id, 15));
        LeisureClock(g, 10, 29);
        var presale = g.LeisureFor(id)!;
        Check(presale is { Capacity: 230, Reserved: <= 230, Occupied: 0, RevenueMinor: 0 } &&
            presale.Reserved + presale.Available == 230, "Presale charged or oversold a seat.");
        LeisureClock(g, 10, 30);
        var show = g.LeisureFor(id)!;
        Check(show is { State: "busy", Occupied: 230, Admissions: 230, RevenueMinor: 368000 } &&
            show.OccupiedSlots.SequenceEqual(Enumerable.Range(0, 230)) && show.OccupantIds.Distinct().Count() == 230,
            $"Expected 230 unique paid seats, got {show.Occupied} from {presale.Reserved} holds. {show.Reason}");
        g = Restore(g);
        Succeed(g.SetPrice(id, 999999)); // Prevent a second presale while checking the first show.
        LeisureClock(g, 12, 9);
        Check(g.Occupancy(id) == 230 && g.LeisureFor(id)!.OccupantIds.SequenceEqual(show.OccupantIds),
            "Reload or maintenance interrupted a full movie.");
        LeisureClock(g, 12, 10);
        Check(g.LeisureFor(id) is { LastExitSize: 230, Occupied: 0, Cleaning: 230 } &&
            g.World.Ledger.Count(e => e.EntityId == id && e.Category == "Sales.Leisure") == 230,
            "The full audience did not leave together or the payment count changed.");
    }

    private static void LeisureWalk()
    {
        var g=VenueSite("cardio-club",out var id);
        Until(g,()=>g.LeisureVisits.Count>=1,600,"Missing visitor.");
        Succeed(g.SetStaff(id,0));
        Check(g.LeisureVisits.Count==0 && g.LeisureFor(id) is { RevenueMinor:0, State:"closed" }, "Understaffed entry.");
        Succeed(g.SetStaff(id,1));
        Until(g,()=>g.Occupancy(id)>=2,1200,"Missing independent walkers.");
        Succeed(g.SetPrice(id,999999));
        var first=g.LeisureVisits.First(t=>t.Receipt!=null);
        g.Advance((int)(first.EndsAt!.Value-g.Tick));
        Check(g.LeisureFor(id) is { Occupied:1, Cleaning:1, Available:2 },"Reset affected another treadmill.");
        var reloaded=Restore(g);
        reloaded.Advance(300);
        Check(reloaded.LeisureFor(id)!.Available>=3,"Reset stalled.");
        var before=g.World.CashMinor;
        Succeed(g.DemolishRoom(id,g.QuoteDemolition(id)));
        Check(g.LeisureVisits.Count==0 && g.World.CashMinor==before+67500 && Restore(g).LeisureFor(id)==null,
            "Demolition duplicated refund, visitor or booking.");
    }

    private static void LeisureTower()
    {
        var g=VenueSite("video-arcade",out var id);
        Build(g,"office",14,0); Build(g,"shop",20,0); Build(g,"hotel-room",28,0);
        var people=new HashSet<long>(); bool outing=false, shopping=false;
        for(int i=0;i<320;i++)
        {
            g.Advance(60);
            foreach (var v in g.LeisureVisits)
            {
                if (g.OutingFor(v.PersonId)!=null) outing=true;
                if (g.RetailOrders.Any(o=>o.PersonId==v.PersonId)) shopping=true;
                people.Add(v.PersonId);
            }
            if (i%37==0 || shopping && !outing && i%10==0) g=Restore(g);
        }
        Check(people.Count>4 && outing && shopping,$"Visitor sources: {people.Count}, outing={outing}, shop={shopping}");
        var saved=Restore(g);
        for(int i=0;i<1200;i++) g.Step();
        saved.Advance(1200);
        Check(saved.Serialize()==g.Serialize(),"Speed changed payments or arrivals.");
        Check(g.LifetimeFinances.Breakdown.Any(e=>e.Category=="Sales.Leisure" && e.Kind==FinancialFlowKind.OperatingRevenue),
            "Missing tickets account.");
    }

    private static void LeisureMidnight()
    {
        var g=VenueSite("karaoke-room",out long id);
        Succeed(g.SetOpen(id,false));
        Succeed(g.SetLeisureOffset(id,15));
        Succeed(g.SetPrice(id,0));
        LeisureClock(g,23);
        Succeed(g.SetOpen(id,true));
        LeisureClock(g,23,30);
        Check(g.LeisureFor(id) is { Occupied:3, Admissions:3, RevenueMinor:0 },"Last free karaoke start.");
        g=Restore(g);
        LeisureClock(g,24);
        var report=Restore(g).LeisureFor(id)!;
        Check(report is { LastExitSize:3, Cleaning:3, Occupied:0, RevenueMinor:0, CostsMinor:10700, ProfitMinor:-10700 }
            && g.World.Ledger.Count(e=>e.Category=="Sales.Leisure")==3,"Midnight settlement or group release.");
    }

    private static void LeisureRide()
    {
        var g=VenueSite("indoor-sky-wheel",out long id);
        LeisureClock(g,10,26);
        var ride = g.LeisureFor(id)!;
        Check(ride.Occupied==8 && ride.Reserved>0 && ride.RevenueMinor==20000,"Following group or ride capacity.");
        Check(g.LeisureVisits.Select(t=>t.PersonId).Distinct().Count()==g.LeisureVisits.Count,"Duplicate rider.");
        g=Restore(g);
        LeisureClock(g,10,30);
        Check(g.LeisureFor(id) is { Cleaning:8, Reserved:>0, Occupied:0, LastExitSize:8 },"Wheel cleanout.");
        g=Restore(g);
        LeisureClock(g,10,35);
        Check(g.LeisureFor(id) is { Cleaning:0, Occupied:8, Admissions:16, RevenueMinor:40000 },"Second boarding.");
        Succeed(g.DemolishRoom(id,g.QuoteDemolition(id)));
        Check(Restore(g).LeisureVisits.Count==0 && g.World.Ledger.Count(e=>e.Category=="Sales.Leisure")==16,
            "Guests or charges left behind by a tall ride.");
    }

    private static void LeisureNeighbor()
    {
        var g=VenueSite("rhythm-arcade",out var id);
        long home=Build(g,"studio",14,0);
        g.Advance(10);
        Check(g.LeisureFor(id) is { State:"construction", Available:0 } && g.Occupancy(id)==0,
            "Venue admitted guests during construction.");
        g=Restore(g);
        g.Advance(8);
        Check(!g.FittingVenue(id) && g.LeisureFor(id) is { State:"closed" } &&
            g.DemandFor(home).Neighborhood.Noise==default,"Premature opening or noise.");
        Until(g,()=>g.Occupancy(id)>0,9000,"No rhythm players arrived.");
        var noise=g.DemandFor(home).Neighborhood.Noise;
        Check(noise.RoomId==id && noise.Points>0,"Live music had no effect on a neighbouring tenant.");
        Succeed(g.InstallInsulation(home));
        Check(Restore(g).DemandFor(home).Neighborhood.Noise.Points==(noise.Points+1)/2,"Insulation failed.");
        Succeed(g.SetOpen(id,false));
        Check(g.DemandFor(home).Neighborhood.Noise==default,"Noise continued after closure.");
    }

    private static void LeisureCatalogue()
    {
        foreach (var venue in LeisureCatalog.Venues)
        {
            var g=VenueSite(venue.Id,out var id);
            Until(g,()=>g.Occupancy(id)>0,8*3600,venue.Name+" failed to open.");
            var report = g.LeisureFor(id)!;
            Check(report.Occupied>=venue.MinimumGuests && report.Occupied<=venue.Capacity &&
                report.RevenueMinor==report.Occupied*venue.PriceMinor && report.OccupiedSlots.Distinct().Count()==report.Occupied,
                venue.Name+" seats and ticket count.");
            Check(Restore(g).Serialize()==g.Serialize(),venue.Name+" active replay.");
        }
    }
}
