using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Nabto.Edge.Client.Impl;
using Nabto.Edge.Client.Impl.Interop;

/// <summary>
/// A native SDK listener (mDNS results, connection events) read as an async sequence. It owns the
/// listener, its future and the native slot which the SDK writes each value to.
///
/// The next value is only requested when the consumer asks for it. The slot belongs to the listener
/// handle and is freed after the native listener, because a request can still be outstanding when the
/// sequence ends: when the client is being stopped, the future reports STOPPED before the request
/// has ended (B27).
/// </summary>
internal sealed class NativeListener<T>
{
    /// <summary>Asks the SDK for the next value, which it writes to the slot when the future resolves.</summary>
    internal delegate void Request(ListenerHandle listener, FutureHandle future, IntPtr slot);

    /// <summary>Reads a value from the slot after the future resolved with OK.</summary>
    internal delegate T Read(IntPtr slot);

    private readonly NabtoClientImpl _client;
    private readonly ListenerImpl _listener;
    private readonly FutureImpl _future;
    private readonly Request _request;
    private readonly Read _read;
    private readonly IntPtr _slot;

    internal NativeListener(NabtoClientImpl client, int slotSize, Request request, Read read)
    {
        _client = client;
        _listener = ListenerImpl.Create(client);
        try
        {
            _future = FutureImpl.Create(client);
        }
        catch
        {
            _listener.Dispose();
            throw;
        }
        // Owned by the listener handle, which frees it after the native listener (B27).
        _slot = _listener.Handle.AllocateSlot(slotSize);
        _request = request;
        _read = read;
    }

    internal ListenerHandle Handle => _listener.Handle;

    /// <summary>Stops the listener: an outstanding or later request ends the sequence.</summary>
    internal void Stop()
    {
        _listener.Stop();
    }

    /// <summary>Frees the listener without reading it, for a listener which was never read.</summary>
    internal void Dispose()
    {
        _future.Dispose();
        _listener.Dispose();
    }

    /// <summary>
    /// The values, until the listener is stopped or the client is disposed. Throws <see cref="NabtoException"/> on any other
    /// error, instead of asking again. Cancelling the token stops the listener, and the sequence then
    /// ends with <see cref="OperationCanceledException"/>. Frees the listener when the sequence ends.
    /// Read it once.
    /// </summary>
    internal async IAsyncEnumerable<T> ReadAllAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var registration = cancellationToken.Register(Stop);
        try
        {
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                int ec;
                try
                {
                    _request(_listener.Handle, _future.Handle, _slot);
                    ec = await _future.WaitAsync().ConfigureAwait(false);
                }
                catch (ObjectDisposedException) when (_client._disposed)
                {
                    // The client was disposed between two values, e.g. by the consumer while it
                    // handled the last one. That stops the listener, as it does during a request.
                    ec = ErrorCodes.Stopped;
                }
                if (ec == ErrorCodes.Stopped)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    yield break;
                }
                if (ec != ErrorCodes.Ok)
                {
                    throw NabtoExceptionFactory.Create(ec);
                }
                yield return _read(_slot);
            }
        }
        finally
        {
            // The slot is freed with the listener, not here (B27).
            Dispose();
        }
    }
}
