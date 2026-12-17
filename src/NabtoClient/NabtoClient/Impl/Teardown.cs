using Microsoft.Extensions.Logging;

namespace Nabto.Edge.Client.Impl;

/// <summary>The graceful teardown shared by the objects with a CloseAsync.</summary>
internal static class Teardown
{
    /// <summary>
    /// Closes the object gracefully, then disposes it. Never throws: the close fails when the
    /// object is not open (e.g. a connection which is not connected), is already closed or is
    /// busy, and the dispose then stops it instead.
    /// </summary>
    internal static async ValueTask CloseThenDisposeAsync(NabtoClientImpl client, string what, Func<Task> close, IDisposable target)
    {
        try
        {
            await close().ConfigureAwait(false);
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
