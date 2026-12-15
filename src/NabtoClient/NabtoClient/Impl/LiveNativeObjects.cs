namespace Nabto.Edge.Client.Impl;

/// <summary>
/// Counts native objects (SDK handles) and native memory blocks which are allocated and not yet
/// freed. Tests compare the counts before and after a piece of work to find leaks.
/// </summary>
internal static class LiveNativeObjects
{
    private static long _handles;
    private static long _memoryBlocks;

    internal static long Handles => Interlocked.Read(ref _handles);

    internal static long MemoryBlocks => Interlocked.Read(ref _memoryBlocks);

    internal static void HandleCreated()
    {
        Interlocked.Increment(ref _handles);
    }

    internal static void HandleFreed()
    {
        Interlocked.Decrement(ref _handles);
    }

    internal static void MemoryAllocated()
    {
        Interlocked.Increment(ref _memoryBlocks);
    }

    internal static void MemoryFreed()
    {
        Interlocked.Decrement(ref _memoryBlocks);
    }
}
