namespace VerticalDistrict.Core;

/// <summary>Budget for concurrently active game work, not a global ThreadPool setting.
/// Count the scene thread and one occasional writer before allocating pool work.</summary>
public readonly record struct WorkerBudget(int Simulation, int Reports)
{
    public static int ProcessorLimit(int processors) => Math.Max(1, processors / 2);

    public static WorkerBudget ForProcessors(int processors)
    {
        int limit = ProcessorLimit(processors);
        if (limit == 1) return default;
        int available = Math.Max(1, limit - 2);
        int reports = Math.Min(4, available / 3);
        return new(Math.Min(12, available - reports), reports);
    }

    // Keep inside any inherited restrictions. Spread work across the allowed
    // processors instead of selecting adjacent pairs of hardware threads.
    public static ulong SelectProcessors(ulong allowed, int limit)
    {
        ulong mask = 0;
        int index = 0;
        for (int bit = 0; bit < 64 && limit > 0; ++bit)
        {
            ulong flag = 1UL << bit;
            if ((flag & allowed) == 0 || index++ % 2 != 0) continue;
            mask |= flag;
            limit--;
        }
        return mask;
    }
}

internal static class TowerWorkers
{
    // Activated only on a dedicated simulation thread. Validation, UI queries,
    // foreign callers and the reference simulation stay strictly serial.
    [ThreadStatic] private static int _limit;
    internal static int Count => Math.Max(1, _limit);
    internal static void SetBudget(int limit) => _limit = limit;

    internal static void For(int count, Action<int> work, int minimumBatch = 16)
    {
        int chunks = Math.Min(Count, count / minimumBatch);
        if (chunks < 2)
        {
            for (int i = 0; i < count; ++i) work(i);
            return;
        }
        // Fixed ranges. Only the owner performs order-sensitive merges.
        Parallel.For(0, chunks, new ParallelOptions { MaxDegreeOfParallelism = chunks }, chunk =>
        {
            int previous = _limit;
            _limit = 1;
            try
            {
                int end = (chunk + 1) * count / chunks;
                for (int i = chunk * count / chunks; i < end; i++) work(i);
            }
            finally { _limit = previous; }
        });
    }
}
