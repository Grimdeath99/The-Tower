using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

public static partial class Program
{
    private static void RegisterServiceExpansion(Action<string, Action> test)
    {
        test("Services: eight shared dispatch slots, simultaneous skills and coordinator", HubCapacity);
        test("Services: bank deposit conservation and stable transfers", BranchBalances);
        test("Services: high-rise route interruption and hospital return", HighRiseVisit);
        test("Services: locker allocation across saves and carrier backlog", ParcelInventory);
        test("Services: hotel linen gates resale and repair does not clean", ServiceMaterials);
        test("Services: shared Medical Center, one fee at 10:30", DualClinic);
        test("Services: two active, three waiting, one refusal and exact FIFO replay", FirstAidLine);
        test("Services: post office cutoff, overnight lockers, interruptions and payroll", LateServices);
        test("Services: active demolition, partial staff, dispatch priority and finite line", ServicesDemolition);
        test("Services: three skills and material stocks, cancellation, restore and reallocation", TowerOrders);
        test("Services: real guardian handoff, forced pickup and school schedule", GuardianSchedule);
        test("Services: real demand, multiple locations, two days at different step sizes", ServiceDistrict);
    }

    private static GameSession ServiceSite(string type, out long id, int hour = 10, int minute = 0)
    {
        var g = VenueSite(type, out id);
        Succeed(g.PauseService(id, true));
        long travel = g.Transport.PublicTripSeconds(0,0,0,9)!.Value;
        g.Advance((int)(hour * 3600 + minute * 60 - g.ClockOriginSeconds - travel));
        Succeed(g.PauseService(id, false));
        return g;
    }

    private static void HubCapacity()
    {
        var g=VenueSite("tower-service-center",out var hub);
        Check(g.PresentationFor(hub).SpriteState == RoomVisualState.Construction &&
            Restore(g).PresentationFor(hub).SpriteState == RoomVisualState.Construction,
            "The dispatch center lost its installation animation.");
        var targets=Enumerable.Range(0,10).Select(i=>Build(g,"public-restroom",16+i*4,0)).ToArray();
        g.Advance(20);
        var save=g.CaptureSnapshot();
        var staged=save with { Operations=save.Operations.Select(op=>op.RoomId==targets[0] ? op with { Condition=50 }
            : op.RoomId==targets[1] ? op with { Cleanliness=50 } : op).ToArray() };
        g=GameSession.Deserialize(Catalog,Rules,Locations,JsonSerializer.Serialize(staged,SimulationRules.JsonOptions));
        foreach (long id in targets.Skip(2)) Succeed(g.RequestServiceJob(id,ServiceTaskKind.Assistance));
        Check(g.ServiceFor(hub) is { Staff:9, Active:8, Waiting:2, Available:0 } &&
            g.ServiceTasks.Where(t=>t.WorkerPersonId.HasValue).Select(t=>t.WorkerPersonId).Distinct().Count()==8 &&
            !g.SetStaff(hub,8).Success,"Coordinator assigned to a job or double assignment");
        g.Advance(120);
        var copy=Restore(g);
        Check(copy.OperationFor(targets[0])!.Condition==50 && copy.OperationFor(targets[1])!.Cleanliness==50,
            "Premature repair");
        g.Advance(4200); copy.Advance(4200);
        Check(g.Serialize()==copy.Serialize() && g.ServiceFor(hub) is { Completed:10, Active:0, RevenueMinor:0 } &&
            g.OperationFor(targets[0])!.Condition>95 && g.OperationFor(targets[1])!.Cleanliness>95 &&
            targets.Skip(2).All(id=>g.StockFor(id)?.Assistance==1),"Incomplete dispatch");
    }

    private static void BranchBalances()
    {
        var g=VenueSite("bank-branch",out var bank);
        Build(g,"office",16,0);
        Until(g,()=>g.ServiceVisits.Any(t=>t.StartedAt.HasValue && g.OutingFor(t.PersonId)!=null),5*3600,
            "No worker used bank");
        var t=g.ServiceVisits.First(v=>v.StartedAt.HasValue && g.OutingFor(v.PersonId)!=null);
        long id=t.PersonId, before=g.WalletBalance(id)!.Value;
        g.Advance((int)(t.EndsAt!.Value-g.Tick));
        Check(g.BankSavings(id)>0 && g.WalletBalance(id)+g.BankSavings(id)==before-700 &&
            g.ServiceFor(bank)!.RevenueMinor==700*g.ServiceFor(bank)!.Completed &&
            Restore(g).BankSavings(id)==g.BankSavings(id),"Deposit counted as income or funds lost");
    }

