namespace VerticalDistrict.Core.Simulation;

public static partial class UtilitySolver
{
    private sealed partial class Network
    {
        private void Waste()
        {
            var depots = Equipment("waste", 120, "kg/h");
            var chutes = Equipment("waste-chute-inlet", 60, "kg/h");
            var compactors = Equipment("trash-compactor", 180, "kg/h");
            var digesters = Equipment("organic-digester", 80, "kg/h");
            var hubs = Equipment("pneumatic-waste-hub", 450, "kg/h");
            double service = zone.Waste * dt;
            // Each stage debits its source before another can consume it.
            // The loading dock can only remove an already collected batch.
            double Collect(double kg)
            {
                double amount = Math.Min(kg, service);
                service -= amount;
                foreach (var depot in depots)
                    amount += Work(depot, (kg - amount) / dt, 0) * dt;
                hauled += amount;
                return Math.Max(0, kg - amount);
            }
            foreach (var p in depots.Concat(hubs).Concat(compactors).Concat(digesters))
            {
                if (!p.Active) continue;
                p.Stock = p.Stock with
                {
                    Compact = Collect(p.Stock.Compact),
                    Residual = Collect(p.Stock.Residual),
                    Organic = Collect(p.Stock.Organic)
                };
            }

            // Compact only raw residual. Already dense bags retain their mass
            // and cannot pass through another compactor.
            foreach (var c in compactors)
            foreach (var from in depots.Concat(hubs).Append(c))
            {
                if (!from.Active || from.Stock.Residual <= Epsilon) continue;
                double kg = Work(c, from.Stock.Residual / dt, 8) * dt;
                from.Stock = from.Stock with
                {
                    Residual = Math.Max(0, from.Stock.Residual - kg),
                    Compact = from.Stock.Compact + kg
                };
            }
            foreach (var d in digesters)
                ProcessOrganic(d, d);

            var routes = new Dictionary<Plant, Plant>();
            foreach (var hub in hubs.Where(p => p.Active))
                foreach (var inlet in chutes.Where(p => p.Active && p.Device.Floor > hub.Device.Floor
                    && !routes.ContainsKey(p)).Take(12))
                    routes.Add(inlet, hub);

            foreach (var r in rooms)
            {
                double loose = r.Need.Waste * dt + r.Stock.Residual;
                double organic = r.Need.Organic * dt + r.Stock.Organic;
                double before = loose + organic;
                if (before <= Epsilon) continue;

                // Separated food uses the organics route, never a compactor.
                foreach (var digester in digesters)
                {
                    if (!digester.Active || digester.Device.Floor > r.Need.Floor) continue;
                    organic -= Digest(digester, organic);
                    organic = Math.Max(0, organic);
                }

                bool hasInlet = false;
                foreach (var inlet in chutes)
                {
                    if (!inlet.Active || inlet.Device.Floor != r.Need.Floor) continue;
                    hasInlet = true;
                    if (routes.TryGetValue(inlet, out var hub))
                    {
                        double capacity = Math.Min(inlet.Free * dt, Math.Max(0, 450 - hub.Stock.WasteVolume));
                        double kg = Work(hub, Math.Min(loose, capacity) / dt, 28) * dt;
                        inlet.Load += kg / dt;
                        hub.Stock = hub.Stock with { Residual = hub.Stock.Residual + kg };
                        loose = Math.Max(0, loose - kg);
                        continue;
                    }
                    bool route = false;
                    foreach (var depot in depots.Concat(compactors))
                    {
                        if (!depot.Active || depot.Device.Floor >= r.Need.Floor) continue;
                        route = true;
                        double buffer = depot.Device.Kind == "waste" ? 240 : 180;
                        double room = Math.Max(0, buffer - depot.Stock.WasteVolume);
                        double kg = Work(inlet, Math.Min(room, loose) / dt, 0) * dt;
                        loose = Math.Max(0, loose - kg);
                        depot.Stock = depot.Stock with { Residual = depot.Stock.Residual + kg };
                    }
                    if (!route) { inlet.State = "No collection room below"; r.WasteIssue = "Disconnected chute"; }
                }

                // Legacy collection remains available where there is no chute.
                // Never let it bypass a full or broken chute on this floor.
                if (!hasInlet && loose > Epsilon)
                {
                    loose = Collect(loose);
                    if (zone.Waste == 0 && !depots.Any(d => d.Active)) r.WasteIssue = "No collection route";
                }
                if (!digesters.Any(d => d.Active)) organic = Collect(organic);
                r.Stock = r.Stock with { Residual = loose, Organic = organic };
                r.Waste = Math.Max(0, before - organic - loose) / dt;
            }
        }

        private void ProcessOrganic(Plant from, Plant plant)
        {
            if (from.Stock.Organic <= Epsilon) return;
            double processed = Digest(plant, from.Stock.Organic);
            from.Stock = from.Stock with { Organic = Math.Max(0, from.Stock.Organic - processed) };
        }

        private double Digest(Plant d, double kg)
        {
            // Reserve room in the residue bin first. Output is delivered
            // to next interval's bus, after this interval pays for operation.
            double space = Math.Max(0, 80 - d.Stock.Residual - d.Stock.Compact / 3);
            double consumed = Work(d, Math.Min(kg, space / .2) / dt, 6) * dt;
            d.Stock = d.Stock with
            {
                PendingEnergy = d.Stock.PendingEnergy + consumed * .3,
                Residual = d.Stock.Residual + consumed * .2
            };
            return consumed;
        }
    }
}
