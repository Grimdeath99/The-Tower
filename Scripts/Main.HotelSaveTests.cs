using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task VerifyHotelSave()
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Hotel save: " + message);
        }

        // Make an ordinary paid stay, an early checkout and an inbound guest.
        // Reservations begin with the physical journey, before any payment.
        var source = new GameSession(Catalog, _rules, _locations, sandbox: true);
        long Build(string definition, int x)
        {
            var result = source.BuildRoom(definition, x, 0);
            Check(result.Success, result.Message);
            return result.EntityId!.Value;
        }
        void WaitFor(long id, HotelReadiness state)
        {
            for (int i = 0; i < 6 * 3600 && source.HotelStateFor(id) != state; i++) source.Step();
            Check(source.HotelStateFor(id) == state, $"Room {id} never became {state}.");
        }

        Build("lobby", 0);
        long dirty = Build("hotel-room", 6), occupied = Build("hotel-room", 12);
        source.Advance(_rules.For("hotel-room")!.OpenHour * 3600 - source.ClockOriginSeconds);
        WaitFor(dirty, HotelReadiness.Occupied);
        WaitFor(occupied, HotelReadiness.Occupied);
        Check(source.SetOpen(dirty, false).Success, "Could not request an early departure.");
        source.Step();
        Check(source.SetOpen(dirty, true).Success, "Could not reopen the checked-out room.");
        WaitFor(dirty, HotelReadiness.Dirty);

        // A short trip from the depot starts work before the new guest arrives.
        long inbound = Build("hotel-room", 72);
        WaitFor(inbound, HotelReadiness.Reserved);
        long depot = Build("service-room", 18);
        Check(source.RepairRoom(dirty).Success, "Housekeeping dispatch failed.");
        for (int i = 0; i < 120 && source.ServiceTaskForRoom(dirty)?.Status != ServiceTaskStatus.InProgress; i++)
            source.Step();
        source.Advance(10);
        var work = source.ServiceTaskForRoom(dirty);
        if (work is not { Status: ServiceTaskStatus.InProgress, WorkDueTick: long due } || work.DepotRoomId != depot)
            throw new InvalidOperationException("Hotel save: missing on-site cleaning.");
        var reservation = source.HotelBookingFor(inbound)!;
        Check(reservation is { Status: HotelBookingStatus.Reserved, ChargedMinor: 0 } &&
            reservation.CheckInDeadline > source.Tick && source.HotelStateFor(occupied) == HotelReadiness.Occupied &&
            source.HotelStateFor(dirty) == HotelReadiness.Cleaning &&
            source.World.Ledger.Count(e => e.Category == "Sales.Hotel") == 2, "Mixed stay fixture failed.");

        var saved = source.Serialize();
        Session = GameSession.Deserialize(Catalog, _rules, _locations, saved);
        ResetSessionView();
        Check(Session.Serialize() == saved, "Reload changed the hotel.");
        ShowBuildCategory("Hotel");
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Check(_roomList.HasNode("hotel-room") && Session.Serialize() == saved,
            "Browsing altered guest assignments, payments or service work.");
        ShowSidebarHome(false);
        Check(Session.Serialize() == saved, "Leaving the catalogue changed the hotel.");

        Session.Advance(checked((int)(due - Session.Tick - 1)));
        Check(Session.HotelStateFor(dirty) == HotelReadiness.Cleaning && Session.OperationFor(dirty)!.Dirty &&
            Session.ServiceTaskForRoom(dirty) == work && Session.HotelBookingFor(dirty) == null,
            "Room was resold or cleaned before the saved deadline.");
        Session.Step();
        Check(Session.HotelStateFor(dirty) == HotelReadiness.Available && !Session.OperationFor(dirty)!.Dirty &&
            Session.ServiceTasks.Any(t => t.Id == work.Id && t.Status == ServiceTaskStatus.Completed),
            "The original worker failed to release the cleaned room.");
        Check(Session.HotelBookingFor(occupied) == source.HotelBookingFor(occupied) &&
            Session.HotelBookingFor(inbound) is { Status: HotelBookingStatus.CheckedIn } paid &&
            paid.Id == reservation.Id && paid.PersonId == reservation.PersonId &&
            World.Ledger.Single(e => e.Category == "Sales.Hotel" && e.EntityId == inbound).AmountMinor ==
                reservation.AgreedNightlyPriceMinor * reservation.Nights, "Guest or payment continuity failed.");
        source.Advance(checked((int)(due - source.Tick)));
        Check(Session.Serialize() == source.Serialize(), "Reloaded stays diverged from uninterrupted play.");
        GD.Print("HOTEL_SAVE_PASS: reserved guest, paid stay, cleaning progress, release and payment continuity.");
    }
}
