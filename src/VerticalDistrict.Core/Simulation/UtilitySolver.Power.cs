namespace VerticalDistrict.Core.Simulation;

public static partial class UtilitySolver
{
    private sealed partial class Network
    {
        private const double StationEfficiency = 1 - 3d / 500;
        private double regularGrid, extraGrid, sun, biogas, nonFuel;

        private double PowerCapacity()
        {
            var feeders = Equipment("power", 250, "kW");
            var substations = Equipment("high-voltage-substation", 500, "kW");
            if (zone.Grid)
            {
                regularGrid = Math.Min(zone.GridLimit, zone.Power + feeders.Sum(p => p.Free));
                extraGrid = Math.Min(zone.GridLimit - regularGrid, substations.Sum(p => p.Free));
            }
            else
            {
                foreach (var m in feeders.Concat(substations)) m.State = "Grid offline";
            }
            sun = Math.Clamp(zone.Daylight, 0, 1);
            // Only gas generated on the previous interval can enter this bus.
            // Neither this tick's output nor future deliveries count as supply.
            foreach (var m in Equipment("organic-digester", 80, "kg/h"))
            {
                biogas += m.Stock.PendingEnergy / dt;
                m.Stock = m.Stock with { PendingEnergy = 0 };
            }
            nonFuel = regularGrid + extraGrid * StationEfficiency + biogas
                + Equipment("rooftop-solar-array", 90, "kW").Sum(m => m.Free * sun);
            return nonFuel
                + Equipment("battery-bank", 40, "kW").Sum(m => Math.Min(m.Free, m.Stock.Stored / dt))
                + Equipment("standby-generator", 180, "kW").Sum(m => Math.Min(m.Free, m.Stock.Stored / dt));
        }

        private double DispatchPower()
        {
            var solar = Equipment("rooftop-solar-array", 90, "kW");
            var batteries = Equipment("battery-bank", 40, "kW");
            var generators = Equipment("standby-generator", 180, "kW");
            double excess = Math.Max(0, nonFuel - Used);
            double demand = Used;
            // Do not turn stored power or generator fuel into circulating charge.
            foreach (var m in batteries)
            {
                double charge = Math.Min(excess, Math.Min(m.Free, Math.Max(0, 120 - m.Stock.Stored) / (.9 * dt)));
                if (charge <= Epsilon) continue;
                m.Stock = m.Stock with { Stored = Math.Min(120, m.Stock.Stored + charge * dt * .9) };
                m.State = "Charging";
                m.Load = charge;
                excess -= charge;
                demand += charge;
            }

            demand = Math.Max(0, demand - biogas);
            foreach (var m in solar)
            {
                m.Load = Math.Min(demand, m.Free * sun);
                demand -= m.Load;
                if (sun <= Epsilon) m.State = "No daylight";
            }
            double imported = Math.Min(regularGrid, demand);
            demand -= imported;
            double feeder = Math.Max(0, imported - zone.Power);
            foreach (var m in Equipment("power", 250, "kW"))
            {
                m.Load = Math.Min(feeder, m.Free);
                feeder -= m.Load;
            }
            double boost = Math.Min(extraGrid, demand / StationEfficiency);
            demand = Math.Max(0, demand - boost * StationEfficiency);
            imported += boost;
            foreach (var m in Equipment("high-voltage-substation", 500, "kW"))
            {
                m.Load = Math.Min(boost, m.Free);
                m.Power = m.Load * (1 - StationEfficiency);
                Used += m.Power;
                boost -= m.Load;
            }
            foreach (var m in batteries.Concat(generators))
            {
                if (m.State == "Charging") continue;
                bool battery = m.Device.Kind == "battery-bank";
                if (m.Stock.Stored <= Epsilon) { m.State = battery ? "Empty" : "Fuel exhausted"; continue; }
                m.Load = Math.Min(demand, Math.Min(m.Free, m.Stock.Stored / dt));
                demand -= m.Load;
                if (m.Load > Epsilon)
                {
                    m.Stock = m.Stock with { Stored = Math.Max(0, m.Stock.Stored - m.Load * dt) };
                    m.State = battery ? "Discharging" : "Generating";
                }
            }
            return imported;
        }

        private void Controls(HashSet<long> active)
        {
            var controls = Equipment("building-control-room", 20, "devices");
            if (controls.Length == 0) return;
            bool backbone = zone.Fibre > 0 || plants.Any(p => p.Active && p.Device.Kind == "telecom");
            // Only one controller can claim each load. A control room draws
            // its own rated power even when savings would be smaller.
            var machines = new Queue<Plant>(plants.Where(p => active.Contains(p.Device.Id) && p.Device.Kind is
                "pressure-booster" or "rainwater-collector" or "heat-pump-room" or "ventilation-unit"
                or "chiller-plant" or "thermal-storage" or "hvac"));
            foreach (var control in controls)
            {
                if (!control.Active || machines.Count == 0) continue;
                if (!zone.DataConnected || !(backbone || plants.Any(p => p.Active && p.Device.Kind == "floor-network-cabinet"
                    && p.Device.Floor == control.Device.Floor)))
                { control.State = "Data disconnected"; continue; }
                int count = Math.Min(machines.Count, (int)control.Free);
                if (count == 0) continue;
                double power = control.Staff * 10;
                if (free < power) { Shed = true; control.State = "No power"; continue; }
                control.Power = Take(power);
                control.Load = count;
                for (int i = 0; i < count; i++) machines.Dequeue().Discount = .92;
            }
        }
    }
}
