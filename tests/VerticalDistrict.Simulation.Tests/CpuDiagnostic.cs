using System.Diagnostics;
using System.Runtime.InteropServices;
using VerticalDistrict.Core.Simulation;

// Opt in with --live-cpu. The background workload can also be started separately
// with --background-cpu while profiling the game itself.
internal static class CpuDiagnostic
{
    private static int LoadWidth => Math.Clamp(Environment.ProcessorCount / 4, 1, 4);

    public static int Background()
    {
        long end = Stopwatch.GetTimestamp() + 5 * Stopwatch.Frequency;
        Parallel.For(0, LoadWidth, new ParallelOptions { MaxDegreeOfParallelism = LoadWidth }, i =>
        {
            double value = 1 + i;
            while (Stopwatch.GetTimestamp() < end)
                for (int j = 0; j < 10_000; j++) value = Math.Sqrt(value + 42);
            GC.KeepAlive(value);
        });
        return 0;
    }

    public static int Run()
    {
        int count = Environment.ProcessorCount;
        var policy = new CpuPolicy(count);
        var monitor = new CpuMonitor();
        Console.WriteLine($"{RuntimeInformation.OSDescription} {RuntimeInformation.ProcessArchitecture}, " +
            $"{count} logical CPUs. Balanced ceiling {policy.Status.Ceiling}. Synthetic peak demand.");
        monitor.Sample();
        int readings = 0;
        void Observe(string phase, int seconds)
        {
            for (int i = 0; i < seconds; i++)
            {
                Thread.Sleep(1000);
                var status = policy.Sample(new CpuDemand(500, 0, 0), monitor.Sample());
                string measured = status.External is double share ? $"{share:P1}" : "unavailable";
                if (status.External.HasValue) readings++;
                Console.WriteLine($"{phase}   other CPU {measured}   target {status.Target}/{status.Ceiling}   {status.Reason}");
            }
        }

        Observe("Before  ", 2);
        Console.WriteLine($"Starting {LoadWidth} competing jobs in a separate process for 5 seconds.");
        var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, CreateNoWindow = true };
        if (Path.GetFileNameWithoutExtension(start.FileName).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
            start.ArgumentList.Add(typeof(CpuDiagnostic).Assembly.Location);
        start.ArgumentList.Add("--background-cpu");
        using var child = Process.Start(start) ?? throw new Exception("Could not start diagnostic workload.");
        Observe("Load    ", 5);
        if (!child.WaitForExit(5000) || child.ExitCode != 0) return 1;
        Observe("Recovery", 2);
        return (OperatingSystem.IsWindows() || OperatingSystem.IsLinux()) && readings == 0 ? 1 : 0;
    }
}
