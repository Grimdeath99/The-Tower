namespace VerticalDistrict.Core.Simulation;

public sealed partial class GameSession
{
    // A room may have one upkeep job and independent assistance, laundry and waste orders.
    public IEnumerable<ServiceTask> OpenServiceTasksFor(long roomId) => _serviceTasks.Values
        .Where(task => task.RoomId == roomId && !ServiceTaskIsTerminal(task));

    public ServiceTask? RoomCareFor(long roomId) => _serviceTasks.Values
        .FirstOrDefault(task => task.RoomId == roomId && IsUpkeep(task.Kind) && !ServiceTaskIsTerminal(task));

    public ServiceTask? ServiceTaskForWorker(long personId) => _serviceTasks.Values
        .FirstOrDefault(task => task.WorkerPersonId == personId && ServiceTaskIsClaimed(task));
}
