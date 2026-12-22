namespace MarsTown.Scene.Tests.Perf;

/// <summary>Bytes a call allocates on the test's thread, measured after one warm-up call so first-call costs do not count.</summary>
internal static class Allocations
{
    public static long Of(Action action)
    {
        action();
        var before = GC.GetAllocatedBytesForCurrentThread();
        action();
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}
