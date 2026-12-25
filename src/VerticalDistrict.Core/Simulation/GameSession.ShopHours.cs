namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    // An optional late shift belongs to this room and local calendar day.
    // The full shift is prepaid. Closing or changing staff does not refund it.
    private bool DuringHours(RoomOperation op, BusinessRule rule)
    {
        if (LocalRoomCatalog.Find(rule.Id) is not { HasVisitors: true } room)
            return Hour >= rule.OpenHour && Hour < ClosingHour(op, rule);
        int now = Hour * 60 + Minute;
        return room.IsOpen(now) || op.OvertimeDay == Day && now >= room.CloseMinute
            && now < room.CloseMinute + 120;
    }

    private static string ClockMinute(int minute) => $"{minute / 60:00}:{minute % 60:00}";

    public string TradingHours(long roomId)
    {
        if (Room(roomId) is not { } room || OperationFor(roomId) is not { } op) return "";
        var rule = Rules.For(room.DefinitionId)!;
        if (LocalRoomCatalog.Find(rule.Id) is { } local)
            return op.OvertimeDay == Day
                ? $"{ClockMinute(local.OpenMinute)}–{ClockMinute(Math.Min(1440, local.CloseMinute + 120))}"
                : local.Hours;
        return $"{rule.OpenHour:00}:00–{ClosingHour(op, rule):00}:00";
    }

    private int ClosingHour(RoomOperation op, BusinessRule rule) =>
        op.OvertimeDay == Day ? Math.Min(24, rule.CloseHour + 2) : rule.CloseHour;

    public string ExtendedClosingTime(BusinessRule rule)
    {
        int close = LocalRoomCatalog.Find(rule.Id)?.CloseMinute ?? rule.CloseHour * 60;
        return ClockMinute(Math.Min(1440, close + 120));
    }

    public int ShopCloseHour(long id) =>
        OperationFor(id) is { } op && Room(id) is { } room && Rules.For(room.DefinitionId) is { Model: "Shop" } rule
            ? ClosingHour(op, rule) : 0;

    private static long LateShiftCost(BusinessRule rule)
    {
        var local = LocalRoomCatalog.Find(rule.Id);
        int minutes = local is { CloseMinute: > 0 } ? Math.Min(120, 1440 - local.CloseMinute) :
            Math.Min(2, 24 - rule.CloseHour) * 60;
        // Time and a half for minimum cover, rounded up to the nearest cent.
        int divisor = 2 * (local == null ? 60 * (rule.CloseHour - rule.OpenHour) : local.CloseMinute - local.OpenMinute);
        return checked((rule.StaffSalaryMinor * rule.Staff * minutes * 3 + divisor - 1) / divisor);
    }

    public long ShopExtensionCost(long id) =>
        OperationFor(id) is { } op && op.OvertimeDay != Day && Room(id) is { } room
        && Rules.For(room.DefinitionId) is { Model: "Shop", CloseHour: < 24 } rule && Hour < rule.CloseHour
        && (LocalRoomCatalog.Find(rule.Id) is not { } local || Hour * 60 + Minute < local.CloseMinute)
            ? LateShiftCost(rule) : 0;

    public CommandResult ExtendShopHours(long id)
    {
        long cost = ShopExtensionCost(id);
        if (cost <= 0) return new(false, "Book one late shift before regular closing time.");
        if (World.CashMinor < cost || !Post(id, -cost, "Operations.Overtime", $"Prepaid shop late shift on day {Day}."))
            return new(false, "Cannot fund this late shift.");
        SetOp(_operations[id] with { OvertimeDay = Day });
        return new(true, $"Today's trading hours are {TradingHours(id)}.");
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
