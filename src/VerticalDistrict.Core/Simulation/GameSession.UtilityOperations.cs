using VerticalDistrict.Core.Transport;
using VerticalDistrict.Core.Persistence;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    private void AddUtility(RoomInstance r,UtilityDefinition d)
    {
        _plant[r.Id]=new(r.Id,Tick+UtilityFit,Bank:d.Id=="lift-machinery-room"?MachineryBank(d,r.X,r.Floor,r.Id):null);
        _stores[r.Id]=InitialStore(d.Id);
        ResetGrid();
    }

    private void ForgetUtility(long id)
    {
        _plant.Remove(id);
        _stores.Remove(id);
        ResetGrid();
    }

    private UtilitySnapshot? CaptureUtilities()
    {
        var links=_serviceLinks.Where(id=>World.SkyById(id) is { IsBridge:true }).ToArray();
        if (_plant.Count==0 && GridOnline && WiredOnline && AppsOnline && links.Length==0 &&
            _stores.Count==0 && _plantCosts==0 && _powerFraction==0) return null;
        return new(_plant.Values.ToArray(),new(_stores),GridOnline,WiredOnline,AppsOnline,links,
            _plantDay,_plantCosts,_powerFraction);
    }

    private void RestoreUtilities(UtilitySnapshot? data)
    {
        Transport.MachineryWearByBank=AdjustLiftWear;
        if (data!=null)
        {
            if (data.Assets==null || data.Inventories==null || data.Links==null || data.Charges<0 ||
                data.Fraction is <0 or >=1 || data.Day<0 || data.Day>Day)
                throw new SaveValidationException("Invalid plant inventory or meter.");
            GridOnline=data.Grid;
            WiredOnline=data.Wired;
            AppsOnline=data.Apps;
            _plantDay=data.Day;
            _plantCosts=data.Charges;
            _powerFraction=data.Fraction;
            var assignedBanks=new HashSet<int>();
            foreach (var a in data.Assets)
            {
                if (a==null || Room(a.RoomId) is not {} room || UtilityCatalog.Find(room.DefinitionId) is not {} d ||
                    !_plant.TryAdd(a.RoomId,a) || a.Priority is <0 or >2 || a.Ready<0 || a.Ready>Tick+UtilityFit ||
                    a.WearCarry is <0 or >3 || a.Delivery<0 || a.Delivery>Tick+1800 ||
                    a.Delivery!=0 && d.Id is not ("spare-parts-store" or "standby-generator") ||
                    !data.Inventories.ContainsKey(a.RoomId) || (d.Id=="lift-machinery-room" ? a.Bank is not int bank || bank<1 || !assignedBanks.Add(bank)
                        : a.Bank.HasValue || a.WearCarry!=0))
                    throw new SaveValidationException("Invalid utility installation.");
            }
            foreach (var (id,v) in data.Inventories)
            {
                if (Room(id) is not {} r || v==null || v.Stored<0 || v.Stored>FullStore(r.DefinitionId)+1e-8 ||
                    v.Compact<0 || v.Residual<0 || v.Organic<0 || v.PendingEnergy<0 ||
                    v.PendingEnergy>24d/60+1e-8 || v.PendingEnergy>0 && r.DefinitionId!="organic-digester" ||
                    v.WasteMass>0 && _plant.ContainsKey(id) &&
                        r.DefinitionId is not ("waste" or "trash-compactor" or "pneumatic-waste-hub" or "organic-digester") ||
                    r.DefinitionId=="spare-parts-store" && v.Stored!=Math.Floor(v.Stored))
                    throw new SaveValidationException("Invalid utility reserves.");
                _stores.Add(id,v);
            }
            foreach (long id in data.Links)
                if (World.SkyById(id) is not { IsBridge:true } || !_serviceLinks.Add(id))
                    throw new SaveValidationException("Unknown service crossing.");
        }
        if (World.Rooms.Count(r=>UtilityCatalog.IsRoom(r.DefinitionId))!=_plant.Count)
            throw new SaveValidationException("Missing utility room inventory.");
    }

    public CommandResult SetUtilitySupply(string system,bool online)
    {
        switch (system)
        {
            case "Grid": GridOnline=online; break;
            case "Fibre": WiredOnline=online; break;
            case "Servers": AppsOnline=online; break;
            default: return new(false,"Unknown utility supply.");
        }
        ResetGrid();
        return new(true,system+(online?" restored.":" isolated. Backup equipment will take over where available."));
    }
    public CommandResult SetUtilityPriority(long id,int priority)
    {
        if (!_plant.TryGetValue(id,out var a) || priority is <0 or >2) return new(false,"Choose a plant and a valid priority.");
        _plant[id]=a with { Priority=priority };
        ResetGrid();
        return new(true,"Dispatch priority updated.");
    }
    public CommandResult RequestUtilityDelivery(long id)
    {
        if (!_plant.TryGetValue(id,out var a) || Room(id) is not {} r ||
            r.DefinitionId is not ("standby-generator" or "spare-parts-store")) return new(false,"Select a generator or spare parts store.");
        if (a.Delivery!=0) return new(false,"Already awaiting delivery.");
        if (InventoryFor(id).Stored>=FullStore(r.DefinitionId)-1e-8) return new(false,"Already full.");
        _plant[id]=a with { Delivery=Tick+1800 };
        return new(true,"Delivery ordered. Allow 30 minutes and a staff route from G.");
    }
    private void ReceiveDelivery(UtilityAsset a)
    {
        if (Room(a.RoomId) is not {} r || !IsAccessible(a.RoomId,TransportActivity.StaffCommute)) return;
        var store=InventoryFor(a.RoomId);
        double cap=FullStore(r.DefinitionId);
        long price=(long)Math.Round((cap-store.Stored)*(r.DefinitionId=="standby-generator"?65:1200));
        if (price>0 && (World.CashMinor<price || !Post(r.Id,-price,"Operations.UtilitySupply","Utility delivery · "+r.DefinitionId))) return;
        _stores[r.Id]=store with { Stored=cap };
        _plant[r.Id]=a with { Delivery=0 };
        _plantCosts+=price;
    }

    public CommandResult RequestUtilityRepair(long id)
    {
        if (!_plant.TryGetValue(id,out var a) || FittingUtility(id)) return new(false,"Select a completed utility room.");
        if (RoomCareFor(id)!=null || a.Repair) return new(false,"Service is already queued.");
        _plant[id]=a with { Repair=true };
        AssignServiceWork(id);
        ResetGrid();
        return new(true,RoomCareFor(id)?.Reason ?? "Inspection queued.");
    }
    private bool UtilityRepairRequested(long id) => _plant.TryGetValue(id,out var a) && a.Repair;
    private void CompleteUtilityRepair(long id)
    {
        if (_plant.TryGetValue(id,out var a)) _plant[id]=a with { Repair=false };
        ResetGrid();
    }
    private bool TryUseUtilityKit(ServiceTask task)
    {
        if (_plant.Count==0 || Room(task.RoomId) is not {} target) return false;
        var grid=ReadGrid();
        int zone=grid.Branches.At(target.Floor,target.X);
        foreach (var r in World.Rooms.Where(r=>r.DefinitionId=="spare-parts-store" && r.Id!=task.RoomId))
        {
            var v=InventoryFor(r.Id);
            if (v.Stored<1 || grid.Branches.At(r.Floor,r.X)!=zone ||
                !UtilityAvailable(grid,r) || !Transport.CanReach(r.Floor,r.X,target.Floor,target.X,TransportActivity.MaintenanceDuty)) continue;
            _stores[r.Id]=v with {Stored=v.Stored-1};
            return true;
        }
        return false;
    }
    private bool UtilityAvailable(Meter g,RoomInstance r)
    {
        int z=g.Branches.At(r.Floor,r.X);
        return g.Inputs[z].Devices.Any(d=>d.Id==r.Id && d.Availability>0)
            && !g.Output[z].Devices[r.Id].Status.Contains("power",StringComparison.OrdinalIgnoreCase);
    }
    private int AdjustLiftWear(int bankId,int wear)
    {
        foreach (var a in _plant.Values)
        {
            if (a.Bank!=bankId || Room(a.RoomId) is not {} r || !UtilityAvailable(ReadGrid(),r)) continue;
            int units=a.WearCarry+wear;
            _plant[r.Id]=a with { WearCarry=units%4 };
            return wear-units/4;
        }
        return wear;
    }

    // One inventory/finance commit per operating interval. Reads, inspection
    // and previews use a separate zero-time solution and never post money.
    private void AdvanceUtilities()
    {
        if (!Metered) return;
        if (_plantDay!=Day) { _plantDay=Day; _plantCosts=0; }
        foreach(var a in _plant.Values.Where(a=>a.Delivery>0 && a.Delivery<=Tick).ToArray()) ReceiveDelivery(a);
        var g=MeasureGrid(1d/60);
        foreach (var (z,result) in g.Output)
        {
            foreach (var (id,v) in result.Inventories)
            {
                if (v.WasteMass==0 && v.PendingEnergy==0 && !_plant.ContainsKey(id)) _stores.Remove(id);
                else _stores[id]=v;
            }
            _powerFraction+=result.Imported*16;
            foreach(var (id,supply) in result.Consumers)
                if (supply.Detected && supply.Leak>0 && RoomCareFor(id)==null)
                {
                    NewTask(id,ServiceTaskKind.Maintenance);
                    Notice($"Leak located at room #{id} in branch {z}. Repair requested.","Warning");
                }
        }
        var meter=World.Rooms.FirstOrDefault(r=>r.DefinitionId=="lobby") ?? World.Rooms.FirstOrDefault();
        long amount=(long)_powerFraction;
        if (meter!=null && amount>0 && Post(meter.Id,-amount,"Operations.Electricity","Metered electrical imports"))
            _plantCosts+=amount;
        _powerFraction-=amount;
        // The next inspection must see the remaining reserves, exactly as on reload.
        ResetGrid();
    }
}
