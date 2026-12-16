namespace VerticalDistrict.Core.Simulation;

public readonly record struct NearbyInfluence(long RoomId, int Points);

public readonly record struct NeighborhoodImpact(NearbyInfluence Amenity, NearbyInfluence Noise)
{
    public int NetPoints => Amenity.Points - Noise.Points;
}

public sealed partial class GameSession
{
    private const string NoiseComplaint = "Nearby noise is disturbing this room. Inspect the source, fit acoustic insulation or allow a buffer.";
    public const long InsulationCostMinor = 300_000;

    public static bool CanInsulateModel(string model) => model is "Home" or "Condo" or "Hotel";

    public CommandResult InstallInsulation(long roomId)
    {
        var room = Room(roomId);
        var op = OperationFor(roomId);
        if (room == null || op == null || !CanInsulateModel(World.Catalog.Get(room.DefinitionId).Operations.Model))
            return new(false, "Acoustic insulation fits homes, condominiums and hotel rooms.");
        if (op.Insulated) return new(false, "This room already has acoustic insulation.");
        if (World.CashMinor < InsulationCostMinor) return new(false, "Insufficient cash for acoustic insulation.");
        if (!Post(roomId, -InsulationCostMinor, "Maintenance.Insulation", "Installed acoustic insulation."))
            return new(false, "Could not fund acoustic insulation.");
        SetOp(_operations[roomId] with { Insulated = true });
        return new(true, "Acoustic insulation installed. Incoming neighborhood noise is reduced by half.");
    }

    // Measure between occupied frontages. A two-storey atrium can border a room on either storey.
    private NeighborhoodImpact AssessNeighborhood(RoomInstance target, string model)
    {
        var sensitiveToNoise = CanInsulateModel(model) || target.DefinitionId == "yoga-studio";
        if (model != "Office" && !sensitiveToNoise) return default;

        NearbyInfluence amenity = default, noise = default;
        foreach (var source in World.Rooms)
        {
            if (source.Id == target.Id) continue;
            var definition = World.Catalog.Get(source.DefinitionId);
            int floorDistance = Math.Max(0, Math.Max(target.Floor - (source.Floor + World.RoomHeight(source) - 1),
                source.Floor - (target.Floor + World.RoomHeight(target) - 1)));
            if (floorDistance > 1) continue;
            int gap = Math.Max(0, Math.Max(target.X - (source.X + World.RoomWidth(source)), source.X - (target.X + World.RoomWidth(target))));
            if (gap >= 6) continue;

            var sourceModel = definition.Operations.Model;
            var convenience = sourceModel switch
            {
                "Food" => model == "Office" ? 12 : 8,
                "Shop" when model != "Office" => 10,
                "Public" when source.DefinitionId == "atrium" => 10,
                _ => 0
            };
            var disturbance = sensitiveToNoise ? sourceModel switch
            {
                "Cinema" or "Event" or "Leisure" when Occupancy(source.Id) > 0 => 2 * definition.Operations.Noise,
                "Utility" or "Parking" or "Terminal" => definition.Operations.Noise,
                "Food" => definition.Operations.Noise / 2,
                _ => 0
            } : 0;
            // Only the strongest effect of each kind counts. Equal strengths keep the first-built room.
            int Attenuate(int points) => points * (6 - gap) / (6 * (1 + floorDistance));
            convenience = Attenuate(convenience);
            disturbance = Attenuate(Math.Min(24, disturbance));
            if (convenience <= amenity.Points && disturbance <= noise.Points) continue;
            var operation = OperationFor(source.Id);
            var rule = Rules.For(source.DefinitionId)!;
            if (operation == null || operation.Dirty || !Ready(source, operation, rule)) continue;
            if (disturbance > noise.Points) noise = new(source.Id, disturbance);
            if (convenience > amenity.Points &&
                (floorDistance > 0 || World.Covers(Math.Max(target.Floor, source.Floor), Math.Min(target.X, source.X),
                    Math.Max(target.X, source.X) + 1)) &&
                Transport.CanReach(target.Floor, target.X, source.Floor, source.X, false) &&
                Transport.CanReach(source.Floor, source.X, target.Floor, target.X, false))
                amenity = new(source.Id, convenience);
        }
        if (noise.Points > 0 && _operations[target.Id].Insulated)
            noise = noise with { Points = (noise.Points + 1) / 2 };
        return new(amenity, noise);
    }
}
