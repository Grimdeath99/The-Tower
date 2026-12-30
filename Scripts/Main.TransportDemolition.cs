using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    // One bank can own several shafts, including multiple cars in the same bay.
    // A flight is identified by its lower landing, even when clicked from above.
    internal sealed record TransportRemoval(string Name, int? BankId, int X, int Lower, int Upper,
        int Version, PlacementFootprint[] Parts, string Detail, CommandResult Check)
    {
        internal string Levels => $"{FloorName(Lower)} to {FloorName(Upper)}";
        internal string Title => BankId is int id ? $"{Name} #{id}" : Name;
    }

    private (GameSession Session, TransportRemoval Offer)? _pendingTransportDemolition;

    internal TransportRemoval? TransportRemovalAt(int x, int floor)
    {
        if (ConnectionAt(x, floor) is { } flight) return QuoteFlight(flight);
        return ElevatorOrMachineryAt(x, floor) is { } bank ? QuoteBank(bank) : null;
    }

    private TransportRemoval QuoteFlight(StairDefinition flight)
    {
        var transport = Session.Transport;
        var check = transport.ValidateRemoveStair(flight.LowerFloor, flight.X);
        var parts = transport.FootprintsFor(flight).Where(p => p.Channel == PlacementChannel.TransportInstallation).ToArray();
        string name = flight.Direction == 0 ? "Stairs" : "Escalator";
        string bays = parts[0].Width == 1 ? $"Bay {flight.X + 1}" : $"Bays {flight.X + 1}–{flight.X + parts[0].Width}";
        return new(name, null, flight.X, flight.LowerFloor, flight.LowerFloor + 1, transport.TopologyVersion, parts,
            $"{bays}  ·  Only this flight will be removed. Other flights stay in place.", check);
    }

    private TransportRemoval QuoteBank(BankView bank)
    {
        var transport = Session.Transport;
        var d = bank.Definition;
        var check = transport.ValidateRemoveBank(d.Id);
        string name = HighCapacityLift.Find(d.TypeId)?.Name ?? (d.TypeId switch
        {
            "freight" => "Freight elevator", "service" => "Service elevator", "express" => "Express elevator",
            "deluxe" => "Deluxe quiet local", _ => "Local elevator"
        });
        var parts = transport.FootprintsFor(d).Where(p => p.Channel == PlacementChannel.TransportInstallation).ToArray();
        string cars = bank.CarCount == 1 ? "1 car" : $"{bank.CarCount} cars";
        string shafts = parts.Length == 1 ? "1 shaft" : $"{parts.Length} shafts";
        string detail = $"Remove {cars}, {shafts} and all stops in this bank. Machinery on {FloorName(d.MachineryFloor)} is included.";
        if (transport.MaintenanceFor(d.Id) is { WorkRemaining: > 0 }) detail += " The pending maintenance order will end.";
        return new(name, d.Id, d.X, d.MinFloor, d.MaxFloor, transport.TopologyVersion, parts, detail, check);
    }

    internal void DemolishAt(int x, int floor, bool roomOnly = false)
    {
        if (BlocksWorldInput) return;
        if (!roomOnly && TransportRemovalAt(x, floor) is { } offer) RequestTransportDemolition(offer);
        else if (RoomAt(x, floor) is { } room) RequestDemolition(room.Id);
    }

    private void RequestTransportDemolition(TransportRemoval offer)
    {
        if (BlocksWorldInput) return;
        if (IsPlanning) { SetStatus("Build or discard the blueprint before removing transport."); return; }
        if (!offer.Check.Success) { SetStatus($"Blocked  ·  {offer.Title}  ·  {offer.Check.Message}"); return; }

        _statusPanel.Hide();
        _pendingDemolition = null;
        _pendingTransportDemolition = (Session, offer);
        _removalTitle.Text = offer.BankId is int id ? $"Remove elevator bank #{id}?" : offer.Name == "Stairs" ? "Remove stairs?" : "Remove escalator?";
        _removalDetail.Text = $"{offer.Levels}  ·  {offer.Detail}";
        _removalCash.Text = "No charge or salvage. Rooms and floors stay in place.";
        _removalNote.Text = "Check alternate routes. People may lose access to these floors.";
        ShowDemolitionDialog("Transport demolition", offer.BankId.HasValue ? "Remove bank" : "Remove flight");
    }

    private void CommitTransportDemolition(TransportRemoval offer)
    {
        // IDs and grid positions are reusable. Never apply an old confirmation to a replacement.
        if (Session.Transport.TopologyVersion != offer.Version)
        {
            SetStatus("Transport changed. Select the installation again.");
            return;
        }
        var result = offer.BankId is int id
            ? EditSession().Transport.RemoveBank(id)
            : EditSession().Transport.RemoveStair(offer.Lower, offer.X);
        if (result.Success)
        {
            if (offer.BankId.HasValue ? SelectedBankId == offer.BankId : SelectedConnection == (offer.Lower, offer.X))
                ClearEntitySelection();
            PlayCue(330);
        }
        Refresh();
        SetStatus(result.Success ? $"Removed {offer.Title}  ·  {offer.Levels}  ·  Rooms and floors preserved"
            : "No change  ·  " + result.Message);
    }
}
