using System.Diagnostics;
using System.Numerics;
using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

/// <summary>Set the game process limit once, including Godot's own render and pool
/// threads. Reopening the title must not halve the inherited mask a second time.</summary>
internal static class DistrictProcessors
{
    internal static readonly int Available;
    internal static readonly int Limit;
    internal static readonly WorkerBudget Budget;
    internal static readonly int? AffinityCount;
    internal static readonly bool SingleCore;

    static DistrictProcessors()
    {
        int count = System.Environment.ProcessorCount;
        SingleCore = OS.GetCmdlineUserArgs().Contains("--single-core") || OS.GetCmdlineArgs().Contains("--single-core");
        if (OperatingSystem.IsWindows() && !Engine.IsEditorHint())
        {
            try
            {
                using var process = Process.GetCurrentProcess();
                ulong allowed = (ulong)(nuint)process.ProcessorAffinity;
                if (allowed != 0)
                {
                    count = Math.Min(count, BitOperations.PopCount(allowed));
                    ulong selected = WorkerBudget.SelectProcessors(allowed, SingleCore ? 1 : WorkerBudget.ProcessorLimit(count));
                    process.ProcessorAffinity = (nint)(nuint)selected;
                    process.Refresh();
                    AffinityCount = BitOperations.PopCount((ulong)(nuint)process.ProcessorAffinity);
                }
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException
                or NotSupportedException or UnauthorizedAccessException)
            {
                GD.PushWarning("Could not set game process affinity. Limiting game workers only. " + ex.Message);
            }
        }
        Available = count;
        Limit = SingleCore ? 1 : WorkerBudget.ProcessorLimit(count);
        Budget = SingleCore ? default : WorkerBudget.ForProcessors(count);
    }
}
