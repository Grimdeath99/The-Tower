namespace VerticalDistrict.Core.Simulation;

// Remainders belong to the physical room even when a wing is isolated.
// Stored uses the device's native unit (kWh, cubic metres or spare kits).
// Waste fractions are masses in kg. Only their storage volume changes.
public sealed record UtilityInventory(double Stored = 0, double Residual = 0, double Compact = 0,
    double Organic = 0, double PendingEnergy = 0)
{
    [System.Text.Json.Serialization.JsonIgnore] public double WasteVolume => Residual + Compact / 3 + Organic;
    [System.Text.Json.Serialization.JsonIgnore] public double WasteMass => Residual + Compact + Organic;
}

public sealed record UtilityDevice(long Id, string Kind, int Floor, UtilityInventory Inventory,
    double Availability = 1, int Priority = 0, string? Offline = null, double Activity = 0);

// Power and thermal rates in kW, water in m³/h, data in Gbps and waste in kg/h.
// Wash is the recoverable part of potable use. Reuse is separate demand that
// may accept reclaimed water before falling back to potable supply.
public sealed record UtilityDemand(long Id, int Floor, UtilityInventory Inventory,
    double Power = 0, double Water = 0, double Reuse = 0, double Wash = 0, double Air = 0,
    double Cooling = 0, double Heating = 0, double Endpoints = 0, double Data = 0, double Waste = 0,
    double Organic = 0, double Leak = 0, int Priority = 0);

public sealed record UtilityZone(UtilityDevice[] Devices, UtilityDemand[] Consumers,
    bool Grid = true, bool Wired = true, bool Apps = true, double Daylight = 1, double Rain = 0,
    double GridLimit = 2000, double FibreLimit = 40, double Power = 0, double Water = 0, int Pressure = 24,
    double Air = 0, double Cooling = 0, double Heating = 0, double Fibre = 0, double Waste = 0,
    double CriticalPower = 0, bool WaterConnected = true, bool DataConnected = true);

public sealed record UtilityReading(double Load, double Capacity, double Draw, double Utilization, string Status, string Unit);

public sealed record UtilityFlow(double Demand, double Delivered, string Reason, string Unit)
{
    public bool Served => Delivered + 1e-8 >= Demand;
}

public sealed record UtilitySupply(UtilityFlow Power, UtilityFlow Water, UtilityFlow Air, UtilityFlow Cooling,
    UtilityFlow Heating, UtilityFlow Data, UtilityFlow Waste, UtilityFlow Apps, double Leak, bool Detected);

public sealed record UtilityResult(IReadOnlyDictionary<long, UtilityInventory> Inventories,
    IReadOnlyDictionary<long, UtilityReading> Devices, IReadOnlyDictionary<long, UtilitySupply> Consumers,
    double Imported, double Draw, double Shortfall, int Pressure, double Saved, double Hauled)
{
    public double CriticalPowerServed { get; init; }
}

public static partial class UtilitySolver
{
    private const double Epsilon = 1e-8;

    // A zero-duration caller gets a one-minute forecast without any commit,
    // including the same rate and storage constraints as a live dispatch.
    public static UtilityResult Solve(UtilityZone zone, double hours)
    {
        if (!double.IsFinite(hours) || hours < 0) throw new ArgumentOutOfRangeException(nameof(hours));
        double interval = hours == 0 ? 1d / 60 : hours;
        HashSet<long>? monitored = null;
        if (zone.Devices.Any(d => d.Kind == "building-control-room" && d.Availability > 0))
        {
            // Idle devices cannot use a control slot ahead of a running
            // machine. Probe real loads without charging for a controller.
            var baseline = new Network(zone, interval);
            baseline.Operate(false);
            monitored = baseline.ActiveLoads();
        }
        var network = new Network(zone, interval);
        network.Operate(false, monitored);
        double shortfall = 0;
        if (network.Shed)
        {
            // Derive the lost demand from the same operations with the bus
            // unconstrained. Do not book any of this second pass's transfers.
            var target = new Network(zone, interval);
            target.Operate(true, monitored);
            shortfall = Math.Max(0, target.Used - network.Used);
        }
        return network.Finish(hours, shortfall);
    }

    private sealed class Plant(UtilityDevice d)
    {
        public UtilityDevice Device { get; } = d;
        public UtilityInventory Stock = d.Inventory;
        public readonly double Staff = string.IsNullOrEmpty(d.Offline) ? Math.Clamp(d.Availability, 0, 1) : 0;
        public double Load, Power, Capacity;
        public string Unit = "";
        public string State = "Standby";
        public double Discount = 1;
        public bool Active => Staff > Epsilon;
        public double Free => Math.Max(0, Capacity * Staff - Load);

        public UtilityReading Report()
        {
            string status = !Active ? string.IsNullOrEmpty(Device.Offline) ? "Unstaffed" : Device.Offline :
                State == "Standby" && Load > Epsilon ? "Operating" : State;
            return new(Load, Capacity, Power, Capacity > 0 ? Math.Clamp(Load / Capacity, 0, 1) : 0, status, Unit);
        }
    }

