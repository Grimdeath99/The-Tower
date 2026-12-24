using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

namespace VerticalDistrict.Core.Simulation;

/// <summary>Cumulative times. All three counters must use the same units.</summary>
public readonly record struct CpuCounters(long Total, long Busy, long Own);

/// <summary>Reads aggregate CPU counters and the current process only.</summary>
public sealed class CpuMonitor
{
    private readonly Func<CpuCounters?> _read;
    private CpuCounters? _previous;
    private double _previousTime;

    public CpuMonitor(Func<CpuCounters?>? read = null) => _read = read ?? ReadPlatform;

    public double? Sample()
    {
        CpuCounters? current;
        try { current = _read(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException
            or Win32Exception or InvalidOperationException or DllNotFoundException or EntryPointNotFoundException
            or BadImageFormatException or FormatException or ArithmeticException or System.Security.SecurityException)
        {
            current = null;
        }
        return Observe(current, Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency);
    }

    internal double? Observe(CpuCounters? current, double time)
    {
        if (current is not { Total: > 0, Busy: >= 0, Own: >= 0 } now ||
            now.Busy > now.Total || now.Own > now.Total || !double.IsFinite(time)) return null;

        var prior = _previous;
        double gap = time - _previousTime;
        _previous = now;
        _previousTime = time;
        if (prior is not { } last || gap <= 0 || gap > 4) return null;
        long total = now.Total - last.Total;
        long busy = now.Busy - last.Busy;
        long own = now.Own - last.Own;
        if (total <= 0 || busy < 0 || own < 0 || busy > total || own > total) return null;
        // The two counters can advance on slightly different sampling boundaries.
        return (double)Math.Max(0, busy - own) / total;
    }

    private static CpuCounters? ReadPlatform()
    {
        if (OperatingSystem.IsWindows())
        {
            // GetSystemTimes includes idle in kernel time and reports 100 ns units.
            // More than one processor group gives system and process counters
            // different scopes, so leave pressure unavailable on those hosts.
            if (GetActiveProcessorGroupCount() != 1 || !GetSystemTimes(out long idle, out long kernel, out long user)
                || idle < 0 || kernel < idle || user < 0) return null;
            using var self = Process.GetCurrentProcess();
            long total = checked(kernel + user);
            return new(total, total - idle, self.TotalProcessorTime.Ticks);
        }
        if (OperatingSystem.IsLinux())
        {
            using var stat = File.OpenText("/proc/stat");
            return LinuxCounters(stat.ReadLine(), File.ReadAllText("/proc/self/stat"));
        }
        return null;
    }

    // Both proc files use USER_HZ. Guest time is already counted in user and nice.
    internal static CpuCounters? LinuxCounters(string? system, string process)
    {
        if (system == null) return null;
        string[] cpu = system.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int end = process.LastIndexOf(')'); // comm can itself contain spaces and parentheses.
        if (cpu.Length < 9 || cpu[0] != "cpu" || end < 0) return null;
        string[] fields = process[(end + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length < 13) return null;
        static long Read(string value) => long.Parse(value, NumberStyles.None, CultureInfo.InvariantCulture);
        checked
        {
            long total = 0;
            for (int i = 1; i <= 8; ++i) total += Read(cpu[i]);
            long idle = Read(cpu[4]) + Read(cpu[5]);
            // Fields 14 and 15 aggregate the entire game, excluding child processes.
            return new(total, total - idle, Read(fields[11]) + Read(fields[12]));
        }
    }

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern ushort GetActiveProcessorGroupCount();

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
}
