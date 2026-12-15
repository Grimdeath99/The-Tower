namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    // An optional late shift belongs to this room and local calendar day.
    // The full shift is prepaid. Closing or changing staff does not refund it.
    private int ClosingHour(RoomOperation op, BusinessRule rule) =>
        op.OvertimeDay == Day ? Math.Min(24, rule.CloseHour + 2) : rule.CloseHour;

    public int ShopCloseHour(long id) =>
        OperationFor(id) is { } op && Room(id) is { } room && Rules.For(room.DefinitionId) is { Model: "Shop" } rule
            ? ClosingHour(op, rule) : 0;

    private static long LateShiftCost(BusinessRule rule)
    {
        int hours = Math.Min(2, 24 - rule.CloseHour);
        // Time and a half for minimum cover, rounded up to the nearest cent.
        int divisor = 2 * (rule.CloseHour - rule.OpenHour);
        return checked((rule.StaffSalaryMinor * rule.Staff * hours * 3 + divisor - 1) / divisor);
    }

    public long ShopExtensionCost(long id) =>
        OperationFor(id) is { } op && op.OvertimeDay != Day && Room(id) is { } room
        && Rules.For(room.DefinitionId) is { Model: "Shop", CloseHour: < 24 } rule && Hour < rule.CloseHour
            ? LateShiftCost(rule) : 0;

    public CommandResult ExtendShopHours(long id)
    {
        long cost = ShopExtensionCost(id);
        if (cost <= 0) return new(false, "Book one late shift before regular closing time.");
        if (World.CashMinor < cost || !Post(id, -cost, "Operations.Overtime", $"Prepaid shop late shift on day {Day}."))
            return new(false, "Cannot fund this late shift.");
        SetOp(_operations[id] with { OvertimeDay = Day });
        return new(true, $"Today's shift now ends at {ShopCloseHour(id):00}:00.");
    }

    private void ValidateOvertime(RoomOperation op)
    {
        if (op.OvertimeDay == 0) return;
        var rule = Rules.For(Room(op.RoomId)!.DefinitionId)!;
        Require(rule is { Model: "Shop", CloseHour: < 24 } && op.OvertimeDay > 0 && op.OvertimeDay <= Day
            && World.Ledger.Any(e => e.EntityId == op.RoomId && e.Category == "Operations.Overtime"
                && e.AmountMinor == -LateShiftCost(rule) && (e.TimestampTicks + ClockOriginSeconds) / 86400 + 1 == op.OvertimeDay),
            "An extended trading window has no matching late shift payment.");
    }
}
