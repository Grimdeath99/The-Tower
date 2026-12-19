namespace VerticalDistrict.Core.Transport;

public sealed partial class TransportSystem
{
    // At the base of either kind of lobby, offer stairs (0) or a two-way escalator (+1 or -1)
    // reaching the paid slab over the hall in one purchase.
    // An existing flight means the player is repairing or extending a partial run.
    public int StairRunHeight(int lowerFloor, int x, int direction = 0)
    {
        if (lowerFloor < 0 || direction is < -1 or > 1) return 1;
        var family = Family(direction);
        int width = _ruleset.PlacementFor(family).WidthBays;
        if (x < 0 || x > _world.SiteWidth - width) return 1;
        int height = lowerFloor == 0
            ? _world.Rooms.FirstOrDefault(room => room.Floor == 0 && room.LobbyHeight is 2 or 3
                && x >= room.X && x + width <= room.X + _world.RoomWidth(room))?.LobbyHeight ?? 1
            : _world.SkyAt(x, lowerFloor) is { IsBridge: false } hall &&
                hall.Floor == lowerFloor && x + width <= hall.End ? hall.Height : 1;
        int top = lowerFloor + height;
        if (height == 1 || !_world.Covers(top, x, x + width) ||
            _stairs.Any(s => Family(s) == family && s.X == x && s.LowerFloor >= lowerFloor && s.LowerFloor < top))
            return 1;
        return height;
    }

    public CommandResult ValidateStairRun(int lowerFloor, int x, int height, long costPerFlight, int direction = 0)
    {
        if (height != StairRunHeight(lowerFloor, x, direction))
            return Fail("The lobby or installation has changed. Preview the placement again.");
        if (height == 1) return ValidateVerticalConnection(new(lowerFloor, x, direction), costPerFlight);
        if (!_ruleset.PlacementFor(Family(direction)).SharesAdjacentLandings)
            return Fail("These flights cannot share the intermediate lobby landings.");
        if (costPerFlight < 0 || costPerFlight > long.MaxValue / height)
            return Fail("The installation price is outside the supported accounting range.");

        // Check every floor against the live tower before posting a single charge.
        // Adjacent proposed flights are aligned and share their common landing.
        for (int i = 0; i < height; i++)
        {
            var flight = ValidateVerticalConnection(new(lowerFloor + i, x, direction));
            if (!flight.Success) return flight;
        }
        return ValidateConstructionCharge(height * costPerFlight, $"The {ConnectionName(direction)} fits all {height} lobby floors.");
    }

    public CommandResult BuildStairRun(int lowerFloor, int x, int height, long costPerFlight, int direction = 0)
    {
        var quote = ValidateStairRun(lowerFloor, x, height, costPerFlight, direction);
        if (!quote.Success) return quote;
        if (height == 1) return BuildVerticalConnection(lowerFloor, x, direction, costPerFlight);
        string description = $"Built {ConnectionName(direction)} with {height} flights in the lobby.";
        var payment = Charge(quote.CostMinor, description);
        if (!payment.Success) return payment;
        for (int i = 0; i < height; i++) _stairs.Add(new StairDefinition(lowerFloor + i, x, direction));
        Changed();
        return new(true, description, quote.CostMinor);
    }
}
