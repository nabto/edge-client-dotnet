using Microsoft.Extensions.Logging;

namespace Nabto.Edge.Client.Impl;

/// <summary>The graceful teardown shared by the objects with a CloseAsync.</summary>
internal static class Teardown
{
    /// <summary>
    /// How long a graceful close in DisposeAsync may take. A close waits for the device: a stream
    /// close until the device has acknowledged all written data. On a link which died silently that
    /// lasts until the keep-alive gives up, about a minute with the default options.
    /// </summary>
    internal static readonly TimeSpan GracefulCloseTimeout = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Closes the object gracefully, then disposes it. Never throws: the close fails when the
    /// object is not open (e.g. a connection which is not connected), is already closed or is
    /// busy, and the dispose then stops it instead. A close which takes longer than
    /// <paramref name="timeout"/> is cancelled, which stops the object.
    /// </summary>
    internal static async ValueTask CloseThenDisposeAsync(NabtoClientImpl client, string what, Func<CancellationToken, Task> close,
        IDisposable target, TimeSpan? timeout = null)
    {
        try
        {
            using var cts = new CancellationTokenSource(timeout ?? GracefulCloseTimeout);
            await close(cts.Token).ConfigureAwait(false);
        }
        catch (Exception e)
        {
            try
            {
                client.Logger?.LogDebug("Closing the {What} before disposing it failed: {Error}", what, e.Message);
            }
            catch
            {
                // A throwing logger must not make the dispose throw.
            }
        }
        target.Dispose();
    }
}
