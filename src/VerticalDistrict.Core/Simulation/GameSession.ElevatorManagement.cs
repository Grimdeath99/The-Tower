using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    public CommandResult ConfigureCar(int bankId, int carId, int[] stops) =>
        Transport.ConfigureCar(bankId, carId, stops);

    public CommandResult ConfigureCar(int bankId, int carId, int[] stops, int? standbyFloor, StandbySchedule? schedule = null) =>
        Transport.ConfigureCar(bankId, carId, stops, standbyFloor, schedule);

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