    private static void HighRiseVisit()
    {
        var g=new GameSession(Catalog,Rules,Locations,sandbox:true);
        Succeed(g.BuildLobby(0,0,8,1));
        for(int i=1;i<=20;i++) Succeed(g.BuildFloorSpan(i,0,32));
        Succeed(g.Transport.InstallBank(new(1,2,0,20,Enumerable.Range(0,21).ToArray()),Rules.ElevatorCostMinor));
        long id=Build(g,"family-clinic",8,20);
        g.Advance(20);
        Check(g.ServiceArrival("family-clinic"),"Missing public lift trip");
        Until(g,()=>g.ServiceFor(id)!.Active==1,500,"No arrival at floor 20");
        Succeed(g.Transport.SetBankOutOfService(1,true));
        g.Advance(120);
        Check(g.ServiceFor(id) is { Active:0, NoRoute:>0, RevenueMinor:0 },"Stranded patient charged");
        g=Restore(g);
        Succeed(g.Transport.SetBankOutOfService(1,false));
        Succeed(g.PauseService(id,true));
        g.Advance(600);
        Check(g.Population==0 && g.ServiceFor(id)!.RevenueMinor==0,"Visitor lost after reconnection");
    }

    private static void ParcelInventory()
    {
        var g=ServiceSite("parcel-lockers",out var id);
        for(int i=0;i<5;i++) Check(g.ServiceArrival("parcel-lockers"),"Parcel request");
        Check(!g.ServiceArrival("parcel-lockers") && g.ServiceFor(id)!.Stock==3, "Locker capacity ignored");
        Succeed(g.PauseService(id,true));
        LeisureClock(g,10);
        Check(g.ServiceVisits.Count(t=>t.Locker!=null)==3 && g.ServiceVisits.Count(t=>t.Locker==null)==2 &&
            g.ServiceFor(id) is { Active:3, Waiting:2 }, "No carrier buffer");
        var save=g.CaptureSnapshot();
        var visits=save.Facilities!.Visits;
        visits[1]=visits[1] with { Locker=visits[0].Locker };
        try
        {
            GameSession.Deserialize(Catalog,Rules,Locations,JsonSerializer.Serialize(save,SimulationRules.JsonOptions));
            throw new InvalidOperationException("Duplicated parcel accepted");
        }
        catch(VerticalDistrict.Core.Persistence.SaveValidationException) { }
        g=Restore(g);
        g.Advance(300);
        Check(g.ServiceFor(id) is { Active:2, Waiting:0, RevenueMinor:300, Stock:2 } &&
            g.ServiceVisits.Select(t=>t.Locker).Distinct().Count()==2,"Stock not released");
        g=Restore(g);
        g.Advance(300);
        Check(Restore(g).ServiceFor(id) is { Active:0, RevenueMinor:500, Stock:0 },"Replayed collection");
    }

    private static void ServiceMaterials()
    {
        var g=VenueSite("maintenance-shop",out var shop);
        long office=Build(g,"office",16,0);
        long hotel=Build(g,"hotel-room",23,0);
        long laundry=Build(g,"central-laundry",30,0);
        g.Advance(20);
        var save=g.CaptureSnapshot();
        var staged=save with { Operations=save.Operations.Select(op=>op.RoomId==office
            ? op with { Condition=50, Cleanliness=60 } : op).ToArray() };
        g=GameSession.Deserialize(Catalog,Rules,Locations,JsonSerializer.Serialize(staged,SimulationRules.JsonOptions));
        Succeed(g.RequestServiceJob(hotel,ServiceTaskKind.Linen));
        Check(g.HotelStateFor(hotel)==HotelReadiness.Dirty && g.ServiceFor(shop)!.Active==1 &&
            g.ServiceFor(laundry)!.Active==1, "Missing linen or maintenance dispatch");
        g.Advance(2000);
        Check(g.OperationFor(office) is { Condition: >95, Cleanliness: <=60 } &&
            g.StockFor(hotel) is { DirtyLinen:1, CleanLinen:0 }, "Wrong task modified stock or cleanliness");
        g=Restore(g);
        g.Advance(900);
        Check(g.HotelStateFor(hotel)!=HotelReadiness.Dirty && g.StockFor(hotel) is { DirtyLinen:0, CleanLinen:1 },
            "Clean linen did not return");
    }

