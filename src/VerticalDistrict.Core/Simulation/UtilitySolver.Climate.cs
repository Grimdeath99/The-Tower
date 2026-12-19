namespace VerticalDistrict.Core.Simulation;

public static partial class UtilitySolver
{
    private sealed partial class Network
    {
        private void ClimateAndData()
        {
            var backbone = Equipment("telecom", 2, "Gbps");
            var cabinets = Equipment("floor-network-cabinet", 80, "endpoints");
            var exchanges = Equipment("fibre-exchange", 10, "Gbps");
            var radios = Equipment("rooftop-radio-relay", 2, "Gbps");
            var servers = Equipment("backup-server-room", 200, "sessions");
            double legacy = zone.Fibre + backbone.Sum(p => p.Free);
            // Old network rooms include a small set of access ports. Cabinets
            // expand local connectivity only, never the WAN contract.
            double ports = zone.DataConnected ? legacy * 80 : 0;
            double local = zone.DataConnected ? legacy : 0;
            var traffic = new Dictionary<Plant, double>();
            var paths = new List<(Customer Room, double Rate, double Sessions)>();
            var radio = radios.Where(m => m.Active).OrderByDescending(m => m.Staff).FirstOrDefault();
            if (!zone.DataConnected)
                foreach (var m in backbone.Concat(cabinets).Concat(exchanges).Concat(radios).Concat(servers))
                    m.State = "Data disconnected";
            else if (!zone.Wired)
                foreach (var m in exchanges) m.State = "Fibre offline";

            foreach (var r in rooms)
            {
                var d = r.Need;
                if (d.Data <= Epsilon && d.Endpoints <= Epsilon) continue;
                if (!zone.DataConnected) { r.DataIssue = "Data disconnected"; continue; }
                double endpoints = Math.Max(1, d.Endpoints);
                double portion = Math.Min(1, Math.Min(ports / endpoints, d.Data > 0 ? local / d.Data : 1));
                ports -= portion * endpoints;
                local = Math.Max(0, local - portion * d.Data);
                foreach (var cabinet in cabinets)
                {
                    if (portion >= 1 - Epsilon) break;
                    if (cabinet.Device.Floor != d.Floor || !cabinet.Active) continue;
                    double used = traffic.GetValueOrDefault(cabinet);
                    double fraction = Math.Min(1 - portion, cabinet.Free / endpoints);
                    if (d.Data > 0) fraction = Math.Min(fraction, Math.Max(0, cabinet.Staff - used) / d.Data);
                    // Both constraints share one power supply, sized for the
                    // more heavily used of the port and switching limits.
                    double peak = Math.Max((cabinet.Load + endpoints * fraction) / 80, used + d.Data * fraction);
                    double extra = Math.Max(0, peak - cabinet.Power);
                    double power = Take(extra);
                    if (power < extra - Epsilon)
                    {
                        fraction *= power / extra;
                        cabinet.State = "Power constrained";
                    }
                    cabinet.Power += power;
                    cabinet.Load += endpoints * fraction;
                    traffic[cabinet] = used + d.Data * fraction;
                    portion += fraction;
                }
                if (portion < 1 - Epsilon)
                    r.DataIssue = cabinets.Any(c => c.Device.Floor == d.Floor) ? "Local port or bandwidth limit" : "No local data path";
                else if (!zone.Wired && radio == null) r.DataIssue = "Fibre offline";
                paths.Add((r, portion * d.Data, portion * d.Endpoints));
            }

            // Uplink and local services share the local path, not each
            // other's capacity. A server never supplies external bandwidth.
            double baseLink = zone.DataConnected && zone.Wired ? Math.Min(zone.FibreLimit, legacy) : 0;
            double wiredUsed = 0;
            foreach (var (r, rate, _) in paths)
            {
                if (!zone.Wired)
                {
                    if (radio != null) r.Data = Work(radio, rate, 4);
                }
                else
                {
                    r.Data = Math.Min(rate, baseLink);
                    baseLink -= r.Data;
                    wiredUsed += r.Data;
                    foreach (var exchange in exchanges)
                    {
                        double request = Math.Min(rate - r.Data, zone.FibreLimit - wiredUsed);
                        if (request <= Epsilon) break;
                        double amount = Work(exchange, request, 5);
                        r.Data += amount;
                        wiredUsed += amount;
                    }
                }
                if (r.Data + Epsilon < rate && free <= Epsilon && (rate > legacy || !zone.Wired))
                    r.DataIssue = "Uplink power shed";
            }
            double starter = Math.Max(0, Math.Min(wiredUsed, legacy) - zone.Fibre);
            foreach (var m in backbone) starter -= Work(m, starter, 0);

            double sessions = !zone.Apps ? Math.Min(servers.Sum(m => m.Free), paths.Sum(r => r.Sessions)) : 0;
            double available = Climate(sessions);
            double backup = 0;
            foreach (var server in servers)
            {
                double service = Work(server, Math.Min(sessions - backup, available * 200 / 18), 18);
                available = Math.Max(0, available - service * 18 / 200);
                backup += service;
                if (!zone.Apps && service <= Epsilon && sessions > backup + Epsilon && available <= Epsilon)
                    server.State = "Cooling required";
            }
            foreach (var (room, _, count) in paths)
            {
                room.Apps = zone.Apps ? count : Math.Min(count, backup);
                if (!zone.Apps) backup -= room.Apps;
            }
        }

