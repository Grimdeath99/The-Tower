namespace VerticalDistrict.Core.Simulation;

/// <summary>Category and status use the names returned by ManagementDirectory. Blank or All clears a facet.</summary>
public sealed record DirectoryQuery(string Mode = "Rooms", string Search = "", string Category = "",
    string Status = "", string Sort = "Room", int? Floor = null);

public sealed record DirectoryRow(string Key, long RoomId, long? TenantId, int Floor, string Address,
    string Name, string Facility, string Model, string Category, string State, bool Open, int Condition,
    int Cleanliness, int Satisfaction, int Severity, string Issue, ServiceTask? Task);

/// <summary>AllCount and the exclusive category counts share the same search, status and floor filters.</summary>
public sealed record DirectoryReport(DirectoryRow[] Rows, int AllCount,
    IReadOnlyDictionary<string, int> Categories, string[] Statuses);

public sealed partial class GameSession
{
    public DirectoryReport ManagementDirectory(DirectoryQuery query, Func<TenantContract,string>? tenantName = null)
    {
        return new([],0,new Dictionary<string,int>(),[]);
    }
}