    private static void DualClinic()
    {
        var g = ServiceSite("medical-center",out var id);
        Check(g.ServiceArrival("family-clinic") && g.ServiceArrival("first-aid-room"),"Two appointment types");
        Succeed(g.PauseService(id,true));
        LeisureClock(g,10);
        Check(g.ServiceFor(id) is { Active: 2, RevenueMinor: 0 }, "Did not arrive at ten");
        Succeed(g.SetPrice(id,4200));
        g.Advance(900);
        Check(g.ServiceFor(id)!.RevenueMinor==0,"Early payment");
        g=Restore(g);
        g.Advance(900);
        Check(g.ServiceFor(id) is { Completed: 2, RevenueMinor: 1600, Active: 0 } &&
            g.World.Ledger.Count(e=>e.Category=="Sales.Services")==1,"Duplicate or repriced medical visit");
        Check(Restore(g).Serialize()==g.Serialize(),"Receipts did not reconcile");
    }

    private static void FirstAidLine()
    {
        var g=ServiceSite("first-aid-room",out var id);
        for(int i=0;i<5;i++) Check(g.ServiceArrival("first-aid-room"),"Place lost");
        Check(!g.ServiceArrival("first-aid-room"),"Unlimited waiting line");
        Succeed(g.PauseService(id,true));
        LeisureClock(g,10);
        var people=g.ServiceVisits.Select(t=>t.PersonId).ToArray();
        var view=g.PresentationFor(id);
        Check(view.Occupants.Count==2 && view.WaitingOutside.Count==3 &&
            view.WaitingOutside.Select(p=>p.Id).SequenceEqual(people.Skip(2)),"Double drawing or wrong queue");
        g.Advance(6*60);
        var replay=Restore(g);
        g.Advance(6*60);
        for(int i=0;i<6;i++) replay.Advance(60);
        Check(g.Serialize()==replay.Serialize(),"Queue changed on reload");
        Check(g.ServiceFor(id) is { Active: 2, Waiting: 1, Full: 1, Completed: 2, RevenueMinor: 0 } report &&
            report.OccupantIds.SequenceEqual(people.Skip(2).Take(2)), "Non-FIFO, lost visitor or revenue on free room");
        Check(!g.SetPrice(id,77).Success,"First aid must stay free");
    }

    private static void LateServices()
    {
        var g=ServiceSite("post-office",out long post,18,50);
        Check(g.ServiceArrival("post-office"),"Last appointment refused");
        LeisureClock(g,18,51);
        Check(!g.ServiceArrival("post-office"),"Late arrival admitted");
        LeisureClock(g,19);
        Check(g.ServiceFor(post) is { Completed: 1, RevenueMinor: 400, Stock: 1 },"Last mail not accepted");
        g=ServiceSite("parcel-lockers",out var locker,23,58);
        Check(g.ServiceArrival("parcel-lockers"),"Late self-service denied");
        Succeed(g.PauseService(locker,true));
        LeisureClock(g,23,59);
        Check(g.ServiceFor(locker) is { Staff: 0, Stock: 1, RevenueMinor: 0 },"Missing parcel");
        g=Restore(g);
        g.Advance(240);
        Check(g.ServiceFor(locker) is { Completed: 1, Stock: 0, RevenueMinor: 100, CostsMinor: 3600 },"Overnight stock or charges");
        Succeed(g.PauseService(locker,false));
        Check(g.ServiceArrival("parcel-lockers"),"Second parcel");
        g.Advance(80);
        Succeed(g.SetOpen(locker,false));
        g.Advance(300);
        Check(Restore(g).ServiceFor(locker) is { Stock: 0, RevenueMinor: 100 },"Charged interrupted service");
    }

    private static void ServicesDemolition()
    {
        var g=ServiceSite("family-clinic",out var id);
        Succeed(g.SetStaff(id,1));
        Check(g.ServiceFor(id) is { Available: 2 } && g.ServiceArrival("family-clinic"),"Partial staffing");
        LeisureClock(g,10);
        var quote=g.QuoteDemolition(id);
        Check(quote.NeedsConfirmation,"Unconfirmed occupied removal");
        Succeed(g.DemolishRoom(id,quote));
        g=Restore(g);
        g.Advance(2000);
        Check(!g.ServiceVisits.Any() && !g.World.Ledger.Any(e=>e.Category=="Sales.Services"),"Stale appointment");
        long security=Build(g,"security-room",9,0);
        for(int i=0;i<6;i++)
        {
            long target=Build(g,"public-restroom",15+i*4,0);
            Succeed(g.RequestServiceJob(target,ServiceTaskKind.Assistance));
        }
        Check(g.ServiceFor(security) is { Waiting: 4, Active: 1, Full: 1 },"Worker queue not bounded");
        g=Restore(g);
        Until(g,()=>g.ServiceTasks.Any(t=>t.Id>1 && t.WorkerPersonId!=null),1800,"No second worker");
        Check(g.ServiceTasks.Single(t=>t.Id==2).WorkerPersonId.HasValue,"Older job overtaken");
    }