        // Two independent HVAC limits. Reserve heat removal for a live local
        // backup before assigning the remainder of cooling to occupants.
        private double Climate(double serverCount)
        {
            var ac = Equipment("hvac", 100, "%");
            var fans = Equipment("ventilation-unit", 180, "people");
            var pumps = Equipment("heat-pump-room", 90, "kW thermal");
            var chillers = Equipment("chiller-plant", 360, "kW cold");
            var stores = Equipment("thermal-storage", 90, "kW cold");
            double air = zone.Air, heat = zone.Heating, cold = zone.Cooling;
            double airNeed = rooms.Sum(r => r.Need.Air);
            double heatNeed = rooms.Sum(r => r.Need.Heating);
            double serverHeat = serverCount * 18 / 200;
            double coldNeed = rooms.Sum(r => r.Need.Cooling) + serverHeat;

            foreach (var m in ac)
            {
                air += Work(m, Math.Min(m.Staff * 50, (airNeed - air) / 3), 12) * 3;
                bool heating = heatNeed - heat > coldNeed - cold;
                double amount = Work(m, Math.Min(m.Staff * 50, (heating ? heatNeed - heat : coldNeed - cold) / 1.2), 12) * 1.2;
                if (heating) heat += amount; else cold += amount;
            }
            foreach (var fan in fans) air += Work(fan, airNeed - air, 4);
            foreach (var pump in pumps)
            {
                bool heating = heatNeed - heat > coldNeed - cold;
                double rate = Work(pump, heating ? heatNeed - heat : coldNeed - cold, 30);
                if (rate > Epsilon) pump.State = heating ? "Heating" : "Cooling";
                if (heating) heat += rate; else cold += rate;
            }
            foreach (var chiller in chillers) cold += Work(chiller, coldNeed - cold, 90);
            foreach (var store in stores)
            {
                double rate = Work(store, Math.Min(coldNeed - cold, store.Stock.Stored / dt), 3);
                if (rate <= Epsilon) continue;
                store.Stock = store.Stock with { Stored = Math.Max(0, store.Stock.Stored - rate * dt) };
                store.State = "Discharging";
                cold += rate;
            }
            double serverService = Math.Min(cold, serverHeat);
            cold -= serverService;
            foreach (var r in rooms)
            {
                r.Air = Math.Min(air, r.Need.Air);
                r.Heating = Math.Min(heat, r.Need.Heating);
                r.Cooling = Math.Min(cold, r.Need.Cooling);
                air -= r.Air;
                heat -= r.Heating;
                cold -= r.Cooling;
            }
            return serverService;
        }

        private void ChargeCold()
        {
            // Optional charging yields to all other loads. Do not spend
            // emergency reserves to turn electricity into stored cold.
            foreach (var store in Equipment("thermal-storage", 90, "kW cold"))
            {
                if (store.State == "Discharging" || !store.Active) continue;
                foreach (var m in Equipment("chiller-plant", 360, "kW cold"))
                {
                    double space = (360 - store.Stock.Stored) / (.9 * dt);
                    double power = .25 * m.Discount + store.Discount / 30;
                    double input = Math.Min(Math.Min(space, (nonFuel - Used) / power), Math.Min(store.Free, m.Free));
                    if (input <= Epsilon) continue;
                    Work(m, input, 90);
                    Work(store, input, 3);
                    store.Stock = store.Stock with { Stored = Math.Min(360, store.Stock.Stored + input * .9 * dt) };
                    store.State = "Charging";
                }
            }
        }
    }
}
