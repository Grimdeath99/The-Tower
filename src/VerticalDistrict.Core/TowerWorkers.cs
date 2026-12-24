using System.Runtime.ExceptionServices;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Core;

internal static class TowerWorkers
{
    // Permission to fan out belongs solely to the coordinator. Branches, UI,
    // validation and the reference simulation always run serially.
    [ThreadStatic] private static TowerWorkerPool? _pool;
    [ThreadStatic] private static int _limit;
    internal static int Count => Math.Max(1, _limit);

    internal static T Coordinate<T>(TowerWorkerPool pool, Func<T> work)
    {
        _pool = pool;
        _limit = pool.Applied;
        try { return work(); }
        finally { _pool = null; _limit = 0; }
    }

    internal static void For(int count, Action<int> work, int minimumBatch = 16)
    {
        int chunks = Math.Min(Count, count / minimumBatch);
        if (chunks < 2)
        {
            int limit = _limit;
            _limit = 1;
            try { for (int i = 0; i < count; ++i) work(i); }
            finally { _limit = limit; }
            return;
        }
        void Range(int chunk)
        {
            int end = (chunk + 1) * count / chunks;
            for (int i = chunk * count / chunks; i < end; i++) work(i);
        }

        // The coordinator owns the first fixed range. Join every other range
        // even on failure before abandoning the private world or reducing it.
        var children = new Task[chunks - 1];
        for (int i = 1; i < chunks; ++i)
        {
            int chunk = i;
            children[i - 1] = _pool!.Child(() => Range(chunk));
        }
        Exception? error = null;
        int previous = _limit;
        _limit = 1;
        try { Range(0); }
        catch (Exception ex) { error = ex; }
        finally { _limit = previous; }
        foreach (var child in children)
        {
            try { child.GetAwaiter().GetResult(); }
            catch (Exception ex) { error ??= ex; }
        }
        if (error != null) ExceptionDispatchInfo.Throw(error);
    }
}