    private static void TowerOrders()
    {
        var g=VenueSite("tower-service-center",out var hub);
        long laundry=Build(g,"central-laundry",16,0), bins=Build(g,"recycling-center",21,0);
        long target=Build(g,"office",26,0);
        g.Advance(30);
        Succeed(g.RequestServiceJob(target,ServiceTaskKind.Assistance));
        Succeed(g.RequestServiceJob(target,ServiceTaskKind.Linen));
        Succeed(g.RequestServiceJob(target,ServiceTaskKind.Recycling));
        Check(!g.RequestServiceJob(target,ServiceTaskKind.Linen).Success,"Duplicated batch");
        Check(g.ServiceFor(hub)!.Active==1 && g.ServiceFor(laundry)!.Active==1 && g.ServiceFor(bins)!.Active==1,
            "Incorrect skills");
        long job = g.ServiceTasks.Single(t=>t.Kind==ServiceTaskKind.Linen).Id;
        g.Advance(100);
        Succeed(g.SetOpen(laundry,false));
        g.Advance(120);
        Check(g.StockFor(target) is { DirtyLinen:1, CleanLinen:0 } && g.ServiceTasks.Single(t=>t.Id==job).Status==ServiceTaskStatus.Blocked,
            "Premature stock or identity lost");
        Succeed(g.SetOpen(laundry,true));
        g=Restore(g);
        g.Advance(3000);
        Check(g.StockFor(target) is { CleanLinen:1, DirtyLinen:0, Assistance:1, SortedLoads:0, RecycledLoads:1 } &&
            g.ServiceTasks.Single(t=>t.Id==job).Status==ServiceTaskStatus.Completed &&
            !g.World.Ledger.Any(e=>e.Category=="Sales.Services"),"Missing, duplicate or paid internal order");
    }

    private static void GuardianSchedule()
    {
        var g=VenueSite("daycare",out long care);
        Build(g,"office",16,0);
        Build(g,"office",23,0);
        Until(g,()=>g.DaycareSlots(care).Length>0,2100,"No guardian handoff");
        Check(g.PresentationFor(care).SpriteState is RoomVisualState.SomePeople or RoomVisualState.Busy,
            "Daycare should animate occupied places after drop-off.");
        Succeed(g.PauseService(care,true));
        g.Advance(60);
        var early=Restore(g);
        Succeed(early.SetOpen(care,false));
        early.Advance(300);
        Check(early.ServiceVisits.Count==0 && early.ServiceFor(care)!.RevenueMinor==0 && early.Notices.Any(n=>n.Text.Contains("pickup")),
            "Missing forced pickup");
        g.Advance(9000);
        Check(g.ServiceFor(care) is { Completed: >0, Stock: >0, Active:0 } && Restore(g).Serialize()==g.Serialize(),$"Lost scheduled pickup {g.ServiceFor(care)}");
    }

    private static void ServiceDistrict()
    {
        var g=VenueSite("language-school",out var school);
        Succeed(g.BuildFloorSpan(1,0,50));
        long a=Build(g,"medical-center",14,0), b=Build(g,"medical-center",20,0);
        Build(g,"service-room",26,0);
        Build(g,"office",30,0);
        Build(g,"family-clinic",37,0);
        Build(g,"information-desk",42,0);
        Build(g,"bank-branch",45,0);
        Succeed(g.SetPrice(b,1200));
        Until(g,()=>g.ServiceVisits.Any(t=>t.RoomId==school && t.StartedAt.HasValue),18000,"No lessons");
        Check(g.ServiceVisits.Where(t=>t.RoomId==school && t.StartedAt.HasValue)
            .All(t=>(t.StartedAt+g.ClockOriginSeconds)%1800==0),"Off-grid class");
        var other=Restore(g);
        g.Advance(172800);
        for(int i=0;i<2880;i++) other.Advance(60);
        Check(g.Serialize()==other.Serialize() && Restore(g).Serialize()==g.Serialize(),"Two-day divergence");
        foreach(long id in new[]{school,a,b})
        {
            var report=g.ServiceFor(id)!;
            Check(report.RevenueMinor==g.World.Ledger.Where(e=>e.EntityId==id && e.Category=="Sales.Services").Sum(e=>e.AmountMinor) &&
                report.ProfitMinor==report.RevenueMinor-report.CostsMinor,"Ledger mismatch");
        }
    }
}
