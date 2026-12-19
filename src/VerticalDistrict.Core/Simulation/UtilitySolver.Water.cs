namespace VerticalDistrict.Core.Simulation;

public static partial class UtilitySolver
{
    private sealed partial class Network
    {
        private void Water()
        {
            var mains = Equipment("water", 24, "m³/h");
            var tanks = Equipment("reserve-water-tank", 8, "m³/h");
            var pumps = Equipment("pressure-booster", 12, "m³/h").OrderBy(p => p.Device.Floor).ToArray();
            var meters = Equipment("leak-detection-station", 12, "branches");
            var recyclers = Equipment("greywater-recycler", 4.5, "m³/h");
            var collectors = Equipment("rainwater-collector", 3, "m³/h");
            if (!zone.WaterConnected)
            {
                foreach (var m in mains.Concat(tanks).Concat(pumps).Concat(meters).Concat(recyclers).Concat(collectors))
                    m.State = "Disconnected branch";
                foreach (var r in rooms) r.WaterIssue = "Disconnected branch";
                return;
            }

            // Build reachable pressure zones from supplied inlets only. A
            // pump cannot supply itself or be used twice by the same path.
            double municipal = zone.Water;
            int baseHead = municipal > Epsilon ? zone.Pressure : int.MinValue;
            foreach (var m in mains)
                if (m.Active) baseHead = Math.Max(baseHead, m.Device.Floor + 24);
            int head = baseHead, designHead = baseHead;
            foreach (var p in pumps)
            {
                if (p.Active && p.Device.Floor <= designHead)
                    designHead = Math.Max(designHead, p.Device.Floor + 15);
                if (p.Device.Floor > head) p.State = "Dry inlet";
                else if (p.Active && free > Epsilon) head = Math.Max(head, p.Device.Floor + 15);
                else p.State = "No power";
            }
            pressure = head == int.MinValue ? 0 : head;
            var path = new List<Plant>();

            // The highest usable pump at each step reaches at least as far
            // as any lower one. Rebuild the chain if a parallel pump or one
            // of several sources hits its flow limit.
            double Draw(int floor, double requested, bool fill = false)
            {
                double supplied = 0;
                while (requested > Epsilon)
                {
                    int from = municipal > Epsilon ? zone.Pressure : int.MinValue;
                    Plant? source = null;
                    foreach (var m in mains)
                        if (m.Free > Epsilon && m.Device.Floor + 24 > from)
                        {
                            from = m.Device.Floor + 24;
                            source = m;
                        }
                    path.Clear();
                    while (from < floor)
                    {
                        Plant? best = null;
                        foreach (var p in pumps)
                        {
                            int inlet = p.Device.Floor;
                            if (inlet > from) break;
                            if (p.Free > Epsilon && inlet + 15 > from && (best == null || inlet > best.Device.Floor))
                                best = p;
                        }
                        if (best == null) break;
                        path.Add(best);
                        from = best.Device.Floor + 15;
                    }
                    if (from < floor) break;
                    double amount = Math.Min(requested, source?.Free ?? municipal);
                    double watts = 0;
                    foreach (var p in path)
                    {
                        amount = Math.Min(amount, p.Free);
                        watts += 5d / 12 * p.Discount;
                    }
                    if (watts > 0 && watts * amount > free)
                    {
                        Shed = true;
                        amount = free / watts;
                    }
                    if (amount <= Epsilon) break;
                    if (source == null) municipal -= amount;
                    else source.Load += amount;
                    foreach (var p in path) Work(p, amount, 5);
                    requested -= amount;
                    supplied += amount;
                }

                // Tanks only supplement their local pressure band. Never
                // refill one tank with another tank's release.
                if (!fill && requested > Epsilon)
                foreach (var tank in tanks)
                {
                    // Closing a municipal valve does not empty a charged
                    // reserve on the same connected riser.
                    int tankHead = Math.Max(baseHead, zone.Pressure);
                    if (tank.Device.Floor > Math.Max(head, tankHead) || tank.State == "Charging" || tank.Stock.Stored <= Epsilon) continue;
                    int ceiling = tank.Device.Floor <= tankHead ? tankHead :
                        pumps.Where(p => p.Active && p.Device.Floor + 15 >= tank.Device.Floor)
                            .Select(p => p.Device.Floor + 15).DefaultIfEmpty(tank.Device.Floor).Min();
                    if (floor > ceiling || (ceiling > tankHead && floor <= ceiling - 15)) continue;
                    double amount = Math.Min(requested, Math.Min(tank.Free, tank.Stock.Stored / dt));
                    if (amount <= Epsilon) continue;
                    tank.Stock = tank.Stock with { Stored = Math.Max(0, tank.Stock.Stored - amount * dt) };
                    tank.State = "Discharging";
                    tank.Load += amount;
                    requested -= amount;
                    supplied += amount;
                    if (requested <= Epsilon) break;
                }
                return supplied;
            }

            double wash = 0;
            foreach (var r in rooms)
            {
                var d = r.Need;
                if (d.Leak > Epsilon)
                {
                    var station = meters.FirstOrDefault(m => m.Free >= 1);
                    if (station != null && Work(station, 1, 2) >= 1 - Epsilon) r.Detected = true;
                    r.Leak = Draw(d.Floor, d.Leak * (r.Detected ? .4 : 1));
                }
                r.Water = Draw(d.Floor, d.Water);
                if (d.Water > Epsilon) wash += Math.Min(d.Water, d.Wash) * (r.Water / d.Water);
            }

            // Only already supplied washing water can generate greywater.
            // Reclaimed flow can never feed a booster or potable storage.
            double recycle = 0, reuseDemand = rooms.Sum(r => r.Need.Reuse);
            foreach (var unit in recyclers)
            {
                double recovered = Work(unit, Math.Min(wash * .75, reuseDemand - recycle), 12);
                recycle += recovered;
                wash = Math.Max(0, wash - recovered / .75);
            }
            double rain = 0;
            foreach (var collector in collectors)
            {
                double demand = Math.Max(0, reuseDemand - recycle - rain);
                double inflow = 3 * Math.Clamp(zone.Rain, 0, 1);
                double fit = Math.Max(0, 12 - collector.Stock.Stored) / dt;
                double available = inflow + collector.Stock.Stored / dt;
                // Direct rain, discharge and capture share the same 3 m³/h
                // pump. Excess runoff spills instead of becoming inventory.
                double rate = Work(collector, Math.Min(demand, available) + Math.Min(fit, Math.Max(0, inflow - demand)), 2);
                double served = Math.Min(rate, demand);
                rain += served;
                collector.Stock = collector.Stock with
                {
                    Stored = Math.Clamp(collector.Stock.Stored + (Math.Min(rate, inflow) - served) * dt, 0, 12)
                };
            }
            double reclaimed = recycle + rain;
            foreach (var r in rooms)
            {
                var d = r.Need;
                double reuse = Math.Min(reclaimed, d.Reuse);
                reclaimed -= reuse;
                r.Water += reuse + Draw(d.Floor, d.Reuse - reuse);
                if (r.Water + Epsilon >= d.Water + d.Reuse) continue;
                if (baseHead == int.MinValue) r.WaterIssue = "Source exhausted";
                else if (d.Floor > designHead) r.WaterIssue = $"Pressure ends on {head}F";
                else if (d.Floor > baseHead && free <= Epsilon) r.WaterIssue = "Booster power shed";
                else if (d.Floor > baseHead && (municipal > Epsilon || mains.Any(m => m.Free > Epsilon)))
                    r.WaterIssue = "Booster flow limit";
            }
            foreach (var p in pumps)
                if (p.Load <= Epsilon && p.State == "Standby" && municipal <= Epsilon && !mains.Any(m => m.Free > Epsilon))
                    p.State = "Dry inlet";
            foreach (var tank in tanks)
            {
                if (!tank.Active || tank.State == "Discharging") continue;
                var fill = Draw(tank.Device.Floor, Math.Min(tank.Free, Math.Max(0, 40 - tank.Stock.Stored) / dt), true);
                if (fill <= Epsilon) continue;
                tank.Stock = tank.Stock with { Stored = Math.Min(40, tank.Stock.Stored + fill * dt) };
                tank.Load = fill;
                tank.State = "Charging";
            }
        }
    }
}
