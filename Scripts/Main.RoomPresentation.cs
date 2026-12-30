using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    // Staff visiting a room on duty do not consume a customer, guest or tenant place.
    // Only pair the total with a capacity when they describe the same population.
    private static string WithCapacity(int count, int capacity) =>
        capacity > 0 ? $"{count} / {capacity}" : count.ToString("N0");

    private static string InsideCount(RoomPresentation view) =>
        WithCapacity(view.Inside, view.StaffInside == 0 ? view.Capacity : 0);

    private static string RoomSignals(RoomPresentation view)
    {
        var details = new List<string>();
        if (view.Assignment.Length > 0 && view.Assignment != view.Label) details.Add(view.Assignment);
        if (view.ClosureReason.Length > 0 && !(view.State == RoomVisualState.Dirty && view.ClosureReason == "Cleaning required"))
            details.Add(view.ClosureReason);
        if (view.StaffInside > 0)
        {
            details.Add($"{view.StaffInside} staff");
            string who = view.Room.DefinitionId switch
            {
                "office" => "Workers",
                _ when view.Profile.Activity == RoomActivityPolicy.Hotel => "Guests",
                _ when OfficeCatalog.IsRoom(view.Room.DefinitionId) => "Workers",
                _ when view.Profile.Activity == RoomActivityPolicy.Household => "Residents",
                _ when view.Profile.Activity == RoomActivityPolicy.Counter => "Customers", _ => "Visitors"
            };
            if (view.Capacity > 0) details.Add($"{who} {view.VisitorsInside} / {view.Capacity}");
            else if (view.VisitorsInside > 0) details.Add($"{who} {view.VisitorsInside}");
        }
        if (view.Room.DefinitionId is "electronics" or "video-games")
            details.Add($"{view.VisitorsInside - view.Workload} browsing · {view.Workload} at checkout · {view.OutsideQueue} in line");
        else if (view.Room.DefinitionId == "shop")
            details.Add($"{view.VisitorsInside} at checkout · {view.OutsideQueue} waiting outside");
        else if (view.OutsideQueue > 0 || view.Profile.Activity == RoomActivityPolicy.Counter)
            details.Add($"{view.OutsideQueue} waiting outside");
        if (view.Room.DefinitionId == "utility-room" && view.WorkCapacity > 0)
            details.Add($"Shared plant load {view.Workload} / {view.WorkCapacity} slots");
        if (view.Room.DefinitionId == "parking") details.Add($"Vehicles parked {WithCapacity(view.Workload, view.WorkCapacity)}");
        if (ServiceCatalog.Find(view.Room.DefinitionId) is { IsOperations: true }) details.Add($"Crew dispatched {WithCapacity(view.Workload, view.WorkCapacity)}");
        if (view.Service is { Status: ServiceTaskStatus.InProgress } job &&
            view.State is not (RoomVisualState.Cleaning or RoomVisualState.Maintenance))
            details.Add(job.Kind switch
            {
                ServiceTaskKind.Cleaning => "Cleaning in progress",
                ServiceTaskKind.Maintenance => "Maintenance in progress",
                ServiceTaskKind.CleaningAndMaintenance => "Cleaning and maintenance in progress",
                _ => $"{GameSession.DirectoryWork(job.Kind)} in progress"
            });
        return string.Join("  ·  ", details);
    }

    private static string RoomNow(RoomPresentation view)
    {
        string details = RoomSignals(view);
        if (UtilityCatalog.Find(view.Room.DefinitionId) is {} unit)
        {
            string crew = unit.Staff == 0 ? "Automated" : $"{view.StaffInside} on site";
            return $"{view.Label}  ·  {crew}" + (details.Length > 0 ? "\n" + details : "");
        }
        return $"{view.Label}  ·  {InsideCount(view)} inside" + (details.Length > 0 ? "\n" + details : "");
    }

    private string RoomDemandNote(long roomId)
    {
        // Hotel hours limit new bookings. A checked-in guest can stay overnight.
        var view = Session.PresentationFor(roomId);
        if (view.Hotel.HasValue && view.ClosureReason.Length == 0 && _rules.For(view.Room.DefinitionId) is { } rule
            && (Session.Hour < rule.OpenHour || Session.Hour >= rule.CloseHour))
            return "Booking hours " + RoomHours(rule);
        return Session.DemandExplanation(roomId);
    }

    internal string RoomHint(Vector2 canvasPoint)
    {
        if (BlocksWorldInput || ActiveTool is not ("select" or "inspect-room")) return "";
        var (x, floor) = Canvas.Cell(canvasPoint);
        if (RoomAt(x, floor) is not { } room) return "";
        string name = room.LobbyHeight is int height ? Catalog.GetLobby(height).Name : Catalog.Get(room.DefinitionId).Name;
        if (Overlay == "Utilities" && UtilityMap.ContainsKey(room.Id) && Session.UtilityInfo(room.Id, UtilityOverlay) is { } meter)
            return $"{name} #{room.Id}  ·  Floor {FloorName(room.Floor)}\n{UtilityTrace(meter)}\n{meter.Flow}" +
                (meter.Reserve.Length == 0 ? "" : "\n" + meter.Reserve);
        string origin = Catalog.Get(room.DefinitionId).Local is { } local ? $"From {local.Origin}  ·  {Session.TradingHours(room.Id)}\n" : "";
        return $"{name} #{room.Id}  ·  Floor {FloorName(room.Floor)}\n" + origin + RoomNow(Session.PresentationFor(room.Id));
    }

    private string RoomInspectorText(RoomInstance room)
    {
        var op = Session.OperationFor(room.Id)!;
        long cost = World.RoomConstructionCost(room);
        return $"{Catalog.Get(room.DefinitionId).Name}  ·  Floor {FloorName(room.Floor)}  ·  bay {room.X + 1}\n"
            + (Catalog.Get(room.DefinitionId).Local is { } local ? LocalSummary(local, room.Id, op.PriceMinor) + "\n" : "")
            + RoomNow(Session.PresentationFor(room.Id))
            + $"\n\nStaff assigned {op.Staff}  ·  condition {op.Condition}%\nCleanliness {op.Cleanliness}%"
            + $"\nBusiness cash receipts {Money(op.GrossRevenueMinor)}\nBusiness cash payments {Money(op.CostsMinor)}"
            + $"\n\nConstruction cost {ExactMoney(cost)}\nSalvage {ExactMoney(cost / 2)}";
    }
}
