namespace Nabto.Edge.Client.Impl;
using Nabto.Edge.Client.Impl.Interop;

/// <summary>Runs SDK operations which complete through a future.</summary>
internal static class NativeAsync
{
    /// <summary>
    /// Creates a future, starts the operation with it, waits for the future to resolve and frees it.
    /// Returns only after the future has resolved, so memory the operation uses may be freed after
    /// this returns.
    /// </summary>
    /// <exception cref="NabtoException">The operation failed.</exception>
    internal static async Task RunAsync(NabtoClientImpl client, Action<FutureHandle> start)
    {
        using var future = FutureImpl.Create(client);
        start(future.Handle);
        int ec = await future.WaitAsync().ConfigureAwait(false);
        if (ec != NabtoClientError.OK)
        {
            throw NabtoExceptionFactory.Create(ec);
        }
    }
}
