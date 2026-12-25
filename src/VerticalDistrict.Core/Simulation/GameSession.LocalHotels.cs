namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    private bool IsLocalHotel(HotelBooking booking) =>
        Room(booking.RoomId) is { } room && LocalRoomCatalog.Find(room.DefinitionId)?.Role == "Hotel";

    // The party's lead wallet holds the unbilled balance until checkout.
    // CloseHotelNight runs once before journeys and departures at midnight.
    private void BillLocalHotelNights()
    {
        foreach (var b in _hotelBookings.Values.Where(b => b.Status == HotelBookingStatus.CheckedIn &&
                     b.CheckedInAt < Tick && b.CheckoutAt > Tick && IsLocalHotel(b)).ToArray())
        {
            long rate = b.AgreedNightlyPriceMinor;
            if (rate == 0) continue;
            if (!PayFromWallet(b.PersonId, new(b.RoomId, rate, "Sales.Hotel",
                $"Booking #{b.Id}, guest #{b.PersonId}: night {Day - FirstNight(b)} of {b.Nights}.")))
                throw new InvalidOperationException("Could not post a reserved hotel night.");
            _hotelBookings[b.Id] = b with { ChargedMinor = checked(b.ChargedMinor + rate) };
        }
    }

    private void ValidateLocalHotelCharges(HotelBooking b)
    {
        long through = b.Status == HotelBookingStatus.CheckedOut ? b.FinishedAt : Tick;
        long nights = Math.Clamp((through + ClockOriginSeconds) / 86400 + 1 - FirstNight(b), 0, b.Nights);
        string prefix = $"Booking #{b.Id}, guest #{b.PersonId}:";
        var payments = World.Ledger.Where(e => e.EntityId == b.RoomId && e.Category == "Sales.Hotel" &&
            e.Description.StartsWith(prefix, StringComparison.Ordinal)).ToArray();
        Require(b.CheckedInAt >= HotelClock(FirstNight(b), 15) && b.CheckedInAt < HotelClock(FirstNight(b) + 1, 0)
            && b.CheckoutAt == HotelClock(FirstNight(b) + b.Nights, 11)
            && b.ChargedMinor == checked(b.AgreedNightlyPriceMinor * nights)
            && payments.Length == (b.AgreedNightlyPriceMinor == 0 ? 0 : nights)
            && payments.Select((e, i) => e.AmountMinor == b.AgreedNightlyPriceMinor &&
                e.TimestampTicks == HotelClock(FirstNight(b) + i + 1, 0)).All(valid => valid),
            "Local hotel nights do not match the agreed rate and midnight receipts.");
    }
}
