namespace Nabto.Edge.Client.Impl;
using Nabto.Edge.Client.Impl.Interop;

/// <summary>Runs SDK operations which complete through a future.</summary>
internal static class NativeAsync
{
    /// <summary>
    /// Creates a future, starts the operation with it, waits for the future to resolve and frees it.
    /// Returns only after the future has resolved, so memory the operation uses may be freed after
    /// this returns.
    ///
    /// Cancelling the token calls <paramref name="stop"/>, the SDK's stop function for the object;
    /// the operation still ends through its future. If it then ends with STOPPED, this throws
    /// <see cref="OperationCanceledException"/>.
    /// </summary>
    /// <exception cref="NabtoException">The operation failed.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    internal static async Task RunAsync(NabtoClientImpl client, Action<FutureHandle> start,
        Action? stop = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var future = FutureImpl.Create(client);
        start(future.Handle);
        int ec;
        // Disposing the registration waits for a running stop to return.
        using (var registration = stop is null ? default : cancellationToken.Register(() => Stop(stop)))
        {
            ec = await future.WaitAsync().ConfigureAwait(false);
        }
        if (ec != ErrorCodes.Ok)
        {
            if (ec == ErrorCodes.Stopped && cancellationToken.IsCancellationRequested)
            {
                throw new OperationCanceledException(cancellationToken);
            }
            throw NabtoExceptionFactory.Create(ec);
        }
    }

    // Runs on the thread which cancels the token, where an exception would surprise the caller of
    // Cancel(). The object may be disposed by then; it is stopped then anyway.
    private static void Stop(Action stop)
    {
        try
        {
            stop();
        }
        catch (ObjectDisposedException)
        {
        }
    }
}