    private sealed class Customer(UtilityDemand need)
    {
        public UtilityDemand Need { get; } = need;
        public UtilityInventory Stock = need.Inventory;
        public double Power, Water, Air, Cooling, Heating, Data, Waste, Apps;
        public double Leak;
        public bool Detected;
        public string WaterIssue = "Source exhausted";
        public string DataIssue = "Uplink saturated";
        public string WasteIssue = "Collection full";

        public UtilitySupply Report()
        {
            static UtilityFlow Flow(double needed, double served, string issue, string unit) =>
                new(needed, Math.Min(needed, served), served + Epsilon >= needed ? "Served" : issue, unit);
            return new(Flow(Need.Power, Power, "Power shed", "kW"),
                Flow(Need.Water + Need.Reuse, Water, WaterIssue, "m³/h"),
                Flow(Need.Air, Air, "Fresh air shortfall", "people"),
                Flow(Need.Cooling, Cooling, "Cooling shortfall", "kW"),
                Flow(Need.Heating, Heating, "Heating shortfall", "kW"),
                Flow(Need.Data, Data, DataIssue, "Gbps"),
                Flow(Need.Waste + Need.Organic, Waste, WasteIssue, "kg/h"),
                Flow(Need.Endpoints, Apps, "Local applications unavailable", "sessions"), Leak, Detected);
        }
    }

    private sealed partial class Network
    {
        private readonly UtilityZone zone;
        private readonly double dt;
        private readonly Plant[] plants;
        private readonly Customer[] rooms;
        private readonly Dictionary<string, Plant[]> groups;
        private int pressure;
        private double free, saved, hauled, criticalPower;
        public double Used { get; private set; }
        public bool Shed { get; private set; }

        public Network(UtilityZone zone, double dt)
        {
            this.zone = zone;
            this.dt = dt;
            plants = zone.Devices.OrderByDescending(d => d.Priority).ThenBy(d => d.Id).Select(d => new Plant(d)).ToArray();
            groups = plants.GroupBy(p => p.Device.Kind).ToDictionary(g => g.Key, g => g.ToArray());
            rooms = zone.Consumers.OrderByDescending(r => r.Priority).ThenBy(r => r.Id).Select(r => new Customer(r)).ToArray();
        }

        // Register capacity even on idle plant, so a failed unit stays legible.
        private Plant[] Equipment(string kind, double capacity, string unit)
        {
            if (!groups.TryGetValue(kind, out var group)) return [];
            foreach (var m in group) { m.Capacity = capacity; m.Unit = unit; }
            return group;
        }

        private double Take(double kw)
        {
            if (kw <= 0) return 0;
            double served = Math.Min(kw, free);
            if (kw - served > Epsilon) Shed = true;
            free -= served;
            Used += served;
            return served;
        }

        private double Work(Plant m, double requested, double peak)
        {
            double work = Math.Clamp(requested, 0, m.Free);
            if (work <= 0) return 0;
            if (peak > 0)
            {
                double cost = peak * m.Discount / m.Capacity;
                double power = Take(work * cost);
                if (power < work * cost - Epsilon) m.State = power + m.Power <= Epsilon ? "No power" : "Power constrained";
                work = Math.Min(work, power / cost);
                m.Power += power;
                saved += power / m.Discount - power;
            }
            m.Load += work;
            return work;
        }

        public HashSet<long> ActiveLoads() => plants.Where(p => p.Power > Epsilon).Select(p => p.Device.Id).ToHashSet();

        public void Operate(bool trial, HashSet<long>? monitored = null)
        {
            free = trial ? double.PositiveInfinity : PowerCapacity();
            criticalPower = Take(zone.CriticalPower);
            if (monitored != null) Controls(monitored);
            Water();
            foreach (var p in Equipment("lift-machinery-room", 1, "bank"))
                Work(p, p.Device.Activity, 3);
            foreach (var r in rooms) r.Power = Take(r.Need.Power);
            ClimateAndData();
            Waste();
            foreach (var p in Equipment("spare-parts-store", 20, "kits"))
                Work(p, p.Device.Activity * 20, 1);
            foreach (var p in Equipment("maintenance-department", 12, "devices"))
                Work(p, p.Device.Activity * 12, 0);
            if (!trial) ChargeCold();
        }

        public UtilityResult Finish(double hours, double shortfall)
        {
            double imports = DispatchPower();
            var inventory = new Dictionary<long, UtilityInventory>();
            foreach (var p in plants) inventory.Add(p.Device.Id, hours == 0 ? p.Device.Inventory : p.Stock);
            foreach (var r in rooms) inventory.Add(r.Need.Id, hours == 0 ? r.Need.Inventory : r.Stock);
            return new(inventory, plants.ToDictionary(p => p.Device.Id, p => p.Report()),
                rooms.ToDictionary(r => r.Need.Id, r => r.Report()), imports * hours,
                Used, shortfall, pressure, saved, hours == 0 ? 0 : hauled)
                { CriticalPowerServed = criticalPower };
        }
    }
}
