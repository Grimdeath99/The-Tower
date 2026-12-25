using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    // A temporary gap between routes must not eject a commuter from the tower.
    // Timeouts, closed venues and the end of a shift still apply normally.
    private bool TripFailed(JourneyView? trip) => trip != null && (trip.State == JourneyState.Abandoned ||
        trip.State == JourneyState.Unreachable && !Transport.CanResumeOnSchedule(trip.PersonId));

    public CommandResult ConfigureCar(int bankId, int carId, int[] stops) =>
        Transport.ConfigureCar(bankId, carId, stops);

    public CommandResult ConfigureCar(int bankId, int carId, int[] stops, int? standbyFloor,
        StandbySchedule? schedule = null, StopSchedule? stopSchedule = null, bool allDayStops = false,
        ServiceSchedule? serviceSchedule = null, bool allDayService = false) =>
        Transport.ConfigureCar(bankId, carId, stops, standbyFloor, schedule, stopSchedule, allDayStops,
            serviceSchedule, allDayService);

    public CommandResult CopyCarSettings(int bankId, int carId, string[]? fields = null) =>
        Transport.CopyCarSettings(bankId, carId, fields);

    public CommandResult CopyShaftSettings(int sourceBankId, int sourceShaftId,
        int destinationBankId, int destinationShaftId, string mode = "matching", int? carId = null, string[]? fields = null) =>
        Transport.CopyShaftSettings(sourceBankId, sourceShaftId, destinationBankId, destinationShaftId, mode, carId, fields);

    public CommandResult CopyShaftsSettings(int sourceBankId, int sourceShaftId,
        (int BankId, int ShaftId)[]? destinations, string mode = "matching", int? carId = null, string[]? fields = null) =>
        Transport.CopyShaftsSettings(sourceBankId, sourceShaftId, destinations, mode, carId, fields);

    public CommandResult AddManagedCar(int bankId, int sourceCarId) =>
        RefreshFleetPower(Transport.AddManagedCar(bankId, sourceCarId));

    public CommandResult RemoveManagedCar(int bankId, int carId) =>
        RefreshFleetPower(Transport.RemoveManagedCar(bankId, carId));

    public CommandResult SetManagedCarEnabled(int bankId, int carId, bool enabled) =>
        RefreshFleetPower(Transport.SetCarOutOfService(bankId, carId, !enabled));

    private CommandResult RefreshFleetPower(CommandResult result)
    {
        if (result.Success) ResetGrid();
        return result;
    }
}
