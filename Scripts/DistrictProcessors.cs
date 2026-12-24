using Godot;

namespace VerticalDistrict.Game;

internal static class DistrictProcessors
{
    internal static readonly int Available = Math.Max(1, OS.GetProcessorCount());
    internal static readonly bool SingleCore = OS.HasFeature("web") ||
        OS.GetCmdlineArgs().Contains("--single-core") ||
        OS.GetCmdlineUserArgs().Any(arg => arg is "--single-core" or "--serial-simulation" or "--construction-smoke");
    internal static readonly int Limit = SingleCore ? 1 : Math.Max(1, Available / 2);
}
